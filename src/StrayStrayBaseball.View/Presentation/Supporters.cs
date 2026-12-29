using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace StrayStrayBaseball.Presentation;
internal sealed class Supporters:IDisposable
{
    private readonly GraphicsDevice device;
    private readonly VertexBuffer flag,drum,stick;
    private readonly VertexPositionColor[] fanVertices;
    private readonly Dictionary<(bool Corner,bool Moon),VertexBuffer> crowds=new();
    public Supporters(GraphicsDevice device){
        this.device=device;
        VertexBuffer Create(WorldMesh m){var b=new VertexBuffer(device,typeof(VertexPositionColor),m.Vertices.Count,BufferUsage.WriteOnly);b.SetData(m.Vertices.ToArray());return b;}
        var body=new WorldMesh();body.Box(new(0,.7f,0),new(.8f,1.4f,.6f),Clubs.Moonstrays.Primary);body.Box(new(0,1.65f,0),new(.55f),new(236,190,156));fanVertices=body.Vertices.ToArray();
        var cloth=new WorldMesh();cloth.Box(new(0,3,0),new(.1f,6,.1f),new(227,207,167));cloth.Quad(new(0,5.9f,0),new(5,5.4f,0),new(5,2.8f,0),new(0,3.4f,0),Clubs.Moonstrays.Primary);
        MoonEmblem(cloth);flag=Create(cloth);
        var d=new WorldMesh();d.Box(new(0,.8f,0),new(1.4f,.8f,1.4f),new(159,81,65));d.Box(new(0,1.23f,0),new(1.5f,.08f,1.5f),new(246,226,178));drum=Create(d);
        var s=new WorldMesh();s.Box(new(0,.65f,0),new(.12f,1.3f,.12f),new(233,200,153));stick=Create(s);
    }
    // Two thin faces keep the gold crescent readable from either side of the waving cloth.
    // Geometry is generated once and shared by all five flags.
    private static void MoonEmblem(WorldMesh mesh){
        const float outer=.95f,inner=.84f,offset=.38f;
        var intersection=(outer*outer-inner*inner+offset*offset)/(2*offset);
        var outerTip=MathF.Acos(intersection/outer);
        var innerTip=MathF.Acos((intersection-offset)/inner);
        foreach(var z in new[]{-.025f,.025f}){
            Vector3 Point(int step,bool cutout){
                var tip=cutout?innerTip:outerTip;
                var angle=tip+(MathF.Tau-2*tip)*step/24;
                var radius=cutout?inner:outer;
                return new(2.5f+(cutout?offset:0)+radius*MathF.Cos(angle),4.3f+radius*MathF.Sin(angle),z);
            }
            for(var step=0;step<24;step++)mesh.Quad(Point(step,false),Point(step+1,false),Point(step+1,true),Point(step,true),Clubs.Moonstrays.Accent);
        }
    }
    private static Vector3 FanPosition(int i,int stadium)=>stadium==0?new Vector3(-82+(i%12)*2.3f,5+(i/12)*1.2f,-85-(i/12)*3.4f):HomeRunFlight.SeatPosition(i/12,48+i%12)+Vector3.Up*.4f;
    // Stationary spectators share one draw per seating layout/crowd size. Flags and sticks remain animated.
    private VertexBuffer Crowd(int stadium,bool moon){
        var key=(stadium==0,moon);
        if(crowds.TryGetValue(key,out var buffer))return buffer;
        var count=moon?60:6;var vertices=new VertexPositionColor[count*fanVertices.Length];
        for(var i=0;i<count;i++){
            var position=FanPosition(i,stadium);
            for(var j=0;j<fanVertices.Length;j++)vertices[i*fanVertices.Length+j]=new(fanVertices[j].Position+position,fanVertices[j].Color);
        }
        buffer=new(device,typeof(VertexPositionColor),vertices.Length,BufferUsage.WriteOnly);buffer.SetData(vertices);crowds.Add(key,buffer);return buffer;
    }
    public void Draw(BasicEffect effect,bool moon,float seconds,bool quiet,int stadium=0){
        void Render(VertexBuffer buffer,Matrix transform){effect.World=transform;device.SetVertexBuffer(buffer);foreach(var pass in effect.CurrentTechnique.Passes){pass.Apply();device.DrawPrimitives(PrimitiveType.TriangleList,0,buffer.VertexCount/3);}}
        var count=moon?60:6;
        Render(Crowd(stadium,moon),Matrix.Identity);
        for(var i=0;i<count;i++){
            var p=FanPosition(i,stadium);
            if(moon&&i%12==0)Render(flag,Matrix.CreateRotationZ(MathF.Sin(seconds*2+i)*.12f)*Matrix.CreateTranslation(p));
            if(i<2){var d=p+new Vector3(0,0,1.1f);Render(drum,Matrix.CreateTranslation(d));
                var stroke=quiet?.12f:MathF.Sin(seconds*13+i)*.7f+.4f;
                Render(stick,Matrix.CreateRotationX(stroke)*Matrix.CreateTranslation(d+new Vector3(.4f,1.3f,0)));}
        }
    }
    public void Dispose(){foreach(var crowd in crowds.Values)crowd.Dispose();crowds.Clear();flag.Dispose();drum.Dispose();stick.Dispose();}
}
