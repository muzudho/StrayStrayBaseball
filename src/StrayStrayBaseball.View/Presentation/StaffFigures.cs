using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace StrayStrayBaseball.Presentation;
// Shared untextured primitives keep the added people inexpensive to render.
internal sealed class StaffFigures : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly BasicEffect effect;
    private readonly VertexBuffer cube,sphere,cylinder,scorePages,scoreCover;
    public StaffFigures(GraphicsDevice device){
        this.device=device;effect=new(device){VertexColorEnabled=true,LightingEnabled=false};
        var m=new WorldMesh();m.Box(Vector3.Zero,Vector3.One,Color.White);
        cube=new(device,typeof(VertexPositionColor),m.Vertices.Count,BufferUsage.WriteOnly);cube.SetData(m.Vertices.ToArray());
        var round=new WorldMesh();round.Ellipsoid(Vector3.Zero,new Vector3(.5f),Color.White);
        sphere=new(device,typeof(VertexPositionColor),round.Vertices.Count,BufferUsage.WriteOnly);sphere.SetData(round.Vertices.ToArray());
        var tube=new WorldMesh();tube.Cylinder(new(0,-.5f,0),.5f,1,Color.White);
        cylinder=new(device,typeof(VertexPositionColor),tube.Vertices.Count,BufferUsage.WriteOnly);cylinder.SetData(tube.Vertices.ToArray());
        // Shared pages and cover/grid: two draws replace seven separate book boxes.
        VertexBuffer BookBuffer(WorldMesh mesh){var buffer=new VertexBuffer(device,typeof(VertexPositionColor),mesh.Vertices.Count,BufferUsage.WriteOnly);buffer.SetData(mesh.Vertices.ToArray());return buffer;}
        var pages=new WorldMesh();pages.Box(new(0,.99f,.44f),new(.60f,.055f,.40f),Color.White);scorePages=BookBuffer(pages);
        var cover=new WorldMesh();cover.Box(new(0,.95f,.44f),new(.64f,.025f,.44f),Color.White);
        foreach(var x in new[]{-.16f,0,.16f})cover.Box(new(x,1.022f,.44f),new(.008f,.007f,.35f),Color.White);
        foreach(var z in new[]{.34f,.44f,.54f})cover.Box(new(0,1.022f,z),new(.55f,.007f,.008f),Color.White);
        scoreCover=BookBuffer(cover);
    }
    public void Draw(StaffActor actor,Matrix view,Matrix projection){
        effect.View=view;effect.Projection=projection;
        device.BlendState=BlendState.Opaque;device.DepthStencilState=DepthStencilState.Default;device.SetVertexBuffer(cube);
        var umpire=actor.Club is null;var scorer=actor.Role==StaffRole.Scorer;var rounded=actor.Club is not null&&Clubs.Player(actor.Club,StaffMotion.Member(actor.Role)).Female;
        var kit=actor.Home?actor.Club?.Home:actor.Club?.Away;
        var shirt=actor.Role==StaffRole.Groundskeeper?new Color(240,190,58):umpire?new Color(95,153,186):kit!.Jersey;
        var trim=umpire?new Color(224,236,228):kit!.Trim;
        var pants=umpire?new Color(112,115,129):scorer?new Color(45,51,74):kit!.Pants;
        var cap=umpire?new Color(25,33,47):kit!.Cap;
        var skin=new Color(229,179,143);var dark=new Color(35,31,47);
        var world=Matrix.CreateScale(scorer ? .96f : 1.04f)*Matrix.CreateRotationY(actor.Facing)*Matrix.CreateTranslation(actor.Position);
        var torso=Matrix.CreateTranslation(0,-actor.Sit*.50f,0)*world;
        void Box(Vector3 center,Vector3 size,Color color,Matrix parent,int shape=0){
            var buffer=shape==1?sphere:shape==2?cylinder:cube;device.SetVertexBuffer(buffer);
            effect.World=Matrix.CreateScale(size)*Matrix.CreateTranslation(center)*parent;effect.DiffuseColor=color.ToVector3();
            foreach(var pass in effect.CurrentTechnique.Passes){pass.Apply();device.DrawPrimitives(PrimitiveType.TriangleList,0,buffer.VertexCount/3);}
        }
        Box(new(0,1.22f,0),new(.67f,.62f,.43f),shirt,torso,rounded?1:0);
        if(rounded)Box(new(0,.96f,0),new(.62f,.37f,.43f),pants,torso,1);
        Box(new(0,.90f,0),new(.64f,.10f,.43f),dark,torso);
        Box(new(0,1.53f,0),new(.25f,.035f,.31f),trim,torso);
        Box(new(0,1.62f,0),new(.2f,.13f,.23f),skin,torso);
        Box(new(0,1.81f,0),new(.40f,.38f,.37f),skin,torso,rounded?1:0);
        Box(new(0,1.99f,0),new(.44f,.15f,.41f),cap,torso);
        Box(new(0,1.93f,.26f),new(.46f,.04f,.27f),cap,torso);
        foreach(var x in new[]{-.08f,.08f})Box(new(x,1.83f,.18f),new(.035f,.035f,.015f),dark,torso);
        foreach(var sign in new[]{-1,1}){
            var stride=MathF.Sin(actor.Gait+ (sign<0?MathF.PI:0))*actor.Speed*.65f;
            var thigh=Matrix.CreateRotationX(stride-actor.Sit*MathF.PI/2)*Matrix.CreateTranslation(sign*.17f,.84f,0)*torso;
            Box(new(0,-.18f,0),new(.26f,.36f,.26f),pants,thigh,rounded?2:0);
            var calf=Matrix.CreateRotationX(Math.Max(0,-stride)*.8f+actor.Sit*MathF.PI/2)*Matrix.CreateTranslation(0,-.36f,0)*thigh;
            Box(new(0,-.14f,0),new(.24f,.28f,.24f),pants,calf,rounded?2:0);
            Box(new(0,-.36f,.07f),new(.26f,.19f,.48f),dark,calf,rounded?1:0);
            var lift=scorer?-.8f:sign>0?-actor.Signal*2.5f:-stride*.6f;
            var arm=Matrix.CreateRotationX(lift)*Matrix.CreateTranslation(sign*.43f,1.51f,0)*torso;
            Box(new(0,-.14f,0),new(.26f,.28f,.26f),shirt,arm,rounded?2:0);
            Box(new(0,-.28f,0),new(.27f,.04f,.27f),trim,arm,rounded?2:0);
            Box(new(0,-.44f,.02f),new(.18f,.28f,.18f),skin,arm,rounded?2:0);
        }
        if(scorer){
            // Ponytail, open scorebook with a visible grid, and pencil.
            Box(new(0,1.83f,-.21f),new(.36f,.37f,.12f),new Color(69,42,56),torso);
            Box(new(.16f,1.63f,-.28f),new(.18f,.46f,.19f),new Color(69,42,56),torso);
            void Book(VertexBuffer buffer,Color color){device.SetVertexBuffer(buffer);effect.World=torso;effect.DiffuseColor=color.ToVector3();foreach(var pass in effect.CurrentTechnique.Passes){pass.Apply();device.DrawPrimitives(PrimitiveType.TriangleList,0,buffer.VertexCount/3);}}
            Book(scorePages,new Color(249,238,202));Book(scoreCover,cap);
            Box(new(.22f,1.09f,.43f),new(.025f,.20f,.025f),new Color(234,184,64),torso);
        }
        if(actor.Role==StaffRole.Owner&&rounded){
            Box(new(0,1.83f,-.21f),new(.37f,.38f,.14f),new Color(241,197,99),torso,1);
            Box(new(.18f,1.61f,-.26f),new(.20f,.47f,.20f),new Color(241,197,99),torso,1);
        }
        if(actor.Role==StaffRole.Manager){
            Box(new(.21f,1.4f,.224f),new(.18f,.10f,.02f),trim,torso);
            Box(new(.21f,1.4f,.239f),new(.11f,.035f,.012f),cap,torso);
        }
        if(actor.Role==StaffRole.PlateUmpire){
            Box(new(0,1.28f,.25f),new(.49f,.45f,.075f),new Color(39,50,64),torso);
            foreach(var x in new[]{-.22f,.22f})Box(new(x,1.82f,.24f),new(.03f,.38f,.045f),trim,torso);
            foreach(var y in new[]{1.69f,1.79f,1.9f})Box(new(0,y,.26f),new(.46f,.025f,.035f),trim,torso);
        }
    }
    public void Dispose(){cube.Dispose();sphere.Dispose();cylinder.Dispose();scorePages.Dispose();scoreCover.Dispose();effect.Dispose();}
}
