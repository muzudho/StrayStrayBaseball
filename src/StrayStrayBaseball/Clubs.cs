using Microsoft.Xna.Framework;

namespace StrayStrayBaseball;

public sealed record UniformColors(Color Jersey, Color Sleeve, Color Pants, Color Trim, Color Cap, Color Ink);
public sealed record Club(int Id, string NameKey, string ShortKey, string GroundKey, string Wordmark,
    Color Primary, Color Accent, UniformColors Home, UniformColors Away, string LogoFile, Rectangle LogoSource);
public sealed record ClubPlayer(string OccupationKey, float Height, float Width, bool Robot = false);

public static class Clubs
{
    private static Color C(int r, int g, int b) => new(r, g, b);
    private static readonly Color Ivory = C(255,240,212), Plum = C(58,39,99), Gold = C(255,211,142),
        Navy = C(27,43,64), Copper = C(225,139,67), Green = C(35,83,58), Apricot = C(241,157,70),
        Teal = C(25,94,103), Coral = C(239,108,91), Coal = C(56,58,65);
    public static readonly Club Moonstrays = new(0,"clubMoon","shortMoon","groundMoon","Moonstrays",Plum,Gold,
        new(Ivory,Plum,Ivory,Gold,Plum,Plum),new(Plum,Plum,Ivory,Gold,Plum,Ivory),"moon.png",new(5,130,505,510));
    public static readonly Club Rollers = new(1,"clubRail","shortRail","groundRail","Rollers",Navy,Copper,
        new(Ivory,Navy,Ivory,Copper,Navy,Navy),new(Navy,Navy,C(207,208,213),Copper,Navy,Ivory),"rail.png",new(8,160,525,500));
    public static readonly Club Bloomers = new(2,"clubGarden","shortGarden","groundGarden","Bloomers",Green,Apricot,
        new(Ivory,Green,Ivory,Apricot,Green,Green),new(Green,Green,Ivory,Apricot,Green,Ivory),"garden.png",new(10,200,550,540));
    public static readonly Club Dashers = new(3,"clubDelivery","shortDelivery","groundDelivery","Dashers",Teal,Coral,
        new(Ivory,Teal,Ivory,Coral,Teal,Teal),new(Teal,Teal,Coal,Coral,Teal,Ivory),"delivery.png",new(8,135,530,535));
    public static IReadOnlyList<Club> All { get; } = Array.AsReadOnly(new[] { Moonstrays, Rollers, Bloomers, Dashers });
    public static IReadOnlyList<Club> Opponents { get; } = Array.AsReadOnly(new[] { Rollers, Bloomers, Dashers });
    private static readonly ClubPlayer[] People =
    [
        new("personSchool",.73f,.88f), new("personStore",1,1), new("personJudo",1.08f,1.28f),
        new("personGo",.97f,.92f), new("personRobot",.79f,1.05f,true),
        new("personStudent",.9f,.93f), new("personGreengrocer",1.01f,1.12f),
        new("personOffice",1.02f,.98f), new("personMagician",1.04f,.96f)
    ];
    // Regional/occupational club identities do not restrict who can join.
    public static ClubPlayer Player(Club club, int slot)
    {
        var person=People[(Math.Abs(slot % 9)+club.Id*2)%People.Length];
        if(club.Id==2 && person.OccupationKey=="personRobot")return person with{OccupationKey="personMealRobot"};
        if(club.Id==3 && person.OccupationKey=="personOffice")return person with{OccupationKey="personFuture"};
        return person;
    }
}

public sealed record Fixture(Club Away, Club Home, int SeriesNumber, int GameInSeries)
{
    public bool MoonAtHome => Home.Id == Clubs.Moonstrays.Id;
    public Club Opponent => MoonAtHome ? Away : Home;
    public const int LeagueClass = 7;
    public const int LeagueClasses = 10;
}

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
