using System.Globalization;
using System.Text.Json;

namespace StrayStrayBaseball.Text;

public sealed class UiCatalog
{
    private readonly Dictionary<string, string> messages = JsonSerializer.Deserialize<Dictionary<string, string>>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "ui.ja.json")))
        ?? throw new InvalidDataException("Japanese UI messages are missing.");

    public string this[string key] => messages.TryGetValue(key, out var text) ? text
        : throw new InvalidDataException($"Missing UI message: {key}");
    public string Format(string key, params object[] args) => string.Format(CultureInfo.GetCultureInfo("ja-JP"), this[key], args);
}
