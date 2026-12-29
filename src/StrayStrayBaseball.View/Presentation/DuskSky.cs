using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StrayStrayBaseball.Presentation;

internal static class DuskSky
{
    public static WorldMesh Build()
    {
        var mesh = new WorldMesh();
        const int latitude = 28, longitude = 72;
        Vector3 Point(int row, int col)
        {
            var polar = row / (float)latitude * MathF.PI;
            var azimuth = col / (float)longitude * MathF.Tau;
            return new Vector3(MathF.Sin(polar) * MathF.Cos(azimuth), MathF.Cos(polar), MathF.Sin(polar) * MathF.Sin(azimuth)) * 1600;
        }
        Color Paint(Vector3 position)
        {
            var elevation = position.Y / 1600;
            var height = Math.Clamp(elevation * 2.3f, 0, 1);
            var azimuth = MathF.Atan2(position.X, -position.Z);
            var color = Color.Lerp(DuskPalette.Horizon, DuskPalette.Zenith, height);
            var warm = MathF.Max(0, -MathF.Sin(azimuth)) * MathF.Exp(-MathF.Pow(elevation - .05f, 2) * 70);
            color = Color.Lerp(color, new(253, 175, 143), warm * .65f);
            var ribbon = .14f + .045f * MathF.Sin(azimuth * 3);
            var cloud = MathF.Exp(-MathF.Pow(elevation - ribbon, 2) * 550) * (.5f + .5f * MathF.Sin(azimuth * 8));
            return Color.Lerp(color, new(227, 154, 173), cloud * .3f);
        }
        for (var y = 0; y < latitude; y++) for (var x = 0; x < longitude; x++)
        {
            var a = Point(y, x); var b = Point(y + 1, x); var c = Point(y + 1, x + 1); var d = Point(y, x + 1);
            mesh.Vertices.AddRange(new[] { new VertexPositionColor(a, Paint(a)), new(b, Paint(b)), new(c, Paint(c)), new(a, Paint(a)), new(c, Paint(c)), new(d, Paint(d)) });
        }
        return mesh;
    }
}
