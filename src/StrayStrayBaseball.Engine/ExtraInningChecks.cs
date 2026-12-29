namespace StrayStrayBaseball;
public static class ExtraInningChecks
{
    public static void Run()
    {
        var m=new Match(7);
        for(var half=0;half<24;half++){
            var inning=half/2+1;
            if(m.Inning!=inning||m.Bottom!=(half%2==1)||m.Outs!=0)throw new Exception("Half-inning progression differs.");
            var next=m.BatterSlot;
            if(inning>=10){
                if(!m.BaseRunners.SequenceEqual(new[]{(next+8)%9,(next+7)%9,-1}))throw new Exception("Tie-break runners do not precede next batter.");
                m=Match.Restore(m.Capture(),m.Fixture);
            }else if(m.Bases.Any(x=>x))throw new Exception("Regulation starts with runners.");
            for(var outs=0;outs<3;outs++)m.ResolveForCheck(PlayKind.Strikeout);
            if(m.Finished!=(half==23))throw new Exception("Tied game ended before twelve innings.");
        }
        var tied=Match.Restore(m.Capture(),m.Fixture);
        if(tied.HomeScore!=0||tied.AwayScore!=0||!tied.Finished)throw new Exception("Twelve-inning draw did not restore.");
        var scoring=new Match(8);
        for(var i=0;i<54;i++)scoring.ResolveForCheck(PlayKind.Strikeout);
        scoring.ResolveForCheck(PlayKind.HomeRun);
        if(scoring.AwayScore!=3||scoring.IndividualStatistics(false,7).Runs!=1||scoring.IndividualStatistics(false,8).Runs!=1)throw new Exception("Automatic runners scored incorrectly.");
        for(var i=0;i<6;i++)scoring.ResolveForCheck(PlayKind.Strikeout);
        if(!scoring.Finished||scoring.Inning!=10)throw new Exception("Extra-inning result did not finish.");
        var old=new Match(9).Capture();
        _=Match.Restore(old with{HomeInnings=new int[9],AwayInnings=new int[9]},Fixture.Default);
        Console.WriteLine("Extra innings PASS: 12-inning draw, both halves of 10-12 start 0 outs/1B/2B, batting order, runner stats, result and legacy save.");
    }
}
