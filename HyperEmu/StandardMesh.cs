using System.Windows;
using System.Windows.Media.Media3D;

partial class Model
{
    // Original parametric controller for builds without optional model files.
    internal static List<(int, MeshGeometry3D)> StandardMesh()
    {
        var pieces = new List<(int, MeshGeometry3D)>();
        void Shape(int id, double x, double y, double z, double w, double h, double depth, double angle = 0, double power = .77)
        {
            var mesh = new MeshGeometry3D();
            double Curve(double t) => Math.CopySign(Math.Pow(Math.Abs(t), power), t);
            const int steps = 40;
            for (int j = 0; j <= steps / 2; j++)
                for (int i = 0; i <= steps; i++)
                {
                    double u = i * Math.Tau / steps, v = j * Math.Tau / steps - Math.PI / 2;
                    double a = w * Curve(Math.Cos(v)) * Curve(Math.Cos(u));
                    double b = h * Curve(Math.Cos(v)) * Curve(Math.Sin(u));
                    mesh.Positions.Add(new(x + a * Math.Cos(angle) - b * Math.Sin(angle),
                        y + a * Math.Sin(angle) + b * Math.Cos(angle), z + depth * Curve(Math.Sin(v))));
                    mesh.TextureCoordinates.Add(new Point(.04, .5));
                    if (i == 0 || j == 0) continue;
                    int k = j * (steps + 1) + i;
                    foreach (int ix in new[] { k - steps - 2, k - steps - 1, k, k - steps - 2, k, k - 1 }) mesh.TriangleIndices.Add(ix);
                }
            mesh.Freeze();
            pieces.Add((id, mesh));
        }
        Shape(0, 0, .21, 0, 1.31, .62, .25, 0, .48);
        Shape(1705, 0, .56, .25, .52, .29, .067, 0, .32);
        Shape(17, 0, .264, .27, .41, .02, .035);
        Shape(1802, 0, .002, .26, .078, .078, .045);
        foreach (int side in new[] { -1, 1 })
        {
            Shape(3, side * 1.11, -.135, 0, .327, .92, .277, side * .25);
            Shape(3, side * .94, .404, .081, .49, .49, .22);
            Shape(side < 0 ? 900 : 1000, side * .94, .853, .02, .255, .12, .13);
            Shape(side < 0 ? 1100 : 1200, side * .94, .747, -.19, .219, .18, .13);
            Shape(side < 0 ? 1500 : 1600, side * .642, .682, .29, .036, .08, .042);
            Shape(0, side * .483, -.022, .21, .249, .248, .105);
            Shape(side < 0 ? 1307 : 1407, side * .483, -.022, .357, .171, .171, .088);
        }
        for (int i = 0; i < 4; i++)
        {
            double t = i * Math.PI / 2;
            Shape(511 + i * 100, -.94 - .155 * Math.Cos(t), .411 - .155 * Math.Sin(t), .324, .101, .082, .048, t, .45);
        }
        Shape(111, .702, .408, .335, .098, .098, .05);
        Shape(211, .922, .189, .333, .098, .098, .05);
        Shape(311, 1.137, .403, .326, .098, .098, .05);
        Shape(411, .923, .628, .327, .098, .098, .05);
        return pieces;
    }
}
