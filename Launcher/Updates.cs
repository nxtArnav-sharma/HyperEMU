using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Reflection;

#if INSTALLED
record Package(string Version, string Edition, string Setup, string Source, string Notes);
#else
record Package(string Version, string Launcher, string App, string Source, string Notes);
#endif
record Envelope(string Data, string Signature);
static class Updates
{
#if INSTALLED
    internal const string Host = "https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/installer/";
    internal static string Root => AppContext.BaseDirectory;
    internal static string Config => Component.Root;
    internal static string Cache => Path.Combine(Config, "InstallerUpdates");
    internal static string Exe => Installation.ClientPath(Root);
#else
    internal const string Host = "https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/portable/";
    internal static string Root = AppContext.BaseDirectory;
    internal static string App => Path.Combine(Root, "App");
    internal static string Config => Path.Combine(Root, "Config");
    internal static string Cache => Path.Combine(Root, "Updates");
    internal static string Exe => Path.Combine(App, "HyperEmu.exe");
#endif
    internal static string Self => Environment.ProcessPath!;
    internal static string VersionText => Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);
    internal static bool Running { get { if (!Mutex.TryOpenExisting(@"Local\HyperEmu.Single", out var m)) return false; m.Dispose(); return true; } }
#if INSTALLED
    const string Agent = "HyperEmu-Installed/";
#else
    const string Agent = "HyperEmu-Portable/";
#endif
    static readonly HttpClient http = new(GitHubTransport.Create()) { Timeout = TimeSpan.FromSeconds(45), MaxResponseContentBufferSize = 65536, DefaultRequestHeaders = { { "User-Agent", Agent + VersionText }, { "Cache-Control", "no-cache" } } };
    internal static string Hash(string path) { using var s = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(s)); }
    internal static Package Verify(string json)
    {
        var e = JsonSerializer.Deserialize<Envelope>(json) ?? throw new InvalidDataException();
        using var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("PublicKey")!);
        using var key = ECDsa.Create(); key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(reader.ReadToEnd()), out _);
        byte[] data = Convert.FromBase64String(e.Data);
        if (!key.VerifyData(data, Convert.FromBase64String(e.Signature), HashAlgorithmName.SHA256)) throw new CryptographicException("Update signature rejected.");
        var p = JsonSerializer.Deserialize<Package>(data) ?? throw new InvalidDataException();
#if INSTALLED
        if (p.Edition != "HyperEmu.Windows.x64" || !Version.TryParse(p.Version, out _) ||
            p.Setup is not {Length:64} || !p.Setup.All(Uri.IsHexDigit)) throw new InvalidDataException("Invalid installed edition update.");
#else
        if (!Version.TryParse(p.Version, out _) || p.App.Length != 64 || p.Launcher.Length != 64) throw new InvalidDataException();
#endif
        return p;
    }
    internal static async Task<string> Check()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(9));
        var json = await http.GetStringAsync(Host + "manifest.json?check=" + DateTime.UtcNow.Ticks, timeout.Token);
        var p = Verify(json);
        if (Version.Parse(p.Version) < Version.Parse(VersionText)) throw new InvalidDataException("Older feed ignored.");
        return json;
    }
