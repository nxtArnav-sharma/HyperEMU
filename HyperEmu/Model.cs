using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
partial class Model : Viewport3D
{
    readonly int variant;
    readonly SolidColorBrush led = new(Color.FromRgb(25, 95, 217));
    public double Zoom = 1;
    public Quaternion Manual = Quaternion.Identity, Last = Quaternion.Identity;
    int lastLight = -1; public void Light(int value) { if (value == lastLight) return; lastLight = value; led.Color = Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value); }

    readonly QuaternionRotation3D rotation = new();
    readonly Model3DGroup[] parts = Enumerable.Range(0, 19).Select(_ => new Model3DGroup()).ToArray();
    readonly SolidColorBrush[] glow = Enumerable.Range(0, 19).Select(_ => new SolidColorBrush(Color.FromArgb(0, 255, 91, 33))).ToArray();
    readonly List<Point3D> hull = new();
    public Quaternion Pose
    {
        set
        {
            Last = value; var q = Manual * value * new Quaternion(new Vector3D(1, 0, 0), 12);
            rotation.Quaternion = q;
            var mat = Matrix3D.Identity; mat.Rotate(q);
            double distance = 5.55;
            foreach (var pt in hull)
            {
                var p = mat.Transform(pt);
                distance = Math.Max(distance, p.Z + Math.Max(Math.Abs(p.X) * 3.5, Math.Abs(p.Y) * 5.24));
            }
            ((PerspectiveCamera)Camera).Position = new Point3D(0, 0, distance / Zoom);
        }
    }
    byte[]? previous;
    public void Update(Frame f)
    {
        Pose = f.Rotation;
        var d = f.Input;
        if (previous != null && previous.AsSpan(1, 6).SequenceEqual(d.AsSpan(1, 6)) && (previous[7] & 3) == (d[7] & 3) && previous[8] == d[8] && previous[9] == d[9]) return;
        previous = d;
        int hat = d[5] & 15;
        int bits = ((d[5] >> 4) << 1) | ((d[6] & 3) << 9) | ((d[6] & 0xc0) << 7) | ((d[6] & 0x30) << 11) | ((d[7] & 2) << 16) | ((d[7] & 1) << 18);
        if (hat < 8) bits |= new[] { 256, 384, 128, 192, 64, 96, 32, 288 }[hat];
        for (int i = 1; i <= 18; i++)
        {
            double press = variant != 0 && i == 5 && hat < 8 ? 1 : i == 11 ? d[8] / 255d : i == 12 ? d[9] / 255d : (bits & (1 << i)) != 0 ? 1 : 0;
            glow[i].Opacity = press;
            if (i == 13 || i == 14)
            {
                int j = i == 13 ? 1 : 3;
                parts[i].Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(d[j + 1] - 128, d[j] - 128, .001), Math.Min(16, Math.Sqrt(Math.Pow(d[j] - 128, 2) + Math.Pow(d[j + 1] - 128, 2)) * .125)), variant == 1 ? (i == 13 ? -.758 : .381) : (i == 13 ? -.483 : .483), variant == 1 && i == 13 ? .48 : -.022, .29 + .03 * press);
            }
            else if (i == 11 || i == 12) parts[i].Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), -9 * press), 0, .85, -.055);
            else if (i == 9 || i == 10) parts[i].Transform = new TranslateTransform3D(0, -.014 * press, 0);
            else parts[i].Transform = new TranslateTransform3D(0, 0, -(i >= 5 && i <= 8 ? .004 : .012) * press);
        }
    }
    public void Reset() { previous = null; Pose = Quaternion.Identity; for (int i = 1; i < 19; i++) { parts[i].Transform = Transform3D.Identity; glow[i].Opacity = 0; } }
    public static List<(int, MeshGeometry3D)> ReadMeshes(CancellationToken token, int variant = 0)
    {
        if (variant == 0 && !File.Exists(Path.Combine(AppContext.BaseDirectory, "Pad.mesh"))) return StandardMesh();
        var meshes = new List<(int, MeshGeometry3D)>();
        using var r = new BinaryReader(new GZipStream(File.OpenRead(Path.Combine(AppContext.BaseDirectory, variant == 1 ? "Xbox.mesh" : variant == 2 ? "DS4.mesh" : "Pad.mesh")), CompressionMode.Decompress));

        for (int k = r.ReadInt32(); k > 0; k--)
        {
            token.ThrowIfCancellationRequested();
            int id = r.ReadInt32(), n = r.ReadInt32(), m = r.ReadInt32();
            if (n < 0 || m < 0 || n > 4000000 || m > 12000000) throw new InvalidDataException("Invalid mesh.");
            var positions = new Point3D[n]; var normals = new Vector3D[n]; var uv = new Point[n]; var indices = new int[m];
            var raw = new float[checked(n * 8)];
            r.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(raw.AsSpan()));
            for (int i = 0, j = 0; i < n; i++, j += 8)
            {
                positions[i] = new(raw[j], raw[j + 1], raw[j + 2]); normals[i] = new(raw[j + 3], raw[j + 4], raw[j + 5]); uv[i] = new(raw[j + 6], raw[j + 7]);
            }
            token.ThrowIfCancellationRequested();
            r.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(indices.AsSpan()));
            // Bound each draw call without changing any triangle, corner normal or UV.
            var remap = new int[n]; Array.Fill(remap, -1);
            for (int start = 0; start < m; start += 18000)
            {
                token.ThrowIfCancellationRequested();
                int end = Math.Min(m, start + 18000);
                var p = new Point3DCollection(end - start); var normalsOut = new Vector3DCollection(end - start);
                var tex = new PointCollection(end - start); var indexOut = new Int32Collection(end - start);
                for (int t = start; t < end; t++)
                {
                    int src = indices[t];
                    if (remap[src] < 0) { remap[src] = p.Count; p.Add(positions[src]); normalsOut.Add(normals[src]); tex.Add(uv[src]); }
                    indexOut.Add(remap[src]);
                }
                for (int t = start; t < end; t++) remap[indices[t]] = -1;
                var mesh = new MeshGeometry3D { Positions = p, Normals = normalsOut, TextureCoordinates = tex, TriangleIndices = indexOut };
                mesh.Freeze(); meshes.Add((id, mesh));
            }
        }
        return meshes;
    }
    public Model(List<(int, MeshGeometry3D)> meshes, int variant = 0)
    {
        this.variant = variant;
        IsHitTestVisible = false;
        Camera = new PerspectiveCamera(new Point3D(0, 0, 6), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), 35);
        var group = new Model3DGroup { Transform = new RotateTransform3D(rotation) };
        Reset();
        var scene = new Model3DGroup();
        scene.Children.Add(new AmbientLight(Color.FromRgb(92, 95, 104)));
        scene.Children.Add(new DirectionalLight(Color.FromRgb(185, 181, 174), new Vector3D(.35, -.9, -1.2)));
        scene.Children.Add(new DirectionalLight(Color.FromRgb(124, 141, 178), new Vector3D(-1, .2, -.28)));
        scene.Children.Add(new DirectionalLight(Color.FromRgb(161, 175, 194), new Vector3D(0, -.65, .85))); scene.Children.Add(group); Children.Add(new ModelVisual3D { Content = scene });
        foreach (var part in parts) group.Children.Add(part);
        foreach (var b in glow) b.Color = Color.FromRgb(213, 44, 12);
        var tones = new Dictionary<string, Brush>();
        Brush Finish(string hex)
        {
            if (tones.TryGetValue(hex, out var existing)) return existing;
            var col = (Color)ColorConverter.ConvertFromString(hex);
            Color Shade(double f) => Color.FromRgb((byte)(f * col.R), (byte)(f * col.G), (byte)(f * col.B));
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0), MappingMode = BrushMappingMode.Absolute };
            g.GradientStops.Add(new GradientStop(col, 0));
            g.GradientStops.Add(new GradientStop(Shade(.79), .36));
            g.GradientStops.Add(new GradientStop(Shade(.34), 1));
            g.Freeze(); tones.Add(hex, g); return g;
        }
        foreach (var (id, mesh) in meshes)
        {
            int part = id / 100, mat = id % 100;
            for (int j = 0; j < mesh.Positions.Count; j += 96) hull.Add(mesh.Positions[j]);
            string color = mat switch
            {
                3 => "#E9EAEF",
                5 => "#DCE0E8",
                17 or 18 => "#6BA1DF",
                11 => "#BBBEC3",
                12 => "#6A707C",
                7 => "#383B41",
                8 => "#282A2F",
                2 => "#484B51",
                _ => "#24272F"
            };
            Brush brush = Finish(color);
            if (mat >= 21)
            {
                string tex = mat == 21 ? "Xbox.png" : "PS" + mat + ".png";
                if (!tones.TryGetValue(tex, out brush!))
                {
                    var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache; bitmap.CacheOption = BitmapCacheOption.OnLoad; bitmap.UriSource = new Uri(Path.Combine(AppContext.BaseDirectory, tex)); bitmap.EndInit(); bitmap.Freeze();
                    brush = new ImageBrush(bitmap) { TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 1, 1) };
                    brush.Freeze(); tones.Add(tex, brush);
                }
            }
            var materials = new MaterialGroup(); materials.Children.Add(new DiffuseMaterial(brush));
            byte spec = mat switch { 11 => 66, 3 or 5 => 19, 7 or 8 => 14, _ => 27 };
            materials.Children.Add(new SpecularMaterial(new SolidColorBrush(Color.FromRgb(spec, spec, spec)), mat == 11 ? 64 : 27));
            if (mat == 17 || mat == 18) materials.Children.Add(new EmissiveMaterial(led));
            if (part > 0) materials.Children.Add(new EmissiveMaterial(glow[part]));
            parts[part].Children.Add(new GeometryModel3D(mesh, materials) { BackMaterial = materials });
        }

        Reset();
        if (variant == 2)
        {
            var bar = new MeshGeometry3D();
            for (int i = 0; i <= 36; i++)
            {
                double x = (i - 18) * .022, z = .432 - .024 * x * x;
                bar.Positions.Add(new(x, .789, z)); bar.Positions.Add(new(x, .803, z));
                if (i > 0) foreach (int j in new[] { -2, -1, 0, 0, -1, 1 }) bar.TriangleIndices.Add(i * 2 + j);
            }
            bar.Freeze(); var line = new EmissiveMaterial(led); parts[17].Children.Add(new GeometryModel3D(bar, line) { BackMaterial = line });
        }
        if (variant != 0) return;
        for (int i = 0; i < 4; i++) Arrow(i);
        Mark(1, .702, .408, .387); Mark(2, .922, .189, .385); Mark(3, 1.137, .403, .378); Mark(4, .923, .628, .379);
    }
    void Arrow(int i)
    {
        double angle = i * Math.PI / 2, dx = -Math.Cos(angle), dy = -Math.Sin(angle);
        double x = -.940 + dx * .188, y = .411 + dy * .188;
        var mesh = new MeshGeometry3D();
        foreach (var (u, v) in new[] { (.021, 0d), (-.014, .023), (-.014, -.023) })
            mesh.Positions.Add(new(x + u * dx - v * dy, y + u * dy + v * dx, new[] { .383, .390, .390, .382 }[i]));
        foreach (var j in new[] { 0, 1, 2 }) mesh.TriangleIndices.Add(j);
        var mat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(70, 73, 83)));
        parts[5 + i].Children.Add(new GeometryModel3D(mesh, mat) { BackMaterial = mat });
    }
    void Mark(int id, double x, double y, double z)
    {
        var mesh = new MeshGeometry3D();
        void Line(double a, double b, double c, double d)
        {
            double angle = Math.Atan2(d - b, c - a), u = .007 * Math.Sin(angle), v = -.007 * Math.Cos(angle);
            int j = mesh.Positions.Count;
            foreach (var (px, py) in new[] { (a - u, b - v), (a + u, b + v), (c + u, d + v), (c - u, d - v) }) mesh.Positions.Add(new(x + px, y + py, z + .003 - py * .02 - px * .05));
            foreach (int i in new[] { 0, 1, 2, 0, 2, 3 }) mesh.TriangleIndices.Add(j + i);
        }
        if (id == 2) { Line(-.04, -.04, .04, .04); Line(-.04, .04, .04, -.04); }
        else
        {
            int n = id == 1 ? 4 : id == 3 ? 24 : 3; double r = id == 3 ? .05 : .061;
            for (int i = 0; i < n; i++)
            {
                double a = i * Math.Tau / n + (id == 1 ? Math.PI / 4 : Math.PI / 2), b = a + Math.Tau / n;
                Line(r * Math.Cos(a), r * Math.Sin(a), r * Math.Cos(b), r * Math.Sin(b));
            }
        }
        var material = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(58, 63, 74)));
        parts[id].Children.Add(new GeometryModel3D(mesh, material) { BackMaterial = material });
    }
}
