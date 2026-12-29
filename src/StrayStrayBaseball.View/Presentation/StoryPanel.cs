using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;

namespace StrayStrayBaseball.Presentation;

public sealed class StoryPanel : IDisposable
{
    private readonly Texture2D[] backgrounds;
    public int DayPhase {get;set;}=2;
    private readonly Texture2D lilifa, umpire, scoutingRoom, scoutingLilifa, circle, tail, pixel;
    internal Texture2D OwnerPortrait=>lilifa;
    internal Texture2D UmpirePortrait=>umpire;
    private readonly JapaneseTextRenderer text;
    private readonly UiCatalog ui;
    private static readonly Color Ink = new(27, 34, 59), Paper = new(255, 248, 227);

    public StoryPanel(GraphicsDevice graphics, Texture2D pixel, JapaneseTextRenderer text, UiCatalog ui)
    {
        this.pixel = pixel; this.text = text; this.ui = ui;
        var directory = Path.Combine(AppContext.BaseDirectory, "Assets", "Story");
        backgrounds=new[]{"rooftop-morning-v001.png","rooftop-noon-v001.png","rooftop-dialogue-v001.png","rooftop-night-v001.png"}.Select(file=>Texture2D.FromFile(graphics,Path.Combine(directory,file))).ToArray();
        scoutingRoom=Texture2D.FromFile(graphics,Path.Combine(directory,"scouting-room-phases-v001.png"));
        scoutingLilifa=Portrait(graphics,Path.Combine(directory,"lilifa-scouting-v001.png"));
        lilifa = Portrait(graphics, Path.Combine(directory, "lilifa-cheer-v001.png"));
        umpire = Portrait(graphics, Path.Combine(directory, "umpire-playball-v001.png"));
        circle = new Texture2D(graphics, 36, 36);
        var round = new Color[36 * 36];
        for (var y = 0; y < 36; y++) for (var x = 0; x < 36; x++)
        {
            var distance = Vector2.Distance(new(x + .5f, y + .5f), new(18, 18));
            round[y * 36 + x] = Color.White * Math.Clamp(18.5f - distance, 0, 1);
        }
        circle.SetData(round);
        tail = new Texture2D(graphics, 32, 32);
        var triangle = new Color[32 * 32];
        for (var y = 0; y < 32; y++) for (var x = 0; x < 32; x++)
            triangle[y * 32 + x] = x >= Math.Abs(y - 15.5f) * 1.8f ? Color.White : Color.Transparent;
        tail.SetData(triangle);
    }

    public void Draw(SpriteBatch batch, MatchIntro intro) { raining=false;DrawContent(batch,
        intro.Step == IntroStep.Lilifa ? lilifa : umpire,
        intro.Step == IntroStep.Lilifa ? "introLilifaName" : "introUmpireName",
        intro.Step == IntroStep.Lilifa ? "introCheer" : "introPlayBall", "introNext", intro.Age / MatchIntro.Duration); }

    private bool raining;
    private string scoutingLineKey="";
    private string[] scoutingLines=[];
    public void DrawMatch(SpriteBatch batch, Match match, bool paused, bool television, float broadcastSeconds, bool returning = false, bool playPending = false,bool irregular=false)
    {
        raining=match.Rain is not null||match.Fixture.Rainout;
        var line = television ? broadcastSeconds >= HomeRunFlight.LandingTime ? "storyHomer" : "storyFly"
            : match.Finished ? "storyFinished" : paused ? "storyPaused" : match.LastPlay switch
            {
                "FOUL FLY" => "storyFoul", "OUT" => "storyOut", "SINGLE" => "storySingle", "DOUBLE" => "storyDouble",
                "HOME RUN" => "storyHomer", "STEAL" => "storySteal", "CAUGHT STEALING" => "storyCaught", _ => "introCheer"
            };
        if (!match.Finished && !paused && match.LastBattingHome != match.Fixture.MoonAtHome)
            line = (match.LastPlay is "OUT" or "CAUGHT STEALING") ? "storyDefenseOut" : match.LastPlay == "PLAY BALL" ? "introCheer" : "storyOpponentHit";
        if(playPending && !paused && !television) line = "storyWatching";
        if(match.LastPlay=="PITCHING CHANGE"&&!paused)line="storyPitchChange";
        if(MatchDaylight.QuietExtra(match.Fixture,match.Inning))line="storyQuietExtra";
        if(irregular&&!paused)line="storyIrregular";
        if(match.LastPlay=="FOUL FLY"&&!playPending&&!paused)line="storyFoul";
        if(match.Fixture.Rainout)line="storyRainout";
        if(match.Rain is {} rain)line=rain.Seconds<4?"rainStopping":rain.Seconds<8?RainRules.Message(rain):"rainCovering";
        var hint = returning ? "returningHint" : television ? "tvControls" : match.Finished ? "finished" : paused ? "paused" : "controls";
        if(ScoutingStory.UsesRoom(match)){
            raining=false;
            DrawContent(batch,scoutingLilifa,"introLilifaName",ScoutingStory.Line(match,paused,television,playPending),hint,
                television?broadcastSeconds/HomeRunFlight.Duration:null,"scoutBadge",scouting:true);
            return;
        }
        var declaring=match.Rain is {Seconds:>=4 and <8};
        DrawContent(batch, declaring?umpire:lilifa, declaring?"introUmpireName":"introLilifaName", line, hint,
            television ? broadcastSeconds / HomeRunFlight.Duration : null,
            match.FavorRookie && !television ? "rookie" : null);
    }

