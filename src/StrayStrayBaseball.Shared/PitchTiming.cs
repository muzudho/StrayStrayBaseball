using Microsoft.Xna.Framework;
namespace StrayStrayBaseball;

public enum BatSide { Right, Left, Switch }
public sealed record TimingProfile(BatSide Batting, int MaxKph, int WaitingKph);
// Stage one: signed milliseconds (positive = late), fair spray angle (positive = right field).
public sealed record PitchTiming(int Kph, int WaitingKph, float ErrorMs, bool LeftBatting, float AngleDegrees);
public static class TimingRules
{
    public const float PitchDistance=18.4f, DegreesPerMs=.5f, FairLimit=40;
    public const int TimingJitterMs=25;
    public static TimingProfile Profile(int club,int member){
        var key=club*31+member*7;
        return new(key%11==0?BatSide.Switch:key%3==0?BatSide.Left:BatSide.Right,
            key%17==0?140:112+key%18,100+(key*3+11)%30);
    }
    public static float ArrivalMs(float kph)=>PitchDistance*3600/kph;
    public static float Angle(float errorMs,bool left)=>Math.Clamp(errorMs*DegreesPerMs*(left?-1:1),-FairLimit,FairLimit);
    public static float Bearing(Vector3 point)=>MathHelper.ToDegrees(MathF.Atan2(point.X,-point.Z));
    public static Vector3 Redirect(Vector3 point,float degrees){
        var delta=MathHelper.ToRadians(degrees-Bearing(point));
        return Vector3.Transform(point,Matrix.CreateRotationY(-delta));
    }
    public static void Validate(PitchTiming value){
        if(value.Kph is <100 or >140||value.WaitingKph is <100 or >129||!float.IsFinite(value.ErrorMs)||Math.Abs(value.ErrorMs)>300||
            !float.IsFinite(value.AngleDegrees)||Math.Abs(value.AngleDegrees-Angle(value.ErrorMs,value.LeftBatting))>.001f)
            throw new InvalidDataException("Invalid pitch timing.");
    }
}
