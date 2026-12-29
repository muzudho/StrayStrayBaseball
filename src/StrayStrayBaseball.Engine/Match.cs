using StrayStrayBaseball.Persistence;
namespace StrayStrayBaseball;

// Simplified rules model. It emits independent play snapshots for presentation to replay.
public sealed class Match(int seed, Fixture? fixture = null,int[]? homeLineup=null,int[]? awayLineup=null)
{
    public Fixture Fixture { get; } = fixture ?? Fixture.Default;
    private readonly MatchRandom random = new(unchecked((uint)seed));
    private int homeBatter,awayBatter,playNumber;
    private readonly PlayerStats[] homeStats=Enumerable.Range(0,PlayerDirectory.Count).Select(_=>new PlayerStats()).ToArray();
    private readonly PlayerStats[] awayStats=Enumerable.Range(0,PlayerDirectory.Count).Select(_=>new PlayerStats()).ToArray();
    private int statsSince,baselineHome,baselineAway;
    private readonly int[] homeOrder=ValidateOrder(homeLineup),awayOrder=ValidateOrder(awayLineup);
    private readonly HashSet<int> usedHome=new(ValidateOrder(homeLineup)),usedAway=new(ValidateOrder(awayLineup));
    private int homeRelief,awayRelief;
    private readonly List<int> homePitching=[],awayPitching=[];
    public bool CompletePitchingHistory {get;private set;}=true;
    public IReadOnlyList<int> PitchingOrder(bool home)=>(home?homePitching:awayPitching).ToArray();
    private static int[] ValidateOrder(int[]? order){var value=order??Enumerable.Range(0,9).ToArray();
        if(value.Length!=9||value.Any(i=>i<0||i>=PlayerDirectory.Count)||value.Distinct().Count()!=9)throw new InvalidDataException("Invalid starting lineup.");return (int[])value.Clone();}
    public IReadOnlyList<int> Lineup(bool home)=>(int[])(home?homeOrder:awayOrder).Clone();
    public int Pitcher(bool home)=>(home?homeOrder:awayOrder)[0];
    public int PlayerIndex(bool home,int slot,PlayEvent? play=null,float age=float.MaxValue)=>
        slot==0 && play?.Change is {} c && c.Home==home && age<14 ? c.Outgoing : (home?homeOrder:awayOrder)[slot];
    public PlayerStats IndividualStatistics(bool home,int player)=>(home?homeStats:awayStats)[player];
    public bool PartialStatistics=>statsSince>0;
    public PlayerStats Statistics(bool home,int slot)=>IndividualStatistics(home,PlayerIndex(home,slot));
    public PlayerStats VisibleStatistics(bool home,int slot,PlayEvent? play,float age)
    {
        var value=IndividualStatistics(home,PlayerIndex(home,slot,play,age));
        if(play is null || play.Change is not null || play.Number<=statsSince || play.BattingHome!=home ||
            age>=PlayTiming.ActionSeconds(play))return value;
        var plate=play.Kind is not (PlayKind.Steal or PlayKind.CaughtStealing)&&play.BatterSlot==slot?1:0;
        var hit=plate==1&&play.Kind is PlayKind.Single or PlayKind.Double or PlayKind.HomeRun?1:0;
        var runs=play.Movements.Count(m=>m.Slot==slot&&m.To==4&&!m.Out);
        var steal=play.Kind==PlayKind.Steal&&play.Movements.Any(m=>m.Slot==slot)?1:0;
        return new(value.PlateAppearances-plate,value.Hits-hit,value.Runs-runs,value.Steals-steal);
    }
    public int ParkVersion {get;private set;}=1;
    public int WeatherVersion {get;private set;}=1;
    public RainState? Rain {get;private set;}
    public bool NoGame=>Fixture.Rainout||Rain is {Official:false};
    public bool TryRain(){
        if(WeatherVersion==0||Finished||Rain is not null||!RainRules.Due(Fixture,playNumber))return false;
        StopForRain();return true;
    }
    public void StopForRain(){
        if(!ClubRegions.Get(Fixture.Home.Id).Outdoor)throw new InvalidOperationException("Indoor rain cancellation.");
        if(Finished||Rain is not null)return;
        Rain=new(RainRules.CompletedFive(Inning));Finished=true;
    }
    public void TickRain(double seconds){if(!double.IsFinite(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));if(Rain is {} r)Rain=r with{Seconds=Math.Min(RainRules.PresentationSeconds,r.Seconds+seconds)};}
    public int SurfaceVersion {get;private set;}=1;
    public int Inning { get; private set; } = 1;
    public bool Bottom { get; private set; }
    public int Outs { get; private set; }
    public int HomeScore { get; private set; }
    public int AwayScore { get; private set; }
    public int[] AwayInnings { get; } = new int[12];
    public int[] HomeInnings { get; } = new int[12];
    public bool[] Bases { get; } = new bool[3];
    public int[] BaseRunners { get; } = [-1,-1,-1];
    public int BatterSlot => Bottom ? homeBatter : awayBatter;
    public bool Finished { get; private set; }
    public string LastPlay { get; private set; } = "PLAY BALL";
    public bool FavorRookie { get; set; }
    public bool LastBattingHome { get; private set; }
    public PlayEvent? LastEvent { get; private set; }
    private int StealableBase => Bases[0]&&!Bases[1] ? 0 : Bases[1]&&!Bases[2] ? 1 : -1;


