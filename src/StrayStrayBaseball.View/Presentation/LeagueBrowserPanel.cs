using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;
public sealed class LeagueBrowserPanel(Texture2D pixel,JapaneseTextRenderer text,UiCatalog ui)
{
    public int Stadium {get;set;}
    public bool Click(Point point,bool stadiums,LiveLeague? live){
        if(!GameLayout.StoryArea.Contains(point))return false;
        if(stadiums){var row=(point.Y-355)/15;if(point.X<440&&point.Y>=355&&row>=0&&row<StadiumDirectory.All.Count)Stadium=row;}
        else if(live is not null){var row=(point.Y-360)/23;if(point.Y>=360&&row>=0&&row<live.Games.Count)live.Selected=live.Games[row].Match.Fixture.EventId;}
        return true;
    }
    public void Move(int delta,bool stadiums,LiveLeague? live){
        if(stadiums)Stadium=(Stadium+delta+StadiumDirectory.All.Count)%StadiumDirectory.All.Count;
        else if(live is not null){var list=live.Games.ToList();var index=list.IndexOf(live.Watched);live.Selected=list[(index+delta+list.Count)%list.Count].Match.Fixture.EventId;}
    }
    public void Draw(SpriteBatch batch,bool stadiums,LiveLeague? live){
        var paper=new Color(255,240,212);var mint=new Color(123,239,222);var gold=new Color(255,211,142);
        batch.Draw(pixel,GameLayout.StoryArea,new Color(26,28,48));
        void Label(string value,int x,int y,int width,int size=12,Color? color=null)=>text.Draw(value,new(x,y,width,20),color??paper,size);
        Label(ui[stadiums?"tabStadiums":"tabLiveGames"],16,330,900,15,mint);
        if(stadiums){
            foreach(var ground in StadiumDirectory.All){var y=355+ground.Id*15;
                if(ground.Id==Stadium)batch.Draw(pixel,new Rectangle(12,y,423,15),new Color(54,71,84));
                Label(ui[ground.NameKey],20,y,410,11,ground.Id==Stadium?mint:paper);}
            var site=StadiumDirectory.All[Stadium];
            Label(ui[site.NameKey],456,356,485,16,gold);
            Label(site.HomeClubId is {} home?ui[Clubs.All[home].NameKey]:ui["stadiumNoHome"],456,378,485,11);
            Label(ui[site.HasLights?"stadiumLights":"stadiumNoLights"],456,398,485,11);
            var materials=GroundMaterials.For(site.Id);
            Label(ui.Format("parkMaterials",ui[GroundMaterials.Get(materials.Infield).NameKey],ui[GroundMaterials.Get(materials.Outfield).NameKey]),456,416,485,11);
            var park=InfieldParks.Get(site.Id);
            Label(ui[InfieldParks.SeatingKey(park.Seating)],456,436,485,11);
            Label(ui.Format("parkWidth",park.FoulWidth,ui[site.Id==0?"parkSparse":"parkLocal"]),456,456,485,11);
            var condition=StadiumConditions.Get(site.Id);
            Label(ui[condition.ConstraintKey],456,476,485,10,gold);
            Label(ui[site.Id==0?"parkMoonEmpty":condition.BudgetKey],456,496,485,10);
        }else if(live is not null){
            for(var i=0;i<live.Games.Count;i++){var game=live.Games[i];var m=game.Match;var y=360+i*23;
                if(game==live.Watched)batch.Draw(pixel,new Rectangle(12,y,936,22),new Color(54,71,84));
                var f=m.Fixture;
                Label(ui.Format("liveFixture",ui[Clubs.All[f.Away.Id].ShortKey],m.AwayScore,m.HomeScore,ui[Clubs.All[f.Home.Id].ShortKey]),20,y,465,12,game==live.Watched?mint:paper);
                var status=!game.Started?ui["liveWaiting"]:m.Rain is {} rain?ui[RainRules.Message(rain)]:f.Rainout?ui["rainout"]:game.Done?ui["FULL TIME"]:ui.Format("boardStatus",m.Inning,ui[m.Bottom?"bottom":"top"],m.Outs);
                Label(status,495,y,240,12,gold);
                Label(ui[StadiumDirectory.All[f.Home.Id].NameKey],740,y,205,10);
            }
        }else Label(ui["liveBeforeStart"],20,365,900);
        Label(ui["browserHelp"],16,514,490,10,gold);
    }
}
