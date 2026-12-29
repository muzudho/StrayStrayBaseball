using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;
internal static class NeutralPark
{
    public static void Build(WorldMesh mesh,int venue){
        mesh.Quad(new(-900,-.3f,-900),new(900,-.3f,-900),new(900,-.3f,900),new(-900,-.3f,900),new(66,100,91));
        if(venue==7){
            mesh.Quad(new(-650,-.2f,-900),new(-245,-.2f,-900),new(-245,-.2f,900),new(-650,-.2f,900),new(91,132,154));
            mesh.Line(new(-220,0,-550),new(-220,0,550),7,new(179,155,145));
            for(var i=0;i<10;i++)mesh.Box(new(-210+i*47,22,-300),new(31,44,42),new(99+i*4,90,127));
        }else if(venue==8){
            for(var i=0;i<58;i++){var angle=i*MathF.Tau/58;var p=new Vector3(MathF.Sin(angle)*235,0,MathF.Cos(angle)*235-20);
                mesh.Box(p+new Vector3(0,7,0),new(3,14,3),new(106,79,83));mesh.Box(p+new Vector3(0,20,0),new(22,25,22),new(49,83+i%4*8,77));}
            mesh.Line(new(-175,0,230),new(-85,0,15),7,new(170,151,134));mesh.Box(new(-150,3,162),new(18,6,4),new(179,133,121));
        }else{
            for(var i=0;i<6;i++){var p=new Vector3(i%2==0?-150:150,0,-i/2*65);
                mesh.Box(p+new Vector3(0,22,0),new(1.5f,44,1.5f),new(128,139,160));mesh.Box(p+new Vector3(0,44,0),new(12,2,3),new(255,228,167));}
            for(var i=0;i<6;i++)mesh.Box(new(-230+i*90,15+i%3*8,-310),new(44,30+i%3*16,45),new(122,113,154));
        }
    }
}
