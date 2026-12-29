using System.Text.Json;
using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;
public static class OnDeckChecks
{
    internal static Match Example(bool home=false,bool ninth=false){
        var m=new Match(7,new Fixture(Clubs.All[1],Clubs.All[0],1,1));
        while(m.Inning<(ninth?9:1)||m.Bottom!=home)m.ResolveForCheck(PlayKind.Strikeout);
        if(ninth){
            m.ResolveForCheck(PlayKind.Strikeout);m.ResolveForCheck(PlayKind.Strikeout);
            var state=m.Capture();var runs=(int[])state.HomeInnings.Clone();runs[0]=1;
            m=Match.Restore(state with{HomeScore=1,HomeInnings=runs,Statistics=null},m.Fixture);
        }
        return m;
    }
    internal static Match Replacement(){
        var m=Example(true);var state=m.Capture();var roster=state.Rosters!;
        var order=(int[])roster.Home.Clone();order[(m.BatterSlot+1)%9]=9;
        return Match.Restore(state with{Rosters=roster with{Home=order,UsedHome=roster.UsedHome.Append(9).Distinct().ToArray()}},m.Fixture);
    }
    private static void Ready(Match m,PlayEvent? play,float age){
        var frame=PlayMotion.Sample(m,play,age);var expected=PlayMotion.OnDeckSlot(m,play,age);
        var waiting=frame.Actors.Where(a=>a.Pose.OnDeck).ToArray();
        if(expected is {} slot){
            if(waiting.Length!=1||waiting[0].Slot!=slot||waiting[0].Home!=(play?.BattingHome??m.Bottom)||Vector3.Distance(waiting[0].Position,PlayMotion.OnDeckCircle(waiting[0].Home))>.001f)throw new Exception("Wrong on-deck player.");
        }else if(waiting.Length!=0)throw new Exception("Unexpected on-deck player.");
    }
    public static void Run(){
        var count=0;
        foreach(var home in new[]{false,true})foreach(var ninth in new[]{false,true}){
            var m=Example(home,ninth);var before=JsonSerializer.Serialize(m.Capture());Ready(m,null,.7f);
            var waiting=PlayMotion.Sample(m,null,.7f).Actors.Single(a=>a.Pose.OnDeck);
            if(PlayerDataView.Row(m,home?m.Fixture.Home:m.Fixture.Away,waiting.Slot,null,.7f).StateKey!="rowOnDeck")throw new Exception("Missing live row state.");
            if(before!=JsonSerializer.Serialize(m.Capture()))throw new Exception("Rendering mutated match.");count++;
        }
        var wrap=Example();for(var i=0;i<8;i++)wrap.ResolveForCheck(PlayKind.HomeRun);Ready(wrap,null,0);
        if(PlayMotion.Sample(wrap,null,0).Actors.Single(a=>a.Pose.OnDeck).Slot!=0)throw new Exception("Batting order did not wrap.");
        var replacement=Replacement();Ready(replacement,null,0);
        var player=PlayMotion.Sample(replacement,null,0).Actors.Single(a=>a.Pose.OnDeck);
        if(player.PlayerIndex!=9||PlayMotion.Sample(replacement,null,0).Actors.Any(a=>a.PlayerIndex==1&&a.Club.Id==0&&a.Pose.OnDeck))throw new Exception("Stale substituted identity.");
        foreach(var kind in new[]{PlayKind.Single,PlayKind.Double,PlayKind.HomeRun,PlayKind.Strikeout,PlayKind.Steal,PlayKind.CaughtStealing}){
            var m=MotionChecks.Example(kind);var p=m.LastEvent!;Ready(m,p,0);
            var start=PlayMotion.Sample(m,p,PlayTiming.ActionSeconds(p)).Actors.Single(a=>a.Pose.OnDeck);
            if(kind is not (PlayKind.Steal or PlayKind.CaughtStealing)){
                var walking=PlayMotion.Sample(m,p,PlayTiming.ActionSeconds(p)+2).Actors.Where(a=>a.Club.Id==start.Club.Id&&(a.Slot==start.Slot||a.Slot==(start.Slot+1)%9)).ToArray();
                if(walking.Length!=2||walking.Any(a=>!a.Pose.CarryBat))throw new Exception("Batter lost bat during the handoff.");
                var arriving=PlayMotion.Sample(m,p,PlayTiming.Duration(p)).Actors.Single(a=>a.Club.Id==start.Club.Id&&a.Slot==start.Slot);
                if(Vector3.Distance(arriving.Position,PlayMotion.BatterBox)>.001)throw new Exception("Next batter did not reach plate.");
            }
            Ready(m,p,PlayTiming.Duration(p));count++;
        }
        var final=MotionChecks.Example(PlayKind.Strikeout,final:true);
        Ready(final,final.LastEvent,0);Ready(final,null,0);
        foreach(var home in new[]{false,true}){
            var circle=PlayMotion.OnDeckCircle(home);
            if(circle.Z<=0||Math.Abs(circle.X)<10||Vector3.Distance(circle,StaffMotion.CoachBox(home))<5)throw new Exception("Unsafe circle placement.");
        }
        Console.WriteLine($"On-deck PASS: {count} waiting/plate/steal cases, ninth inning, order wrap, replaced identity, row state, final retirement and read-only sampling.");
    }
}
