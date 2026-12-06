using System.Globalization;
using System.Text.Json;

namespace Nwn.Toolset.Avalonia.Localization;

/// <summary>Complete host-replaceable text for the area inspector.</summary>
public sealed class AreaInspectorTexts
{
    private const string ResourceName = "Nwn.Toolset.Avalonia.Localization.AreaInspectorEnglish.json";
    private readonly IReadOnlyDictionary<AreaInspectorStringId, string> _values;
    public static AreaInspectorTexts English { get; } = LoadEnglish();
    public AreaInspectorTexts(IReadOnlyDictionary<AreaInspectorStringId, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var ids = Enum.GetValues<AreaInspectorStringId>();
        if (values.Count != ids.Length || ids.Any(id => !values.ContainsKey(id)))
            throw new ArgumentException("The area-inspector catalog does not match its typed IDs.", nameof(values));
        _values = new Dictionary<AreaInspectorStringId, string>(values);
    }
    public string Get(AreaInspectorStringId id, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, _values[id], args);
    private static AreaInspectorTexts LoadEnglish()
    {
        using var stream = typeof(AreaInspectorTexts).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException("The area-inspector string catalog is missing.");
        var values = JsonSerializer.Deserialize<Dictionary<AreaInspectorStringId, string>>(stream)
            ?? throw new InvalidOperationException("The area-inspector string catalog is null.");
        return new(values);
    }
}
