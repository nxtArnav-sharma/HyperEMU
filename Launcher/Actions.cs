using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
partial class Launcher
{
    void Try(Action f) { try { f(); } catch (Exception e) { Status(e.Message); } }
    void Status(string text) { status.Text = text; status.ToolTip = text; }
#if !INSTALLED
    void Buttons()
    {
        if (Updates.Running) Status("HyperEmu is running. Exit from the tray before updating.");
        launch.IsEnabled = !busy && (ready || loadedFeed || Updates.Running);
        launch.Content = Updates.Running ? "Open HyperEmu" : update ? "Update HyperEmu" : ready ? "▶   Launch HyperEmu" : File.Exists(Updates.Exe) ? "Repair HyperEmu" : "Download HyperEmu";
    }
    async Task Check(bool auto = false)
    {
        if (busy) return;
        loadedFeed = update = ready = false; busy = true; launch.IsEnabled = false; Status("Checking GitHub…");
        try
        {
            Updates.Recover();
            if (Directory.Exists(Updates.App))
            {
                try { await Task.Run(() => Updates.Validate(Updates.App)); ready = true; } catch { Status("Local verification failed"); }
            }
            manifest = await Updates.Check(); loadedFeed = true; var p = Updates.Verify(manifest); notes = p.Notes;
            update = Updates.Hash(Updates.Self) != p.Launcher || ready && Updates.Local(Updates.App).App != p.App;
            Status(update ? "Update available   ·   " + p.Version : ready ? "✓   Up to date" : File.Exists(Updates.Exe) ? "Repair needed" : "Ready to download");
        }
        catch (Exception e) { Status(e is System.Net.Http.HttpRequestException or OperationCanceledException ? ready ? "Offline   ·   Verified local build" : "Offline   ·   Connect to download" : e.Message); }
        finally { busy = false; Buttons(); Tab(tab); }
        if (quick && auto && ready && !update && !Updates.Running) Open();
    }
    void Open()
    {
        Try(() =>
        {
            if (Updates.Running) { using var signal = EventWaitHandle.OpenExisting(@"Local\HyperEmu.Show"); signal.Set(); }
            else { Updates.Validate(Updates.App); Process.Start(new ProcessStartInfo(Updates.Exe) { WorkingDirectory = Updates.App }); }
            Close();
        });
    }
    async void Run()
    {
        if (busy) return;
        if (!Updates.Running && launch.Content?.ToString() == "Open HyperEmu") { await Check(); return; }
        if (Updates.Running || ready && !update) { Open(); return; }
        if (!loadedFeed) { await Check(); return; }
        busy = true; launch.IsEnabled = false;
        try
        {
            var p = Updates.Verify(manifest);
            void Progress(int n) => launch.Content = $"Downloading   {n}%";
            if (Updates.Hash(Updates.Self) != p.Launcher)
            {
                Status("Updating launcher…"); var f = await Updates.Download("HyperEmu.Launcher.exe", p.Launcher, Progress);
                Updates.SelfUpdate(manifest, f); busy = false; Close(); return;
            }
            Status("Downloading HyperEmu…"); var zip = await Updates.Download("HyperEmu.zip", p.App, Progress);
            launch.Content = "Verifying…"; var stage = await Task.Run(() => Updates.Prepare(manifest, zip)); Updates.Switch(stage); File.Delete(zip);
            ready = true; update = false; Status("✓   Up to date");
        }
        catch (Exception e) { Status(e.Message); }
        finally { busy = false; Buttons(); }
    }
#endif
    void Menu(bool prefs, bool changelog = false) => BuildMenu(prefs, changelog).IsOpen = true;

