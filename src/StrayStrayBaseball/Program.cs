using StrayStrayBaseball;

if (args.Contains("--simulate"))
{
    var match = new Match(42);
    for (var i = 0; i < 1000 && !match.Finished; i++) match.Advance();
    if (!match.Finished || match.Inning != 9 || match.HomeScore < 0 || match.AwayScore < 0)
        throw new InvalidOperationException("Simulation failed.");
    Console.WriteLine($"Simulation OK: {match.AwayScore} - {match.HomeScore}; 9 innings completed.");
    return;
}
var captureIndex = Array.IndexOf(args, "--capture");
var captureDirectory = captureIndex >= 0 && captureIndex + 1 < args.Length ? args[captureIndex + 1] : null;
using var game = new BaseballGame(args.Contains("--smoke-test"), captureDirectory);
game.Run();
