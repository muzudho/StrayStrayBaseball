namespace StrayStrayBaseball.Presentation;

public static class ScoreboardChecks
{
    public static void Run()
    {
        for (var seed = 0; seed < 128; seed++)
        {
            var match = new Match(seed);
            for (var play = 0; play < 1000 && !match.Finished; play++)
            {
                match.Advance();
                if (match.AwayInnings.Sum() != match.AwayScore || match.HomeInnings.Sum() != match.HomeScore)
                    throw new InvalidOperationException("Inning cells do not add up to the displayed total.");
                for (var inning = match.Inning; inning < 9; inning++)
                    if (match.AwayInnings[inning] != 0 || match.HomeInnings[inning] != 0)
                        throw new InvalidOperationException("A future inning already contains runs.");
                if (match.Outs < 0 || match.Outs > 2) throw new InvalidOperationException("Invalid scoreboard outs.");
            }
            if (!match.Finished) throw new InvalidOperationException("Game did not finish for scoreboard check.");
            var away = match.AwayScore; var home = match.HomeScore;
            match.Advance();
            if (match.AwayScore != away || match.HomeScore != home || match.AwayInnings.Sum() != away || match.HomeInnings.Sum() != home)
                throw new InvalidOperationException("Final scoreboard changed after game end.");
        }
        Console.WriteLine("Scoreboard PASS: 128 complete matches; inning totals, future cells, outs and final score stability.");
    }
}
