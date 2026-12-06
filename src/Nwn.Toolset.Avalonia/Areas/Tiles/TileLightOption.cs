using Avalonia.Media;

namespace Nwn.Toolset.Avalonia.Areas.Tiles;

/// <summary>A light colour as a picker row: its id and name with a swatch brush.</summary>
public sealed class TileLightOption
{
    public int Id { get; }

    public string Label { get; }

    /// <summary>"id - label", what the picker shows.</summary>
    public string Display { get; }

    public IBrush Swatch { get; }

    public TileLightOption(int id, string label, Color color)
    {
        Id = id;
        Label = label;
        Display = $"{id} - {label}";
        Swatch = new SolidColorBrush(color);
    }

    public TileLightOption(TileLightColor color) : this(color.Id, color.Label, color.Color)
    {
    }
}
