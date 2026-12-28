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
    private readonly MatchIntro intro = new();
    private bool television, centerCamera, introActive, matchStarted;
    private readonly bool homeRunTest, smokeTest, introTest, resizeTest;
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

    public BaseballGame(bool smokeTest = false, string? captureDirectory = null, bool homeRunTest = false, bool introTest = false, bool resizeTest = false)
    {
        this.smokeTest = smokeTest; this.homeRunTest = homeRunTest;
        this.introTest = introTest; this.resizeTest = resizeTest;
        television = homeRunTest;
        this.captureDirectory = captureDirectory;
        graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280, PreferredBackBufferHeight = 720,
            SynchronizeWithVerticalRetrace = true, GraphicsProfile = GraphicsProfile.Reach,
            PreferMultiSampling = false
        };
        Window.Title = "Stray Stray Baseball";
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
    }

    protected override void Update(GameTime gameTime)
    {
        var keys = Keyboard.GetState(); var mouse = Mouse.GetState();
        bool Press(Keys key) => keys.IsKeyDown(key) && previous.IsKeyUp(key);
        void Remember() { previous = keys; previousMouse = mouse; }
        if (introTest || resizeTest)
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
                if (Press(Keys.C)) centerCamera = !centerCamera;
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
            if (match.Finished) { match = new Match(Random.Shared.Next()); matchStarted = false; elapsed = 0; paused = false; }
            if (!matchStarted) { intro.Reset(); introActive = true; playing = false; }
            else playing = true;
        }
        if (playing && Press(Keys.Space)) paused = !paused;
        if (playing && Press(Keys.C)) centerCamera = !centerCamera;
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
        if (smokeTest && renderedFrames >= 5)
        {
            Console.WriteLine("Graphics smoke test OK: title, 3D match in two cameras, occupied bases and Japanese UI rendered.");
            Exit();
        }
        Remember(); base.Update(gameTime);
    }

    private void ConfigureInspection()
    {
        var count = resizeTest ? ResizeCases.Length : 3;
        if (renderedFrames >= count)
        {
            if (match.Inning != 1 || match.Outs != 0 || match.HomeScore != 0 || match.AwayScore != 0)
                throw new InvalidOperationException("Match advanced during the opening inspection.");
            Console.WriteLine(resizeTest ? "Resize PASS: 5 native window sizes, 16:9 content, night sky margins and all scene types." : "Intro PASS: Lilifa, umpire and full-screen 3D match rendered in order.");
            Exit(); return;
        }
        if (configuredTestFrame == renderedFrames) return;
        configuredTestFrame = renderedFrames;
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
        if (introActive)
        {
            var viewport = GraphicsDevice.Viewport;
            GraphicsDevice.Viewport = new Viewport(GameLayout.UpperHalf);
            try { scene.DrawMatch(match, 0, centerCamera, panoramic: true); }
            finally { GraphicsDevice.Viewport = viewport; }
        }
        else if (television) scene.DrawHomeRun();
        else if (playing) scene.DrawMatch(match, (float)elapsed, centerCamera);
        batch.Begin(samplerState: SamplerState.LinearClamp);
        if (introActive)
        {
            story.Draw(batch, intro);
            Box(16, 12, 335, 30, ink * .9f); Text(ui["introHeading"], 28, 15, cream, 2);
        }
        else if (television) DrawTelevisionOverlay();
        else if (!playing)
        {
            batch.Draw(title, new Rectangle(0, 0, 960, 540), Color.White);
            Box(230, 435, 500, 32, ink * .9f); Text(ui["tvWatch"], 333, 438, cream, 2);
            Box(230, 475, 500, 42, ink * .9f); Text(ui["watch"], 310, 483, cream, 2);
        }
        else DrawMatchOverlay();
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
        }
        base.Draw(gameTime);
    }

    private void DrawTelevisionOverlay()
    {
        Box(20, 20, 920, 68, ink * .92f); Text(ui["tvLabel"], 38, 27, cream, 2);
        Text(ui[scene.PhaseKey], 38, 54, Color.Goldenrod, 2);
        Box(20, 474, 920, 48, ink * .92f); Text(ui["tvControls"], 36, 483, cream, 2);
        Box(20, 531, 920, 4, ink); Box(20, 531, (int)(920 * scene.Seconds / HomeRunFlight.Duration), 4, Color.Goldenrod);
        if (scene.Paused) Text(ui["paused"], 750, 28, cream, 2);
    }
    private void DrawMatchOverlay()
    {
        Box(20, 20, 920, 66, ink); Text(ui["title"], 38, 28, cream, 2);
        Text(ui[centerCamera ? "viewCenter" : "viewWide"], 720, 28, Color.Goldenrod, 2);
        Text(ui.Format("score", match.AwayScore, match.HomeScore, match.Inning, ui[match.Bottom ? "bottom" : "top"], match.Outs), 38, 55, cream, 2);
        Text(ui[match.LastPlay], 30, 105, cream, 3);
        Box(20, 465, 920, 60, ink); Text(ui["controls"], 36, 472, cream, 2);
        Text(ui[match.Finished ? "finished" : paused ? "paused" : "auto"], 36, 499, Color.MediumAquamarine, 2);
        if (match.FavorRookie) Text(ui["rookie"], 690, 499, Color.Goldenrod, 2);
    }
    private void Box(int x, int y, int w, int h, Color color) => batch.Draw(pixel, new Rectangle(x, y, w, h), color);
    private void Text(string text, int x, int y, Color color, int scale) =>
        textRenderer.Draw(text, new Rectangle(x, y, Math.Max(1, 930 - x), scale == 3 ? 38 : 24), color, scale == 3 ? 24 : 16);

    private void CaptureFrame()
    {
        if (captureDirectory is null || resizeTest || (!introTest && !homeRunTest && renderedFrames != 0 && renderedFrames != 2 && renderedFrames != 3 && renderedFrames != 4)) return;
        Directory.CreateDirectory(captureDirectory);
        var name = introTest ? $"intro-{Math.Min(renderedFrames, 2)}.png" : homeRunTest ? $"home-run-{Math.Min(renderedFrames, 4)}.png" : renderedFrames switch
        { 0 => "title-ja.png", 2 => "match-ja.png", 3 => "match-center.png", _ => "match-runners.png" };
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
        story.Dispose(); nightSky.Dispose(); scene.Dispose(); textRenderer.Dispose(); canvas.Dispose(); title.Dispose(); pixel.Dispose(); batch.Dispose();
        base.UnloadContent();
    }
}
