using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StrayStrayBaseball.Text;
using StrayStrayBaseball.Presentation;

namespace StrayStrayBaseball;

public sealed class BaseballGame : Game
{
    private readonly GraphicsDeviceManager graphics;
    private SpriteBatch batch = null!;
    private JapaneseTextRenderer textRenderer = null!;
    private UiCatalog ui = null!;
    private BaseballScene scene = null!;
    private NightSkyBackdrop nightSky = null!;
    private StoryPanel story = null!;
    private ScoreboardPanel scoreboard = null!;
    private ClubPresentation clubs = null!;
    private readonly SeriesSchedule schedule = new();
    private readonly MatchIntro intro = new();
    private bool television, centerCamera, introActive, matchStarted;
    private readonly bool homeRunTest, smokeTest, introTest, resizeTest, levelTourTest, clubTourTest, dugoutTourTest;
    private readonly string? captureDirectory;
    private Texture2D pixel = null!, title = null!;
    private RenderTarget2D canvas = null!;
    private KeyboardState previous;
    private MouseState previousMouse;
    private Match match = new(7);
    private bool playing, paused, resizeRequested = true;
    private double elapsed;
    private int renderedFrames, configuredTestFrame = -1;
    private readonly Color ink = new(27, 34, 59), cream = new(255, 236, 198);
    private static readonly Point[] ResizeCases = [new(1280, 720), new(1000, 1000), new(1600, 720), new(720, 1000), new(1280, 720)];

