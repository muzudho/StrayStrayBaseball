using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;
public sealed class ClubDataPanel(Texture2D pixel,JapaneseTextRenderer text,UiCatalog ui,ClubPresentation clubs,FacePortraits portraits)
{
    public int ClubId {get;set;}
    public int Group {get;set;}
    public int Selected {get;set;}
    private static readonly Color Ink=new(26,28,48),Paper=new(255,240,212),Mint=new(123,239,222),Gold=new(255,211,142);
    public static Rectangle ClubButton=>new(704,328,240,24);
    public static Rectangle GroupButton(int group)=>new(14+group*180,355,172,22);
    private IReadOnlyList<ClubMember> Rows=>ClubRoster.All(Clubs.All[ClubId]).Where(m=>(int)m.Squad==Group).ToArray();
    public void CycleClub(){ClubId=(ClubId+1)%Clubs.All.Count;Selected=0;}
    public void MoveGroup(int delta){Group=(Group+delta+3)%3;Selected=0;}
    public void Move(int delta){var count=Rows.Count;Selected=(Selected+delta+count)%count;}
    public bool Click(Point point){
        if(!GameLayout.StoryArea.Contains(point))return false;
        if(ClubButton.Contains(point)){CycleClub();return true;}
        for(var i=0;i<3;i++)if(GroupButton(i).Contains(point)){Group=i;Selected=0;return true;}
        if(point.X<590&&point.Y>=397&&point.Y<501){var page=Selected/8;Selected=Math.Min(Rows.Count-1,page*8+(point.Y-397)/13);}
        return true;
    }
    public void Draw(SpriteBatch batch){
        var club=Clubs.All[ClubId];var all=ClubRoster.All(club);var rows=Rows;Selected=Math.Clamp(Selected,0,rows.Count-1);
        batch.Draw(pixel,GameLayout.StoryArea,Ink);
        void Label(string value,int x,int y,int width,int size=12,Color? color=null)=>text.Draw(value,new(x,y,width,18),color??Paper,size);
        Label(ui["tabClubData"],16,331,180,15,Mint);clubs.Badge(batch,club,new(194,328,26,25));Label(ui[club.NameKey],228,331,468,13);
        batch.Draw(pixel,ClubButton,club.Primary);Label(ui["clubDataNextClub"],714,331,220);
        for(var i=0;i<3;i++){var button=GroupButton(i);batch.Draw(pixel,button,Group==i?new Color(58,69,86):new Color(39,42,64));Label(ui.Format("clubDataGroupCount",ui[new[]{"clubFirst","clubFarm","clubStaff"}[i]],all.Count(m=>(int)m.Squad==i)),button.X+9,button.Y+2,155,12,Group==i?Mint:Paper);}
        foreach(var (key,x,width) in new[]{("dataNumber",14,32),("dataName",70,158),("rosterRole",237,132),("dataJob",379,208)})Label(ui[key],x,379,width,10,Gold);
        var first=Selected/8*8;
        for(var i=first;i<Math.Min(first+8,rows.Count);i++){var m=rows[i];var y=397+(i-first)*13;
            if(i==Selected)batch.Draw(pixel,new Rectangle(10,y,580,13),new Color(58,69,86));
            Label(m.Number?.ToString("00")??"―",14,y,32,10);portraits.Draw(batch,FaceIdentity.Member(club,m),new(52,y,12,12));Label(ui[m.NameKey],70,y,158,11);Label(ui[m.RoleKey],237,y,132,10);Label(ui[m.OccupationKey],379,y,208,10);
        }
        var selected=rows[Selected];portraits.Draw(batch,FaceIdentity.Member(club,selected),new(810,377,128,128));Label(ui[selected.NameKey],610,380,190,16,Mint);
        Label(ui[selected.OriginKey],610,406,190,12);Label(ui[selected.LanguageKey],610,428,190,12);
        var interpreter=all.FirstOrDefault(m=>m.Id==selected.InterpreterId);
        var supported=all.Where(m=>m.InterpreterId==selected.Id).ToArray();
        if(interpreter is not null){Label(ui["clubInterpreter"],610,452,190,11,Gold);Label(ui[interpreter.NameKey],610,474,190,13);}
        else if(supported.Length>0){Label(ui["clubSupports"],610,452,190,11,Gold);Label(string.Join("・",supported.Select(m=>ui[m.NameKey])),610,474,190,12);}
        else Label(ui[selected.MatchMember is not null?"clubMatchEligible":selected.Player?"clubFarmRegistered":"clubSupportStaff"],610,454,190,11,Gold);
        Label(ui.Format("clubDataFooter",all.Count(m=>m.Player),all.Count(m=>!m.Player),Selected+1,rows.Count),14,506,925,10,Gold);
        Label(ui["clubDataHelp"],14,523,495,9);
    }
}
