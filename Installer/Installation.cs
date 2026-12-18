using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Win32;

partial class MainWindow
{
    internal static void Installed(string[] args) => Main(args);
}

sealed class Installation
{
    const string Record = "HyperEmu.install.json";
    const string Program = "HyperEmu Launcher.exe";
    const string Client = "HyperEmu.exe";
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\HyperEmu";
    static readonly string[] Notices = ["LICENSE", "CREDITS.md", "HidSharp-LICENSE.txt",
        "Runtime-LICENSE.txt", "Runtime-NOTICES.txt", "Desktop-LICENSE.txt"];
    static readonly string[] Owned = [Program, Client, .. Notices, Record];
    public static readonly string Source = Environment.ProcessPath!;
    public static readonly string Version = Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);
    public static long Size => 2 * new FileInfo(Source).Length + 2 * 1024 * 1024;
    public static string Default => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "HyperEmu");
    public static Stream Resource(string name) => Assembly.GetExecutingAssembly().GetManifestResourceStream(name) ?? throw new IOException("Missing " + name);
    readonly string key;
    readonly string? sandbox;
    internal Installation(string? test = null)
    {
        sandbox = test;
        key = test == null ? UninstallKey : @"Software\HyperEmu-Setup-Test-" + Guid.NewGuid().ToString("N");
    }
    internal string? Registered
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(key); return k?.GetValue("InstallLocation") as string; }
    }
    internal static string App(string root) => Path.Combine(root, Program);
    internal static string ClientPath(string root) => Path.Combine(root, Client);
    internal static bool Running => System.Threading.Mutex.TryOpenExisting(@"Local\HyperEmu.Single", out var m) && Release(m);
    static bool Release(Mutex m) { m.Dispose(); return true; }
    internal static string Hash(string file)
    {
        using var reader = File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(reader));
    }
    internal sealed record Receipt(string Product, string Version, Dictionary<string,string> Hashes);
    static Receipt Read(string path)
    {
        var r = JsonSerializer.Deserialize<Receipt>(File.ReadAllText(Path.Combine(path, Record)));
        if (r == null || r.Product != "HyperEmu.Windows" || r.Hashes == null || !r.Hashes.ContainsKey(Client)) throw new IOException("Installation record is invalid.");
        return r;
    }
    public static bool Same(string a, string b) => string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);
    internal static long Available(string root) => new DriveInfo(Path.GetPathRoot(Path.GetFullPath(root))!).AvailableFreeSpace;
    internal void Validate(string dir, bool removing = false)
    {
        if (!Path.IsPathFullyQualified(dir) || dir.StartsWith(@"\\") || Same(dir, Path.GetPathRoot(dir)!)) throw new IOException("Choose a local folder below the drive root.");
        if (sandbox != null && !Path.GetFullPath(dir).StartsWith(sandbox + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("Outside the test directory.");
        if (File.Exists(dir)) throw new IOException("Choose a folder instead of a file.");
        if (Directory.Exists(dir) && File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Choose a folder that is not a link.");
        if (Registered is string known)
        {
            if (!Same(known, dir)) throw new IOException("The installed copy is in another folder.");
            if (Directory.Exists(dir))
            {
                var installed=Read(dir);
                if (!removing && System.Version.Parse(installed.Version)>System.Version.Parse(Version))
                    throw new IOException("A newer version is installed. Download the latest setup.");
                if (!installed.Hashes.ContainsKey(Program) && File.Exists(App(dir)))
                    throw new IOException("An unrelated launcher already exists in the installation folder.");
            }
            if (sandbox == null && (Running || (Mutex.TryOpenExisting(@"Local\HyperEmu.Installed.Launcher",out var launcher) && Release(launcher)))) throw new IOException("Close the launcher and exit HyperEmu from the tray first.");
        }
        else if (removing || Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any())
            throw new IOException("Choose an empty folder. Existing files will be kept.");
        if (!removing && Available(dir) < Size) throw new IOException("There is not enough free space on this drive.");
        foreach (var name in Owned)
        {
            var path = Path.Combine(dir, name);
            if (Path.Exists(path) && (Directory.Exists(path) || File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))) throw new IOException("Unexpected file or link at " + name);
        }
    }

    string Shortcut(Environment.SpecialFolder folder) => Path.Combine(sandbox == null ? Environment.GetFolderPath(folder) : Path.Combine(sandbox,folder.ToString()),"HyperEmu.lnk");
    static dynamic Shell() => Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
    internal bool OwnLink(Environment.SpecialFolder folder, string dir)
    {
        string link = Shortcut(folder);
        if (!File.Exists(link)) return false;
        string target = Shell().CreateShortcut(link).TargetPath;
        return !string.IsNullOrWhiteSpace(target) && (Same(target, App(dir)) || Same(target, ClientPath(dir)));
    }
    internal bool LauncherLink(Environment.SpecialFolder location,string dir)
    {
        if(!File.Exists(Shortcut(location)))return false;
        dynamic link=Shell().CreateShortcut(Shortcut(location));
        return Same((string)link.TargetPath,App(dir)) && (string)link.Arguments==(location==Environment.SpecialFolder.Startup?"--tray":"");
    }
    internal bool Desktop(string dir) => OwnLink(Environment.SpecialFolder.DesktopDirectory, dir);
    internal bool Startup(string dir) => OwnLink(Environment.SpecialFolder.Startup, dir);
    static readonly Environment.SpecialFolder[] Locations = [Environment.SpecialFolder.Programs, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Startup];
    void Link(Environment.SpecialFolder location, string root, bool wanted)
    {
        string link = Shortcut(location);
        if (File.Exists(link) && !OwnLink(location, root))
        {
            if (wanted) throw new IOException("A different HyperEmu shortcut exists in " + location + ".");
            return;
        }
        if (!wanted) { if(File.Exists(link)) File.Delete(link); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        dynamic item = Shell().CreateShortcut(link);
        item.TargetPath = App(root);
        item.Arguments = location == Environment.SpecialFolder.Startup ? "--tray" : "";
        item.WorkingDirectory = root;
        item.Save();
        if (!OwnLink(location, root)) throw new IOException("Windows could not save the shortcut.");
    }
    void Register(string dir)
    {
        using var k = Registry.CurrentUser.CreateSubKey(key);
        k.SetValue("DisplayName", "HyperEmu");
        k.SetValue("DisplayVersion", Version);
        k.SetValue("Publisher", "Lesserkeyofsolomon / ArnavSharma");
        k.SetValue("InstallLocation", dir);
        k.SetValue("DisplayIcon", App(dir));
        k.SetValue("EstimatedSize", (int)(Size / 1024));
        k.SetValue("NoModify", 1);
        k.SetValue("NoRepair", 1);
        k.SetValue("UninstallString", "\"" + App(dir) + "\" --uninstall");
    }

    // Stage alongside the destination so all replacements stay on the same volume.
    internal async Task Install(string root, bool desktop, bool startup, Action<int,string> progress, CancellationToken token)
    {
        Validate(root);
        bool existing = Directory.Exists(root);
        bool upgrade = Registered != null;
        string stage = Path.Combine(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(root))!, ".HyperEmu-" + Guid.NewGuid().ToString("N"));
        var changes = new Stack<Action>();
        var choices = new[] { true, desktop, startup };
        var linkData = new Dictionary<string,byte[]?>();
        foreach (var location in Locations)
        {
            var link = Shortcut(location);
            if (File.Exists(link) && !OwnLink(location, root))
            {
                if (choices[Array.IndexOf(Locations, location)]) throw new IOException($"A different shortcut already exists in {location}. Keep it or choose another option.");
                continue;
            }
            linkData[link] = File.Exists(link) ? File.ReadAllBytes(link) : null;
        }
        progress(3,"Preparing your installation");
        Directory.CreateDirectory(stage);
        bool keepBackup = false;
        try
        {
            var temp = App(stage);
            await using (var src = File.OpenRead(Source))
            await using (var dest = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072, true))
            {
                byte[] block = new byte[524288];
                int last = 0;
                while (true)
                {
                    int n = await src.ReadAsync(block, token);
                    if (n == 0) break;
                    await dest.WriteAsync(block.AsMemory(0,n),token);
                    int pct = 5 + (int)(src.Position * 64 / src.Length);
                    if (pct != last) progress(last = pct, "Copying HyperEmu");
                }
            }
            progress(70,"Installing the launcher and app");
            await Task.Run(() => File.Copy(temp, ClientPath(stage)), token);
            foreach (var name in Notices)
            {
                using var file = File.Create(Path.Combine(stage, name));
                using var embedded = Resource(name);
                await embedded.CopyToAsync(file, token);
            }
            progress(74,"Checking installed files");
            var hashes = await Task.Run(() => Owned.Where(n => n != Record).ToDictionary(n => n, n => Hash(Path.Combine(stage,n))), token);
            if (hashes[Program] != hashes[Client] || hashes[Program] != await Task.Run(() => Hash(Source),token)) throw new IOException("File verification failed.");
            File.WriteAllText(Path.Combine(stage, Record), JsonSerializer.Serialize(new Receipt("HyperEmu.Windows", Version, hashes)));
            token.ThrowIfCancellationRequested();
            Validate(root);
            Directory.CreateDirectory(root);
            foreach(var name in Owned)
            {
                var target = Path.Combine(root,name);
                if (upgrade && File.Exists(target))
                {
                    var old = Path.Combine(stage,name+".old");
                    File.Move(target,old);
                    changes.Push(()=>File.Move(old,target));
                }
                File.Move(Path.Combine(stage,name),target);
                changes.Push(()=>File.Delete(target));
            }
            progress(90,"Creating shortcuts");
            foreach (var pair in linkData)
                changes.Push(()=>{ if (pair.Value == null) { if(File.Exists(pair.Key)) File.Delete(pair.Key); } else File.WriteAllBytes(pair.Key,pair.Value); });
            for (int i=0;i<Locations.Length;i++) Link(Locations[i],root,choices[i]);
            progress(97,"Registering with Windows");
            using var oldKey=Registry.CurrentUser.OpenSubKey(key);
            var backup=oldKey?.GetValueNames().ToDictionary(n=>n,n=>oldKey.GetValue(n)!);
            changes.Push(()=>{
                if (backup==null) Registry.CurrentUser.DeleteSubKey(key,false);
                else { using var restored = Registry.CurrentUser.CreateSubKey(key); foreach(var pair in backup) restored.SetValue(pair.Key,pair.Value); }
            });
            Register(root);
            progress(100,"Installation complete");
        }
        catch
        {
            while (changes.TryPop(out var undo)) try { undo(); } catch { keepBackup=true; }
            if (!existing && Directory.Exists(root) && !Directory.EnumerateFileSystemEntries(root).Any()) Directory.Delete(root);
            if(keepBackup) throw new IOException("Some files could not be restored. Backup location: "+stage);
            throw;
        }
        finally
        {
            if(!keepBackup) try
            {
                foreach(var name in Owned) { File.Delete(Path.Combine(stage,name)); File.Delete(Path.Combine(stage,name+".old")); }
                Directory.Delete(stage);
            } catch(IOException) { }
        }
    }
    internal void Remove(string root)
    {
        Validate(root,true);
        var receipt=Read(root);
        foreach (var name in Owned.Where(n=>n!=Record))
        {
            var file=Path.Combine(root,name);
            if (File.Exists(file) && (!receipt.Hashes.TryGetValue(name,out var h) || Hash(file)!=h))
                throw new IOException(name+" was modified. Move that file elsewhere before removal.");
        }
        foreach (var location in Locations) Link(location,root,false);
        foreach (var name in Owned) File.Delete(Path.Combine(root,name));
        Registry.CurrentUser.DeleteSubKey(key,false);
        if (!Directory.EnumerateFileSystemEntries(root).Any()) Directory.Delete(root);
    }
}
