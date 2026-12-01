using NetTopologySuite.Geometries;
using NetTopologySuite.Index.Strtree;

namespace HexBG.Geo;

/// <summary>
/// Point-in-polygon lookup of hex cells. Hexagons tile the plane without gaps, so every point
/// inside the grid is covered by at least one cell; boundary points may be covered by several,
/// in which case the nearest centre (then id, for determinism) wins — every point gets exactly
/// one hex or none (outside the grid).
/// </summary>
public sealed class HexIndex
{
    private static readonly GeometryFactory Gf = new();
    private readonly STRtree<HexCell> tree = new();

    public HexIndex(IReadOnlyList<HexCell> cells)
    {
        foreach (var cell in cells)
        {
            this.tree.Insert(cell.Polygon.EnvelopeInternal, cell);
        }

        this.tree.Build();
    }

    public HexCell? Find(Coordinate point)
    {
        var p = Gf.CreatePoint(point);
        HexCell? best = null;
        var bestDistance = double.MaxValue;
        foreach (var candidate in this.tree.Query(p.EnvelopeInternal))
        {
            if (!candidate.Polygon.Covers(p))
            {
                continue;
            }

            var distance = candidate.Center.Distance(point);
            if (best is null || distance < bestDistance ||
                (distance == bestDistance && string.CompareOrdinal(candidate.Id, best.Id) < 0))
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        return best;
    }
}
