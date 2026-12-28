using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace StrayStrayBaseball;

public sealed class BaseballGame : Game
{
    private readonly GraphicsDeviceManager graphics;
    private SpriteBatch batch = null!;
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

    public BaseballGame(bool smokeTest = false)
    {
        this.smokeTest = smokeTest;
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
        batch.Begin(samplerState: SamplerState.PointClamp);
        if (!playing)
        {
            batch.Draw(title, new Rectangle(0, 0, 960, 540), Color.White);
            Box(230, 475, 500, 42, ink * .9f);
            Text("ENTER - WATCH THE GAME", 282, 489, cream, 2);
        }
        else DrawMatch();
        batch.End();
        GraphicsDevice.SetRenderTarget(null);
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
        Text("STRAY STRAY BASEBALL", 38, 32, cream, 2);
        Text($"AWAY {match.AwayScore}  HOME {match.HomeScore}  INN {match.Inning} {(match.Bottom ? "BOT" : "TOP")}  OUT {match.Outs}", 38, 60, cream, 2);
        Text(match.LastPlay, 30, 105, cream, 3);
        Box(20, 465, 920, 60, ink);
        Text("SPACE PAUSE   TAB SPEED   R ROOKIE   ESC TITLE", 36, 478, cream, 2);
        Text(match.Finished ? "FINISHED - ENTER NEW GAME" : paused ? "PAUSED" : "AUTO PLAY", 36, 503, Color.MediumAquamarine, 2);
        if (match.FavorRookie) Text("ROOKIE REQUEST ON", 610, 503, Color.Goldenrod, 2);
    }

    private void Box(int x, int y, int w, int h, Color color) => batch.Draw(pixel, new Rectangle(x, y, w, h), color);
    private void Line(Vector2 a, Vector2 b, Color color, int width) =>
        batch.Draw(pixel, a, null, color, MathF.Atan2(b.Y - a.Y, b.X - a.X), Vector2.Zero, new Vector2(Vector2.Distance(a, b), width), SpriteEffects.None, 0);

    private void Text(string text, int x, int y, Color color, int scale)
    {
        foreach (var ch in text)
        {
            var index = Glyphs.IndexOf(ch);
            if (index >= 0)
            {
                var rows = Font[index].Split('/');
                for (var row = 0; row < 5; row++)
                    for (var col = 0; col < 3; col++)
                        if (rows[row][col] == '1') Box(x + col * scale, y + row * scale, scale, scale, color);
            }
            x += 4 * scale;
        }
    }

    private const string Glyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-";
    private static readonly string[] Font =
    [
        "010/101/111/101/101", "110/101/110/101/110", "011/100/100/100/011", "110/101/101/101/110",
        "111/100/110/100/111", "111/100/110/100/100", "011/100/101/101/011", "101/101/111/101/101",
        "111/010/010/010/111", "001/001/001/101/010", "101/101/110/101/101", "100/100/100/100/111",
        "101/111/111/101/101", "101/111/111/111/101", "010/101/101/101/010", "110/101/110/100/100",
        "010/101/101/111/011", "110/101/110/101/101", "011/100/010/001/110", "111/010/010/010/010",
        "101/101/101/101/111", "101/101/101/101/010", "101/101/111/111/101", "101/101/010/101/101",
        "101/101/010/010/010", "111/001/010/100/111", "111/101/101/101/111", "010/110/010/010/111",
        "110/001/010/100/111", "110/001/010/001/110", "101/101/111/001/001", "111/100/110/001/110",
        "011/100/111/101/111", "111/001/010/010/010", "111/101/111/101/111", "111/101/111/001/110",
        "000/000/111/000/000"
    ];

    protected override void UnloadContent()
    {
        canvas.Dispose(); title.Dispose(); pixel.Dispose(); batch.Dispose();
        base.UnloadContent();
    }
}
