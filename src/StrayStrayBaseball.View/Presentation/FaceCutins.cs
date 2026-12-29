using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;
public sealed record FaceCard(FaceIdentity Face,string NameKey,string RoleKey,int? Club=null);
public static class BallFaces
{
    private static FaceCard Player(Match m,bool home,int slot,string role,PlayEvent? play,float age){
        var club=home?m.Fixture.Home:m.Fixture.Away;var member=m.PlayerIndex(home,slot,play,age);
        return new(FaceIdentity.Player(club,member),PlayerDirectory.Get(club,member).NameKey,role,club.Id);
    }
    public static IReadOnlyList<FaceCard> Broadcast(Match m,PlayEvent? play,float seconds){
        if(seconds>=1.55f||m.Fixture.Rainout||m.Rain is not null)return [];
        var bottom=play?.BattingHome??m.Bottom;
        return [Player(m,!bottom,0,"facePitcher",play,0),Player(m,bottom,play?.BatterSlot??m.BatterSlot,"faceBatter",play,0)];
    }
    internal static int? HolderSlot(PlayEvent? play,float age){
        if(play?.Change is not null||PlayMotion.IsExchange(play,age))return null;
        if(play is null)return age<.58f?0:null;
        if(play.Kind==PlayKind.HomeRun)return null;
        if(play.Kind==PlayKind.Strikeout)return 8;
        if(play.Kind is PlayKind.Steal or PlayKind.CaughtStealing){
            var release=play.Kind==PlayKind.Steal?3.15f:1.2f;
            if(age<release)return 8;
            return age>=release+1.3f?play.Movements[0].To==2?3:2:null;
        }
        var pickup=PlayMotion.PickupSeconds(play);
        if(age<pickup)return null;
        if(age<pickup+.3f)return PlayMotion.Fielder(play);
        var arrival=pickup+(play.Kind==PlayKind.GroundOut?1.8f:2.1f);
        return age<arrival?null:play.Kind==PlayKind.GroundOut?1:play.Kind==PlayKind.Double?3:0;
    }
    public static IReadOnlyList<FaceCard> Select(Match m,PlayEvent? play,float age){
        if(m.Fixture.Rainout||m.Rain is not null||m.Finished&&play is null)return [];
        if(play?.Change is {} change){
            var club=change.Home?m.Fixture.Home:m.Fixture.Away;
            FaceCard Member(int member,string role)=>new(FaceIdentity.Player(club,member),PlayerDirectory.Get(club,member).NameKey,role,club.Id);
            var announcer=StaffMotion.Announcer(m,change.Home,play);
            return [Member(change.Outgoing,"faceOutgoing"),Member(change.Incoming,"faceIncoming"),Member(announcer,PlayerDirectory.RoleKey(announcer)),new(FaceIdentity.Official(0),Officials.All[0].NameKey,"rolePlateUmpire")];
        }
        var slot=HolderSlot(play,age);if(slot is null)return [];
        var battingHome=play?.BattingHome??m.Bottom;
        return slot==0?
            [Player(m,!battingHome,0,"facePitcher",play,age),Player(m,battingHome,play is null||age>=PlayTiming.ActionSeconds(play)?m.BatterSlot:play.BatterSlot,"faceBatter",play,age)]:
            [Player(m,!battingHome,slot.Value,"faceHolder",play,age)];
    }
}
public sealed class FaceCutins(Texture2D pixel,JapaneseTextRenderer text,UiCatalog ui,FacePortraits portraits)
{
    public static Rectangle Bounds(int count,int index,bool scoreHeader=false)=>new(948-count*84+index*84,scoreHeader?68:8,80,99);
    public void Draw(SpriteBatch batch,Match match,PlayEvent? play,float age,bool scoreHeader=false,bool broadcast=false,float broadcastSeconds=0){
        var cards=broadcast?BallFaces.Broadcast(match,play,broadcastSeconds):BallFaces.Select(match,play,age);
        for(var i=0;i<cards.Count;i++){
            var card=cards[i];var box=Bounds(cards.Count,i,scoreHeader);var color=card.Club is {} id?Clubs.All[id].Primary:new Color(39,63,81);
            // Follow the existing relief clock: outgoing, notification, then incoming.
            // All four faces remain fully visible; only the relevant frame is emphasized.
            var focused=cards.Count==4&&(age<8?i==0:age<14?i>=2:i==1);
            var border=focused?new Color(154,239,221):new Color(237,194,111);
            batch.Draw(pixel,box,new Color(20,26,43)*.88f);batch.Draw(pixel,new Rectangle(box.X,box.Y,box.Width,2),border);
            if(focused){
                batch.Draw(pixel,new Rectangle(box.X,box.Y+2,1,box.Height-2),border);
                batch.Draw(pixel,new Rectangle(box.Right-1,box.Y+2,1,box.Height-2),border);
                batch.Draw(pixel,new Rectangle(box.X,box.Bottom-1,box.Width,1),border);
            }
            batch.Draw(pixel,new Rectangle(box.X+4,box.Y+15,72,70),color);
            portraits.Draw(batch,card.Face,new(box.X+5,box.Y+16,70,68));
            text.Draw(ui[card.RoleKey],new(box.X+3,box.Y+2,74,13),new Color(154,239,221),9);
            text.Draw(ui[card.NameKey],new(box.X+3,box.Y+85,74,14),new Color(255,240,212),10);
        }
    }
}
