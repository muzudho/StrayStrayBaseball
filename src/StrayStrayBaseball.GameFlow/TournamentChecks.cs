using System.Text.Json;
using StrayStrayBaseball.Persistence;
namespace StrayStrayBaseball;
public static class TournamentChecks
{
    public static Match FinishCurrent(SeriesSchedule schedule,int seed=7){
        var f=schedule.Current;var match=new Match(seed,f,schedule.StartingLineup(f.Home.Id),schedule.StartingLineup(f.Away.Id));
        if(!f.Rainout)for(var i=0;i<1000&&!match.Finished;i++)match.Advance();return match;
    }
    public static SeriesSchedule AtPhase(int phase){var s=new SeriesSchedule();for(var i=0;i<100&&s.Phase!=phase;i++)s.Complete(FinishCurrent(s,i));return s;}
    public static void Run(){
        ExtraInningChecks.Run();LiveLeagueChecks.Run();
        if(typeof(Match).Assembly.GetReferencedAssemblies().Any(a=>a.Name is "StrayStrayBaseball.View" or "StrayStrayBaseball.GameFlow" or "StrayStrayBaseball.Core"))throw new Exception("Engine depends on flow or rendering.");
        var schedule=new SeriesSchedule();var rain=0;var broadcast=0;
        for(var turn=0;turn<198;turn++){
            var fixture=schedule.Current;var match=FinishCurrent(schedule,turn);var stage=schedule.Phase;var previousYear=schedule.Year;
            if(!fixture.ContainsMoon&&fixture.Focus.Id==0)throw new Exception("Eliminated club was treated as playing.");
            if(!fixture.ContainsMoon)broadcast++;if(fixture.Rainout)rain++;
            schedule.Observe(match,.8f);var before=JsonSerializer.Serialize(schedule.Capture());
            if(schedule.Observe(match,.8f)||before!=JsonSerializer.Serialize(schedule.Capture()))throw new Exception("Concurrent results applied twice.");
            var save=SaveChecks.Snapshot(match,schedule.CompletedGames) with{League=schedule.Capture(),StandingsVisible=true,RosterSource=2};
            var loaded=SaveStore.Parse(JsonSerializer.Serialize(save));var restored=new SeriesSchedule();restored.Restore(loaded.CompletedGames,loaded.League);
            if(restored.Current!=fixture||JsonSerializer.Serialize(restored.Capture())!=JsonSerializer.Serialize(schedule.Capture()))throw new Exception("Tournament restore differs.");
            schedule.Observe(match,1);var current=schedule.Standings();
            if(current.Sum(r=>r.Wins)!=current.Sum(r=>r.Losses)||current.Sum(r=>r.Games)!=schedule.Games.Count(g=>g.Processed&&!g.Rainout)*2||current.Sum(r=>r.Rainouts)!=schedule.Games.Count(g=>g.Processed&&g.Rainout)*2)
                throw new Exception("Standings count wins, losses or rain incorrectly.");
            var expectedParticipants=current.Where(r=>r.Participating).Take(SeasonRules.Qualifiers(stage)).Select(r=>r.Club.Id).ToArray();
            schedule.Complete(match);
            if(stage!=schedule.Phase&&stage<3&&!schedule.Capture().Participants.SequenceEqual(expectedParticipants))throw new Exception("Wrong qualifiers.");
            if(stage==3&&schedule.Phase==0&&(schedule.Year!=previousYear+1||schedule.Capture().Participants.Length!=7))throw new Exception("New spring did not reopen participation.");
        }
        if(schedule.Year!=3||schedule.Phase!=0||schedule.Week!=1||rain==0||broadcast==0)throw new Exception("Season cycle, rain or neutral broadcasts absent.");
        var initial=new SeriesSchedule();var weekTwo=initial.Games.Where(g=>g.Week==2).ToArray();
        if(weekTwo.GroupBy(g=>(g.Away,g.Home)).Any(g=>g.Count()!=3))throw new Exception("Occasional same-opponent Sunday cards absent.");
        var encounters=initial.Games.SelectMany(g=>new[]{(A:g.Away,B:g.Home),(A:g.Home,B:g.Away)}).Where(p=>p.A==0).GroupBy(p=>p.B).Select(g=>g.Count()).ToArray();
        if(encounters.Distinct().Count()<2)throw new Exception("Schedule was an even round robin.");
        var old=new SeriesSchedule();old.Restore(17);if(old.Current!=SeriesSchedule.At(17))throw new Exception("Legacy fixture changed.");
        old.Complete(FinishCurrent(old));if(old.IsLegacy||old.Phase!=0||old.Week!=1)throw new Exception("Legacy completion did not enter spring.");
        foreach(var member in Enumerable.Range(11,5)){
            var s=new SeriesSchedule();if(!s.AssignStarter(0,0,member))throw new Exception("Staff could not start as pitcher.");
            var f=Fixture.Default;var m=new Match(7,f,s.StartingLineup(0));
            if(m.Pitcher(true)!=member||m.PlayerIndex(true,0)!=member)throw new Exception("Staff assignment did not enter the match.");
            var restored=Match.Restore(m.Capture(),f);if(restored.Pitcher(true)!=member)throw new Exception("Staff lineup did not restore.");
        }
        try{_=new Match(7,Fixture.Default,new[]{0,0,2,3,4,5,6,7,8});throw new Exception("Duplicate lineup allowed.");}catch(InvalidDataException){}
        Console.WriteLine($"Tournament PASS: two complete four-season years, 198 watch slots, live/idempotent standings, {rain} televised rainouts, {broadcast} neutral games, qualifiers, legacy fixtures and staff starters.");
    }
}
