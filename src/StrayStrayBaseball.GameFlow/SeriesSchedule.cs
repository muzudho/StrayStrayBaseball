namespace StrayStrayBaseball;

public sealed class SeriesSchedule
{
    public const int GamesPerSeries = 3;
    public int CompletedGames { get; private set; }
    public Fixture Current => At(CompletedGames);
    public void Restore(int completedGames)
    {
        if(completedGames is <0 or >1000000)throw new InvalidDataException("Invalid schedule.");
        CompletedGames=completedGames;
    }
    public static Fixture At(int completedGames)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(completedGames);
        var series = completedGames / GamesPerSeries;
        var opponent = Clubs.Opponents[series % Clubs.Opponents.Count];
        return series % 2 == 0
            ? new(opponent, Clubs.Moonstrays, series + 1, completedGames % 3 + 1)
            : new(Clubs.Moonstrays, opponent, series + 1, completedGames % 3 + 1);
    }
    public void Complete(Match match)
    {
        if (!match.Finished || match.Fixture != Current)
            throw new InvalidOperationException("Only the current completed fixture can advance the schedule.");
        CompletedGames++;
    }
}
