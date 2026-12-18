using System.Diagnostics;
using System.Text.Json;
using HidSharp;
using System.Windows.Media.Media3D;
record GameRule(string ProcessName, int Output);
class Options
{
    public int Appearance { get; set; }
    public bool Tray { get; set; } = true;
    public bool Alerts { get; set; } = true;
    public bool Reconnect { get; set; } = true;
    public int View { get; set; }
    public int Left { get; set; } = 6;
    public int Right { get; set; } = 6;
    public int[] Zero { get; set; } = [128, 128, 128, 128];
    public int Smooth { get; set; } = 25;
    public int[] Bias { get; set; } = [0, 0, 0];
    public int Light { get; set; }
    public int Brightness { get; set; } = 45;
    public int Heavy { get; set; } = 65;
    public int Fast { get; set; } = 65;
    public int Idle { get; set; }
    public bool Playnite { get; set; }
    public List<GameRule> Games { get; set; } = [];
    public double[] Bounds { get; set; } = [];
    static string Config => Component.Root + "/options.json";
    public void Save()
    {
        File.WriteAllText(Config + ".new", JsonSerializer.Serialize(this));
        File.Move(Config + ".new", Config, true);
    }
    public static Options Load()
    {
        try
        {
            var v = JsonSerializer.Deserialize<Options>(File.ReadAllText(Config));
            if (v != null && v.Appearance is >= 0 and <= 2 && v.Zero.Length == 4 && v.Bias.Length == 3 && v.View is >= 0 and <= 2) return v;
        }
        catch (Exception e) { Log(e.Message); }
        return new();
    }
    public static void Log(string s)
    {
        try
        {
            string path = Component.Root + "/events.log"; lock (typeof(Options))
            {
                if (File.Exists(path) && new FileInfo(path).Length > 131072) File.Move(path, path + ".old", true);
                File.AppendAllText(path, $"{DateTime.Now:u} {s}\n");
            }
        }
        catch (IOException) { }
    }
    public int Color(int battery)
    {
        int rgb = Light switch { 1 => 0xff815a, 2 => 0x8f61ff, 3 => 0xff3583, 4 => 0x408aff, 5 => 0xffffff, 6 => 0, _ => battery <= 20 ? 0xff3030 : battery <= 50 ? 0xff9935 : 0x42d28b };
        int Part(int n) => ((rgb >> n) & 255) * Brightness / 100;
        return Part(16) << 16 | Part(8) << 8 | Part(0);
    }
}
record Sample(byte[] Raw, int Battery, bool Wireless, double Hz, long Time, bool HasMotion);
class IdleStop : Exception { public IdleStop() : base("Idle timeout. Controller session stopped.") { } }
partial class Pad
{
    public Options Settings = new();
    public volatile Sample? Stats;
    public volatile bool Calibrating;
    public volatile int TestMotor;
    public long MotorUntil;
    public Action<int>? Low;
    int threshold = 101;
    int previousLight = -1, previousMotor;
    double lastInput, periodStart, lastStats;
    int reports; double hz;
    public void ResetStats()
    {
        Stats = null; previousLight = -1; previousMotor = 0; lastInput = periodStart = lastStats = hz = 0; reports = 0;
    }
    public static void Axis(Span<byte> raw, int i, int[] zero, int dead)
    {
        double x = raw[i + 1] - zero[i], y = raw[i + 2] - zero[i + 1];
        double len = Math.Sqrt(x * x + y * y), dz = dead * 1.28;
        double scale = len <= dz ? 0 : (len - dz) * 128 / ((128 - dz) * len);
        raw[i + 1] = (byte)Math.Clamp((int)Math.Round(128 + x * scale), 0, 255);
        raw[i + 2] = (byte)Math.Clamp((int)Math.Round(128 + y * scale), 0, 255);
    }
    public void ProcessReport(Span<byte> d, bool bt, double now, bool hasMotion = true)
    {
        int batt = Math.Clamp(((d[30] & 15) + ((d[30] & 16) == 0 ? 1 : 0)) * 10, 0, 100);
        reports++;
        if (now - periodStart >= 1) { hz = reports / (now - periodStart); periodStart = now; reports = 0; }
        if (now - lastStats >= (Calibrating ? .033 : .5) || Stats == null)
        {
            Stats = new(d[..25].ToArray(), batt, bt, hz, Environment.TickCount64, hasMotion); lastStats = now;
            if (!bt || (d[30] & 16) != 0 || batt > 20) threshold = 101;
            else if (Settings.Alerts)
            {
                int level = batt <= 5 ? 5 : batt <= 10 ? 10 : 20;
                if (level < threshold) { threshold = level; Low?.Invoke(level); }
            }
        }
        var z = Settings.Zero;
        Axis(d, 0, z, Settings.Left); Axis(d, 2, z, Settings.Right);
        if (d[5] != 8 || d[6] != 0 || (d[7] & 3) != 0 || d[8] > 5 || d[9] > 5 || Math.Abs(d[1] - 128) > 8 || Math.Abs(d[2] - 128) > 8 || Math.Abs(d[3] - 128) > 8 || Math.Abs(d[4] - 128) > 8) lastInput = now;
        if (Settings.Idle > 0 && now - lastInput >= Settings.Idle * 60) throw new IdleStop();
    }
    void Feedback(HidStream hid, bool bt, int motors)
    {
        int m = Environment.TickCount64 < Interlocked.Read(ref MotorUntil) ? TestMotor : motors;
        int color = Settings.Color(Stats?.Battery ?? 100);
        if (m == previousMotor && color == previousLight) return;
        Rumble(hid, bt, m, color); previousLight = color; previousMotor = m;
    }
    public static string Health()
    {
        if (!Component.All[1].Exists) return "HidHide missing";
        string s = State();
        if (!Has(s, "--inv-off")) return "Disable HidHide inverse mode";
        if (!Has(s, "--cloak-on")) return "Hiding off · enabled on connect";
        if (Has(s, "Playnite.DesktopApp.exe") || Has(s, "Playnite.FullscreenApp.exe")) return "Remove Playnite from HidHide exceptions";
        return Has(s, "--dev-hide") ? "Hiding on · device rules present" : "Hiding on · waiting for first controller";
    }
}
