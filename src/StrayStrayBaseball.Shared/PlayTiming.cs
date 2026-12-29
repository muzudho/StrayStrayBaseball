namespace StrayStrayBaseball;
public static class PlayTiming
{
    public const float PitchSeconds=1.25f,ExchangeSeconds=9;
    public static float ActionSeconds(PlayEvent play)=>(play.Kind switch{
        PlayKind.PitchingChange=>24,PlayKind.Single=>5.2f,PlayKind.Double=>7,PlayKind.HomeRun=>10,
        PlayKind.FlyOut=>5.8f,PlayKind.Strikeout=>2.0f,_=>4.8f
    })+(play.GroundBall?.ExtraSeconds??0)+(play.FoulCatch is null?0:1.2f);
    public static float Duration(PlayEvent play)=>play.Change is not null?24:ActionSeconds(play)+(play.HalfEnded?ExchangeSeconds:play.Kind==PlayKind.Steal?1.2f:4);
}
