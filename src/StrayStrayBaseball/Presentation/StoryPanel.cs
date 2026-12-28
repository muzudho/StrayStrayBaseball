using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Text;

namespace StrayStrayBaseball.Presentation;

public sealed class StoryPanel : IDisposable
{
    private readonly Texture2D background, lilifa, umpire, circle, tail, pixel;
    private readonly JapaneseTextRenderer text;
    private readonly UiCatalog ui;
    private static readonly Color Ink = new(27, 34, 59), Paper = new(255, 248, 227);

    public StoryPanel(GraphicsDevice graphics, Texture2D pixel, JapaneseTextRenderer text, UiCatalog ui)
    {
        this.pixel = pixel; this.text = text; this.ui = ui;
        var directory = Path.Combine(AppContext.BaseDirectory, "Assets", "Story");
        background = Texture2D.FromFile(graphics, Path.Combine(directory, "rooftop-dialogue-v001.png"));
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

    public void Draw(SpriteBatch batch, MatchIntro intro)
    {
        var panel = GameLayout.LowerHalf;
        var sourceWidth = background.Width;
        var sourceHeight = Math.Max(1, (int)(sourceWidth * panel.Height / (float)panel.Width));
        if (sourceHeight > background.Height)
        { sourceHeight = background.Height; sourceWidth = (int)(sourceHeight * panel.Width / (float)panel.Height); }
        batch.Draw(background, panel, new Rectangle((background.Width - sourceWidth) / 2, (background.Height - sourceHeight) / 2, sourceWidth, sourceHeight), Color.White);
        batch.Draw(pixel, panel, Ink * .12f);
        var character = intro.Step == IntroStep.Lilifa ? lilifa : umpire;
        var scale = Math.Min(330f / character.Width, 260f / character.Height);
        var w = (int)(character.Width * scale); var h = (int)(character.Height * scale);
        batch.Draw(character, new Rectangle(18 + (330 - w) / 2, 540 - h, w, h), Color.White);
        Rounded(batch, new(355, 327, 570, 142), 18, Ink);
        Rounded(batch, new(358, 330, 564, 136), 16, Paper);
        batch.Draw(tail, new Rectangle(329, 367, 32, 36), Ink);
        batch.Draw(tail, new Rectangle(334, 372, 27, 26), Paper);
        Rounded(batch, new(366, 297, 310, 34), 8, Ink);
        var name = intro.Step == IntroStep.Lilifa ? "introLilifaName" : "introUmpireName";
        var line = intro.Step == IntroStep.Lilifa ? "introCheer" : "introPlayBall";
        text.Draw(ui[name], new(380, 301, 285, 27), new(255, 223, 150), 16);
        text.Draw(ui[line], new(384, 367, 510, 80), Ink, intro.Step == IntroStep.Lilifa ? 22 : 30);
        batch.Draw(pixel, new Rectangle(575, 507, 350, 26), Ink * .8f);
        text.Draw(ui["introNext"], new(585, 510, 330, 22), Paper, 13);
        batch.Draw(pixel, new Rectangle(0, 268, 960, 4), new Color(236, 204, 151));
        batch.Draw(pixel, new Rectangle(0, 537, (int)(960 * intro.Age / MatchIntro.Duration), 3), new Color(236, 204, 151));
    }
    private void Rounded(SpriteBatch batch, Rectangle box, int radius, Color color)
    {
        batch.Draw(pixel, new Rectangle(box.X + radius, box.Y, box.Width - radius * 2, box.Height), color);
        batch.Draw(pixel, new Rectangle(box.X, box.Y + radius, box.Width, box.Height - radius * 2), color);
        var source = new Rectangle(0, 0, 36, 36);
        foreach (var p in new[] { new Point(box.X, box.Y), new(box.Right - radius * 2, box.Y), new(box.X, box.Bottom - radius * 2), new(box.Right - radius * 2, box.Bottom - radius * 2) })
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
    public void Dispose() { background.Dispose(); lilifa.Dispose(); umpire.Dispose(); circle.Dispose(); tail.Dispose(); }
}
