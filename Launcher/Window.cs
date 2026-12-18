using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Threading;
using System.IO;
using System.Diagnostics;
using Microsoft.Win32;
partial class Launcher : Window
{
    readonly Canvas page = new() { Width = 1120, Height = 650, ClipToBounds = true };
    readonly SolidColorBrush ink = new(), muted = new(), accent = new(), onAccent = new(), glass = new(), pill = new(), edge = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(7) };
    readonly Viewport3D stage = new() { Width = 656, Height = 559, IsHitTestVisible = false, Camera = new PerspectiveCamera(new(0, 0, 6), new(0, 0, -1), new(0, 1, 0), 51) };
    readonly Button[] dots = new Button[6];

    Button launch = null!, theme = null!, more = null!, settings = null!;
    TextBlock line1 = null!, line2 = null!, sub = null!, status = null!, version = null!, newsHead = null!, newsLink = null!;
    Border panel = null!, underline = null!;
    readonly bool preview;
    bool dark, paused, reduced, quick, busy, ready, update, loadedFeed;
    int mode, slide, tab;
    string manifest = "", notes = "Controller profiles, motion tracking and driver management.";
    Point? anchor;
    AxisAngleRotation3D? tilt;
    readonly (string a, string b, string c, int image)[] slides = [
    ("Your controller.","Your rules.","Play with a Controller on PC.",0),
 ("One controller.","More ways to play.","Use your DualShock 4 with virtual outputs.",2),
 ("Every move","in sync.","See your motion and fine-tune the gyro.",3),
 ("Switch to","Xbox.","Use Xbox 360 output for compatible games.",1),
 ("One input.","No duplicates.","Keep the physical controller hidden with HidHide.",2),
 ("Your setup.","Fine-tuned.","Adjust stick deadzones, vibration and light.",0)];
    static string Flag(string name) => Path.Combine(Updates.Config, name);
    bool testMotion;
    bool Motion => testMotion || !preview && !reduced && SystemParameters.ClientAreaAnimation;
#if INSTALLED
    const string Edition = "Installed edition";
#else
    const string Edition = "Portable edition";
    [STAThread]
    static void Main(string[] args)
    {
        try
        {
            if (args is ["--replace", var id, var name]) { Updates.Replace(int.Parse(id), name); return; }
            if (args is ["--verify-feed"]) { CheckFeed().GetAwaiter().GetResult(); return; }
            using var gate = new Mutex(true, @"Local\HyperEmu.Portable.Launcher", out bool own); if (!own) return;
            new Application().Run(new Launcher(args.Contains("--preview")));
        }
        catch (Exception e) { Environment.ExitCode = 1; if (args.Length > 0) File.WriteAllText("launcher-error.log", e.ToString()); else MessageBox.Show(e.Message, "HyperEmu"); }
    }
