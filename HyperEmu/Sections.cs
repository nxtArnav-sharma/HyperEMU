using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Diagnostics;
using Microsoft.Win32;

partial class MainWindow
{
    Options opt = new();
    StackPanel calibration = new(), profiles = new(), strip = new() { Orientation = Orientation.Horizontal };
    Button[] tabs = new Button[4];
    Button small = null!, expand = null!, changeView = null!, miniStart = null!;
    TextBlock meter = T("Connect a DualShock 4", 14, Soft), health = T("", 14, Soft), summary = T("Offline", 14, Soft), miniInfo = T("Offline", 14, Soft), lightText = T(""), calMsg = T("", 14, Soft);
    Grid[] sticks = [new(), new()];
    Ellipse[] dots = [new(), new()];
    Border[] zones = [new(), new()];
    Slider[] dead = new Slider[2];
    readonly ScrollViewer scroller = new();
    int section;
    bool compact, full;
    Rect previous;
    WindowState before;
    static string[] models = ["DualSense", "Xbox", "DualShock 4"];
    static StackPanel Block(Panel panel, string label)
    {
        var body = new StackPanel();
        var heading = T(label, 17); heading.FontWeight = FontWeights.SemiBold;
        body.Children.Add(heading); panel.Children.Add(Card(body)); return body;
    }
    Button Choice(Panel body, string label, string[] values, int value, Action<int> change)
    {
        Button b = null!;
        b = Btn(values[value], () => { value = (value + 1) % values.Length; b.Content = values[value]; change(value); Save(); });
        body.Children.Add(Row(T(label), b, 9)); return b;
    }
    Slider Range(Panel body, string label, int value, int max, Action<int> change)
    {
        var grid = new Grid { Width = 224, Height = 34 };
        var text = T(value + "%", 13, Soft); text.HorizontalAlignment = HorizontalAlignment.Right;
        var slider = new Slider { Maximum = max, Value = value, SmallChange = 1, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 46, 0) };
        slider.ValueChanged += (_, _) => { text.Text = (int)slider.Value + "%"; change((int)slider.Value); };
        slider.LostMouseCapture += (_, _) => Save(); slider.LostKeyboardFocus += (_, _) => Save();
        grid.Children.Add(slider); grid.Children.Add(text); body.Children.Add(Row(T(label), grid, 4)); return slider;
    }
    void Save() { if (testing) return; try { opt.Save(); } catch (Exception ex) { note.Text = ex.Message; } }
    void Section(int id)
    {
        section = id; scroller.ScrollToTop();
        var panels = new[] { home, calibration, setup, credits };
        for (int i = 0; i < panels.Length; i++) { panels[i].Visibility = i == id ? Visibility.Visible : Visibility.Collapsed; Paint(tabs[i], i == id); }
        if (IsLoaded && !testing)
        {
            SyncMotion();
            if (id == 1) { meters.Start(); pad.Calibrating = true; if (session == null) BeginWatch(); }
            else { meters.Stop(); pad.Calibrating = false; if (scene == null) watch?.Cancel(); }
            Reveal(panels[id]);
        }
    }
    void BuildCalibration()
    {
        var box = Block(calibration, "Stick calibration");
        var grid = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
        for (int i = 0; i < 2; i++)
        {
            var g = sticks[i]; g.Width = g.Height = 128; g.Margin = new Thickness(0, 12, 0, 8);
            g.Children.Add(new Ellipse { Fill = Glass, Stroke = Edge, StrokeThickness = 2 });
            foreach (bool horizontal in new[] { true, false }) g.Children.Add(new Border { Width = horizontal ? 124 : 1, Height = horizontal ? 1 : 124, Background = Edge });
            g.Children.Add(zones[i] = new Border { Background = Accent, Opacity = .18, CornerRadius = new CornerRadius(80) });
            g.Children.Add(dots[i] = new Ellipse { Width = 12, Height = 12, Fill = Accent, Stroke = Edge });
            grid.Children.Add(g);
        }
        box.Children.Add(grid);
        dead[0] = Range(box, "Left deadzone", opt.Left, 40, x => opt.Left = x);
        dead[1] = Range(box, "Right deadzone", opt.Right, 40, x => opt.Right = x);
        box.Children.Add(Row(meter, Btn("Center sticks", () => Calibrate(false)), 8));
        box.Children.Add(calMsg);
        var gyro = Block(calibration, "Motion and vibration");
        Range(gyro, "Gyro smoothing", opt.Smooth, 100, x => opt.Smooth = x);
        gyro.Children.Add(Row(T("Lay the controller flat and still.", 14, Soft), Btn("Calibrate gyro", () => Calibrate(true)), 4));
        Range(gyro, "Heavy motor", opt.Heavy, 100, x => opt.Heavy = x);
        Range(gyro, "Light motor", opt.Fast, 100, x => opt.Fast = x);
        var tests = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (int which in new[] { 0, 1 })
        {
            var b = Btn(which == 0 ? "Test heavy" : "Test light", () =>
            {
                if (pad.Stats == null) { calMsg.Text = "Connect the controller first."; return; }
                Interlocked.Exchange(ref pad.MotorUntil, Environment.TickCount64 + 450);
                pad.TestMotor = which == 0 ? (opt.Heavy * 255 / 100) << 8 : opt.Fast * 255 / 100;
            }); b.Margin = new Thickness(6, 0, 0, 0); tests.Children.Add(b);
        }
        gyro.Children.Add(Row(T("450 ms pulse", 13, Soft), tests, 8));
        var light = Block(calibration, "Lightbar");
        Choice(light, "Color", ["Battery", "Apricot", "Violet", "Rose", "Blue", "White", "Off"], opt.Light, x => opt.Light = x);
        Range(light, "Brightness", opt.Brightness, 100, x => opt.Brightness = x);
    }
    bool sampling;
    async void Calibrate(bool gyro)
    {
        if (sampling) return; sampling = true;
        try
        {
            var avg = new double[gyro ? 3 : 4]; int count = 0; long stamp = -1;
            calMsg.Text = gyro ? "Keep controller still…" : "Release both sticks…";
            for (int i = 0; i < 30; i++)
            {
                await Task.Delay(42);
                if (!pad.Calibrating) { calMsg.Text = ""; return; }
                var s = pad.Stats; if (s == null || s.Time == stamp) continue; stamp = s.Time;
                for (int j = 0; j < avg.Length; j++)
                {
                    int n = gyro ? BitConverter.ToInt16(s.Raw, 13 + j * 2) : s.Raw[1 + j];
                    if (Math.Abs(n - (gyro ? 0 : 128)) > (gyro ? 150 : 32)) { calMsg.Text = "Movement detected. Try again."; return; }
                    avg[j] += n;
                }
                count++;
            }
            if (count < 16) { calMsg.Text = "Not enough samples. Check connection."; return; }
            var result = avg.Select(v => (int)Math.Round(v / count)).ToArray();
            if (gyro) opt.Bias = result; else opt.Zero = result;
            pad.Center = true; Save(); calMsg.Text = gyro ? "Gyro calibrated." : "Stick centers saved.";
        }
        finally { sampling = false; }
    }
    void ReadMeters()
    {
        var s = pad.Stats;
        string value = s == null ? "Offline" : (s.Wireless ? "Bluetooth" : "USB") + "   ·   " + s.Battery + "%";
        if (summary.Text != value) summary.Text = value;
        miniInfo.Text = names[index] + "   ·   " + value;
        miniStart.Content = session == null ? "Start" : "Stop";
        if (section != 1 || !IsVisible) return;
        meter.Text = s == null ? "Waiting for DualShock 4" : value + (s.Hz > 0 ? $"   ·   {s.Hz:F0} Hz   ·   {1000 / s.Hz:F2} ms/report" : "");
        for (int i = 0; i < 2; i++)
        {
            int z = i == 0 ? opt.Left : opt.Right; zones[i].Width = zones[i].Height = 1.28 * z;
            dots[i].RenderTransform = s == null ? Transform.Identity : new TranslateTransform((s.Raw[1 + 2 * i] - opt.Zero[2 * i]) * .45, (s.Raw[2 + 2 * i] - opt.Zero[1 + 2 * i]) * .45);
        }
    }
    void BuildSettings()
    {
        var general = Block(setup, "Preferences");
        Choice(general, "Appearance", ["System", "Light", "Dark"], opt.Appearance, x => { opt.Appearance = x; Appearance(); });
        Choice(general, "Close to tray", ["Off", "On"], opt.Tray ? 1 : 0, x => opt.Tray = x == 1);
        Choice(general, "Start minimized with Windows", ["Off", "On"], StartupEnabled() ? 1 : 0, x => Startup(x == 1));
        Choice(general, "Reconnect automatically", ["Off", "On"], opt.Reconnect ? 1 : 0, x => opt.Reconnect = x == 1);
        Choice(general, "Low battery alerts", ["Off", "On"], opt.Alerts ? 1 : 0, x => opt.Alerts = x == 1);
        int[] idle = [0, 5, 10, 15, 30, 60];
        Choice(general, "Stop session after inactivity", ["Never", "5 min", "10 min", "15 min", "30 min", "60 min"], Math.Max(0, Array.IndexOf(idle, opt.Idle)), x => opt.Idle = idle[x]);
        var games = Block(setup, "Games");
        Choice(games, "Playnite integration", ["Off", "On"], opt.Playnite ? 1 : 0, x => Playnite(x == 1));
        games.Children.Add(Row(T("Match an executable to an output.", 14, Soft), Btn("Add game", AddGame), 8)); games.Children.Add(profiles); Rules();
    }
    void Rules()
    {
        profiles.Children.Clear();
        foreach (var rule in opt.Games.ToArray())
        {
            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            var choose = Btn(names[rule.Output], () => { int i = opt.Games.IndexOf(rule); opt.Games[i] = rule with { Output = (rule.Output + 1) % 3 }; Rules(); Save(); });
            actions.Children.Add(choose); actions.Children.Add(Btn("×", () => { opt.Games.Remove(rule); Rules(); Save(); }));
            profiles.Children.Add(Row(T(System.IO.Path.GetFileName(rule.ProcessName)), actions, 6));
        }
    }
    void AddGame()
    {
        var dlg = new OpenFileDialog { Filter = "Game executable|*.exe" };
        if (dlg.ShowDialog() != true) return;
        opt.Games.RemoveAll(r => r.ProcessName.Equals(dlg.FileName, StringComparison.OrdinalIgnoreCase));
        opt.Games.Add(new(dlg.FileName, index)); Rules(); Save();
    }
    static bool HasAsset(int id)
    {
        string[] names = ["Pad.mesh", "Xbox.mesh", "DS4.mesh"];
        bool Present(string file) => File.Exists(System.IO.Path.Combine(AppContext.BaseDirectory, file));
        return Present(names[id]) && (id == 0 || (Present("Poster" + id + ".png") && (id == 1 ? Present("Xbox.png") : Enumerable.Range(31, 8).All(i => Present("PS" + i + ".png")))));
    }
    void SwitchModel()
    {
        ReleaseScene();
        for (int i = 1; i <= 3; i++) { int next = (opt.View + i) % 3; if (HasAsset(next)) { opt.View = next; break; } }
        LoadStill(); Save(); SyncMotion();
    }
    void LoadStill()
    {
        if (!HasAsset(opt.View)) opt.View = Enumerable.Range(0, 3).FirstOrDefault(HasAsset);
        bool available = HasAsset(opt.View);
        changeView.Visibility = available ? Visibility.Visible : Visibility.Collapsed;
        changeView.Content = models[opt.View] + "  ⇄";
        changeView.IsEnabled = Enumerable.Range(0, 3).Count(HasAsset) > 1;
        string image = opt.View == 0 ? "Still.png" : "Poster" + opt.View + ".png";
        string path = System.IO.Path.Combine(AppContext.BaseDirectory, image);
        still.Source = available && File.Exists(path) ? new System.Windows.Media.Imaging.BitmapImage(new Uri(path)) : standardStill.Value;
    }
    static readonly Lazy<ImageSource> standardStill = new(() =>
    {
        var view = new Model(Model.StandardMesh());
        view.Measure(new Size(435, 282));
        view.Arrange(new Rect(0, 0, 435, 282));
        view.UpdateLayout();
        var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(870, 564, 192, 192, PixelFormats.Pbgra32);
        bmp.Render(view);
        bmp.Freeze();
        return bmp;
    });
}
