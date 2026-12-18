using System.Buffers.Binary;
using System.Diagnostics;
using System.Windows.Media.Media3D;
using HidSharp;
using Nexus.Viiper;

record Frame(Quaternion Rotation, int Battery, bool Wireless, byte[] Input);
partial class Pad
{
    static byte[] directions = [1, 9, 8, 10, 2, 6, 4, 5, 0, 0, 0, 0, 0, 0, 0, 0];
    public static byte[] Map(ReadOnlySpan<byte> d, bool xbox)
    {
        byte[] p = new byte[xbox ? 20 : 33];
        int a = d[5], b = d[6], c = d[7] & 3;
        byte hat = directions[a & 15];
        if (xbox)
        {
            int buttons = hat | ((b & 3) << 8) | ((c & 1) << 10) | ((b & 32) >> 1) | ((b & 16) << 1) | (b & 192)
            | ((a & 32) << 7) | ((a & 64) << 7) | ((a & 16) << 10) | ((a & 128) << 8);
            BinaryPrimitives.WriteInt32LittleEndian(p, buttons);
            p[4] = d[8]; p[5] = d[9];
            for (int i = 0; i < 4; i++)
            {
                int x = d[1 + i] - 128;
                if (i % 2 == 1) x = -x;
                BinaryPrimitives.WriteInt16LittleEndian(p.AsSpan(6 + 2 * i), (short)Math.Clamp(x * (x > 0 ? 258 : 256), -32768, 32767));
            }
        }
        else
        {
            for (int i = 0; i < 4; i++) p[i] = (byte)(d[i + 1] - 128);
            p[4] = (byte)(a & 240); p[5] = (byte)(b | (d[8] > 0 ? 4 : 0) | (d[9] > 0 ? 8 : 0)); p[6] = (byte)c; p[8] = hat; p[9] = d[8]; p[10] = d[9];
            for (int i = 0; i < 2; i++)
            {
                int j = 35 + i * 4, k = 11 + i * 5;
                p[k + 4] = 128;
                if (d.Length < j + 4 || d[33] == 0) continue;
                p[k + 4] = d[j]; p[k] = d[j + 1]; p[k + 1] = (byte)(d[j + 2] & 15);
                int y = (d[j + 2] >> 4) + (d[j + 3] << 4);
                BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(k + 2), (ushort)Math.Min(1079, y * 1080 / 942));
            }
            d.Slice(13, 12).CopyTo(p.AsSpan(21));
        }
        return p;
    }
    public volatile Frame? Current;
    public volatile bool Center;
    public volatile bool Tracking;
    public void Watch(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try { WatchOnce(token); return; }
            catch (IOException e) when (Settings.Reconnect && !token.IsCancellationRequested)
            {
                Stats = null; Current = null; Options.Log(e.Message); token.WaitHandle.WaitOne(1800);
            }
            finally { Stats = null; Current = null; }
        }
    }
    // Bluetooth 0x01 contains buttons only. Windows can pad it to the maximum
    // HID buffer length with bytes left over from a previous 0x11 report.
    internal static bool FullReport(bool bluetooth, byte id) => id == (bluetooth ? 0x11 : 0x01);
    sealed class ReportMode
    {
        double nextRequest = 1;
        byte battery = 0x1a;
        public bool Prepare(HidDevice dev, HidStream hid, bool bt, byte id, Span<byte> report, double now)
        {
            if (FullReport(bt, id)) { battery = report[30]; return true; }
            report[10..].Clear();
            report[30] = battery;
            if (bt && now >= nextRequest)
            {
                nextRequest = now + 3;
                var feature = new byte[dev.GetMaxFeatureReportLength()];
                feature[0] = 2;
                try { hid.GetFeature(feature); }
                catch (IOException) { /* Keep forwarding basic input until extended mode returns. */ }
            }
            return false;
        }
    }
    void WatchOnce(CancellationToken token)
    {
        ResetStats();
        bool hiding = Component.All[1].Exists;
        string exe = hiding ? Allow() : "";
        HidDevice? dev = null;
        while (dev == null)
        {
            token.ThrowIfCancellationRequested();
            dev = DeviceList.Local.GetHidDevices(0x054c).FirstOrDefault(d => d.ProductID is 0x05c4 or 0x09cc && d.GetMaxInputReportLength() >= 64);
            if (dev == null) token.WaitHandle.WaitOne(400);
        }
        token.ThrowIfCancellationRequested();
        if (hiding) Hide(DeviceId(dev.DevicePath), exe);
        using var hid = dev.Open(); hid.ReadTimeout = 200;
        bool bt = dev.GetMaxInputReportLength() > 64;
        if (bt) { var feature = new byte[dev.GetMaxFeatureReportLength()]; feature[0] = 2; hid.GetFeature(feature); }
        var mode = new ReportMode(); var motion = new Motion(); var watch = Stopwatch.StartNew();
        var data = new byte[dev.GetMaxInputReportLength()]; double last = 0, frame = 0; try
        {
            while (!token.IsCancellationRequested)
            {
                int n; try { n = hid.Read(data); } catch (TimeoutException) { if (watch.Elapsed.TotalSeconds - last > 3) throw new IOException("Controller disconnected."); continue; }
                int off = data[0] == 17 ? 2 : 0;
                if (n < off + 31 || data[0] is not (1 or 17)) { if (watch.Elapsed.TotalSeconds - last > 3) throw new IOException("Reconnect via USB for motion data."); continue; }
                double now = watch.Elapsed.TotalSeconds;
                var report = data.AsSpan(off, n - off);
                bool full = mode.Prepare(dev, hid, bt, data[0], report, now);
                ProcessReport(report, bt, now, full); Feedback(hid, bt, 0);
                if (full) Publish(motion, report, bt, now, Math.Clamp(now - last, 0, .025), ref frame);
                last = now;
            }
        }
        finally { if (previousLight != -1) Rumble(hid, bt, 0, 0); }
    }
    void Publish(Motion motion, ReadOnlySpan<byte> d, bool bt, double now, double dt, ref double frame)
    {
        if (!Tracking) return;
        var q = motion.Apply(d, dt, Center, Settings.Bias, Settings.Smooth); Center = false;
        if (now - frame > .016 && Tracking) { Current = new(q, Math.Min(100, ((d[30] & 15) + ((d[30] & 16) == 0 ? 1 : 0)) * 10), bt, d[..10].ToArray()); frame = now; }
    }
    static bool OtherMapper()
    {
        var list = Process.GetProcessesByName("DS4Windows");
        foreach (var p in list) p.Dispose();
        return list.Length > 0;
    }
    static string Cli(params string[] args)
    {
        var si = new ProcessStartInfo(Component.All[1].PathName) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true };
        foreach (var a in args) si.ArgumentList.Add(a);
        using var p = Process.Start(si)!;
        var output = p.StandardOutput.ReadToEndAsync();
        if (!p.WaitForExit(3000)) { p.Kill(); throw new IOException("HidHide timed out."); }
        if (p.ExitCode != 0) throw new IOException("HidHide failed. Restart Windows and check setup.");
        return output.GetAwaiter().GetResult();
    }
    static string State() => Cli("--inv-state", "--cloak-state", "--app-list", "--dev-list");
    static bool Has(string s, string key) => s.Contains(key, StringComparison.OrdinalIgnoreCase);
    static string Allow()
    {
        string state = State(), exe = Environment.ProcessPath!;
        if (!Has(state, "--inv-off")) throw new IOException("Disable inverse mode in HidHide.");
        if (!Has(state, exe)) Cli("--app-reg", exe);
        if (!Has(state, "--cloak-on")) Cli("--cloak-on");
        if (!Has(State(), exe)) throw new IOException("HidHide could not register HyperEmu.");
        return exe;
    }
    static void Hide(string id, string exe)
    {
        if (!id.StartsWith(@"HID\", StringComparison.OrdinalIgnoreCase)) throw new IOException("Unsupported HID path.");
        var s = State();
        if (Has(s, "Playnite.DesktopApp.exe") || Has(s, "Playnite.FullscreenApp.exe")) throw new InvalidOperationException("Remove Playnite from HidHide exceptions.");
        if (Has(s, "--cloak-on") && Has(s, id) && Has(s, exe) && Has(s, "--inv-off")) return;
        if (!Has(s, id)) Cli("--dev-hide", id);
        if (!Has(s, "--cloak-on")) Cli("--cloak-on");
        s = State();
        if (!Has(s, "--cloak-on") || !Has(s, id) || !Has(s, exe) || !Has(s, "--inv-off")) throw new IOException("HidHide verification failed. Output blocked.");
    }
    public static string DeviceId(string path) => string.Join("\\", path[4..].Split('#').Take(3)).ToUpperInvariant();
    public void Run(string type, CancellationToken token, Action<string> status)
    {
        while (!token.IsCancellationRequested)
        {
            try { RunOnce(type, token, status); return; }
            catch (IOException e) when (Settings.Reconnect && !token.IsCancellationRequested && Component.All.All(c => c.Exists))
            {
                Options.Log(e.Message); status("Reconnecting…"); token.WaitHandle.WaitOne(2200);
            }
            finally { Stats = null; Current = null; }
        }
    }
    void RunOnce(string type, CancellationToken token, Action<string> status)
    {
        ResetStats();
        if (OtherMapper()) throw new InvalidOperationException("Exit DS4Windows before starting emulation.");
        var v = Component.All[2];
        if (!Component.All.All(x => x.Exists) || !v.Trusted) throw new InvalidOperationException("Complete driver setup first.");
        var exe = Allow();
        status("Waiting for DualShock 4");
        HidDevice? dev = null;
        while (dev == null)
        {
            token.ThrowIfCancellationRequested();
            dev = DeviceList.Local.GetHidDevices(0x054c).FirstOrDefault(d => d.ProductID is 0x05c4 or 0x09cc && d.GetMaxInputReportLength() >= 64);
            if (dev == null) token.WaitHandle.WaitOne(500);
        }
        var id = DeviceId(dev.DevicePath);
        Hide(id, exe);
        token.ThrowIfCancellationRequested();
        using var hid = dev.Open(); hid.ReadTimeout = 250; hid.WriteTimeout = 200;
        bool bt = dev.GetMaxInputReportLength() > 64;
        if (bt) { var feature = new byte[dev.GetMaxFeatureReportLength()]; feature[0] = 2; hid.GetFeature(feature); }
        status("Connecting virtual controller");
        using var server = StartServer(v.PathName, true);
        try
        {
            var key = WaitKey(server, token);
            Exception? error = null;
            int motors = 0;
            using var link = new Alia5Connection(type, key, x => Interlocked.Exchange(ref motors, type == "xbox360" ? x[0] * 256 + x[1] : x[1] * 256 + x[0]), e => Volatile.Write(ref error, e), 32542);
            link.Connect();
            status("Connected   ·   HidHide on");
            var watch = Stopwatch.StartNew(); double last = 0, check = 0, frame = 0;
            var mode = new ReportMode(); var motion = new Motion();
            byte[] data = new byte[dev.GetMaxInputReportLength()];
            int prev = 0; Task? monitor = null;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    if (Volatile.Read(ref error) is Exception e) throw e;
                    double now = watch.Elapsed.TotalSeconds;
                    if (now - check > 15 && (monitor == null || monitor.IsCompleted))
                    {
                        monitor?.GetAwaiter().GetResult(); monitor = Task.Run(() => { if (OtherMapper()) throw new InvalidOperationException("Another mapper started. Output stopped."); Hide(id, exe); }); check = now;
                    }
                    if (monitor?.IsFaulted == true) monitor.GetAwaiter().GetResult();
                    int n;
                    try { n = hid.Read(data); } catch (TimeoutException) { if (now - last > 3) throw new IOException("Controller stopped responding."); continue; }
                    int off = data[0] == 17 ? 2 : 0;
                    if (n < off + 31 || data[0] is not (1 or 17)) { if (now - last > 3) throw new IOException("Missing full DS4 reports. Reconnect via USB."); continue; }
                    var d = data.AsSpan(off, n - off);
                    bool full = mode.Prepare(dev, hid, bt, data[0], d, now);
                    ProcessReport(d, bt, now, full);
                    link.Send(Map(d, type == "xbox360"));
                    int m = Volatile.Read(ref motors);
                    Feedback(hid, bt, m); prev = m;
                    double dt = Math.Clamp(now - last, 0, .025); last = now;
                    if (Tracking && full) Publish(motion, d, bt, now, dt, ref frame);
                }
            }
            finally { if (previousLight != -1) Rumble(hid, bt, 0, 0); monitor?.GetAwaiter().GetResult(); }
        }
        finally { Current = null; EndServer(server); }
    }
    static void Rumble(HidStream hid, bool bt, int m, int color = -1)
    {
        byte[] buf = new byte[bt ? 78 : 32]; int i = bt ? 2 : 0;
        buf[0] = (byte)(bt ? 17 : 5); if (bt) buf[1] = 0xc0;
        if (color >= 0) { buf[i + 6] = (byte)(color >> 16); buf[i + 7] = (byte)(color >> 8); buf[i + 8] = (byte)color; }
        buf[i + 1] = (byte)(color < 0 ? 1 : 3); buf[i + 4] = (byte)m; buf[i + 5] = (byte)(m >> 8);
        if (bt)
        {
            uint crc = uint.MaxValue;
            foreach (byte x in buf.Take(74).Prepend((byte)0xa2))
            {
                crc ^= x; for (int j = 0; j < 8; j++) crc = (crc >> 1) ^ ((crc & 1) == 1 ? 0xedb88320u : 0);
            }
            BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(74), ~crc);
        }
        try { hid.Write(buf); } catch (IOException) { } catch (TimeoutException) { }
    }
    public static Process StartServer(string path, bool attach)
    {
        string config = Component.Root + @"\server.json";
        if (!File.Exists(config)) File.WriteAllText(config, "{}");
        var si = new ProcessStartInfo(path) { CreateNoWindow = true, UseShellExecute = false };
        bool legacy = Component.Sha(path) == "E9E534DE9884F1DB265970AD7AE9ACBC972FB7974BAC7D011DDD428DA8FF75BE";
        foreach (var arg in ServerLaunch.Arguments(config, 32542, 32541, attach, legacy)) si.ArgumentList.Add(arg);
        return ServerLifetime.Own(Process.Start(si)!);
    }
    public static string WaitKey(Process server, CancellationToken token)
    {
        string path = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\VIIPER\viiper.key.txt";
        for (int i = 0; i < 40; i++)
        {
            token.ThrowIfCancellationRequested();
            if (server.HasExited) throw new IOException("VIIPER exited. Check USBip and local ports 32541/32542.");
            try { string key = File.ReadAllText(path).Trim(); Alia5Connection.Probe(key, 32542); return key; }
            catch (IOException) { }
            catch (System.Net.Sockets.SocketException) { }
            token.WaitHandle.WaitOne(150);
        }
        throw new IOException("VIIPER did not respond.");
    }
    public static void EndServer(Process server)
    {
        if (!server.HasExited) { server.Kill(); if (!server.WaitForExit(2500)) throw new IOException("VIIPER did not exit."); }
    }
}


