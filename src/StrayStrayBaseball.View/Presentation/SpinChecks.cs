using System.Text.Json;
using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;
public static class SpinChecks
{
    public static Match Example(SpinKind kind,PlayKind playKind=PlayKind.Double){
        var m=TimingChecks.Example(false,0,playKind);var state=m.Capture();
        return Match.Restore(state with{LastEvent=state.LastEvent! with{Spin=new(kind,kind==SpinKind.Low?0:85,kind==SpinKind.Side?1:0)}},m.Fixture);
    }
    public static void Run(){
        void Check(bool ok,string message){if(!ok)throw new Exception(message);}
        foreach(var kind in Enum.GetValues<SpinKind>()){
            var count=0;var seen=new HashSet<SpinKind>();for(uint n=0;n<10000;n++){var s=SpinRules.Create(new(kind),n,false);SpinRules.Validate(s);if(s.Kind==kind)count++;seen.Add(s.Kind);var left=SpinRules.Create(new(kind),n,true);Check(s.Kind==left.Kind&&s.Strength==left.Strength&&s.Side==-left.Side,"Handedness symmetry");}
            Check(count>(kind==SpinKind.Low?3500:6500)&&seen.Count>1,"Tendency distribution");
            var m=Example(kind);var p=m.LastEvent!;var saved=JsonSerializer.Serialize(m.Capture());var pickup=PlayMotion.PickupSeconds(p);
            for(var i=0;i<=200;i++){var age=i/20f;var frame=PlayMotion.Sample(m,p,age);Check(float.IsFinite(frame.Ball.LengthSquared())&&frame.Ball.Y>=0,"Finite above-ground flight");}
            var before=PlayMotion.Sample(m,p,pickup-.0001f).Ball;var after=PlayMotion.Sample(m,p,pickup).Ball;Check(Vector3.Distance(before,after)<.02f,"Pickup continuity");
            Check(saved==JsonSerializer.Serialize(m.Capture()),"Rendering mutated match");
            var restored=Match.Restore(JsonSerializer.Deserialize<StrayStrayBaseball.Persistence.MatchState>(saved)!,m.Fixture);Check(restored.LastEvent!.Spin==p.Spin,"Saved spin lost");
            foreach(var angle in new[]{-40f,0,40})for(var i=155;i<=1120;i++){
                var time=i/100f;var ball=HomeRunFlight.BallAt(time,angle,p.Spin);var cam=HomeRunFlight.CameraAt(time,angle,p.Spin);
                var v=Vector4.Transform(new Vector4(ball,1),Matrix.CreateLookAt(cam.Position,cam.Target,Vector3.Up)*Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(cam.Fov),16f/9,.1f,2500));
                Check(v.W>0&&Math.Abs(v.X/v.W)<=1&&Math.Abs(v.Y/v.W)<=1,"Spun broadcast framing");
            }
        }
        var top=Example(SpinKind.Top).LastEvent!;var back=Example(SpinKind.Back).LastEvent!;
        Check(PlayMotion.PickupSeconds(top)<PlayMotion.PickupSeconds(back),"Top/back hang order");
        Check(PlayMotion.FieldTarget(top).Length()<PlayMotion.FieldTarget(back).Length(),"Top/back distance order");
        Check(SpinRules.Lift(top.Spin)<SpinRules.Lift(back.Spin),"Top/back lift order");
        Check(HomeRunFlight.SpinLandingTime(top.Spin)<HomeRunFlight.SpinLandingTime(back.Spin),"Home run hang order");
        var side=Example(SpinKind.Side).LastEvent!;Check(TimingRules.Bearing(PlayMotion.FieldTarget(side))>0,"Side landing cut");
        Check(SpinRules.Bend(PlayMotion.FieldTarget(side),0,side.Spin).Length()==0&&SpinRules.Bend(PlayMotion.FieldTarget(side),1,side.Spin).Length()<.001,"Side endpoints");
        var legacy=MotionChecks.Example(PlayKind.Single);Check(Match.Restore(legacy.Capture(),legacy.Fixture).LastEvent!.Spin is null,"Legacy metadata changed");
        foreach(var bad in new[]{new BattedSpin((SpinKind)99,10),new(SpinKind.Top,101),new(SpinKind.Side,10,0),new(SpinKind.Low,1),new(SpinKind.Back,20,1)}){try{SpinRules.Validate(bad);throw new Exception("Invalid spin accepted");}catch(InvalidDataException){}}
        var samples=0;
        for(var seed=1;seed<=12;seed++){
            var m=new Match(seed);for(var n=0;n<150&&!m.Finished;n++){
                m.Advance();var p=m.LastEvent!;if(p.Spin is {} spin){SpinRules.Validate(spin);samples++;}
                var saved=m.Capture();var restored=Match.Restore(saved,m.Fixture);m.Advance();restored.Advance();Check(JsonSerializer.Serialize(m.Capture())==JsonSerializer.Serialize(restored.Capture()),"Resume diverged");
            }
        }
        Check(samples>100,"No generated spins");
        Console.WriteLine($"Spin PASS: 40000 contact samples, four biased distributions, handedness, lift/range/hang, side curve, pickup continuity, broadcast framing, legacy/invalid data and {samples} saved generated spins.");
    }
}
