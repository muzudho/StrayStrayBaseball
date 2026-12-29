using Microsoft.Xna.Framework;
namespace StrayStrayBaseball;
public enum GroundMaterial { Soil, NaturalGrass, Rubber, ElasticResin, CorkComposite }
public sealed record GroundMaterialInfo(string NameKey,float Rebound,float RollingDrag,float SeamRoughness);
public static class GroundMaterials
{
    public const float InfieldRadius=42f,OutfieldRadius=110f;
    private static readonly GroundMaterialInfo[] Materials=[
        new("materialSoil",.45f,.65f,.25f),new("materialGrass",.30f,.85f,.15f),
        new("materialRubber",.70f,.40f,.12f),new("materialResin",.85f,.25f,.08f),new("materialCork",.55f,.60f,.18f)];
    private static readonly (GroundMaterial Infield,GroundMaterial Outfield)[] Fields=[
        (GroundMaterial.Soil,GroundMaterial.NaturalGrass),(GroundMaterial.Rubber,GroundMaterial.ElasticResin),
        (GroundMaterial.Soil,GroundMaterial.CorkComposite),(GroundMaterial.ElasticResin,GroundMaterial.Rubber),
        (GroundMaterial.CorkComposite,GroundMaterial.ElasticResin),(GroundMaterial.Soil,GroundMaterial.Rubber),
        (GroundMaterial.Rubber,GroundMaterial.NaturalGrass),(GroundMaterial.Soil,GroundMaterial.NaturalGrass),
        (GroundMaterial.CorkComposite,GroundMaterial.NaturalGrass),(GroundMaterial.Rubber,GroundMaterial.ElasticResin)];
    public static GroundMaterialInfo Get(GroundMaterial material)=>Materials[(int)material];
    public static (GroundMaterial Infield,GroundMaterial Outfield) For(int stadium)=>Fields[stadium];
    public static GroundMaterial At(int stadium,Vector2 point)=>point.Length()<=InfieldRadius?Fields[stadium].Infield:Fields[stadium].Outfield;
    public static float BoundaryChance(int stadium){var pair=For(stadium);return pair.Infield==pair.Outfield?0:Math.Clamp(.08f+MathF.Abs(Get(pair.Infield).Rebound-Get(pair.Outfield).Rebound)*.5f+(Get(pair.Infield).SeamRoughness+Get(pair.Outfield).SeamRoughness)*.08f,.08f,.32f);}
}
public sealed record GroundBoundary(float X,float Z,float Fraction,GroundMaterial From,GroundMaterial To,
    bool Irregular,float HopHeight,float Deflection,bool CausedHit=false);
public sealed record GroundBallPath(float TargetX,float TargetZ,int FielderSlot,float PickupSeconds,float ExtraSeconds,GroundBoundary? Boundary=null)
{
    public Vector3 Target()=>new(TargetX,0,TargetZ);
}
public static class GroundBallTrajectory
{
    public static float ContactSeconds(GroundBallPath path)=>path.Boundary is {} b?path.PickupSeconds*b.Fraction:float.PositiveInfinity;
    public const float RestHeight=.42f;
    public static Vector3 Sample(GroundBallPath path,float age,int stadium){
        var t=Math.Clamp(age/path.PickupSeconds,0,1);var target=new Vector2(path.TargetX,path.TargetZ);Vector2 position;float y;
        if(path.Boundary is {} b){
            var point=new Vector2(b.X,b.Z);
            if(t<=b.Fraction){var local=t/b.Fraction;position=Vector2.Lerp(Vector2.Zero,point,local);
                y=MathHelper.Lerp(1.05f,RestHeight,local)+MathF.Abs(MathF.Sin(local*MathF.Tau*2))*.45f*GroundMaterials.Get(b.From).Rebound*(1-local);
            }else{var local=(t-b.Fraction)/(1-b.Fraction);position=Vector2.Lerp(point,target,local);
                y=RestHeight+MathF.Abs(MathF.Sin(local*MathF.Tau*2))*.3f*GroundMaterials.Get(b.To).Rebound*(1-local)+(b.Irregular?MathF.Sin(local*MathF.PI)*b.HopHeight:0);
            }
        }else{position=Vector2.Lerp(Vector2.Zero,target,t);y=MathHelper.Lerp(1.05f,RestHeight,t)+MathF.Abs(MathF.Sin(t*MathF.Tau*3))*.5f*GroundMaterials.Get(GroundMaterials.For(stadium).Infield).Rebound*(1-t);}
        return new(position.X,y,position.Y);
    }
    public static void Validate(GroundBallPath path,int stadium,PlayKind kind){
        if(kind is not (PlayKind.GroundOut or PlayKind.Single or PlayKind.Double)||!float.IsFinite(path.TargetX)||!float.IsFinite(path.TargetZ)||
            path.TargetZ>=-5||new Vector2(path.TargetX,path.TargetZ).Length()>109||path.FielderSlot is <1 or >7||
            !float.IsFinite(path.PickupSeconds)||path.PickupSeconds is <1 or >6||!float.IsFinite(path.ExtraSeconds)||path.ExtraSeconds is <0 or >2)throw new InvalidDataException("Invalid ground-ball path.");
        if(path.Boundary is {} b){
            var pair=GroundMaterials.For(stadium);
            if(!float.IsFinite(b.X)||!float.IsFinite(b.Z)||!float.IsFinite(b.Fraction)||b.Fraction is <=0 or >=1||
                MathF.Abs(new Vector2(b.X,b.Z).Length()-GroundMaterials.InfieldRadius)>.02f||b.From!=pair.Infield||b.To!=pair.Outfield||b.From==b.To||
                !float.IsFinite(b.HopHeight)||b.HopHeight is <0 or >3||!float.IsFinite(b.Deflection)||MathF.Abs(b.Deflection)>6||
                !b.Irregular&&(b.HopHeight!=0||b.Deflection!=0||b.CausedHit)||b.CausedHit&&kind!=PlayKind.Single)throw new InvalidDataException("Invalid material boundary contact.");
        }
    }
}
