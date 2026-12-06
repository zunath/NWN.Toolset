using Avalonia.Media;

namespace Nwn.Toolset.Avalonia.Areas.Tiles;

/// <summary>One light colour a tile's light slot can take: its lightcolor.2da row, name and swatch colour.</summary>
public sealed record TileLightColor(int Id, string Label, Color Color);
