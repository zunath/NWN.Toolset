// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json;

namespace Nwn.Toolset.Avalonia.Localization;

/// <summary>Complete host-replaceable text for the tile inspector.</summary>
public sealed class TileInspectorTexts
{
    private const string ResourceName = "Nwn.Toolset.Avalonia.Localization.TileInspectorEnglish.json";
    private readonly IReadOnlyDictionary<TileInspectorStringId, string> _values;

    public static TileInspectorTexts English { get; } = LoadEnglish();

    public TileInspectorTexts(IReadOnlyDictionary<TileInspectorStringId, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var ids = Enum.GetValues<TileInspectorStringId>();
        if (values.Count != ids.Length || ids.Any(id => !values.ContainsKey(id)))
            throw new ArgumentException("The tile-inspector catalog does not match its typed IDs.", nameof(values));
        _values = new Dictionary<TileInspectorStringId, string>(values);
    }

    public string Get(TileInspectorStringId id, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, _values[id], args);

    private static TileInspectorTexts LoadEnglish()
    {
        using var stream = typeof(TileInspectorTexts).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException("The tile-inspector string catalog is missing.");
        var values = JsonSerializer.Deserialize<Dictionary<TileInspectorStringId, string>>(stream)
            ?? throw new InvalidOperationException("The tile-inspector string catalog is null.");
        return new(values);
    }
}
