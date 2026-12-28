using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;

namespace StrayStrayBaseball.Presentation;

public sealed class ScoreboardPanel(Texture2D pixel, JapaneseTextRenderer text, UiCatalog ui, ClubPresentation clubs)
{
    public void Draw(SpriteBatch batch, Match match, string? broadcastPhase = null)
    {
        var panel = GameLayout.Scoreboard;
        var ink = new Color(22, 29, 49); var cream = new Color(255, 240, 205); var gold = new Color(237, 194, 111);
        batch.Draw(pixel, panel, ink);
        batch.Draw(pixel, new Rectangle(panel.X, panel.Y, panel.Width, 2), gold);
        batch.Draw(pixel, new Rectangle(panel.X, panel.Bottom - 2, panel.Width, 2), gold);
        void Label(string value, int x, int y, int width, int height, int size, Color color) =>
            text.Draw(value, new Rectangle(x, panel.Y + y, width, height), color, size);
        Label(ui["boardTeam"], 16, 3, 172, 14, 11, gold);
        clubs.Badge(batch, match.Fixture.Away, new Rectangle(13,panel.Y+17,18,16));
        Label(ui[match.Fixture.Away.ShortKey], 36, 17, 163, 16, 12, cream);
        clubs.Badge(batch, match.Fixture.Home, new Rectangle(13,panel.Y+34,18,16));
        Label(ui[match.Fixture.Home.ShortKey], 36, 33, 163, 17, 12, cream);
        for (var inning = 0; inning < 9; inning++)
        {
            var x = 205 + inning * 31;
            Label((inning + 1).ToString(), x + 8, 3, 26, 14, 11, gold);
            var awayPlayed = match.Finished || inning < match.Inning;
            var homePlayed = match.Finished || inning < match.Inning - 1 || (inning == match.Inning - 1 && match.Bottom);
            Label(awayPlayed ? match.AwayInnings[inning].ToString() : ui["boardUnplayed"], x + 6, 17, 28, 16, 12, cream);
            Label(homePlayed ? match.HomeInnings[inning].ToString() : ui["boardUnplayed"], x + 6, 33, 28, 17, 12, cream);
            if (inning == match.Inning - 1 && !match.Finished)
                batch.Draw(pixel, new Rectangle(x + 2, panel.Y + (match.Bottom ? 48 : 32), 28, 1), gold);
        }
        Label(ui["boardTotal"], 494, 3, 60, 14, 11, gold);
        Label(match.AwayScore.ToString(), 500, 17, 54, 16, 13, cream);
        Label(match.HomeScore.ToString(), 500, 33, 54, 17, 13, cream);
        var status = match.Finished ? ui["FULL TIME"] : ui.Format("boardStatus", match.Inning, ui[match.Bottom ? "bottom" : "top"], match.Outs);
        Label(status, 556, 7, 384, 21, 16, cream);
        Label(broadcastPhase is not null ? ui[broadcastPhase] : ui[match.LastPlay], 556, 30, 384, 20, 14, gold);
    }
}
