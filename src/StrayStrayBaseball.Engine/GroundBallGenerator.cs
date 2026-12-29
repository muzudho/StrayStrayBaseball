using StrayStrayBaseball.Persistence;
using Microsoft.Xna.Framework;
namespace StrayStrayBaseball;
internal sealed record GroundBallResult(PlayKind Kind,GroundBallPath? Path);
internal static class GroundBallGenerator
{
    internal static GroundBallResult Create(PlayKind kind,int stadium,int number,MatchRandom random,bool force=false){
        if(kind is not (PlayKind.GroundOut or PlayKind.Single or PlayKind.Double))return new(kind,null);
        if(kind!=PlayKind.GroundOut&&!force&&random.NextDouble()>(kind==PlayKind.Single?.7:.5))return new(kind,null);
        var side=number%2==0?1:-1;var deep=kind==PlayKind.GroundOut&&(force||random.NextDouble()<.45);
        var target=kind switch{PlayKind.GroundOut=>deep?new Vector2(side*16,-50):new Vector2(side*12,-27),PlayKind.Double=>new(side*46,-84),_=>new(side*28,-59)};
        var original=target;var fielder=kind==PlayKind.GroundOut?(number%2==0?3:4):number%2==0?5:7;
        var materials=GroundMaterials.For(stadium);var distance=target.Length();var extra=.15f+GroundMaterials.Get(distance>GroundMaterials.InfieldRadius?materials.Outfield:materials.Infield).RollingDrag*.35f+(deep?.45f:0);
        GroundBoundary? boundary=null;
        if(distance>GroundMaterials.InfieldRadius&&materials.Infield!=materials.Outfield){
            var point=target*(GroundMaterials.InfieldRadius/distance);var irregular=force||random.NextDouble()<GroundMaterials.BoundaryChance(stadium);
            var height=irregular?(force?1.8f:.7f+(float)random.NextDouble()*1.5f):0;var deflection=irregular?(force?-4f:((float)random.NextDouble()*2-1)*5):0;
            var hit=irregular&&kind==PlayKind.GroundOut&&(force||random.NextDouble()<.55);
            if(irregular){target.X+=deflection;extra+=.8f;}
            var fraction=point.Length()/(point.Length()+Vector2.Distance(point,target));
            boundary=new(point.X,point.Y,fraction,materials.Infield,materials.Outfield,irregular,height,deflection,hit);
            if(hit)kind=PlayKind.Single;
        }
        var pickup=(fielder is 3 or 4?1.65f:original.Length()>80?3.1f:2.45f)+extra;
        return new(kind,new(target.X,target.Y,fielder,pickup,extra,boundary));
    }
}
