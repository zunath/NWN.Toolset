using Nwn.Formats.Tilesets;

namespace Nwn.Authoring.Areas.Tiles
{
    public static partial class TilePainter
    {
        /// <summary>
        /// Computes the cells that raising or lowering one grid VERTEX a level rewrites - the
        /// reference toolset's Raise/Lower brush, which works on vertices the way its terrain brush
        /// does: the vertex moves one level, and every cell sharing a moved vertex is re-solved
        /// against its new corner heights, so the ground around it becomes the tileset's cliff and
        /// slope pieces.
        /// </summary>
        /// <remarks>
        /// See <see cref="AdjustCellElevation"/> for how heights spread and how cells are chosen.
        /// A vertex ranges over 0..<paramref name="width"/> columns and 0..<paramref name="height"/>
        /// rows inclusive; rows grow north, so vertex (c, r) is the south-west corner of cell (c, r).
        /// Returns null, changing nothing, when no placed cell touches the vertex or the change is
        /// refused for any reason <see cref="AdjustCellElevation"/> gives.
        /// </remarks>
        public static IReadOnlyList<TileElevationChange>? AdjustVertexElevation(
            TilesetDefinition tileset, int width, int height,
            Func<int, int, PlacedTileState?> currentAt,
            int vertexColumn, int vertexRow, int delta,
            Func<int, int>? tileRank = null)
        {
            ArgumentNullException.ThrowIfNull(tileset);
            ArgumentNullException.ThrowIfNull(currentAt);

            if (delta == 0 || vertexColumn < 0 || vertexRow < 0 || vertexColumn > width || vertexRow > height)
                return null;

            var grid = new ElevationGrid(tileset, width, height, currentAt);
            var heights = grid.VertexHeights((vertexColumn, vertexRow));
            if (heights.Count == 0)
                return null;

            // Where the cells meeting at the vertex disagree (a tile an older tool lifted on its own),
            // a raise lifts the lowest of them and a lower brings down the highest, so every corner
            // of such a tile can settle it.
            var direction = Math.Sign(delta);
            var seed = direction > 0 ? heights.Min() + 1 : heights.Max() - 1;
            return SolveElevation(grid, new Dictionary<(int Col, int Row), int>
            {
                [(vertexColumn, vertexRow)] = seed
            }, direction, tileRank);
        }

        /// <summary>
        /// Computes the cells that raising or lowering the cell at (<paramref name="col"/>,
        /// <paramref name="row"/>) one level rewrites: all four of its corner vertices move a level
        /// and the cells around them are re-solved, so the neighbours become the tileset's cliff and
        /// slope pieces instead of leaving a floating tile with open seams around it.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A tileset's tiles can only span so much height between their corners (one level on every
        /// base-game tileset). When a moved vertex ends up further than that from another corner of a
        /// cell it shares, that corner follows it, and so on outward, so a second raise of the same
        /// ground widens the hill instead of asking a neighbour for a two-level cliff that no tile has.
        /// </para>
        /// <para>
        /// Corner terrains never change. Each re-solved cell keeps its own tile when that tile still
        /// fits at its new base level, takes its Tile_Height from its lowest corner, and otherwise
        /// follows the paint rules: crossers stay symmetric with cells outside the change, no new
        /// crossers appear where the cell had none, and open ground is preferred. Returns null,
        /// changing nothing, when the cell is empty or outside the grid, the tileset has no height
        /// transitions, lowering would cross <see cref="AreaTiles.MinimumHeightLevel"/>, or any
        /// touched cell has no tile that fits.
        /// </para>
        /// </remarks>
        public static IReadOnlyList<TileElevationChange>? AdjustCellElevation(
            TilesetDefinition tileset, int width, int height,
            Func<int, int, PlacedTileState?> currentAt,
            int col, int row, int delta,
            Func<int, int>? tileRank = null)
        {
            ArgumentNullException.ThrowIfNull(tileset);
            ArgumentNullException.ThrowIfNull(currentAt);

            if (delta == 0 || col < 0 || row < 0 || col >= width || row >= height)
                return null;

            var grid = new ElevationGrid(tileset, width, height, currentAt);
            if (grid.PlacedAt(col, row) is not { } selected)
                return null;

            // The selected cell's own corners are the base for its vertices, so a cell an older tool
            // lifted on its own (its neighbours disagreeing at every shared vertex) still moves
            // exactly one level from where it is drawn.
            var direction = Math.Sign(delta);
            var seeds = new Dictionary<(int Col, int Row), int>();
            foreach (var corner in Corners)
                seeds[VertexOf(col, row, corner)] = grid.OwnCornerHeight(selected, corner) + direction;

            return SolveElevation(grid, seeds, direction, tileRank);
        }

