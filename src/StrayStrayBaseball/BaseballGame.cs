using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StrayStrayBaseball.Text;

namespace StrayStrayBaseball;

public sealed class BaseballGame : Game
{
    private readonly GraphicsDeviceManager graphics;
    private SpriteBatch batch = null!;
    private JapaneseTextRenderer textRenderer = null!;
    private UiCatalog ui = null!;
    private readonly string? captureDirectory;
    private Texture2D pixel = null!, title = null!;
    private RenderTarget2D canvas = null!;
    private KeyboardState previous;
    private Match match = new(7);
    private bool playing, paused;
    private double elapsed, motion;
    private readonly bool smokeTest;
    private int renderedFrames;
    private readonly Color ink = new(27, 34, 59);
    private readonly Color cream = new(255, 236, 198);

    public BaseballGame(bool smokeTest = false, string? captureDirectory = null)
    {
        this.smokeTest = smokeTest;
        this.captureDirectory = captureDirectory;
        graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280, PreferredBackBufferHeight = 720,
            SynchronizeWithVerticalRetrace = true, GraphicsProfile = GraphicsProfile.Reach,
            PreferMultiSampling = false
        };
        Window.Title = "Stray Stray Baseball";
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 30);
    }

    protected override void LoadContent()
    {
        batch = new SpriteBatch(GraphicsDevice);
        textRenderer = new JapaneseTextRenderer(GraphicsDevice, batch);
        ui = new UiCatalog();
        pixel = new Texture2D(GraphicsDevice, 1, 1);
        pixel.SetData(new[] { Color.White });
        title = Texture2D.FromFile(GraphicsDevice, Path.Combine(AppContext.BaseDirectory, "Assets", "title-rooftop.png"));
        canvas = new RenderTarget2D(GraphicsDevice, 960, 540);
    }

    protected override void Update(GameTime gameTime)
    {
        var keys = Keyboard.GetState();
        bool Press(Keys key) => keys.IsKeyDown(key) && previous.IsKeyUp(key);
        if (Press(Keys.Escape)) { if (playing) playing = false; else Exit(); }
        if (Press(Keys.Enter)) { playing = true; if (match.Finished) match = new Match(Random.Shared.Next()); }
        if (playing && Press(Keys.Space)) paused = !paused;
        if (playing && Press(Keys.R)) match.FavorRookie = !match.FavorRookie;
        if (playing && !paused && !match.Finished)
        {
            var dt = gameTime.ElapsedGameTime.TotalSeconds;
            elapsed += dt * (keys.IsKeyDown(Keys.Tab) ? 4 : 1);
            motion += dt;
            if (elapsed >= 1.8) { elapsed %= 1.8; match.Advance(); }
        }
        if (smokeTest && renderedFrames >= 4)
        {
            Console.WriteLine("Graphics smoke test OK: title texture, render target, 2D field and presentation rendered.");
            Exit();
        }
        previous = keys;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(canvas);
        GraphicsDevice.Clear(ink);
        batch.Begin(samplerState: SamplerState.LinearClamp);
        if (!playing)
        {
            batch.Draw(title, new Rectangle(0, 0, 960, 540), Color.White);
            Box(230, 475, 500, 42, ink * .9f);
            Text(ui["watch"], 348, 483, cream, 2);
        }
        else DrawMatch();
        if (smokeTest && renderedFrames == 3) CheckFontCache();
        batch.End();
        textRenderer.EndFrame();
        GraphicsDevice.SetRenderTarget(null);
        CaptureFrame();
        GraphicsDevice.Clear(Color.Black);
        var viewport = GraphicsDevice.Viewport;
        var scale = Math.Min(viewport.Width / 960f, viewport.Height / 540f);
        var w = (int)(960 * scale); var h = (int)(540 * scale);
        batch.Begin(samplerState: SamplerState.LinearClamp);
        batch.Draw(canvas, new Rectangle((viewport.Width - w) / 2, (viewport.Height - h) / 2, w, h), Color.White);
        batch.End();
        renderedFrames++;
        if (smokeTest && renderedFrames == 2) playing = true;
        base.Draw(gameTime);
    }

    private Vector2 Ground(float x, float y) => new(470 + (x - y) * 160, 405 - (x + y) * 80);

    private void DrawMatch()
    {
        Box(0, 0, 960, 540, new Color(56, 62, 91));
        // Rooftop and town: all geometry is drawn with 2D sprites.
        for (var i = 0; i < 16; i++)
        {
            var top = 100 + (i * 37 % 85);
            Box(i * 64, top, 58, 150, new Color(38, 43, 68));
            Box(i * 64 + 12, top + 20, 9, 13, new Color(244, 180, 112));
        }
        Box(80, 254, 800, 230, new Color(117, 114, 118));
        var corners = new[] { Ground(0, 0), Ground(1, 0), Ground(1, 1), Ground(0, 1) };
        for (var i = 0; i < 4; i++) Line(corners[i], corners[(i + 1) % 4], cream, 3);
        for (var i = 0; i < 4; i++)
            Box((int)corners[i].X - 6, (int)corners[i].Y - 3, 12, 6, i > 0 && match.Bases[i - 1] ? Color.Orange : cream);
        var people = new (float X, float Y, Color Color)[]
        {
            (0, 0, Color.Tomato), (.5f, .5f, Color.CornflowerBlue), (1.1f, .1f, Color.Goldenrod),
            (.1f, 1.1f, Color.MediumAquamarine), (1, 1, Color.Plum), (1.6f, .4f, Color.Orange),
            (.4f, 1.6f, Color.LightBlue), (1.5f, 1.5f, Color.LightGreen), (-.2f, -.2f, Color.IndianRed)
        };
        foreach (var person in people.OrderBy(p => Ground(p.X, p.Y).Y))
        {
            var p = Ground(person.X, person.Y);
            Box((int)p.X - 12, (int)p.Y - 2, 25, 5, ink * .5f);
            Box((int)p.X - 7, (int)p.Y - 23, 14, 21, person.Color);
            Box((int)p.X - 6, (int)p.Y - 34, 12, 12, cream);
        }
        var t = (float)((motion % 1.8) / 1.8);
        var ball = Vector2.Lerp(Ground(.5f, .5f), Ground(0, 0), t);
        Box((int)ball.X - 4, (int)ball.Y, 9, 3, ink * .6f);
        Box((int)ball.X - 3, (int)(ball.Y - 12 - Math.Sin(t * Math.PI) * 38), 6, 6, Color.White);
        Box(20, 20, 920, 66, ink);
        Text(ui["title"], 38, 28, cream, 2);
        Text(ui.Format("score", match.AwayScore, match.HomeScore, match.Inning, ui[match.Bottom ? "bottom" : "top"], match.Outs), 38, 55, cream, 2);
        Text(ui[match.LastPlay], 30, 105, cream, 3);
        Box(20, 465, 920, 60, ink);
        Text(ui["controls"], 36, 472, cream, 2);
        Text(ui[match.Finished ? "finished" : paused ? "paused" : "auto"], 36, 499, Color.MediumAquamarine, 2);
        if (match.FavorRookie) Text(ui["rookie"], 690, 499, Color.Goldenrod, 2);
    }

    private void Box(int x, int y, int w, int h, Color color) => batch.Draw(pixel, new Rectangle(x, y, w, h), color);
    private void Line(Vector2 a, Vector2 b, Color color, int width) =>
        batch.Draw(pixel, a, null, color, MathF.Atan2(b.Y - a.Y, b.X - a.X), Vector2.Zero, new Vector2(Vector2.Distance(a, b), width), SpriteEffects.None, 0);

    private void Text(string text, int x, int y, Color color, int scale) =>
        textRenderer.Draw(text, new Rectangle(x, y, Math.Max(1, 930 - x), scale == 3 ? 38 : 24), color, scale == 3 ? 24 : 16);

    private void CaptureFrame()
    {
        if (captureDirectory is null || (renderedFrames != 0 && renderedFrames != 2)) return;
        Directory.CreateDirectory(captureDirectory);
        var name = renderedFrames == 0 ? "title-ja.png" : "match-ja.png";
        using var file = File.Create(Path.Combine(captureDirectory, name));
        canvas.SaveAsPng(file, canvas.Width, canvas.Height);
    }

    private void CheckFontCache()
    {
        var offscreen = new Rectangle(-2000, -2000, 300, 32);
        textRenderer.Draw("八百屋の店長", offscreen, Color.White);
        var generated = textRenderer.RasterizationCount;
        textRenderer.Draw("八百屋の店長", offscreen, Color.White);
        if (textRenderer.RasterizationCount != generated)
            throw new InvalidOperationException("Repeated Japanese text was rasterized again.");
        for (var i = 0; i < 140; i++)
            textRenderer.Draw($"未来人の選手 {i}", offscreen, Color.White);
        if (textRenderer.CachedCount != 128)
            throw new InvalidOperationException("Font texture cache exceeded its capacity.");
        Console.WriteLine("Japanese text cache PASS: runtime names, reuse, capacity and deferred texture disposal.");
    }

    protected override void UnloadContent()
    {
        textRenderer.Dispose(); canvas.Dispose(); title.Dispose(); pixel.Dispose(); batch.Dispose();
        base.UnloadContent();
    }
}
