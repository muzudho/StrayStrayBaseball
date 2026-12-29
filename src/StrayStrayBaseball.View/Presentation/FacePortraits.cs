using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace StrayStrayBaseball.Presentation;
public readonly record struct FaceIdentity(int Club,int Index)
{
    public static FaceIdentity Player(Club club,int member)=>new(club.Id,member);
    public static FaceIdentity Profile(PlayerProfile profile){
        var split=profile.Id.IndexOf('-');var member=profile.Id.LastIndexOf("player",StringComparison.Ordinal)+6;
        return new(int.Parse(profile.Id.AsSpan(4,split-4)),int.Parse(profile.Id.AsSpan(member)));
    }
    public static FaceIdentity Official(int index)=>index==0?new(-2,0):new(-1,index-1);
    public static FaceIdentity Member(Club club,ClubMember member)=>member.MatchMember is {} active?Player(club,active):
        member.Squad==ClubSquad.Farm?new(club.Id,16+int.Parse(member.Id[(member.Id.LastIndexOf("farm",StringComparison.Ordinal)+4)..])):
        new(-1,3+(club.Id==0?0:club.Id==4?1:2));
}
// All screens share these textures. Atlas artwork is downsampled once on load, never every frame.
public sealed class FacePortraits : IDisposable
{
    private readonly Texture2D[] teams=new Texture2D[7];
    private readonly Texture2D support,owner,umpire;
    public FacePortraits(GraphicsDevice graphics,Texture2D owner,Texture2D umpire){
        this.owner=owner;this.umpire=umpire;
        var directory=Path.Combine(AppContext.BaseDirectory,"Assets","Portraits");
        using var batch=new SpriteBatch(graphics);
        Texture2D Load(string name){
            using var original=Texture2D.FromFile(graphics,Path.Combine(directory,name));
            var width=Math.Min(1020,original.Width);var height=(int)Math.Round(original.Height*width/(double)original.Width);
            var result=new RenderTarget2D(graphics,width,height,false,SurfaceFormat.Color,DepthFormat.None);
            var targets=graphics.GetRenderTargets();var viewport=graphics.Viewport;
            try{graphics.SetRenderTarget(result);graphics.Clear(Color.Transparent);batch.Begin(blendState:BlendState.Opaque,samplerState:SamplerState.LinearClamp);batch.Draw(original,new Rectangle(0,0,width,height),Color.White);batch.End();}
            finally{graphics.SetRenderTargets(targets);graphics.Viewport=viewport;}
            return result;
        }
        for(var i=0;i<teams.Length;i++)teams[i]=Load($"club{i}-faces-v001.png");
        support=Load("support-faces-v001.png");
    }
    internal static Rectangle Tile(int width,int height,int index,int columns=5,int rows=5){
        if(index<0||index>=columns*rows)throw new ArgumentOutOfRangeException(nameof(index));
        var x=index%columns*width/columns;var y=index/columns*height/rows;
        var right=(index%columns+1)*width/columns;var bottom=(index/columns+1)*height/rows;
        var inset=Math.Max(1,(right-x)/60);return new(x+inset,y+inset,right-x-inset*2,bottom-y-inset*2);
    }
    public void Draw(SpriteBatch batch,FaceIdentity face,Rectangle target){
        Texture2D image;Rectangle source;
        if(face.Club==0&&face.Index==15){image=owner;var size=(int)(image.Width*.52f);source=new((int)(image.Width*.30f),0,size,Math.Min(size,image.Height));}
        else if(face.Club==-2){image=umpire;var size=(int)(image.Height*.52f);source=new((int)(image.Width*.43f),0,size,size);}
        else if(face.Club==-1){image=support;source=Tile(image.Width,image.Height,face.Index,3,2);}
        else{image=teams[face.Club];source=Tile(image.Width,image.Height,face.Index);}
        batch.Draw(image,target,source,Color.White);
    }
    public void Dispose(){foreach(var image in teams)image.Dispose();support.Dispose();}
}
