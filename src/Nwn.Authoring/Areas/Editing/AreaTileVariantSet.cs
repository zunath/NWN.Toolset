using Nwn.Authoring.Areas.Tiles;

namespace Nwn.Authoring.Areas.Editing;

/// <summary>
/// The tiles that can stand in for a placed tile without changing its corner terrain, heights or
/// edge crossers, each with the orientation that keeps the topology. <see cref="CurrentIndex"/> is
/// -1 when the cell has no usable tile or no tileset is available.
/// </summary>
public readonly record struct AreaTileVariantSet(IReadOnlyList<TileCandidate> Candidates, int CurrentIndex)
{
    /// <summary>No variants: the cell is empty, invalid or the tileset is unreadable.</summary>
    public static AreaTileVariantSet None { get; } = new(Array.Empty<TileCandidate>(), -1);

    /// <summary>True when there is at least one other tile to switch to.</summary>
    public bool HasAlternatives => Candidates.Count > 1;
}
