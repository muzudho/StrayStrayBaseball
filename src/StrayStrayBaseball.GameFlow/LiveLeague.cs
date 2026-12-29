using StrayStrayBaseball.Persistence;
namespace StrayStrayBaseball;
public sealed record LiveGameSave(int Id,MatchState Match,double Age,bool Active,bool Started);
public sealed record LiveLeagueSave(int Year,int Phase,int Selected,LiveGameSave[] Games,double RoundWait,double Residual=0);
public sealed class LiveGame(Match match,bool started=true)
{
    public Match Match {get;}=match;
    public bool Started {get;internal set;}=started;
    public PlayEvent? Play {get;internal set;}
    public double Age {get;internal set;}
    public bool Done=>Match.Fixture.Rainout?Age>=RainRules.PresentationSeconds:Match.Finished&&Play is null&&(Match.Rain is null||Match.Rain.Seconds>=RainRules.PresentationSeconds);
    internal void Tick(double seconds){
        if(!Started||Done)return;
        if(Match.Fixture.Rainout){Age=Math.Min(RainRules.PresentationSeconds,Age+seconds);return;}
        if(Match.Rain is not null){Match.TickRain(seconds);return;}
        Age+=seconds;
        while(true){
            var limit=Play is null?PlayTiming.PitchSeconds:PlayTiming.Duration(Play);
            if(Age<limit)return;
            Age-=limit;
            if(Play is not null){Play=null;if(Match.TryRain()){Age=0;return;}if(Match.Finished){Age=0;return;}}
            else{Match.Advance();Play=Match.LastEvent;}
        }
    }
}
// Simulation owns its clocks. Selecting a camera, player list or stadium never advances it.
public sealed class LiveLeague
{
    private readonly SeriesSchedule schedule;
    private readonly List<LiveGame> games=[];
    private double roundWait,residual;
    public int Selected {get;set;}=-1;
    public IReadOnlyList<LiveGame> Games=>games;
    public LiveGame Primary=>games.Single(g=>g.Match.Fixture.EventId==schedule.Current.EventId);
    public LiveGame Watched=>games.FirstOrDefault(g=>g.Match.Fixture.EventId==Selected)??Primary;
    public LiveLeague(SeriesSchedule schedule,Match? current=null,PlayEvent? play=null,double age=0){
        this.schedule=schedule;
        if(schedule.IsLegacy)throw new InvalidOperationException("Finish legacy game before starting live league.");
        OpenRound(current,play,age);
    }
    private bool CurrentRound(LiveGame g)=>g.Match.Fixture.Week==schedule.Week&&g.Match.Fixture.TimeSlot==schedule.TimeSlot;
    private void OpenRound(Match? current=null,PlayEvent? play=null,double age=0){
        foreach(var fixture in schedule.Games.Where(g=>g.Week==schedule.Week&&g.TimeSlot==schedule.TimeSlot)){
            if(games.Any(g=>g.Match.Fixture.EventId==fixture.Id))continue;
            var f=schedule.FixtureFor(fixture);
            var match=current?.Fixture.EventId==fixture.Id?current:new Match(unchecked(schedule.Year*2971+schedule.Phase*313+fixture.Id*7919),f,schedule.StartingLineup(f.Home.Id),schedule.StartingLineup(f.Away.Id));
            // Migration keeps official results already recorded by older versions.
            var state=match.Capture();
            if(fixture.Processed&&!f.Rainout){var hi=new int[12];var ai=new int[12];hi[8]=fixture.HomeRuns;ai[8]=fixture.AwayRuns;
                match=Match.Restore(state with{Inning=9,Bottom=true,Finished=true,HomeScore=fixture.HomeRuns,AwayScore=fixture.AwayRuns,HomeInnings=hi,AwayInnings=ai,Statistics=null,Pitching=null},f);}
            var entry=new LiveGame(match,false);
            if(ReferenceEquals(match,current)){entry.Play=play;entry.Age=age;}
            games.Add(entry);
        }
        StartAvailable();
    }
    private void StartAvailable(){
        foreach(var g in games.Where(g=>!g.Started)){
            var f=g.Match.Fixture;
            var busy=games.Where(other=>other.Started&&!other.Done).Any(other=>{
                var o=other.Match.Fixture;return f.Home.Id==o.Home.Id||f.Home.Id==o.Away.Id||f.Away.Id==o.Home.Id||f.Away.Id==o.Away.Id;
            });
            if(!busy||g.Done)g.Started=true;
        }
    }
    public void Tick(double seconds){
        if(!double.IsFinite(seconds)||seconds<0||seconds>120)throw new ArgumentOutOfRangeException(nameof(seconds));
        // Fixed slices make round boundaries independent of the rendering frame rate.
        residual+=seconds;const double step=.05;
        while(residual+1e-9>=step){residual=Math.Max(0,residual-step);
            StartAvailable();foreach(var g in games)g.Tick(step);
            foreach(var g in games.Where(g=>g.Started&&g.Done))schedule.RecordLive(g.Match);
            var current=games.Where(CurrentRound).ToArray();
            var ready=current.All(g=>g.Done||g.Started&&!g.Match.Finished&&g.Match.Inning>=10);
            roundWait=ready?roundWait+step:0;
            if(roundWait<6)continue;
            var oldYear=schedule.Year;var oldPhase=schedule.Phase;
            if(!schedule.AdvanceLiveRound())continue;
            roundWait=0;games.RemoveAll(g=>g.Done);
            if(oldYear!=schedule.Year||oldPhase!=schedule.Phase){games.Clear();Selected=-1;}
            OpenRound();
        }
    }
    public LiveLeagueSave Capture()=>new(schedule.Year,schedule.Phase,Selected,games.Select(g=>new LiveGameSave(g.Match.Fixture.EventId,g.Match.Capture(),g.Age,g.Play is not null,g.Started)).ToArray(),roundWait,Math.Round(residual,9));
    public static LiveLeague Restore(SeriesSchedule schedule,LiveLeagueSave state){
        if(!double.IsFinite(state.Residual)||state.Residual is <0 or >=.05||state.Year!=schedule.Year||state.Phase!=schedule.Phase||state.Games is null||state.Games.Length is <1 or >12||state.Games.Select(g=>g.Id).Distinct().Count()!=state.Games.Length||!double.IsFinite(state.RoundWait)||state.RoundWait is <0 or >3600)throw new InvalidDataException("Invalid live league.");
        var result=new LiveLeague(schedule);result.games.Clear();
        foreach(var saved in state.Games){
            var fixture=schedule.Games.SingleOrDefault(g=>g.Id==saved.Id)??throw new InvalidDataException("Unknown live fixture.");
            if((fixture.Week-1)*3+fixture.TimeSlot>(schedule.Week-1)*3+schedule.TimeSlot||!double.IsFinite(saved.Age)||saved.Age is <0 or >120||saved.Active&&saved.Match.LastEvent is null)throw new InvalidDataException("Invalid live clock.");
            var match=Match.Restore(saved.Match,schedule.FixtureFor(fixture));
            result.games.Add(new(match,saved.Started){Age=saved.Age,Play=saved.Active?match.LastEvent:null});
        }
        _=result.Primary;result.Selected=state.Selected;result.roundWait=state.RoundWait;result.residual=state.Residual;
        var active=result.games.Where(g=>g.Started&&!g.Done).SelectMany(g=>new[]{g.Match.Fixture.Home.Id,g.Match.Fixture.Away.Id}).ToArray();
        if(active.Distinct().Count()!=active.Length)throw new InvalidDataException("A club plays simultaneous games.");
        return result;
    }
}
