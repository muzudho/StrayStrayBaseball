namespace StrayStrayBaseball.Persistence;
public sealed record MatchState(uint RandomState,int RandomVersion,int Inning,bool Bottom,int Outs,
    int HomeScore,int AwayScore,int[] HomeInnings,int[] AwayInnings,int[] BaseRunners,
    int HomeBatter,int AwayBatter,int PlayNumber,bool Finished,bool FavorRookie,
    bool LastBattingHome,string LastPlay,PlayEvent? LastEvent,RosterStatistics? Statistics=null,PitcherState? Pitchers=null,MatchRoster? Rosters=null,PitchingHistory? Pitching=null,int SurfaceVersion=0,int WeatherVersion=0,RainState? Rain=null,int ParkVersion=0);
