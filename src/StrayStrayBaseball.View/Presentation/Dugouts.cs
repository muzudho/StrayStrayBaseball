using Microsoft.Xna.Framework;

namespace StrayStrayBaseball.Presentation;

internal static class Dugouts
{
    public const float FloorY = -1.45f;
    public const float NearZ = 3, FarZ = -17;
    public static Vector3 Gate(bool home) => new(home ? 26 : -26, 0, 6);
    public static Vector3 StairBottom(bool home) => new(home ? 26 : -26, FloorY, -.5f);
    public static Vector3 Bench(bool home,int slot) => new(home ? 28.5f : -28.5f, FloorY, -14.8f+slot*1.3f);
    public static bool Contains(float x,float z) => MathF.Abs(x)>22 && MathF.Abs(x)<30 && z>FarZ && z<NearZ;

    // Clip away the actual terrain, rather than covering a flat ground plane with a dark box.
    public static void GroundTriangle(WorldMesh mesh,Vector3 a,Vector3 b,Vector3 c,Color color)
    {
        List<List<Vector3>> pieces = [[a,b,c]];
        foreach(var sign in new[]{-1,1})
        {
            var minX=sign<0 ? -30f : 22f; var maxX=sign<0 ? -22f : 30f;
            List<List<Vector3>> kept=[];
            foreach(var polygon in pieces)
            {
                var inside=polygon;
                foreach(var plane in new Func<Vector3,float>[] {p=>p.X-minX,p=>maxX-p.X,p=>p.Z-FarZ,p=>NearZ-p.Z})
                {
                    var outside=Clip(inside,p=>-plane(p));
                    if(outside.Count>=3)kept.Add(outside);
                    inside=Clip(inside,plane);
                    if(inside.Count<3)break;
                }
                // The remainder is inside the hole, and is deliberately not emitted.
            }
            pieces=kept;
        }
        foreach(var polygon in pieces)
            for(var i=1;i<polygon.Count-1;i++)mesh.Triangle(polygon[0],polygon[i],polygon[i+1],color);
    }
    private static List<Vector3> Clip(List<Vector3> polygon,Func<Vector3,float> distance)
    {
        List<Vector3> output=[];
        if(polygon.Count==0)return output;
        var a=polygon[^1];var da=distance(a);
        foreach(var b in polygon)
        {
            var db=distance(b);
            if((da>=0)!=(db>=0))output.Add(Vector3.Lerp(a,b,da/(da-db)));
            if(db>=0)output.Add(b);
            a=b;da=db;
        }
        return output;
    }
    public static void Build(WorldMesh mesh,Club host)
    {
        foreach(var home in new[]{false,true})
        {
            var sign=home?1:-1;
            var primary=home?host.Primary:new Color(91,87,116);
            var outer=sign*30f;var inner=sign*22f;
            var wall=new Color(148,132,145);
            mesh.Quad(new(inner,FloorY,FarZ),new(outer,FloorY,FarZ),new(outer,FloorY,NearZ),new(inner,FloorY,NearZ),new(90,82,110));
            mesh.Box(new(outer,(FloorY-.3f)/2,-7),new(.3f,-.3f-FloorY,20),wall);
            mesh.Box(new(inner,(FloorY-.3f)/2,-7),new(.3f,-.3f-FloorY,20),wall);
            mesh.Box(new(sign*26,(FloorY-.3f)/2,FarZ),new(8,-.3f-FloorY,.3f),wall);
            // Leave a real stair opening at the near end.
            foreach(var offset in new[]{-3f,3f})
                mesh.Box(new(sign*26+offset,(FloorY-.3f)/2,NearZ),new(2,-.3f-FloorY,.3f),wall);
            for(var step=0;step<6;step++)
            {
                var z=2.7f-step*.58f;var top=-.20f-step*.225f;
                mesh.Box(new(sign*26,(top+FloorY)/2,z),new(3.8f,top-FloorY,.6f),new(176,155,151));
                // Painted leading edges separate the recessed steps without adding obstacles.
                mesh.Line(new(sign*26-1.75f,top+.004f,z+.23f),new(sign*26+1.75f,top+.004f,z+.23f),.10f,new(241,217,157));
            }
            mesh.Box(new(sign*28.7f,FloorY+.4f,-7.5f),new(1.05f,.16f,16),new(206,167,115));
            mesh.Box(new(sign*29.3f,FloorY+.87f,-7.5f),new(.14f,.9f,16),new(173,133,99));
            foreach(var z in new[]{-15f,0f})
            {
                mesh.Box(new(sign*28.7f,FloorY+.18f,z),new(.4f,.36f,.5f),primary);
                mesh.Box(new(sign*29.6f,.1f,z),new(.25f,3.2f,.25f),primary);
            }
            mesh.Box(new(sign*26,1.75f,-7),new(8.8f,.28f,21),primary);
            mesh.Box(new(sign*21.6f,1.55f,-7),new(.18f,.28f,20),host.Accent);
            mesh.Box(new(sign*29.6f,.3f,-7),new(.2f,1.7f,20),primary);
            mesh.Box(new(sign*29.45f,.55f,-7),new(.1f,.22f,5),DuskPalette.Amber);
            // Staff sit on the inner bench; the central stair aisle remains open.
            mesh.Box(new(sign*24.1f,FloorY+.4f,-7),new(.9f,.16f,13.8f),new(206,167,115));
            foreach(var z in new[]{-12f,-2f})mesh.Box(new(sign*24.1f,FloorY+.18f,z),new(.35f,.36f,.4f),primary);
            mesh.Box(new(sign*23.2f,FloorY+.38f,-8.3f),new(1.1f,.10f,1.2f),new(234,219,184));
            mesh.Box(new(sign*24.8f,FloorY+.4f,-15.3f),new(.85f,.16f,1.2f),new(206,167,115));
            // Small equipment shelf and drink crate, without obstructing the stairs.
            mesh.Box(new(sign*23.3f,FloorY+.35f,-15.6f),new(1.5f,.7f,1.5f),host.Accent);
            mesh.Box(new(sign*23.3f,FloorY+.78f,-15.6f),new(1.2f,.15f,1.2f),new(239,222,181));
        }
    }
}