    public MatchState Capture()=>new(random.State,1,Inning,Bottom,Outs,HomeScore,AwayScore,
        (int[])HomeInnings.Clone(),(int[])AwayInnings.Clone(),(int[])BaseRunners.Clone(),
        homeBatter,awayBatter,playNumber,Finished,FavorRookie,LastBattingHome,LastPlay,LastEvent,
        new(statsSince,baselineHome,baselineAway,(PlayerStats[])homeStats.Clone(),(PlayerStats[])awayStats.Clone()),new(Pitcher(true),Pitcher(false)),new((int[])homeOrder.Clone(),(int[])awayOrder.Clone(),usedHome.Order().ToArray(),usedAway.Order().ToArray(),homeRelief,awayRelief),new(homePitching.ToArray(),awayPitching.ToArray(),CompletePitchingHistory),SurfaceVersion,WeatherVersion,Rain,ParkVersion);
    public static Match Restore(MatchState state,Fixture fixture)
    {
        if(state.ParkVersion is <0 or >1 || state.WeatherVersion is <0 or >1 || state.Rain is {} weather&&(state.WeatherVersion==0||!state.Finished||!ClubRegions.Get(fixture.Home.Id).Outdoor||!double.IsFinite(weather.Seconds)||weather.Seconds is <0 or >32||weather.Official!=RainRules.CompletedFive(state.Inning)) || state.SurfaceVersion is <0 or >1 || state.RandomVersion!=1 || state.RandomState==0 || state.Inning is <1 or >12 ||
            state.Outs is <0 or >2 || state.HomeBatter is <0 or >8 || state.AwayBatter is <0 or >8 ||
            state.HomeScore<0 || state.AwayScore<0 || state.PlayNumber<0 ||
            state.HomeInnings is null || state.AwayInnings is null || !new[]{9,12}.Contains(state.HomeInnings.Length) || state.AwayInnings.Length!=state.HomeInnings.Length || state.Inning>state.HomeInnings.Length || state.BaseRunners?.Length!=3 ||
            state.HomeInnings.Any(x=>x<0) || state.AwayInnings.Any(x=>x<0) ||
            state.HomeInnings.Sum(x=>(long)x)!=state.HomeScore || state.AwayInnings.Sum(x=>(long)x)!=state.AwayScore ||
            state.BaseRunners.Any(x=>x is <-1 or >8) ||
            state.BaseRunners.Where(x=>x>=0).Distinct().Count()!=state.BaseRunners.Count(x=>x>=0) ||
            (state.Finished && state.Rain is null && (state.Inning<9 || !state.Bottom)))
            throw new InvalidDataException("Invalid match state.");
        var result=new Match(7,fixture);
        result.ParkVersion=state.ParkVersion;result.WeatherVersion=state.WeatherVersion;result.Rain=state.Rain;result.SurfaceVersion=state.SurfaceVersion;result.random.State=state.RandomState;result.Inning=state.Inning;result.Bottom=state.Bottom;
        result.Outs=state.Outs;result.HomeScore=state.HomeScore;result.AwayScore=state.AwayScore;
        state.HomeInnings.CopyTo(result.HomeInnings,0);state.AwayInnings.CopyTo(result.AwayInnings,0);
        state.BaseRunners.CopyTo(result.BaseRunners,0);
        for(var i=0;i<3;i++)result.Bases[i]=result.BaseRunners[i]>=0;
        result.homeBatter=state.HomeBatter;result.awayBatter=state.AwayBatter;result.playNumber=state.PlayNumber;
        result.Finished=state.Finished;result.FavorRookie=state.FavorRookie;
        result.LastBattingHome=state.LastBattingHome;result.LastPlay=state.LastPlay;
        result.LastEvent=state.LastEvent;
        if(state.Rosters is {} rosters){
            if(rosters.Home is null||rosters.Away is null)throw new InvalidDataException("Missing lineup.");
            ValidateOrder(rosters.Home);ValidateOrder(rosters.Away);
            if(rosters.UsedHome is null||rosters.UsedAway is null||rosters.HomeRelief is <0 or >2||rosters.AwayRelief is <0 or >2||
                rosters.UsedHome.Concat(rosters.UsedAway).Any(i=>i<0||i>=PlayerDirectory.Count)||
                rosters.UsedHome.Distinct().Count()!=rosters.UsedHome.Length||rosters.UsedAway.Distinct().Count()!=rosters.UsedAway.Length||
                rosters.Home.Except(rosters.UsedHome).Any()||rosters.Away.Except(rosters.UsedAway).Any())throw new InvalidDataException("Invalid used roster.");
            rosters.Home.CopyTo(result.homeOrder,0);rosters.Away.CopyTo(result.awayOrder,0);
            result.usedHome.Clear();result.usedHome.UnionWith(rosters.UsedHome);result.usedAway.Clear();result.usedAway.UnionWith(rosters.UsedAway);
            result.homeRelief=rosters.HomeRelief;result.awayRelief=rosters.AwayRelief;
        }else{
            var pitchers=state.Pitchers??new PitcherState();
            if(!new[]{0,9,10}.Contains(pitchers.Home)||!new[]{0,9,10}.Contains(pitchers.Away))throw new InvalidDataException("Invalid legacy pitcher identity.");
            result.homeOrder[0]=pitchers.Home;result.awayOrder[0]=pitchers.Away;
            result.homeRelief=pitchers.Home==0?0:pitchers.Home==9?1:2;result.awayRelief=pitchers.Away==0?0:pitchers.Away==9?1:2;
            result.usedHome.UnionWith(Enumerable.Range(0,pitchers.Home==0?9:pitchers.Home+1));result.usedAway.UnionWith(Enumerable.Range(0,pitchers.Away==0?9:pitchers.Away+1));
        }
        if(state.Pitching is {} history){
            if(history.Home is null||history.Away is null||history.Home.Length>PlayerDirectory.Count||history.Away.Length>PlayerDirectory.Count||
                history.Home.Distinct().Count()!=history.Home.Length||history.Away.Distinct().Count()!=history.Away.Length||
                history.Home.Any(i=>!result.usedHome.Contains(i))||history.Away.Any(i=>!result.usedAway.Contains(i)))throw new InvalidDataException("Invalid pitching history.");
            result.homePitching.AddRange(history.Home);result.awayPitching.AddRange(history.Away);result.CompletePitchingHistory=history.Complete;
        }else result.CompletePitchingHistory=state.PlayNumber==0&&!state.Finished;
        if(!new[]{"PLAY BALL","OUT","SINGLE","DOUBLE","HOME RUN","STEAL","CAUGHT STEALING","FULL TIME","PITCHING CHANGE","FOUL FLY"}.Contains(state.LastPlay))
            throw new InvalidDataException("Unknown saved play.");
        if(state.LastEvent is {} p)
        {
            if(!Enum.IsDefined(p.Kind) || p.Number!=state.PlayNumber || p.Inning is <1 or >12 ||
                p.BatterSlot is <0 or >8 || p.OutsBefore is <0 or >2 ||
                p.BeforeRunners?.Length!=3 || p.AfterRunners?.Length!=3 || p.Movements is null || p.Movements.Count>4 ||
                p.BeforeRunners.Concat(p.AfterRunners).Any(x=>x is <-1 or >8) ||
                p.Movements.Any(m=>m.Slot is <0 or >8 || m.From is <0 or >3 || m.To<m.From || m.To>4) ||
                p.AwayScoreBefore<0 || p.HomeScoreBefore<0 || p.AwayScoreBefore>state.AwayScore || p.HomeScoreBefore>state.HomeScore)
                throw new InvalidDataException("Invalid saved animation event.");
            if(p.Timing is {} timing){
                if(p.Change is not null||p.FoulCatch is not null||p.Kind is PlayKind.Steal or PlayKind.CaughtStealing)throw new InvalidDataException("Unexpected timing metadata.");
                TimingRules.Validate(timing);
            }
            if(p.Spin is {} spin){if(p.Timing is null||p.Kind is not (PlayKind.GroundOut or PlayKind.FlyOut or PlayKind.Single or PlayKind.Double or PlayKind.HomeRun))throw new InvalidDataException("Unexpected batted spin.");SpinRules.Validate(spin);}
            if(p.FoulCatch is {} foul){if(state.ParkVersion==0||p.GroundBall is not null)throw new InvalidDataException("Unexpected foul catch rules.");FoulCatchRules.Validate(foul,fixture.Home.Id,p.Kind);}
            if(p.GroundBall is {} ground){if(state.SurfaceVersion==0)throw new InvalidDataException("Legacy match contains new surface rules.");GroundBallTrajectory.Validate(ground,fixture.Home.Id,p.Kind);}
            if(p.Kind==PlayKind.PitchingChange){
                var c=p.Change;
                if(c is null || c.Home==p.BattingHome || (c.Outgoing<0||c.Outgoing>=PlayerDirectory.Count||c.Incoming<0||c.Incoming>=PlayerDirectory.Count||c.Outgoing==c.Incoming) ||
                    result.Pitcher(c.Home)!=c.Incoming || p.Movements.Count!=0 || p.HalfEnded || p.GameEnded)
                    throw new InvalidDataException("Invalid pitching change.");
            }else if(p.Change is not null)throw new InvalidDataException("Unexpected pitching change metadata.");
        }
        else if(state.PlayNumber!=0)throw new InvalidDataException("Missing saved play.");
        if(state.Statistics is {} stats)
        {
            if(stats.Home is null||stats.Away is null||!new[]{9,11,PlayerDirectory.Count}.Contains(stats.Home.Length)||stats.Away.Length!=stats.Home.Length||stats.SincePlayNumber<0||stats.SincePlayNumber>state.PlayNumber||
                stats.BaselineHomeScore<0||stats.BaselineAwayScore<0||
                stats.Home.Concat(stats.Away).Any(p=>p is null||p.PlateAppearances<0||p.Hits<0||p.Hits>p.PlateAppearances||p.Runs<0||p.Steals<0)||
                stats.Home.Sum(p=>(long)p.Runs)+stats.BaselineHomeScore!=state.HomeScore||
                stats.Away.Sum(p=>(long)p.Runs)+stats.BaselineAwayScore!=state.AwayScore)
                throw new InvalidDataException("Invalid player statistics.");
            stats.Home.CopyTo(result.homeStats,0);stats.Away.CopyTo(result.awayStats,0);
            result.statsSince=stats.SincePlayNumber;result.baselineHome=stats.BaselineHomeScore;result.baselineAway=stats.BaselineAwayScore;
        }
        else {result.statsSince=state.PlayNumber;result.baselineHome=state.HomeScore;result.baselineAway=state.AwayScore;}
        return result;
    }
    public void Advance()
    {
        if(Finished)return;
        var defendingHome=!Bottom;
        var relief=defendingHome?homeRelief:awayRelief;
        if(Outs==0 && !Bases.Any(b=>b) && (relief==0&&Inning>=4 || relief==1&&Inning>=7)){
            if(ChangePitcher(defendingHome))return;
        }
        if(StealableBase>=0 && random.NextDouble()<.13)
        {
            Resolve(random.NextDouble()<.76?PlayKind.Steal:PlayKind.CaughtStealing);return;
        }
        var rookie=FavorRookie && Fixture.ContainsMoon && Bottom==Fixture.MoonAtHome;
        var roll=random.NextDouble();
        var kind=roll<(rookie ? .66 : .64)
            ? roll<.27?PlayKind.GroundOut:roll<.48?PlayKind.FlyOut:PlayKind.Strikeout
            : roll>(rookie ? .93 : .96)?PlayKind.HomeRun:roll>.88?PlayKind.Double:PlayKind.Single;
        var foul=ParkVersion==0?null:FoulCatchGenerator.Create(kind,Fixture.Home.Id,playNumber+1,random);
        if(foul is not null){Resolve(PlayKind.FlyOut,foul:foul);return;}
        var surface=SurfaceVersion==0?new GroundBallResult(kind,null):GroundBallGenerator.Create(kind,Fixture.Home.Id,playNumber+1,random);
        Resolve(surface.Kind,surface.Path);
        var timing=PitchTimingGenerator.Create(this,LastEvent!,random.State);
        var offense=LastEvent!.BattingHome?Fixture.Home:Fixture.Away;
        var contact=LastEvent.Kind is PlayKind.GroundOut or PlayKind.FlyOut or PlayKind.Single or PlayKind.Double or PlayKind.HomeRun;
        LastEvent=LastEvent with{Timing=timing,Spin=contact?SpinRules.Create(SpinRules.Profile(offense.Id,PlayerIndex(LastEvent.BattingHome,LastEvent.BatterSlot)),random.State^(uint)LastEvent.Number*2246822519u,timing.LeftBatting):null};
    }
    // Deterministic fixtures for motion/rules checks; never called by normal input.
    internal void ResolveForCheck(PlayKind kind,GroundBallPath? ground=null,FoulCatchPath? foul=null)
    {
        if(Finished)throw new InvalidOperationException("Cannot resolve a finished match.");
        if(kind==PlayKind.PitchingChange){if(!ChangePitcher(!Bottom))throw new InvalidOperationException("No relief player available.");return;}
        if((kind is PlayKind.Steal or PlayKind.CaughtStealing) && StealableBase<0)
            throw new InvalidOperationException("No legal runner can steal.");
        if(foul is not null)FoulCatchRules.Validate(foul,Fixture.Home.Id,kind);if(ground is not null)GroundBallTrajectory.Validate(ground,Fixture.Home.Id,kind);Resolve(kind,ground,foul);
    }
    private bool ChangePitcher(bool home)
    {
        if(Bases.Any(b=>b))throw new InvalidOperationException("Runners remain.");
        var outgoing=Pitcher(home);var order=home?homeOrder:awayOrder;var used=home?usedHome:usedAway;
        var priority=Inning>=7?new[]{10,9,11,12,13,14,15}:new[]{9,10,11,12,13,14,15};
        var incoming=priority.FirstOrDefault(i=>!used.Contains(i),-1);
        var stage=home?homeRelief:awayRelief;stage=Math.Max(stage+1,Inning>=7?2:1);
        if(home)homeRelief=Math.Min(2,stage);else awayRelief=Math.Min(2,stage);
        if(incoming<0)return false;
        order[0]=incoming;used.Add(incoming);
        LastPlay="PITCHING CHANGE";LastBattingHome=Bottom;
        LastEvent=new(++playNumber,PlayKind.PitchingChange,Bottom,Inning,Outs,BatterSlot,
            (int[])BaseRunners.Clone(),(int[])BaseRunners.Clone(),[],false,false,AwayScore,HomeScore,new(home,outgoing,incoming));
        return true;
    }
    private void Resolve(PlayKind kind,GroundBallPath? ground=null,FoulCatchPath? foul=null)
    {
        var pitching=Bottom?awayPitching:homePitching;var pitcher=Pitcher(!Bottom);if(!pitching.Contains(pitcher))pitching.Add(pitcher);
        for(var i=0;i<3;i++)
        {
            if(!Bases[i])BaseRunners[i]=-1;
            else if(BaseRunners[i]<0)BaseRunners[i]=(BatterSlot+6+i)%9; // legacy inspection fixtures
        }
        var before=(int[])BaseRunners.Clone();
        var battingHome=Bottom;var inning=Inning;var outs=Outs;var batter=BatterSlot;
        var awayScore=AwayScore;var homeScore=HomeScore;
        LastBattingHome=battingHome;
        List<RunnerMove> movements=[];
        var runs=0;
        if(kind is PlayKind.Steal or PlayKind.CaughtStealing)
        {
            var source=StealableBase;var runner=BaseRunners[source];
            movements.Add(new(runner,source+1,source+2,kind==PlayKind.CaughtStealing));
            BaseRunners[source]=-1;
            if(kind==PlayKind.Steal)BaseRunners[source+1]=runner;else Outs++;
            LastPlay=kind==PlayKind.Steal?"STEAL":"CAUGHT STEALING";
        }
        else
        {
            if(kind is PlayKind.Single or PlayKind.Double or PlayKind.HomeRun)
            {
                var steps=kind==PlayKind.HomeRun?4:kind==PlayKind.Double?2:1;
                for(var i=2;i>=0;i--)
                {
                    if(BaseRunners[i]<0)continue;
                    var runner=BaseRunners[i];BaseRunners[i]=-1;
                    var target=i+1+steps;
                    movements.Add(new(runner,i+1,Math.Min(4,target)));
                    if(target>=4)runs++;else BaseRunners[target-1]=runner;
                }
                movements.Add(new(batter,0,steps));
                if(steps==4)runs++;else BaseRunners[steps-1]=batter;
                LastPlay=kind==PlayKind.HomeRun?"HOME RUN":kind==PlayKind.Double?"DOUBLE":"SINGLE";
            }
            else
            {
                Outs++;LastPlay="OUT";
                movements.Add(new(batter,0,kind==PlayKind.Strikeout?0:1,true));
            }
            if(battingHome)homeBatter=(homeBatter+1)%9;else awayBatter=(awayBatter+1)%9;
        }
        var lines=battingHome?homeStats:awayStats;
        if(kind is not (PlayKind.Steal or PlayKind.CaughtStealing))
        {
            var player=PlayerIndex(battingHome,batter);var line=lines[player];
            lines[player]=line with{PlateAppearances=line.PlateAppearances+1,
                Hits=line.Hits+(kind is PlayKind.Single or PlayKind.Double or PlayKind.HomeRun?1:0)};
        }
        foreach(var movement in movements)
            if(movement.To==4&&!movement.Out){var player=PlayerIndex(battingHome,movement.Slot);var line=lines[player];lines[player]=line with{Runs=line.Runs+1};}
        if(kind==PlayKind.Steal){var slot=PlayerIndex(battingHome,movements[0].Slot);var line=lines[slot];lines[slot]=line with{Steals=line.Steals+1};}
        if(battingHome){HomeScore+=runs;HomeInnings[inning-1]+=runs;}
        else{AwayScore+=runs;AwayInnings[inning-1]+=runs;}
        for(var i=0;i<3;i++)Bases[i]=BaseRunners[i]>=0;
        var after=(int[])BaseRunners.Clone();
        var halfEnded=Outs>=3;
        if(halfEnded)
        {
            Outs=0;Array.Clear(Bases);Array.Fill(BaseRunners,-1);
            if(battingHome&&inning>=9&&(HomeScore!=AwayScore||inning==12)){Finished=true;LastPlay="FULL TIME";}
            else{if(battingHome)Inning++;Bottom=!Bottom;
                if(Inning>=10){var next=BatterSlot;BaseRunners[0]=(next+8)%9;BaseRunners[1]=(next+7)%9;Bases[0]=Bases[1]=true;}}
        }
        LastEvent=new(++playNumber,kind,battingHome,inning,outs,batter,before,after,
            movements.AsReadOnly(),halfEnded,Finished,awayScore,homeScore,GroundBall:ground,FoulCatch:foul);
        if(foul is not null&&!Finished)LastPlay="FOUL FLY";
    }
}
