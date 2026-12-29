using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;
internal enum StaffRole { Manager, Scorer, FirstCoach, ThirdCoach, PlateUmpire, FirstUmpire, SecondUmpire, ThirdUmpire, Owner, Groundskeeper }
internal sealed record StaffActor(StaffRole Role,Club? Club,bool Home,Vector3 Position,float Facing,
    float Gait=0,float Speed=0,float Sit=0,float Signal=0);
internal static class StaffMotion
{
    public static int Member(StaffRole role)=>role switch{StaffRole.Manager=>11,StaffRole.Scorer=>12,StaffRole.FirstCoach=>13,StaffRole.ThirdCoach=>14,StaffRole.Owner=>15,_=>-1};
    public static Vector3 BenchForMember(bool home,int member)=>member switch{11=>ManagerBench(home),12=>ScorerBench(home),13=>CoachBench(home,true),14=>CoachBench(home,false),_=>new(home?24.8f:-24.8f,Dugouts.FloorY,-15.3f)};
    public static Vector3 ManagerBench(bool home)=>new(home?24.1f:-24.1f,Dugouts.FloorY,-12.2f);
    public static Vector3 ScorerBench(bool home)=>new(home?24.1f:-24.1f,Dugouts.FloorY,-8.3f);
    public static Vector3 CoachBench(bool home,bool first)=>new(home?24.1f:-24.1f,Dugouts.FloorY,first?-4.4f:-1.9f);
    public static Vector3 CoachBox(bool first)=>new(first?25.7f:-25.7f,0,-19.3f);
    public static IReadOnlyList<Vector3> ManagerPath(bool home)
    {
        var path=PlayMotion.ExitPath(home,0,new(-1.9f,0,-18.0f)).ToList();path[0]=ManagerBench(home);
        // Enter the shared stair aisle before using the existing unobstructed route.
        path[1]=new(home?26:-26,Dugouts.FloorY,-12.2f);return path;
    }
    internal static int Announcer(Match match,bool home,PlayEvent? play){
        var order=match.Lineup(home);var change=play?.Change;
        return new[]{11,13,14}.FirstOrDefault(member=>!order.Contains(member)&&
            !(change?.Home==home&&(change.Outgoing==member||change.Incoming==member)),11);
    }
    private static StaffActor Announce(StaffActor actor,bool home,int member,float age){
        var path=ManagerPath(home).ToList();path[0]=BenchForMember(home,member);
        path[1]=new(home?26:-26,Dugouts.FloorY,path[0].Z);
        return age<10?Travel(actor with{Facing=0},path,age/8,age,1,0)
            :age<14?actor with{Position=path[^1],Facing=0,Sit=0,Signal=1}
            :Travel(actor,path.AsEnumerable().Reverse().ToArray(),(age-14)/10,age,0,1);
    }
    private static float Facing(Vector3 direction,float fallback)=>direction.LengthSquared()<.00001f?fallback:MathF.Atan2(direction.X,direction.Z);
    private static StaffActor Travel(StaffActor actor,IReadOnlyList<Vector3> path,float progress,float age,float startSit,float endSit)
    {
        var p=Math.Clamp(progress,0,1);var point=PlayMotion.Along(path,p);
        var delta=PlayMotion.Along(path,Math.Min(1,p+.002f))-PlayMotion.Along(path,Math.Max(0,p-.002f));
        var sit=p<=0?startSit:p>=1?endSit:startSit*Math.Clamp(1-p*12,0,1)+endSit*Math.Clamp((p-.92f)/.08f,0,1);
        return actor with{Position=point,Facing=p>=1?actor.Facing:Facing(delta,actor.Facing),
            Gait=age*9,Speed=p>0&&p<1?1:0,Sit=sit};
    }
    public static IReadOnlyList<StaffActor> Sample(Match match,PlayEvent? play,float age)
    {
        var battingHome=play?.BattingHome??match.Bottom;var changing=PlayMotion.IsExchange(play,age);
        var exchange=changing?Math.Clamp((age-PlayMotion.ActionSeconds(play!))/PlayMotion.ExchangeSeconds,0,1):0;
        var retired=(match.Finished||match.Fixture.Rainout)&&play is null;
        List<StaffActor> result=[];
        foreach(var club in new[]{match.Fixture.Away,match.Fixture.Home}){
            var home=club.Id==match.Fixture.Home.Id;var benchFacing=home?-MathF.PI/2:MathF.PI/2;
            bool InPlay(int member)=>match.Lineup(home).Contains(member)||play?.Change is {} moving&&moving.Home==home&&(moving.Outgoing==member||moving.Incoming==member);
            var manager=new StaffActor(StaffRole.Manager,club,home,ManagerBench(home),benchFacing,Sit:1);
            if(play?.Change is {} c&&c.Home==home&&Announcer(match,home,play)==11)
                manager=Announce(manager,home,11,age);
            if(!InPlay(11))result.Add(manager);
            if(!InPlay(12))result.Add(new(StaffRole.Scorer,club,home,ScorerBench(home),benchFacing,Gait:age*2,Sit:1));
            if(!InPlay(15))result.Add(new(StaffRole.Owner,club,home,BenchForMember(home,15),benchFacing,Sit:1));
            foreach(var first in new[]{true,false}){
                if(InPlay(first?13:14))continue;
                var role=first?StaffRole.FirstCoach:StaffRole.ThirdCoach;
                var bench=CoachBench(home,first);var box=CoachBox(first);
                var onField=home==battingHome&&!retired;
                var actor=new StaffActor(role,club,home,onField?box:bench,onField?(first?-MathF.PI/2:MathF.PI/2):benchFacing,Sit:onField?0:1);
                if(changing){
                    var outgoing=home==battingHome;
                    if(outgoing){var route=PlayMotion.ReturnPath(box,home,0).ToList();route[^1]=bench;
                        actor=Travel(actor with{Facing=benchFacing},route,exchange,age,0,1);}
                    else if(!play!.GameEnded){var route=PlayMotion.ExitPath(home,0,box).ToList();route[0]=bench;
                        actor=Travel(actor with{Facing=first?-MathF.PI/2:MathF.PI/2},route,exchange,age,1,0);}
                }
                if(play?.Change is {} substitution&&substitution.Home==home&&Announcer(match,home,play)==(first?13:14))
                    actor=Announce(actor,home,first?13:14,age);
                result.Add(actor);
            }
        }
        var call=play is not null&&play.Change is null&&age>=PlayMotion.ActionSeconds(play)-.6f&&age<=PlayMotion.ActionSeconds(play)+1.0f?1f:0f;
        var plate=new StaffActor(StaffRole.PlateUmpire,null,false,new(0,0,3.25f),MathF.PI,Signal:play?.Kind==PlayKind.Strikeout?call:0);
        if(play?.Change is not null){
            Vector3[] path=[new(0,0,3.25f),new(1.8f,0,-15.5f)];
            plate=age<14?Travel(plate,path,age/8,age,0,0):Travel(plate,path.Reverse().ToArray(),(age-14)/10,age,0,0);
        }
        result.Add(plate);
        result.Add(new(StaffRole.FirstUmpire,null,false,new(23,0,-14),-MathF.PI/2,Signal:play?.Kind==PlayKind.GroundOut||play?.FoulCatch?.FielderSlot==1?call:0));
        result.Add(new(StaffRole.SecondUmpire,null,false,new(4.2f,0,-44),0,Signal:play?.Kind==PlayKind.CaughtStealing?call:0));
        result.Add(new(StaffRole.ThirdUmpire,null,false,new(-23,0,-14),MathF.PI/2,Signal:play?.FoulCatch?.FielderSlot==2?call:0));
        return result;
    }
}
