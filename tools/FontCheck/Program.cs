using System.Drawing;
using System.Text.Json;
using StrayStrayBaseball.Text;

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: FontCheck <ui.ja.json> or --self-test");
    return 2;
}
try
{
    var rasterizer = new WindowsFontRasterizer();
    if (args[0] == "--self-test")
    {
        if (!rasterizer.MissingCharacters("\u0378").Contains('\u0378'))
            throw new InvalidOperationException("Missing glyph was not detected.");
        Validate("dynamic-name", "八百屋の店長・未来人・塾帰りの男の子", rasterizer);
        Console.WriteLine("FontCheck self-test PASS: missing glyph rejected; runtime Japanese names rasterized.");
        return 0;
    }
    var messages = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(args[0]))
        ?? throw new InvalidDataException("UI message catalog is missing.");
    if (messages.Count == 0) throw new InvalidDataException("UI message catalog is empty.");
    foreach (var (key, message) in messages) Validate(key, message, rasterizer);
    Console.WriteLine($"FontCheck PASS: {messages.Count} Japanese UI messages; {WindowsFontRasterizer.FamilyName} glyph coverage and dynamic PNG generation.");
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine($"error SSBFONT001: {error.Message}");
    return 1;
}

static void Validate(string key, string message, WindowsFontRasterizer rasterizer)
{
    if (string.IsNullOrWhiteSpace(message)) throw new InvalidDataException($"Empty UI text: {key}");
    var missing = rasterizer.MissingCharacters(message);
    if (missing.Count > 0)
        throw new InvalidDataException($"{key}: missing glyphs {string.Join(", ", missing.Select(c => $"U+{(int)c:X4}"))}");
    using var stream = new MemoryStream(rasterizer.Rasterize(message, 32));
    using var bitmap = new Bitmap(stream);
    if (bitmap.Width <= 4 || bitmap.Height <= 4)
        throw new InvalidDataException($"{key}: empty generated font image.");
    var visible = false;
    for (var y = 0; y < bitmap.Height && !visible; y++)
        for (var x = 0; x < bitmap.Width && !visible; x++)
            visible = bitmap.GetPixel(x, y).A > 0;
    if (!visible) throw new InvalidDataException($"{key}: transparent generated font image.");
}
