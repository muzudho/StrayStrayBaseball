using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace StrayStrayBaseball.Text;

// Shared by the game and build-time validation. Font files are supplied by Windows.
public sealed class WindowsFontRasterizer
{
    public const string FamilyName = "Meiryo";

    private static Font CreateFont(int pixelHeight)
    {
        var font = new Font(FamilyName, pixelHeight, FontStyle.Bold, GraphicsUnit.Pixel);
        if (!string.Equals(font.FontFamily.GetName(0x0409), FamilyName, StringComparison.OrdinalIgnoreCase))
        {
            font.Dispose();
            throw new InvalidOperationException($"Japanese font '{FamilyName}' is unavailable. Install the Windows Japanese supplemental fonts.");
        }
        return font;
    }

    public byte[] Rasterize(string text, int pixelHeight)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        using var font = CreateFont(pixelHeight);
        using var probe = new Bitmap(1, 1);
        using var measuring = Graphics.FromImage(probe);
        using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        var size = measuring.MeasureString(text, font, int.MaxValue, format);
        using var bitmap = new Bitmap(Math.Max(1, (int)Math.Ceiling(size.Width) + 4),
            Math.Max(1, (int)Math.Ceiling(font.GetHeight(measuring)) + 4), PixelFormat.Format32bppArgb);
        using (var drawing = Graphics.FromImage(bitmap))
        {
            drawing.Clear(Color.Transparent);
            drawing.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            drawing.DrawString(text, font, Brushes.White, new PointF(2, 2), format);
        }
        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }

    // Static UI text is BMP. Runtime rasterization remains separate from this coverage check.
    public IReadOnlyList<char> MissingCharacters(string text)
    {
        using var font = CreateFont(24);
        using var bitmap = new Bitmap(1, 1);
        using var graphics = Graphics.FromImage(bitmap);
        var hdc = graphics.GetHdc();
        var hfont = font.ToHfont();
        var oldFont = SelectObject(hdc, hfont);
        try
        {
            var characters = new string(text.Where(c => !char.IsWhiteSpace(c)).Distinct().ToArray());
            if (characters.Length == 0) return [];
            var glyphs = new ushort[characters.Length];
            if (GetGlyphIndices(hdc, characters, characters.Length, glyphs, 1) == uint.MaxValue)
                throw new InvalidOperationException("Cannot inspect Japanese font glyphs.");
            return characters.Where((c, i) => char.IsSurrogate(c) || glyphs[i] == ushort.MaxValue).ToArray();
        }
        finally
        {
            SelectObject(hdc, oldFont);
            DeleteObject(hfont);
            graphics.ReleaseHdc(hdc);
        }
    }

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetGlyphIndicesW")]
    private static extern uint GetGlyphIndices(IntPtr hdc, string text, int count, [Out] ushort[] glyphs, uint flags);
    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr value);
    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr value);
}