        /// <summary>
        /// Spreads the seeded vertex heights outward until every placed cell's corners fit within
        /// the tileset's corner rise, then re-solves every cell touching a moved vertex.
        /// </summary>
        private static IReadOnlyList<TileElevationChange>? SolveElevation(
            ElevationGrid grid,
            Dictionary<(int Col, int Row), int> seeds,
            int direction,
            Func<int, int>? tileRank)
        {
            var tileset = grid.Tileset;
            var step = MaxCornerRise(tileset);
            if (step <= 0)
                return null;

            var targets = new Dictionary<(int Col, int Row), int>(seeds);
            var queue = new Queue<(int Col, int Row)>(seeds.Keys);

            int VertexHeight((int Col, int Row) vertex) =>
                targets.TryGetValue(vertex, out var target) ? target : grid.StoredVertexHeight(vertex) ?? 0;

            while (queue.Count > 0)
            {
                var vertex = queue.Dequeue();
                var moved = VertexHeight(vertex);
                foreach (var (c, r, _) in CellsAtVertex(vertex))
                {
                    if (grid.PlacedAt(c, r) is null)
                        continue;

                    foreach (var corner in Corners)
                    {
                        var other = VertexOf(c, r, corner);
                        if (other == vertex)
                            continue;

                        var otherHeight = VertexHeight(other);
                        var follow = direction > 0
                            ? moved - otherHeight > step ? moved - step : (int?)null
                            : otherHeight - moved > step ? moved + step : (int?)null;
                        if (follow is not { } followed)
                            continue;

                        targets[other] = followed;
                        queue.Enqueue(other);
                    }
                }
            }

            var affected = new SortedSet<(int Row, int Col)>();
            foreach (var vertex in targets.Keys)
            {
                foreach (var (c, r, _) in CellsAtVertex(vertex))
                {
                    if (grid.PlacedAt(c, r) is not null)
                        affected.Add((r, c));
                }
            }

            if (affected.Count == 0)
                return null;

            var constraints = new Dictionary<(int Col, int Row), TileConstraint>();
            foreach (var (r, c) in affected)
            {
                var tile = grid.PlacedAt(c, r)!.Value;
                var definition = tileset.Tiles[tile.TileId];

                int CornerTarget(TileCorner corner) =>
                    targets.TryGetValue(VertexOf(c, r, corner), out var target) ? target : grid.OwnCornerHeight(tile, corner);

                var northWest = CornerTarget(TileCorner.NorthWest);
                var northEast = CornerTarget(TileCorner.NorthEast);
                var southWest = CornerTarget(TileCorner.SouthWest);
                var southEast = CornerTarget(TileCorner.SouthEast);
                var baseLevel = Math.Min(Math.Min(northWest, northEast), Math.Min(southWest, southEast));
                var top = Math.Max(Math.Max(northWest, northEast), Math.Max(southWest, southEast));
                if (baseLevel < AreaTiles.MinimumHeightLevel || top - baseLevel > step)
                    return null;

                constraints[(c, r)] = new TileConstraint
                {
                    HeightLevel = baseLevel,
                    NorthWest = TileAdjacency.WorldCornerTerrain(definition, tile.Orientation, TileCorner.NorthWest),
                    NorthEast = TileAdjacency.WorldCornerTerrain(definition, tile.Orientation, TileCorner.NorthEast),
                    SouthWest = TileAdjacency.WorldCornerTerrain(definition, tile.Orientation, TileCorner.SouthWest),
                    SouthEast = TileAdjacency.WorldCornerTerrain(definition, tile.Orientation, TileCorner.SouthEast),
                    NorthWestHeight = northWest,
                    NorthEastHeight = northEast,
                    SouthWestHeight = southWest,
                    SouthEastHeight = southEast
                };
            }

            var touched = new HashSet<(int, int)>(constraints.Keys);
            return TrySolveElevation(tileset, grid.CurrentAt, affected, constraints, touched, tileRank, preferStaleCrossers: true)
                   ?? TrySolveElevation(tileset, grid.CurrentAt, affected, constraints, touched, tileRank, preferStaleCrossers: false);
        }

