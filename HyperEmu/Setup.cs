using System.Diagnostics;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

record Component(string Name, string Repo, string Pattern, string PathName)
{
    public static readonly string Root = Directory.CreateDirectory(File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag")) ? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Config")) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HyperEmu")).FullName;
    public static readonly string Assets = File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag")) ? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Assets")) : AppContext.BaseDirectory;
    static string PF = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
    public static Component[] All = [
    new("USBip","vadimgrn/usbip-win2",@"^USBip-[\d.]+-x64\.exe$",PF+@"\USBip\usbip.exe"),
 new("HidHide","nefarius/HidHide",@"^HidHide_[\d.]+_x64\.exe$",PF+@"\Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe"),
 new("VIIPER","Alia5/VIIPER","^viiper-windows-amd64\\.exe$",Root+@"\viiper.exe")];
    public static string Sha(string p) { using var f = File.OpenRead(p); return Convert.ToHexString(SHA256.HashData(f)); }
    static readonly HttpClient Http = new(GitHubTransport.Create()) { Timeout = TimeSpan.FromSeconds(90), DefaultRequestHeaders = { { "User-Agent", "HyperEmu/2.2" } } };
    public string Hash = "", Url = "", Tag = "";
    public Version Latest = new();
    public bool Exists => File.Exists(PathName);
    public string Receipt => Root + "\\" + Name + ".txt";
    public bool Trusted => Exists && File.Exists(Receipt) && File.ReadAllLines(Receipt) is [_, var h] && Sha(PathName) == h;
    public Version Installed()
    {
        if (!Exists) return new();
        if (Name == "VIIPER") return Trusted ? Version.Parse(File.ReadAllLines(Receipt)[0]) : new();
        var v = FileVersionInfo.GetVersionInfo(PathName);
        return new(v.FileMajorPart, v.FileMinorPart, v.FileBuildPart, v.FilePrivatePart);
    }
    public void Restore()
    {
        if (Name != "VIIPER" || !File.Exists(PathName + ".previous") || !File.Exists(Receipt + ".previous")) throw new IOException("No prior verified VIIPER version available.");
        var lines = File.ReadAllLines(Receipt + ".previous");
        if (lines.Length != 2 || Sha(PathName + ".previous") != lines[1]) throw new IOException("Previous version failed verification.");
        File.Copy(PathName + ".previous", PathName, true); File.WriteAllLines(Receipt, lines);
        File.WriteAllText(Root + "/hold", lines[0]);
    }
    public async Task Check()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
        using var json = JsonDocument.Parse(await Http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest", timeout.Token));
        var r = json.RootElement;
        if (r.GetProperty("draft").GetBoolean() || r.GetProperty("prerelease").GetBoolean()) throw new Exception("Stable releases only.");
        string tag = r.GetProperty("tag_name").GetString()!;
        var ver = Version.Parse(tag.TrimStart('v', '.'));
        var asset = r.GetProperty("assets").EnumerateArray().Single(a => Regex.IsMatch(a.GetProperty("name").GetString()!, Pattern));
        string url = $"https://github.com/{Repo}/releases/download/{tag}/{asset.GetProperty("name").GetString()}";
        if (asset.GetProperty("browser_download_url").GetString() != url) throw new Exception("Unexpected release URL.");
        string? hash = asset.TryGetProperty("digest", out var h) ? h.GetString() : null;
        if (Name == "HidHide" && tag == "v1.5.230.0") hash = "sha256:F4BBBCB82E6258641B887C74BC81C4C5F66E4AA811808DFC304347687B7605F6";
        if (!Regex.IsMatch(hash ?? "", "^sha256:[a-fA-F0-9]{64}$")) throw new Exception("No trusted checksum.");
        Hash = hash![7..].ToUpperInvariant(); Url = url; Tag = tag; Latest = ver;
    }
    public async Task<string> Install()
    {
        if (Hash == "") await Check();
        string temp = Root + "\\" + Guid.NewGuid() + ".tmp";
        try
        {
            string old = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\DS4WindowsNexus\Alia5VIIPER\viiper.exe";
            if (Name == "VIIPER" && File.Exists(old) && Sha(old) == Hash) File.Copy(old, temp);
            else await File.WriteAllBytesAsync(temp, await Http.GetByteArrayAsync(Url));
            if (Sha(temp) != Hash) throw new Exception("Checksum mismatch. Install blocked.");
            if (Name == "VIIPER")
            {
                if (Trusted && Sha(PathName) != Hash)
                {
                    File.Copy(PathName, PathName + ".previous", true); File.Copy(Receipt, Receipt + ".previous", true);
                }
                File.Move(temp, PathName, true); File.Delete(Root + "/hold"); File.WriteAllLines(Receipt, [Latest.ToString(), Hash]); return "VIIPER ready.";
            }
            string dest = Path.Combine(Root, Path.GetFileName(Url));
            File.Move(temp, dest, true);
            Process.Start("explorer.exe", "/select,\"" + dest + "\"");
            return "Verified. Open " + Path.GetFileName(dest) + " to install. Refresh after setup.";
        }
        finally { try { File.Delete(temp); } catch (IOException) { } }
    }
}
