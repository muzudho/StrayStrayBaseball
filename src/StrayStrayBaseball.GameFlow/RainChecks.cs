using System.Text.Json;
using StrayStrayBaseball.Persistence;
namespace StrayStrayBaseball;
public static class RainChecks
{
    public static Match Example(int inning){
        var m=new Match(7);while(m.Inning<inning&&!m.Finished)m.Advance();m.StopForRain();return m;
    }
    public static void Run(){
        foreach(var inning in new[]{1,3,5,6,9}){
            var m=Example(inning);if(!m.Finished||m.Rain?.Official!=(inning>=6)||m.NoGame!=(inning<6))throw new Exception("Rain cutoff differs.");
            var start=JsonSerializer.Serialize(m.Capture());m.Advance();if(start!=JsonSerializer.Serialize(m.Capture()))throw new Exception("Play advanced in rain.");
            m.TickRain(13.7);var saved=JsonSerializer.Serialize(m.Capture());var restored=Match.Restore(JsonSerializer.Deserialize<MatchState>(saved)!,m.Fixture);
            if(saved!=JsonSerializer.Serialize(restored.Capture()))throw new Exception("Rain save differs.");
            restored.TickRain(100);if(restored.Rain?.Seconds!=32)throw new Exception("Rain presentation clock overflow.");
        }
        // Exactly five completed bottoms, not merely the start of the fifth inning.
        var boundary=new Match(7);boundary=Match.Restore(boundary.Capture() with{Inning=5,Bottom=true,Outs=2},boundary.Fixture);
        var before=Match.Restore(boundary.Capture(),boundary.Fixture);before.StopForRain();if(!before.NoGame)throw new Exception("Fifth bottom not complete.");
        while(boundary.Inning==5)boundary.Advance();boundary.StopForRain();if(boundary.NoGame)throw new Exception("Completed fifth bottom rejected.");
        foreach(var completed in new[]{false,true}){
            var schedule=new SeriesSchedule();var fixture=schedule.FixtureFor(schedule.Games.First(g=>!g.Rainout));
            var m=new Match(7,fixture);m=Match.Restore(m.Capture() with{Inning=completed?6:3},fixture);m.StopForRain();m.TickRain(32);
            schedule.RecordLive(m);if(schedule.RecordLive(m))throw new Exception("Rain result recorded twice.");
            if(schedule.Standings().Sum(r=>r.Games)!=(completed?2:0)||schedule.Standings().Sum(r=>r.Rainouts)!=(completed?0:2))throw new Exception("Rain result entered wrong standings column.");
            var copy=new SeriesSchedule();copy.Restore(0,schedule.Capture());
            if(JsonSerializer.Serialize(copy.Standings())!=JsonSerializer.Serialize(schedule.Standings()))throw new Exception("Rain standings did not restore.");
        }
        var live=new LiveLeague(new SeriesSchedule());var saw=false;var noGame=false;var official=false;
        for(var i=0;i<5000&&!(noGame&&official);i++){
            live.Tick(20);foreach(var g in live.Games)if(g.Match.Rain is {} r){saw=true;noGame|=!r.Official;official|=r.Official;}
        }
        if(!saw||!noGame||!official)throw new Exception("Live rain did not produce both outcomes.");
        Console.WriteLine("Rain PASS: before/after five complete innings, no further play, saved deployment clock and live no-game/called results.");
    }
}
