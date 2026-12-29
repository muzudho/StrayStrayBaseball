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
        var profile=PlayerDirectory.Get(club,match.PlayerIndex(home,slot,play,age)) with{BattingOrder=slot+1};
        var bottom=play?.BattingHome??match.Bottom;var offense=bottom?match.Fixture.Home:match.Fixture.Away;
        var state="rowBench";
        if(play?.Change is {} change)state=slot==0&&home==change.Home?"rowPitchChange":slot==match.BatterSlot&&home==play.BattingHome?"rowWaiting":"rowFielding";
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
public sealed class PlayerDataPanel(Texture2D pixel,JapaneseTextRenderer text,UiCatalog ui,ClubPresentation clubs)
{
    public bool Opponent {get;set;}
    public int Selected {get;set;}
    public int Page {get;set;}
    private static Rectangle PageButton=>new(12,328,232,25);
    private static Rectangle PreviousButton=>new(14,486,150,24);
    private static Rectangle NextButton=>new(172,486,150,24);
    public static Rectangle BallparkTab=>new(650,240,142,23);
    public static Rectangle DataTab=>new(796,240,152,23);
    private static Rectangle TeamButton=>new(704,328,240,24);
    private static readonly Color Ink=new(26,28,48),Paper=new(255,240,212),Mint=new(123,239,222);
    public void Tabs(SpriteBatch batch,bool visible)
    {
        foreach(var (rect,key,on) in new[]{(BallparkTab,"tabBallpark",!visible),(DataTab,"tabPlayers",visible)})
        {
            batch.Draw(pixel,rect,on?Mint:Ink*.94f);
            text.Draw(ui[key],new Rectangle(rect.X+10,rect.Y+2,rect.Width-18,20),on?Ink:Paper,12);
        }
    }
    public bool Click(Point point)
    {
        if(PageButton.Contains(point)){Page=1-Page;return true;}
        if(Page==1 && PreviousButton.Contains(point)){Selected=(Selected+8)%9;return true;}
        if(Page==1 && NextButton.Contains(point)){Selected=(Selected+1)%9;return true;}
        if(TeamButton.Contains(point)){Opponent=!Opponent;return true;}
        if(Page==0 && point.X>=12&&point.X<948&&point.Y>=376&&point.Y<511)
        {Selected=Math.Clamp((point.Y-376)/15,0,8);return true;}
        return false;
    }
    public void Draw(SpriteBatch batch,Match match,PlayEvent? play,float age)
    {
        var panel=GameLayout.StoryArea;var club=Opponent?match.Fixture.Opponent:Clubs.Moonstrays;
        batch.Draw(pixel,panel,Ink);
        batch.Draw(pixel,PageButton,new Color(47,61,78));
        text.Draw(ui[Page==0?"dataPageList":"dataPageDetail"],new(20,330,218,22),Mint,13);
        clubs.Badge(batch,club,new(256,328,25,25));
        text.Draw(ui[club.NameKey],new(290,331,401,21),Paper,13);
        batch.Draw(pixel,TeamButton,club.Primary);
        text.Draw(ui[Opponent?"showOwnTeam":"showOpponent"],new(714,331,220,20),Paper,12);
        if(Page==1){DrawDetail(batch,match,club,play,age);return;}
        var columns=new (string Key,int X,int Width)[]
        {
            ("dataNumber",14,35),("dataName",54,138),("dataPosition",199,62),("dataOrder",265,42),
            ("dataJob",313,161),("dataState",483,158),("dataPA",657,48),
            ("dataHit",723,48),("dataRun",789,48),("dataSteal",855,72)
        };
        foreach(var col in columns)text.Draw(ui[col.Key],new(col.X,356,col.Width,17),new(255,211,142),11);
        for(var slot=0;slot<9;slot++)
        {
            var y=376+slot*15;var row=PlayerDataView.Row(match,club,slot,play,age);
            batch.Draw(pixel,new Rectangle(10,y,938,15),slot==Selected?new Color(58,69,86):slot%2==0?new Color(35,38,60):Ink);
            void Cell(string value,int column,Color? color=null)=>text.Draw(value,new(columns[column].X,y,columns[column].Width,15),color??Paper,12);
            Cell(row.Profile.Number.ToString("00"),0);Cell(ui[row.Profile.NameKey],1);
            Cell(ui[row.Profile.PositionKey],2);Cell(row.Profile.BattingOrder.ToString(),3);
            Cell(ui[row.Profile.OccupationKey],4);Cell(ui[row.StateKey],5,row.StateKey is "rowRunning" or "rowBatting"?Mint:Paper);
            Cell(row.Stats.PlateAppearances.ToString(),6);Cell(row.Stats.Hits.ToString(),7);
            Cell(row.Stats.Runs.ToString(),8);Cell(row.Stats.Steals.ToString(),9);
        }
        text.Draw(ui["dataPageHelp"],new(14,515,495,16),new(255,211,142),10);
    }

    private void DrawDetail(SpriteBatch batch,Match match,Club club,PlayEvent? play,float age)
    {
        var row=PlayerDataView.Row(match,club,Selected,play,age);
        var body=Clubs.Player(club,match.PlayerIndex(club.Id==match.Fixture.Home.Id,Selected,play,age));
        text.Draw($"#{row.Profile.Number:00}  {ui[row.Profile.NameKey]}",new(16,359,430,27),Mint,19);
        text.Draw(ui[match.PartialStatistics?"detailPartial":"detailCurrent"],new(490,359,448,22),new(255,211,142),12);
        var fields=new (string Key,string Value)[]{
            ("dataJob",ui[row.Profile.OccupationKey]),("dataPosition",ui[row.Profile.PositionKey]),
            ("dataOrder",row.Profile.BattingOrder.ToString()),("dataState",ui[row.StateKey]),
            ("detailPAHit",$"{row.Stats.PlateAppearances} / {row.Stats.Hits}"),
            ("detailRunSteal",$"{row.Stats.Runs} / {row.Stats.Steals}"),
            ("detailBodyHeight",body.Height.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)),
            ("detailBodyWidth",body.Width.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)),
            ("detailBodyType",ui[body.Robot?"detailRobot":"detailHuman"]),
            ("detailIdentifier",row.Profile.Id)
        };
        for(var i=0;i<fields.Length;i++){
            var x=i%2==0?16:490;var y=392+i/2*18;
            text.Draw(ui[fields[i].Key],new(x,y,180,18),new(255,211,142),12);
            text.Draw(fields[i].Value,new(x+182,y,264,18),Paper,12);
        }
        foreach(var (rect,key) in new[]{(PreviousButton,"detailPrevious"),(NextButton,"detailNext")}){
            batch.Draw(pixel,rect,new Color(47,61,78));
            text.Draw(ui[key],new(rect.X+10,rect.Y+2,rect.Width-16,20),Mint,12);
        }
        text.Draw(ui["detailModelNote"],new(340,488,600,22),Paper,11);
        text.Draw(ui["dataPageHelp"],new(14,515,495,16),new(255,211,142),10);
    }
}
