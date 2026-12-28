using StrayStrayBaseball.Persistence;
namespace StrayStrayBaseball;

public enum PlayKind { GroundOut, FlyOut, Strikeout, Single, Double, HomeRun, Steal, CaughtStealing }
// Bases in a movement: 0=home/batter, 1..3=bases, 4=run scored.
public sealed record RunnerMove(int Slot,int From,int To,bool Out=false);
public sealed record PlayEvent(int Number,PlayKind Kind,bool BattingHome,int Inning,int OutsBefore,
    int BatterSlot,int[] BeforeRunners,int[] AfterRunners,IReadOnlyList<RunnerMove> Movements,
    bool HalfEnded,bool GameEnded,int AwayScoreBefore,int HomeScoreBefore);

// Simplified rules model. It emits independent play snapshots for presentation to replay.
public sealed class Match(int seed, Fixture? fixture = null)
{
    public Fixture Fixture { get; } = fixture ?? SeriesSchedule.At(0);
    private readonly MatchRandom random = new(unchecked((uint)seed));
    private int homeBatter,awayBatter,playNumber;
    public int Inning { get; private set; } = 1;
    public bool Bottom { get; private set; }
    public int Outs { get; private set; }
    public int HomeScore { get; private set; }
    public int AwayScore { get; private set; }
    public int[] AwayInnings { get; } = new int[9];
    public int[] HomeInnings { get; } = new int[9];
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
        homeBatter,awayBatter,playNumber,Finished,FavorRookie,LastBattingHome,LastPlay,LastEvent);
    public static Match Restore(MatchState state,Fixture fixture)
    {
        if(state.RandomVersion!=1 || state.RandomState==0 || state.Inning is <1 or >9 ||
            state.Outs is <0 or >2 || state.HomeBatter is <0 or >8 || state.AwayBatter is <0 or >8 ||
            state.HomeScore<0 || state.AwayScore<0 || state.PlayNumber<0 ||
            state.HomeInnings?.Length!=9 || state.AwayInnings?.Length!=9 || state.BaseRunners?.Length!=3 ||
            state.HomeInnings.Any(x=>x<0) || state.AwayInnings.Any(x=>x<0) ||
            state.HomeInnings.Sum(x=>(long)x)!=state.HomeScore || state.AwayInnings.Sum(x=>(long)x)!=state.AwayScore ||
            state.BaseRunners.Any(x=>x is <-1 or >8) ||
            state.BaseRunners.Where(x=>x>=0).Distinct().Count()!=state.BaseRunners.Count(x=>x>=0) ||
            (state.Finished && (state.Inning!=9 || !state.Bottom)))
            throw new InvalidDataException("Invalid match state.");
        var result=new Match(7,fixture);
        result.random.State=state.RandomState;result.Inning=state.Inning;result.Bottom=state.Bottom;
        result.Outs=state.Outs;result.HomeScore=state.HomeScore;result.AwayScore=state.AwayScore;
        state.HomeInnings.CopyTo(result.HomeInnings,0);state.AwayInnings.CopyTo(result.AwayInnings,0);
        state.BaseRunners.CopyTo(result.BaseRunners,0);
        for(var i=0;i<3;i++)result.Bases[i]=result.BaseRunners[i]>=0;
        result.homeBatter=state.HomeBatter;result.awayBatter=state.AwayBatter;result.playNumber=state.PlayNumber;
        result.Finished=state.Finished;result.FavorRookie=state.FavorRookie;
        result.LastBattingHome=state.LastBattingHome;result.LastPlay=state.LastPlay;
        result.LastEvent=state.LastEvent;
        if(!new[]{"PLAY BALL","OUT","SINGLE","DOUBLE","HOME RUN","STEAL","CAUGHT STEALING","FULL TIME"}.Contains(state.LastPlay))
            throw new InvalidDataException("Unknown saved play.");
        if(state.LastEvent is {} p)
        {
            if(!Enum.IsDefined(p.Kind) || p.Number!=state.PlayNumber || p.Inning is <1 or >9 ||
                p.BatterSlot is <0 or >8 || p.OutsBefore is <0 or >2 ||
                p.BeforeRunners?.Length!=3 || p.AfterRunners?.Length!=3 || p.Movements is null || p.Movements.Count>4 ||
                p.BeforeRunners.Concat(p.AfterRunners).Any(x=>x is <-1 or >8) ||
                p.Movements.Any(m=>m.Slot is <0 or >8 || m.From is <0 or >3 || m.To<m.From || m.To>4) ||
                p.AwayScoreBefore<0 || p.HomeScoreBefore<0 || p.AwayScoreBefore>state.AwayScore || p.HomeScoreBefore>state.HomeScore)
                throw new InvalidDataException("Invalid saved animation event.");
        }
        else if(state.PlayNumber!=0)throw new InvalidDataException("Missing saved play.");
        return result;
    }
    public void Advance()
    {
        if(Finished)return;
        if(StealableBase>=0 && random.NextDouble()<.13)
        {
            Resolve(random.NextDouble()<.76?PlayKind.Steal:PlayKind.CaughtStealing);return;
        }
        var rookie=FavorRookie && Bottom==Fixture.MoonAtHome;
        var roll=random.NextDouble();
        var kind=roll<(rookie ? .66 : .64)
            ? roll<.27?PlayKind.GroundOut:roll<.48?PlayKind.FlyOut:PlayKind.Strikeout
            : roll>(rookie ? .93 : .96)?PlayKind.HomeRun:roll>.88?PlayKind.Double:PlayKind.Single;
        Resolve(kind);
    }
    // Deterministic fixtures for motion/rules checks; never called by normal input.
    internal void ResolveForCheck(PlayKind kind)
    {
        if(Finished)throw new InvalidOperationException("Cannot resolve a finished match.");
        if((kind is PlayKind.Steal or PlayKind.CaughtStealing) && StealableBase<0)
            throw new InvalidOperationException("No legal runner can steal.");
        Resolve(kind);
    }
    private void Resolve(PlayKind kind)
    {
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
        if(battingHome){HomeScore+=runs;HomeInnings[inning-1]+=runs;}
        else{AwayScore+=runs;AwayInnings[inning-1]+=runs;}
        for(var i=0;i<3;i++)Bases[i]=BaseRunners[i]>=0;
        var after=(int[])BaseRunners.Clone();
        var halfEnded=Outs>=3;
        if(halfEnded)
        {
            Outs=0;Array.Clear(Bases);Array.Fill(BaseRunners,-1);
            if(battingHome&&inning==9){Finished=true;LastPlay="FULL TIME";}
            else{if(battingHome)Inning++;Bottom=!Bottom;}
        }
        LastEvent=new(++playNumber,kind,battingHome,inning,outs,batter,before,after,
            movements.AsReadOnly(),halfEnded,Finished,awayScore,homeScore);
    }
}