    ContextMenu BuildMenu(bool prefs, bool changelog)
    {
        var menu = new ContextMenu { PlacementTarget = prefs ? settings : more, Placement = PlacementMode.Bottom, Background = Aurora.Brush(dark ? "#302738" : "#FFF8FF"), Foreground = ink, BorderBrush = edge, Padding = new Thickness(7) };
        // Use one continuous background, without the system menu's icon gutter.
        menu.VerticalOffset = 6;
        menu.FontSize = 14;
        menu.Template = (ControlTemplate)XamlReader.Parse("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="ContextMenu">
              <Border Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}"
                      BorderThickness="1" CornerRadius="14" Padding="{TemplateBinding Padding}" SnapsToDevicePixels="True">
                <ScrollViewer VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled">
                  <ItemsPresenter KeyboardNavigation.DirectionalNavigation="Cycle"/>
                </ScrollViewer>
              </Border>
            </ControlTemplate>
            """);
        var itemTemplate = (ControlTemplate)XamlReader.Parse("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="MenuItem">
              <Border Name="Row" Background="Transparent" CornerRadius="8" Padding="{TemplateBinding Padding}">
                <ContentPresenter ContentSource="Header" VerticalAlignment="Center" RecognizesAccessKey="True"/>
              </Border>
              <ControlTemplate.Triggers>
                <Trigger Property="IsHighlighted" Value="True">
                  <Setter TargetName="Row" Property="Background" Value="#448F65C8"/>
                </Trigger>
                <Trigger Property="IsEnabled" Value="False">
                  <Setter TargetName="Row" Property="Opacity" Value=".52"/>
                </Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """);
        void Item(string label, Action action, bool enabled = true)
        {
            var b = new MenuItem { Header = label, IsEnabled = enabled, Template = itemTemplate,
                Foreground = ink, Padding = new Thickness(12, 8, 12, 8) };
            b.Click += (_, _) => Try(action);
            menu.Items.Add(b);
        }
        void Toggle(string key, bool value) { Directory.CreateDirectory(Updates.Config); if (value) File.WriteAllText(Flag(key), "1"); else File.Delete(Flag(key)); }
        if (changelog)
        {
            menu.PlacementTarget = newsLink; menu.Items.Add(new MenuItem { Template = itemTemplate, Focusable = false, IsHitTestVisible = false, Header = new TextBlock { Text = notes, Width = 285, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8), Foreground = ink } }); Item("Copy GitHub link", () => Clipboard.SetText("https://github.com/nxtArnav-sharma/HyperEMU"));
        }
        else if (prefs)
        {
            Item("Follow Windows theme", () => Mode(0)); Item("Obsidian dark", () => Mode(2)); Item("Porcelain light", () => Mode(1));
            Item((quick ? "✓   " : "") + "Quick launch", () => Toggle("quick", quick = !quick));
            Item((reduced ? "✓   " : "") + "Reduce motion", () => { Toggle("reduce", reduced = !reduced); Clock(); });
            Item(paused ? "Resume showcase" : "Pause showcase", () => { paused = !paused; Clock(); });
#if !INSTALLED
            Item("Import previous settings", () =>
            {
                if (Updates.Running) throw new IOException("Exit HyperEmu from the tray first.");
                var old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HyperEmu");
                Directory.CreateDirectory(Updates.Config);
                foreach (var name in new[] { "options.json", "output.txt" }) { var src = Path.Combine(old, name); if (File.Exists(src) && !File.Exists(Flag(name))) File.Copy(src, Flag(name)); }
                Status("Imported available settings without replacing existing files.");
            });
#endif
        }
        else
        {
#if INSTALLED
            Item("Copy installation folder path", () => Clipboard.SetText(Updates.Root));
            Item("Verify files and check updates", () => _ = Check(), !busy);
            Item("Launch current version", Open, ready && !busy);
            Item("Repair installation", Repair, !busy && !Updates.Running);
#else
            Item("Copy portable folder path", () => Clipboard.SetText(Updates.Root));
            Item("Verify files and check updates", () => _ = Check(), !busy);
            Item("Launch current version", Open, !busy && ready);
            Item("Repair app", () => { ready = false; Run(); }, loadedFeed && !busy && !Updates.Running);
            Item("Roll back app", () => { Updates.Switch(Updates.Previous); quick = false; Toggle("quick", false); _ = Check(); }, !busy && Directory.Exists(Updates.Previous) && !Updates.Running);
#endif
        }
        return menu;
    }
#if !INSTALLED
    static async Task CheckFeed()
    {
        var json = await Updates.Check(); var p = Updates.Verify(json); var launcher = await Updates.Download("HyperEmu.Launcher.exe", p.Launcher, _ => { });
        if (Updates.Hash(Updates.Self) != Updates.Hash(launcher)) throw new Exception("Launcher mismatch");
        var zip = await Updates.Download("HyperEmu.zip", p.App, _ => { });
        var a = Updates.Prepare(json, zip); Updates.Validate(a);
        File.WriteAllText("feed-test.txt", "Verified " + p.Version + " from " + p.Source);
    }
#endif
}