#endif
    T Put<T>(T item, double x, double y) where T : FrameworkElement
    {
        Canvas.SetLeft(item, x); Canvas.SetTop(item, y); page.Children.Add(item); return item;
    }
    TextBlock Text(string s, double x, double y, int size, Brush? color = null, FontWeight? weight = null) => Put(new TextBlock { Text = s, FontSize = size, Foreground = color ?? ink, FontWeight = weight ?? FontWeights.Normal }, x, y);
    Button Btn(string text, double x, double y, double w, double h, Action action, int size = 16, bool plain = false)
    {
        var b = Put(new Button { Content = text, Width = w, Height = h, Cursor = Cursors.Hand, FontSize = size, FontWeight = FontWeights.SemiBold, Foreground = ink, Background = plain ? Brushes.Transparent : pill, BorderBrush = plain ? Brushes.Transparent : edge }, x, y);
        b.Template = (ControlTemplate)XamlReader.Parse("""
 <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button">
 <Border CornerRadius="12" BorderThickness="1" BorderBrush="{TemplateBinding BorderBrush}" Background="{TemplateBinding Background}"><ContentPresenter VerticalAlignment="Center" HorizontalAlignment="Center"/></Border>
 <ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter Property="Opacity" Value=".78"/></Trigger><Trigger Property="IsPressed" Value="True"><Setter Property="Opacity" Value=".55"/></Trigger><Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".68"/></Trigger></ControlTemplate.Triggers>
 </ControlTemplate>
 """);
        b.Click += (_, _) => action(); return b;
    }
    Launcher(bool test)
    {
        preview = test; Title = "HyperEmu Launcher"; FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI");
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent;
        Width = Math.Min(1120, Math.Min(SystemParameters.WorkArea.Width - 16, (SystemParameters.WorkArea.Height - 16) * 1120 / 650)); Height = Width * 650 / 1120;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Content = new Viewbox { Child = page }; page.Clip = new RectangleGeometry(new Rect(0, 0, 1120, 650), 21, 21);
        mode = preview ? 2 : Aurora.Mode(Updates.Config); reduced = File.Exists(Flag("reduce")); quick = File.Exists(Flag("quick"));
        Put(stage, 453, 19);
        Put(Aurora.Brand(ink, 27), 36, 21);
        theme = Btn("", 919, 15, 40, 42, () => Mode(dark ? 1 : 2), 23, true); theme.ToolTip = "Switch theme";
        settings = Btn("⚙", 967, 15, 40, 42, () => Menu(true), 22, true); settings.ToolTip = "Settings";
        Btn("−", 1015, 15, 40, 42, () => WindowState = WindowState.Minimized, 24, true);
        Btn("×", 1063, 15, 40, 42, Close, 26, true);
        line1 = Text("", 38, 132, 61, ink, FontWeights.Bold); line2 = Text("", 38, 196, 61, accent, FontWeights.Bold); sub = Text("", 40, 278, 23);
        Btn("⌃", 1065, 174, 40, 36, () => Slide(slide - 1, -1), 21, true);
        for (int i = 0; i < 6; i++) { int n = i; var dot = dots[i] = Btn("", 1068, 209 + 28 * i, 34, 28, () => Slide(n, n < slide ? -1 : 1), 12, true); dot.ToolTip = slides[i].a + " " + slides[i].b; dot.Content = new Border { Width = 8, CornerRadius = new CornerRadius(4) }; }
        Btn("⌄", 1065, 378, 40, 36, () => Slide(slide + 1), 21, true);
        panel = Put(new Border { Width = 365, Height = 151, CornerRadius = new CornerRadius(18), Background = glass, BorderBrush = edge, BorderThickness = new Thickness(1) }, 36, 390);
        Btn("What’s new", 51, 392, 117, 45, () => Tab(0), 17, true);
        Btn("Updates", 175, 392, 92, 45, () => Tab(1), 17, true);
        Put(new Border { Width = 363, Height = 1, Background = edge }, 37, 437);
        underline = Put(new Border { Width = 110, Height = 3, Background = accent, CornerRadius = new CornerRadius(2) }, 55, 435);
        newsHead = Text("", 63, 455, 19, ink, FontWeights.SemiBold);
        var link = Btn("View changelog   ↗", 50, 484, 169, 41, () => { if (tab == 0) Menu(false, true); else _ = Check(); }, 16, true); link.Foreground = accent;
        newsLink = new TextBlock { Text = "View changelog   ↗" }; link.Content = newsLink;
        more = Btn("•••", 770, 489, 56, 55, () => Menu(false)); more.ToolTip = "Manage " + Edition;
        launch = Btn("▶   Launch HyperEmu", 838, 489, 250, 55, Run, 20); launch.Foreground = onAccent; launch.Background = accent;
        Put(new Border { Background = glass, BorderBrush = edge, BorderThickness = new Thickness(0, 1, 0, 0), Width = 1120, Height = 58 }, 0, 592);
        Text("▱   " + Edition, 37, 607, 17, ink, FontWeights.Medium);
        status = Text("Checking GitHub…", 285, 608, 16, ink); status.Width = 700; status.TextAlignment = TextAlignment.Right; status.TextTrimming = TextTrimming.CharacterEllipsis;
        version = Text("·   v" + Updates.VersionText, 1001, 608, 16, muted);
        Put(new Border { Width = 1120, Height = 650, BorderBrush = edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(21), IsHitTestVisible = false }, 0, 0);
        StylePage(); Slide(0); Tab(0);
        timer.Tick += (_, _) => Slide(slide + 1); StateChanged += (_, _) => Clock();
        MouseWheel += (_, e) => Slide(slide + (e.Delta < 0 ? 1 : -1), e.Delta < 0 ? 1 : -1);
        KeyDown += (_, e) => { if (e.Key == Key.Down) Slide(slide + 1); if (e.Key == Key.Up) Slide(slide - 1, -1); if (e.Key == Key.Space && !e.Handled && Keyboard.FocusedElement is not Button) { paused = !paused; Clock(); } };
        page.MouseLeftButtonDown += (_, e) => { var p = e.GetPosition(page); if (p.Y < 86) DragMove(); else { anchor = p; page.CaptureMouse(); } };
        page.MouseLeftButtonUp += (_, e) => { if (anchor is { } p) { var dy = e.GetPosition(page).Y - p.Y; if (Math.Abs(dy) > 35) Slide(slide + (dy < 0 ? 1 : -1), dy < 0 ? 1 : -1); } anchor = null; page.ReleaseMouseCapture(); };
        page.MouseMove += (_, e) =>
        {
            var p = e.GetPosition(page); bool over = p.X > 500 && p.Y > 80 && p.Y < 482;
            if (hover != over) { hover = over; Clock(); }
            if (Motion && tilt != null && over) tilt.Angle = Math.Clamp((p.X - 770) / 36, -7, 7);
        };
        page.MouseLeave += (_, _) => { hover = false; Clock(); };
        Loaded += async (_, _) => { if (preview) { Preview(); return; } SystemEvents.UserPreferenceChanged += Preference; await Check(true); };
        Closing += (_, e) => { if (busy) e.Cancel = true; };
        Closed += (_, _) => { timer.Stop(); SystemEvents.UserPreferenceChanged -= Preference; };
    }
    bool hover;
    void Preference(object sender, UserPreferenceChangedEventArgs args) { if (mode == 0) Dispatcher.InvokeAsync(StylePage); }
    void Clock() { if (Motion && !paused && !hover && WindowState != WindowState.Minimized) timer.Start(); else timer.Stop(); }
    void StylePage()
    {
        dark = Aurora.Dark(mode); int i = 0; var colors = Aurora.Palette(dark); foreach (var b in new[] { ink, muted, accent, onAccent, glass, pill, edge }) b.Color = Aurora.ColorOf(colors[i++]);
        page.Background = Aurora.Wall(dark); theme.Content = dark ? "☀" : "☾";
    }
    void Mode(int n) { mode = n; StylePage(); Try(() => Aurora.Save(Updates.Config, n)); }
    void Tab(int n)
    {
        tab = n; Canvas.SetLeft(underline, n == 0 ? 55 : 177); underline.Width = n == 0 ? 110 : 87;
        newsHead.Text = n == 0 ? "HyperEmu " + Updates.VersionText : loadedFeed ? "Available   ·   " + Updates.Verify(manifest).Version : "Update status";
        newsLink.Text = n == 0 ? "View changelog   ↗" : "Check again   ↻";
    }
    static DoubleAnimation Flow(double from, double to, int ms = 730) => new(from, to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }, FillBehavior = FillBehavior.Stop };
    void Slide(int index, int dir = 1)
    {
        timer.Stop(); Clock(); slide = (index + 6) % 6; var s = slides[slide];
        line1.Text = s.a; line2.Text = s.b; line2.FontSize = s.b.Length > 14 ? 49 : 61; line1.FontSize = s.a.Length > 14 ? 57 : 61; sub.Text = s.c; sub.FontSize = s.c.Length > 35 ? 19 : 23;
        for (int i = 0; i < 6; i++) { var mark = (Border)dots[i].Content; mark.Height = slide == i ? 23 : 7; mark.Background = slide == i ? accent : muted; mark.Opacity = slide == i ? 1 : .6; }
        bool flow = Motion && stage.Children.Count > 0;
        if (stage.Children.Count > 1) stage.Children.RemoveAt(0);
        if (!flow) stage.Children.Clear();
        else
        {
            var old = stage.Children[0]; var exit = new TranslateTransform3D(0, -dir * 5.7, 0); old.Transform = exit;
            var leave = Flow(0, exit.OffsetY); leave.Completed += (_, _) => stage.Children.Remove(old); exit.BeginAnimation(TranslateTransform3D.OffsetYProperty, leave);
            foreach (var t in new[] { line1, line2, sub }) { var move = new TranslateTransform(); t.RenderTransform = move; move.BeginAnimation(TranslateTransform.YProperty, Flow(dir * 28, 0, 475)); t.BeginAnimation(OpacityProperty, Flow(0, 1, 435)); }
        }
        var mesh = new MeshGeometry3D { Positions = new() { new(-2.46, -2.26, 0), new(2.46, -2.26, 0), new(2.46, 2.26, 0), new(-2.46, 2.26, 0) }, TextureCoordinates = new() { new(0, 1), new(1, 1), new(1, 0), new(0, 0) }, TriangleIndices = new() { 0, 1, 2, 0, 2, 3 } };
        var art = new ImageBrush(Aurora.Pad(s.image)); var model = new GeometryModel3D(mesh, new DiffuseMaterial(art));
        var offset = new TranslateTransform3D(); tilt = new AxisAngleRotation3D(new(0, 1, 0), 0);
        var pitch = new AxisAngleRotation3D(new(1, 0, 0), 0);
        var pose = new Transform3DGroup(); pose.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new(0, 0, 1), new[] { 0d, -9, 12, 6, 8, -7 }[slide])));
        pose.Children.Add(new RotateTransform3D(tilt)); pose.Children.Add(new RotateTransform3D(pitch)); model.Transform = pose;
        if(s.image==2)pose.Children.Add(new ScaleTransform3D(.92,.91,1));
        var lit = new Model3DGroup(); lit.Children.Add(new AmbientLight(Colors.White)); lit.Children.Add(model); stage.Children.Add(new ModelVisual3D { Content = lit, Transform = offset });
        if (flow) { offset.BeginAnimation(TranslateTransform3D.OffsetYProperty, Flow(dir * 5.7, 0)); offset.BeginAnimation(TranslateTransform3D.OffsetZProperty, Flow(-2, 0)); pitch.BeginAnimation(AxisAngleRotation3D.AngleProperty, Flow(dir * 35, 0)); }
    }
    async void Preview()
    {
        status.Text = "✓   Up to date";
        foreach (int n in new[] { 0, 1, 2, 4, 5, 3, 0 })
        {
            Slide(n); if (n == 3) { mode = 1; StylePage(); }
            page.UpdateLayout();
            var bmp = new RenderTargetBitmap(1120, 650, 96, 96, PixelFormats.Pbgra32); bmp.Render(page); var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bmp));
            using var output = File.Create($"Launcher-{mode}-{n}.png"); png.Save(output);
        }
        foreach (int appearance in new[] { 1, 2 })
        {
            mode = appearance; StylePage();
            for (int i = 0; i < 3; i++)
            {
                var menu = BuildMenu(i == 1, i == 2);
                menu.Measure(new Size(420, 500));
                menu.Arrange(new Rect(menu.DesiredSize));
                menu.UpdateLayout();
                var image = new RenderTargetBitmap((int)Math.Ceiling(menu.ActualWidth), (int)Math.Ceiling(menu.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                image.Render(menu);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(image));
                using var file = File.Create($"Menu-{appearance}-{i}.png");
                encoder.Save(file);
            }
        }
        if(Environment.GetCommandLineArgs().Contains("--flow-test")){
            testMotion=true; paused=true;
            for(int i=1;i<=6;i++){
                Slide(i); await Task.Delay(950);
                if(stage.Children.Count!=1||slide!=i%6){Environment.ExitCode=1;break;}
            }
        }
        Close();
    }
}
