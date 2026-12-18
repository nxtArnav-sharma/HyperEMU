using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
static class Aurora
{
    public static Color ColorOf(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    public static SolidColorBrush Brush(string hex) => new(ColorOf(hex));
    public static string[] Palette(bool dark) => dark ?
    ["#FBF8FF", "#DCD1E8", "#D2AEFF", "#211630", "#AD241D2F", "#44B9A7D1", "#57F7E8FF"] :
    ["#261D35", "#564667", "#7544B2", "#FFFFFF", "#C4FFFCFF", "#BFFFFFFF", "#399465B7"];
    public static bool Dark(int mode) => mode == 2 || mode == 0 && (int?)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) == 0;
    public static int Mode(string root, int fallback = 2) => int.TryParse(File.Exists(Path.Combine(root, "appearance")) ? File.ReadAllText(Path.Combine(root, "appearance")) : "", out int n) && n is >= 0 and <= 2 ? n : fallback;
    public static void Save(string root, int mode) { Directory.CreateDirectory(root); File.WriteAllText(Path.Combine(root, "appearance"), mode.ToString()); }
    static BitmapSource Load(string name)
    {
        var b = new BitmapImage(new Uri("pack://application:,,,/Brand/" + name + ".png")); b.Freeze(); return b;
    }
    static readonly Lazy<BitmapSource> pads = new(() => Load("Pads")), waves = new(() => Load("Aurora"));
    public static BitmapSource Pad(int n)
    {
        var b = pads.Value; int w = b.PixelWidth / 2, h = b.PixelHeight / 2;
        var tile = new CroppedBitmap(b, new Int32Rect(n % 2 * w - (n == 3 ? w / 24 : 0), n / 2 * h, n == 2 ? w - w / 24 : n == 3 ? w + w / 24 : w, h)); tile.Freeze(); return tile;
    }
    public static DrawingBrush Wall(bool dark, bool app = false)
    {
        var area = new Rect(0, 0, 1, 1); var scene = new DrawingGroup();
        using (var d = scene.Open())
        {
            d.DrawRectangle(Brush(dark ? "#17131F" : "#FBF8FF"), null, area);
            d.PushOpacity(dark ? (app ? .65 : 1) : (app ? .2 : .32)); d.DrawImage(waves.Value, area); d.Pop();
            if (!dark) d.DrawRectangle(new LinearGradientBrush(ColorOf("#EBFFFAFF"), ColorOf("#36FFD9F3"), 15), null, area);
        }
        scene.Freeze(); return new DrawingBrush(scene) { Stretch = Stretch.UniformToFill };
    }
    public static System.Windows.Controls.StackPanel Brand(Brush ink, int size = 26)
    {
        var body = new System.Windows.Controls.StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var icon = new DrawingGroup();
        using (var g = icon.Open())
        {
            g.DrawGeometry(new LinearGradientBrush(ColorOf("#694786"), ColorOf("#dfbeff"), 80), null, Geometry.Parse("M24 34L88 46L79 68L18 55Z"));
            foreach (var path in new[] { "M11 29L41 4L32 73L2 96Z", "M68 27L98 4L89 71L59 96Z" })
            {
                var fill = new LinearGradientBrush(ColorOf("#FFF5FF"), ColorOf("#835ABE"), 58); fill.GradientStops.Add(new(ColorOf("#D3ACFF"), .52));
                g.DrawGeometry(fill, null, Geometry.Parse(path));
            }
        }
        body.Children.Add(new System.Windows.Controls.Image { Source = new DrawingImage(icon), Width = size * 1.22, Height = size * 1.22, Margin = new Thickness(0, 0, 10, 0) });
        body.Children.Add(new System.Windows.Controls.TextBlock { Text = "HyperEmu", FontWeight = FontWeights.Bold, FontSize = size, Foreground = ink });
        return body;
    }
}
