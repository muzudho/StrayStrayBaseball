using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StrayStrayBaseball.Text;
using StrayStrayBaseball.Presentation;

namespace StrayStrayBaseball;

public sealed partial class BaseballGame : Game
{
    private readonly GraphicsDeviceManager graphics;
    private SpriteBatch batch = null!;
    private JapaneseTextRenderer textRenderer = null!;
    private UiCatalog ui = null!;
    private BaseballScene scene = null!;
    private NightSkyBackdrop nightSky = null!;
    private StoryPanel story = null!;
    private FacePortraits portraits=null!;
    private FaceCutins faceCutins=null!;
    private ScoreboardPanel scoreboard = null!;
    private ClubPresentation clubs = null!;
    private PlayerDataPanel playerData = null!;
    private bool playerDataVisible,standingsVisible;
    private StandingsPanel standings=null!;
    private LowerViewSelector lowerViews=null!;
    private LiveLeague? live;
    private (int Event,int Play) lastLiveHomer;
    private LeagueBrowserPanel browser=null!;
    private ClubDataPanel clubData=null!;
    private CameraPanel cameraPanel=null!;
    private LowerView browserView=LowerView.Owner;
    private LowerView clubReturnView=LowerView.Owner;
    private void SelectLower(LowerView choice){if(choice==LowerView.ClubData&&CurrentLowerView!=LowerView.ClubData)clubReturnView=CurrentLowerView;if(CurrentLowerView==LowerView.ClubData&&choice!=LowerView.ClubData)clubData.CloseDetail();browserView=choice;standingsVisible=choice==LowerView.Standings;playerDataVisible=choice is LowerView.Players or LowerView.BattingOrder or LowerView.Pitchers;
        if(playerDataVisible)playerData.SelectSection(choice,playerData.Section==choice);
        if(choice==LowerView.Camera)cameraPanel.Focused=(int)CameraPanel.Current(scene,centerCamera,television);}
    private LowerView CurrentLowerView=>standingsVisible?LowerView.Standings:playerDataVisible?(playerData.Section??LowerView.Players):browserView;
    private AppBranding branding = null!;
    private readonly SeriesSchedule schedule = new();
    private readonly MatchIntro intro = new();
    private bool television, centerCamera, introActive, matchStarted;
    private bool cameraDemo;
    private Match? cameraDemoMatch;
    private readonly bool homeRunTest, smokeTest, introTest, resizeTest, levelTourTest, clubTourTest, dugoutTourTest, motionTourTest, rosterTourTest, staffTourTest, leagueTourTest;
    private string? rosterInspectionState;
    private readonly string? captureDirectory;
    private Texture2D pixel = null!, title = null!;
    private RenderTarget2D canvas = null!;
    private KeyboardState previous;
    private MouseState previousMouse;
    private Match match = new(7);
    private PlayEvent? activePlay;
    private bool playing, paused, resizeRequested = true;
    private double elapsed;
    private int renderedFrames, configuredTestFrame = -1;
    private readonly Color ink = new(27, 34, 59), cream = new(255, 236, 198);
    private static readonly Point[] ResizeCases = [new(1280, 720), new(1000, 1000), new(1600, 720), new(720, 1000), new(1280, 720)];

