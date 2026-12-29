using Microsoft.Xna.Framework;
namespace StrayStrayBaseball;
public sealed record ClubRegion(Vector2 Position,bool Outdoor,bool RegionalBudget,float OwnerShare);
public static class ClubRegions
{
    private static readonly ClubRegion[] Regions=[
        new(new(0,0),true,false,.9f),new(new(1,1),true,true,.2f),new(new(-1,2),true,false,.8f),
        new(new(2,-1),true,true,.2f),new(new(7,3),true,false,.85f),new(new(-6,-2),true,true,.2f),new(new(9,-5),true,false,.8f)];
    public static ClubRegion Get(int club)=>Regions[club];
    public static float Distance(int a,int b)=>Vector2.Distance(Regions[a].Position,Regions[b].Position);
}
