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
    private readonly Dictionary<(int,bool,bool,bool,bool),VertexBuffer> bodies=[];
    private readonly Dictionary<string,Texture2D> lettering=[];
    private readonly Dictionary<(int,bool,string,bool,bool),VertexBuffer> limbs=[];
    private readonly WindowsFontRasterizer rasterizer=new();
    public UniformPlayer(GraphicsDevice device)
    {
        this.device=device;
        var glove=new WorldMesh();
        // Rounded leather shell and a darker pocket, cached once for every fielder.
        glove.Ellipsoid(new(0,-.31f,.13f),new(.15f,.17f,.12f),new Color(150,96,54),6,10);
        glove.Ellipsoid(new(0,-.31f,.245f),new(.09f,.11f,.018f),new Color(85,55,35),4,8);
        gloveMesh=new VertexBuffer(device,typeof(VertexPositionColor),glove.Vertices.Count,BufferUsage.WriteOnly);
        gloveMesh.SetData(glove.Vertices.ToArray());
        effect=new BasicEffect(device) { TextureEnabled=true, VertexColorEnabled=false,
            LightingEnabled=false, FogEnabled=false };
    }
    internal static WorldMesh Build(Club club,bool home,bool robot,bool includeLimbs=true,bool female=false,bool owner=false)
    {
        var kit=home?club.Home:club.Away;
        var m=new WorldMesh();
        void Limb(Vector3 center,Vector3 size,Color color){if(female)m.Cylinder(center-Vector3.Up*size.Y/2,Math.Min(size.X,size.Z)/2,size.Y,color);else m.Box(center,size,color);}
        var skin=robot?new Color(170,194,193):new Color(229,179,143);
        var dark=new Color(39,34,54);
        // Shoes, socks, tapered trousers and gold/club side piping.
        if(includeLimbs) foreach(var x in new[]{-.17f,.17f})
        {
            if(female)m.Ellipsoid(new(x,.10f,.055f),new(.125f,.1f,.24f),dark);else m.Box(new(x,.10f,.055f),new(.25f,.2f,.48f),dark);
            Limb(new(x,.24f,0),new(.19f,.15f,.27f),kit.Cap);
            Limb(new(x,.53f,0),new(.24f,.55f,.31f),kit.Pants);
            var side=x<0?x-.125f:x+.125f;
            m.Box(new(side,.55f,0),new(.018f,.62f,.32f),kit.Trim);
        }
        if(female)m.Ellipsoid(new(0,.85f,0),new(.31f,.20f,.205f),kit.Pants);else m.Box(new(0,.83f,0),new(.61f,.19f,.38f),kit.Pants);
        m.Box(new(0,.9f,0),new(.64f,.065f,.41f),dark);
        m.Box(new(0,.9f,.218f),new(.10f,.07f,.025f),kit.Trim);
        // Shaped jersey with narrow, flat collar and clear chest.
        if(female){
            m.Ellipsoid(new(0,1.23f,0),new(.345f,.345f,.235f),kit.Jersey);
            m.Ellipsoid(new(0,1.00f,0),new(.31f,.23f,.21f),kit.Jersey);
        }else{
        Vector3 a=new(-.29f,.94f,.22f),b=new(.29f,.94f,.22f),c=new(.35f,1.54f,.22f),d=new(-.35f,1.54f,.22f);
        m.Quad(a,b,c,d,kit.Jersey);
        m.Quad(new(.29f,.94f,-.22f),new(-.29f,.94f,-.22f),new(-.35f,1.54f,-.22f),new(.35f,1.54f,-.22f),WorldMesh.Shade(kit.Jersey,.87f));
        m.Quad(a,d,new(-.35f,1.54f,-.22f),new(-.29f,.94f,-.22f),WorldMesh.Shade(kit.Jersey,.8f));
        m.Quad(b,new(.29f,.94f,-.22f),new(.35f,1.54f,-.22f),c,WorldMesh.Shade(kit.Jersey,.9f));
        m.Quad(d,c,new(.35f,1.54f,-.22f),new(-.35f,1.54f,-.22f),kit.Jersey);
        }
        m.Box(new(0,1.22f,.229f),new(.018f,.55f,.012f),kit.Trim);
        foreach(var y in new[]{1.02f,1.14f,1.43f,1.52f})
            m.Box(new(.025f,y,.242f),new(.023f,.023f,.014f),kit.Ink);
        m.Box(new(0,1.56f,0),new(.25f,.028f,.30f),kit.Trim);
        if(includeLimbs) foreach(var sign in new[]{-1,1})
        {
            var x=sign*.425f;
            Limb(new(x,1.40f,0),new(.22f,.30f,.42f),kit.Sleeve);
            Limb(new(x,1.25f,0),new(.23f,.035f,.43f),kit.Trim);
            Limb(new(x,1.19f,0),new(.16f,.08f,.28f),dark); // balanced suit visible at cuff only
            Limb(new(x,1.05f,.01f),new(.16f,.25f,.25f),skin);
            Limb(new(x,.87f,.02f),new(.18f,.15f,.25f),skin);
        }
        // Flat embroidered sleeve badge; little regulated status light on belt.
        if(includeLimbs)m.Box(new(-.545f,1.4f,.03f),new(.018f,.105f,.12f),club.Accent);
        m.Box(new(.26f,.9f,.221f),new(.055f,.035f,.02f),DuskPalette.Mint);
        // Neck, angular head, baseball cap and brim.
        m.Box(new(0,1.61f,0),new(.20f,.12f,.23f),skin);
        if(female)m.Ellipsoid(new(0,1.80f,0),new(.205f,.195f,.19f),skin);else m.Box(new(0,1.80f,0),new(.38f,.34f,.35f),skin);
        m.Box(new(0,1.98f,0),new(.43f,.15f,.40f),kit.Cap);
        m.Box(new(0,1.925f,.26f),new(.45f,.045f,.27f),kit.Cap);
        m.Box(new(0,1.99f,.207f),new(.09f,.085f,.012f),kit.Trim);
        if(owner&&club.Id==0){
            var hair=new Color(241,197,99);
            m.Ellipsoid(new(0,1.77f,-.20f),new(.22f,.22f,.13f),hair);
            foreach(var sign in new[]{-1,1})for(var i=0;i<3;i++)m.Ellipsoid(new(sign*.22f,1.64f-i*.10f,-.12f),new(.10f,.095f,.11f),hair,6,10);
        }
        if(robot)
        {
            m.Box(new(0,1.81f,.182f),new(.31f,.12f,.015f),dark);
            foreach(var x in new[]{-.085f,.085f})m.Box(new(x,1.82f,.195f),new(.052f,.035f,.012f),DuskPalette.Mint);
            m.Box(new(0,1.67f,.15f),new(.18f,.025f,.02f),club.Accent);
        }
        else foreach(var x in new[]{-.075f,.075f})
            m.Box(new(x,1.83f,female ? .195f : .181f),new(.035f,.035f,.012f),dark);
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
        else if(club.Id==1 && includeLimbs)
        {
            foreach(var y in new[]{1.275f,1.315f})m.Box(new(-.55f,y,0),new(.018f,.012f,.36f),kit.Trim);
            m.Box(new(-.565f,1.32f,.08f),new(.045f,.045f,.07f),club.Accent);
        }
        else if(club.Id==2 && includeLimbs)
        {
            m.Box(new(-.56f,1.46f,.02f),new(.02f,.11f,.02f),new Color(91,140,76));
            m.Box(new(-.56f,1.52f,.02f),new(.06f,.045f,.07f),club.Accent);
        }
        else if(club.Id==3)
            m.Box(new(0,1.26f,-.232f),new(.45f,.40f,.018f),new Color(231,234,214)); // flush e-paper number
        return m;
    }
    public void Draw(Club club,bool home,int number,ClubPlayer person,Vector3 position,float turn,
        Matrix view,Matrix projection,bool glove,PlayerPose pose=default)
    {
        var key=(club.Id,home,person.Robot,person.Female,person.Owner);
        if(!bodies.TryGetValue(key,out var buffer))
        {
            var mesh=Build(club,home,person.Robot,false,person.Female,person.Owner);
            buffer=new VertexBuffer(device,typeof(VertexPositionColor),mesh.Vertices.Count,BufferUsage.WriteOnly);
            buffer.SetData(mesh.Vertices.ToArray()); bodies.Add(key,buffer);
        }
        var lean=MathF.Sin(pose.Throw*MathF.PI)*.12f+pose.Speed*.08f;
        var bob=MathF.Abs(MathF.Sin(pose.Gait))*.035f*pose.Speed;
        var world=Matrix.CreateRotationX(lean)*Matrix.CreateTranslation(0,bob-.34f*pose.Sit,0)*
            Matrix.CreateScale(person.Width,person.Height,1)*Matrix.CreateRotationY(turn)*Matrix.CreateTranslation(position);
        DrawBody(buffer,world,view,projection);
        Matrix leftForearm=world;
        foreach(var sign in new[]{-1,1})
        {
            var stride=MathF.Sin(pose.Gait+(sign<0?0:MathF.PI))*pose.Speed*(1-pose.Sit);
            var hipAngle=stride*.72f-pose.Sit*MathF.PI/2;
            var kneeAngle=Math.Max(0,-stride)*.8f+pose.Sit*MathF.PI/2;
            var thigh=Matrix.CreateRotationX(hipAngle)*Matrix.CreateTranslation(sign*.17f,.82f,0)*world;
            var calf=Matrix.CreateRotationX(kneeAngle)*Matrix.CreateTranslation(0,-.36f,0)*thigh;
            DrawPart("thigh",club,home,person.Robot,person.Female,thigh,view,projection);
            DrawPart("calf",club,home,person.Robot,person.Female,calf,view,projection);
            var armAngle=-stride*.65f;
            var elbow=-.25f*pose.Speed;
            if(pose.Batting){armAngle=-.9f+MathF.Sin(pose.Swing*MathF.PI)*1.1f;elbow=-.6f;}
            if(sign>0&&pose.Throw>0){armAngle=-MathF.Sin(pose.Throw*MathF.PI)*2.6f;elbow=-MathF.Sin(pose.Throw*MathF.PI)*.6f;}
            if(sign<0&&pose.Catch>0){armAngle=-1.3f*pose.Catch;elbow=-.2f;}
            armAngle=MathHelper.Lerp(armAngle,-.5f,pose.Sit);
            var arm=Matrix.CreateRotationX(armAngle)*Matrix.CreateTranslation(sign*.425f,1.54f,0)*world;
            var forearm=Matrix.CreateRotationX(elbow)*Matrix.CreateTranslation(0,-.31f,0)*arm;
            DrawPart(sign<0?"leftUpper":"rightUpper",club,home,person.Robot,person.Female,arm,view,projection);
            DrawPart("forearm",club,home,person.Robot,person.Female,forearm,view,projection);
            if(sign<0)leftForearm=forearm;
        }
        var kit=home?club.Home:club.Away;
        device.BlendState=BlendState.AlphaBlend;device.DepthStencilState=DepthStencilState.DepthRead;
        effect.View=view;effect.Projection=projection;effect.World=world;
        Decal(club.Wordmark, new(-.275f,1.19f,.247f),new(.275f,1.19f,.247f),new(.275f,1.42f,.247f),new(-.275f,1.42f,.247f),kit.Ink);
        Decal(number.ToString("00"),new(.20f,1.02f,-.252f),new(-.20f,1.02f,-.252f),new(-.20f,1.43f,-.252f),new(.20f,1.43f,-.252f),
            club.Id==3?new Color(29,67,66):kit.Ink);
        if(glove)
        {
            device.BlendState=BlendState.Opaque;device.DepthStencilState=DepthStencilState.Default;
            bodyEffect!.World=leftForearm;bodyEffect.View=view;bodyEffect.Projection=projection;
            device.SetVertexBuffer(gloveMesh);
            foreach(var pass in bodyEffect.CurrentTechnique.Passes)
            {pass.Apply();device.DrawPrimitives(PrimitiveType.TriangleList,0,gloveMesh.VertexCount/3);}
        }
        device.BlendState=BlendState.Opaque;device.DepthStencilState=DepthStencilState.Default;
    }

    private void DrawPart(string part,Club club,bool home,bool robot,bool female,Matrix world,Matrix view,Matrix projection)
    {
        var key=(club.Id,home,part,robot,female);
        if(!limbs.TryGetValue(key,out var buffer))
        {
            var kit=home?club.Home:club.Away;var m=new WorldMesh();
            var skin=robot?new Color(170,194,193):new Color(229,179,143);
            var dark=new Color(39,34,54);
            if(female){
                switch(part){
                    case "thigh":m.Cylinder(new(0,-.36f,0),.13f,.36f,kit.Pants);break;
                    case "calf":m.Cylinder(new(0,-.26f,0),.12f,.26f,kit.Pants);m.Cylinder(new(0,-.32f,0),.11f,.12f,kit.Cap);m.Ellipsoid(new(0,-.36f,.055f),new(.13f,.10f,.24f),dark);break;
                    case "leftUpper":case "rightUpper":m.Cylinder(new(0,-.28f,0),.13f,.28f,kit.Sleeve);m.Cylinder(new(0,-.30f,0),.135f,.035f,kit.Trim);break;
                    default:m.Cylinder(new(0,-.27f,0),.09f,.27f,skin);m.Ellipsoid(new(0,-.32f,.02f),new(.095f,.08f,.115f),skin);break;
                }
            }else switch(part)
            {
                case "thigh":
                    m.Box(new(0,-.18f,0),new(.24f,.36f,.31f),kit.Pants);
                    foreach(var x in new[]{-.125f,.125f})m.Box(new(x,-.18f,0),new(.014f,.36f,.32f),kit.Trim);
                    break;
                case "calf":
                    m.Box(new(0,-.12f,0),new(.22f,.24f,.30f),kit.Pants);
                    m.Box(new(0,-.25f,0),new(.20f,.14f,.28f),kit.Cap);
                    m.Box(new(0,-.36f,.055f),new(.25f,.20f,.48f),dark);
                    foreach(var x in new[]{-.118f,.118f})m.Box(new(x,-.12f,0),new(.014f,.24f,.31f),kit.Trim);
                    break;
                case "leftUpper":
                case "rightUpper":
                    m.Box(new(0,-.14f,0),new(.22f,.28f,.42f),kit.Sleeve);
                    m.Box(new(0,-.29f,0),new(.23f,.035f,.43f),kit.Trim);
                    if(part=="leftUpper")
                    {
                        m.Box(new(-.12f,-.14f,.03f),new(.018f,.105f,.12f),club.Accent);
                        if(club.Id==1)
                        {
                            foreach(var y in new[]{-.25f,-.29f})m.Box(new(-.13f,y,0),new(.016f,.012f,.36f),kit.Trim);
                            m.Box(new(-.15f,-.24f,.08f),new(.04f,.04f,.07f),club.Accent);
                        }
                        if(club.Id==2)
                        {
                            m.Box(new(-.13f,-.08f,.03f),new(.018f,.11f,.018f),new(91,140,76));
                            m.Box(new(-.13f,-.02f,.03f),new(.055f,.04f,.06f),club.Accent);
                        }
                    }
                    break;
                default:
                    m.Box(new(0,-.035f,0),new(.16f,.07f,.28f),dark);
                    m.Box(new(0,-.16f,.01f),new(.16f,.25f,.25f),skin);
                    m.Box(new(0,-.32f,.02f),new(.18f,.15f,.25f),skin);
                    break;
            }
            buffer=new VertexBuffer(device,typeof(VertexPositionColor),m.Vertices.Count,BufferUsage.WriteOnly);
            buffer.SetData(m.Vertices.ToArray());limbs.Add(key,buffer);
        }
        DrawBody(buffer,world,view,projection);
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
    public void Dispose(){foreach(var v in bodies.Values)v.Dispose();foreach(var t in lettering.Values)t.Dispose();foreach(var v in limbs.Values)v.Dispose();effect.Dispose();bodyEffect?.Dispose();gloveMesh.Dispose();}
}
