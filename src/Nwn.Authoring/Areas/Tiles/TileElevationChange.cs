namespace Nwn.Authoring.Areas.Tiles
{
    /// <summary>One cell a raise or lower rewrites: its new tile placement and its new Tile_Height.</summary>
    public readonly record struct TileElevationChange(int Col, int Row, int TileId, int Orientation, int HeightLevel);
}
