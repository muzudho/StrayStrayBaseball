using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StrayStrayBaseball.Presentation;

public sealed class NightSkyBackdrop : IDisposable
{
    private readonly Texture2D gradient;
    private readonly (float X, float Y, int Size, Color Color)[] stars;
    public NightSkyBackdrop(GraphicsDevice graphics)
    {
        gradient = new Texture2D(graphics, 1, 128);
        var pixels = new Color[128];
        for (var y = 0; y < pixels.Length; y++)
            pixels[y] = Color.Lerp(new(5, 9, 26), new(27, 31, 63), y / 127f);
        gradient.SetData(pixels);
        // A separate seed leaves baseball outcomes untouched.
        var random = new Random(241228);
        stars = new (float, float, int, Color)[340];
        for (var i = 0; i < stars.Length; i++)
            stars[i] = (random.NextSingle(), random.NextSingle(), i % 17 == 0 ? 2 : 1,
                Color.Lerp(new(132, 167, 220), new(255, 231, 184), random.NextSingle()) * (.4f + random.NextSingle() * .5f));
    }

    public void Draw(SpriteBatch batch, Texture2D pixel, int width, int height, Rectangle game)
    {
        if (game.Width == width && game.Height == height) return;
        batch.Draw(gradient, new Rectangle(0, 0, width, height), Color.White);
        for (var i = 0; i < stars.Length; i++)
        {
            var star = stars[i];
            var x = (int)(star.X * width); var y = (int)(star.Y * height);
            if (game.Contains(x, y)) continue;
            batch.Draw(pixel, new Rectangle(x, y, star.Size, star.Size), star.Color);
            if (star.Size == 2)
            {
                batch.Draw(pixel, new Rectangle(x - 2, y, 6, 1), star.Color * .4f);
                batch.Draw(pixel, new Rectangle(x, y - 2, 1, 6), star.Color * .4f);
            }
        }
    }
    public void Dispose() => gradient.Dispose();
}
