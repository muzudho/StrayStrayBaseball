using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;

public sealed record LivePlayerRow(PlayerProfile Profile,string StateKey,PlayerStats Stats);
public static class PlayerDataView
{
    public static LivePlayerRow MemberRow(Match match,Club club,int member,PlayEvent? play,float age)
    {
        var home=club.Id==match.Fixture.Home.Id;
        var slot=Enumerable.Range(0,9).FirstOrDefault(i=>match.PlayerIndex(home,i,play,age)==member,-1);
        if(slot>=0)return Row(match,club,slot,play,age);
        var profile=PlayerDirectory.Get(club,member) with{BattingOrder=0,PositionKey="posReserve"};
        var pitcher=PitcherDataView.Rows(match,club,play,age).FirstOrDefault(p=>p.Profile.Id==profile.Id);
        return new(profile,pitcher?.StateKey??"rowBench",match.IndividualStatistics(home,member));
    }
    public static LivePlayerRow Row(Match match,Club club,int slot,PlayEvent? play,float age)
    {
        var home=club.Id==match.Fixture.Home.Id;
        var profile=PlayerDirectory.Get(club,match.PlayerIndex(home,slot,play,age)) with{BattingOrder=slot+1,PositionKey=PlayerDirectory.PositionAt(slot)};
        var bottom=play?.BattingHome??match.Bottom;var offense=bottom?match.Fixture.Home:match.Fixture.Away;
        var state="rowBench";
        if(match.Fixture.Rainout)state="rowBench";
        else if(play?.Change is {} change)state=slot==0&&home==change.Home?"rowPitchChange":slot==match.BatterSlot&&home==play.BattingHome?"rowWaiting":"rowFielding";
        else if(match.Finished&&play is null)state="rowFinished";
        else if(PlayMotion.IsExchange(play,age))state=play!.GameEnded?"rowReturning":"rowChanging";
        else if(club.Id!=offense.Id)state=slot==0&&play is null?"rowPitching":"rowFielding";
        else if(play is null)
        {
            var b=Array.IndexOf(match.BaseRunners,slot);
            state=slot==match.BatterSlot?"rowBatting":b>=0?"rowBase"+(b+1):"rowBench";
        }
        else
        {
            var move=play.Movements.FirstOrDefault(m=>m.Slot==slot);
            var tail=age>=PlayMotion.ActionSeconds(play);
            if(move is not null)
                state=tail?(move.Out||move.To==4?"rowReturning":"rowBase"+move.To)
                    :move.To>move.From?"rowRunning":"rowBatting";
            else
            {
                var b=Array.IndexOf(play.BeforeRunners,slot);
                state=slot==play.BatterSlot?"rowBatting":b>=0?"rowBase"+(b+1):"rowBench";
            }
            if(tail && play.Kind is not (PlayKind.Steal or PlayKind.CaughtStealing) && slot==match.BatterSlot)
                state="rowToPlate";
        }
        if(club.Id==offense.Id&&slot==PlayMotion.OnDeckSlot(match,play,age))state="rowOnDeck";
        return new(profile,state,match.VisibleStatistics(home,slot,play,age));
    }
}
public sealed record PitcherRow(PlayerProfile Profile,string StateKey,int? AppearanceOrder);
public static class PitcherDataView
{
    public static IReadOnlyList<PitcherRow> Rows(Match match,Club club,PlayEvent? play,float age){
        var home=club.Id==match.Fixture.Home.Id;var current=match.PlayerIndex(home,0,play,age);var history=match.PitchingOrder(home);
        return new[]{0,9,10}.Concat(history).Append(current).Distinct().Select(member=>{
            var order=Array.IndexOf(history.ToArray(),member);
            var state=match.Fixture.Rainout?"pitchNotUsed":member==current&&!match.Finished?(order>=0?"pitchCurrent":"pitchPreparing"):
                order>=0?"pitchUsed":match.CompletePitchingHistory?"pitchNotUsed":"pitchUnknown";
            return new PitcherRow(PlayerDirectory.Get(club,member),state,order>=0?order+1:null);
        }).OrderBy(row=>row.AppearanceOrder??int.MaxValue).ThenBy(row=>row.Profile.Number).ToArray();
    }
}
public sealed record StarterRequest(int Club,int Position,int Member);
public sealed class PlayerDataPanel(Texture2D pixel,JapaneseTextRenderer text,UiCatalog ui,ClubPresentation clubs,FacePortraits portraits)
{
    public int Source {get;set;}
    public bool Opponent {get=>Source==1;set=>Source=value?1:0;}
    public int Selected {get;set;}
    public int SelectedReserve {get;set;}
    public int Page {get;set;}
    public LowerView? Section {get;private set;}
    private static readonly int[] LegacyPages=[0,1,2,3,4],GeneralPages=[2,3,4],BattingPages=[0,3],PitchingPages=[1,3],OfficialPages=[0,1];
    private int[] Pages=>Source==2?OfficialPages:Section switch{LowerView.Players=>GeneralPages,LowerView.BattingOrder=>BattingPages,LowerView.Pitchers=>PitchingPages,_=>LegacyPages};
    public int PageCount=>Pages.Length;
    public void SelectSection(LowerView section,bool preserve=false){
        if(section is not (LowerView.Players or LowerView.BattingOrder or LowerView.Pitchers))throw new ArgumentOutOfRangeException(nameof(section));
        var previous=Section;Section=section;if(section!=LowerView.Players&&Source==2)Source=0;
        if(!preserve||!Pages.Contains(Page))Page=Pages[0];
        if(Page==2&&previous is not (LowerView.BattingOrder or LowerView.Pitchers))Selected=Math.Clamp(Selected,1,8);if(!preserve||!Pages.Contains(returnPage))returnPage=Pages[0];boundPage=-1;
    }
    public static LowerView RestoredSection(int savedView,int source,int page)=>savedView==(int)LowerView.BattingOrder?LowerView.BattingOrder:savedView==(int)LowerView.Pitchers?LowerView.Pitchers:source==2?LowerView.Players:page==0?LowerView.BattingOrder:page==1?LowerView.Pitchers:LowerView.Players;
    public int SelectedPitcher {get;set;}
    public int SelectedMember {get;set;}
    private int pitcherCount=3,pitcherOffset,returnPage;
    private int boundPage=-1,boundSource=-1;
    private readonly int[] listedMembers=Enumerable.Repeat(-1,PlayerDirectory.Count).ToArray();
    private IReadOnlyList<PitcherRow> boundPitchers=[];
    public bool IsDetail=>Source==2?Page==1:Page==3;
    public static Rectangle DetailButton=>new(804,352,140,22);
    public void BindSelection(Match match,PlayEvent? play,float age){
        var club=Source==0?match.Fixture.Focus:match.Fixture.Opponent;shownClub=club.Id;
        if(IsDetail)return;
        boundPage=Page;boundSource=Source;Array.Fill(listedMembers,-1);
        if(Source==2)return;
        var home=club.Id==match.Fixture.Home.Id;
        if(Page==1){
            boundPitchers=PitcherDataView.Rows(match,club,play,age);pitcherCount=boundPitchers.Count;
            for(var i=0;i<boundPitchers.Count;i++)listedMembers[i]=FaceIdentity.Profile(boundPitchers[i].Profile).Index;
        }else if(Page==4){
            bench=Enumerable.Range(0,PlayerDirectory.Count).Except(match.Lineup(home)).ToArray();
            for(var i=0;i<bench.Length;i++)listedMembers[i]=bench[i];
        }else for(var i=0;i<9;i++)listedMembers[i]=match.PlayerIndex(home,i,play,age);
    }
    public void ToggleDetail(){
        if(IsDetail){Page=Pages.Contains(returnPage)&&returnPage!=(Source==2?1:3)?returnPage:Pages[0];return;}
        if(Source!=2&&boundSource==Source&&boundPage==Page){
            var index=Page==1?SelectedPitcher:Page==4?SelectedReserve:Selected;
            if(index>=0&&index<listedMembers.Length&&listedMembers[index]>=0)SelectedMember=listedMembers[index];
        }
        returnPage=Page;Page=Source==2?1:3;MessageKey="";
    }
    public string MessageKey {get;set;}="";
    private int shownClub;
    private int[] bench=Enumerable.Range(9,7).ToArray();
    public StarterRequest? Request {get;private set;}
    public StarterRequest? TakeRequest(){var value=Request;Request=null;return value;}
    public void CycleSource(){Source=(Source+1)%(Section is LowerView.BattingOrder or LowerView.Pitchers?2:3);Page=Pages[0];Selected=Page==2?1:0;SelectedReserve=0;SelectedPitcher=0;SelectedMember=0;returnPage=Pages[0];boundPage=-1;MessageKey="";}
    public void MovePage(int direction=1){Page=Pages[(Math.Max(0,Array.IndexOf(Pages,Page))+direction+PageCount)%PageCount];returnPage=Pages[0];MessageKey="";}
    public void Move(int delta){
        if(Source!=2&&Page==4)SelectedReserve=(SelectedReserve+delta+7)%7;
        else if(Source!=2&&Page==1)SelectedPitcher=(SelectedPitcher+delta+pitcherCount)%pitcherCount;
        else if(Source!=2&&Page==3)SelectedMember=(SelectedMember+delta+PlayerDirectory.Count)%PlayerDirectory.Count;
        else if(Source!=2&&Page==2)Selected=1+(Selected-1+delta+8)%8;
        else Selected=(Selected+delta+(Source==2?Officials.All.Count:9))%(Source==2?Officials.All.Count:9);
    }
    public void RequestStarter(){if(Page==4&&Source==0&&shownClub==0)Request=new(shownClub,Selected,bench[Math.Clamp(SelectedReserve,0,bench.Length-1)]);}
    private static Rectangle PageButton=>new(12,328,232,25);
    private static Rectangle TeamButton=>new(704,328,240,24);
    private static Rectangle PromoteButton=>new(14,486,590,24);
    private static readonly Color Ink=new(26,28,48),Paper=new(255,240,212),Mint=new(123,239,222),Gold=new(255,211,142);
    public bool Click(Point point){
        if(PageButton.Contains(point)){MovePage();return true;}
        if(TeamButton.Contains(point)){CycleSource();return true;}
        if(Page==4&&Source!=2&&PromoteButton.Contains(point)){RequestStarter();return true;}
        if(DetailButton.Contains(point)||new Rectangle(804,374,140,132).Contains(point)){ToggleDetail();return true;}
        if(point.X>=12&&point.X<800&&point.Y>=376&&point.Y<511&&!IsDetail){
            var row=point.Y-376;
            if(Source==2){if(row/25>=Officials.All.Count)return false;Selected=row/25;}
            else if(Page==0){Selected=row/15;if(Selected>=9)return false;}
            else if(Page==1){var index=pitcherOffset+row/20;if(index>=pitcherCount||row/20>=6)return false;SelectedPitcher=index;}
            else if(Page==2){Selected=1+row/15;if(Selected>8)return false;}
            else if(Page==4){SelectedReserve=row/15;if(SelectedReserve>=bench.Length)return false;return true;}
            else return false;
            ToggleDetail();return true;
        }
        return false;
    }
    private void Cell(string value,int x,int y,int width,Color? color=null,int size=12)=>text.Draw(value,new(x,y,width,17),color??Paper,size);
    public void Draw(SpriteBatch batch,Match match,PlayEvent? play,float age,SeriesSchedule? schedule=null){
        var club=Source==0?match.Fixture.Focus:match.Fixture.Opponent;shownClub=club.Id;
        batch.Draw(pixel,GameLayout.StoryArea,Ink);batch.Draw(pixel,PageButton,new Color(47,61,78));
        var page=Pages.Contains(Page)?Page:Pages[0];Page=page;BindSelection(match,play,age);
        var heading=Section is LowerView.BattingOrder or LowerView.Pitchers?IsDetail?ui.Format("quickRosterDetail",ui[Section==LowerView.BattingOrder?"dataBattingOrder":"dataPitchers"]):ui[Section==LowerView.BattingOrder?"dataBattingOrder":"dataPitchers"]:ui.Format(Source==2?"officialPage":"rosterPage",Array.IndexOf(Pages,page)+1,PageCount,ui[Source==2?(page==0?"officialList":"rosterDetail"):page switch{0=>"dataBattingOrder",1=>"dataPitchers",2=>"dataFielders",3=>"rosterDetail",_=>"rosterBench"}]);
        Cell(heading,20,331,220,Mint,13);
        if(Source!=2){clubs.Badge(batch,club,new(256,328,25,25));Cell(ui[club.NameKey],290,331,401,null,13);}
        else Cell(ui["officialRosterTitle"],256,331,435,Gold,13);
        batch.Draw(pixel,TeamButton,Source==2?new Color(77,72,102):club.Primary);
        Cell(ui[Source==0?"rosterToOpponent":Source==1&&Section is not (LowerView.BattingOrder or LowerView.Pitchers)?"rosterToOfficials":"rosterToOwn"],714,331,220);
        if(Source==2)DrawOfficials(batch,page);
        else if(page==0)DrawList(batch,match,club,play,age);
        else if(page==1)DrawPitchers(batch,match,club,play,age);
        else if(page==2)DrawList(batch,match,club,play,age,true);
        else if(page==3)DrawDetail(batch,match,club,play,age);
        else DrawBench(batch,match,club,schedule);
        var face=Source==2?FaceIdentity.Official(Selected%Officials.All.Count):FaceIdentity.Player(club,Math.Clamp(SelectedMember,0,PlayerDirectory.Count-1));
        batch.Draw(pixel,DetailButton,new Color(47,61,78));
        Cell(ui[IsDetail?"personalBack":"personalOpen"],810,355,130,Mint,11);
        batch.Draw(pixel,new Rectangle(804,374,page==4?106:132,page==4?106:132),new Color(82,80,100));
        portraits.Draw(batch,face,new Rectangle(806,376,page==4?102:128,page==4?102:128));
        Cell(ui[string.IsNullOrEmpty(MessageKey)?Source==2?"officialHelp":IsDetail?"personalDetailHelp":"personalListHelp":MessageKey],14,515,495,Gold,10);
    }
    private void DrawList(SpriteBatch batch,Match match,Club club,PlayEvent? play,float age,bool fielders=false){
        var columns=new (string Key,int X,int Width)[]{("dataNumber",14,35),("dataName",76,122),("dataPosition",202,52),("dataOrder",258,38),("dataJob",300,136),("dataState",442,110),("dataPA",558,42),("dataHit",608,42),("dataRun",658,42),("dataSteal",708,70)};
        foreach(var col in columns)Cell(ui[col.Key],col.X,356,col.Width,Gold,11);
        Selected=Math.Clamp(Selected,fielders?1:0,8);
        for(var index=0;index<(fielders?8:9);index++){
            var slot=fielders?index+1:index;
            var y=376+index*15;var row=PlayerDataView.Row(match,club,slot,play,age);if(slot==Selected)SelectedMember=match.PlayerIndex(club.Id==match.Fixture.Home.Id,slot,play,age);
            batch.Draw(pixel,new Rectangle(10,y,774,15),slot==Selected?new Color(58,69,86):slot%2==0?new Color(35,38,60):Ink);
            string[] values=[row.Profile.Number.ToString("00"),ui[row.Profile.NameKey],ui[row.Profile.PositionKey],row.Profile.BattingOrder.ToString(),ui[row.Profile.OccupationKey],ui[row.StateKey],row.Stats.PlateAppearances.ToString(),row.Stats.Hits.ToString(),row.Stats.Runs.ToString(),row.Stats.Steals.ToString()];
            portraits.Draw(batch,FaceIdentity.Profile(row.Profile),new(54,y,15,15));
            for(var i=0;i<values.Length;i++)Cell(values[i],columns[i].X,y,columns[i].Width,i==5?Mint:Paper);
        }
    }
    private void DrawPitchers(SpriteBatch batch,Match match,Club club,PlayEvent? play,float age){
        var rows=boundPitchers;pitcherCount=rows.Count;SelectedPitcher=Math.Clamp(SelectedPitcher,0,pitcherCount-1);
        foreach(var (key,x,width) in new[]{("dataNumber",14,38),("dataName",78,160),("dataState",248,170),("pitchAppearance",430,65),("dataJob",504,270)})Cell(ui[key],x,356,width,Gold,11);
        pitcherOffset=Math.Max(0,SelectedPitcher-5);
        for(var i=pitcherOffset;i<Math.Min(rows.Count,pitcherOffset+6);i++){var row=rows[i];var y=376+(i-pitcherOffset)*20;
            batch.Draw(pixel,new Rectangle(10,y,774,19),i==SelectedPitcher?new Color(58,69,86):Ink);
            if(i==SelectedPitcher)SelectedMember=FaceIdentity.Profile(row.Profile).Index;
            Cell(row.Profile.Number.ToString("00"),14,y+2,38);portraits.Draw(batch,FaceIdentity.Profile(row.Profile),new(54,y,18,18));Cell(ui[row.Profile.NameKey],78,y+2,160);Cell(ui[row.StateKey],248,y+2,170,Mint);
            Cell(row.AppearanceOrder?.ToString()??"―",430,y+2,65);Cell(ui[row.Profile.OccupationKey],504,y+2,270);
        }
        if(!match.CompletePitchingHistory)Cell(ui["pitchLegacyNote"],14,503,774,Gold,10);
    }
    private void DrawDetail(SpriteBatch batch,Match match,Club club,PlayEvent? play,float age){
        var member=Math.Clamp(SelectedMember,0,PlayerDirectory.Count-1);
        var row=PlayerDataView.MemberRow(match,club,member,play,age);var timing=TimingRules.Profile(club.Id,member);
        var registered=PitcherDataView.Rows(match,club,play,age).Any(p=>p.Profile.Id==row.Profile.Id);
        Cell($"#{row.Profile.Number:00}  {ui[row.Profile.NameKey]}",16,359,374,Mint,18);
        Cell(ui[match.PartialStatistics?"detailPartial":"detailCurrent"],405,359,375,Gold);
        PersonalAbilityCards.Draw(batch,pixel,text,ui,timing,registered?"personalRegistered":"personalReserve",row.Profile.OccupationKey,SpinRules.Profile(club.Id,member));
        Cell(ui.Format("personalLiveStats",ui[row.StateKey],row.Stats.PlateAppearances,row.Stats.Hits,row.Stats.Runs,row.Stats.Steals),16,498,765,Gold,11);
    }
    private void DrawBench(SpriteBatch batch,Match match,Club club,SeriesSchedule? schedule){
        var home=club.Id==match.Fixture.Home.Id;
        foreach(var (key,x,width) in new[]{("dataNumber",14,35),("dataName",78,160),("rosterRole",246,150),("dataJob",403,170),("detailPAHit",600,175)})Cell(ui[key],x,356,width,Gold,11);
        for(var i=0;i<bench.Length;i++){
            var y=376+i*15;var id=bench[i];var person=PlayerDirectory.Get(club,id);var stats=match.IndividualStatistics(home,id);if(i==SelectedReserve)SelectedMember=id;
            batch.Draw(pixel,new Rectangle(10,y,774,15),i==SelectedReserve?new Color(58,69,86):Ink);
            Cell(person.Number.ToString("00"),14,y,35);portraits.Draw(batch,FaceIdentity.Player(club,id),new(54,y,15,15));Cell(ui[person.NameKey],78,y,160);Cell(ui[PlayerDirectory.RoleKey(id)],246,y,150);Cell(ui[person.OccupationKey],403,y,170);
            Cell($"{stats.PlateAppearances} / {stats.Hits}",600,y,175);
        }
        batch.Draw(pixel,PromoteButton,new Color(47,61,78));Cell(Source==0&&club.Id==0?ui.Format("reservePromote",ui[PlayerDirectory.PositionAt(Selected)],Selected+1):ui["reserveReadOnly"],24,489,570,Mint,12);
        if(schedule is not null){var id=schedule.StartingLineup(club.Id)[Selected];Cell(ui.Format("reservePlanned",ui[PlayerDirectory.Get(club,id).NameKey]),620,489,320,Gold,11);}
    }
    private void DrawOfficials(SpriteBatch batch,int page){
        if(page==0){Cell(ui["dataName"],64,356,190,Gold,11);Cell(ui["rosterRole"],280,356,240,Gold,11);Cell(ui["rosterAffiliation"],550,356,234,Gold,11);
            for(var i=0;i<Officials.All.Count;i++){var person=Officials.All[i];var y=376+i*25;
                batch.Draw(pixel,new Rectangle(10,y,774,24),i==Selected%Officials.All.Count?new Color(58,69,86):Ink);
                portraits.Draw(batch,FaceIdentity.Official(i),new(24,y+1,22,22));Cell(ui[person.NameKey],64,y+3,190);Cell(ui[person.RoleKey],280,y+3,240);Cell(ui["officialAffiliation"],550,y+3,234);
            }
        }else{var person=Officials.All[Selected%Officials.All.Count];Cell(ui[person.NameKey],16,359,900,Mint,19);Cell(ui[person.RoleKey],16,400,900,Gold,16);Cell(person.Id,16,435,900);}
        Cell(ui["officialFuture"],16,490,774,Gold,11);
    }
}
