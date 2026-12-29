using Microsoft.Xna.Framework;

namespace StrayStrayBaseball.Presentation;

public static class LevelChecks
{
    public static void Run()
    {
        SurfaceChecks.Run();InfieldChecks.Run();
        var mesh = BaseballScene.BuildStadium();
        var sky = DuskSky.Build();
        if (mesh.Vertices.Count % 3 != 0 || mesh.Vertices.Count / 3 > 90000)
            throw new InvalidOperationException("Environment exceeded the prototype geometry budget.");
        foreach (var v in mesh.Vertices.Concat(sky.Vertices))
            if (!float.IsFinite(v.Position.X) || !float.IsFinite(v.Position.Y) || !float.IsFinite(v.Position.Z) || v.Color.A != 255)
                throw new InvalidOperationException("Environment contains invalid positions or transparent solid faces.");
        foreach (var radius in new[] { 0f, 20, 60, 110, 140, 170 })
            for (var i = 0; i < 32; i++)
                if (Math.Abs(DuskBallpark.GroundHeight(MathF.Cos(i * MathF.Tau / 32) * radius, MathF.Sin(i * MathF.Tau / 32) * radius) + .3f) > .001f)
                    throw new InvalidOperationException("Terrain rose into the playable field or stands.");
        foreach (var landmark in DuskBallpark.Landmarks)
        {
            var p = landmark.Position;
            if (p.Z < 0 && p.Length() < 110 && MathF.Abs(p.X) < -p.Z)
                throw new InvalidOperationException($"Landmark obstructs fair territory: {landmark.Id}");
        }
        var minX = mesh.Vertices.Min(v => v.Position.X); var maxX = mesh.Vertices.Max(v => v.Position.X);
        var minZ = mesh.Vertices.Min(v => v.Position.Z); var maxZ = mesh.Vertices.Max(v => v.Position.Z);
        if (minX > -1700 || maxX < 1700 || minZ > -1700 || maxZ < 1700)
            throw new InvalidOperationException("Distant terrain is missing; finite ground edges may be visible.");
        if (DuskBallpark.Landmarks.Length != 6) throw new InvalidOperationException("Venue landmarks are missing.");
        Console.WriteLine($"Level PASS: {mesh.Vertices.Count / 3} world triangles plus {sky.Vertices.Count / 3} sky triangles; solid geometry, flat playing area, six landmarks and continuous distant terrain.");
    }
}
