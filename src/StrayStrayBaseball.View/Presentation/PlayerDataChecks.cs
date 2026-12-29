using System.Text.Json;
using StrayStrayBaseball.Persistence;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;
public static class PlayerDataChecks
{
    public static void Run()
    {
        var ui=new UiCatalog();
        foreach(var club in Clubs.All)
        {
            var roster=PlayerDirectory.Roster(club);
            LeagueIdentity.ValidateNumbers(roster);
            if(roster.Count!=9||roster.Select(p=>p.Id).Distinct().Count()!=9||
                roster.Select(p=>p.BattingOrder).Order().SequenceEqual(Enumerable.Range(1,9))==false)
                throw new InvalidOperationException("Invalid named roster.");
            foreach(var p in roster){_=ui[p.NameKey];_=ui[p.OccupationKey];_=ui[p.PositionKey];}
            var replacement=roster.ToArray();replacement[0]=replacement[0] with{Id="replacement"};
            LeagueIdentity.ValidateNumbers(replacement);
        }
        try{LeagueIdentity.RetireNumber(1);throw new Exception("Retirement was accepted.");}catch(InvalidOperationException){}
        var match=MotionChecks.Example(PlayKind.Double);
        var play=match.LastEvent!;
        var offense=play.BattingHome?match.Fixture.Home:match.Fixture.Away;
        var before=JsonSerializer.Serialize(match.Capture());
        var pending=PlayerDataView.Row(match,offense,play.BatterSlot,play,1.2f);
        var done=PlayerDataView.Row(match,offense,play.BatterSlot,play,PlayMotion.ActionSeconds(play)+.1f);
        if(pending.StateKey!="rowRunning"||pending.Stats.Hits!=0||done.Stats.Hits!=1||done.Stats.PlateAppearances!=1)
            throw new InvalidOperationException("Live hit statistics did not follow the play.");
        var steal=MotionChecks.Example(PlayKind.Steal);var sp=steal.LastEvent!;var runner=sp.Movements[0].Slot;
        if(steal.VisibleStatistics(sp.BattingHome,runner,sp,1).Steals!=0||
            steal.VisibleStatistics(sp.BattingHome,runner,sp,PlayMotion.ActionSeconds(sp)+.1f).Steals!=1)
            throw new InvalidOperationException("Live steal statistics were wrong.");
        for(var i=0;i<100;i++)foreach(var club in new[]{match.Fixture.Home,match.Fixture.Away})
            for(var slot=0;slot<9;slot++)_=PlayerDataView.Row(match,club,slot,play,i*.12f);
        if(before!=JsonSerializer.Serialize(match.Capture()))throw new InvalidOperationException("Viewing data changed the match.");
        var legacy=Match.Restore(match.Capture() with{Statistics=null},match.Fixture);
        if(!legacy.PartialStatistics || legacy.Statistics(play.BattingHome,play.BatterSlot).Hits!=0)
            throw new InvalidOperationException("Legacy statistics were fabricated.");
        legacy.Advance();Match.Restore(legacy.Capture(),legacy.Fixture);
        var saved=SaveChecks.Snapshot(match,3,true) with{PlayerDataVisible=true,OpponentData=true,SelectedPlayer=4,PlayerDataPage=1};
        var loaded=SaveStore.Parse(JsonSerializer.Serialize(saved));
        if(!loaded.PlayerDataVisible||!loaded.OpponentData||loaded.SelectedPlayer!=4||loaded.PlayerDataPage!=1)
            throw new InvalidOperationException("Player data view did not persist.");
        for(var seed=0;seed<32;seed++)
        {
            var m=new Match(seed);
            for(var i=0;i<1000&&!m.Finished;i++)m.Advance();
            var s=m.Capture().Statistics!;
            if(s.Home.Sum(p=>p.Runs)!=m.HomeScore||s.Away.Sum(p=>p.Runs)!=m.AwayScore)
                throw new InvalidOperationException("Player runs do not sum to the scoreboard.");
            Match.Restore(m.Capture(),m.Fixture);
        }
        Console.WriteLine("Player data PASS: 63 active profiles, reusable numbers, no retirements, live hit/steal totals, non-mutating views and legacy/save compatibility.");
    }
}
