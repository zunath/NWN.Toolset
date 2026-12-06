namespace Nwn.Authoring.Areas.Editing;

/// <summary>
/// The per-cell values the tile inspector shows: placement, base height and the lighting and
/// animation slots the Aurora toolset exposes. Light slots are indexes into lightcolor.2da.
/// </summary>
public readonly record struct AreaTileValues(
    int TileId,
    int Orientation,
    int HeightLevel,
    int MainLight1,
    int MainLight2,
    int SourceLight1,
    int SourceLight2,
    bool AnimationLoop1,
    bool AnimationLoop2,
    bool AnimationLoop3);
