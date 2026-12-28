using Microsoft.Xna.Framework;

namespace StrayStrayBaseball.Presentation;

// A complete first venue: hilltop town, woodland access road and a reclaimed service yard.
internal static class DuskBallpark
{
    public const float TerrainRadius = 1800;
    public static readonly (string Id, Vector3 Position)[] Landmarks =
    [
        ("garage", new(-72, 0, -165)), ("delivery", new(-40, 0, -170)),
        ("bus", new(-128, 0, 12)), ("magic", new(85, 0, 18)),
        ("terrace", new(36, 0, 25)), ("future-city", new(265, 0, -850))
    ];

    public static float GroundHeight(float x, float z)
    {
        var radius = MathF.Sqrt(x * x + z * z);
        var weight = MathHelper.SmoothStep(0, 1, Math.Clamp((radius - 175) / 220, 0, 1));
        var rolling = 18 + 15 * MathF.Sin(x * .008f) * MathF.Cos(z * .006f) + 6 * MathF.Sin((x + z) * .012f);
        var ridge = Math.Clamp((-z - 300) / 500, 0, 1) * (24 + 16 * MathF.Sin(x * .007f));
        return -.3f + weight * MathF.Max(3, rolling + ridge);
    }
    private static Vector3 Ground(float x, float z, float offset = 0) => new(x, GroundHeight(x, z) + offset, z);