sealed class Motion
{
    Quaternion pose = Quaternion.Identity;
    Vector3D bias, filtered, average, gravity;
    double elapsed;
    int samples;
    bool initialized;

    public Quaternion Apply(ReadOnlySpan<byte> d, double dt, bool center, int[]? offsets = null, int smoothing = 0)
    {
        var raw = new Vector3D(BitConverter.ToInt16(d[13..]), BitConverter.ToInt16(d[15..]), BitConverter.ToInt16(d[17..]));
        if (offsets != null) raw -= new Vector3D(offsets[0], offsets[1], offsets[2]);
        if (center)
        {
            pose = Quaternion.Identity;
            filtered = bias = default;
            samples = 0; elapsed = 0;
            initialized = offsets != null && (offsets[0] != 0 || offsets[1] != 0 || offsets[2] != 0);
            return pose;
        }

        // Estimate the zero rate once per tracking session. Never integrate a
        // candidate resting offset or learn a continuing turn as a new zero.
        if (!initialized)
        {
            var accel = new Vector3D(BitConverter.ToInt16(d[19..]), BitConverter.ToInt16(d[21..]), BitConverter.ToInt16(d[23..]));
            if (raw.Length <= 120 && accel.Length is > 6800 and < 9600)
            {
                if (samples == 0 || (raw - average).Length > 12 || (accel - gravity).Length > 135)
                {
                    samples = 0; elapsed = 0; average = raw; gravity = accel;
                }
                average += (raw - average) / ++samples;
                elapsed += dt;
                if (elapsed >= .35 && samples >= 16) { bias = average; initialized = true; }
                return pose;
            }
            samples = 0; elapsed = 0;
        }

        var rate = raw - bias;
        if (rate.Length < 12) { filtered = default; return pose; }
        filtered += (rate - filtered) * (smoothing == 0 ? 1 : 1 - Math.Exp(-dt / (.00065 * smoothing)));
        if (filtered.Length > 0)
        {
            pose *= new Quaternion(filtered, filtered.Length * dt / 16.4);
            pose.Normalize();
        }
        return pose;
    }
}
