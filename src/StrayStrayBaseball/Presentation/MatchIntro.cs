namespace StrayStrayBaseball.Presentation;

public enum IntroStep { Lilifa, Umpire, Finished }

public sealed class MatchIntro
{
    public const float CheerSeconds = 4.5f, Duration = 7;
    public float Age { get; private set; }
    public IntroStep Step => Age < CheerSeconds ? IntroStep.Lilifa : Age < Duration ? IntroStep.Umpire : IntroStep.Finished;
    public void Reset() => Age = 0;
    public void Seek(float age) => Age = Math.Clamp(age, 0, Duration);
    public void Update(float elapsed) => Seek(Age + Math.Max(0, elapsed));
    public void Advance() => Seek(Step == IntroStep.Lilifa ? CheerSeconds : Duration);
}
