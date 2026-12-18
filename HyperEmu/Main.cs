using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Windows.Shell;
partial class MainWindow : Window
{
    static Color C(string value) => (Color)ColorConverter.ConvertFromString(value);
    static SolidColorBrush Ink = new(), Soft = new(), Accent = new(), OnAccent = new(), Glass = new(), Pill = new(), Edge = new();
    static TextBlock T(string value, int size = 14, Brush? color = null) => new() { Text = value, FontSize = size, Foreground = color ?? Ink, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    static Button Btn(string label, Action click, bool active = false)
    {
        var b = new Button { Content = label, Height = 42, FontSize = 14, FontWeight = FontWeights.SemiBold, Padding = new Thickness(16, 0, 16, 0), Cursor = System.Windows.Input.Cursors.Hand };
        b.Template = (ControlTemplate)XamlReader.Parse("""
 <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button">
 <Border CornerRadius="12" BorderThickness="1" BorderBrush="#64FFFFFF" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}"><ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/></Border>
 <ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter Property="Opacity" Value=".78"/></Trigger><Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".55"/></Trigger></ControlTemplate.Triggers>
 </ControlTemplate>
 """);
        b.RenderTransformOrigin = new Point(.5, .5);
        var scale = new ScaleTransform(); b.RenderTransform = scale;
        void Animate(double size)
        {
            if (!SystemParameters.ClientAreaAnimation) return;
            var a = new System.Windows.Media.Animation.DoubleAnimation(size, TimeSpan.FromMilliseconds(125)) { EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut } };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, a); scale.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }
        b.MouseEnter += (_, _) => Animate(1.009); b.MouseLeave += (_, _) => Animate(1);
        b.PreviewMouseLeftButtonDown += (_, _) => Animate(.95); b.PreviewMouseLeftButtonUp += (_, _) => Animate(b.IsMouseOver ? 1.009 : 1);
        Paint(b, active); b.Click += (_, _) => click(); return b;
    }
    static void Paint(Button b, bool active) { b.Background = active ? Accent : Pill; b.Foreground = active ? OnAccent : Ink; }
    static DockPanel Row(UIElement l, UIElement r, int margin = 0)
    {
        var p = new DockPanel { Margin = new Thickness(0, margin, 0, 0) }; DockPanel.SetDock(r, Dock.Right); p.Children.Add(r); p.Children.Add(l); return p;
    }
    static Border Card(UIElement item) => new() { Child = item, Padding = new Thickness(20), Margin = new Thickness(0, 15, 0, 0), CornerRadius = new CornerRadius(19), Background = Glass, BorderBrush = Edge, BorderThickness = new Thickness(1) };
    static string themeFile = Component.Root + "/theme.txt", pref = Component.Root + "/output.txt";
    bool dark = File.Exists(themeFile) && File.ReadAllText(themeFile) == "dark", closing, busy;
    Grid backdrop = new();
    StackPanel home = new(), setup = new(), rows = new();
    TextBlock state = T("Emulation off", 14, Soft), info = T("Motion off", 14, Soft), note = T("", 14, Ink);
    Button theme, nav, refresh, start;
    Button[] modes = new Button[3];
    int index;
    string[] names = ["DualSense", "DualSense Edge", "Xbox 360"], types = ["dualsense", "dualsenseedge", "xbox360"];

    Pad pad = new();
    CancellationTokenSource? session;
    void Theme()
    {
        var palette = Aurora.Palette(dark);
        int k = 0; foreach (var b in new[] { Ink, Soft, Accent, OnAccent, Glass, Pill, Edge })
        {
            var next = C(palette[k++]); var previous = b.Color; b.Color = next;
            if (IsLoaded && !testing && SystemParameters.ClientAreaAnimation) b.BeginAnimation(SolidColorBrush.ColorProperty, new System.Windows.Media.Animation.ColorAnimation(previous, next, TimeSpan.FromMilliseconds(240)) { FillBehavior = System.Windows.Media.Animation.FillBehavior.Stop });
        }
        theme.Content = dark ? "☀" : "☾";
        backdrop.Background = Aurora.Wall(dark, true);
    }
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Contains("--preview")) { new Application().Run(new MainWindow(true)); return; }
        using var mutex = new Mutex(true, @"Local\HyperEmu.Single", out bool fresh);
        if (!fresh) { if (!args.Contains("--tray")) try { using var signal = EventWaitHandle.OpenExisting(@"Local\HyperEmu.Show"); signal.Set(); } catch (WaitHandleCannotBeOpenedException) { } return; }
        if (args.Contains("--test-controller")) { Tests.Controller(); return; }
        if (args.Contains("--test")) { Tests.Run(); return; }
        new Application().Run(new MainWindow(false));
    }
    MainWindow(bool preview)
    {
        testing = preview; opt = testing ? new Options() : Options.Load(); pad.Settings = opt; Title = "HyperEmu"; Width = 980; Height = 760; MinWidth = 685; MinHeight = 480; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowStyle = WindowStyle.None; WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new Thickness(5), CornerRadius = new CornerRadius(10), GlassFrameThickness = new Thickness(0) });
        FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI"); Content = backdrop;
        var outer = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var frame = new DockPanel { Margin = new Thickness(28, 22, 28, 4), MaxWidth = 1720 };
        backdrop.Children.Add(frame);
        scroller.Content = outer; scroller.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        var brand = Aurora.Brand(Ink, 24);
        for (int i = 0; i < tabs.Length; i++) { int id = i; var b = tabs[i] = Btn(new[] { "Controller", "Calibration", "Settings", "Credits" }[i], () => Section(id)); b.Margin = new Thickness(0, 0, 6, 0); strip.Children.Add(b); }
        nav = tabs[2]; theme = Btn("", () => SetMode(dark ? 1 : 2)); theme.ToolTip = "Switch theme"; theme.FontSize = 18;
        small = Btn("Compact", Compact);
        maximize = Btn("□", Maximize); maximize.FontSize = 20; System.Windows.Automation.AutomationProperties.SetName(maximize, "Maximize or restore");
        var tools = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var b in new[] { theme, small, Btn("−", () => WindowState = WindowState.Minimized), maximize, Btn("×", Close) })
        {
            b.Margin = new Thickness(6, 0, 0, 0); tools.Children.Add(b);
        }
        var header = titlebar = Row(brand, tools); header.Background = Brushes.Transparent; header.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) Maximize(); else if (WindowState == WindowState.Normal && e.LeftButton == System.Windows.Input.MouseButtonState.Pressed) DragMove(); };
        DockPanel.SetDock(header, Dock.Top); frame.Children.Add(header);
        strip.Margin = new Thickness(0, 12, 0, 0); DockPanel.SetDock(strip, Dock.Top); frame.Children.Add(strip);
        outer.Children.Add(home); outer.Children.Add(calibration); outer.Children.Add(setup); outer.Children.Add(credits); outer.Children.Add(mini);
        mini.Visibility = Visibility.Collapsed; miniStart = Btn("Start", ManualToggle, true);
        mini.Children.Add(Row(miniInfo, miniStart, 16)); if (!testing) opt.Appearance = Aurora.Mode(Component.Root, File.Exists(Component.Root + "/options.json") ? opt.Appearance : 2); Appearance();
        var view = new StackPanel();
        changeView = Btn("DualSense", SwitchModel); changeView.HorizontalAlignment = HorizontalAlignment.Left; changeView.ToolTip = "Switch preview model";
        view.Children.Add(Row(changeView, state));
        BuildStage(view); home.Children.Add(Card(view));
        var choices = new StackPanel();
        choices.Children.Add(Row(T("Virtual controller", 17), T("One output at a time", 13, Soft)));
        var grid = outputs = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new Thickness(0, 14, 0, 0) };
        for (int i = 0; i < 3; i++) { int j = i; var b = modes[i] = Btn(names[i], () => Select(j)); b.Margin = new Thickness(4, 4, 4, 4); grid.Children.Add(b); }
        choices.Children.Add(grid); home.Children.Add(choicePanel = Card(choices));
        Select(!preview && File.Exists(pref) ? Math.Max(0, Array.IndexOf(types, File.ReadAllText(pref))) : 0);
        start = Btn("Start emulation", ManualToggle, true); start.Width = 174;
        bottom = Row(summary, start, 5);
        home.Children.Add(connection = Card(bottom));
        BuildCalibration(); BuildSettings(); BuildCredits();
        refresh = Btn("Refresh", () => Check(false));
        setup.Children.Add(Row(T("Drivers & updates", 24), refresh, 0));
        setup.Children.Add(health);
        setup.Children.Add(SetupCredits());
        setup.Children.Add(rows);
        var actions = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new Thickness(0, 12, 0, 12) }; actions.Children.Add(Btn("Local diagnostics", () => System.Diagnostics.Process.Start("explorer.exe", "\"" + Component.Root + "\""))); actions.Children.Add(Btn("Roll back VIIPER", Rollback));
        ((Button)actions.Children[0]).Margin = new Thickness(0, 0, 6, 0);
        ((Button)actions.Children[1]).Margin = new Thickness(6, 0, 0, 0); setup.Children.Add(actions);
        setup.Children.Add(T("HyperEmu checks GitHub on launch. Updates download automatically for installed components. Approve driver changes in Windows.", 14, Soft));
        setup.Children.Add(T("Start hides the physical controller. It stays hidden after exit. Close other mappers and restart Playnite after first use.", 14, Soft));
        note.Margin = new Thickness(0, 3, 0, 6); DockPanel.SetDock(note, Dock.Bottom); frame.Children.Add(note); frame.Children.Add(scroller);
        PrepareLayout(); Section(0); Desktop();
        if (!preview || Environment.GetCommandLineArgs().Contains("--wide")) WindowState = WindowState.Maximized;
        Closing += (_, e) => { if (!testing && !quitting && opt.Tray) { e.Cancel = true; HideTray(); return; } wanted = false; ReleaseScene(); if (session != null) { closing = true; e.Cancel = true; session.Cancel(); } };
        Loaded += (_, _) => { if (preview) Dispatcher.InvokeAsync(Preview, DispatcherPriority.ApplicationIdle); else { if (Environment.GetCommandLineArgs().Contains("--tray")) HideTray(); else Reveal(outer); Check(true); } };
    }
    void Capture(string? name = null)
    {
        backdrop.UpdateLayout();
        var bmp = new RenderTargetBitmap((int)backdrop.ActualWidth, (int)backdrop.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(backdrop); var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bmp));
        using var file = File.Create(name ?? (dark ? "dark.png" : "preview.png")); png.Save(file);
    }
    void Page(bool show) => Section(show ? 2 : 0);
    void Select(int i) { if (IsLoaded && i != index && !testing && SystemParameters.ClientAreaAnimation) modes[i].BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(.56, 1, TimeSpan.FromMilliseconds(180)) { FillBehavior = System.Windows.Media.Animation.FillBehavior.Stop }); index = i; for (int j = 0; j < 3; j++) Paint(modes[j], j == i); }
    void Lock(bool value) { busy = value; refresh.IsEnabled = rows.IsEnabled = start.IsEnabled = !value; }
    async void Check(bool auto)
    {
        if (busy) return;
        Lock(true); note.Text = "Checking releases…"; rows.Children.Clear(); try { health.Text = await Task.Run(Pad.Health); } catch (Exception e) { health.Text = e.Message; }
        deviceHealth.Text = string.Join("   ·   ", Component.All.Select(c => c.Name + (c.Exists ? " ✓" : " missing"))) + "\n" + health.Text;
        var messages = new List<string>();
        foreach (var c in Component.All)
        {
            string val = c.Exists ? "Installed" : "Missing"; string action = c.Name == "VIIPER" ? "Install" : "Download";
            try
            {
                var local = c.Installed();
                await c.Check(); Options.Log(c.Name + " installed " + local + " available " + c.Tag);
                if (c.Exists && local < c.Latest && auto && session == null && (c.Name != "VIIPER" || !File.Exists(Component.Root + "/hold"))) { messages.Add(await c.Install()); local = c.Installed(); }
                val = (c.Exists ? "Installed " + local : "Missing") + "    /    Latest " + c.Tag;
                if (c.Exists) action = local < c.Latest ? "Update" : "Reinstall";
            }
            catch (Exception ex) { val += "    /    " + ex.Message; }
            DriverRow(c, val, action);
        }
        rows.Margin = new Thickness(0, 0, 0, 18);
        if (previousRun) { messages.Add("Recovered from an unclean exit. Check driver status."); previousRun = false; }
        note.Text = string.Join(" ", messages); Lock(false); AutoGames();
    }
    void Rollback()
    {
        if (session != null || busy) { Notify("Stop emulation and wait for updates to finish."); return; }
        try { Component.All[2].Restore(); Check(false); Notify("Restored previous VIIPER. Automatic replacement paused until manual update."); } catch (Exception e) { Notify(e.Message); }
    }
    async void Install(Component c)
    {
        if (session != null) { Notify("Stop emulation before changing drivers."); return; }
        Lock(true); note.Text = "Verifying " + c.Name + "…";
        try { note.Text = await c.Install(); }
        catch (Exception e) { note.Text = e.Message; }
        Lock(false); if (note.Text == "VIIPER ready.") Check(false);
    }
    async void Toggle()
    {
        if (session != null) { start.IsEnabled = false; state.Text = "Stopping…"; session.Cancel(); return; }
        if (Component.All.Any(c => !c.Exists)) { if (compact) Compact(); Page(true); _ = Dispatcher.InvokeAsync(scroller.ScrollToEnd); Notify("Install the missing drivers and refresh."); return; }
        if (busy) return; foreach (var b in modes) b.IsEnabled = false;
        start.Content = "Stop emulation"; note.Text = ""; session = new(); var token = session.Token;
        try
        {
            watch?.Cancel(); await watchTask; token.ThrowIfCancellationRequested();
            File.WriteAllText(pref, types[index]);
            await Task.Run(() => pad.Run(types[index], token, s => Dispatcher.Invoke(() => { state.Text = s; Options.Log(s); })));
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { Options.Log(e.Message); Notify(e.Message); blocked = true; if (e is IdleStop) { wanted = false; ReleaseScene(); Section(0); } }
        finally
        {
            session.Dispose(); session = null; start.IsEnabled = true; foreach (var b in modes) b.IsEnabled = true;
            Options.Log("Emulation ended"); state.Text = "Emulation off"; start.Content = "Start emulation"; if (closing) Close(); else if (model != null || pad.Calibrating) { pad.Center = true; BeginWatch(); }
        }
    }
}
