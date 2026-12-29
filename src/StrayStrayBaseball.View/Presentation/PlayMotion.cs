using Microsoft.Xna.Framework;

namespace StrayStrayBaseball.Presentation;

internal readonly record struct PlayerPose(float Gait=0,float Speed=0,float Throw=0,float Swing=0,
    float Catch=0,float Sit=0,bool Batting=false,bool OnDeck=false,bool CarryBat=false);
internal sealed record ActorFrame(Club Club,bool Home,int Slot,Vector3 Position,float Facing,PlayerPose Pose,bool Glove,int PlayerIndex=-1);
internal sealed record MotionFrame(IReadOnlyList<ActorFrame> Actors,Vector3 Ball,Vector3 BatPosition,float BatFacing,float Swing,IReadOnlyList<StaffActor>? Staff=null);

internal static class PlayMotion
{
    public const float PitchSeconds=PlayTiming.PitchSeconds, ExchangeSeconds=PlayTiming.ExchangeSeconds;
    public static readonly Vector3 BatterBox=new(-1.1f,0,.1f);
    public static Vector3 OnDeckCircle(bool home)=>new(home?13:-13,0,6);
    public static int? OnDeckSlot(Match match,PlayEvent? play,float age){
        if(match.Fixture.Rainout||match.Rain is not null||match.Finished&&play is null||IsExchange(play,age))return null;
        var batter=play?.BatterSlot??match.BatterSlot;
        var advanced=play is not null&&play.Change is null&&play.Kind is not (PlayKind.Steal or PlayKind.CaughtStealing)&&age>ActionSeconds(play);
        return (batter+(advanced?2:1))%9;
    }
    private static PlayerPose WaitingPose(float age)=>new(Swing:.05f+.03f*MathF.Sin(age*2),Batting:true,OnDeck:true);
    private static IReadOnlyList<Vector3> CircleToPlate(bool home)=>[OnDeckCircle(home),new(home?4:-4,0,3),BatterBox];
    public static readonly Vector3[] Bases=[new(0,0,0),new(19.4f,0,-19.4f),new(0,0,-38.8f),new(-19.4f,0,-19.4f),new(0,0,0)];
    public static readonly Vector3[] Fielders=[new(0,0,-18.4f),new(18,0,-23),new(-18,0,-23),new(10,0,-34),
        new(-10,0,-34),new(34,0,-70),new(0,0,-85),new(-34,0,-70),new(0,0,1.8f)];
    public static float ActionSeconds(PlayEvent p)=>PlayTiming.ActionSeconds(p);
    public static float Duration(PlayEvent p)=>PlayTiming.Duration(p);
    public static bool IsExchange(PlayEvent? p,float age)=>p is {HalfEnded:true} && age>=ActionSeconds(p);
    public static int Fielder(PlayEvent p)=>p.Timing is {} timing && p.Kind is PlayKind.GroundOut or PlayKind.FlyOut or PlayKind.Single or PlayKind.Double
        ? p.Kind==PlayKind.GroundOut || p.GroundBall?.FielderSlot is 3 or 4 ? timing.AngleDegrees<-12?2:timing.AngleDegrees>12?3:4 : timing.AngleDegrees<-12?7:timing.AngleDegrees>12?5:6
        :p.FoulCatch?.FielderSlot??p.GroundBall?.FielderSlot??(p.Kind==PlayKind.GroundOut?(p.Number%2==0?3:4)
        :p.Kind==PlayKind.FlyOut?5+p.Number%3:p.Number%2==0?5:7);
    public static Vector3 FieldTarget(PlayEvent p){
        var target=OriginalTarget(p);
        if(p.Timing is {} timing)target=TimingRules.Redirect(target,timing.AngleDegrees);
        if(SpinRules.Airborne(p)&&p.Spin is {} spin){target*=SpinRules.Range(spin);target=TimingRules.Redirect(target,Math.Clamp(TimingRules.Bearing(target)+SpinRules.Cut(spin),-43,43));}
        return target;
    }
    private static Vector3 OriginalTarget(PlayEvent p)
    {
        if(p.FoulCatch is {} foul)return new(foul.X,0,foul.Z);
        if(p.GroundBall is {} ground)return ground.Target();
        var side=p.Number%2==0?1:-1;
        return p.Kind switch
        {
            PlayKind.GroundOut=>new(side*12,0,-27),
            PlayKind.FlyOut=>Fielders[5+p.Number%3]+new Vector3(side*7,0,9),
            PlayKind.Double=>new(side*46,0,-84),
            _=>new(side*28,0,-59)
        };
    }
    public static Vector3 Along(IReadOnlyList<Vector3> points,float progress)
    {
        if(points.Count==0)throw new ArgumentException("A path needs points.");
        if(points.Count==1)return points[0];
        var length=0f;for(var i=1;i<points.Count;i++)length+=Vector3.Distance(points[i-1],points[i]);
        var distance=Math.Clamp(progress,0,1)*length;
        for(var i=1;i<points.Count;i++)
        {
            var segment=Vector3.Distance(points[i-1],points[i]);
            if(distance<=segment)return Vector3.Lerp(points[i-1],points[i],segment<.0001f?1:distance/segment);
            distance-=segment;
        }
        return points[^1];
    }
    public static Vector3 RunnerPosition(RunnerMove move,float progress)
    {
        List<Vector3> route=[move.From==0?BatterBox:Bases[move.From]];
        for(var b=move.From+1;b<=move.To;b++)route.Add(Bases[b]);
        return Along(route,progress);
    }
    private static float Facing(Vector3 direction,float fallback=0)=>
        direction.X*direction.X+direction.Z*direction.Z<.00001f?fallback:MathF.Atan2(direction.X,direction.Z);
    private static Vector3 Approach(bool home)=>new(home?19:-19,0,7);
    public static Vector3 PersonBench(bool home,int member)=>member<11?Dugouts.Bench(home,member):StaffMotion.BenchForMember(home,member);
    public static IReadOnlyList<Vector3> ReturnPath(Vector3 start,bool home,int slot)
    {
        var bench=PersonBench(home,slot);var sign=home?1:-1;
        return [start,new(sign*19,0,Math.Min(-20,start.Z)),Approach(home),Dugouts.Gate(home),
            new(sign*26,-.2f,3),Dugouts.StairBottom(home),new(sign*26,Dugouts.FloorY,bench.Z),bench];
    }
    public static IReadOnlyList<Vector3> ExitPath(bool home,int slot,Vector3 destination)
    {
        var bench=PersonBench(home,slot);var sign=home?1:-1;
        List<Vector3> path=[bench,new(sign*26,Dugouts.FloorY,bench.Z),Dugouts.StairBottom(home),
            new(sign*26,-.2f,3),Dugouts.Gate(home),Approach(home)];
        if(destination.Z<-17)path.Add(new(sign*19,0,-20));
        path.Add(destination);return path;
    }
    private static ActorFrame Travel(Club club,bool home,int slot,IReadOnlyList<Vector3> path,float progress,float age,bool glove,
        float sitAtStart=0,float sitAtEnd=0)
    {
        var p=Math.Clamp(progress,0,1);var position=Along(path,p);
        var tangent=Along(path,Math.Min(1,p+.002f))-Along(path,Math.Max(0,p-.002f));
        var sit=p<=0?sitAtStart:p>=1?sitAtEnd:sitAtStart*Math.Clamp(1-p*12,0,1)+sitAtEnd*Math.Clamp((p-.92f)/.08f,0,1);
        var settled=sitAtEnd>0 ? (home?-MathF.PI/2:MathF.PI/2) : 0;
        var facing=Facing(tangent,settled);
        facing+=MathHelper.WrapAngle(settled-facing)*Math.Clamp((p-.9f)/.1f,0,1);
        return new(club,home,slot,position,facing,
            new(age*12+slot,.001f<p&&p<.999f&&tangent.LengthSquared()>.00000001f?1:0,Sit:sit),glove);
    }
    private static ActorFrame Bench(Club club,bool home,int slot)=>new(club,home,slot,Dugouts.Bench(home,slot),
        home?-MathF.PI/2:MathF.PI/2,new(Sit:1),false);