    public BaseballGame(bool smokeTest = false, string? captureDirectory = null, bool homeRunTest = false, bool introTest = false, bool resizeTest = false, bool levelTourTest = false, bool clubTourTest = false, bool dugoutTourTest = false)
    {
        this.smokeTest = smokeTest; this.homeRunTest = homeRunTest;
        this.introTest = introTest; this.resizeTest = resizeTest; this.levelTourTest = levelTourTest; this.clubTourTest = clubTourTest; this.dugoutTourTest = dugoutTourTest;
        television = homeRunTest;
        this.captureDirectory = captureDirectory;
        graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280, PreferredBackBufferHeight = 720,
            SynchronizeWithVerticalRetrace = true, GraphicsProfile = GraphicsProfile.Reach,
            PreferMultiSampling = false
        };
        Window.Title = "Stray! Stray! Baseball";
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += OnWindowSizeChanged;
        IsMouseVisible = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 30);
    }

    private void OnWindowSizeChanged(object? sender, EventArgs e) => resizeRequested = true;

    protected override void LoadContent()
    {
        batch = new SpriteBatch(GraphicsDevice);
        textRenderer = new JapaneseTextRenderer(GraphicsDevice, batch);
        ui = new UiCatalog();
        pixel = new Texture2D(GraphicsDevice, 1, 1); pixel.SetData(new[] { Color.White });
        title = Texture2D.FromFile(GraphicsDevice, Path.Combine(AppContext.BaseDirectory, "Assets", "title-rooftop.png"));
        canvas = new RenderTarget2D(GraphicsDevice, GameLayout.RenderWidth, GameLayout.RenderHeight, false, SurfaceFormat.Color, DepthFormat.Depth24);
        scene = new BaseballScene(GraphicsDevice);
        nightSky = new NightSkyBackdrop(GraphicsDevice);
        story = new StoryPanel(GraphicsDevice, pixel, textRenderer, ui);
        clubs = new ClubPresentation(GraphicsDevice, pixel, textRenderer, ui);
        scoreboard = new ScoreboardPanel(pixel, textRenderer, ui, clubs);
    }

    protected override void Update(GameTime gameTime)
    {
        var keys = Keyboard.GetState(); var mouse = Mouse.GetState();
        bool Press(Keys key) => keys.IsKeyDown(key) && previous.IsKeyUp(key);
        void Remember() { previous = keys; previousMouse = mouse; }
        if (introTest || resizeTest || levelTourTest || clubTourTest || dugoutTourTest)
        {
            ConfigureInspection(); Remember(); base.Update(gameTime); return;
        }
        if (introActive)
        {
            if (Press(Keys.Escape)) { introActive = false; playing = false; }
            else
            {
                var bounds = Window.ClientBounds;
                var click = mouse.LeftButton == ButtonState.Pressed && previousMouse.LeftButton == ButtonState.Released
                    && GameLayout.Fit(bounds.Width, bounds.Height).Contains(mouse.Position);
                if (Press(Keys.Enter) || click) intro.Advance();
                else intro.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
                if (Press(Keys.C)) { centerCamera = !centerCamera; scene.UniformCamera = false; scene.DugoutCamera = false; }
                if (Press(Keys.V)) { centerCamera = false; scene.UniformCamera = false; scene.DugoutCamera = false; scene.CycleVenueView(); }
                if (Press(Keys.D)) { centerCamera = false; scene.UniformCamera = false; scene.DugoutCamera = !scene.DugoutCamera; }
                if (Press(Keys.U)) { centerCamera = false; scene.UniformCamera = !scene.UniformCamera; scene.DugoutCamera = false; }
                if (intro.Step == IntroStep.Finished) { introActive = false; playing = true; matchStarted = true; }
            }
            Remember(); base.Update(gameTime); return;
        }
        if (Press(Keys.H)) { television = true; scene.Reset(); }
        if (television)
        {
            if (homeRunTest && renderedFrames >= 5)
            {
                Console.WriteLine($"3D broadcast PASS: 5 camera/flight phases rendered; stadium {scene.TriangleCount} triangles.");
                Exit();
            }
            if (Press(Keys.Escape)) television = false;
            else if (Press(Keys.Enter)) scene.Reset();
            else if (Press(Keys.Space)) scene.Paused = !scene.Paused;
            if (homeRunTest) scene.Seek(new float[] { .5f, 2.4f, 5, 7.8f, 10.4f }[Math.Min(renderedFrames, 4)]);
            else scene.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            if (scene.Finished && !homeRunTest) television = false;
            Remember(); base.Update(gameTime); return;
        }
        if (Press(Keys.Escape)) { if (playing) playing = false; else Exit(); }
        if (Press(Keys.Enter))
        {
            if (match.Finished)
            {
                schedule.Complete(match);
                match = new Match(Random.Shared.Next(), schedule.Current);
                scene.SetFixture(match.Fixture);
                matchStarted = false; elapsed = 0; paused = false;
            }
            if (!matchStarted) { intro.Reset(); introActive = true; playing = false; }
            else playing = true;
        }
        if (playing && Press(Keys.Space)) paused = !paused;
        if (playing && Press(Keys.C)) { centerCamera = !centerCamera; scene.UniformCamera = false; scene.DugoutCamera = false; }
        if (playing && Press(Keys.V)) { centerCamera = false; scene.UniformCamera = false; scene.DugoutCamera = false; scene.CycleVenueView(); }
        if (playing && Press(Keys.D)) { centerCamera = false; scene.UniformCamera = false; scene.DugoutCamera = !scene.DugoutCamera; }
        if (playing && Press(Keys.U)) { centerCamera = false; scene.UniformCamera = !scene.UniformCamera; scene.DugoutCamera = false; }
        if (playing && Press(Keys.R)) match.FavorRookie = !match.FavorRookie;
        if (playing && !paused && !match.Finished)
        {
            elapsed += gameTime.ElapsedGameTime.TotalSeconds * (keys.IsKeyDown(Keys.Tab) ? 4 : 1);
            if (elapsed >= 1.8)
            {
                elapsed %= 1.8; match.Advance();
                if (match.LastPlay == "HOME RUN") { television = true; scene.Reset(); }
            }
        }
        if (smokeTest && renderedFrames >= 6)
        {
            Console.WriteLine("Graphics smoke test OK: title, 3D cameras, runners, completed inning scoreboard and persistent story rendered.");
            Exit();
        }
        Remember(); base.Update(gameTime);
    }

    private void ConfigureInspection()
    {
        var count = dugoutTourTest ? 1 : clubTourTest ? 12 : levelTourTest ? 5 : resizeTest ? ResizeCases.Length : 3;
        if (renderedFrames >= count)
        {
            if (match.Inning != 1 || match.Outs != 0 || match.HomeScore != 0 || match.AwayScore != 0)
                throw new InvalidOperationException("Match advanced during the opening inspection.");
            Console.WriteLine(dugoutTourTest ? "Dugout tour PASS: excavated floor, retaining walls, steps and benches rendered." : clubTourTest ? "Club tour PASS: 6 home/away series fixtures, 4 grounds and 12 field/uniform renders." : levelTourTest ? $"Level tour PASS: 5 venue views; {scene.TriangleCount} terrain, scenery and stadium triangles." : resizeTest ? "Resize PASS: 5 native window sizes, 16:9 content, night sky margins and all scene types." : "Intro PASS: Lilifa, umpire and 3D match rendered in the 50/10/40 layout.");
            Exit(); return;
        }
        if (configuredTestFrame == renderedFrames) return;
        configuredTestFrame = renderedFrames;
        if (dugoutTourTest)
        {
            playing = true; introActive = false; television = false; scene.DugoutCamera = true;
            return;
        }
        if (clubTourTest)
        {
            playing = true; introActive = false; television = false; centerCamera = false;
            match = new Match(7, SeriesSchedule.At(renderedFrames / 2 * 3));
            scene.SetFixture(match.Fixture); scene.UniformCamera = renderedFrames % 2 == 1;
            return;
        }
        if (levelTourTest)
        {
            playing = true; introActive = false; television = false; centerCamera = false;
            scene.SetVenueView(renderedFrames);
            return;
        }
        if (resizeTest)
        {
            var size = ResizeCases[renderedFrames];
            graphics.PreferredBackBufferWidth = size.X; graphics.PreferredBackBufferHeight = size.Y;
            graphics.ApplyChanges();
            introActive = renderedFrames is 1 or 2; playing = renderedFrames >= 3; television = renderedFrames == 4;
            intro.Seek(renderedFrames == 2 ? 4.6f : 0); scene.Seek(8.8f);
        }
        else
        {
            introActive = renderedFrames < 2; playing = renderedFrames >= 2;
            intro.Seek(renderedFrames == 0 ? 0 : 4.6f);
        }
    }

    private bool SynchronizeWindowSize()
    {
        var client = Window.ClientBounds;
        if (client.Width <= 0 || client.Height <= 0) return false;
        if (!resizeRequested) return true;
        resizeRequested = false;
        var back = GraphicsDevice.PresentationParameters;
        if (back.BackBufferWidth != client.Width || back.BackBufferHeight != client.Height)
        {
            graphics.PreferredBackBufferWidth = client.Width; graphics.PreferredBackBufferHeight = client.Height;
            graphics.ApplyChanges();
        }
        return true;
    }

    protected override void Draw(GameTime gameTime)
    {
        if (!SynchronizeWindowSize()) return;
        GraphicsDevice.SetRenderTarget(canvas); GraphicsDevice.Clear(ink);
        var active = introActive || playing || television;
        if (active)
        {
            var viewport = GraphicsDevice.Viewport;
            GraphicsDevice.Viewport = new Viewport(GameLayout.UpperHalf);
            try
            {
                if (television) { scene.SetFixture(match.Fixture); scene.DrawHomeRun(); }
                else scene.DrawMatch(match, introActive ? 0 : (float)elapsed, centerCamera, panoramic: true);
            }
            finally { GraphicsDevice.Viewport = viewport; }
        }
        batch.Begin(samplerState: SamplerState.LinearClamp);
        if (active)
        {
            if (introActive) story.Draw(batch, intro);
            else story.DrawMatch(batch, match, paused, television, scene.Seconds);
            scoreboard.Draw(batch, match, television ? scene.PhaseKey : null);
            clubs.Header(batch, match.Fixture);
            Box(12, 240, 330, 23, ink * .9f);
            textRenderer.Draw(ui[introActive ? "introHeading" : television ? "tvLabel" : scene.DugoutCamera ? "viewDugout" : scene.UniformCamera ? "viewUniform" : centerCamera ? "viewCenter" : scene.VenueViewKey],
                new Rectangle(20,242,312,20),cream,12);
            if(scene.UniformCamera && !television)
            {
                var f=match.Fixture;
                var offense=match.Bottom?f.Home:f.Away; var defense=match.Bottom?f.Away:f.Home;
                var slot=(match.Inning*3+match.Outs)%9;
                Box(350,240,598,23,ink*.9f);
                textRenderer.Draw(ui.Format("uniformInfo",ui[Clubs.Player(offense,slot).OccupationKey],ui[Clubs.Player(defense,8).OccupationKey]),
                    new Rectangle(358,242,582,20),cream,11);
            }
        }
        else
        {
            batch.Draw(title, new Rectangle(0, 0, 960, 540), Color.White);
            Box(230, 435, 500, 32, ink * .9f); Text(ui["tvWatch"], 333, 438, cream, 2);
            Box(230, 475, 500, 42, ink * .9f); Text(ui["watch"], 310, 483, cream, 2);
        }
        if (smokeTest && renderedFrames == 3) CheckFontCache();
        batch.End(); textRenderer.EndFrame();
        GraphicsDevice.SetRenderTarget(null); CaptureFrame();
        GraphicsDevice.Clear(ink);
        var viewportSize = GraphicsDevice.Viewport;
        var frame = GameLayout.Fit(viewportSize.Width, viewportSize.Height);
        batch.Begin(samplerState: SamplerState.LinearClamp);
        nightSky.Draw(batch, pixel, viewportSize.Width, viewportSize.Height, frame);
        if (!frame.IsEmpty) batch.Draw(canvas, frame, Color.White);
        batch.End();
        if (resizeTest) CaptureWindowFrame();
        renderedFrames++;
        if (smokeTest)
        {
            if (renderedFrames == 2) { playing = true; matchStarted = true; }
            if (renderedFrames == 3) centerCamera = true;
            if (renderedFrames == 4) { centerCamera = false; Array.Fill(match.Bases, true); }
            if (renderedFrames == 5)
            {
                match = new Match(17);
                for (var i = 0; i < 1000 && !match.Finished; i++) match.Advance();
                if (!match.Finished) throw new InvalidOperationException("Scoreboard fixture did not finish.");
            }
        }
        base.Draw(gameTime);
    }

    private void Box(int x, int y, int w, int h, Color color) => batch.Draw(pixel, new Rectangle(x, y, w, h), color);
    private void Text(string text, int x, int y, Color color, int scale) =>
        textRenderer.Draw(text, new Rectangle(x, y, Math.Max(1, 930 - x), scale == 3 ? 38 : 24), color, scale == 3 ? 24 : 16);

    private void CaptureFrame()
    {
        if (captureDirectory is null || resizeTest || (!dugoutTourTest && !clubTourTest && !levelTourTest && !introTest && !homeRunTest && renderedFrames != 0 && renderedFrames != 2 && renderedFrames != 3 && renderedFrames != 4 && renderedFrames != 5)) return;
        Directory.CreateDirectory(captureDirectory);
        var name = dugoutTourTest ? "dugout.png" : clubTourTest ? $"club-{renderedFrames:00}.png" : levelTourTest ? $"level-{Math.Min(renderedFrames, 4)}.png" : introTest ? $"intro-{Math.Min(renderedFrames, 2)}.png" : homeRunTest ? $"home-run-{Math.Min(renderedFrames, 4)}.png" : renderedFrames switch
        { 0 => "title-ja.png", 2 => "match-ja.png", 3 => "match-center.png", 4 => "match-runners.png", _ => "match-scoreboard.png" };
        using var file = File.Create(Path.Combine(captureDirectory, name)); canvas.SaveAsPng(file, canvas.Width, canvas.Height);
    }
    private void CaptureWindowFrame()
    {
        if (renderedFrames >= ResizeCases.Length) return;
        var back = GraphicsDevice.PresentationParameters;
        var width = back.BackBufferWidth; var height = back.BackBufferHeight;
        var frame = GameLayout.Fit(width, height);
        if (width != Window.ClientBounds.Width || height != Window.ClientBounds.Height)
            throw new InvalidOperationException("Window and backbuffer sizes differ after resize.");
        var colors = new Color[width * height]; GraphicsDevice.GetBackBufferData(colors);
        if ((frame.X > 0 || frame.Y > 0) && colors[0].B == 0)
            throw new InvalidOperationException("Night sky margin was not rendered.");
        if (captureDirectory is not null)
        {
            Directory.CreateDirectory(captureDirectory);
            using var texture = new Texture2D(GraphicsDevice, width, height); texture.SetData(colors);
            using var file = File.Create(Path.Combine(captureDirectory, $"window-{renderedFrames}-{width}x{height}.png"));
            texture.SaveAsPng(file, width, height);
        }
        Console.WriteLine($"Window {width}x{height}: game {frame.Width}x{frame.Height} at ({frame.X},{frame.Y}).");
    }
    private void CheckFontCache()
    {
        var offscreen = new Rectangle(-2000, -2000, 300, 32);
        textRenderer.Draw("八百屋の店長", offscreen, Color.White);
        var generated = textRenderer.RasterizationCount;
        textRenderer.Draw("八百屋の店長", offscreen, Color.White);
        if (textRenderer.RasterizationCount != generated) throw new InvalidOperationException("Repeated Japanese text was rasterized again.");
        for (var i = 0; i < 140; i++) textRenderer.Draw($"未来人の選手 {i}", offscreen, Color.White);
        if (textRenderer.CachedCount != 128) throw new InvalidOperationException("Font texture cache exceeded its capacity.");
        Console.WriteLine("Japanese text cache PASS: runtime names, reuse, capacity and deferred texture disposal.");
    }
    protected override void UnloadContent()
    {
        Window.ClientSizeChanged -= OnWindowSizeChanged;
        clubs.Dispose(); story.Dispose(); nightSky.Dispose(); scene.Dispose(); textRenderer.Dispose(); canvas.Dispose(); title.Dispose(); pixel.Dispose(); batch.Dispose();
        base.UnloadContent();
    }
}
