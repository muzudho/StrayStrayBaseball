namespace StrayStrayBaseball;
// Separate weather clock: presentation and saving never roll weather dice.
public sealed record RainState(bool Official,double Seconds=0);
public static class RainRules
{
    public const double PresentationSeconds=32;
    public static bool CompletedFive(int inning)=>inning>=6;
    public static bool Due(Fixture f,int plays)=>f.EventId>0&&ClubRegions.Get(f.Home.Id).Outdoor&&
        unchecked((uint)(f.Year*7919+f.Phase*313+f.EventId*97))%11==0&&plays>=18+f.EventId%55;
    public static string Message(RainState rain)=>rain.Seconds<4?"rainStopping":rain.Official?"rainCalled":"rainNoGame";
}
