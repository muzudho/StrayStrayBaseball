using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;

namespace StrayStrayBaseball.Presentation;

public sealed class ScoreboardPanel(Texture2D pixel, JapaneseTextRenderer text, UiCatalog ui, ClubPresentation clubs)
{
    public void Draw(SpriteBatch batch, Match match, string? broadcastPhase = null, PlayEvent? play = null, float age = 0)
    {
        var panel = GameLayout.Scoreboard;
        var pending=play is not null && age<PlayMotion.ActionSeconds(play);
        var inningNow=pending?play!.Inning:match.Inning;
        var bottomNow=pending?play!.BattingHome:match.Bottom;
        var outsNow=pending?play!.OutsBefore:match.Outs;
        var finished=match.Finished&&!pending;
        var awayScore=pending?play!.AwayScoreBefore:match.AwayScore;
        var homeScore=pending?play!.HomeScoreBefore:match.HomeScore;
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
        var firstInning=Math.Max(0,inningNow-9);
        for (var column = 0; column < 9; column++)
        {
            var inning=firstInning+column;
            var x = 205 + column * 31;
            Label((inning + 1).ToString(), x + 8, 3, 26, 14, 11, gold);
            var awayPlayed = !match.Fixture.Rainout&&(inning < inningNow);
            var homePlayed = !match.Fixture.Rainout&&(inning < inningNow - 1 || (inning == inningNow - 1 && bottomNow));
            Label(awayPlayed ? (match.AwayInnings[inning]-(pending&&inning==play!.Inning-1?match.AwayScore-awayScore:0)).ToString() : ui["boardUnplayed"], x + 6, 17, 28, 16, 12, cream);
            Label(homePlayed ? (match.HomeInnings[inning]-(pending&&inning==play!.Inning-1?match.HomeScore-homeScore:0)).ToString() : ui["boardUnplayed"], x + 6, 33, 28, 17, 12, cream);
            if (inning == inningNow - 1 && !finished)
                batch.Draw(pixel, new Rectangle(x + 2, panel.Y + (bottomNow ? 48 : 32), 28, 1), gold);
        }
        Label(ui["boardTotal"], 494, 3, 60, 14, 11, gold);
        Label(awayScore.ToString(), 500, 17, 54, 16, 13, cream);
        Label(homeScore.ToString(), 500, 33, 54, 17, 13, cream);
        var status = finished ? ui["FULL TIME"] : ui.Format("boardStatus", inningNow, ui[bottomNow ? "bottom" : "top"], outsNow);
        if(pending&&play?.Spin is {} spin&&age<(play.Kind==PlayKind.HomeRun?HomeRunFlight.SpinLandingTime(play.Spin)-HomeRunFlight.ContactTime:PlayMotion.PickupSeconds(play)))status+=" / "+ui[SpinRules.Key(spin.Kind)];
        Label(status, 556, 7, 384, 21, 16, cream);
        Label(play?.FoulCatch is not null&&age>=FoulCatchRules.CatchSeconds?ui["FOUL FLY"]:match.Rain is {} rain?ui[RainRules.Message(rain)]:SurfacePresentation.IrregularVisible(play,age)?ui[SurfacePresentation.IrregularMessageKey(play!,age)]:match.Fixture.Rainout?ui["rainout"]:play?.Change is {} c ? ui.Format("reliefBoard",c.Outgoing+1,c.Incoming+1) : broadcastPhase is not null ? ui[broadcastPhase] : pending ? ui["playPending"] : ui[match.LastPlay], 556, 30, 190, 20, 14, gold);
    }
}