    private void DrawContent(SpriteBatch batch, Texture2D character, string nameKey, string lineKey, string hintKey, float? progress, string? badge = null,bool scouting=false)
    {
        var panel = GameLayout.StoryArea;
        var background=scouting?scoutingRoom:backgrounds[DayPhase];
        var region=scouting?ScoutingStory.Tile(background.Width,background.Height,DayPhase):new Rectangle(0,0,background.Width,background.Height);
        var sourceWidth = region.Width;
        var sourceHeight = Math.Max(1, (int)(sourceWidth * panel.Height / (float)panel.Width));
        if (sourceHeight > region.Height)
        { sourceHeight = region.Height; sourceWidth = (int)(sourceHeight * panel.Width / (float)panel.Height); }
        batch.Draw(background, panel, new Rectangle(region.X+(region.Width-sourceWidth)/2,region.Y+(region.Height-sourceHeight)/2,sourceWidth,sourceHeight), raining?new Color(112,130,153):Color.White);
        batch.Draw(pixel, panel, DuskPalette.StoryShade * .09f);
        var scale = Math.Min(330f / character.Width, (scouting?170f:panel.Height-8f) / character.Height);
        var w = (int)(character.Width * scale); var h = (int)(character.Height * scale);
        batch.Draw(character, new Rectangle(18 + (330 - w) / 2, panel.Bottom - h, w, h), Color.White);
        var bubble = new Rectangle(scouting?620:355, panel.Y + 38, scouting?324:570, panel.Height - 86);
        Rounded(batch, bubble, 16, Ink);
        Rounded(batch, new(bubble.X + 3, bubble.Y + 3, bubble.Width - 6, bubble.Height - 6), 14, Paper);
        batch.Draw(tail, new Rectangle(bubble.X-26, bubble.Y + 32, 32, 32), Ink);
        batch.Draw(tail, new Rectangle(bubble.X-21, bubble.Y + 36, 27, 24), Paper);
        Rounded(batch, new(bubble.X+11, panel.Y + 12, 310, 30), 8, Ink);
        text.Draw(ui[nameKey], new(bubble.X+25, panel.Y + 15, 285, 24), new(255, 223, 150), 15);
        if(scouting){
            // The font rasterizer creates one-line textures; lay out scouting lines separately.
            if(scoutingLineKey!=lineKey){
                scoutingLines=ui[lineKey].Split('\n');scoutingLineKey=lineKey;
            }
            for(var i=0;i<scoutingLines.Length;i++)text.Draw(scoutingLines[i],new(bubble.X+29,bubble.Y+24+i*24,bubble.Width-60,24),Ink,18);
        }else text.Draw(ui[lineKey],new(bubble.X+29,bubble.Y+24,bubble.Width-60,bubble.Height-35),Ink,lineKey=="introPlayBall"?28:21);
        batch.Draw(pixel, new Rectangle(351, panel.Bottom - 31, 574, 25), Ink * .85f);
        text.Draw(ui[hintKey], new(361, panel.Bottom - 28, 554, 22), Paper, 12);
        if (badge is not null)
        {
            batch.Draw(pixel, new Rectangle(16, panel.Y + 8, 275, 24), Ink * .85f);
            text.Draw(ui[badge], new(24, panel.Y + 10, 255, 21), new(255, 223, 150), 13);
        }
        if (progress.HasValue)
            batch.Draw(pixel, new Rectangle(0, panel.Bottom - 3, (int)(panel.Width * Math.Clamp(progress.Value, 0, 1)), 3), new Color(236, 204, 151));
    }
    private void Rounded(SpriteBatch batch, Rectangle box, int radius, Color color)
    {
        batch.Draw(pixel, new Rectangle(box.X + radius, box.Y, box.Width - radius * 2, box.Height), color);
        batch.Draw(pixel, new Rectangle(box.X, box.Y + radius, box.Width, box.Height - radius * 2), color);
        var source = new Rectangle(0, 0, 36, 36);
        ReadOnlySpan<Point> corners = stackalloc Point[] { new(box.X, box.Y), new(box.Right - radius * 2, box.Y), new(box.X, box.Bottom - radius * 2), new(box.Right - radius * 2, box.Bottom - radius * 2) };
        foreach (var p in corners)
            batch.Draw(circle, new Rectangle(p.X, p.Y, radius * 2, radius * 2), source, color);
    }
    private static Texture2D Portrait(GraphicsDevice graphics, string path)
    {
        using var stream = File.OpenRead(path);
        return Texture2D.FromStream(graphics, stream, data =>
        {
            for (var i = 0; i < data.Length; i += 4)
            {
                var alpha = data[i + 3];
                data[i] = (byte)(data[i] * alpha / 255); data[i + 1] = (byte)(data[i + 1] * alpha / 255); data[i + 2] = (byte)(data[i + 2] * alpha / 255);
            }
        });
    }
    public void Dispose() { foreach(var background in backgrounds)background.Dispose(); lilifa.Dispose(); umpire.Dispose(); scoutingRoom.Dispose(); scoutingLilifa.Dispose(); circle.Dispose(); tail.Dispose(); }
}
