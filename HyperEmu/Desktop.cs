using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Diagnostics;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
partial class MainWindow
{
    Forms.NotifyIcon? tray;
    bool quitting, automatic, blocked, previousRun;
    string marker = Component.Root + "/running";
    string signal = Component.Root + "/playnite.active";
    static string plugin = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\Playnite\Extensions\HyperEmu_754fd940-c31c-40da-9a28-24099c212b83";
    DispatcherTimer pulse = new() { Interval = TimeSpan.FromSeconds(2) };
    DispatcherTimer meters = new() { Interval = TimeSpan.FromMilliseconds(50) };
    void Appearance()
    {
        if (opt.Appearance == 0) dark = (int?)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) == 0;
        else dark = opt.Appearance == 2;
        Theme();
    }
    void AppearanceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (opt.Appearance == 0) Dispatcher.InvokeAsync(Appearance);
    }
    void Compact()
    {
        if (full) Fullscreen();
        compact = !compact;
        if (compact)
        {
            previous = WindowState == WindowState.Normal ? new Rect(Left, Top, ActualWidth, ActualHeight) : RestoreBounds; before = WindowState; WindowState = WindowState.Normal; MinWidth = 390; MinHeight = 152;
            Width = 552; Height = 174; Section(0); home.Visibility = Visibility.Collapsed; SyncMotion();
        }
        else
        {
            Width = previous.Width; Height = previous.Height; MinWidth = 685; MinHeight = 480;
            WindowState = before; Section(0);
        }
        strip.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        mini.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;
        theme.Visibility = compact ? Visibility.Collapsed : Visibility.Visible; small.Content = compact ? "Expand" : "Compact"; ReadMeters();
    }
    StackPanel mini = new();

    Border choicePanel = null!;
    DockPanel bottom = null!, titlebar = null!;
    void Fullscreen()
    {
        if (compact) return; full = !full;
        if (full) { before = WindowState; WindowState = WindowState.Maximized; }
        else WindowState = before;
        foreach (var e in new UIElement[] { titlebar, strip, choicePanel, connection }) e.Visibility = full ? Visibility.Collapsed : Visibility.Visible;
        expand.Content = full ? "Exit" : "⛶"; ArrangePages(); LayoutStage();
    }
    void HideTray()
    {
        Hide(); SyncMotion(); meters.Stop(); watch?.Cancel();
    }
    void ShowApp()
    {
        Show(); WindowState = compact ? WindowState.Normal : WindowState.Maximized; Activate(); SyncMotion();
        if (section == 1) { meters.Start(); if (session == null) BeginWatch(); }
    }
    void ExitApp() { quitting = true; Close(); }
    void Notify(string message)
    {
        if (tray != null) tray.ShowBalloonTip(4500, "HyperEmu", message, Forms.ToolTipIcon.Info);
        note.Text = message;
    }
    void Desktop()
    {
        if (testing) return;
        previousRun = File.Exists(marker); File.WriteAllText(marker, DateTime.UtcNow.ToString("O"));
        if (opt.Bounds is [var x, var y, var w, var h] && w >= 685 && h >= 480 && x + 120 < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth && x >= SystemParameters.VirtualScreenLeft && y >= SystemParameters.VirtualScreenTop && y + 80 < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight)
        {
            WindowStartupLocation = WindowStartupLocation.Manual; Left = x; Top = y; Width = w; Height = h;
        }
        var signalShow = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\HyperEmu.Show");
        var showRegistration = ThreadPool.RegisterWaitForSingleObject(signalShow, (_, _) => Dispatcher.InvokeAsync(ShowApp), null, -1, false);
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Show HyperEmu", null, (_, _) => ShowApp());
        menu.Items.Add("Start / stop emulation", null, (_, _) => ManualToggle());
        menu.Items.Add("Exit", null, (_, _) => ExitApp());
        tray = new Forms.NotifyIcon { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!), Text = "HyperEmu", ContextMenuStrip = menu, Visible = true };
        tray.DoubleClick += (_, _) => ShowApp();
        pad.Low = n => Dispatcher.InvokeAsync(() => Notify($"Controller battery at or below {n}%"));
        SystemEvents.UserPreferenceChanged += AppearanceChanged;
        pulse.Tick += (_, _) => { if (IsVisible && WindowState != WindowState.Minimized) ReadMeters(); AutoGames(); };
        meters.Tick += (_, _) => ReadMeters();
        Activated += (_, _) => { var mode = Aurora.Mode(Component.Root, opt.Appearance); if (mode != opt.Appearance) { opt.Appearance = mode; appearance.Content = labels[mode]; Appearance(); } };
        pulse.Start();
        PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape && full) Fullscreen(); };
        StateChanged += (_, _) =>
        {
            if (section == 1)
            {
                if (WindowState == WindowState.Minimized) { meters.Stop(); watch?.Cancel(); }
                else { meters.Start(); if (session == null) BeginWatch(); }
            }
        };
        SessionEndingHook();
        Closed += (_, _) =>
        {
            showRegistration.Unregister(null); signalShow.Dispose(); pulse.Stop(); meters.Stop(); SystemEvents.UserPreferenceChanged -= AppearanceChanged;
            var rect = compact ? previous : RestoreBounds;
            if (rect.Width > 0 && !rect.IsEmpty) opt.Bounds = [rect.Left, rect.Top, rect.Width, rect.Height];
            Save(); tray.Visible = false; tray.Dispose(); menu.Dispose();
            try { File.Delete(marker); } catch (IOException) { }
        };
    }
    void SessionEndingHook() { Application.Current.SessionEnding += (_, _) => quitting = true; }
    void ManualToggle() { if (busy && session == null) return; automatic = false; blocked = true; Toggle(); }
    void AutoGames()
    {
        if (testing || busy || closing || quitting) return;
        int desired = -1;
        if (opt.Playnite && File.Exists(signal))
        {
            using var desktop = new Processes("Playnite.DesktopApp");
            using var fs = new Processes("Playnite.FullscreenApp");
            if (desktop.Items.Length + fs.Items.Length > 0) desired = index;
            else try { File.Delete(signal); } catch (IOException) { }
        }
        foreach (var game in opt.Games)
        {
            using var list = new Processes(System.IO.Path.GetFileNameWithoutExtension(game.ProcessName));
            if (list.Items.Any(p => Matches(p, game.ProcessName))) { desired = game.Output; break; }
        }
        if (desired < 0)
        {
            blocked = false;
            if (automatic && session != null) { automatic = false; Toggle(); }
            return;
        }
        if (blocked || session != null && !automatic) return;
        if (session != null && desired != index) { session.Cancel(); return; }
        if (session != null || !Component.All.All(c => c.Exists)) return;
        Select(desired); automatic = true; Toggle();
    }
    static bool Matches(Process p, string path) { try { return string.Equals(p.MainModule?.FileName, path, StringComparison.OrdinalIgnoreCase); } catch { return false; } }
    sealed class Processes(string name) : IDisposable
    {
        public Process[] Items = Process.GetProcessesByName(name);
        public void Dispose() { foreach (var p in Items) p.Dispose(); }
    }
    void Playnite(bool enable)
    {
        try
        {
            var file = plugin + "/HyperEmu.psm1";
            if (enable)
            {
                Directory.CreateDirectory(plugin);
                File.WriteAllText(plugin + "/extension.yaml", "Id: HyperEmu_754fd940-c31c-40da-9a28-24099c212b83\nName: HyperEmu\nAuthor: Lesserkeyofsolomon/ArnavSharma\nVersion: 2.1\nModule: HyperEmu.psm1\nType: Script\n");
                File.WriteAllText(file, @"function OnGameStarting {
 $path=Join-Path $env:LOCALAPPDATA 'HyperEmu\playnite.active'
 [IO.File]::WriteAllText($path,'active')
 if(-not (Get-Process -Name HyperEmu -ErrorAction SilentlyContinue)){
 Start-Process -FilePath '" + StartupTarget.Replace("'", "''") + @"' -ArgumentList '--tray'
 }
}
function OnGameStopped {
 $path=Join-Path $env:LOCALAPPDATA 'HyperEmu\playnite.active'
 if(Test-Path -LiteralPath $path){Remove-Item -LiteralPath $path}
}
function OnApplicationStopped { OnGameStopped }
");
            }
            else { File.Delete(file); File.Delete(plugin + "/extension.yaml"); File.Delete(signal); }
            opt.Playnite = enable; Notify("Restart Playnite to apply the integration change.");
        }
        catch (Exception e) { Notify(e.Message); }
    }
    static string StartupTarget =>
#if INSTALLED
        Installation.App(AppContext.BaseDirectory);
#else
        Environment.ProcessPath!;
#endif
    static string shortcut = Environment.GetFolderPath(Environment.SpecialFolder.Startup) + @"\HyperEmu.lnk";
    bool StartupEnabled()
    {
        if(!File.Exists(shortcut))return false;
        try
        {
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
            string target=shell.CreateShortcut(shortcut).TargetPath;
            return string.Equals(target,StartupTarget,StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }
    void Startup(bool on)
    {
        try
        {
            if (File.Exists(shortcut) && !StartupEnabled()) throw new IOException("Another HyperEmu edition owns this startup shortcut.");
            if (!on) { if(File.Exists(shortcut))File.Delete(shortcut); return; }
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(shortcut)!);
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
            dynamic link = shell.CreateShortcut(shortcut);
            link.TargetPath = StartupTarget; link.Arguments = "--tray"; link.WorkingDirectory = AppContext.BaseDirectory; link.Save();
        }
        catch (Exception e) { Notify(e.Message); }
    }
}
