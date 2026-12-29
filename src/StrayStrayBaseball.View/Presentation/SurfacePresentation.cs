using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;
public static class SurfacePresentation
{
    public static Color ColorOf(GroundMaterial material)=>material switch{
        GroundMaterial.Soil=>new(192,143,125),GroundMaterial.NaturalGrass=>new(85,125,100),
        GroundMaterial.Rubber=>new(72,120,143),GroundMaterial.ElasticResin=>new(135,143,173),_=>new(174,142,96)};
    public static string IrregularMessageKey(PlayEvent play,float age)=>play.GroundBall?.Boundary?.CausedHit==true&&age>=PlayTiming.ActionSeconds(play)?"irregularHit":"irregularBounce";
    public static bool IrregularVisible(PlayEvent? play,float age)=>play?.GroundBall is {Boundary:{Irregular:true}} ground&&age>=GroundBallTrajectory.ContactSeconds(ground);
}
