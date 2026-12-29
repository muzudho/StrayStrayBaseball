using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;

namespace StrayStrayBaseball.Presentation;

public sealed class ClubPresentation : IDisposable
{
    private readonly Dictionary<int,Texture2D> logos = [];
    private readonly Texture2D pixel;
    private readonly JapaneseTextRenderer text;
    private readonly UiCatalog ui;
    public ClubPresentation(GraphicsDevice device, Texture2D pixel, JapaneseTextRenderer text, UiCatalog ui)
    {
        this.pixel=pixel; this.text=text; this.ui=ui;
        foreach(var club in Clubs.All)
        {
            if(string.IsNullOrEmpty(club.LogoFile))continue;
            using var stream=File.OpenRead(Path.Combine(AppContext.BaseDirectory,"Assets","Teams",club.LogoFile));
            // SpriteBatch AlphaBlend expects premultiplied RGB, including antialiased transparent crest edges.
            var texture=Texture2D.FromStream(device,stream,rgba=>{
                for(var i=0;i<rgba.Length;i+=4){rgba[i]=(byte)(rgba[i]*rgba[i+3]/255);rgba[i+1]=(byte)(rgba[i+1]*rgba[i+3]/255);rgba[i+2]=(byte)(rgba[i+2]*rgba[i+3]/255);}
            });
            var r=club.LogoSource;
            if(r.X<0 || r.Y<0 || r.Right>texture.Width || r.Bottom>texture.Height)
                throw new InvalidDataException($"Logo source is outside {club.LogoFile}.");
            logos.Add(club.Id,texture);
        }
    }
    public void Badge(SpriteBatch batch, Club club, Rectangle target)
    {
        // Display the original concept-board crest directly; source artwork is never modified.
        if(!logos.ContainsKey(club.Id)){
            batch.Draw(pixel,target,club.Primary);
            var inset=Math.Max(1,target.Width/9);batch.Draw(pixel,new Rectangle(target.X+inset,target.Y+inset,target.Width-inset*2,target.Height-inset*2),club.Accent);
            batch.Draw(pixel,new Rectangle(target.X+inset*2,target.Y+inset*2,target.Width-inset*4,target.Height-inset*4),club.Primary);
            text.Draw(club.Id switch{4=>"G",5=>"V",_=>"K"},new(target.X+inset,target.Y+inset,target.Width-inset*2,target.Height-inset*2),Color.White,Math.Max(9,target.Height/2));return;
        }
        var source=club.LogoSource;
        var scale=Math.Min(target.Width/(float)source.Width,target.Height/(float)source.Height);
        var w=(int)(source.Width*scale); var h=(int)(source.Height*scale);
        batch.Draw(logos[club.Id],new Rectangle(target.Center.X-w/2,target.Center.Y-h/2,w,h),source,Color.White);
    }
    public static bool ShowScoreHeader(Match match,PlayEvent? play,float age)=>play is not null&&
        (match.HomeScore>play.HomeScoreBefore||match.AwayScore>play.AwayScoreBefore)&&
        age>=PlayTiming.ActionSeconds(play)&&age<PlayTiming.ActionSeconds(play)+4;
    public void Header(SpriteBatch batch, Fixture fixture)
    {
        var paper=new Color(255,240,212);
        batch.Draw(pixel,new Rectangle(8,5,944,57),new Color(25,26,47)*.95f);
        Badge(batch,fixture.Away,new Rectangle(14,9,45,45));
        Badge(batch,fixture.Home,new Rectangle(899,9,45,45));
        text.Draw(ui[fixture.Away.NameKey],new Rectangle(66,10,379,22),paper,14);
        text.Draw(ui["versus"],new Rectangle(465,12,45,21),new Color(255,211,142),14);
        text.Draw(ui[fixture.Home.NameKey],new Rectangle(527,10,365,22),paper,14);
        text.Draw(ui["boardAway"],new Rectangle(66,35,65,18),paper,10);
        text.Draw(ui["boardHome"],new Rectangle(527,35,65,18),paper,10);
        text.Draw(fixture.Phase>=0?ui.Format("tournamentHeader",ui[SeasonRules.NameKey(fixture.Phase)],fixture.Year,fixture.Week,SeasonRules.Weeks(fixture.Phase),ui[SeasonRules.TimeKey(fixture.TimeSlot)]):ui.Format("seriesStatus",Fixture.LeagueClass,Fixture.LeagueClasses,fixture.SeriesNumber,fixture.GameInSeries,ui[LeagueIdentity.NameKey]),
            new Rectangle(136,35,370,19),paper,11);
        text.Draw(ui[fixture.Home.GroundKey],new Rectangle(596,35,294,19),fixture.Home.Accent,11);
    }
    public void Dispose() { foreach(var logo in logos.Values) logo.Dispose(); }
}
