namespace StrayStrayBaseball;

// Early observation prototype: simplified baseball, not a complete rules engine.
public sealed class Match(int seed, Fixture? fixture = null)
{
    public Fixture Fixture { get; } = fixture ?? SeriesSchedule.At(0);
    private readonly Random random = new(seed);
    public int Inning { get; private set; } = 1;
    public bool Bottom { get; private set; }
    public int Outs { get; private set; }
    public int HomeScore { get; private set; }
    public int AwayScore { get; private set; }
    public int[] AwayInnings { get; } = new int[9];
    public int[] HomeInnings { get; } = new int[9];
    public bool[] Bases { get; } = new bool[3];
    public bool Finished { get; private set; }
    public string LastPlay { get; private set; } = "PLAY BALL";
    public bool FavorRookie { get; set; }
    public bool LastBattingHome { get; private set; }

    public void Advance()
    {
        if (Finished) return;
        // Rookie instruction changes volatility, not a guaranteed improvement.
        LastBattingHome = Bottom;
        var rookie = FavorRookie && (Bottom == Fixture.MoonAtHome);
        var roll = random.NextDouble();
        if (roll < (rookie ? .66 : .64))
        {
            Outs++;
            LastPlay = "OUT";
        }
        else
        {
            var steps = roll > (rookie ? .93 : .96) ? 4 : roll > .88 ? 2 : 1;
            LastPlay = steps == 4 ? "HOME RUN" : steps == 2 ? "DOUBLE" : "SINGLE";
            var runs = 0;
            for (var i = 2; i >= 0; i--)
            {
                if (!Bases[i]) continue;
                Bases[i] = false;
                if (i + steps >= 3) runs++;
                else Bases[i + steps] = true;
            }
            if (steps == 4) runs++;
            else Bases[steps - 1] = true;
            if (Bottom) { HomeScore += runs; HomeInnings[Inning - 1] += runs; }
            else { AwayScore += runs; AwayInnings[Inning - 1] += runs; }
        }
        if (Outs < 3) return;
        Outs = 0;
        Array.Clear(Bases);
        if (Bottom && Inning == 9) { Finished = true; LastPlay = "FULL TIME"; return; }
        if (Bottom) Inning++;
        Bottom = !Bottom;
    }
}
