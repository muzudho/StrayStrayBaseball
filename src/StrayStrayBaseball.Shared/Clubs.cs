using Microsoft.Xna.Framework;

namespace StrayStrayBaseball;

public sealed record UniformColors(Color Jersey, Color Sleeve, Color Pants, Color Trim, Color Cap, Color Ink);
public sealed record Club(int Id, string NameKey, string ShortKey, string GroundKey, string Wordmark,
    Color Primary, Color Accent, UniformColors Home, UniformColors Away, string LogoFile, Rectangle LogoSource);
public sealed record ClubPlayer(string OccupationKey, float Height, float Width, bool Robot = false,bool Female=false);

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
        if(club.Id==2 && person.OccupationKey=="personRobot")person=person with{OccupationKey="personMealRobot"};
        if(club.Id==3 && person.OccupationKey=="personOffice")person=person with{OccupationKey="personFuture"};
        var female=club.Id switch{0=>slot is 1 or 5 or 7 or 8 or 9 or 10,1=>slot is 1 or 3 or 5 or 8 or 10,2=>slot is 2 or 3 or 6 or 8 or 10,3=>slot is 1 or 5 or 8 or 10,_=>slot%3==1};
        return person with{Female=female&&!person.Robot};
    }
}

public sealed record Fixture(Club Away, Club Home, int SeriesNumber, int GameInSeries)
{
    public static Fixture Default=>new(Clubs.Rollers,Clubs.Moonstrays,1,1);
    public bool MoonAtHome => Home.Id == Clubs.Moonstrays.Id;
    public Club Opponent => MoonAtHome ? Away : Home;
    public const int LeagueClass = 7;
    public const int LeagueClasses = 10;
}