        /// <summary>The grid a raise or lower reads: placed tiles and the heights their corners give each vertex.</summary>
        private sealed class ElevationGrid(
            TilesetDefinition tileset, int width, int height, Func<int, int, PlacedTileState?> currentAt)
        {
            public TilesetDefinition Tileset => tileset;

            public Func<int, int, PlacedTileState?> CurrentAt => currentAt;

            public PlacedTileState? PlacedAt(int c, int r) =>
                c >= 0 && r >= 0 && c < width && r < height &&
                currentAt(c, r) is { } placed && placed.TileId >= 0 && placed.TileId < tileset.Tiles.Count
                    ? placed
                    : null;

            public int OwnCornerHeight(PlacedTileState tile, TileCorner corner) =>
                tile.HeightLevel + TileAdjacency.WorldCornerHeight(tileset.Tiles[tile.TileId], tile.Orientation, corner);

            /// <summary>The height each placed cell meeting at a vertex draws it at.</summary>
            public List<int> VertexHeights((int Col, int Row) vertex)
            {
                var heights = new List<int>(4);
                foreach (var (c, r, corner) in CellsAtVertex(vertex))
                {
                    if (PlacedAt(c, r) is { } tile)
                        heights.Add(OwnCornerHeight(tile, corner));
                }

                return heights;
            }

            /// <summary>A vertex's height as the first placed cell meeting there draws it, or null when none does.</summary>
            public int? StoredVertexHeight((int Col, int Row) vertex)
            {
                foreach (var (c, r, corner) in CellsAtVertex(vertex))
                {
                    if (PlacedAt(c, r) is { } tile)
                        return OwnCornerHeight(tile, corner);
                }

                return null;
            }
        }

        /// <summary>
        /// The largest corner rise any tile in <paramref name="tileset"/> spans: how far apart the
        /// corners of one cell may be. Zero for a tileset with no height transitions.
        /// </summary>
        public static int MaxCornerRise(TilesetDefinition tileset)
        {
            ArgumentNullException.ThrowIfNull(tileset);

            var rise = 0;
            foreach (var tile in tileset.Tiles)
            {
                var low = Math.Min(Math.Min(tile.TopLeftHeight, tile.TopRightHeight),
                    Math.Min(tile.BottomLeftHeight, tile.BottomRightHeight));
                var high = Math.Max(Math.Max(tile.TopLeftHeight, tile.TopRightHeight),
                    Math.Max(tile.BottomLeftHeight, tile.BottomRightHeight));
                rise = Math.Max(rise, high - low);
            }

            return rise;
        }

        /// <summary>One greedy pass over the touched cells, or null when any of them has no tile that fits.</summary>
        private static List<TileElevationChange>? TrySolveElevation(
            TilesetDefinition tileset,
            Func<int, int, PlacedTileState?> currentAt,
            IEnumerable<(int Row, int Col)> order,
            IReadOnlyDictionary<(int Col, int Row), TileConstraint> constraints,
            IReadOnlySet<(int, int)> touched,
            Func<int, int>? tileRank,
            bool preferStaleCrossers)
        {
            var overlay = new Dictionary<(int, int), PlacedTileState>();
            var changes = new List<TileElevationChange>();

            foreach (var (r, c) in order)
            {
                var constraint = constraints[(c, r)];
                var before = currentAt(c, r);
                var candidates = WithMatchingCrossers(
                    tileset, SetRuleMatcher.FindMatchingTiles(tileset, constraint),
                    c, r, currentAt, overlay, touched, preferStaleCrossers);
                candidates = PreferNoNewCrossers(tileset, candidates, before);
                var choice = SelectCandidate(tileset, candidates, before?.Candidate, tileRank, preferBlankEdges: false);
                if (choice is not { } chosen)
                    return null;

                var placed = new PlacedTileState(chosen.TileId, chosen.Orientation, constraint.HeightLevel);
                overlay[(c, r)] = placed;
                if (before != placed)
                    changes.Add(new TileElevationChange(c, r, chosen.TileId, chosen.Orientation, constraint.HeightLevel));
            }

            return changes;
        }

        private static readonly TileCorner[] Corners =
        {
            TileCorner.NorthWest, TileCorner.NorthEast, TileCorner.SouthWest, TileCorner.SouthEast
        };

        /// <summary>The grid vertex at one corner of a cell. Rows grow north, so a cell's north-east corner is (col + 1, row + 1).</summary>
        private static (int Col, int Row) VertexOf(int col, int row, TileCorner corner) => corner switch
        {
            TileCorner.NorthWest => (col, row + 1),
            TileCorner.NorthEast => (col + 1, row + 1),
            TileCorner.SouthWest => (col, row),
            _ => (col + 1, row)
        };

        /// <summary>The (up to) four cells meeting at a vertex, with the corner each presents there.</summary>
        private static (int Col, int Row, TileCorner Corner)[] CellsAtVertex((int Col, int Row) vertex) => new[]
        {
            (vertex.Col, vertex.Row, TileCorner.SouthWest),
            (vertex.Col - 1, vertex.Row, TileCorner.SouthEast),
            (vertex.Col, vertex.Row - 1, TileCorner.NorthWest),
            (vertex.Col - 1, vertex.Row - 1, TileCorner.NorthEast)
        };
    }
}
