using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StrayStrayBaseball.Presentation;

public sealed class BaseballScene : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly BasicEffect effect;
    private readonly VertexBuffer stadium, sphere, bat, runner, sky;
    public float Seconds { get; private set; }
    public bool Paused { get; set; }
    public bool Finished => Seconds >= HomeRunFlight.Duration;
    public int TriangleCount => stadium.VertexCount / 3;
    public string PhaseKey => Seconds < 1.55f ? "tvPitch" : Seconds < 6.8f ? "tvFlight" : Seconds < HomeRunFlight.LandingTime ? "tvStand" : "tvHomeRun";

    public BaseballScene(GraphicsDevice device)
    {
        this.device = device;
        effect = new BasicEffect(device) { VertexColorEnabled = true, LightingEnabled = false, FogColor = DuskPalette.Horizon.ToVector3(), FogStart = 260, FogEnd = 1500 };
        stadium = Buffer(BuildStadium());
        sky = Buffer(DuskSky.Build());
        var ballMesh = new WorldMesh();
        for (var latitude = 0; latitude < 8; latitude++)
            for (var longitude = 0; longitude < 12; longitude++)
            {
                Vector3 Point(int a, int b)
                {
                    var polar = a / 8f * MathF.PI;
                    var azimuth = b / 12f * MathF.Tau;
                    return new(MathF.Sin(polar) * MathF.Cos(azimuth), MathF.Cos(polar), MathF.Sin(polar) * MathF.Sin(azimuth));
                }
                ballMesh.Quad(Point(latitude, longitude), Point(latitude + 1, longitude),
                    Point(latitude + 1, longitude + 1), Point(latitude, longitude + 1), Color.White);
            }
        sphere = Buffer(ballMesh);
        var batMesh = new WorldMesh();
        batMesh.Box(new(0, 0, 0), new(.12f, 1.3f, .12f), new Color(230, 173, 94));
        bat = Buffer(batMesh);
        var runnerMesh = new WorldMesh();
        Player(runnerMesh, Vector3.Zero, new Color(221, 113, 74));
        runner = Buffer(runnerMesh);
    }

    public void Reset() { Seconds = 0; Paused = false; }
    public void Seek(float seconds) => Seconds = Math.Clamp(seconds, 0, HomeRunFlight.Duration);
    public void Update(float elapsed) { if (!Paused) Seconds = Math.Min(HomeRunFlight.Duration, Seconds + elapsed); }

    public int VenueView { get; private set; }
    private static readonly string[] VenueViewKeys = ["viewWide", "viewGarage", "viewBus", "viewMagic", "viewTown"];
    public string VenueViewKey => VenueViewKeys[VenueView];
    public void SetVenueView(int view) => VenueView = Math.Clamp(view, 0, 4);
    public void CycleVenueView() => VenueView = (VenueView + 1) % 5;

    public static (Vector3 Position, Vector3 Target, float Fov) MatchCamera(bool centerCamera) => centerCamera
        ? (new(0, 4.5f, -55), new(0, 1.2f, 0), 28)
        : (new(52, 26, 65), new(0, 12, -65), 52);

    public void DrawMatch(Match match, float cycle, bool centerCamera, bool panoramic = false)
    {
        var phase = Math.Clamp(cycle / 1.8f, 0, 1);
        var ball = Vector3.Lerp(new(0, 1.8f, -18.4f), new(0, 1.1f, 0), Math.Min(1, phase / .7f));
        var swing = Math.Clamp((phase - .65f) / .2f, 0, 1);
        var camera = MatchCamera(centerCamera);
        if (panoramic && !centerCamera) camera.Fov = 36;
        if (!centerCamera && VenueView != 0)
            camera = VenueView switch
            {
                1 => (new(-78, 10, -139), new(-50, 4, -166), 42),
                2 => (new(-104, 9, 36), new(-133, 3, 15), 42),
                3 => (new(40, 12, 57), new(84, 5, 18), 42),
                _ => (new(12, 23, -146), new(160, 70, -620), 42)
            };
        DrawWorld(camera, ball, swing, match);
    }

    public void DrawHomeRun() => DrawWorld(HomeRunFlight.CameraAt(Seconds), HomeRunFlight.BallAt(Seconds),
        MathHelper.Clamp((Seconds - 1.05f) / .35f, 0, 1), null);

    private void DrawWorld((Vector3 Position, Vector3 Target, float Fov) camera, Vector3 ball, float swing, Match? match)
    {
        device.Clear(DuskPalette.Horizon);
        device.BlendState = BlendState.Opaque;
        device.DepthStencilState = DepthStencilState.Default;
        device.RasterizerState = RasterizerState.CullNone;
        effect.View = Matrix.CreateLookAt(camera.Position, camera.Target, Vector3.Up);
        effect.Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(camera.Fov), device.Viewport.AspectRatio, .1f, 2500);
        device.DepthStencilState = DepthStencilState.None;
        effect.FogEnabled = false;
        Render(sky, Matrix.CreateTranslation(camera.Position));
        device.DepthStencilState = DepthStencilState.Default;
        effect.FogEnabled = true;
        Render(stadium, Matrix.Identity);
        if (match is not null)
        {
            var bases = new[] { new Vector3(19.4f, 0, -19.4f), new(0, 0, -38.8f), new(-19.4f, 0, -19.4f) };
            for (var i = 0; i < bases.Length; i++)
                if (match.Bases[i]) Render(runner, Matrix.CreateTranslation(bases[i]));
        }
        Render(bat, Matrix.CreateRotationZ(MathHelper.Lerp(-.25f, 1.7f, swing)) *
            Matrix.CreateRotationY(MathHelper.Lerp(-.8f, 1.2f, swing)) * Matrix.CreateTranslation(-.6f, 1.1f, .1f));
        // Enlarged slightly to keep the ball readable at 960x540.
        Render(sphere, Matrix.CreateScale(.38f) * Matrix.CreateTranslation(ball));
    }

    private void Render(VertexBuffer mesh, Matrix world)
    {
        effect.World = world;
        device.SetVertexBuffer(mesh);
        foreach (var pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawPrimitives(PrimitiveType.TriangleList, 0, mesh.VertexCount / 3);
        }
    }
    private VertexBuffer Buffer(WorldMesh mesh)
    {
        var result = new VertexBuffer(device, typeof(VertexPositionColor), mesh.Vertices.Count, BufferUsage.WriteOnly);
        result.SetData(mesh.Vertices.ToArray());
        return result;
    }

    internal static WorldMesh BuildStadium()
    {
        var mesh = new WorldMesh();
        var turf = new Color(85, 115, 110);
        var dirt = new Color(192, 143, 125);
        var chalk = new Color(255, 238, 196);
        // Large flat park ground with a striped outfield fan.
        DuskBallpark.Build(mesh);
        for (var i = 0; i < 40; i++)
        {
            var a = -.9f + i * 1.8f / 40;
            var b = a + 1.8f / 40;
            mesh.Triangle(Vector3.Zero, Polar(110, a, 0), Polar(110, b, 0), i % 4 < 2 ? turf : new(100, 130, 120));
        }
        Vector3 home = new(0, .025f, 0), first = new(19.4f, .025f, -19.4f), second = new(0, .025f, -38.8f), third = new(-19.4f, .025f, -19.4f);
        mesh.Quad(home, first, second, third, dirt);
        mesh.Line(new(-78, .06f, -78), home, .17f, chalk);
        mesh.Line(home, new(78, .06f, -78), .17f, chalk);
        mesh.Line(first, second, .12f, chalk); mesh.Line(second, third, .12f, chalk);
        foreach (var location in new[] { first, second, third }) mesh.Box(location + Vector3.Up * .07f, new(.62f, .13f, .62f), chalk);
        mesh.Triangle(new(-.35f, .08f, -.2f), new(.35f, .08f, -.2f), new(.35f, .08f, .15f), chalk);
        mesh.Triangle(new(-.35f, .08f, -.2f), new(.35f, .08f, .15f), new(-.35f, .08f, .15f), chalk);
        mesh.Triangle(new(-.35f, .08f, .15f), new(.35f, .08f, .15f), new(0, .08f, .45f), chalk);
        mesh.Box(new(0, .12f, -18.4f), new(3, .24f, 3), dirt);
        mesh.Box(new(0, .27f, -18.4f), new(.7f, .05f, .2f), chalk);
        // Fence and eight stepped rows of colored seats are a single static mesh.
        var seatColors = new[] { new Color(191, 76, 64), new Color(56, 83, 115), new Color(227, 196, 142) };
        for (var segment = 0; segment < 64; segment++)
        {
            var a = -.9f + segment * 1.8f / 64;
            var b = a + 1.8f / 64;
            mesh.Quad(Polar(110, a, 0), Polar(110, b, 0), Polar(110, b, 3), Polar(110, a, 3), new(56, 60, 91));
            mesh.Line(Polar(110, a, 3.04f), Polar(110, b, 3.04f), .3f, chalk);
            for (var row = 0; row < 8; row++)
            {
                var r = 112 + row * 3.4f;
                var y = 1 + row * 1.2f;
                mesh.Quad(Polar(r, a, y), Polar(r, b, y), Polar(r + 3.4f, b, y), Polar(r + 3.4f, a, y), new(144, 126, 149));
                mesh.Quad(Polar(r, a, y), Polar(r, b, y), Polar(r, b, y - 1.2f), Polar(r, a, y - 1.2f), new(95, 88, 120));
                var seat = HomeRunFlight.SeatPosition(row, segment);
                var color = seatColors[(row + segment / 4) % seatColors.Length];
                mesh.Box(seat + new Vector3(0, .35f, 0), new(1.45f, .35f, 1.4f), color);
                mesh.Box(seat + new Vector3(0, .8f, -.55f), new(1.45f, .9f, .18f), color);
                if ((row == HomeRunFlight.LandingRow && segment == HomeRunFlight.LandingColumn) || (row * 7 + segment) % 3 == 0) continue;
                mesh.Box(seat + new Vector3(0, 1, 0), new(.65f, .9f, .5f), seatColors[(row * 3 + segment + 1) % 3]);
                mesh.Box(seat + new Vector3(0, 1.7f, 0), new(.5f), new(233, 183, 143));
            }
        }
        // Simple stand-in players keep this camera prototype independent of model assets.
        foreach (var p in new[] { new Vector3(0, 0, -18.4f), new(18, 0, -23), new(-18, 0, -23), new(10, 0, -34), new(-10, 0, -34), new(34, 0, -70), new(0, 0, -85), new(-34, 0, -70), new(0, 0, 1.8f) })
            Player(mesh, p, new(55, 86, 139));
        Player(mesh, new(-1.1f, 0, .1f), new(221, 113, 74));
        return mesh;
    }
    private static Vector3 Polar(float radius, float angle, float y) => new(MathF.Sin(angle) * radius, y, -MathF.Cos(angle) * radius);
    private static void Player(WorldMesh mesh, Vector3 p, Color jersey)
    {
        mesh.Box(p + new Vector3(-.16f, .35f, 0), new(.2f, .7f, .3f), new(239, 231, 207));
        mesh.Box(p + new Vector3(.16f, .35f, 0), new(.2f, .7f, .3f), new(239, 231, 207));
        mesh.Box(p + new Vector3(0, 1.1f, 0), new(.65f, .8f, .4f), jersey);
        mesh.Box(p + new Vector3(0, 1.8f, 0), new(.43f), new(238, 190, 151));
        mesh.Box(p + new Vector3(0, 2.04f, 0), new(.5f, .14f, .5f), jersey);
    }
    public void Dispose() { stadium.Dispose(); sphere.Dispose(); bat.Dispose(); runner.Dispose(); sky.Dispose(); effect.Dispose(); }

}
