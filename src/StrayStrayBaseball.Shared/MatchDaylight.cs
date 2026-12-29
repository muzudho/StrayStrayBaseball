namespace StrayStrayBaseball;
public static class MatchDaylight
{
    public static int Phase(Fixture fixture,int inning)=>Math.Clamp(fixture.TimeSlot+(inning>=10?1:0),0,3);
    public static bool QuietExtra(Fixture fixture,int inning)=>Phase(fixture,inning)==3&&inning>=10;
}
