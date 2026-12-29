using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;
namespace StrayStrayBaseball.Presentation;
public sealed class StandingsPanel(Texture2D pixel,JapaneseTextRenderer text,UiCatalog ui,ClubPresentation clubs)
{
    public void Draw(SpriteBatch batch,SeriesSchedule schedule){
        var ink=new Color(26,28,48);var paper=new Color(255,240,212);var gold=new Color(255,211,142);var mint=new Color(123,239,222);
        batch.Draw(pixel,GameLayout.StoryArea,ink);
        void Cell(string value,int x,int y,int width,Color? color=null,int size=12)=>text.Draw(value,new(x,y,width,18),color??paper,size);
        Cell(ui.Format("standingsTitle",schedule.Year,ui[SeasonRules.NameKey(schedule.Phase)],schedule.Week,schedule.Weeks,ui[SeasonRules.TimeKey(schedule.TimeSlot)]),16,331,930,mint,14);
        var cols=new (string Key,int X,int Width)[]{("rankNumber",14,38),("rankClub",84,300),("rankPlayed",393,48),("rankWin",447,45),("rankLoss",500,45),("rankDraw",552,45),("rankPct",604,67),("rankDiff",678,58),("rankRain",743,55),("rankStatus",808,135)};
        foreach(var col in cols)Cell(ui[col.Key],col.X,356,col.Width,gold,11);
        var rows=schedule.Standings();var rank=0;
        for(var i=0;i<rows.Count;i++){
            var row=rows[i];var y=378+i*18;if(row.Participating)rank++;
            batch.Draw(pixel,new Rectangle(10,y,938,18),row.Club.Id==0?new Color(57,59,87):i%2==0?new Color(35,38,60):ink);
            clubs.Badge(batch,row.Club,new(53,y,22,17));
            string[] values=[row.Participating?rank.ToString():"-",ui[row.Club.NameKey],row.Games.ToString(),row.Wins.ToString(),row.Losses.ToString(),row.Draws.ToString(),row.Wins+row.Losses==0?"-":row.Percentage.ToString(".000",System.Globalization.CultureInfo.InvariantCulture),row.Difference.ToString("+0;-0;0"),row.Rainouts.ToString(),ui[!row.Participating?"rankEliminated":rank<=SeasonRules.Qualifiers(schedule.Phase)?"rankQualifying":"rankPlaying"]];
            for(var c=0;c<values.Length;c++)Cell(values[c],cols[c].X,y,cols[c].Width,row.Participating?paper:new Color(150,151,170),c==1?11:12);
        }
        Cell(ui[schedule.IsLegacy?"standingsLegacy":"standingsLive"],16,507,490,gold,10);
        Cell(ui["standingsRules"],16,523,495,paper,9);
    }
}
