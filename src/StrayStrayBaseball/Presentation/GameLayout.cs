using Microsoft.Xna.Framework;

namespace StrayStrayBaseball.Presentation;

public static class GameLayout
{
    public const int ReferenceWidth = 1920, ReferenceHeight = 1080;
    public const int RenderWidth = 960, RenderHeight = 540;
    public static Rectangle UpperHalf => new(0, 0, RenderWidth, RenderHeight / 2);
    public static Rectangle LowerHalf => new(0, RenderHeight / 2, RenderWidth, RenderHeight / 2);
    public static Rectangle Scoreboard => new(0, LowerHalf.Top, RenderWidth, LowerHalf.Height / 5);
    public static Rectangle StoryArea => new(0, Scoreboard.Bottom, RenderWidth, LowerHalf.Height - Scoreboard.Height);

    public static Rectangle Fit(int width, int height)
    {
        if (width <= 0 || height <= 0) return Rectangle.Empty;
        int w, h;
        if ((long)width * 9 <= (long)height * 16)
        { w = width; h = Math.Max(1, (int)((long)width * 9 / 16)); }
        else
        { h = height; w = Math.Max(1, (int)((long)height * 16 / 9)); }
        return new((width - w) / 2, (height - h) / 2, w, h);
    }
}
