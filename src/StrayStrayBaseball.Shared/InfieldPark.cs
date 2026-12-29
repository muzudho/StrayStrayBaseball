using Microsoft.Xna.Framework;
namespace StrayStrayBaseball;
public enum InfieldSeating { Grandstand, GroundBenches, BuildingWall, None }
public sealed record InfieldParkInfo(float FoulWidth,InfieldSeating Seating,int Rows,int OccupancyPercent);
public static class InfieldParks
{
    private static readonly InfieldParkInfo[] Parks=[
        new(24,InfieldSeating.Grandstand,8,4),new(8,InfieldSeating.BuildingWall,0,0),
        new(16,InfieldSeating.GroundBenches,1,12),new(10,InfieldSeating.GroundBenches,1,12),
        new(20,InfieldSeating.Grandstand,3,10),new(18,InfieldSeating.None,0,0),
        new(12,InfieldSeating.GroundBenches,1,10),new(18,InfieldSeating.None,0,0),
        new(14,InfieldSeating.GroundBenches,1,8),new(8,InfieldSeating.BuildingWall,0,0)];
    public static InfieldParkInfo Get(int stadium)=>Parks[stadium];
    // Along the foul line, then perpendicular into foul territory. Same coordinates in rules and mesh.
    public static Vector3 Point(int side,float along,float depth,float y=0)=>new(side*(along+depth)/MathF.Sqrt(2),y,(-along+depth)/MathF.Sqrt(2));
    public static float Depth(float x,float z)=>(MathF.Abs(x)+z)/MathF.Sqrt(2);
    public static bool Occupied(int stadium,int row,int column,int side)=>
        (row*37+column*19+(side>0?23:7))%100<Get(stadium).OccupancyPercent;
    public static string SeatingKey(InfieldSeating seating)=>seating switch{
        InfieldSeating.Grandstand=>"infieldStand",InfieldSeating.GroundBenches=>"infieldBenches",InfieldSeating.BuildingWall=>"infieldWall",_=>"infieldNone"};
}
public sealed record FoulCatchPath(float X,float Z,int FielderSlot);
public static class FoulCatchRules
{
    public const float CatchSeconds=4.1f;
    public static void Validate(FoulCatchPath path,int stadium,PlayKind kind){
        var depth=InfieldParks.Depth(path.X,path.Z);var along=(MathF.Abs(path.X)-path.Z)/MathF.Sqrt(2);
        if(kind!=PlayKind.FlyOut||!float.IsFinite(path.X)||!float.IsFinite(path.Z)||path.Z>=0||
            depth<1||depth>InfieldParks.Get(stadium).FoulWidth-.99f||along is <47.99f or >64.01f||path.FielderSlot!=(path.X>0?1:2))
            throw new InvalidDataException("Invalid saved foul catch.");
    }
}
