using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;

public sealed record LivePlayerRow(PlayerProfile Profile,string StateKey,PlayerStats Stats);
public static class PlayerDataView
{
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
        return new(profile,state,match.VisibleStatistics(home,slot,play,age));
    }
}
public sealed record StarterRequest(int Club,int Position,int Member);
public sealed class PlayerDataPanel(Texture2D pixel,JapaneseTextRenderer text,UiCatalog ui,ClubPresentation clubs)
{
    public int Source {get;set;}
    public bool Opponent {get=>Source==1;set=>Source=value?1:0;}
    public int Selected {get;set;}
    public int SelectedReserve {get;set;}
    public int Page {get;set;}
    public int PageCount=>Source==2?2:3;
    public string MessageKey {get;set;}="";
    private int shownClub;
    private int[] bench=Enumerable.Range(9,7).ToArray();
    public StarterRequest? Request {get;private set;}
    public StarterRequest? TakeRequest(){var value=Request;Request=null;return value;}
    public void CycleSource(){Source=(Source+1)%3;Page=0;Selected=0;SelectedReserve=0;MessageKey="";}
    public void MovePage(int direction=1){Page=(Page+direction+PageCount)%PageCount;MessageKey="";}
    public void Move(int delta){if(Page==2&&Source!=2)SelectedReserve=(SelectedReserve+delta+7)%7;else Selected=(Selected+delta+(Source==2?Officials.All.Count:9))%(Source==2?Officials.All.Count:9);}
    public void RequestStarter(){if(Page==2&&Source==0&&shownClub==0)Request=new(shownClub,Selected,bench[Math.Clamp(SelectedReserve,0,bench.Length-1)]);}
    public static Rectangle BallparkTab=>new(500,240,142,23);
    public static Rectangle DataTab=>new(650,240,142,23);
    public static Rectangle StandingsTab=>new(800,240,148,23);
    private static Rectangle PageButton=>new(12,328,232,25);
    private static Rectangle TeamButton=>new(704,328,240,24);
    private static Rectangle PromoteButton=>new(14,486,590,24);
    private static readonly Color Ink=new(26,28,48),Paper=new(255,240,212),Mint=new(123,239,222),Gold=new(255,211,142);
    public void Tabs(SpriteBatch batch,bool visible,bool standings=false){
        foreach(var (rect,key,on) in new[]{(BallparkTab,"tabBallpark",!visible&&!standings),(DataTab,"tabPlayers",visible),(StandingsTab,"tabStandings",standings)}){
            batch.Draw(pixel,rect,on?Mint:Ink*.94f);text.Draw(ui[key],new(rect.X+10,rect.Y+2,rect.Width-18,20),on?Ink:Paper,12);
        }
    }
    public bool Click(Point point){
        if(PageButton.Contains(point)){MovePage();return true;}
        if(TeamButton.Contains(point)){CycleSource();return true;}
        if(Page==2&&Source!=2&&PromoteButton.Contains(point)){RequestStarter();return true;}
        if(point.X>=12&&point.X<948&&point.Y>=376&&point.Y<511){
            if(Page==0)Selected=Math.Clamp((point.Y-376)/15,0,Source==2?Officials.All.Count-1:8);
            else if(Page==2)SelectedReserve=Math.Clamp((point.Y-376)/15,0,6);
            return true;
        }
        return false;
    }
    private void Cell(string value,int x,int y,int width,Color? color=null,int size=12)=>text.Draw(value,new(x,y,width,17),color??Paper,size);
    public void Draw(SpriteBatch batch,Match match,PlayEvent? play,float age,SeriesSchedule? schedule=null){
        var club=Source==0?match.Fixture.Focus:match.Fixture.Opponent;shownClub=club.Id;
        batch.Draw(pixel,GameLayout.StoryArea,Ink);batch.Draw(pixel,PageButton,new Color(47,61,78));
        var page=Math.Clamp(Page,0,PageCount-1);Page=page;
        Cell(ui.Format(Source==2?"officialPage":"rosterPage",page+1,PageCount,ui[page==0?(Source==2?"officialList":"rosterList"):page==1?"rosterDetail":"rosterBench"]),20,331,220,Mint,13);
        if(Source!=2){clubs.Badge(batch,club,new(256,328,25,25));Cell(ui[club.NameKey],290,331,401,null,13);}
        else Cell(ui["officialRosterTitle"],256,331,435,Gold,13);
        batch.Draw(pixel,TeamButton,Source==2?new Color(77,72,102):club.Primary);
        Cell(ui[Source==0?"rosterToOpponent":Source==1?"rosterToOfficials":"rosterToOwn"],714,331,220);
        if(Source==2)DrawOfficials(batch,page);
        else if(page==0)DrawList(batch,match,club,play,age);
        else if(page==1)DrawDetail(batch,match,club,play,age);
        else DrawBench(batch,match,club,schedule);
        Cell(ui[string.IsNullOrEmpty(MessageKey)?Source==2?"officialHelp":"dataPageHelp":MessageKey],14,515,495,Gold,10);
    }
    private void DrawList(SpriteBatch batch,Match match,Club club,PlayEvent? play,float age){
        var columns=new (string Key,int X,int Width)[]{("dataNumber",14,35),("dataName",54,138),("dataPosition",199,62),("dataOrder",265,42),("dataJob",313,161),("dataState",483,158),("dataPA",657,48),("dataHit",723,48),("dataRun",789,48),("dataSteal",855,72)};
        foreach(var col in columns)Cell(ui[col.Key],col.X,356,col.Width,Gold,11);
        for(var slot=0;slot<9;slot++){
            var y=376+slot*15;var row=PlayerDataView.Row(match,club,slot,play,age);
            batch.Draw(pixel,new Rectangle(10,y,938,15),slot==Selected?new Color(58,69,86):slot%2==0?new Color(35,38,60):Ink);
            string[] values=[row.Profile.Number.ToString("00"),ui[row.Profile.NameKey],ui[row.Profile.PositionKey],row.Profile.BattingOrder.ToString(),ui[row.Profile.OccupationKey],ui[row.StateKey],row.Stats.PlateAppearances.ToString(),row.Stats.Hits.ToString(),row.Stats.Runs.ToString(),row.Stats.Steals.ToString()];
            for(var i=0;i<values.Length;i++)Cell(values[i],columns[i].X,y,columns[i].Width,i==5?Mint:Paper);
        }
    }
    private void DrawDetail(SpriteBatch batch,Match match,Club club,PlayEvent? play,float age){
        var row=PlayerDataView.Row(match,club,Selected,play,age);var member=match.PlayerIndex(club.Id==match.Fixture.Home.Id,Selected,play,age);var body=Clubs.Player(club,member);
        Cell($"#{row.Profile.Number:00}  {ui[row.Profile.NameKey]}",16,359,455,Mint,18);
        Cell(ui[match.PartialStatistics?"detailPartial":"detailCurrent"],490,359,448,Gold);
        var fields=new (string Key,string Value)[]{("dataJob",ui[row.Profile.OccupationKey]),("dataPosition",ui[row.Profile.PositionKey]),("dataOrder",row.Profile.BattingOrder.ToString()),("dataState",ui[row.StateKey]),("detailPAHit",$"{row.Stats.PlateAppearances} / {row.Stats.Hits}"),("detailRunSteal",$"{row.Stats.Runs} / {row.Stats.Steals}"),("detailBodyHeight",body.Height.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)),("detailBodyWidth",body.Width.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)),("detailBodyType",ui[body.Robot?"detailRobot":body.Female?"detailFemale":"detailHuman"]),("detailIdentifier",row.Profile.Id)};
        for(var i=0;i<fields.Length;i++){var x=i%2==0?16:490;var y=392+i/2*18;Cell(ui[fields[i].Key],x,y,180,Gold);Cell(fields[i].Value,x+182,y,264);}
        Cell(ui["detailModelNote"],16,490,925,null,11);
    }
    private void DrawBench(SpriteBatch batch,Match match,Club club,SeriesSchedule? schedule){
        var home=club.Id==match.Fixture.Home.Id;bench=Enumerable.Range(0,PlayerDirectory.Count).Except(match.Lineup(home)).ToArray();
        foreach(var (key,x,width) in new[]{("dataNumber",14,35),("dataName",54,230),("rosterRole",300,190),("dataJob",500,210),("detailPAHit",740,185)})Cell(ui[key],x,356,width,Gold,11);
        for(var i=0;i<bench.Length;i++){
            var y=376+i*15;var id=bench[i];var person=PlayerDirectory.Get(club,id);var stats=match.IndividualStatistics(home,id);
            batch.Draw(pixel,new Rectangle(10,y,938,15),i==SelectedReserve?new Color(58,69,86):Ink);
            Cell(person.Number.ToString("00"),14,y,35);Cell(ui[person.NameKey],54,y,230);Cell(ui[PlayerDirectory.RoleKey(id)],300,y,190);Cell(ui[person.OccupationKey],500,y,210);
            Cell($"{stats.PlateAppearances} / {stats.Hits}",740,y,185);
        }
        batch.Draw(pixel,PromoteButton,new Color(47,61,78));Cell(Source==0&&club.Id==0?ui.Format("reservePromote",ui[PlayerDirectory.PositionAt(Selected)],Selected+1):ui["reserveReadOnly"],24,489,570,Mint,12);
        if(schedule is not null){var id=schedule.StartingLineup(club.Id)[Selected];Cell(ui.Format("reservePlanned",ui[PlayerDirectory.Get(club,id).NameKey]),620,489,320,Gold,11);}
    }
    private void DrawOfficials(SpriteBatch batch,int page){
        if(page==0){Cell(ui["dataName"],24,356,230,Gold,11);Cell(ui["rosterRole"],280,356,240,Gold,11);Cell(ui["rosterAffiliation"],550,356,380,Gold,11);
            for(var i=0;i<Officials.All.Count;i++){var person=Officials.All[i];var y=376+i*25;
                batch.Draw(pixel,new Rectangle(10,y,938,24),i==Selected%Officials.All.Count?new Color(58,69,86):Ink);
                Cell(ui[person.NameKey],24,y+3,230);Cell(ui[person.RoleKey],280,y+3,240);Cell(ui["officialAffiliation"],550,y+3,380);
            }
        }else{var person=Officials.All[Selected%Officials.All.Count];Cell(ui[person.NameKey],16,359,900,Mint,19);Cell(ui[person.RoleKey],16,400,900,Gold,16);Cell(person.Id,16,435,900);}
        Cell(ui["officialFuture"],16,490,925,Gold,11);
    }
}
