using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using System.Runtime.InteropServices;

partial class MainWindow
{
    readonly Grid stage = new(), surface = new();
    readonly Image still = new() { Stretch = Stretch.Uniform };
    readonly DispatcherTimer timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(16) };
    Model? model;
    Button motion = null!, recenter = null!, maximize = null!;
    Frame? shown;
    CancellationTokenSource? scene, watch;
    Task watchTask = Task.CompletedTask;
    bool wanted, testing;
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr h, int attribute, ref int value, int bytes);
    void WindowShape()
    {
        int preference = WindowState == WindowState.Maximized ? 1 : 2;
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
            DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 33, ref preference, sizeof(int));
        maximize.Content = WindowState == WindowState.Maximized ? "❐" : "□";
        maximize.ToolTip = WindowState == WindowState.Maximized ? "Restore" : "Maximize";
        LayoutStage();
    }
    void LayoutStage()
    {
        ArrangePages();
        stage.Height = Math.Clamp(Math.Min(ActualHeight - (full ? 190 : wide ? 310 : 550), (Math.Min(ActualWidth - 56, 1720) - (wide && !full ? 460 : 46)) / 1.55), 200, 980);
        surface.Width = stage.Height * 435 / 282;
        double radius = WindowState == WindowState.Maximized ? 0 : 10;
        backdrop.Clip = new RectangleGeometry(new Rect(0, 0, backdrop.ActualWidth, backdrop.ActualHeight), radius, radius);
    }
    void Maximize()
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }
    static void Reveal(UIElement element)
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        element.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(215)) { FillBehavior = FillBehavior.Stop });
        var move = new TranslateTransform(); element.RenderTransform = move;
        move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop });
    }
    void BuildStage(StackPanel view)
    {
        stage.Height = 290; surface.Width = 290 * 435 / 282;
        stage.Children.Add(new Border { Background = new RadialGradientBrush(Color.FromArgb(83, 62, 21, 47), Color.FromArgb(0, 62, 21, 47)) { RadiusX = .39, RadiusY = .09, Center = new(.5, .84), GradientOrigin = new(.5, .84) } });
        LoadStill();
        RenderOptions.SetBitmapScalingMode(still, BitmapScalingMode.HighQuality);
        RenderOptions.SetBitmapScalingMode(surface, BitmapScalingMode.HighQuality);
        stage.Children.Add(still); stage.Children.Add(surface); view.Children.Add(stage);
        recenter = Btn("Recenter", () => { pad.Center = true; if (model != null) { model.Manual = System.Windows.Media.Media3D.Quaternion.Identity; model.Zoom = 1; model.Reset(); } });
        motion = Btn("Start motion", () => { wanted = !wanted; SyncMotion(); });
        recenter.Margin = new Thickness(0, 0, 8, 0); recenter.IsEnabled = false;
        var controls = new StackPanel { Orientation = Orientation.Horizontal };
        expand = Btn("⛶", Fullscreen); expand.Margin = new Thickness(0, 0, 8, 0); expand.ToolTip = "Fullscreen · Esc to exit";
        controls.Children.Add(expand); controls.Children.Add(recenter); controls.Children.Add(motion);
        view.Children.Add(Row(info, controls));
        Point? anchor = null;
        stage.Background = Brushes.Transparent;
        stage.MouseLeftButtonDown += (_, e) => { if (model != null) { anchor = e.GetPosition(stage); stage.CaptureMouse(); } };
        stage.MouseLeftButtonUp += (_, e) => { anchor = null; stage.ReleaseMouseCapture(); };
        stage.LostMouseCapture += (_, e) => anchor = null;
        stage.MouseMove += (_, e) =>
        {
            if (model == null || anchor == null) return;
            var next = e.GetPosition(stage); var delta = next - anchor.Value; anchor = next;
            model.Manual = new System.Windows.Media.Media3D.Quaternion(new System.Windows.Media.Media3D.Vector3D(0, 1, 0), delta.X * .45) * new System.Windows.Media.Media3D.Quaternion(new System.Windows.Media.Media3D.Vector3D(1, 0, 0), delta.Y * .45) * model.Manual;
            model.Pose = model.Last;
        };
        stage.PreviewMouseWheel += (_, e) => { if (model == null) return; model.Zoom = Math.Clamp(model.Zoom * Math.Pow(1.12, e.Delta / 120d), .65, 2.2); model.Pose = model.Last; e.Handled = true; };
        timer.Tick += (_, _) => DrawFrame();
        SourceInitialized += (_, _) => WindowShape();
        backdrop.SizeChanged += (_, _) => LayoutStage();
        StateChanged += (_, _) => { WindowShape(); if (!testing) SyncMotion(); };
        Closed += (_, _) => { wanted = false; ReleaseScene(); };
    }
    void DrawFrame()
    {
        if (model == null) return;
        if (pad.Stats is { HasMotion: false }) { info.Text = "Waiting for gyro data…"; shown = null; return; }
        if (pad.Current is not { } f) { if (shown != null) { shown = null; model.Reset(); info.Text = "Waiting for DualShock 4"; } return; }
        if (ReferenceEquals(shown, f)) return;
        if (shown == null || shown.Rotation != f.Rotation || !shown.Input.AsSpan(1, 6).SequenceEqual(f.Input.AsSpan(1, 6)) || (shown.Input[7] & 3) != (f.Input[7] & 3) || shown.Input[8] != f.Input[8] || shown.Input[9] != f.Input[9]) model.Update(f);
        if (shown == null || shown.Wireless != f.Wireless || shown.Battery != f.Battery)
            info.Text = (f.Wireless ? "Bluetooth" : "USB") + "   ·   " + f.Battery + "% battery";
        model.Light(opt.Color(f.Battery)); shown = f;
    }
    void ReleaseScene()
    {
        timer.Stop(); pad.Tracking = false; watch?.Cancel();
        scene?.Cancel(); scene?.Dispose(); scene = null;
        pad.Current = null; shown = null;
        surface.BeginAnimation(OpacityProperty, null);
        surface.CacheMode = null; surface.Children.Clear();
        if (model != null) { model.Children.Clear(); model = null; }
        still.Visibility = Visibility.Visible;
        recenter.IsEnabled = false; info.Text = "Motion off";
        motion.Content = wanted ? "Stop motion" : "Start motion"; Paint(motion, wanted);
    }
    void Attach(Model value)
    {
        model = value; model.Light(opt.Color(pad.Stats?.Battery ?? 100)); surface.CacheMode = new BitmapCache { RenderAtScale = 2 };
        surface.Children.Add(model); still.Visibility = Visibility.Collapsed;
        recenter.IsEnabled = true;
        if (!testing) Reveal(surface);
    }
    async void SyncMotion()
    {
        if (!wanted || !IsVisible || !home.IsVisible || WindowState == WindowState.Minimized) { ReleaseScene(); return; }
        if (scene != null) return;
        var owner = scene = new(); var token = owner.Token;
        motion.Content = "Stop motion"; Paint(motion, true); info.Text = "Loading 3D model…";
        try
        {
            int variant = opt.View; var geometry = await Task.Run(() => Model.ReadMeshes(token, variant), token);
            if (token.IsCancellationRequested) return;
            Attach(new Model(geometry, variant)); info.Text = "Waiting for DualShock 4";
            pad.Center = true; pad.Tracking = true; timer.Start();
            if (session == null && !testing) BeginWatch();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (scene == owner) { wanted = false; ReleaseScene(); note.Text = ex.Message; } }
    }
    void BeginWatch()
    {
        if ((scene == null && !pad.Calibrating) || session != null || testing || !IsVisible) return;
        var old = watchTask; watch?.Cancel();
        var owner = watch = new CancellationTokenSource();
        watchTask = WatchAsync(owner, old);
    }
    async Task WatchAsync(CancellationTokenSource owner, Task old)
    {
        var token = owner.Token;
        try
        {
            await old; token.ThrowIfCancellationRequested();
            await Task.Run(() => pad.Watch(token), token);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (!token.IsCancellationRequested) { wanted = false; ReleaseScene(); note.Text = ex.Message; if (ex is IdleStop) Section(0); } }
        finally { if (watch == owner) watch = null; owner.Dispose(); }
    }
    void SaveStill()
    {
        var bmp = new RenderTargetBitmap(1740, 1128, 384, 384, PixelFormats.Pbgra32);
        model!.Measure(new Size(435, 282)); model.Arrange(new Rect(0, 0, 435, 282)); model.UpdateLayout();
        bmp.Render(model);
        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bmp));
        using var f = File.Create("Still.png"); png.Save(f);
    }
    async void Preview()
    {
        try
        {
            if (Environment.GetCommandLineArgs().Contains("--pages"))
            {
                deviceHealth.Text = "USBip   ·   HidHide   ·   VIIPER";dark = true; Theme(); Capture("controller-dark.png"); dark = false; Theme(); Capture("controller.png"); Section(1); Capture("calibration.png"); Section(2); Capture("settings.png");
                foreach (var component in Component.All) DriverRow(component, "Missing", component.Name == "VIIPER" ? "Install" : "Download");
                backdrop.UpdateLayout(); scroller.ScrollToEnd(); backdrop.UpdateLayout(); Capture("setup.png"); dark = true; Theme(); Capture("setup-dark.png"); dark = false; Theme();
                Section(3); Capture("credits.png"); dark = true; Theme(); Capture("credits-dark.png");
                Section(0); Compact(); backdrop.UpdateLayout(); Capture("compact.png"); Compact(); opt.View = 2; LoadStill(); dark = true; Theme(); Capture("ps4.png"); opt.View = 1; LoadStill(); Capture("xbox.png"); return;
            }
            if (Environment.GetCommandLineArgs().Contains("--models"))
            {
                foreach (var id in new[] { 1, 2 })
                {
                    var g = await Task.Run(() => Model.ReadMeshes(default, id));
                    SavePoster(new Model(g, id)); File.Move("Still.png", "HyperEmu/Poster" + id + ".png", true);
                }
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--allviews"))
            {
                foreach (int id in new[] { 1, 2 })
                {
                    var mesh = await Task.Run(() => Model.ReadMeshes(default, id));
                    if (mesh.Sum(m => m.Item2.TriangleIndices.Count) / 3 != (id == 1 ? 86868 : 584730)) throw new Exception("Triangle count mismatch.");
                    opt.View = id; LoadStill(); Attach(new Model(mesh, id)); model!.Update(new Frame(System.Windows.Media.Media3D.Quaternion.Identity, 80, true, [1, 128, 128, 128, 128, 40, 0, 0, 70, 220]));
                    model.Manual = new System.Windows.Media.Media3D.Quaternion(new System.Windows.Media.Media3D.Vector3D(1, 2, 1), 20);
                    model.Zoom = 1.1; model.Pose = model.Last; Capture("sample" + id + ".png"); ReleaseScene();
                }
                opt.View = 0; LoadStill();
            }
            var geometry = await Task.Run(() => Model.ReadMeshes(default));
            var indices = geometry.Sum(pair => pair.Item2.TriangleIndices.Count);
            if (indices == 0 || (HasAsset(0) && indices != 1101418 * 3)) throw new InvalidDataException("Triangle count mismatch");
            var testModel = new Model(geometry);
            if (Environment.GetCommandLineArgs().Contains("--poster")) SavePoster(testModel);
            wanted = true; timer.Start(); pad.Tracking = true; motion.Content = "Stop motion"; Paint(motion, true); Attach(testModel);
            info.Text = "Motion preview"; dark = false; Theme(); Capture(); dark = true; Theme(); Capture();
            state.Text = "Simulated motion";
            model!.Update(new Frame(new System.Windows.Media.Media3D.Quaternion(new System.Windows.Media.Media3D.Vector3D(1, 2, 3), 22), 80, true, [1, 10, 220, 255, 130, 33, 0, 0, 190, 100])); Capture("motion.png");
            wanted = false; ReleaseScene();
            if (timer.IsEnabled || pad.Tracking || model != null || surface.Children.Count != 0 || surface.CacheMode != null) throw new InvalidOperationException("Motion cleanup failed");
            state.Text = "Emulation off"; Capture("idle.png");
            Maximize(); await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            if (WindowState != WindowState.Maximized) throw new InvalidOperationException("Maximize failed.");
            Capture("maximized.png"); Maximize(); await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            if (WindowState != WindowState.Normal) throw new InvalidOperationException("Restore failed.");
            File.WriteAllText("view-test.txt", $"PASS {indices / 3:N0} triangles, simulated input, disabled timer, detached scene cleared bitmap cache, maximize and restore");
        }
        catch (Exception e) { Environment.ExitCode = 1; File.WriteAllText("view-test.txt", e.ToString()); }
        finally { Close(); }
    }
    void SavePoster(Model value) { model = value; SaveStill(); model = null; }
}
