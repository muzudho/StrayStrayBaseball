using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;
public static class DugoutChecks
{
    private static bool Covers(Vector3 p,Vector3 a,Vector3 b,Vector3 c)
    {
        float Cross(Vector3 u,Vector3 v,Vector3 w)=>(v.X-u.X)*(w.Z-u.Z)-(v.Z-u.Z)*(w.X-u.X);
        var area=Cross(a,b,c);if(MathF.Abs(area)<.00001f)return false;
        var x=Cross(a,b,p);var y=Cross(b,c,p);var z=Cross(c,a,p);
        return area>0 ? x>=-.0001f&&y>=-.0001f&&z>=-.0001f : x<=.0001f&&y<=.0001f&&z<=.0001f;
    }
    public static void Run()
    {
        var ground=new WorldMesh();
        Dugouts.GroundTriangle(ground,new(-145,-.3f,-145),new(145,-.3f,-145),new(0,-.3f,145),Color.White);
        bool Covered(float x,float z)
        {
            var p=new Vector3(x,-.3f,z);
            for(var i=0;i<ground.Vertices.Count;i+=3)
                if(Covers(p,ground.Vertices[i].Position,ground.Vertices[i+1].Position,ground.Vertices[i+2].Position))return true;
            return false;
        }
        foreach(var sign in new[]{-1,1})for(var x=22.5f;x<30;x++)for(var z=-16.5f;z<3;z++)
            if(Covered(x*sign,z))throw new InvalidOperationException("A ground triangle still covers the dugout.");
        foreach(var p in new[]{new Vector2(0,0),new(18,-10),new(-35,-10),new(26,8)})
            if(!Covered(p.X,p.Y))throw new InvalidOperationException("Clipping removed ground outside the dugouts.");
        foreach(var home in new[]{false,true})
        {
            if(Dugouts.Gate(home).Y<=Dugouts.StairBottom(home).Y || Dugouts.Bench(home,0).Y>=0)
                throw new InvalidOperationException("Dugout is not below the playing field.");
        }
        Console.WriteLine("Dugouts PASS: 320 excavated ground samples, retained surrounding ground and below-field stairs/bench.");
    }
}
