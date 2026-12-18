using Nexus.Viiper;
static class Tests
{
    public static void Controller()
    {
        using var log = new StreamWriter("controller-test.log") { AutoFlush = true };
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(50));
        var pad = new Pad { Settings = Options.Load() };
        pad.Settings.Reconnect = false;
        int seconds = 0;
        try
        {
            var worker = Task.Run(() => pad.Run("dualsense", stop.Token, s => log.WriteLine(s)));
            while (!worker.Wait(1000))
            {
                var sample = pad.Stats;
                if (sample == null || sample.Hz <= 0 || Environment.TickCount64 - sample.Time > 1200) continue;
                log.WriteLine($"{++seconds}s {(sample.Wireless ? "Bluetooth" : "USB")} {sample.Hz:F0} Hz");
                if (seconds == 32) stop.Cancel();
            }
            if (seconds < 32) throw new IOException("Insufficient live input.");
            log.WriteLine("PASS sustained DualSense input and clean stop");
        }
        catch (Exception e) { log.WriteLine(e.GetBaseException().Message); Environment.ExitCode = 1; }
    }

    public static void Run()
    {
        using var log = new StreamWriter("test.log") { AutoFlush = true };
        void Test(bool ok, string name) { if (!ok) throw new Exception(name); log.WriteLine("PASS " + name); }
        try
        {
            var motion = new Motion();
            var report = new byte[64];
            for (int axis = 0; axis < 3; axis++)
            {
                BitConverter.GetBytes((short)1476).CopyTo(report, 13 + 2 * axis);
                for (int i = 0; i < 100; i++) motion.Apply(report, .01, false);
                Test(Math.Abs(motion.Apply(report, 0, false).Angle - 90) < .01, "90 degree turn on axis " + axis);
                Test(motion.Apply(report, 0, true).IsIdentity, "recenter");
                Array.Clear(report);
            }
            Test(!Pad.FullReport(true, 1) && Pad.FullReport(true, 17) && Pad.FullReport(false, 1), "reject stale Bluetooth motion");
            foreach (bool calibrated in new[] { false, true })
            {
                var gyro = new Motion();
                int[] resting = [-3, -42, -9];
                int[] bias = calibrated ? resting : [0, 0, 0];
                gyro.Apply(report, 0, true, bias);
                BitConverter.GetBytes((short)8066).CopyTo(report, 21);
                for (int i = 0; i < 12000; i++)
                {
                    for (int j = 0; j < 3; j++)
                        BitConverter.GetBytes((short)(resting[j] + i % 3 - 1)).CopyTo(report, 13 + j * 2);
                    gyro.Apply(report, .005, false, bias, 25);
                }
                Test(gyro.Apply(report, 0, false, bias).IsIdentity, "stationary gyro, calibrated=" + calibrated);
                BitConverter.GetBytes((short)1473).CopyTo(report, 13);
                for (int i = 0; i < 200; i++) gyro.Apply(report, .005, false, bias);
                Test(Math.Abs(gyro.Apply(report, 0, false, bias).Angle - 90) < .1, "turn after zeroing");
            }
            var d = new byte[64]; d[0] = 1; Array.Fill(d, (byte)128, 1, 4); d[5] = 8;
            var device = new Pad(); var alerts = new List<int>(); device.Low = n => alerts.Add(n);
            var sample = (byte[])d.Clone(); sample[1] = 132; sample[30] = 1; device.ProcessReport(sample, true, .1);
            Test(sample[1] == 128, "radial drift correction");
            sample[30] = 0; device.ProcessReport(sample, true, .7);
            Test(alerts.SequenceEqual(new[] { 20, 10 }), "battery threshold deduplication");
            device.Settings.Idle = 1;
            try { device.ProcessReport(sample, true, 61); Test(false, "idle cutoff"); } catch (IdleStop) { Test(true, "idle cutoff"); }
            sample[3] = 255; device.ProcessReport(sample, true, 68); Test(sample[3] >= 254, "full stick range");
            Test(device.Settings.Color(10) != device.Settings.Color(70), "battery lightbar");
            Test(Pad.Map(d, true).All(x => x == 0), "Xbox neutral");
            d[5] = 0x21; d[8] = 55; d[33] = 1; d[35] = 3;
            var ps = Pad.Map(d, false);
            Test(ps.Length == 33 && ps[4] == 32 && ps[8] == 9 && ps[9] == 55 && ps[15] == 3, "Sony cross, diagonal, L2 and touch");
            Test(BitConverter.ToUInt16(Pad.Map(d, true)) == 0x1009, "Xbox A and diagonal");
            Test(Pad.DeviceId(@"\\?\hid#vid_054c&pid_09cc#abc#{guid}") == @"HID\VID_054C&PID_09CC\ABC", "HidHide device ID");
            foreach (var c in Component.All) { c.Check().GetAwaiter().GetResult(); log.WriteLine(c.Name + " " + c.Tag); }
            var v = Component.All[2];
            string source = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\DS4WindowsNexus\Alia5VIIPER\viiper.exe";
            var paths = new[] { source, v.PathName, Path.GetFullPath(".verify/viiper.exe") };
            bool tested = false;
            foreach (var path in paths.Where(File.Exists).DistinctBy(Component.Sha))
            {
                string digest = Component.Sha(path);
                if (digest != v.Hash && digest != "E9E534DE9884F1DB265970AD7AE9ACBC972FB7974BAC7D011DDD428DA8FF75BE") continue;
                tested = true;
                log.WriteLine("Verified VIIPER " + digest);
                RunServer(path);
            }
            Test(tested, "verified server found");
            void RunServer(string binary)
            {
                using var server = Pad.StartServer(binary, false);
                try
                {
                    string key = Pad.WaitKey(server, default);
                    foreach (var type in new[] { "dualsense", "dualsenseedge", "xbox360", "dualsense" })
                    {
                        Exception? fault = null;
                        using var l = new Alia5Connection(type, key, _ => { }, e => fault = e, 32542);
                        l.Connect();
                    for (int i = 0; i < 512; i++)
                    {
                        d[5] = (byte)((i & 1) == 0 ? 0x28 : 8);
                        l.Send(Pad.Map(d, type == "xbox360"));
                    }
                    Thread.Sleep(150);
                        Test(l.IsConnected && fault == null, type + " stream " + fault);
                        l.Dispose(); l.Dispose(); Test(l.CleanupError == null, "stop " + l.CleanupError);
                    }
                }
                finally { Pad.EndServer(server); }
                Test(server.HasExited, "server exit");
            }
        }
        catch (Exception e) { log.WriteLine(e); Environment.ExitCode = 1; }
    }
}