#if !INSTALLED
    internal static string Bundle(string dir) => Path.Combine(dir, "HyperEmu.zip");
    internal static string Receipt(string dir) => Path.Combine(dir, "manifest.json");
    internal static Package Local(string dir)
    {
        var p = Verify(File.ReadAllText(Receipt(dir)));
        if (Hash(Bundle(dir)) != p.App) throw new InvalidDataException("App package damaged.");
        return p;
    }
    internal static void Validate(string dir, bool unpack = false)
    {
        Local(dir); using var zip = ZipFile.OpenRead(Bundle(dir));
        foreach (var item in zip.Entries)
        {
            if (item.Name != item.FullName || item.Name is "" or "." or ".." || item.Name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || item.Length > 64000000) throw new InvalidDataException();
            string file = Path.Combine(dir, item.Name);
            if (unpack) item.ExtractToFile(file);
            else { using var stream = item.Open(); if (Hash(file) != Convert.ToHexString(SHA256.HashData(stream))) throw new InvalidDataException("Repair needed."); }
        }
        if (!File.Exists(Path.Combine(dir, "HyperEmu.exe")) || !File.Exists(Path.Combine(dir, "portable.flag"))) throw new InvalidDataException();
        var expected = zip.Entries.Select(e => e.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var f in Directory.EnumerateFileSystemEntries(dir))
        {
            if ((File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0 || (!expected.Contains(Path.GetFileName(f)) && f != Bundle(dir) && f != Receipt(dir))) throw new InvalidDataException("Unexpected file in app folder.");
        }
    }
#endif
    internal static async Task<string> Download(string file, string hash, Action<int> report)
    {
        Directory.CreateDirectory(Cache);
        var path = Path.Combine(Cache, hash + ".part");
        if (File.Exists(path) && Hash(path) == hash) return path;
        var offset = File.Exists(path) ? new FileInfo(path).Length : 0;
        using var req = new HttpRequestMessage(HttpMethod.Get, Host + file + "?id=" + hash);
        if (offset > 0) req.Headers.Range = new(offset, null);
        using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        using var response = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, limit.Token);
        if (offset > 0 && response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable) { File.Delete(path); return await Download(file, hash, report); }
        response.EnsureSuccessStatusCode();
        if (response.StatusCode != HttpStatusCode.PartialContent) offset = 0;
        using (var output = new FileStream(path, offset == 0 ? FileMode.Create : FileMode.Append, FileAccess.Write))
        {
            using var source = await response.Content.ReadAsStreamAsync(limit.Token);
            var buffer = new byte[65536]; long total = offset + (response.Content.Headers.ContentLength ?? 0);
            while (true)
            {
                int n = await source.ReadAsync(buffer, limit.Token); if (n == 0) break;
                if (output.Length + n > 96000000) throw new InvalidDataException();
                await output.WriteAsync(buffer.AsMemory(0, n), limit.Token); if (total > 0) report((int)(output.Length * 100 / total));
            }
        }
        if (Hash(path) != hash) { File.Delete(path); throw new InvalidDataException("Update checksum rejected."); }
        return path;
    }
#if !INSTALLED
    internal static string Prepare(string json, string zip)
    {
        var dir = Directory.CreateDirectory(Path.Combine(Cache, Guid.NewGuid().ToString("N"))).FullName;
        File.WriteAllText(Receipt(dir), json); File.Copy(zip, Bundle(dir)); Validate(dir, true); Validate(dir); return dir;
    }
    internal static string Previous => Path.Combine(Cache, "previous");
    internal static void Recover()
    {
        if (!Directory.Exists(App) && Directory.Exists(Previous)) { Validate(Previous); Directory.Move(Previous, App); }
    }
    internal static void Switch(string staged)
    {
        if (Running) throw new IOException("Exit HyperEmu from the tray first.");
        Validate(staged);
        bool had = Directory.Exists(App);
        if (had && !File.Exists(Path.Combine(App, "portable.flag")) && !File.Exists(Receipt(App))) throw new IOException("Choose an empty portable folder.");
        if (had && Directory.Exists(Previous) && staged != Previous) Directory.Move(Previous, Path.Combine(Cache, Guid.NewGuid().ToString("N")));
        var temp = staged == Previous ? Path.Combine(Cache, Guid.NewGuid().ToString("N")) : Previous;
        if (had) Directory.Move(App, temp);
        try { Directory.Move(staged, App); Validate(App); }
        catch { if (Directory.Exists(App)) Directory.Move(App, staged); if (had) Directory.Move(temp, App); throw; }
        if (had && temp != Previous) Directory.Move(temp, Previous);
    }
    internal static void SelfUpdate(string json, string file)
    {
        if (Hash(file) != Verify(json).Launcher) throw new InvalidDataException();
        var helper = Path.Combine(Cache, "Update.exe"); File.Copy(file, helper, true); if (Hash(helper) != Verify(json).Launcher) throw new InvalidDataException(); File.WriteAllText(Receipt(Cache), json);
        Process.Start(new ProcessStartInfo(helper) { ArgumentList = { "--replace", Environment.ProcessId.ToString(), Path.GetFileName(Self) } });
    }
    internal static void Replace(int pid, string name)
    {
        var dir = Path.TrimEndingDirectorySeparator(Root);
        if (Path.GetFileName(dir) != "Updates" || Path.GetFileName(name) != name || !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || name.Contains(':')) throw new InvalidDataException();
        if (Hash(Self) != Verify(File.ReadAllText(Receipt(dir))).Launcher) throw new InvalidDataException();
        try { using var parent = Process.GetProcessById(pid); if (!parent.WaitForExit(12000)) return; } catch (ArgumentException) { }
        var target = Path.Combine(Directory.GetParent(dir)!.FullName, name);
        if (FileVersionInfo.GetVersionInfo(target).ProductName != "HyperEmu Launcher") throw new InvalidDataException("Unexpected launcher name.");
        var next = Path.Combine(dir, "next.tmp"); File.Copy(Self, next, true);
        var old = Path.Combine(dir, "previous.exe"); File.Replace(next, target, old);
        try { Process.Start(target); } catch { File.Move(old, target, true); throw; }
    }
#endif
}