    public static void Build(WorldMesh mesh, int venue = 0)
    {
        Terrain(mesh, venue);
        if (venue != 0) { RivalBallparks.Build(mesh, venue); return; }
        Road(mesh, new(-128, 0, 145), new(-128, 0, -155), 10);
        Road(mesh, new(-128, 0, -155), new(95, 0, -174), 8);
        Road(mesh, new(-124, 0, 12), new(-20, 0, 18), 4);
        Road(mesh, new(-20, 0, 18), new(85, 0, 18), 4);
        mesh.Quad(Ground(-101, -188, .08f), Ground(-15, -188, .08f), Ground(-15, -141, .08f), Ground(-101, -141, .08f), new(120, 108, 130));
        for (var i = -1; i <= 1; i += 2) mesh.Box(new(i * 18, 4, 15), new(.25f, 8, .25f), new(77, 64, 91));
        mesh.Line(new(-18, 8, 15), new(18, 8, 15), .09f, new(63, 51, 77));
        for (var i = 0; i < 13; i++) mesh.Box(new(-17 + i * 2.8f, 7.7f, 15), new(.35f, .5f, .35f), DuskPalette.Amber);
        for (var i = 0; i < 9; i++)
        {
            var p = Ground(-108 + i * 20, 24);
            mesh.Box(p + new Vector3(0, .6f, 0), new(5, 1.2f, 2), new(134, 113, 131));
            mesh.Cone(p + Vector3.Up, 2.1f, 2.4f, new(86, 116, 118), 8);
        }
        Garage(mesh, Ground(-72, -165), false);
        Garage(mesh, Ground(-40, -170), true);
        BusStop(mesh, Ground(-128, 12));
        MagicStall(mesh, Ground(85, 18));
        Terrace(mesh, Ground(36, 25));
        for (var i = 0; i < 4; i++) Robot(mesh, Ground(-52 + i * 4, -151), i % 2 == 0);
        for (var i = 0; i < 9; i++) Lamp(mesh, Ground(-120, 50 - i * 25));
        for (var i = 0; i < 5; i++) Lamp(mesh, Ground(-90 + i * 43, -151));
        var random = new Random(263001); // Scenery never consumes match RNG.
        for (var i = 0; i < 145; i++)
        {
            var angle = random.NextSingle() * MathF.Tau;
            var radius = 188 + random.NextSingle() * 210;
            var x = MathF.Sin(angle) * radius; var z = MathF.Cos(angle) * radius;
            if (MathF.Abs(x + 128) < 22 && z > -175 && z < 160) continue;
            var height = 10 + random.NextSingle() * 13;
            Tree(mesh, Ground(x, z, -2), height, i);
        }
        for (var row = 0; row < 5; row++) for (var col = 0; col < 12; col++)
        {
            var x = -270 + col * 48 + random.NextSingle() * 14;
            var z = -320 - row * 66 - random.NextSingle() * 20;
            House(mesh, Ground(x, z), 10 + random.NextSingle() * 7, 7 + random.NextSingle() * 9, col + row);
        }
        for (var i = 0; i < 15; i++) House(mesh, Ground(-230 + i * 34, 270 + i % 3 * 45), 11, 10 + i % 4 * 3, i);
        FutureCity(mesh, Ground(265, -850));
    }
    private static void Terrain(WorldMesh mesh, int venue)
    {
        float[] rings = [0, 145, 175, 205, 245, 300, 365, 440, 540, 670, 830, 1050, 1400, TerrainRadius];
        const int segments = 96;
        Vector3 Point(float radius, float angle)
        {
            var p = Ground(MathF.Sin(angle) * radius, MathF.Cos(angle) * radius);
            if (venue == 3 && p.Z < -205) p.Y = -5; // seabed, below the visible water
            return p;
        }
        for (var ring = 1; ring < rings.Length; ring++) for (var i = 0; i < segments; i++)
        {
            var a = i * MathF.Tau / segments; var b = (i + 1) * MathF.Tau / segments;
            var shade = .5f + .5f * MathF.Sin(a * 3 + ring * .3f);
            var color = Color.Lerp(new(74, 83, 100), new(101, 105, 119), shade * .45f);
            if (ring <= 3) color = new Color(105, 103, 123);
            if (ring == 1) Dugouts.GroundTriangle(mesh, Ground(0, 0), Point(rings[ring], a), Point(rings[ring], b), color);
            else mesh.Quad(Point(rings[ring - 1], a), Point(rings[ring], a), Point(rings[ring], b), Point(rings[ring - 1], b), color);
        }
    }
    private static void Road(WorldMesh mesh, Vector3 a, Vector3 b, float width)
    {
        var steps = (int)(Vector3.Distance(a, b) / 15) + 1;
        for (var i = 0; i < steps; i++)
        {
            var p = Vector3.Lerp(a, b, i / (float)steps); var q = Vector3.Lerp(a, b, (i + 1f) / steps);
            mesh.Line(Ground(p.X, p.Z, .1f), Ground(q.X, q.Z, .1f), width, new(63, 62, 82));
            if (i % 2 == 0) mesh.Line(Ground(p.X, p.Z, .14f), Ground(q.X, q.Z, .14f), .22f, new(218, 191, 145));
        }
    }
    private static void Garage(WorldMesh mesh, Vector3 p, bool delivery)
    {
        var wall = delivery ? new Color(113, 133, 145) : new Color(146, 121, 134);
        mesh.Box(p + new Vector3(0, 3, 0), new(25, 10, 18), wall);
        Roof(mesh, p + new Vector3(0, 8, 0), 27, 20, 4, new(79, 73, 105));
        for (var i = -1; i <= 1; i++)
        {
            mesh.Box(p + new Vector3(i * 7.5f, 2.8f, 9.1f), new(6.4f, 5.8f, .15f), new(43, 48, 65));
            mesh.Box(p + new Vector3(i * 7.5f, 6.5f, 9.25f), new(6, .4f, .2f), delivery ? DuskPalette.Mint : DuskPalette.Amber);
            for (var line = 0; line < 4; line++) mesh.Box(p + new Vector3(i * 7.5f, 1.1f + line, 9.25f), new(6, .09f, .12f), new(91, 88, 111));
        }
        mesh.Box(p + new Vector3(0, 8, 9.4f), new(12, .6f, .3f), delivery ? DuskPalette.Mint : DuskPalette.Amber);
    }
    private static void Roof(WorldMesh mesh, Vector3 p, float width, float depth, float height, Color color)
    {
        var a = p + new Vector3(-width / 2, 0, -depth / 2); var b = p + new Vector3(width / 2, 0, -depth / 2);
        var c = p + new Vector3(width / 2, 0, depth / 2); var d = p + new Vector3(-width / 2, 0, depth / 2);
        var left = p + new Vector3(-width / 2, height, 0); var right = p + new Vector3(width / 2, height, 0);
        mesh.Quad(a, b, right, left, color); mesh.Quad(left, right, c, d, WorldMesh.Shade(color, .8f));
        mesh.Triangle(a, left, d, WorldMesh.Shade(color, .65f)); mesh.Triangle(c, right, b, WorldMesh.Shade(color, .65f));
    }
    private static void BusStop(WorldMesh mesh, Vector3 p)
    {
        mesh.Box(p + new Vector3(0, .2f, 0), new(10, .5f, 22), new(136, 121, 145));
        foreach (var z in new[] { -7f, 7f }) mesh.Box(p + new Vector3(4, 3, z), new(.3f, 6, .3f), new(74, 77, 102));
        mesh.Box(p + new Vector3(2, 6, 0), new(7, .4f, 18), new(108, 89, 136));
        mesh.Box(p + new Vector3(3, 1.2f, 0), new(1, .4f, 8), new(204, 162, 116));
        mesh.Box(p + new Vector3(4, 4.5f, -8), new(3, 2, .3f), DuskPalette.Amber);
        var bus = p + new Vector3(-8, 0, 8);
        mesh.Box(bus + new Vector3(0, 2.1f, 0), new(4.4f, 3.7f, 12), new(226, 197, 150));
        mesh.Box(bus + new Vector3(0, .8f, 0), new(4.5f, .8f, 12.1f), new(91, 147, 147));
        for (var i = 0; i < 4; i++) mesh.Box(bus + new Vector3(2.23f, 2.6f, -4.2f + i * 2.6f), new(.1f, 1.4f, 1.9f), new(61, 67, 104));
        mesh.Box(bus + new Vector3(0, 2.7f, 6.05f), new(3.7f, 1.4f, .12f), new(70, 75, 111));
        for (var x = -1; x <= 1; x += 2) for (var z = -1; z <= 1; z += 2)
            mesh.Box(bus + new Vector3(x * 2.1f, .5f, z * 4), new(.7f, 1.1f, 1.6f), new(31, 33, 48));
        mesh.Box(bus + new Vector3(0, 3.65f, 6.15f), new(2.8f, .4f, .12f), DuskPalette.Mint);
    }
    private static void Robot(WorldMesh mesh, Vector3 p, bool mint)
    {
        mesh.Box(p + new Vector3(0, .8f, 0), new(1.4f, 1.25f, 1.2f), new(211, 202, 184));
        mesh.Box(p + new Vector3(0, 1.05f, .65f), new(1.1f, .5f, .12f), new(36, 40, 65));
        foreach (var x in new[] { -.27f, .27f }) mesh.Box(p + new Vector3(x, 1.08f, .73f), new(.19f, .12f, .08f), mint ? DuskPalette.Mint : DuskPalette.Amber);
        mesh.Box(p + new Vector3(0, 1.6f, 0), new(1.8f, .18f, 1.5f), new(173, 130, 115));
        foreach (var x in new[] { -.65f, .65f }) mesh.Box(p + new Vector3(x, .25f, 0), new(.3f, .5f, 1.1f), new(35, 38, 56));
    }
    private static void MagicStall(WorldMesh mesh, Vector3 p)
    {
        mesh.Cylinder(p + new Vector3(0, -.05f, 0), 16, .1f, new Color(122, 108, 137), 24);
        mesh.Box(p + new Vector3(0, .15f, 0), new(17, .5f, 15), new(115, 89, 125));
        mesh.Cylinder(p + Vector3.Up * .4f, 7, 4.7f, new(105, 72, 133), 12);
        mesh.Box(p + new Vector3(0, 2, 6.8f), new(5, 4, .3f), new(37, 35, 65));
        for (var i = 0; i < 12; i++)
        {
            var a = i * MathF.Tau / 12; var b = (i + 1) * MathF.Tau / 12;
            mesh.Triangle(p + new Vector3(MathF.Cos(a) * 8, 5, MathF.Sin(a) * 8), p + new Vector3(MathF.Cos(b) * 8, 5, MathF.Sin(b) * 8), p + Vector3.Up * 11, i % 2 == 0 ? new(199, 170, 181) : new(112, 74, 147));
        }
        mesh.Cone(p + Vector3.Up * 11, .6f, 2, DuskPalette.Amber, 5);
        mesh.Ring(p + Vector3.Up * 12, 2.2f, .12f, DuskPalette.Mint, 24);
        mesh.Box(p + new Vector3(0, 1.5f, 10), new(6, 2.5f, 2), new(131, 84, 128));
        mesh.Box(p + new Vector3(0, 3, 8), new(1, 1.6f, .7f), new(45, 39, 73));
        mesh.Box(p + new Vector3(0, 4.25f, 8), new(.7f), new(223, 178, 147));
        mesh.Cylinder(p + new Vector3(0, 4.6f, 8), .6f, .13f, new(35, 33, 52));
        mesh.Cylinder(p + new Vector3(0, 4.7f, 8), .36f, .8f, new(35, 33, 52));
        Lamp(mesh, p + new Vector3(-9, 0, 8)); Lamp(mesh, p + new Vector3(9, 0, 8));
    }
    private static void Terrace(WorldMesh mesh, Vector3 p)
    {
        mesh.Box(p + new Vector3(0, 2, 0), new(20, 6, 13), new(155, 131, 145));
        mesh.Box(p + new Vector3(0, 5.2f, 0), new(21, .4f, 14), new(191, 158, 153));
        for (var x = -1; x <= 1; x += 2)
        {
            mesh.Box(p + new Vector3(x * 10, 7.5f, 4), new(.2f, 5, .2f), new(72, 66, 91));
            mesh.Line(p + new Vector3(-10, 9.5f, 4), p + new Vector3(10, 9.5f, 4), .08f, new(62, 56, 82));
        }
        for (var i = 0; i < 7; i++) mesh.Box(p + new Vector3(-9 + i * 3, 9.25f, 4), new(.38f, .5f, .38f), DuskPalette.Amber);
        mesh.Box(p + new Vector3(0, 7, -6.5f), new(20, .2f, .2f), new(85, 81, 111));
    }
    private static void Lamp(WorldMesh mesh, Vector3 p)
    {
        mesh.Box(p + new Vector3(0, 3.7f, 0), new(.2f, 7.4f, .2f), new(60, 57, 80));
        mesh.Box(p + new Vector3(0, 7.5f, 0), new(1.2f, .25f, 1.2f), new(89, 73, 110));
        mesh.Box(p + new Vector3(0, 7, 0), new(.65f, .8f, .65f), DuskPalette.Amber);
    }
    private static void Tree(WorldMesh mesh, Vector3 p, float height, int variant)
    {
        mesh.Box(p + new Vector3(0, height * .2f, 0), new(.9f, height * .4f, .9f), new(90, 73, 93));
        var color = variant % 2 == 0 ? new Color(70, 98, 105) : new(84, 97, 118);
        for (var i = 0; i < 3; i++) mesh.Cone(p + Vector3.Up * (height * (.2f + i * .2f)), height * (.24f - i * .045f), height * .52f, color, 7);
    }
    private static void House(WorldMesh mesh, Vector3 p, float width, float height, int variant)
    {
        var wall = Color.Lerp(new(136, 115, 142), new(173, 143, 151), variant % 4 / 4f);
        mesh.Box(p + new Vector3(0, height / 2 - 1, 0), new(width, height + 2, width * .8f), wall);
        Roof(mesh, p + Vector3.Up * height, width + 2, width * .8f + 2, height * .3f, new(83, 74, 113));
        for (var i = -1; i <= 1; i++)
        {
            mesh.Box(p + new Vector3(i * width * .27f, height * .55f, width * .4f + .08f), new(width * .17f, height * .3f, .12f), DuskPalette.Amber);
            mesh.Box(p + new Vector3(width * .5f + .08f, height * .55f, i * width * .23f), new(.12f, height * .3f, width * .15f), DuskPalette.Amber);
        }
    }
    private static void FutureCity(WorldMesh mesh, Vector3 p)
    {
        for (var i = 0; i < 8; i++)
        {
            var offset = new Vector3((i - 3.5f) * 21, 0, i % 3 * 22);
            var height = 35 + i % 4 * 18;
            mesh.Box(p + offset + Vector3.Up * (height / 2), new(12, height, 15), new(85, 115, 140));
            for (var y = 7; y < height; y += 9)
                mesh.Box(p + offset + new Vector3(0, y, 7.6f), new(6, 1.2f, .2f), DuskPalette.Mint);
            mesh.Box(p + offset + Vector3.Up * (height + 9), new(.8f, 18, .8f), DuskPalette.Mint);
        }
        mesh.Ring(p + new Vector3(0, 57, 20), 69, 3, DuskPalette.Mint, 48, 4);
        mesh.Ring(p + new Vector3(-25, 90, 15), 39, 2, DuskPalette.Mint, 40, 3);
    }
}
