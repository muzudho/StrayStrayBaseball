namespace StrayStrayBaseball;
internal static class PitchTimingGenerator
{
    // A separate, reproducible sample: never consumes the outcome random stream.
    internal static PitchTiming Create(Match match,PlayEvent play,uint salt){
        uint Mix(uint x){x^=x>>16;x*=0x7feb352d;x^=x>>15;x*=0x846ca68b;return x^(x>>16);}
        var sample=Mix(salt ^ (uint)play.Number*2654435761u);
        var defense=play.BattingHome?match.Fixture.Away:match.Fixture.Home;
        var offense=play.BattingHome?match.Fixture.Home:match.Fixture.Away;
        var pitcher=TimingRules.Profile(defense.Id,match.Pitcher(!play.BattingHome));
        var batter=TimingRules.Profile(offense.Id,match.PlayerIndex(play.BattingHome,play.BatterSlot));
        var minimum=Math.Max(100,pitcher.MaxKph-18);
        var kph=minimum+(int)(sample%(uint)(pitcher.MaxKph-minimum+1));
        var left=batter.Batting==BatSide.Left||batter.Batting==BatSide.Switch&&(defense.Id+match.Pitcher(!play.BattingHome))%3!=0;
        var jitter=(int)(Mix(sample)%(uint)(2*TimingRules.TimingJitterMs+1))-TimingRules.TimingJitterMs;
        var error=TimingRules.ArrivalMs(batter.WaitingKph)+jitter-TimingRules.ArrivalMs(kph);
        return new(kph,batter.WaitingKph,error,left,TimingRules.Angle(error,left));
    }
}
