using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace StrayStrayBaseball.Presentation;
internal sealed class Supporters:IDisposable
{
    private readonly GraphicsDevice device;
    private readonly VertexBuffer fan,flag,drum,stick;
    public Supporters(GraphicsDevice device){
        this.device=device;
        VertexBuffer Create(WorldMesh m){var b=new VertexBuffer(device,typeof(VertexPositionColor),m.Vertices.Count,BufferUsage.WriteOnly);b.SetData(m.Vertices.ToArray());return b;}
        var body=new WorldMesh();body.Box(new(0,.7f,0),new(.8f,1.4f,.6f),Clubs.Moonstrays.Primary);body.Box(new(0,1.65f,0),new(.55f),new(236,190,156));fan=Create(body);
        var cloth=new WorldMesh();cloth.Box(new(0,3,0),new(.1f,6,.1f),new(227,207,167));cloth.Quad(new(0,5.9f,0),new(5,5.4f,0),new(5,2.8f,0),new(0,3.4f,0),Clubs.Moonstrays.Primary);
        cloth.Box(new(2.3f,4.4f,.08f),new(1.2f,1.2f,.1f),Clubs.Moonstrays.Accent);flag=Create(cloth);
        var d=new WorldMesh();d.Box(new(0,.8f,0),new(1.4f,.8f,1.4f),new(159,81,65));d.Box(new(0,1.23f,0),new(1.5f,.08f,1.5f),new(246,226,178));drum=Create(d);
        var s=new WorldMesh();s.Box(new(0,.65f,0),new(.12f,1.3f,.12f),new(233,200,153));stick=Create(s);
    }
    public void Draw(BasicEffect effect,bool moon,float seconds,bool quiet){
        void Render(VertexBuffer buffer,Matrix transform){effect.World=transform;device.SetVertexBuffer(buffer);foreach(var pass in effect.CurrentTechnique.Passes){pass.Apply();device.DrawPrimitives(PrimitiveType.TriangleList,0,buffer.VertexCount/3);}}
        var count=moon?60:6;
        for(var i=0;i<count;i++){
            var p=new Vector3(-82+(i%12)*2.3f,5+(i/12)*1.2f,-85-(i/12)*3.4f);
            Render(fan,Matrix.CreateTranslation(p));
            if(moon&&i%12==0)Render(flag,Matrix.CreateRotationZ(MathF.Sin(seconds*2+i)*.12f)*Matrix.CreateTranslation(p));
            if(i<2){var d=p+new Vector3(0,0,1.1f);Render(drum,Matrix.CreateTranslation(d));
                var stroke=quiet?.12f:MathF.Sin(seconds*13+i)*.7f+.4f;
                Render(stick,Matrix.CreateRotationX(stroke)*Matrix.CreateTranslation(d+new Vector3(.4f,1.3f,0)));}
        }
    }
    public void Dispose(){fan.Dispose();flag.Dispose();drum.Dispose();stick.Dispose();}
}
