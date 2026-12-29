using System.Text.Json;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;
public static class ScoutingChecks
{
    public static void Run(){
        var ui=new UiCatalog();var count=0;
        foreach(var home in Clubs.All)foreach(var away in Clubs.All.Where(c=>c.Id!=home.Id)){
            var m=new Match(7,new Fixture(away,home,1,1));var before=JsonSerializer.Serialize(m.Capture());
            if(ScoutingStory.UsesRoom(m)!=(home.Id!=0&&away.Id!=0))throw new Exception("Wrong scouting context.");
            foreach(var paused in new[]{false,true})foreach(var pending in new[]{false,true}){
                var key=ScoutingStory.Line(m,paused,false,pending);_=ui[key];
                if(!key.StartsWith("scout",StringComparison.Ordinal))throw new Exception("Own-team cheer in scouting context.");
            }
            if(before!=JsonSerializer.Serialize(m.Capture()))throw new Exception("Scouting changed the match.");count++;
        }
        var example=new Match(7,new Fixture(Clubs.All[1],Clubs.All[2],1,1));example.ResolveForCheck(PlayKind.HomeRun);
        if(ScoutingStory.Line(example,false,false,true)!="scoutWatching"||ScoutingStory.Line(example,false,false,false)!="scoutHomer")throw new Exception("Scouting revealed a pending result.");
        var final=MotionChecks.Example(PlayKind.Strikeout,final:true);
        if(ScoutingStory.Line(final,false,false,true)!="scoutWatching")throw new Exception("Final out revealed before animation.");
        foreach(var key in new[]{"scoutWatching","scoutPaused","scoutFinished","scoutRainout","scoutRain","scoutRelief","scoutHomer","scoutHit","scoutOut","scoutRunning"}){
            var lines=ui[key].Split('\n');if(lines.Length>3||lines.Any(line=>line.Length>15))throw new Exception("Scouting dialogue exceeds narrow bubble.");
        }
        var tiles=Enumerable.Range(0,4).Select(p=>ScoutingStory.Tile(3073,1409,p)).ToArray();
        if(tiles.Sum(t=>t.Width*t.Height)!=3073*1409||tiles.SelectMany((a,i)=>tiles.Skip(i+1).Select(b=>a.Intersects(b))).Any(x=>x))throw new Exception("Time atlas crop overlap.");
        foreach(var name in new[]{"scouting-room-phases-v001.png","lilifa-scouting-v001.png"}){
            var file=Path.Combine(AppContext.BaseDirectory,"Assets","Story",name);
            var bytes=File.ReadAllBytes(file);
            if(bytes.Length<24||!bytes.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}))throw new Exception("Missing generated scouting art.");
        }
        foreach(var key in new[]{"scoutBadge","scoutRainout","scoutRain","scoutRelief","scoutRunning","scoutHit","scoutOut","scoutFinished"})_=ui[key];
        Console.WriteLine($"Scouting PASS: {count} club pairings, owner/opponent context, neutral dialogue, pending-result guard, four atlas regions and generated assets.");
    }
}
