namespace Nwn.Toolset.Avalonia.Areas.Tiles;

/// <summary>Supplies the light colours the tile inspector offers, in lightcolor.2da row order.</summary>
public interface ITileLightColorSource
{
    /// <summary>Every choosable colour; ids are the values stored in the tile's light fields.</summary>
    IReadOnlyList<TileLightColor> GetColors();
}
