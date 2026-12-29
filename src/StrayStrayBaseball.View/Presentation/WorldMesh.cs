using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StrayStrayBaseball.Presentation;

internal sealed class WorldMesh
{
    public static Color Shade(Color color, float scale) => new((byte)(color.R * scale), (byte)(color.G * scale), (byte)(color.B * scale), (byte)255);
    public List<VertexPositionColor> Vertices { get; } = [];
    public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
    { Vertices.Add(new(a, color)); Vertices.Add(new(b, color)); Vertices.Add(new(c, color)); }
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    { Triangle(a, b, c, color); Triangle(a, c, d, color); }
    public void Line(Vector3 a, Vector3 b, float width, Color color)
    {
        var direction = b - a;
        var perpendicular = new Vector3(-direction.Z, 0, direction.X);
        if (perpendicular.LengthSquared() < .0001f) perpendicular = Vector3.UnitX;
        var side = Vector3.Normalize(perpendicular) * width / 2;
        Quad(a - side, b - side, b + side, a + side, color);
    }
    public void Box(Vector3 center, Vector3 size, Color color)
    {
        var low = center - size / 2; var high = center + size / 2;
        Vector3 a = new(low.X, low.Y, low.Z), b = new(high.X, low.Y, low.Z), c = new(high.X, low.Y, high.Z), d = new(low.X, low.Y, high.Z);
        var up = Vector3.Up * size.Y;
        Quad(a + up, b + up, c + up, d + up, color);
        Quad(a, b, b + up, a + up, Shade(color, .67f)); Quad(b, c, c + up, b + up, Shade(color, .82f));
        Quad(c, d, d + up, c + up, Shade(color, .9f)); Quad(d, a, a + up, d + up, Shade(color, .74f));
        Quad(d, c, b, a, Shade(color, .6f));
    }
    public void Cone(Vector3 bottom, float radius, float height, Color color, int sides = 8)
    {
        for (var i = 0; i < sides; i++)
        {
            var a = i * MathF.Tau / sides; var b = (i + 1) * MathF.Tau / sides;
            var p = bottom + new Vector3(MathF.Cos(a) * radius, 0, MathF.Sin(a) * radius);
            var q = bottom + new Vector3(MathF.Cos(b) * radius, 0, MathF.Sin(b) * radius);
            Triangle(p, q, bottom + Vector3.Up * height, Shade(color, .7f + .3f * (i % 3) / 2));
            Triangle(q, p, bottom, Shade(color, .7f));
        }
    }
    public void Cylinder(Vector3 bottom, float radius, float height, Color color, int sides = 12)
    {
        var up = Vector3.Up * height;
        for (var i = 0; i < sides; i++)
        {
            var a = i * MathF.Tau / sides; var b = (i + 1) * MathF.Tau / sides;
            var p = bottom + new Vector3(MathF.Cos(a) * radius, 0, MathF.Sin(a) * radius);
            var q = bottom + new Vector3(MathF.Cos(b) * radius, 0, MathF.Sin(b) * radius);
            Quad(p, q, q + up, p + up, Shade(color, .7f + .3f * (i % 3) / 2));
            Triangle(p + up, q + up, bottom + up, color);
        }
    }
    public void Ellipsoid(Vector3 center,Vector3 radii,Color color,int rings=8,int sides=12)
    {
        Vector3 Point(int y,int x){var latitude=-MathF.PI/2+MathF.PI*y/rings;var longitude=MathF.Tau*x/sides;
            return center+new Vector3(MathF.Cos(latitude)*MathF.Cos(longitude)*radii.X,MathF.Sin(latitude)*radii.Y,MathF.Cos(latitude)*MathF.Sin(longitude)*radii.Z);}
        for(var y=0;y<rings;y++)for(var x=0;x<sides;x++){
            var shade=Shade(color,.76f+.24f*(y+.5f)/rings);
            if(y>0)Triangle(Point(y,x),Point(y+1,x),Point(y,x+1),shade);
            if(y<rings-1)Triangle(Point(y,x+1),Point(y+1,x),Point(y+1,x+1),shade);
        }
    }
    public void Ring(Vector3 center, float radius, float thickness, Color color, int segments = 32, float bandHeight = 0)
    {
        for (var i = 0; i < segments; i++)
        {
            var a = i * MathF.Tau / segments; var b = (i + 1) * MathF.Tau / segments;
            Vector3 Point(float angle, float r) => center + new Vector3(MathF.Cos(angle) * r, 0, MathF.Sin(angle) * r);
            Quad(Point(a, radius - thickness), Point(b, radius - thickness), Point(b, radius + thickness), Point(a, radius + thickness), color);
            if (bandHeight > 0)
            {
                var up = Vector3.Up * bandHeight / 2;
                Quad(Point(a, radius) - up, Point(b, radius) - up, Point(b, radius) + up, Point(a, radius) + up, color);
            }
        }
    }
}