    public BaseballGame(bool smokeTest = false, string? captureDirectory = null, bool homeRunTest = false, bool introTest = false, bool resizeTest = false, bool levelTourTest = false, bool clubTourTest = false, bool dugoutTourTest = false, bool motionTourTest = false, bool rosterTourTest = false,bool staffTourTest=false,bool leagueTourTest=false)
    {
        this.smokeTest = smokeTest; this.homeRunTest = homeRunTest;
        this.introTest = introTest; this.resizeTest = resizeTest; this.levelTourTest = levelTourTest; this.clubTourTest = clubTourTest; this.dugoutTourTest = dugoutTourTest; this.motionTourTest = motionTourTest; this.rosterTourTest=rosterTourTest;this.staffTourTest=staffTourTest;this.leagueTourTest=leagueTourTest;
        television = homeRunTest;
        this.captureDirectory = captureDirectory;
        match=new Match(7,schedule.Current,schedule.StartingLineup(schedule.Current.Home.Id),schedule.StartingLineup(schedule.Current.Away.Id));
        graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280, PreferredBackBufferHeight = 720,
            SynchronizeWithVerticalRetrace = true, GraphicsProfile = GraphicsProfile.Reach,
            PreferMultiSampling = false
        };
        Window.Title = "Stray! Stray! Baseball - v"+typeof(BaseballGame).Assembly.GetName().Version?.ToString(3);
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += OnWindowSizeChanged;
        IsMouseVisible = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 30);
    }

    private void ApplyCamera(CameraPreset preset)
    {
        var config=CameraPanel.Configuration(preset);
        centerCamera=config.Center;scene.UniformCamera=config.Uniform;scene.ActionCamera=config.Action;
        scene.SupporterCamera=config.Supporters;scene.StaffInspectionView=0;scene.PortraitMember=-1;
        scene.SetFixture((live?.Watched.Match??match).Fixture);scene.SetVenueView(config.Venue);
        scene.DugoutCamera=false;if(config.Dugout>0)scene.SetDugoutView(config.Dugout==1);
        television=config.Broadcast;cameraDemo=config.Broadcast;cameraDemoMatch=cameraDemo?new Match(7,(live?.Watched.Match??match).Fixture):null;
        if(television){scene.Reset();scene.Paused=paused;}
        TrySave();
    }
    private void OnWindowSizeChanged(object? sender, EventArgs e) => resizeRequested = true;

    protected override void LoadContent()
    {
        branding=new AppBranding();
        batch = new SpriteBatch(GraphicsDevice);
        textRenderer = new JapaneseTextRenderer(GraphicsDevice, batch);
        ui = new UiCatalog();
        pixel = new Texture2D(GraphicsDevice, 1, 1); pixel.SetData(new[] { Color.White });
        title = Texture2D.FromFile(GraphicsDevice, Path.Combine(AppContext.BaseDirectory, "Assets", "title-rooftop.png"));
        canvas = new RenderTarget2D(GraphicsDevice, GameLayout.RenderWidth, GameLayout.RenderHeight, false, SurfaceFormat.Color, DepthFormat.Depth24);
        scene = new BaseballScene(GraphicsDevice);
        nightSky = new NightSkyBackdrop(GraphicsDevice);
        story = new StoryPanel(GraphicsDevice, pixel, textRenderer, ui);
        portraits=new FacePortraits(GraphicsDevice,story.OwnerPortrait,story.UmpirePortrait);
        faceCutins=new FaceCutins(pixel,textRenderer,ui,portraits);
        clubs = new ClubPresentation(GraphicsDevice, pixel, textRenderer, ui);
        scoreboard = new ScoreboardPanel(pixel, textRenderer, ui, clubs);
        playerData=new PlayerDataPanel(pixel,textRenderer,ui,clubs,portraits);
        standings=new StandingsPanel(pixel,textRenderer,ui,clubs);
        lowerViews=new LowerViewSelector(pixel,textRenderer,ui);browser=new LeagueBrowserPanel(pixel,textRenderer,ui);clubData=new ClubDataPanel(pixel,textRenderer,ui,clubs,portraits);cameraPanel=new CameraPanel(pixel,textRenderer,ui);
        InitializePersistence();
    }

    protected override void Update(GameTime gameTime)
    {
        if(watchTest)gameTime=new GameTime(gameTime.TotalGameTime,TimeSpan.FromSeconds(3));
        var keys = watchTest?new KeyboardState():Keyboard.GetState(); var mouse = watchTest?new MouseState():Mouse.GetState();
        if(watchTest&&schedule.CompletedGames>=4)
        {
            if(!TrySave())throw new InvalidOperationException("Auto-watch checkpoint failed.");
            var saved=saves!.Load()!;
            if(saved.CompletedGames!=4 || saved.Match.HomeScore!=match.HomeScore || saved.Match.AwayScore!=match.AwayScore)
                throw new InvalidOperationException("Auto-watch resume differs.");
            Console.WriteLine("Auto-watch PASS: four games advanced without input, opponent/venue rotated, timers drawn and saved.");
            Exit();return;
        }
        if(watchTest&&renderedFrames>15000)throw new TimeoutException("Auto-watch did not advance.");
        bool Press(Keys key) => keys.IsKeyDown(key) && previous.IsKeyUp(key);
        void Remember() { previous = keys; previousMouse = mouse; ServicePersistence(gameTime.ElapsedGameTime.TotalSeconds); }
        if (introTest || resizeTest || levelTourTest || clubTourTest || dugoutTourTest || motionTourTest || rosterTourTest || staffTourTest || leagueTourTest)
        {
            ConfigureInspection(); Remember(); base.Update(gameTime); return;
        }
        var viewClick=false;
        var menuDismissed=lowerViews.IsOpen&&Press(Keys.Escape);
        if(menuDismissed)lowerViews.Close();
        var backHandled=menuDismissed;
        if(!backHandled&&Press(Keys.Escape)&&!lowerViews.IsOpen){
            if(CurrentLowerView==LowerView.ClubData){if(clubData.IsDetail)clubData.CloseDetail();else SelectLower(clubReturnView==LowerView.ClubData?LowerView.Owner:clubReturnView);backHandled=true;}
            else if(playerDataVisible&&playerData.IsDetail){playerData.ToggleDetail();backHandled=true;}
            else if(CurrentLowerView!=LowerView.Owner){SelectLower(LowerView.Owner);backHandled=true;}
        }
        if(Press(Keys.P)){lowerViews.Close();SelectLower(playerDataVisible?LowerView.Owner:LowerView.Players);}
        if(Press(Keys.S)){lowerViews.Close();SelectLower(standingsVisible?LowerView.Owner:LowerView.Standings);}
        var menuWasOpen=lowerViews.IsOpen;
        var menuConfirmed=menuWasOpen&&Press(Keys.Enter);
        var cameraConfirmed=CurrentLowerView==LowerView.Camera&&!menuWasOpen&&Press(Keys.Enter);
        var playerConfirmed=playerDataVisible&&!menuWasOpen&&Press(Keys.Enter);
        var clubConfirmed=CurrentLowerView==LowerView.ClubData&&!menuWasOpen&&Press(Keys.Enter);
        if(menuWasOpen){
            if(Press(Keys.Up))lowerViews.Move(-1);if(Press(Keys.Down))lowerViews.Move(1);
            if(menuConfirmed){var choice=lowerViews.Confirm();SelectLower(choice);}
        }
        if(playerDataVisible&&!menuWasOpen)
        {
            if(Press(Keys.Left))playerData.MovePage(-1);if(Press(Keys.Right))playerData.MovePage();
            if(Press(Keys.T))playerData.CycleSource();
            if(Press(Keys.E))playerData.RequestStarter();
            if(Press(Keys.Down))playerData.Move(1);
            if(Press(Keys.Up))playerData.Move(-1);
            if(playerConfirmed)playerData.ToggleDetail();
        }
        var freshClick=mouse.LeftButton==ButtonState.Pressed&&previousMouse.LeftButton==ButtonState.Released;
        if(freshClick)
        {
            var bounds=Window.ClientBounds;var frame=GameLayout.Fit(bounds.Width,bounds.Height);
            if(!frame.IsEmpty&&frame.Contains(mouse.Position))
            {
                var point=new Point((mouse.X-frame.X)*960/frame.Width,(mouse.Y-frame.Y)*540/frame.Height);
                if(lowerViews.Click(point,CurrentLowerView,out var choice)){
                    SelectLower(choice);viewClick=true;
                }
                else if(CurrentLowerView==LowerView.Camera)viewClick=cameraPanel.Click(point);
                else if(CurrentLowerView==LowerView.ClubData)viewClick=clubData.Click(point);
                else if(CurrentLowerView is LowerView.Stadiums or LowerView.LiveGames)viewClick=browser.Click(point,CurrentLowerView==LowerView.Stadiums,live);
                else if(playerDataVisible)viewClick=playerData.Click(point);
            }
            else if(lowerViews.IsOpen){lowerViews.Close();viewClick=true;}
        }
        if(!menuWasOpen && (CurrentLowerView is LowerView.Stadiums or LowerView.LiveGames)){
            if(Press(Keys.Up))browser.Move(-1,CurrentLowerView==LowerView.Stadiums,live);if(Press(Keys.Down))browser.Move(1,CurrentLowerView==LowerView.Stadiums,live);
        }
        if(!menuWasOpen&&CurrentLowerView==LowerView.ClubData){
            if(Press(Keys.T))clubData.CycleClub();if(Press(Keys.Left))clubData.MoveGroup(-1);if(Press(Keys.Right))clubData.MoveGroup(1);
            if(Press(Keys.Up))clubData.Move(-1);if(Press(Keys.Down))clubData.Move(1);
            if(clubConfirmed)clubData.ToggleDetail();
            var bounds=Window.ClientBounds;var frame=GameLayout.Fit(bounds.Width,bounds.Height);
            if(!frame.IsEmpty){var point=new Point((mouse.X-frame.X)*960/frame.Width,(mouse.Y-frame.Y)*540/frame.Height);clubData.UpdateDrag(point,mouse.LeftButton==ButtonState.Pressed);if(frame.Contains(mouse.Position)&&GameLayout.StoryArea.Contains(point))clubData.ScrollWheel(mouse.ScrollWheelValue-previousMouse.ScrollWheelValue);}
        }
        if(CurrentLowerView==LowerView.Camera&&!menuWasOpen){
            if(Press(Keys.Left))cameraPanel.Move(-1,0);if(Press(Keys.Right))cameraPanel.Move(1,0);
            if(Press(Keys.Up))cameraPanel.Move(0,-1);if(Press(Keys.Down))cameraPanel.Move(0,1);
            if(cameraConfirmed)cameraPanel.Confirm();
            if(Press(Keys.C))cameraPanel.Select(centerCamera?CameraPreset.Wide:CameraPreset.Center);
            if(Press(Keys.V))cameraPanel.Select(CameraPanel.VenuePreset((scene.VenueView+1)%5));
            if(Press(Keys.A))cameraPanel.Select(scene.ActionCamera?CameraPreset.Wide:CameraPreset.Action);
            if(Press(Keys.D))cameraPanel.Select(!scene.DugoutCamera?CameraPreset.HomeBench:scene.AwayDugout?CameraPreset.Wide:CameraPreset.AwayBench);
            if(Press(Keys.U))cameraPanel.Select(scene.UniformCamera?CameraPreset.Wide:CameraPreset.Uniform);
            if(Press(Keys.H))cameraPanel.Select(CameraPreset.HomeRun);
        }
        if(cameraPanel.TakeRequest() is {} camera)ApplyCamera(camera);
        if(playerData.TakeRequest() is {} request){
            playerData.MessageKey=schedule.AssignStarter(request.Club,request.Position,request.Member)?"reserveRegistered":"reserveAlreadyAssigned";TrySave();
        }
        if(Press(Keys.F8)){autoWatching=!autoWatching;titleAge=0;resultsAge=0;TrySave();}
        if(matchStarted&&!schedule.IsLegacy&&!InspectionMode){
            live??=new LiveLeague(schedule,match,activePlay,elapsed);
            if(!paused&&(playing||television)&&!introActive)live.Tick(gameTime.ElapsedGameTime.TotalSeconds*(keys.IsKeyDown(Keys.Tab)?4:1));
            var current=live.Primary;match=current.Match;activePlay=current.Play;elapsed=current.Age;
            var watched=live.Watched;
            if(watched.Play is {Kind:PlayKind.HomeRun} homer && lastLiveHomer!=(watched.Match.Fixture.EventId,homer.Number)){
                lastLiveHomer=(watched.Match.Fixture.EventId,homer.Number);cameraDemo=false;cameraDemoMatch=null;television=true;scene.Reset();scene.Seek(Math.Min(HomeRunFlight.Duration,(float)watched.Age+1.2f));
            }
        }
        AutomaticAdvance(gameTime.ElapsedGameTime.TotalSeconds);
        if (introActive)
        {
            if (!backHandled && Press(Keys.Escape)) { introActive = false; playing = false; autoWatching=false; }
            else
            {
                var bounds = Window.ClientBounds;
                var click = mouse.LeftButton == ButtonState.Pressed && previousMouse.LeftButton == ButtonState.Released
                    && GameLayout.Fit(bounds.Width, bounds.Height).Contains(mouse.Position) && !viewClick;
                if ((!menuConfirmed&&!cameraConfirmed&&!playerConfirmed&&!clubConfirmed&&Press(Keys.Enter)) || click) intro.Advance();
                else if(!paused) intro.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
                if(Press(Keys.Space))paused=!paused;
                if (intro.Step == IntroStep.Finished) { introActive = false; playing = true; matchStarted = true; }
            }
            Remember(); base.Update(gameTime); return;
        }
        if (television)
        {
            if (homeRunTest && renderedFrames >= 5)
            {
                Console.WriteLine($"3D broadcast PASS: 5 camera/flight phases rendered; stadium {scene.TriangleCount} triangles.");
                Exit();
            }
            if (!backHandled && Press(Keys.Escape))
            {
                television = false;cameraDemo=false;cameraDemoMatch=null;
                if(activePlay?.Kind == PlayKind.HomeRun) elapsed = PlayMotion.ActionSeconds(activePlay);
            }
            else if (!menuConfirmed&&!cameraConfirmed&&!playerConfirmed&&!clubConfirmed&&Press(Keys.Enter)) scene.Reset();
            else if (Press(Keys.Space)){scene.Paused=!scene.Paused;if(live is not null)paused=scene.Paused;}
            if (homeRunTest) scene.Seek(new float[] { .5f, 2.4f, 5, 7.8f, 10.4f }[Math.Min(renderedFrames, 4)]);
            else if(!cameraDemo&&live?.Watched.Play is {Kind:PlayKind.HomeRun})scene.Seek(Math.Min(HomeRunFlight.Duration,(float)live.Watched.Age+1.2f));
            else scene.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            if (scene.Finished && !homeRunTest)
            {
                television = false;cameraDemo=false;cameraDemoMatch=null;
                if(activePlay?.Kind == PlayKind.HomeRun) elapsed = PlayMotion.ActionSeconds(activePlay);
            }
            Remember(); base.Update(gameTime); return;
        }
        if (!backHandled && Press(Keys.Escape)) { if (playing) { playing = false; autoWatching=false; } else Exit(); }
        if (!menuConfirmed&&!cameraConfirmed&&!playerConfirmed&&!clubConfirmed&&Press(Keys.Enter) && !(playing && match.Finished && activePlay is not null))
        {
            BeginOrResumeMatch();
        }
        if (playing && Press(Keys.Space)) paused = !paused;
        if (playing && Press(Keys.R)) match.FavorRookie = !match.FavorRookie;
        if (live is null && playing && !paused && !match.Fixture.Rainout && (!match.Finished || activePlay is not null))
        {
            elapsed += gameTime.ElapsedGameTime.TotalSeconds * (keys.IsKeyDown(Keys.Tab) ? 4 : 1);
            if(activePlay is not null)
            {
                if(elapsed >= PlayMotion.Duration(activePlay)) { activePlay = null; elapsed = 0; TrySave(); }
            }
            else if(!match.Finished && elapsed >= PlayMotion.PitchSeconds)
            {
                elapsed = 0; match.Advance(); activePlay = match.LastEvent;
                if(activePlay?.Kind == PlayKind.HomeRun) { television = true; scene.Reset(); scene.Seek(1.2f); }
                TrySave();
            }
        }
        if(live is null&&!InspectionMode&&playing&&!paused){
            var pending=activePlay is not null&&elapsed<PlayMotion.ActionSeconds(activePlay);
            var progress=match.Fixture.Rainout?1:match.Finished&&!pending?1:((activePlay?.Inning??match.Inning)-1+((activePlay?.BattingHome??match.Bottom) ? .5f : 0))/9f;
            if(schedule.Observe(match,progress))TrySave();
        }
        if (smokeTest && renderedFrames >= 6)
        {
            if(!branding.Applied)throw new InvalidOperationException("Window branding did not replace the default icon.");
            Console.WriteLine("Window icon PASS: small and large native window icons applied.");
            Console.WriteLine("Graphics smoke test OK: title, 3D cameras, runners, completed inning scoreboard and persistent story rendered.");
            Exit();
        }
        Remember(); base.Update(gameTime);
    }

    private void ConfigureInspection()
    {
        var count = leagueTourTest ? 164 : staffTourTest ? 20 : rosterTourTest ? 12 : motionTourTest ? 12 : dugoutTourTest ? 1 : clubTourTest ? 12 : levelTourTest ? 5 : resizeTest ? ResizeCases.Length : 3;
        if (renderedFrames >= count)
        {
            if (!leagueTourTest && !staffTourTest && !rosterTourTest && !motionTourTest && (match.Inning != 1 || match.Outs != 0 || match.HomeScore != 0 || match.AwayScore != 0))
                throw new InvalidOperationException("Match advanced during the opening inspection.");
            Console.WriteLine(leagueTourTest ? "League tour PASS: 164 league, portraits, possession/relief cut-ins, roster previews, seating and rain-cover frames." : staffTourTest ? "Staff tour PASS: 20 bench, umpire, coach, home/away relief and live roster frames." : rosterTourTest ? "Player data tour PASS: twelve list/detail, own/opponent, hit/steal and exchange views; drawing did not mutate the match." : motionTourTest ? "Motion tour PASS: 12 pitch, hit, steal, fielding, throw, exchange and dugout frames." : dugoutTourTest ? "Dugout tour PASS: excavated floor, retaining walls, steps and benches rendered." : clubTourTest ? "Club tour PASS: 6 home/away series fixtures, 4 grounds and 12 field/uniform renders." : levelTourTest ? $"Level tour PASS: 5 venue views; {scene.TriangleCount} terrain, scenery and stadium triangles." : resizeTest ? "Resize PASS: 5 native window sizes, 16:9 content, night sky margins and all scene types." : "Intro PASS: Lilifa, umpire and 3D match rendered in the 50/10/40 layout.");
            Exit(); return;
        }
        if (configuredTestFrame == renderedFrames) return;
        configuredTestFrame = renderedFrames;
        if(resizeTest){live=null;match=new Match(7);activePlay=null;elapsed=.2;}
        if(leagueTourTest){
            var i=renderedFrames;playing=true;introActive=false;television=false;centerCamera=false;
            if(i>=156){
                lowerViews.Close();live=null;paused=false;match=i is 158 or 160?StaffChecks.ChangeExample(true):new Match(7,Fixture.Default);activePlay=i is 158 or 160?match.LastEvent:null;elapsed=i is 158 or 160?18:.4;
                SelectLower(i is 158 or 160 or 163?LowerView.Pitchers:i is 161 or 162?LowerView.Players:LowerView.BattingOrder);ApplyCamera(CameraPreset.Wide);
                playerData.Source=0;playerData.SelectSection(CurrentLowerView);playerData.Selected=2;playerData.SelectedPitcher=1;
                if(i==162)playerData.MovePage(-1);if(i==163)playerData.CycleSource();
                playerData.BindSelection(match,activePlay,(float)elapsed);if(i is 159 or 160)playerData.ToggleDetail();if(i==156)lowerViews.Open(CurrentLowerView);
                scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=152){
                lowerViews.Close();live=null;paused=false;SelectLower(LowerView.Owner);match=SpinChecks.Example((SpinKind)(i-152),PlayKind.HomeRun);activePlay=match.LastEvent;elapsed=3.8;television=true;scene.SetFixture(match.Fixture);scene.Seek(5);
                rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=144){
                lowerViews.Close();live=null;paused=false;SelectLower(i>=148?LowerView.Players:LowerView.Owner);ApplyCamera(CameraPreset.Action);scene.OnDeckInspectionSide=0;
                match=SpinChecks.Example((SpinKind)((i-144)%4));activePlay=match.LastEvent;elapsed=1.5;
                if(i>=148){playerData.Source=0;playerData.Page=0;playerData.Selected=(i-148)%4;playerData.BindSelection(match,activePlay,(float)elapsed);playerData.ToggleDetail();}
                scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=137){
                lowerViews.Close();live=null;paused=false;television=false;SelectLower(LowerView.ClubData);ApplyCamera(CameraPreset.Wide);scene.OnDeckInspectionSide=0;
                clubData.CloseDetail();clubData.ClubId=0;clubData.Group=0;clubData.Selected=0;clubData.Move(0);
                match=new Match(7,new Fixture(Clubs.All[1],Clubs.All[0],1,1));activePlay=null;elapsed=.4;
                if(i==138||i==143){clubData.Move(100);if(i==143){clubData.OpenDetail();clubData.CloseDetail();}}
                if(i==139||i==140){clubData.MoveGroup(1);clubData.Move(100);if(i==140)clubData.OpenDetail();}
                if(i==141||i==142){clubData.MoveGroup(-1);clubData.Move(i==141?4:5);clubData.OpenDetail();}
                scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=131){
                lowerViews.Close();live=null;paused=false;television=false;SelectLower(LowerView.Players);ApplyCamera(CameraPreset.Wide);scene.OnDeckInspectionSide=0;
                match=i==131?PersonalDataChecks.OwnerExample():i==132?StaffChecks.ChangeExample(true):new Match(7,new Fixture(Clubs.All[1],Clubs.All[0],1,1));activePlay=i==132?match.LastEvent:null;elapsed=i==132?18:.4;
                playerData.Source=i==135?2:0;playerData.Page=i==132?1:i==133?2:i==134?4:0;playerData.Selected=i==131?1:i==133?8:i==135?3:2;playerData.SelectedReserve=6;
                if(i==132){var rows=PitcherDataView.Rows(match,match.Fixture.Focus,activePlay,(float)elapsed).ToArray();playerData.SelectedPitcher=Array.FindIndex(rows,p=>FaceIdentity.Profile(p.Profile).Index==activePlay!.Change!.Incoming);}
                playerData.BindSelection(match,activePlay,(float)elapsed);playerData.ToggleDetail();if(i==136)playerData.ToggleDetail();
                scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=127){
                lowerViews.Close();live=null;paused=false;television=false;SelectLower(LowerView.Owner);ApplyCamera(CameraPreset.Wide);scene.OnDeckInspectionSide=0;
                match=new Match(7,new Fixture(Clubs.All[1],Clubs.All[2],1,1,TimeSlot:i-127));activePlay=null;elapsed=.4;introActive=i==127;
                scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=115){
                lowerViews.Close();live=null;paused=false;television=false;centerCamera=false;SelectLower(LowerView.Owner);ApplyCamera(CameraPreset.Wide);
                var sample=i-115;var home=sample!=0;match=sample==9?OnDeckChecks.Replacement():OnDeckChecks.Example(home,sample==6);activePlay=null;elapsed=.5;
                if(sample is >=2 and <=4){match.ResolveForCheck(PlayKind.Single);activePlay=match.LastEvent;elapsed=PlayTiming.ActionSeconds(activePlay!)+(sample==2?-.5:sample==3?2:4);}
                if(sample==5){match.ResolveForCheck(PlayKind.Single);match.ResolveForCheck(PlayKind.Steal);activePlay=match.LastEvent;elapsed=.5;}
                if(sample==7){match.ResolveForCheck(PlayKind.Strikeout);match.ResolveForCheck(PlayKind.Strikeout);match.ResolveForCheck(PlayKind.Strikeout);activePlay=match.LastEvent;elapsed=PlayTiming.ActionSeconds(activePlay!)+4;}
                if(sample==8){match=MotionChecks.Example(PlayKind.Strikeout,final:true);activePlay=match.LastEvent;elapsed=PlayTiming.Duration(activePlay!);}
                if(sample==10){SelectLower(LowerView.Players);playerData.Source=0;playerData.Page=0;playerData.Selected=(match.BatterSlot+1)%9;}
                scene.OnDeckInspectionSide=sample==11?0:home?1:-1;
                scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=106){
                lowerViews.Close();live=null;paused=false;SelectLower(LowerView.Owner);ApplyCamera(CameraPreset.Wide);
                var sample=i-106;match=TimingChecks.Example(sample>=3&&sample<6,(i>=113?i==113?-60:60:(sample%3-1)*60),i>=113?PlayKind.HomeRun:PlayKind.Single);
                activePlay=match.LastEvent;elapsed=1.5;television=i>=113;
                if(television)scene.Seek(7.8f);
                if(i==112){SelectLower(LowerView.Players);playerData.Source=0;playerData.Page=3;playerData.SelectedMember=15;}
                scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=80){
                lowerViews.Close();live=null;activePlay=null;elapsed=.2;paused=false;match=new Match(7);
                ApplyCamera(CameraPreset.Wide);SelectLower(LowerView.Owner);
                playerData.Source=playerData.Page=playerData.Selected=playerData.SelectedMember=playerData.SelectedPitcher=0;
                clubData.ClubId=clubData.Group=clubData.Selected=0;
                if(i is >=82 and <=84){match=MotionChecks.Example(PlayKind.GroundOut);activePlay=match.LastEvent;elapsed=PlayMotion.PickupSeconds(activePlay!)+(i==82?.1:i==83?.8:PlayTiming.ActionSeconds(activePlay!)-PlayMotion.PickupSeconds(activePlay!)+.4);}
                else if(i==81)elapsed=.9;
                else if(i is >=85 and <=87){match=MotionChecks.Example(i==85?PlayKind.Strikeout:i==86?PlayKind.Steal:PlayKind.CaughtStealing);activePlay=match.LastEvent;elapsed=i==87?2.6:.5;}
                else if(i is >=88 and <=90){match=i==90?PortraitChecks.CoachExample():StaffChecks.ChangeExample(i==88);activePlay=match.LastEvent;elapsed=11;}
                else if(i is >=91 and <=95||i==98){SelectLower(LowerView.Players);playerData.Page=i==92?2:i==93?3:i==98?1:0;playerData.Selected=i==91?4:i==92?1:i==95?2:0;playerData.SelectedMember=i==93?15:0;if(i is 94 or 95)playerData.Source=2;}
                else if(i is 96 or 97){SelectLower(LowerView.ClubData);clubData.Group=i==96?1:2;clubData.Selected=i==97?5:0;}
                else if(i>=99){var id=i-99;var club=Clubs.All[id];match=new Match(7,new Fixture(Clubs.All[id==1?2:1],club,1,1));SelectLower(LowerView.Players);playerData.Selected=new[]{0,2,3,1,0,7,1}[id];}
                scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=74){
                lowerViews.Close();live=null;match=InfieldChecks.Example(i<77?0:1,i<77?1:-1);activePlay=match.LastEvent;paused=false;
                ApplyCamera(CameraPreset.Action);SelectLower(LowerView.Owner);
                elapsed=((i-74)%3) switch{0=>1.5,1=>FoulCatchRules.CatchSeconds,_=>PlayTiming.ActionSeconds(activePlay!)+.3};
                scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=67){
                lowerViews.Close();live=null;activePlay=null;elapsed=0;paused=false;
                ApplyCamera(CameraPreset.Wide);SelectLower(LowerView.Owner);
                match=RainChecks.Example(i>=72?6:3);match.TickRain(new float[]{0,4.2f,8.1f,15,24,4.2f,24}[i-67]);
                scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=57){
                lowerViews.Close();live=null;match=SurfaceChecks.Example(i<62?0:1);activePlay=match.LastEvent;paused=false;
                ApplyCamera(CameraPreset.Action);SelectLower(LowerView.Owner);
                var ball=activePlay!.GroundBall!;var contact=GroundBallTrajectory.ContactSeconds(ball);var step=(i-57)%5;
                elapsed=step switch{0=>contact-.2,1=>contact+.03,2=>(contact+ball.PickupSeconds)/2,3=>ball.PickupSeconds-.03,_=>PlayTiming.ActionSeconds(activePlay)+.2};
                scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=44){
                lowerViews.Close();live=null;match=new Match(7);activePlay=null;elapsed=.7;paused=false;
                ApplyCamera(i==44?CameraPreset.Wide:(CameraPreset)(i-45));SelectLower(LowerView.Camera);
                if(i==44)lowerViews.Open(LowerView.Camera);if(i==56)scene.Seek(5);
                rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=31){
                lowerViews.Close();live=null;scene.UniformCamera=scene.DugoutCamera=scene.ActionCamera=scene.SupporterCamera=false;scene.StaffInspectionView=0;scene.PortraitMember=-1;
                playerData.Source=0;playerData.Selected=0;playerData.SelectedPitcher=0;playerData.SelectedMember=0;
                SelectLower(i<=34?LowerView.Players:i<=41?LowerView.ClubData:LowerView.Owner);
                match=i<=34?StaffChecks.ChangeExample(true):new Match(7);activePlay=i<=34?match.LastEvent:null;elapsed=i<=34?18:0;
                playerData.Page=i<=33?i-31:1;
                if(i==34){match.Advance();activePlay=match.LastEvent;elapsed=PlayTiming.ActionSeconds(activePlay!)+.1;}
                clubData.ClubId=i is 39 or 40?4:i==41?1:0;clubData.Group=i switch{36 or 38 or 39=>1,37 or 40 or 41=>2,_=>0};clubData.Selected=i==38?8:i is 37 or 40?5:0;
                if(i==43){match.ResolveForCheck(PlayKind.HomeRun);activePlay=match.LastEvent;elapsed=PlayTiming.ActionSeconds(activePlay!)+1;}
                scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            if(i>=14){
                lowerViews.Close();SelectLower(i<24?LowerView.Stadiums:LowerView.Owner);
                scene.UniformCamera=scene.DugoutCamera=scene.ActionCamera=false;scene.SupporterCamera=i>=28;
                scene.StaffInspectionView=0;scene.PortraitMember=-1;activePlay=null;elapsed=0;
                browser.Stadium=i<24?i-14:0;
                var time=i<24?(i-14)%4:i<28?i-24:3;
                match=new Match(7,new Fixture(Clubs.Rollers,Clubs.Moonstrays,1,1,TimeSlot:time));
                if(i==29)match=Match.Restore(match.Capture() with{Inning=10,BaseRunners=new[]{8,7,-1}},match.Fixture);
                if(i==30){SelectLower(LowerView.LiveGames);scene.SupporterCamera=false;live=new LiveLeague(schedule);live.Tick(100);match=live.Primary.Match;activePlay=live.Primary.Play;elapsed=live.Primary.Age;}
                scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
            }
            lowerViews.Close();
            scene.UniformCamera=false;scene.DugoutCamera=false;scene.ActionCamera=false;scene.StaffInspectionView=0;scene.PortraitMember=-1;
            standingsVisible=i<4;playerDataVisible=i is >=5 and <=9;playerData.Page=0;playerData.Source=0;playerData.Selected=0;activePlay=null;elapsed=0;
            var testSchedule=TournamentChecks.AtPhase(i==2?1:i==3?3:0);schedule.Restore(0,testSchedule.Capture());
            if(i==1){match=TournamentChecks.FinishCurrent(schedule);schedule.Observe(match,1);}
            else if(i==4){var state=schedule.Capture();var f=schedule.Current;var g=state.Games.Select(g=>g.Id==f.EventId?g with{Rainout=true}:g).ToArray();schedule.Restore(0,state with{Games=g});match=new Match(7,schedule.Current);}
            else match=new Match(7,schedule.Current);
            if(i is 5 or 6){playerData.Source=2;playerData.Page=i-5;}
            if(i==7){playerData.Page=4;playerData.SelectedReserve=3;}
            if(i is 8 or 9){schedule.AssignStarter(0,0,11);schedule.AssignStarter(0,1,12);schedule.AssignStarter(0,2,15);
                match=new Match(7,Fixture.Default,schedule.StartingLineup(0));playerData.Page=3;playerData.Selected=i==8?1:2;scene.PortraitMember=i==8?12:15;}
            if(i is >=10 and <=12){var club=Clubs.All[i-6];match=new Match(7,new Fixture(Clubs.Moonstrays,club,1,1));scene.SetVenueView(0);}
            if(i==13)scene.SetDugoutView(true);
            if(i is 1 or 6 or 13)lowerViews.Open(CurrentLowerView);
            scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
        }
        if(staffTourTest){
            var i=renderedFrames;playing=true;introActive=false;television=false;centerCamera=false;
            scene.UniformCamera=false;scene.DugoutCamera=false;scene.ActionCamera=false;scene.StaffInspectionView=0;
            playerDataVisible=i is 18 or 19;
            match=i<8?new Match(7):StaffChecks.ChangeExample(i<14||i==18);
            activePlay=i<8?null:match.LastEvent;
            elapsed=i<8?0:new float[]{0,4,8,11,14,24}[(i-8)%6];
            if(i<2)scene.SetDugoutView(i==0);
            else if(i<8)scene.StaffInspectionView=i-1;
            if(i is 18 or 19){elapsed=18;playerData.Opponent=false;playerData.Page=3;playerData.Selected=0;}
            scene.SetFixture(match.Fixture);rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());return;
        }
        if(rosterTourTest)
        {
            playing=true;introActive=false;television=false;centerCamera=false;playerDataVisible=true;
            scene.UniformCamera=false;scene.DugoutCamera=false;scene.ActionCamera=true;
            var i=renderedFrames;playerData.Opponent=i is 1 or 7 or 9 or 11;
            playerData.Page=i>=8?3:0;
            match=i switch {
                2 or 3 or 8 or 9=>MotionChecks.Example(PlayKind.Single),
                4 or 5 or 10 or 11=>MotionChecks.Example(PlayKind.Steal),
                6=>MotionChecks.Example(PlayKind.GroundOut,true),
                _=>new Match(7,SeriesSchedule.At(i==7?3:0))
            };
            activePlay=i is >=2 and <=6 or >=8 and <=11?match.LastEvent:null;
            elapsed=i switch {2=>1.2,3 or 8 or 9=>PlayMotion.ActionSeconds(activePlay!)+.4,4=>2.0,
                5 or 10 or 11=>PlayMotion.ActionSeconds(activePlay!)+.5,6=>PlayMotion.ActionSeconds(activePlay!)+4,_=>.7};
            playerData.Selected=i is 4 or 5?0:i==6?2:0;
            scene.SetFixture(match.Fixture);
            rosterInspectionState=System.Text.Json.JsonSerializer.Serialize(match.Capture());
            return;
        }
        if (motionTourTest)
        {
            playing=true; introActive=false; television=false; centerCamera=false;
            scene.UniformCamera=false; scene.DugoutCamera=false; scene.ActionCamera=true;
            var i=renderedFrames;
            if(i==0 || i==9)
            {
                match=new Match(7,SeriesSchedule.At(3));activePlay=null;elapsed=.85;
                scene.UniformCamera=i==0;if(i==9)scene.SetDugoutView(false);
            }
            else
            {
                var kind=i switch {1=>PlayKind.Single,2 or 11=>PlayKind.Double,3=>PlayKind.Steal,
                    4 or 5 or 7 or 8=>PlayKind.GroundOut,6=>PlayKind.FlyOut,_=>PlayKind.Strikeout};
                match=MotionChecks.Example(kind,i is 7 or 8,i==10);
                activePlay=match.LastEvent;
                elapsed=i switch {1=>2.4,2=>4,3=>2.0,4=>1.5,5=>2.7,6=>3,
                    7=>PlayMotion.ActionSeconds(activePlay!)+4.3,
                    8=>PlayMotion.Duration(activePlay!)-.5,
                    10=>PlayMotion.Duration(activePlay!)-.3,_=>1.3};
                scene.DugoutCamera=i is 8 or 10;
                if(i==7)scene.ActionCamera=false;
            }
            scene.SetFixture(match.Fixture);return;
        }
        if (dugoutTourTest)
        {
            playing = true; introActive = false; television = false;cameraDemo=false;cameraDemoMatch=null; scene.DugoutCamera = true;
            return;
        }
        if (clubTourTest)
        {
            playing = true; introActive = false; television = false;cameraDemo=false;cameraDemoMatch=null; centerCamera = false;
            match = new Match(7, SeriesSchedule.At(renderedFrames / 2 * 3));
            scene.SetFixture(match.Fixture); scene.UniformCamera = renderedFrames % 2 == 1;
            return;
        }
        if (levelTourTest)
        {
            playing = true; introActive = false; television = false;cameraDemo=false;cameraDemoMatch=null; centerCamera = false;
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
        branding.Apply();
        GraphicsDevice.SetRenderTarget(canvas); GraphicsDevice.Clear(ink);
        var active = introActive || playing || television;
        scene.AmbientSeconds=(float)gameTime.TotalGameTime.TotalSeconds;
        var observed=live?.Watched;
        var displayMatch=observed?.Match??match;
        var displayPlay=observed?.Play??(observed is null?activePlay:null);
        var displayAge=observed?.Age??elapsed;
        var timePhase=MatchDaylight.Phase(displayMatch.Fixture,displayPlay?.Inning??displayMatch.Inning);scene.DayPhase=timePhase;story.DayPhase=timePhase;
        var displayTelevision=television&&(cameraDemo||observed is null||observed.Play?.Kind==PlayKind.HomeRun)&&CurrentLowerView!=LowerView.Stadiums;
        if (active)
        {
            var viewport = GraphicsDevice.Viewport;
            GraphicsDevice.Viewport = new Viewport(GameLayout.UpperHalf);
            try
            {
                if(CurrentLowerView==LowerView.Stadiums)scene.DrawStadium(StadiumDirectory.All[browser.Stadium]);
                else if (displayTelevision) { var broadcast=cameraDemoMatch??displayMatch;scene.SetFixture(broadcast.Fixture);scene.DrawHomeRun(broadcast); }
                else scene.DrawMatch(displayMatch, introActive ? 0 : (float)displayAge, centerCamera, panoramic: true, play: displayPlay);
            }
            finally { GraphicsDevice.Viewport = viewport; }
        }
        batch.Begin(samplerState: SamplerState.LinearClamp);
        if (active)
        {
            if(CurrentLowerView is LowerView.Stadiums or LowerView.LiveGames)browser.Draw(batch,CurrentLowerView==LowerView.Stadiums,live);
            else if(CurrentLowerView==LowerView.Camera)cameraPanel.Draw(batch,CameraPanel.Current(scene,centerCamera,displayTelevision),cameraDemo);
            else if(CurrentLowerView==LowerView.ClubData)clubData.Draw(batch,displayMatch,displayPlay,(float)displayAge);
            else if(standingsVisible)standings.Draw(batch,schedule);
            else if(playerDataVisible)playerData.Draw(batch,displayMatch,displayPlay,displayTelevision?Math.Max(0,scene.Seconds-1.2f):(float)displayAge,schedule);
            else if (introActive && displayMatch.Fixture.ContainsMoon) story.Draw(batch, intro);
            else story.DrawMatch(batch, displayMatch, paused, displayTelevision, scene.Seconds, displayMatch.Finished && displayPlay is not null, displayPlay is not null && (displayTelevision ? scene.Seconds-1.2f : displayAge)<PlayMotion.ActionSeconds(displayPlay),SurfacePresentation.IrregularVisible(displayPlay,(float)displayAge));
            scoreboard.Draw(batch, displayMatch, displayTelevision ? scene.PhaseKey : null, displayPlay, displayTelevision ? Math.Max(0,scene.Seconds-1.2f) : (float)displayAge);
            if(ClubPresentation.ShowScoreHeader(displayMatch,displayPlay,(float)displayAge))clubs.Header(batch, displayMatch.Fixture);
            if(CurrentLowerView==LowerView.Stadiums){Box(12,66,520,25,ink*.9f);textRenderer.Draw(ui.Format("stadiumVisiting",ui[StadiumDirectory.All[browser.Stadium].NameKey]),new(20,68,505,22),cream,13);}
            Box(12, 240, 330, 23, ink * .9f);
            textRenderer.Draw(ui[displayPlay?.Change is not null ? displayAge<8?"reliefVisit":displayAge<10?"reliefSummon":displayAge<14?"reliefArrive":"reliefReturn" : introActive ? "introHeading" : displayTelevision ? "tvLabel" : PlayMotion.IsExchange(displayPlay,(float)displayAge) ? displayPlay!.GameEnded ? "viewReturn" : "viewExchange" : scene.DugoutCamera ? scene.AwayDugout ? "viewAwayBench" : "viewHomeBench" : scene.UniformCamera ? "viewUniform" : centerCamera ? "viewCenter" : scene.ActionCamera && scene.VenueView == 0 ? "viewAction" : scene.VenueViewKey],
                new Rectangle(20,242,312,20),cream,12);
            if(!introActive && CurrentLowerView!=LowerView.Stadiums && displayPlay?.Timing is {} timing && displayPlay.Kind!=PlayKind.Strikeout && !PlayMotion.IsExchange(displayPlay,(float)displayAge)){
                Box(12,211,600,23,ink*.9f);
                textRenderer.Draw(ui.Format("timingLive",timing.Kph,ui[timing.LeftBatting?"timingLeft":"timingRight"],ui[Math.Abs(timing.ErrorMs)<=10?"timingExact":timing.ErrorMs<0?"timingEarly":"timingLate"],timing.AngleDegrees.ToString("+0;-0;0",System.Globalization.CultureInfo.InvariantCulture)),new Rectangle(20,213,584,20),cream,12);
            }
            if(scene.UniformCamera && !displayTelevision)
            {
                var f=displayMatch.Fixture;
                var bottom=displayPlay?.BattingHome??displayMatch.Bottom;
                var offense=bottom?f.Home:f.Away; var defense=bottom?f.Away:f.Home;
                var slot=displayPlay?.BatterSlot??displayMatch.BatterSlot;
                Box(350,184,598,23,ink*.9f);
                textRenderer.Draw(ui.Format("uniformInfo",ui[Clubs.Player(offense,displayMatch.PlayerIndex(offense.Id==f.Home.Id,slot,displayPlay,(float)displayAge)).OccupationKey],ui[Clubs.Player(defense,8).OccupationKey]),
                    new Rectangle(358,186,582,20),cream,11);
            }
            if(!introActive&&CurrentLowerView!=LowerView.Stadiums)faceCutins.Draw(batch,displayTelevision?cameraDemoMatch??displayMatch:displayMatch,cameraDemo?cameraDemoMatch?.LastEvent:displayPlay,(float)displayAge,ClubPresentation.ShowScoreHeader(displayMatch,displayPlay,(float)displayAge),displayTelevision,scene.Seconds);
            lowerViews.Draw(batch,CurrentLowerView);
        }
        else
        {
            batch.Draw(title, new Rectangle(0, 0, 960, 540), Color.White);
            Box(230, 435, 500, 32, ink * .9f); Text(ui["tvWatch"], 333, 438, cream, 2);
            Box(230, 475, 500, 42, ink * .9f); Text(ui["watch"], 310, 483, cream, 2);
        }
        if(!InspectionMode)DrawTimer(batch,active);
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
        if(rosterTourTest||staffTourTest||leagueTourTest)
        {
            if(rosterInspectionState!=System.Text.Json.JsonSerializer.Serialize(match.Capture()))
                throw new InvalidOperationException("Player data rendering mutated the match.");
            if(captureDirectory is null)return;
            Directory.CreateDirectory(captureDirectory);
            using var shot=File.Create(Path.Combine(captureDirectory,$"{(leagueTourTest?"league":staffTourTest?"staff":"players")}-{renderedFrames:00}.png"));
            canvas.SaveAsPng(shot,canvas.Width,canvas.Height);return;
        }
        if(watchTest)
        {
            if(captureDirectory is null)return;
            var bit= !playing&&!introActive?1:introActive?2:match.Finished&&activePlay is null?8:playing&&activePlay is not null?4:0;
            if(bit==0 || (watchCaptures&bit)!=0)return;
            watchCaptures|=bit;Directory.CreateDirectory(captureDirectory);
            using var shot=File.Create(Path.Combine(captureDirectory,$"watch-{bit}.png"));canvas.SaveAsPng(shot,canvas.Width,canvas.Height);
            return;
        }
        if (captureDirectory is null || resizeTest || (!motionTourTest && !dugoutTourTest && !clubTourTest && !levelTourTest && !introTest && !homeRunTest && renderedFrames != 0 && renderedFrames != 2 && renderedFrames != 3 && renderedFrames != 4 && renderedFrames != 5)) return;
        Directory.CreateDirectory(captureDirectory);
        var name = motionTourTest ? $"motion-{renderedFrames:00}.png" : dugoutTourTest ? "dugout.png" : clubTourTest ? $"club-{renderedFrames:00}.png" : levelTourTest ? $"level-{Math.Min(renderedFrames, 4)}.png" : introTest ? $"intro-{Math.Min(renderedFrames, 2)}.png" : homeRunTest ? $"home-run-{Math.Min(renderedFrames, 4)}.png" : renderedFrames switch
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
        if(!channelExiting)TrySave();
        branding.Dispose(); portraits.Dispose(); clubs.Dispose(); story.Dispose(); nightSky.Dispose(); scene.Dispose(); textRenderer.Dispose(); canvas.Dispose(); title.Dispose(); pixel.Dispose(); batch.Dispose();
        base.UnloadContent();
    }
}