    public static MotionFrame Sample(Match match,PlayEvent? play,float age)
    {
        var change=play?.Change;
        var frame=SampleCore(match,change is null?play:null,change is null?age:0);
        var actors=frame.Actors.Select(a=>{
            var member=change is not null&&change.Home==a.Home&&a.Slot==0?change.Outgoing:match.PlayerIndex(a.Home,a.Slot);
            var atBench=Vector3.DistanceSquared(a.Position,Dugouts.Bench(a.Home,a.Slot))<.0001f;
            return a with{PlayerIndex=member,Position=atBench?PersonBench(a.Home,member):a.Position};
        }).ToList();
        foreach(var club in new[]{match.Fixture.Away,match.Fixture.Home}){
            var home=club.Id==match.Fixture.Home.Id;var order=match.Lineup(home).ToArray();
            if(change is not null&&change.Home==home)order[0]=change.Outgoing;
            var reserves=Enumerable.Range(0,11).Except(order).ToList();
            if(change is not null&&change.Home==home&&change.Incoming>=11)reserves.Add(change.Incoming);
            for(var i=0;i<reserves.Count;i++)actors.Add(Bench(club,home,9+i) with{Position=PersonBench(home,reserves[i]),PlayerIndex=reserves[i]});
        }
        if(change is not null){
            var home=change.Home;var club=home?match.Fixture.Home:match.Fixture.Away;
            var outgoing=actors.FindIndex(a=>a.Club.Id==club.Id&&a.PlayerIndex==change.Outgoing);
            var incoming=actors.FindIndex(a=>a.Club.Id==club.Id&&a.PlayerIndex==change.Incoming);
            actors[outgoing]=Travel(club,home,0,ReturnPath(Fielders[0],home,change.Outgoing),Math.Clamp((age-14)/10,0,1),age,true,sitAtEnd:1) with{PlayerIndex=change.Outgoing};
            var staging=Fielders[0]+new Vector3(1.6f,0,.3f);
            var next=Travel(club,home,actors[incoming].Slot,ExitPath(home,change.Incoming,staging),Math.Clamp((age-10)/4,0,1),age,true,sitAtStart:1);
            if(age>=14)next=next with{Position=Vector3.Lerp(staging,Fielders[0],Math.Clamp((age-14)/2,0,1)),Facing=0,Pose=new(Gait:age*10,Speed:age<16?1:0,Throw:Math.Clamp((age-20)/4,0,1))};
            actors[incoming]=next with{PlayerIndex=change.Incoming};frame=frame with{Ball=new(0,-3,0),Swing=0};
        }
        if(change is null&&play is not null&&age>=ActionSeconds(play)&&!IsExchange(play,age)&&play.Kind is not (PlayKind.Strikeout or PlayKind.HomeRun)){
            var slot=BallFaces.HolderSlot(play,age);
            if(slot is {} held){
                var club=play.BattingHome?match.Fixture.Away:match.Fixture.Home;
                var holder=actors.First(a=>a.Club.Id==club.Id&&a.Slot==held);
                frame=frame with{Ball=holder.Position+Vector3.Up*(play.Kind is PlayKind.Steal or PlayKind.CaughtStealing?1.1f:1.2f)};
            }
        }
        return frame with{Actors=actors,Staff=StaffMotion.Sample(match,play,age)};
    }
    internal static float PickupSeconds(PlayEvent play)=>play.FoulCatch is not null?FoulCatchRules.CatchSeconds:
        play.GroundBall?.PickupSeconds??(play.Kind==PlayKind.GroundOut?1.65f:play.Kind==PlayKind.Double?3.1f:play.Kind==PlayKind.FlyOut?3.0f:2.45f)*(SpinRules.Airborne(play)?SpinRules.Hang(play.Spin):1);
    private static MotionFrame SampleCore(Match match,PlayEvent? play,float age)
    {
        var fixture=match.Fixture;
        if((match.Finished&&match.Rain is null||match.Fixture.Rainout) && play is null)
        {
            var resting=new List<ActorFrame>();
            foreach(var club in new[]{fixture.Away,fixture.Home})
                for(var i=0;i<9;i++)resting.Add(Bench(club,club.Id==fixture.Home.Id,i));
            return new(resting,new(0,-2,0),BatterBox,0,0);
        }
        var battingHome=play?.BattingHome??match.Bottom;
        var offense=battingHome?fixture.Home:fixture.Away;var defense=battingHome?fixture.Away:fixture.Home;
        var batter=play?.BatterSlot??match.BatterSlot;
        var before=play?.BeforeRunners??Enumerable.Range(0,3).Select(i=>
            match.Bases[i]?(match.BaseRunners[i]>=0?match.BaseRunners[i]:(batter+6+i)%9):-1).ToArray();
        var action=play is null?0:ActionSeconds(play);
        var tail=play is null?0:Math.Clamp((age-action)/Math.Max(.01f,Duration(play)-action),0,1);
        var changing=play is {HalfEnded:true} && age>=action;
        List<ActorFrame> actors=[];
        var fielder=play is null?-1:Fielder(play);
        var pickup=play is null?2.45f:PickupSeconds(play);
        var fieldPlay=play is not null && play.Kind is PlayKind.GroundOut or PlayKind.FlyOut or PlayKind.Single or PlayKind.Double;
        var target=play is null?Vector3.Zero:FieldTarget(play);
        var stealing=play?.Kind is PlayKind.Steal or PlayKind.CaughtStealing;
        for(var slot=0;slot<9;slot++)
        {
            var home=defense.Id==fixture.Home.Id;
            var start=Fielders[slot];var end=start;
            var catchPose=0f;var throwPose=0f;
            if(play is null && slot==0)throwPose=Math.Clamp(age/(PitchSeconds*.85f),0,1);
            if(fieldPlay)
            {
                if(slot==fielder)
                {
                    end=target;
                    catchPose=Math.Clamp(1-MathF.Abs(age-pickup)/.75f,0,1);
                    throwPose=age>=pickup?Math.Clamp((age-pickup)/1.0f,0,1):0;
                }
                else if(slot==1 && play!.Kind==PlayKind.GroundOut)
                {
                    end=Bases[1];catchPose=Math.Clamp(1-MathF.Abs(age-(pickup+1.8f))/.8f,0,1);
                }
                else if(slot!=8 && slot!=0)end=start+(target-start)*.075f;
            }
            if(fieldPlay && play!.Kind!=PlayKind.GroundOut && slot==(play.Kind==PlayKind.Double?3:0))
                catchPose=Math.Clamp(1-MathF.Abs(age-(pickup+2.1f))/.7f,0,1);
            if(stealing)
            {
                var stolenBase=play!.Movements[0].To;
                var release=play.Kind==PlayKind.Steal?3.15f:1.2f;
                if(slot==8)throwPose=Math.Clamp((age-(release-.45f))/.9f,0,1);
                if(slot==(stolenBase==2?3:2))
                {
                    end=Bases[stolenBase];
                    catchPose=Math.Max(Math.Clamp(1-MathF.Abs(age-(release+1.3f))/.65f,0,1),
                        play.Kind==PlayKind.CaughtStealing?Math.Clamp(1-MathF.Abs(age-4.38f)/.5f,0,1):0);
                }
            }
            if(play?.Kind==PlayKind.Strikeout && slot==8)catchPose=Math.Clamp(1-age/.6f,0,1);
            var progress=play is null?0:Math.Clamp(age/Math.Max(.1f,pickup-.05f),0,1);
            var position=Vector3.Lerp(start,end,progress);
            if(slot==fielder&&play?.GroundBall is {Boundary:{Irregular:true} hop} ground){
                var contact=GroundBallTrajectory.ContactSeconds(ground);var initial=end-new Vector3(hop.Deflection,0,0);
                var atContact=Vector3.Lerp(start,initial,Math.Clamp(contact/Math.Max(.1f,pickup-.05f),0,1));
                position=age<=contact?Vector3.Lerp(start,initial,progress):Vector3.Lerp(atContact,end,Math.Clamp((age-contact)/Math.Max(.1f,pickup-.05f-contact),0,1));
            }
            var facing=slot==8?MathF.PI:0f;
            if(progress>0&&progress<1)facing=Facing(end-start,facing);
            else if(slot==fielder&&fieldPlay)facing=Facing((play!.Kind==PlayKind.GroundOut?Bases[1]:Fielders[0])-position);
            var pose=new PlayerPose(age*12+slot,progress>0&&progress<1&&Vector3.DistanceSquared(start,end)>.001f?1:0,throwPose,Catch:catchPose);
            if(changing)
            {
                var placed=Array.IndexOf(match.BaseRunners,slot);
                if(!play!.GameEnded&&(slot==match.BatterSlot||slot==(match.BatterSlot+1)%9||placed>=0))
                {
                    var path=ReturnPath(position,home,match.PlayerIndex(home,slot)).ToList();
                    var destination=placed>=0?Bases[placed+1]:slot==match.BatterSlot?BatterBox:OnDeckCircle(home);
                    path.AddRange(ExitPath(home,match.PlayerIndex(home,slot),destination).Skip(1));
                    var arrival=Travel(defense,home,slot,path,tail,age,false,sitAtEnd:0);
                    if(slot==(match.BatterSlot+1)%9&&placed<0&&tail>=1)arrival=arrival with{Facing=Facing(Fielders[0]-arrival.Position),Pose=WaitingPose(age)};
                    actors.Add(arrival);
                }
                else actors.Add(Travel(defense,home,slot,ReturnPath(position,home,match.PlayerIndex(home,slot)),tail,age,false,sitAtEnd:1));
            }
            else if(tail>0 && (fieldPlay || stealing))
                actors.Add(Travel(defense,home,slot,[end,start],tail,age,true));
            else actors.Add(new(defense,home,slot,position,facing,pose,true));
        }
        for(var slot=0;slot<9;slot++)
        {
            var home=offense.Id==fixture.Home.Id;
            var baseIndex=Array.IndexOf(before,slot);
            var nextBatter=(batter+1)%9;
            var waiting=slot==nextBatter&&baseIndex<0;
            var onField=baseIndex>=0||slot==batter||waiting;
            var start=baseIndex>=0?Bases[baseIndex+1]:waiting?OnDeckCircle(home):BatterBox;
            var movement=play?.Movements.FirstOrDefault(m=>m.Slot==slot);
            ActorFrame actor=onField?new(offense,home,slot,start,waiting?Facing(Fielders[0]-start):0,waiting?WaitingPose(age):new(Batting:slot==batter),false):Bench(offense,home,slot);
            if(movement is not null)
            {
                var progress=Math.Clamp((age-.18f)/Math.Max(.1f,action-.6f),0,1);
                var position=RunnerPosition(movement,progress);
                var direction=RunnerPosition(movement,Math.Min(1,progress+.003f))-RunnerPosition(movement,Math.Max(0,progress-.003f));
                actor=new(offense,home,slot,position,Facing(direction),
                    new(age*13+slot,progress>0&&progress<1&&movement.To>movement.From?1:0,
                        Batting:movement.From==0&&age<.28f,Swing:Math.Clamp(age/.35f,0,1)),false);
            }
            if(changing)
            {
                if(play!.GameEnded)
                    actor=onField?Travel(offense,home,slot,ReturnPath(actor.Position,home,match.PlayerIndex(home,slot)),tail,age,false,sitAtEnd:1):actor;
                else
                {
                    var destination=Fielders[slot];
                    var path=onField
                        ? new List<Vector3>{actor.Position,new(home?19:-19,0,Math.Min(-20,actor.Position.Z)),Approach(home),new(home?19:-19,0,-20),destination}
                        : ExitPath(home,match.PlayerIndex(home,slot),destination);
                    actor=Travel(offense,home,slot,path,tail,age,true,sitAtStart:onField?0:1);
                }
            }
            else if(tail>0 && play is not null)
            {
                var plateAppearance=play.Kind is not (PlayKind.Steal or PlayKind.CaughtStealing);
                if(slot==nextBatter && plateAppearance){
                    actor=Travel(offense,home,slot,CircleToPlate(home),tail,age,false);
                    actor=actor with{Pose=actor.Pose with{Batting=true,CarryBat=true}};
                }
                else if(slot==(batter+2)%9&&plateAppearance&&baseIndex<0){
                    actor=Travel(offense,home,slot,ExitPath(home,match.PlayerIndex(home,slot),OnDeckCircle(home)),tail,age,false,sitAtStart:1);
                    actor=actor with{Pose=actor.Pose with{Batting=true,CarryBat=true}};
                    if(tail>=1)actor=actor with{Facing=Facing(Fielders[0]-actor.Position),Pose=WaitingPose(age)};
                }
                else if(movement is {Out:true} or {To:4})
                    actor=Travel(offense,home,slot,ReturnPath(RunnerPosition(movement,1),home,match.PlayerIndex(home,slot)),tail,age,false,sitAtEnd:1);
            }
            if(play is null&&slot==batter)
                actor=actor with{Pose=new(Swing:Math.Clamp((age-.98f)/.27f,0,1),Batting:true)};
            actors.Add(actor);
        }
        var ball=play is null
            ? Vector3.Lerp(new(0,1.65f,-18.4f),new(0,1.05f,0),Math.Clamp((age-.58f)/.65f,0,1))
            : Ball(play,age,pickup,fixture.Home.Id);
        var batting=actors.First(a=>a.Club.Id==offense.Id&&a.Slot==batter);
        var swing=play is null?Math.Clamp((age-.98f)/.27f,0,1):Math.Clamp(age/.35f,0,1);
        return new(actors,ball,batting.Position,batting.Facing,swing);
    }
    private static Vector3 Ball(PlayEvent play,float age,float pickup,int stadium)
    {
        if(play.Kind==PlayKind.HomeRun)return HomeRunFlight.BallAt(Math.Min(HomeRunFlight.Duration,age+1.2f),play.Timing?.AngleDegrees,play.Spin);
        if(play.Kind is PlayKind.Steal or PlayKind.CaughtStealing)
        {
            var move=play.Movements[0];
            var release=play.Kind==PlayKind.Steal?3.15f:1.2f;
            if(age<release)return new(0,1.2f,1.5f);
            var t=Math.Clamp((age-release)/1.3f,0,1);
            return Vector3.Lerp(new(0,1.2f,1.5f),Bases[move.To]+Vector3.Up*1.1f,t)+Vector3.Up*MathF.Sin(t*MathF.PI)*1.0f;
        }
        if(play.Kind==PlayKind.Strikeout)return new(0,1.2f,1.5f);
        if(play.GroundBall is {} ground&&age<pickup){
            var ball=GroundBallTrajectory.Sample(ground,age,stadium);
            return play.Timing is {} timing?Vector3.Transform(ball,Matrix.CreateRotationY(-MathHelper.ToRadians(timing.AngleDegrees-TimingRules.Bearing(ground.Target())))):ball;
        }
        var target=FieldTarget(play)+Vector3.Up*(play.Kind==PlayKind.FlyOut?1.4f:play.GroundBall is not null?GroundBallTrajectory.RestHeight:.2f);
        if(age<pickup)
        {
            var t=Math.Clamp(age/pickup,0,1);
            var height=play.Kind==PlayKind.FlyOut?18:play.Kind==PlayKind.GroundOut ? .55f:play.Kind==PlayKind.Double?9:5;
            return Vector3.Lerp(new(0,1.05f,0),target,t)+Vector3.Up*MathF.Sin(t*MathF.PI)*height*(SpinRules.Airborne(play)?SpinRules.Lift(play.Spin):1)+(SpinRules.Airborne(play)?SpinRules.Bend(target,t,play.Spin):Vector3.Zero);
        }
        if(age<pickup+.3f)return target+Vector3.Up*Math.Clamp((age-pickup)/.3f,0,1);
        var destination=play.Kind==PlayKind.GroundOut?Bases[1]:play.Kind==PlayKind.Double
            ?Fielders[3]+(FieldTarget(play)-Fielders[3])*.075f:Fielders[0];
        var flight=Math.Clamp((age-pickup-.3f)/(play.Kind==PlayKind.GroundOut?1.5f:1.8f),0,1);
        return Vector3.Lerp(target+Vector3.Up, destination+Vector3.Up*1.2f,flight)+Vector3.Up*MathF.Sin(flight*MathF.PI)*1.1f;
    }
}
