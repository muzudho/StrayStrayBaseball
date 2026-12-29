using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;
internal static class ConstrainedStadium
{
    internal static int Rows(int stadium,int segment,bool neutral){
        var site=StadiumConditions.Get(stadium);
        if(site.Lavish)return 8;
        if(site.Shape==StadiumShape.RiverBank&&segment<32||site.Shape is StadiumShape.BuildingWalls or StadiumShape.ReusedYard&&segment<28)return 0;
        if(neutral)return 2;
        return segment is >=40 and <60?5:3;
    }
    internal static float Elevation(int stadium,int segment)=>StadiumConditions.Get(stadium).Shape==StadiumShape.Hillside&&segment<36?(35-segment)/9*1.5f:0;
    private static Vector3 Polar(float radius,float angle,float y)=>new(MathF.Sin(angle)*radius,y,-MathF.Cos(angle)*radius);
    internal static void Build(WorldMesh mesh,int stadium){
        var condition=StadiumConditions.Get(stadium);
        if(condition.Lavish){
            mesh.Box(new(-83,17,-137),new(34,20,3),new(226,183,106));mesh.Box(new(-83,17,-135.3f),new(31,17,.3f),new(30,43,65));
            for(var i=0;i<5;i++)mesh.Box(new(-94+i*5.5f,18,-135),new(3,6+i%2*3,.2f),new(123,239,222));
            mesh.Box(new(-98,4,-137),new(2,8,2),new(151,140,158));mesh.Box(new(-68,4,-137),new(2,8,2),new(151,140,158));return;
        }
        if(condition.Shape==StadiumShape.RiverBank){
            for(var i=0;i<32;i++){var a=-.9f+i*1.8f/64;var b=a+1.8f/64;
                mesh.Quad(Polar(110,a,.03f),Polar(110,b,.03f),Polar(235,b,.03f),Polar(235,a,.03f),new(58,118,157));
                if(i%3==0)mesh.Line(Polar(148,a,.05f),Polar(148,b,.05f),.35f,new(132,184,192));}
        }else if(condition.Shape is StadiumShape.BuildingWalls or StadiumShape.ReusedYard){
            for(var i=0;i<7;i++){var angle=-.85f+i*.115f;var p=Polar(130,angle,0);var height=condition.Shape==StadiumShape.ReusedYard?10+i%2*4:25+i%3*8;
                mesh.Box(p+new Vector3(0,height/2f,0),new(22,height,18),new(85+i%3*12,92,119));
                if(condition.Shape==StadiumShape.BuildingWalls)for(var row=0;row<4;row++)for(var col=-1;col<=1;col++)mesh.Box(p+new Vector3(col*6,4+row*6,9.06f),new(3,3,.1f),new(222,198,153));}
        }else if(condition.Shape==StadiumShape.Hillside){
            for(var i=0;i<36;i++){var a=-.9f+i*1.8f/64;var b=a+1.8f/64;var y=Elevation(stadium,i);
                mesh.Quad(Polar(111,a,0),Polar(111,b,0),Polar(111,b,y+1),Polar(111,a,y+1),new(121,113,106));
                mesh.Quad(Polar(124,a,y+4),Polar(124,b,y+4),Polar(168,b,y+12),Polar(168,a,y+12),new(87,116,85));}
        }
    }
}
