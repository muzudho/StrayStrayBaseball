using Microsoft.Xna.Framework;
namespace StrayStrayBaseball;
public enum SpinKind { Top, Back, Side, Low }
public sealed record SpinProfile(SpinKind Tendency);
public sealed record BattedSpin(SpinKind Kind,int Strength,int Side=0);
// Stage two is bounded flight variation, not a replacement for the outcome engine.
public static class SpinRules
{
    public static SpinProfile Profile(int club,int member)=>new((SpinKind)((club*7+member)%4));
    public static BattedSpin Create(SpinProfile profile,uint sample,bool left){
        uint Mix(uint x){x^=x>>16;x*=0x7feb352d;x^=x>>15;x*=0x846ca68b;return x^(x>>16);}
        float Noise(uint x)=>(Mix(x)%1001)/1000f-0.5f;
        var vertical=(profile.Tendency==SpinKind.Top?.7f:profile.Tendency==SpinKind.Back?-.7f:0)+Noise(sample);
        var lateral=(profile.Tendency==SpinKind.Side?.7f:0)+Noise(sample^0xa341316cu);
        if(Math.Abs(vertical)<.32f&&Math.Abs(lateral)<.32f)return new(SpinKind.Low,0);
        var side=Math.Abs(lateral)>Math.Abs(vertical);var magnitude=side?Math.Abs(lateral):Math.Abs(vertical);
        return new(side?SpinKind.Side:vertical>0?SpinKind.Top:SpinKind.Back,Math.Clamp((int)(magnitude*100),1,100),side?Math.Sign(lateral)*(left?-1:1):0);
    }
    public static bool Airborne(PlayEvent p)=>p.GroundBall is null&&p.FoulCatch is null&&p.Kind is PlayKind.Single or PlayKind.Double or PlayKind.FlyOut or PlayKind.HomeRun;
    public static float Lift(BattedSpin? s)=>s is null?1:s.Kind==SpinKind.Top?1-.28f*s.Strength/100:s.Kind==SpinKind.Back?1+.28f*s.Strength/100:s.Kind==SpinKind.Low?.9f:1;
    public static float Hang(BattedSpin? s)=>s is null?1:s.Kind==SpinKind.Top?1-.16f*s.Strength/100:s.Kind==SpinKind.Back?1+.16f*s.Strength/100:s.Kind==SpinKind.Low?.95f:1;
    public static float Range(BattedSpin? s)=>s is null?1:s.Kind==SpinKind.Top?1-.08f*s.Strength/100:s.Kind==SpinKind.Back?1+.08f*s.Strength/100:s.Kind==SpinKind.Low?.96f:1;
    public static float Cut(BattedSpin? s)=>s is {Kind:SpinKind.Side}?3*s.Strength/100f*s.Side:0;
    public static Vector3 Bend(Vector3 target,float t,BattedSpin? spin){
        if(spin is not {Kind:SpinKind.Side})return Vector3.Zero;
        var right=new Vector3(-target.Z,0,target.X);if(right.LengthSquared()<.001f)return Vector3.Zero;
        return Vector3.Normalize(right)*(-4*spin.Strength/100f*spin.Side*MathF.Sin(MathF.PI*t));
    }
    public static string Key(SpinKind kind)=>kind switch{SpinKind.Top=>"spinTop",SpinKind.Back=>"spinBack",SpinKind.Side=>"spinSide",_=>"spinLow"};
    public static string HabitKey(SpinKind kind)=>kind switch{SpinKind.Top=>"spinHabitTop",SpinKind.Back=>"spinHabitBack",SpinKind.Side=>"spinHabitSide",_=>"spinHabitLow"};
    public static void Validate(BattedSpin s){if(!Enum.IsDefined(s.Kind)||s.Strength is <0 or >100||s.Kind==SpinKind.Low&&(s.Strength!=0||s.Side!=0)||s.Kind!=SpinKind.Low&&s.Strength==0||s.Kind==SpinKind.Side&&s.Side is not (-1 or 1)||s.Kind!=SpinKind.Side&&s.Side!=0)throw new InvalidDataException("Invalid batted spin.");}
}
