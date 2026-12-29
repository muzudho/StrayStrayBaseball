using StrayStrayBaseball.Persistence;
using StrayStrayBaseball;
using StrayStrayBaseball.Presentation;
using Microsoft.Xna.Framework;

if (args.Contains("--simulate"))
{
    var match = new Match(42);
    for (var i = 0; i < 1000 && !match.Finished; i++) match.Advance();
    if (!match.Finished || match.Inning is <9 or >12 || match.HomeScore < 0 || match.AwayScore < 0)
        throw new InvalidOperationException("Simulation failed.");
    Console.WriteLine($"Simulation OK: {match.AwayScore} - {match.HomeScore}; {match.Inning} innings completed.");
    return;
}
if (args.Contains("--trajectory-test"))
{
    var reachedStand = false;
    for (var i = 0; i <= 1120; i++)
    {
        var time = i / 100f;
        var ball = HomeRunFlight.BallAt(time);
        var camera = HomeRunFlight.CameraAt(time);
        var view = Matrix.CreateLookAt(camera.Position, camera.Target, Vector3.Up);
        var projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(camera.Fov), 16f / 9, .1f, 500);
        var projected = Vector4.Transform(new Vector4(ball, 1), view * projection);
        if (!float.IsFinite(projected.W) || projected.W <= 0 || Math.Abs(projected.X / projected.W) > 1 || Math.Abs(projected.Y / projected.W) > 1 || projected.Z / projected.W < 0 || projected.Z / projected.W > 1)
            throw new InvalidOperationException($"Ball left the camera frustum at {time} seconds.");
        var radius = new Vector2(ball.X, ball.Z).Length();
        if (time < HomeRunFlight.LandingTime && radius >= 110 && !reachedStand)
        {
            if (ball.Y <= 3.28f) throw new InvalidOperationException("Ball did not clear the outfield fence.");
            reachedStand = true;
        }
    }
    if (!reachedStand || Vector3.Distance(HomeRunFlight.BallAt(HomeRunFlight.LandingTime), HomeRunFlight.Landing) > .001f)
        throw new InvalidOperationException("Ball did not reach the target seat.");
    Console.WriteLine("Trajectory PASS: 1121 timeline samples; camera framing, fence clearance and spectator-seat landing.");
    return;
}
if (args.Contains("--quick-roster-test")) { QuickRosterChecks.Run(); return; }
if (args.Contains("--spin-test")) { SpinChecks.Run(); return; }
if (args.Contains("--club-scroll-test")) { ClubScrollChecks.Run(); return; }
if (args.Contains("--personal-data-test")) { PersonalDataChecks.Run(); return; }
if (args.Contains("--scouting-test")) { ScoutingChecks.Run(); return; }
if (args.Contains("--on-deck-test")) { OnDeckChecks.Run(); return; }
if (args.Contains("--timing-test")) { TimingChecks.Run(); return; }
if (args.Contains("--portrait-test")) { PortraitChecks.Run(); return; }
if (args.Contains("--rain-test")) { RainChecks.Run(); return; }
if (args.Contains("--tournament-test")) { TournamentChecks.Run(); return; }
if (args.Contains("--staff-test")) { StaffChecks.Run(); return; }
if (args.Contains("--player-data-test")) { PlayerDataChecks.Run(); return; }
if (args.Contains("--save-test")) { SaveChecks.Run(); return; }
if (args.Contains("--motion-test")) { MotionChecks.Run(); return; }
if (args.Contains("--dugout-test")) { DugoutChecks.Run(); return; }
if (args.Contains("--club-test")) { ClubChecks.Run(); return; }
if (args.Contains("--level-test")) { LevelChecks.Run(); return; }
if (args.Contains("--scoreboard-test")) { ScoreboardChecks.Run(); return; }
if (args.Contains("--layout-test")) { LayoutChecks.Run(); return; }
var captureIndex = Array.IndexOf(args, "--capture");
var captureDirectory = captureIndex >= 0 && captureIndex + 1 < args.Length ? args[captureIndex + 1] : null;
using var game = new BaseballGame(args.Contains("--smoke-test"), captureDirectory, args.Contains("--home-run-test"), args.Contains("--intro-test"), args.Contains("--resize-test"), args.Contains("--level-tour-test"), args.Contains("--club-tour-test"), args.Contains("--dugout-tour-test"), args.Contains("--motion-tour-test"), args.Contains("--roster-tour-test"),args.Contains("--staff-tour-test"),args.Contains("--league-tour-test"));
game.ConfigureRuntime(args);
game.Run();
Environment.ExitCode=game.ChannelExitCode;
