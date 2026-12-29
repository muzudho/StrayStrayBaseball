using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;
public sealed class ClubDataPanel(Texture2D pixel,JapaneseTextRenderer text,UiCatalog ui,ClubPresentation clubs,FacePortraits portraits)
{
    public int ClubId {get;set;}
    public int Group {get;set;}
    public int Selected {get;set;}
    public const int VisibleRows=8;
    public int TopRow {get;private set;}
    private int? dragOffset;
    private int wheelRemainder;
    private string? detailedId;
    public bool IsDetail=>detailedId is not null;
    public ClubMember SelectedPerson=>Rows[Math.Clamp(Selected,0,Rows.Count-1)];
    public ClubMember? DetailedPerson=>detailedId is null?null:ClubRoster.All(Clubs.All[ClubId]).FirstOrDefault(m=>m.Id==detailedId);
    public int MaximumTop=>Math.Max(0,Rows.Count-VisibleRows);
    public static Rectangle DetailButton=>new(610,350,334,24);
    public static Rectangle ScrollUp=>new(592,397,14,14);
    public static Rectangle ScrollDown=>new(592,487,14,14);
    public static Rectangle ScrollTrack=>new(592,411,14,76);
    public Rectangle ScrollThumb {get{var track=ScrollTrack;var h=MaximumTop==0?track.Height:Math.Max(16,track.Height*VisibleRows/Rows.Count);return new(track.X,track.Y+(MaximumTop==0?0:(track.Height-h)*TopRow/MaximumTop),track.Width,h);}}
    private void ResetList(){Selected=TopRow=wheelRemainder=0;dragOffset=null;}
    private void Reveal(){Selected=Math.Clamp(Selected,0,Rows.Count-1);TopRow=Math.Clamp(TopRow,0,MaximumTop);if(Selected<TopRow)TopRow=Selected;else if(Selected>=TopRow+VisibleRows)TopRow=Selected-VisibleRows+1;}
    public void Scroll(int rows){if(IsDetail)return;TopRow=Math.Clamp(TopRow+rows,0,MaximumTop);Selected=Math.Clamp(Selected,TopRow,Math.Min(Rows.Count-1,TopRow+VisibleRows-1));}
    public void ScrollWheel(int delta){if(IsDetail)return;wheelRemainder+=delta;var steps=wheelRemainder/120;wheelRemainder%=120;if(steps!=0)Scroll(-steps*3);}
    public void UpdateDrag(Point point,bool pressed){if(!pressed||IsDetail){dragOffset=null;return;}if(dragOffset is not {} offset||MaximumTop==0)return;var travel=ScrollTrack.Height-ScrollThumb.Height;var next=(int)Math.Round((point.Y-offset-ScrollTrack.Y)/(double)travel*MaximumTop);Scroll(Math.Clamp(next,0,MaximumTop)-TopRow);}
    public void OpenDetail(){if(IsDetail)return;Reveal();detailedId=SelectedPerson.Id;dragOffset=null;}
    public void CloseDetail(){detailedId=null;dragOffset=null;}
    public void ToggleDetail(){if(IsDetail)CloseDetail();else OpenDetail();}
    public static TimingProfile? Ability(Club club,ClubMember member)=>member.Player&&member.MatchMember is {} id?TimingRules.Profile(club.Id,id):null;
    private static readonly Color Ink=new(26,28,48),Paper=new(255,240,212),Mint=new(123,239,222),Gold=new(255,211,142);
    public static Rectangle ClubButton=>new(704,328,240,24);
    public static Rectangle GroupButton(int group)=>new(14+group*180,355,172,22);
    private IReadOnlyList<ClubMember> Rows=>ClubRoster.All(Clubs.All[ClubId]).Where(m=>(int)m.Squad==Group).ToArray();
    public void CycleClub(){if(IsDetail)return;ClubId=(ClubId+1)%Clubs.All.Count;ResetList();}
    public void MoveGroup(int delta){if(IsDetail)return;Group=(Group+delta+3)%3;ResetList();}
    public void Move(int delta){if(IsDetail)return;Selected=Math.Clamp(Selected+delta,0,Rows.Count-1);Reveal();}
    public bool Click(Point point){
        if(!GameLayout.StoryArea.Contains(point))return false;
        if(IsDetail){if(ClubButton.Contains(point))CloseDetail();return true;}
        if(ClubButton.Contains(point)){CycleClub();return true;}
        if(DetailButton.Contains(point)){OpenDetail();return true;}
        if(ScrollUp.Contains(point)){Scroll(-1);return true;}
        if(ScrollDown.Contains(point)){Scroll(1);return true;}
        if(ScrollTrack.Contains(point)){if(MaximumTop>0){var thumb=ScrollThumb;if(thumb.Contains(point))dragOffset=point.Y-thumb.Y;else Scroll(point.Y<thumb.Y?-VisibleRows:VisibleRows);}return true;}
        for(var i=0;i<3;i++)if(GroupButton(i).Contains(point)){Group=i;ResetList();return true;}
        if(point.X<590&&point.Y>=397&&point.Y<501){Selected=Math.Min(Rows.Count-1,TopRow+(point.Y-397)/13);}
        return true;
    }
    public void Draw(SpriteBatch batch,Match? match=null,PlayEvent? play=null,float age=0){
        if(IsDetail){DrawDetail(batch,match,play,age);return;}
        var club=Clubs.All[ClubId];var all=ClubRoster.All(club);var rows=Rows;Reveal();
        batch.Draw(pixel,GameLayout.StoryArea,Ink);
        void Label(string value,int x,int y,int width,int size=12,Color? color=null)=>text.Draw(value,new(x,y,width,18),color??Paper,size);
        Label(ui["tabClubData"],16,331,180,15,Mint);clubs.Badge(batch,club,new(194,328,26,25));Label(ui[club.NameKey],228,331,468,13);
        batch.Draw(pixel,ClubButton,club.Primary);Label(ui["clubDataNextClub"],714,331,220);
        for(var i=0;i<3;i++){var button=GroupButton(i);batch.Draw(pixel,button,Group==i?new Color(58,69,86):new Color(39,42,64));Label(ui.Format("clubDataGroupCount",ui[new[]{"clubFirst","clubFarm","clubStaff"}[i]],all.Count(m=>(int)m.Squad==i)),button.X+9,button.Y+2,155,12,Group==i?Mint:Paper);}
        foreach(var (key,x,width) in new[]{("dataNumber",14,32),("dataName",70,158),("rosterRole",237,132),("dataJob",379,208)})Label(ui[key],x,379,width,10,Gold);
        batch.Draw(pixel,DetailButton,new Color(47,61,78));Label(ui["personalOpen"],622,353,310,12,Mint);
        batch.Draw(pixel,ScrollTrack,new Color(39,42,64));batch.Draw(pixel,ScrollThumb,MaximumTop>0?new Color(90,169,163):new Color(62,67,81));
        foreach(var arrow in new[]{ScrollUp,ScrollDown})batch.Draw(pixel,arrow,new Color(47,61,78));
        text.Draw(ui["clubScrollUp"],new(ScrollUp.X+1,ScrollUp.Y,12,13),MaximumTop>0?Mint:Paper,9);
        text.Draw(ui["clubScrollDown"],new(ScrollDown.X+1,ScrollDown.Y,12,13),MaximumTop>0?Mint:Paper,9);
        var first=TopRow;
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
        Label(ui.Format("clubDataFooter",all.Count(m=>m.Player),all.Count(m=>!m.Player),Selected+1,rows.Count),14,506,575,10,Gold);
        Label(ui.Format("clubVisibleRange",TopRow+1,Math.Min(rows.Count,TopRow+VisibleRows),rows.Count),610,506,334,10,Gold);
        Label(ui["clubDataHelp"],14,523,495,9);
    }
    private void DrawDetail(SpriteBatch batch,Match? match,PlayEvent? play,float age){
        var club=Clubs.All[ClubId];var person=DetailedPerson??SelectedPerson;var all=ClubRoster.All(club);
        void Label(string value,int x,int y,int width,int size=12,Color? color=null)=>text.Draw(value,new(x,y,width,18),color??Paper,size);
        batch.Draw(pixel,GameLayout.StoryArea,Ink);Label(ui["clubPersonalTitle"],16,331,180,15,Mint);clubs.Badge(batch,club,new(194,328,26,25));Label(ui[club.NameKey],228,331,468,13);
        batch.Draw(pixel,ClubButton,new Color(47,61,78));Label(ui["personalBack"],714,331,220,12,Mint);
        Label($"{(person.Number is {} n?$"#{n:00} ":"")}{ui[person.NameKey]}",16,359,574,17,Mint);
        Label($"{ui[person.RoleKey]} / {ui[person.OriginKey]} / {ui[person.LanguageKey]}",610,359,334,10,Gold);
        portraits.Draw(batch,FaceIdentity.Member(club,person),new(810,377,128,128));
        var matched=match is not null&&(match.Fixture.Home.Id==ClubId||match.Fixture.Away.Id==ClubId);
        if(person.Player){
            var timing=Ability(club,person);
            var registered=person.PositionKey=="posPitcher"||matched&&person.MatchMember is {} member&&PitcherDataView.Rows(match!,club,play,age).Any(p=>p.Profile.Id==person.Id);
            PersonalAbilityCards.Draw(batch,pixel,text,ui,timing,timing is null?"clubFarmAbility":registered?"personalRegistered":"personalReserve",person.OccupationKey,timing is null?null:SpinRules.Profile(club.Id,person.MatchMember!.Value));
            if(matched&&person.MatchMember is {} id){var row=PlayerDataView.MemberRow(match!,club,id,play,age);Label(ui.Format("personalLiveStats",ui[row.StateKey],row.Stats.PlateAppearances,row.Stats.Hits,row.Stats.Runs,row.Stats.Steals),16,498,765,11,Gold);}
            else Label(ui[timing is null?"clubFarmUnsetNote":"clubPersonalNoMatch"],16,498,765,11,Gold);
        }else{
            Label(ui["rosterRole"],16,407,130,12,Gold);Label(ui[person.RoleKey],160,407,620,16);
            Label(ui["dataJob"],16,436,130,12,Gold);Label(ui[person.OccupationKey],160,436,620,16);
            var supported=all.Where(m=>m.InterpreterId==person.Id).ToArray();Label(ui["clubSupports"],16,467,130,12,Gold);Label(string.Join("・",supported.Select(m=>ui[m.NameKey])),160,467,620,14);
        }
        Label(ui["clubPersonalHelp"],14,520,930,10,Gold);
    }

}
