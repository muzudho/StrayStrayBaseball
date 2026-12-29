using System.Text.Json;
using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;
public static class TimingChecks
{
    internal static Match Example(bool left,float error,PlayKind kind=PlayKind.Single){
        var match=MotionChecks.Example(kind);var state=match.Capture();
        return Match.Restore(state with{LastEvent=state.LastEvent! with{Timing=new(115,115,error,left,TimingRules.Angle(error,left))}},match.Fixture);
    }
    public static void Run(){
        if(TimingRules.Angle(-60,false)>=0||TimingRules.Angle(60,false)<=0||TimingRules.Angle(0,false)!=0)throw new Exception("Wrong spray direction.");
        for(var e=-200;e<=200;e++){
            if(TimingRules.Angle(e,false)!=-TimingRules.Angle(e,true)||Math.Abs(TimingRules.Angle(e,false))>40)throw new Exception("Handedness / fair cap.");
        }
        if(TimingRules.ArrivalMs(140)>=TimingRules.ArrivalMs(100))throw new Exception("Speed / arrival.");
        var samples=0;var angles=new HashSet<int>();
        for(var seed=1;seed<=40;seed++){
            var match=new Match(seed,new Fixture(Clubs.All[1],Clubs.All[0],1,1));
            for(var n=0;n<180&&!match.Finished;n++){
                match.Advance();var play=match.LastEvent!;
                if(play.Timing is {} timing){TimingRules.Validate(timing);angles.Add((int)timing.AngleDegrees);samples++;
                    if(play.Kind is PlayKind.Single or PlayKind.Double or PlayKind.FlyOut or PlayKind.GroundOut){
                        if(Math.Abs(TimingRules.Bearing(PlayMotion.FieldTarget(play))-(SpinRules.Airborne(play)?Math.Clamp(timing.AngleDegrees+SpinRules.Cut(play.Spin),-43,43):timing.AngleDegrees))>.002)throw new Exception("Rendered target angle.");
                    }
                }
                var saved=JsonSerializer.Serialize(match.Capture());
                if(play.Timing is not null){
                    _=PitchTimingGenerator.Create(match,play,match.Capture().RandomState);
                    if(JsonSerializer.Serialize(match.Capture())!=saved)throw new Exception("Timing changed outcome random state.");
                }
                var restored=Match.Restore(JsonSerializer.Deserialize<StrayStrayBaseball.Persistence.MatchState>(saved)!,match.Fixture);
                match.Advance();restored.Advance();
                if(JsonSerializer.Serialize(match.Capture())!=JsonSerializer.Serialize(restored.Capture()))throw new Exception("Resume diverged.");
            }
        }
        foreach(var left in new[]{false,true})foreach(var error in new[]{-60,0,60})foreach(var kind in new[]{PlayKind.Single,PlayKind.Double,PlayKind.GroundOut,PlayKind.FlyOut,PlayKind.HomeRun}){
            var match=Example(left,error,kind);var play=match.LastEvent!;
            if(kind!=PlayKind.HomeRun&&Math.Abs(PlayMotion.FieldTarget(play).Length()-PlayMotion.FieldTarget(play with{Timing=null}).Length())>.002f)throw new Exception("Direction changed distance.");
            for(var t=0;t<100;t++){var frame=PlayMotion.Sample(match,play,t/10f);if(!float.IsFinite(frame.Ball.X)||!float.IsFinite(frame.Ball.Y))throw new Exception("Invalid motion.");}
        }
        foreach(var angle in new[]{-40f,0f,40f})for(var i=155;i<=1120;i++){
            var time=i/100f;var ball=HomeRunFlight.BallAt(time,angle);var camera=HomeRunFlight.CameraAt(time,angle);
            var projected=Vector4.Transform(new Vector4(ball,1),Matrix.CreateLookAt(camera.Position,camera.Target,Vector3.Up)*Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(camera.Fov),16f/9,.1f,2500));
            if(projected.W<=0||Math.Abs(projected.X/projected.W)>1||Math.Abs(projected.Y/projected.W)>1)throw new Exception("Rotated broadcast framing.");
        }
        foreach(var value in new[]{new PitchTiming(99,110,0,false,0),new PitchTiming(110,130,0,false,0),new PitchTiming(110,110,float.NaN,false,0),new PitchTiming(110,110,0,false,1)}){
            try{TimingRules.Validate(value);throw new Exception("Invalid timing accepted.");}catch(InvalidDataException){}
        }
        var old=MotionChecks.Example(PlayKind.Single);var legacy=Match.Restore(old.Capture(),old.Fixture);if(legacy.LastEvent!.Timing is not null)throw new Exception("Legacy play changed.");
        if(samples<100||angles.Count<20)throw new Exception("Missing timing diversity.");
        Console.WriteLine($"Timing PASS: {samples} pitches; left/right symmetry, arrival, fair angles, JSON resume, legacy events, motion and rotated broadcasts.");
    }
}
