using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;

namespace StrayStrayBaseball.Presentation;

// Small shared low-poly models: silhouette and cloth remain baseball, not body armor.
internal sealed class UniformPlayer : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly BasicEffect effect;
    private readonly VertexBuffer gloveMesh;
    private readonly Dictionary<(int,bool,bool),VertexBuffer> bodies=[];
    private readonly Dictionary<string,Texture2D> lettering=[];
    private readonly WindowsFontRasterizer rasterizer=new();
    public UniformPlayer(GraphicsDevice device)
    {
        this.device=device;
        var glove=new WorldMesh();glove.Box(new(-.46f,.88f,.13f),new(.27f,.28f,.24f),new Color(150,96,54));
        gloveMesh=new VertexBuffer(device,typeof(VertexPositionColor),glove.Vertices.Count,BufferUsage.WriteOnly);
        gloveMesh.SetData(glove.Vertices.ToArray());
        effect=new BasicEffect(device) { TextureEnabled=true, VertexColorEnabled=false,
            LightingEnabled=false, FogEnabled=false };
    }
    internal static WorldMesh Build(Club club,bool home,bool robot)
    {
        var kit=home?club.Home:club.Away;
        var m=new WorldMesh();
        var skin=robot?new Color(170,194,193):new Color(229,179,143);
        var dark=new Color(39,34,54);
        // Shoes, socks, tapered trousers and gold/club side piping.
        foreach(var x in new[]{-.17f,.17f})
        {
            m.Box(new(x,.10f,.055f),new(.25f,.2f,.48f),dark);
            m.Box(new(x,.24f,0),new(.19f,.15f,.27f),kit.Cap);
            m.Box(new(x,.53f,0),new(.24f,.55f,.31f),kit.Pants);
            var side=x<0?x-.125f:x+.125f;
            m.Box(new(side,.55f,0),new(.018f,.62f,.32f),kit.Trim);
        }
        m.Box(new(0,.83f,0),new(.61f,.19f,.38f),kit.Pants);
        m.Box(new(0,.9f,0),new(.64f,.065f,.41f),dark);
        m.Box(new(0,.9f,.218f),new(.10f,.07f,.025f),kit.Trim);
        // Shaped jersey with narrow, flat collar and clear chest.
        Vector3 a=new(-.29f,.94f,.22f),b=new(.29f,.94f,.22f),c=new(.35f,1.54f,.22f),d=new(-.35f,1.54f,.22f);
        m.Quad(a,b,c,d,kit.Jersey);
        m.Quad(new(.29f,.94f,-.22f),new(-.29f,.94f,-.22f),new(-.35f,1.54f,-.22f),new(.35f,1.54f,-.22f),WorldMesh.Shade(kit.Jersey,.87f));
        m.Quad(a,d,new(-.35f,1.54f,-.22f),new(-.29f,.94f,-.22f),WorldMesh.Shade(kit.Jersey,.8f));
        m.Quad(b,new(.29f,.94f,-.22f),new(.35f,1.54f,-.22f),c,WorldMesh.Shade(kit.Jersey,.9f));
        m.Quad(d,c,new(.35f,1.54f,-.22f),new(-.35f,1.54f,-.22f),kit.Jersey);
        m.Box(new(0,1.22f,.229f),new(.018f,.55f,.012f),kit.Trim);
        foreach(var y in new[]{1.02f,1.14f,1.43f,1.52f})
            m.Box(new(.025f,y,.242f),new(.023f,.023f,.014f),kit.Ink);
        m.Box(new(0,1.56f,0),new(.25f,.028f,.30f),kit.Trim);
        foreach(var sign in new[]{-1,1})
        {
            var x=sign*.425f;
            m.Box(new(x,1.40f,0),new(.22f,.30f,.42f),kit.Sleeve);
            m.Box(new(x,1.25f,0),new(.23f,.035f,.43f),kit.Trim);
            m.Box(new(x,1.19f,0),new(.16f,.08f,.28f),dark); // balanced suit visible at cuff only
            m.Box(new(x,1.05f,.01f),new(.16f,.25f,.25f),skin);
            m.Box(new(x,.87f,.02f),new(.18f,.15f,.25f),skin);
        }
        // Flat embroidered sleeve badge; little regulated status light on belt.
        m.Box(new(-.545f,1.4f,.03f),new(.018f,.105f,.12f),club.Accent);
        m.Box(new(.26f,.9f,.221f),new(.055f,.035f,.02f),DuskPalette.Mint);
        // Neck, angular head, baseball cap and brim.
        m.Box(new(0,1.61f,0),new(.20f,.12f,.23f),skin);
        m.Box(new(0,1.80f,0),new(.38f,.34f,.35f),skin);
        m.Box(new(0,1.98f,0),new(.43f,.15f,.40f),kit.Cap);
        m.Box(new(0,1.925f,.26f),new(.45f,.045f,.27f),kit.Cap);
        m.Box(new(0,1.99f,.207f),new(.09f,.085f,.012f),kit.Trim);
        if(robot)
        {
            m.Box(new(0,1.81f,.182f),new(.31f,.12f,.015f),dark);
            foreach(var x in new[]{-.085f,.085f})m.Box(new(x,1.82f,.195f),new(.052f,.035f,.012f),DuskPalette.Mint);
            m.Box(new(0,1.67f,.15f),new(.18f,.025f,.02f),club.Accent);
        }
        else foreach(var x in new[]{-.075f,.075f})
            m.Box(new(x,1.83f,.181f),new(.035f,.035f,.012f),dark);
        // Small compact fictional powered items. No extra gameplay advantage is implemented.
        if(club.Id==0)
        {
            foreach(var x in new[]{-.35f,.35f})
            {
                m.Cylinder(new(x,.66f,-.13f),.09f,.31f,kit.Cap,8);
                m.Cylinder(new(x,.72f,-.13f),.094f,.16f,kit.Jersey,8);
                m.Cylinder(new(x,.64f,-.13f),.06f,.04f,dark,8);
                m.Box(new(x,.82f,-.228f),new(.07f,.026f,.014f),DuskPalette.Mint);
            }
        }
        else if(club.Id==1)
        {
            foreach(var y in new[]{1.275f,1.315f})m.Box(new(-.55f,y,0),new(.018f,.012f,.36f),kit.Trim);
            m.Box(new(-.565f,1.32f,.08f),new(.045f,.045f,.07f),club.Accent);
        }
        else if(club.Id==2)
        {
            m.Box(new(-.56f,1.46f,.02f),new(.02f,.11f,.02f),new Color(91,140,76));
            m.Box(new(-.56f,1.52f,.02f),new(.06f,.045f,.07f),club.Accent);
        }
        else
            m.Box(new(0,1.26f,-.232f),new(.45f,.40f,.018f),new Color(231,234,214)); // flush e-paper number
        return m;
    }
    public void Draw(Club club,bool home,int number,ClubPlayer person,Vector3 position,float turn,
        Matrix view,Matrix projection,bool glove)
    {
        var key=(club.Id,home,person.Robot);
        if(!bodies.TryGetValue(key,out var buffer))
        {
            var mesh=Build(club,home,person.Robot);
            buffer=new VertexBuffer(device,typeof(VertexPositionColor),mesh.Vertices.Count,BufferUsage.WriteOnly);
            buffer.SetData(mesh.Vertices.ToArray()); bodies.Add(key,buffer);
        }
        var world=Matrix.CreateScale(person.Width,person.Height,1)*Matrix.CreateRotationY(turn)*Matrix.CreateTranslation(position);
        DrawBody(buffer,world,view,projection);
        var kit=home?club.Home:club.Away;
        device.BlendState=BlendState.AlphaBlend;device.DepthStencilState=DepthStencilState.DepthRead;
        effect.View=view;effect.Projection=projection;effect.World=world;
        Decal(club.Wordmark, new(-.275f,1.19f,.247f),new(.275f,1.19f,.247f),new(.275f,1.42f,.247f),new(-.275f,1.42f,.247f),kit.Ink);
        Decal(number.ToString("00"),new(.20f,1.02f,-.252f),new(-.20f,1.02f,-.252f),new(-.20f,1.43f,-.252f),new(.20f,1.43f,-.252f),
            club.Id==3?new Color(29,67,66):kit.Ink);
        if(glove)
        {
            device.BlendState=BlendState.Opaque;device.DepthStencilState=DepthStencilState.Default;
            bodyEffect!.World=world;bodyEffect.View=view;bodyEffect.Projection=projection;
            device.SetVertexBuffer(gloveMesh);
            foreach(var pass in bodyEffect.CurrentTechnique.Passes)
            {pass.Apply();device.DrawPrimitives(PrimitiveType.TriangleList,0,gloveMesh.VertexCount/3);}
        }
        device.BlendState=BlendState.Opaque;device.DepthStencilState=DepthStencilState.Default;
    }
    private BasicEffect? bodyEffect;
    private void DrawBody(VertexBuffer buffer,Matrix world,Matrix view,Matrix projection)
    {
        bodyEffect??=new BasicEffect(device){VertexColorEnabled=true,LightingEnabled=false};
        bodyEffect.World=world;bodyEffect.View=view;bodyEffect.Projection=projection;
        device.SetVertexBuffer(buffer);
        foreach(var pass in bodyEffect.CurrentTechnique.Passes)
        {pass.Apply();device.DrawPrimitives(PrimitiveType.TriangleList,0,buffer.VertexCount/3);}
    }
    private void Decal(string value,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
    {
        if(!lettering.TryGetValue(value,out var texture))
        {
            using var stream=new MemoryStream(rasterizer.Rasterize(value,48));
            texture=Texture2D.FromStream(device,stream,rgba=>{
                for(var i=0;i<rgba.Length;i+=4){rgba[i]=(byte)(rgba[i]*rgba[i+3]/255);rgba[i+1]=(byte)(rgba[i+1]*rgba[i+3]/255);rgba[i+2]=(byte)(rgba[i+2]*rgba[i+3]/255);}
            });lettering.Add(value,texture);
        }
        effect.Texture=texture;effect.DiffuseColor=color.ToVector3();
        VertexPositionTexture[] vertices=[new(a,new(0,1)),new(b,new(1,1)),new(c,new(1,0)),new(a,new(0,1)),new(c,new(1,0)),new(d,new(0,0))];
        foreach(var pass in effect.CurrentTechnique.Passes)
        {pass.Apply();device.DrawUserPrimitives(PrimitiveType.TriangleList,vertices,0,2);}
    }
    public void Dispose(){foreach(var v in bodies.Values)v.Dispose();foreach(var t in lettering.Values)t.Dispose();effect.Dispose();bodyEffect?.Dispose();gloveMesh.Dispose();}
}
