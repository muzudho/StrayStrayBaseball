namespace StrayStrayBaseball;

public sealed record PlayerProfile(string Id,string NameKey,int Number,string PositionKey,int BattingOrder,string OccupationKey);
public static class LeagueIdentity
{
    public const string NameKey="leagueName",FederationKey="federationName";
    public const bool RetiredNumbersAllowed=false;
    public static void RetireNumber(int number)=>throw new InvalidOperationException("The Stray Base Federation does not permit retired numbers.");
    public static void ValidateNumbers(IEnumerable<PlayerProfile> players)
    {
        var numbers=players.Select(p=>p.Number).ToArray();
        if(numbers.Any(n=>n is <0 or >99)||numbers.Distinct().Count()!=numbers.Length)
            throw new InvalidDataException("Active roster numbers must be unique and reusable.");
    }
}
public static class PlayerDirectory
{
    private static readonly string[] Positions=["posPitcher","posFirst","posThird","posSecond","posShort","posRight","posCenter","posLeft","posCatcher"];
    public const int Count=11;
    public static PlayerProfile Get(Club club,int slot)
    {
        if(slot is <0 or >=Count)throw new ArgumentOutOfRangeException(nameof(slot));
        return new($"club{club.Id}-player{slot}",$"player{club.Id}_{slot}",slot+1,Positions[slot<9?slot:0],slot<9?slot+1:0,Clubs.Player(club,slot).OccupationKey);
    }
    public static IReadOnlyList<PlayerProfile> Roster(Club club)=>Enumerable.Range(0,9).Select(i=>Get(club,i)).ToArray();
}
public sealed record PlayerStats(int PlateAppearances=0,int Hits=0,int Runs=0,int Steals=0);
public sealed record RosterStatistics(int SincePlayNumber,int BaselineHomeScore,int BaselineAwayScore,PlayerStats[] Home,PlayerStats[] Away);

public sealed record PitcherState(int Home=0,int Away=0);
public sealed record PitchingChange(bool Home,int Outgoing,int Incoming);
