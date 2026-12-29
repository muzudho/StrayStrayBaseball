using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace StrayStrayBaseball.Presentation;
// Static reusable primitives; deployment is entirely a function of the saved weather clock.
internal sealed class RainScene : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly VertexBuffer cube,roll,drops,puddles;
    public RainScene(GraphicsDevice device){
        this.device=device;
        VertexBuffer Buffer(WorldMesh m){var b=new VertexBuffer(device,typeof(VertexPositionColor),m.Vertices.Count,BufferUsage.WriteOnly);b.SetData(m.Vertices.ToArray());return b;}
        var m=new WorldMesh();m.Box(Vector3.Zero,Vector3.One,Color.White);cube=Buffer(m);
        m=new();m.Cylinder(new(0,-.5f,0),.5f,1,Color.White);roll=Buffer(m);
        m=new();for(var i=0;i<850;i++){
            var x=(i*71%233)-116f;var z=35-(i*113%175);var y=2+i*43%72;
            m.Quad(new(x,y,z),new(x+.05f,y,z),new(x+.28f,y-1.8f,z),new(x+.23f,y-1.8f,z),new Color(160,186,202));
        }drops=Buffer(m);
        m=new();for(var i=0;i<32;i++){
            var x=(i*37%110)-55f;var z=-7-i*29%82;
            if(new Vector2(x,z).Length()>99)continue;
            for(var j=0;j<20;j++){Vector3 Point(int n)=>new(x+MathF.Cos(n*MathF.Tau/20)*(1.2f+i%4),.075f,z+MathF.Sin(n*MathF.Tau/20)*(.6f+i%3));
                m.Triangle(new(x,.075f,z),Point(j),Point(j+1),new Color(73,105,127));}
        }puddles=Buffer(m);
    }
    public static Vector3 Site(int i)=>i==0?new(0,.15f,-18.4f):PlayMotion.Bases[i-1]+new Vector3(0,.15f,0);
    public static float Deployment(float seconds)=>Math.Clamp((seconds-8)/14,0,1);
    public static MotionFrame Retire(MotionFrame frame,float seconds){
        var actors=frame.Actors.Select(a=>{
            if(a.Position.Y<-.1f)return a;
            var progress=Math.Clamp(seconds/10,0,1);var target=PlayMotion.ReturnPath(a.Position,a.Home,a.PlayerIndex);
            return a with{Position=PlayMotion.Along(target,progress),Pose=new(Gait:seconds*9,Speed:progress<1?1:0,Sit:progress>=1?1:0),Glove=false};
        }).ToArray();
        var people=(frame.Staff??[]).Where(s=>s.Role is StaffRole.Manager or StaffRole.Scorer or StaffRole.Owner).ToList();
        var p=Math.Clamp(seconds/4,0,1);
        people.Add(new(StaffRole.PlateUmpire,null,false,new(0,0,3.25f*(1-p)),MathF.PI,Gait:seconds*9,Speed:p<1?1:0,Signal:p>=1?1:0));
        for(var i=0;i<5;i++)foreach(var side in new[]{-1,1}){
            var site=Site(i);var size=i==0?10:5;var f=Deployment(seconds);
            var target=site+new Vector3(side*(size/2+.55f),0,-size/2+size*f);target.Y=0;
            var start=new Vector3(side*28,Dugouts.FloorY,-9);
            var arrive=Math.Clamp(seconds/8,0,1);var pos=PlayMotion.Along(PlayMotion.ExitPath(side>0,0,target),arrive);
            people.Add(new(StaffRole.Groundskeeper,null,false,pos,0,Gait:seconds*8,Speed:seconds<22?1:0));
        }
        return frame with{Actors=actors,Staff=people,Ball=Vector3.Zero};
    }
    public void Draw(BasicEffect effect,float seconds){
        void Render(VertexBuffer b,Matrix world,Color color){effect.World=world;effect.DiffuseColor=color.ToVector3();device.SetVertexBuffer(b);foreach(var pass in effect.CurrentTechnique.Passes){pass.Apply();device.DrawPrimitives(PrimitiveType.TriangleList,0,b.VertexCount/3);}}
        Render(puddles,Matrix.Identity,Color.White);
        var f=Deployment(seconds);var blue=new Color(30,112,222);
        if(seconds>=8)for(var i=0;i<5;i++){
            var site=Site(i);var size=i==0?10:5;
            if(f>0)Render(cube,Matrix.CreateScale(size,.035f,Math.Max(.01f,size*f))*Matrix.CreateTranslation(site+new Vector3(0,0,-size/2+size*f/2)),blue);
            if(f<1){
                var diameter=.65f*(1-f)+.08f;
                var front=site+new Vector3(0,.35f,-size/2+size*f);
                Render(roll,Matrix.CreateScale(diameter,size,diameter)*Matrix.CreateRotationZ(MathF.PI/2)*Matrix.CreateTranslation(front),blue);
                // Exposed pale sheet layers distinguish a moving roll from the flat blue cover.
                for(var side=-1;side<=1;side+=2)
                    Render(roll,Matrix.CreateScale(diameter*.84f,.035f,diameter*.84f)*Matrix.CreateRotationZ(-side*MathF.PI/2)*Matrix.CreateTranslation(front+new Vector3(side*(size/2+.025f),0,0)),new Color(213,230,239));
            }
        }
        Render(drops,Matrix.CreateTranslation(0,-(seconds*17%18),0),new Color(153,174,188));
        effect.DiffuseColor=Vector3.One;
    }
    public void Dispose(){cube.Dispose();roll.Dispose();drops.Dispose();puddles.Dispose();}
}

