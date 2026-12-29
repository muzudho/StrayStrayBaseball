namespace StrayStrayBaseball;

public enum PlayKind { GroundOut, FlyOut, Strikeout, Single, Double, HomeRun, Steal, CaughtStealing, PitchingChange }
// Bases in a movement: 0=home/batter, 1..3=bases, 4=run scored.
public sealed record RunnerMove(int Slot,int From,int To,bool Out=false);
public sealed record PlayEvent(int Number,PlayKind Kind,bool BattingHome,int Inning,int OutsBefore,
    int BatterSlot,int[] BeforeRunners,int[] AfterRunners,IReadOnlyList<RunnerMove> Movements,
    bool HalfEnded,bool GameEnded,int AwayScoreBefore,int HomeScoreBefore,PitchingChange? Change=null,GroundBallPath? GroundBall=null,FoulCatchPath? FoulCatch=null,PitchTiming? Timing=null,BattedSpin? Spin=null);
