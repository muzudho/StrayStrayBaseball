using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StrayStrayBaseball.Text;

public sealed class JapaneseTextRenderer(GraphicsDevice graphics, SpriteBatch batch) : IDisposable
{
    private const int Capacity = 128;
    private readonly WindowsFontRasterizer rasterizer = new();
    private readonly Dictionary<(string Text, int Size), (Texture2D Texture, long Use)> cache = [];
    private readonly List<Texture2D> retired = [];
    private long clock;
    public int CachedCount => cache.Count;
    public int RasterizationCount { get; private set; }

    public void Draw(string text, Rectangle bounds, Color color, int size = 16)
    {
        if (string.IsNullOrWhiteSpace(text) || bounds.Width <= 0 || bounds.Height <= 0) return;
        var key = (text, size);
        if (!cache.TryGetValue(key, out var entry))
        {
            if (cache.Count == Capacity)
            {
                var oldest = cache.MinBy(pair => pair.Value.Use);
                // SpriteBatch may still hold this texture. Dispose only after End().
                retired.Add(oldest.Value.Texture);
                cache.Remove(oldest.Key);
            }
            using var stream = new MemoryStream(rasterizer.Rasterize(text, size * 2));
            var texture = Texture2D.FromStream(graphics, stream, rgba =>
            {
                for (var i = 0; i < rgba.Length; i += 4)
                {
                    var alpha = rgba[i + 3];
                    rgba[i] = (byte)(rgba[i] * alpha / 255);
                    rgba[i + 1] = (byte)(rgba[i + 1] * alpha / 255);
                    rgba[i + 2] = (byte)(rgba[i + 2] * alpha / 255);
                }
            });
            entry = (texture, 0);
            RasterizationCount++;
        }
        cache[key] = (entry.Texture, ++clock);
        var fit = Math.Min(.5f, Math.Min(bounds.Width / (float)entry.Texture.Width,
            bounds.Height / (float)entry.Texture.Height));
        var width = Math.Max(1, (int)Math.Round(entry.Texture.Width * fit));
        var height = Math.Max(1, (int)Math.Round(entry.Texture.Height * fit));
        batch.Draw(entry.Texture, new Rectangle(bounds.X, bounds.Y, width, height), color);
    }

    public void EndFrame()
    {
        foreach (var texture in retired) texture.Dispose();
        retired.Clear();
    }

    public void Dispose()
    {
        EndFrame();
        foreach (var entry in cache.Values) entry.Texture.Dispose();
        cache.Clear();
    }
}
