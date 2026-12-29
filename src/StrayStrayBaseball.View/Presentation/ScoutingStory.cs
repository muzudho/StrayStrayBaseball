using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;
public static class ScoutingStory
{
    public static bool UsesRoom(Match match)=>!match.Fixture.ContainsMoon;
    public static Rectangle Tile(int width,int height,int phase){
        var x=Math.Clamp(phase,0,3)%2;var y=Math.Clamp(phase,0,3)/2;
        return new(x*width/2,y*height/2,(x+1)*width/2-x*width/2,(y+1)*height/2-y*height/2);
    }
    public static string Line(Match match,bool paused,bool television,bool pending){
        if(match.Fixture.Rainout)return "scoutRainout";
        if(match.Rain is not null)return "scoutRain";
        if(paused)return "scoutPaused";
        if(pending&&!television)return "scoutWatching";
        if(match.Finished)return "scoutFinished";
        if(match.LastEvent?.Change is not null)return "scoutRelief";
        if(television||match.LastPlay=="HOME RUN")return "scoutHomer";
        return match.LastPlay is "SINGLE" or "DOUBLE"?"scoutHit":match.LastPlay is "OUT" or "FOUL FLY"?"scoutOut":match.LastPlay is "STEAL" or "CAUGHT STEALING"?"scoutRunning":"scoutWatching";
    }
}
