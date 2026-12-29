using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StrayStrayBaseball.Presentation;

public sealed class BaseballScene : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly BasicEffect effect;
    private VertexBuffer stadium;
    private readonly VertexBuffer sphere, bat;
    private readonly VertexBuffer[] skies;
    private readonly Supporters supporters;
    public int DayPhase {get;set;}=2;
    public float AmbientSeconds {get;set;}
    private bool quietCheering,showSupporters;
    private readonly UniformPlayer players;
    private readonly StaffFigures staff;
    private readonly RainScene rainScene;
    private float? rainSeconds;
    private Fixture fixture = SeriesSchedule.At(0);
    internal int PortraitMember {get;set;}=-1;
    internal int StaffInspectionView {get;set;}
    internal int OnDeckInspectionSide {get;set;}
    public bool SupporterCamera {get;set;}
    public bool UniformCamera { get; set; }
    public bool DugoutCamera { get; set; }
    public bool ActionCamera { get; set; }
    public bool AwayDugout { get; private set; }
    public void SetDugoutView(bool home) { DugoutCamera=true; AwayDugout=!home; }
    public void CycleDugoutCamera()
    {
        if(!DugoutCamera) SetDugoutView(true);
        else if(!AwayDugout) SetDugoutView(false);
        else { DugoutCamera=false; AwayDugout=false; }
    }
    private int stadiumClub;
    private readonly Dictionary<int,VertexBuffer> stadiumCache=[];
    public void SetFixture(Fixture value)
    {
        fixture = value;
        if (stadiumClub == value.Home.Id) return;
        if(!stadiumCache.TryGetValue(value.Home.Id,out var replacement)){replacement=Buffer(BuildStadium(value.Home));stadiumCache[value.Home.Id]=replacement;}
        stadium = replacement; stadiumClub = value.Home.Id;
        VenueView = 0;
    }
    public float Seconds { get; private set; }
    public bool Paused { get; set; }
    public bool Finished => Seconds >= HomeRunFlight.Duration;
    public int TriangleCount => stadium.VertexCount / 3;
    public string PhaseKey => Seconds < 1.55f ? "tvPitch" : Seconds < 6.8f ? "tvFlight" : Seconds < HomeRunFlight.LandingTime ? "tvStand" : "tvHomeRun";

    public BaseballScene(GraphicsDevice device)
    {
        this.device = device;
        effect = new BasicEffect(device) { VertexColorEnabled = true, LightingEnabled = false, FogColor = DuskPalette.Horizon.ToVector3(), FogStart = 260, FogEnd = 1500 };
        stadium = Buffer(BuildStadium());stadiumCache[0]=stadium;
        skies=Enumerable.Range(0,4).Select(t=>Buffer(DuskSky.Build(t))).ToArray();supporters=new Supporters(device);
        var ballMesh = new WorldMesh();
        for (var latitude = 0; latitude < 8; latitude++)
            for (var longitude = 0; longitude < 12; longitude++)
            {
                Vector3 Point(int a, int b)
                {
                    var polar = a / 8f * MathF.PI;
                    var azimuth = b / 12f * MathF.Tau;
                    return new(MathF.Sin(polar) * MathF.Cos(azimuth), MathF.Cos(polar), MathF.Sin(polar) * MathF.Sin(azimuth));
                }
                ballMesh.Quad(Point(latitude, longitude), Point(latitude + 1, longitude),
                    Point(latitude + 1, longitude + 1), Point(latitude, longitude + 1), Color.White);
            }
        // Bake a soft highlight once: the broadcast ball stays bright, but reads as a sphere.
        var ballLight = Vector3.Normalize(new Vector3(-.4f, .8f, .5f));
        for (var i = 0; i < ballMesh.Vertices.Count; i++)
        {
            var vertex = ballMesh.Vertices[i];
            var brightness = .72f + .28f * Math.Max(0, Vector3.Dot(vertex.Position, ballLight));
            ballMesh.Vertices[i] = new(vertex.Position, WorldMesh.Shade(Color.White, brightness));
        }
        sphere = Buffer(ballMesh);
        var batMesh = new WorldMesh();
        // One shared eight-sided lathe: knob, dark grip, taper and rounded barrel tip.
        var profile=new (float Y,float Radius)[]{(-.65f,.055f),(-.61f,.055f),(-.61f,.032f),(-.23f,.032f),(.08f,.075f),(.61f,.075f),(.65f,.065f)};
        Vector3 BatPoint(int ring,int side){var angle=side*MathF.Tau/8;return new(MathF.Cos(angle)*profile[ring].Radius,profile[ring].Y,MathF.Sin(angle)*profile[ring].Radius);}
        var wood=new Color(230,173,94);
        for(var side=0;side<8;side++){
            var shade=.76f+.24f*(.5f+.5f*MathF.Cos((side+.5f)*MathF.Tau/8));
            for(var ring=0;ring<profile.Length-1;ring++)batMesh.Quad(BatPoint(ring,side),BatPoint(ring+1,side),BatPoint(ring+1,side+1),BatPoint(ring,side+1),WorldMesh.Shade(ring==2?new Color(103,79,66):wood,shade));
            batMesh.Triangle(BatPoint(0,side+1),BatPoint(0,side),new(0,profile[0].Y,0),WorldMesh.Shade(wood,.76f));
            batMesh.Triangle(BatPoint(profile.Length-1,side),BatPoint(profile.Length-1,side+1),new(0,profile[^1].Y,0),wood);
        }
        bat = Buffer(batMesh);
        players = new UniformPlayer(device);staff=new StaffFigures(device);rainScene=new RainScene(device);
    }

    public void Reset() { Seconds = 0; Paused = false; }
    public void Seek(float seconds) => Seconds = Math.Clamp(seconds, 0, HomeRunFlight.Duration);
    public void Update(float elapsed) { if (!Paused) Seconds = Math.Min(HomeRunFlight.Duration, Seconds + elapsed); }

    public int VenueView { get; private set; }
    private static readonly string[] VenueViewKeys = ["viewWide", "viewGarage", "viewBus", "viewMagic", "viewTown"];
    // Reuse completed catalog keys instead of allocating suffix arrays and strings each frame.
    private static readonly string[][] ClubVenueViewKeys = [
        ["railViewGarage", "railViewBus", "railViewMagic", "railViewTown"],
        ["gardenViewGarage", "gardenViewBus", "gardenViewMagic", "gardenViewTown"],
        ["deliveryViewGarage", "deliveryViewBus", "deliveryViewMagic", "deliveryViewTown"]
    ];
    public string VenueViewKey => VenueView == 0 || fixture.Home.Id == 0 ? VenueViewKeys[VenueView]
        : ClubVenueViewKeys[fixture.Home.Id == 1 ? 0 : fixture.Home.Id == 2 ? 1 : 2][VenueView - 1];
    public void SetVenueView(int view) => VenueView = Math.Clamp(view, 0, 4);
    public void CycleVenueView() => VenueView = (VenueView + 1) % 5;

    public static (Vector3 Position, Vector3 Target, float Fov) MatchCamera(bool centerCamera) => centerCamera
        ? (new(0, 4.5f, -55), new(0, 1.2f, 0), 28)
        : (new(52, 26, 65), new(0, 12, -65), 52);

    internal static (Vector3 Position,Vector3 Target,float Fov) ScorerInspectionCamera(bool home){
        var target=StaffMotion.ScorerBench(home)+new Vector3(0,.95f,0);
        // Approach the seated scorer through the field-side opening, below the roof beam.
        return(target+new Vector3(home?-3.5f:3.5f,1.4f,2.8f),target,35);
    }

    public void DrawMatch(Match match, float cycle, bool centerCamera, bool panoramic = false, PlayEvent? play = null)
    {
        DayPhase=MatchDaylight.Phase(match.Fixture,play?.Inning??match.Inning);quietCheering=MatchDaylight.QuietExtra(match.Fixture,play?.Inning??match.Inning);showSupporters=!match.Fixture.Rainout;
        SetFixture(match.Fixture);
        rainSeconds=match.Rain is {} rain?(float)rain.Seconds:match.Fixture.Rainout?cycle:null;
        var frame = PlayMotion.Sample(match, play, cycle);
        if(rainSeconds is {} wet)frame=RainScene.Retire(frame,wet);
        var camera = MatchCamera(centerCamera);
        if (panoramic && !centerCamera) camera.Fov = 36;
        if (!centerCamera && VenueView != 0)
            camera = VenueView switch
            {
                1 => (new(-78, 10, -139), new(-50, 4, -166), 42),
                2 => (new(-104, 9, 36), new(-133, 3, 15), 42),
                3 => (new(40, 12, 57), new(84, 5, 18), 42),
                _ => (new(12, 23, -146), new(160, 70, -620), 42)
            };
        if (ActionCamera && !centerCamera && VenueView == 0 && !PlayMotion.IsExchange(play, cycle))
        {
            var target = play is null ? new Vector3(0,1,-8) : frame.Ball * .6f + new Vector3(0,1,-12) * .4f;
            target.Y = Math.Clamp(target.Y,1,7);
            if(play is not null && (play.Kind is PlayKind.Single or PlayKind.Double or PlayKind.Steal or PlayKind.CaughtStealing || cycle>=PlayMotion.ActionSeconds(play)))
            {
                var offenseId=(play.BattingHome?match.Fixture.Home:match.Fixture.Away).Id;
                var slot=play.Kind is PlayKind.Steal or PlayKind.CaughtStealing ? play.Movements[0].Slot : play.BatterSlot;
                target=frame.Actors.First(a=>a.Club.Id==offenseId&&a.Slot==slot).Position+Vector3.Up;
                camera=(target+new Vector3(15,9,21),target,48);
            }
            else if(play?.Kind==PlayKind.GroundOut && cycle>1.8f)
            {
                target=PlayMotion.Bases[1]+Vector3.Up;
                camera=(target+new Vector3(19,12,25),target,48);
            }
            else camera = (target + new Vector3(22,14,31), target, 48);
        }
        if(play?.Change is {} change && !centerCamera && !DugoutCamera && VenueView==0 && !UniformCamera && !SupporterCamera){
            var announcer=StaffMotion.Announcer(match,change.Home,play);
            var manager=frame.Staff!.FirstOrDefault(a=>StaffMotion.Member(a.Role)==announcer&&a.Home==change.Home);
            var target=(manager?.Position??frame.Actors.First(a=>a.Home==change.Home&&a.PlayerIndex==announcer).Position)+Vector3.Up;
            camera=cycle<8||cycle>14?(target+new Vector3(change.Home?-11:11,5,12),target,38):(new(8,4,-9),new(-.5f,1,-18),32);
        }
        if(ActionCamera&&!centerCamera&&VenueView==0&&play?.GroundBall is {Boundary:{Irregular:true}} path){
            var contact=GroundBallTrajectory.ContactSeconds(path);if(cycle>=contact-.3f&&cycle<=path.PickupSeconds){var target=frame.Ball;camera=(target+new Vector3(13,7,16),target,40);}
        }
        if (UniformCamera) camera = (new(-4.2f, 2.7f, 5.8f), new(-.35f, 1.0f, .7f), 38);
        if (DugoutCamera)
        {
            var side=AwayDugout?-1:1;
            camera = (new(side*14, 2.7f, 10), new(side*26, -.6f, -7), 30);
        }
        if(StaffInspectionView!=0)camera=StaffInspectionView switch{
            1=>(new(6,3.2f,9),new(0,1,2.5f),38),
            2=>(new(31,4,-6),new(23,1,-16),42),
            3=>(new(12,5,-34),new(3,1,-43),42),
            4=>(new(-31,4,-7),new(-23,1,-16),42),
            5=>ScorerInspectionCamera(true),
            _=>ScorerInspectionCamera(false)
        };
        if(OnDeckInspectionSide!=0){var target=PlayMotion.OnDeckCircle(OnDeckInspectionSide>0)+Vector3.Up;camera=(target+new Vector3(-OnDeckInspectionSide*5,5,-9),target,42);}
        if(PortraitMember>=0){var actor=frame.Actors.First(a=>a.Club.Id==0&&a.PlayerIndex==PortraitMember);var target=actor.Position+Vector3.Up;camera=(target+new Vector3(3,1.4f,5),target,36);}
        if(SupporterCamera)camera=stadiumClub==0?(new(-55,17,-57),new(-73,10,-90),42):(new(43,20,-65),new(66,6,-101),42);
        if(rainSeconds is {} rainAge){showSupporters=false;var target=rainAge<8?new Vector3(0,1,0):new Vector3(0,0,-18.4f);camera=rainAge<8?(new(7,4,12),target,48):(rainAge<23?new(22,19,15):new(36,32,40),new(0,0,-17),52);}
        DrawWorld(camera, frame.Ball, frame.Swing, frame, rainSeconds is null && !match.Fixture.Rainout && play?.Change is null && (play is null || cycle < .5f), rainSeconds is null && !match.Fixture.Rainout && play?.Change is null && !PlayMotion.IsExchange(play, cycle) && (!match.Finished || play is not null));
    }

    public void DrawStadium(StadiumInfo site){
        showSupporters=false;rainSeconds=null;
        if(site.HomeClubId is {} home)SetFixture(new Fixture(Clubs.All[(home+1)%Clubs.All.Count],Clubs.All[home],1,1));
        else if(stadiumClub!=site.Id){
            if(!stadiumCache.TryGetValue(site.Id,out var cached)){cached=Buffer(BuildStadium(Clubs.Moonstrays,site.Id));stadiumCache[site.Id]=cached;}
            stadium=cached;stadiumClub=site.Id;
        }
        DrawWorld((new Vector3(88,85,102),new Vector3(0,0,-40),32),Vector3.Zero,0,new MotionFrame([],Vector3.Zero,Vector3.Zero,0,0),false,false);
    }
    public void DrawHomeRun(Match? match = null)
    {
        rainSeconds=null;
        match ??= new Match(7, fixture);
        DayPhase=MatchDaylight.Phase(match.Fixture,match.Inning);showSupporters=!match.Fixture.Rainout;quietCheering=MatchDaylight.QuietExtra(match.Fixture,match.Inning);
        var play = match.LastEvent?.Kind == PlayKind.HomeRun ? match.LastEvent : null;
        var frame = PlayMotion.Sample(match, play, Math.Max(0, Seconds - 1.2f));
        DrawWorld(HomeRunFlight.CameraAt(Seconds,play?.Timing?.AngleDegrees,play?.Spin), HomeRunFlight.BallAt(Seconds,play?.Timing?.AngleDegrees,play?.Spin),
            MathHelper.Clamp((Seconds - 1.05f) / .35f, 0, 1), frame, Seconds < 1.65f, true);
    }

    private void DrawWorld((Vector3 Position, Vector3 Target, float Fov) camera, Vector3 ball, float swing,
        MotionFrame frame, bool showBat, bool showBall)
    {
        device.Clear(rainSeconds is null?DaylightPalette.Horizon(DayPhase):new Color(41,48,65));effect.FogColor=DaylightPalette.Horizon(DayPhase).ToVector3();
        device.BlendState = BlendState.Opaque;
        device.DepthStencilState = DepthStencilState.Default;
        device.RasterizerState = RasterizerState.CullNone;
        effect.View = Matrix.CreateLookAt(camera.Position, camera.Target, Vector3.Up);
        effect.Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(camera.Fov), device.Viewport.AspectRatio, .1f, 2500);
        device.DepthStencilState = DepthStencilState.None;
        effect.FogEnabled = false;
        effect.DiffuseColor=Vector3.One;if(rainSeconds is null)Render(skies[DayPhase], Matrix.CreateTranslation(camera.Position));
        effect.DiffuseColor=DayPhase==3&&StadiumDirectory.All[stadiumClub].HasLights?new Vector3(.78f,.82f,.95f):DaylightPalette.Light(DayPhase);
        device.DepthStencilState = DepthStencilState.Default;
        effect.FogEnabled = true;
        if(rainSeconds is not null){effect.DiffuseColor*=new Vector3(.48f,.57f,.66f);effect.FogColor=new Vector3(.16f,.19f,.25f);}
        Render(stadium, Matrix.Identity);
        if(rainSeconds is {} wetAge)rainScene.Draw(effect,wetAge);
        if(showSupporters)supporters.Draw(effect,fixture.ContainsMoon,AmbientSeconds,quietCheering,stadiumClub);
        foreach(var actor in frame.Actors)
            players.Draw(actor.Club,actor.Home,actor.PlayerIndex+1,Clubs.Player(actor.Club,actor.PlayerIndex),
                actor.Position,actor.Facing,effect.View,effect.Projection,actor.Glove,actor.Pose);
        foreach(var person in frame.Staff??[])staff.Draw(person,effect.View,effect.Projection);
        foreach(var actor in frame.Actors.Where(a=>a.Pose.OnDeck||a.Pose.CarryBat)){
            var height=Clubs.Player(actor.Club,actor.PlayerIndex).Height;
            Render(bat,Matrix.CreateRotationZ(-.18f+actor.Pose.Swing)*Matrix.CreateTranslation(.45f,1.1f,0)*Matrix.CreateScale(height)*Matrix.CreateRotationY(actor.Facing)*Matrix.CreateTranslation(actor.Position));
        }
        if(showBat)
            Render(bat, Matrix.CreateRotationZ(MathHelper.Lerp(-.25f, 1.7f, swing)) *
                Matrix.CreateRotationY(MathHelper.Lerp(-.8f, 1.2f, swing) + frame.BatFacing) *
                Matrix.CreateTranslation(frame.BatPosition + new Vector3(.5f,1.1f,0)));
        // Enlarged slightly to keep the ball readable at 960x540.
        if(showBall) Render(sphere, Matrix.CreateScale(.38f) * Matrix.CreateTranslation(ball));
    }

    private void Render(VertexBuffer mesh, Matrix world)
    {
        effect.World = world;
        device.SetVertexBuffer(mesh);
        foreach (var pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawPrimitives(PrimitiveType.TriangleList, 0, mesh.VertexCount / 3);
        }
    }
    private VertexBuffer Buffer(WorldMesh mesh)
    {
        var result = new VertexBuffer(device, typeof(VertexPositionColor), mesh.Vertices.Count, BufferUsage.WriteOnly);
        result.SetData(mesh.Vertices.ToArray());
        return result;
    }

    internal static WorldMesh BuildStadium(Club? club = null,int? neutral = null)
    {
        var mesh = new WorldMesh();
        club ??= Clubs.Moonstrays;
        var materials=GroundMaterials.For(neutral??club.Id);
        var turf=SurfacePresentation.ColorOf(materials.Outfield);
        var infield=SurfacePresentation.ColorOf(materials.Infield);
        var dirt = new Color(192, 143, 125);
        var chalk = new Color(255, 238, 196);
        // Large flat park ground with a striped outfield fan.
        if(neutral is {} venue)NeutralPark.Build(mesh,venue);else DuskBallpark.Build(mesh, club.Id);
        for (var i = 0; i < 40; i++)
        {
            var a = -.9f + i * 1.8f / 40;
            var b = a + 1.8f / 40;
            mesh.Triangle(Vector3.Zero, Polar(110, a, 0), Polar(110, b, 0), i % 4 < 2 || materials.Outfield!=GroundMaterial.NaturalGrass ? turf : Color.Lerp(turf,Color.White,.09f));
        }
        Vector3 home = new(0, .025f, 0), first = new(19.4f, .025f, -19.4f), second = new(0, .025f, -38.8f), third = new(-19.4f, .025f, -19.4f);
        for(var segment=0;segment<40;segment++){var a=-.9f+segment*1.8f/40;var b=a+1.8f/40;mesh.Triangle(new(0,.025f,0),Polar(GroundMaterials.InfieldRadius,a,.025f),Polar(GroundMaterials.InfieldRadius,b,.025f),infield);}
        mesh.Line(new(-78, .06f, -78), home, .17f, chalk);
        mesh.Line(home, new(78, .06f, -78), .17f, chalk);
        mesh.Line(first, second, .12f, chalk); mesh.Line(second, third, .12f, chalk);
        foreach(var side in new[]{-1,1}){
            Vector3 a=new(side*24.2f,.065f,-16),b=new(side*27.2f,.065f,-16),c=new(side*27.2f,.065f,-22.5f),d=new(side*24.2f,.065f,-22.5f);
            mesh.Line(a,b,.10f,chalk);mesh.Line(b,c,.10f,chalk);mesh.Line(c,d,.10f,chalk);mesh.Line(d,a,.10f,chalk);
        }
        foreach(var homeSide in new[]{false,true})mesh.Ring(PlayMotion.OnDeckCircle(homeSide)+Vector3.Up*.065f,1.25f,.055f,chalk,40);
        foreach (var location in new[] { first, second, third }) mesh.Box(location + Vector3.Up * .07f, new(.62f, .13f, .62f), chalk);
        mesh.Triangle(new(-.35f, .08f, -.2f), new(.35f, .08f, -.2f), new(.35f, .08f, .15f), chalk);
        mesh.Triangle(new(-.35f, .08f, -.2f), new(.35f, .08f, .15f), new(-.35f, .08f, .15f), chalk);
        mesh.Triangle(new(-.35f, .08f, .15f), new(.35f, .08f, .15f), new(0, .08f, .45f), chalk);
        mesh.Box(new(0, .12f, -18.4f), new(3, .24f, 3), infield);
        mesh.Box(new(0, .27f, -18.4f), new(.7f, .05f, .2f), chalk);
        // Fence and eight stepped rows of colored seats are a single static mesh.
        var stadiumId=neutral??club.Id;ConstrainedStadium.Build(mesh,stadiumId);
        mesh.Vertices.AddRange(InfieldSeatingMesh.Build(stadiumId,club).Vertices);
        var seatColors = new[] { club.Primary, club.Accent, new Color(227,196,171) };
        for (var segment = 0; segment < 64; segment++)
        {
            var a = -.9f + segment * 1.8f / 64;
            var b = a + 1.8f / 64;
            mesh.Quad(Polar(110, a, 0), Polar(110, b, 0), Polar(110, b, 3), Polar(110, a, 3), new(56, 60, 91));
            mesh.Line(Polar(110, a, 3.04f), Polar(110, b, 3.04f), .3f, chalk);
            var seatElevation=ConstrainedStadium.Elevation(stadiumId,segment);
            for (var row = 0; row < ConstrainedStadium.Rows(stadiumId,segment,neutral is not null); row++)
            {
                var r = 112 + row * 3.4f;
                var y = 1 + row * 1.2f+seatElevation;
                mesh.Quad(Polar(r, a, y), Polar(r, b, y), Polar(r + 3.4f, b, y), Polar(r + 3.4f, a, y), new(144, 126, 149));
                mesh.Quad(Polar(r, a, y), Polar(r, b, y), Polar(r, b, y - 1.2f), Polar(r, a, y - 1.2f), new(95, 88, 120));
                var seat = HomeRunFlight.SeatPosition(row, segment)+Vector3.Up*seatElevation;
                var color = seatColors[(row + segment / 4) % seatColors.Length];
                mesh.Box(seat + new Vector3(0, .35f, 0), new(1.45f, .35f, 1.4f), color);
                mesh.Box(seat + new Vector3(0, .8f, -.55f), new(1.45f, .9f, .18f), color);
                if (neutral is not null || (row == HomeRunFlight.LandingRow && segment == HomeRunFlight.LandingColumn) || (stadiumId==0?!InfieldParks.Occupied(stadiumId,row,segment,1):(row * 7 + segment) % 3 == 0)) continue;
                mesh.Box(seat + new Vector3(0, 1, 0), new(.65f, .9f, .5f), seatColors[(row * 3 + segment + 1) % 3]);
                mesh.Box(seat + new Vector3(0, 1.7f, 0), new(.5f), new(233, 183, 143));
            }
        }
        if(neutral==9||neutral is null&&club.Id is 0 or 4)foreach(var side in new[]{-1,1})foreach(var z in new[]{-30,-115}){
            var p=new Vector3(side*112,0,z);
            mesh.Box(p+new Vector3(0,23,0),new(1.4f,46,1.4f),new Color(142,151,170));
            mesh.Box(p+new Vector3(0,46,0),new(15,2.4f,2),new Color(242,229,184));
            for(var bulb=0;bulb<5;bulb++)mesh.Box(p+new Vector3(-6+bulb*3,46,1.05f),new(1.6f,1.6f,.2f),new Color(255,247,217));
        }
        Dugouts.Build(mesh, club);
        return mesh;
    }
    private static Vector3 Polar(float radius, float angle, float y) => new(MathF.Sin(angle) * radius, y, -MathF.Cos(angle) * radius);
    public void Dispose() { foreach(var item in stadiumCache.Values)item.Dispose(); sphere.Dispose(); bat.Dispose(); players.Dispose(); staff.Dispose();rainScene.Dispose(); foreach(var sky in skies)sky.Dispose();supporters.Dispose(); effect.Dispose(); }

}
