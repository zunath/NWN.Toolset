using System.Globalization;
using Avalonia.Media;
using Nwn.Formats.TwoDa;

namespace Nwn.Toolset.Avalonia.Areas.Tiles;

/// <summary>
/// Builds the light colour choices from a parsed lightcolor.2da. The swatch uses the toolset
/// columns (TOOLSETRED/GREEN/BLUE, 0 to 1) the Aurora toolset shows, falling back to RED/GREEN/BLUE
/// (in-game intensities, up to 2) scaled into range when a table lacks them.
/// </summary>
public sealed class TwoDaTileLightColorSource : ITileLightColorSource
{
    private readonly IReadOnlyList<TileLightColor> _colors;

    public TwoDaTileLightColorSource(TwoDaTable lightColors)
    {
        ArgumentNullException.ThrowIfNull(lightColors);
        var hasToolset = new[] { "TOOLSETRED", "TOOLSETGREEN", "TOOLSETBLUE" }.All(Has(lightColors));
        var red = hasToolset ? "TOOLSETRED" : "RED";
        var green = hasToolset ? "TOOLSETGREEN" : "GREEN";
        var blue = hasToolset ? "TOOLSETBLUE" : "BLUE";
        var scale = hasToolset ? 1.0 : 0.5;
        var colors = new List<TileLightColor>(lightColors.Rows.Count);
        for (var index = 0; index < lightColors.Rows.Count; index++)
        {
            var label = Has(lightColors)("LABEL") ? lightColors.GetValue(index, "LABEL") : null;
            colors.Add(new TileLightColor(
                index,
                string.IsNullOrWhiteSpace(label) ? index.ToString(CultureInfo.InvariantCulture) : label,
                Color.FromRgb(
                    Channel(lightColors, index, red, scale),
                    Channel(lightColors, index, green, scale),
                    Channel(lightColors, index, blue, scale))));
        }
        _colors = colors;
    }

    public IReadOnlyList<TileLightColor> GetColors() => _colors;

    private static Func<string, bool> Has(TwoDaTable table) => name =>
        table.Columns.Any(column => string.Equals(column, name, StringComparison.OrdinalIgnoreCase));

    private static byte Channel(TwoDaTable table, int row, string column, double scale)
    {
        var text = Has(table)(column) ? table.GetValue(row, column) : null;
        var value = double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0.0;
        return (byte)Math.Round(Math.Clamp(value * scale, 0.0, 1.0) * 255.0);
    }
}
