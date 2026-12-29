namespace StrayStrayBaseball.Persistence;
public sealed record MatchState(uint RandomState,int RandomVersion,int Inning,bool Bottom,int Outs,
    int HomeScore,int AwayScore,int[] HomeInnings,int[] AwayInnings,int[] BaseRunners,
    int HomeBatter,int AwayBatter,int PlayNumber,bool Finished,bool FavorRookie,
    bool LastBattingHome,string LastPlay,PlayEvent? LastEvent,RosterStatistics? Statistics=null,PitcherState? Pitchers=null);

// Small deterministic game-only generator with explicitly persisted state.
internal sealed class MatchRandom(uint seed)
{
    public uint State {get;set;}=seed==0?0x9E3779B9u:seed;
    public double NextDouble(){var x=State;x^=x<<13;x^=x>>17;x^=x<<5;State=x;return x/4294967296d;}
}
