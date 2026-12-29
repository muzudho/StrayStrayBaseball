namespace StrayStrayBaseball.Persistence;

// Small deterministic game-only generator with explicitly persisted state.
internal sealed class MatchRandom(uint seed)
{
    public uint State {get;set;}=seed==0?0x9E3779B9u:seed;
    public double NextDouble(){var x=State;x^=x<<13;x^=x>>17;x^=x<<5;State=x;return x/4294967296d;}
}
