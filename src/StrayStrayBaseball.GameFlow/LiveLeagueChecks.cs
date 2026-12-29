using System.Text.Json;
namespace StrayStrayBaseball;
public static class LiveLeagueChecks
{
    public static void Run(){
        var aSchedule=new SeriesSchedule();var bSchedule=new SeriesSchedule();
        var a=new LiveLeague(aSchedule);var b=new LiveLeague(bSchedule);
        for(var i=0;i<2000;i++){
            a.Selected=a.Games[i%a.Games.Count].Match.Fixture.EventId;
            a.Tick(.25);if(i%4==3)b.Tick(1);
        }
        if(JsonSerializer.Serialize(a.Capture() with{Selected=-1})!=JsonSerializer.Serialize(b.Capture() with{Selected=-1}))throw new Exception("View choice or frame rate changed live matches.");
        var restoredSchedule=new SeriesSchedule();restoredSchedule.Restore(aSchedule.CompletedGames,aSchedule.Capture());
        var restored=LiveLeague.Restore(restoredSchedule,a.Capture());
        for(var i=0;i<900;i++){a.Tick(.37);restored.Tick(.37);}
        if(JsonSerializer.Serialize(a.Capture())!=JsonSerializer.Serialize(restored.Capture()))throw new Exception("Concurrent clocks did not resume exactly.");
        // Force a long extra-inning game while the other current games are over.
        var schedule=new SeriesSchedule();var live=new LiveLeague(schedule);var state=live.Capture();var extraId=state.Games[0].Id;
        var entries=state.Games.Select((g,i)=>{
            var m=g.Match;
            return i==0?g with{Started=true,Match=m with{Inning=10,BaseRunners=new[]{8,7,-1}},Age=0,Active=false}:
                g with{Started=true,Match=m with{Inning=9,Bottom=true,Finished=true},Age=schedule.Games.Single(f=>f.Id==g.Id).Rainout?RainRules.PresentationSeconds:0,Active=false};
        }).ToArray();
        live=LiveLeague.Restore(schedule,state with{Games=entries});live.Tick(7);
        if(schedule.TimeSlot!=1||!live.Games.Any(g=>g.Match.Fixture.EventId==extraId&&!g.Done))throw new Exception("Next session did not overlap an extra-inning game.");
        var busy=live.Games.Where(g=>g.Started&&!g.Done).SelectMany(g=>new[]{g.Match.Fixture.Home.Id,g.Match.Fixture.Away.Id}).ToArray();
        if(busy.Distinct().Count()!=busy.Length)throw new Exception("A club was double-booked.");
        var saved=LiveLeague.Restore(schedule,live.Capture());
        if(saved.Games.Count!=live.Games.Count)throw new Exception("Overlapping session save lost a game.");
        Console.WriteLine("Live league PASS: independent clocks, view/frame-rate invariance, exact resume, extra-inning overlap and busy-club waiting.");
    }
}
