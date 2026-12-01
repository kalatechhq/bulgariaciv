using NetTopologySuite.Geometries;
using NetTopologySuite.Geometries.Prepared;
using NetTopologySuite.Index.Strtree;

namespace HexBG.Geo;

/// <summary>One hexagon of the grid, in the projected (LAEA, metres) plane.</summary>
public sealed record HexCell(string Id, int Q, int R, Coordinate Center, Polygon Polygon);

/// <summary>
/// The equal-area hex grid (issue #2): pointy-top hexagons, 12.5 km corner to corner
/// (circumradius 6.25 km, area ~101.5 km²), generated deterministically over the projected
/// bounds of the country. A hex is a land hex when its centre lies inside the country polygon.
/// </summary>
public sealed class HexGrid
{
    public const double CornerToCornerMeters = 12500.0;

    public static double Circumradius => CornerToCornerMeters / 2.0;

    public static double AreaSquareMeters => 3.0 * Math.Sqrt(3.0) / 2.0 * Circumradius * Circumradius;

    public static double AreaSquareKilometers => AreaSquareMeters / 1e6;

    private static double ColumnSpacing => Math.Sqrt(3.0) * Circumradius;
    private static double RowSpacing => 1.5 * Circumradius;

    /// <summary>All hexagons covering the bounds (the assignment grid — no gaps inside the bounds).</summary>
    public static IReadOnlyList<HexCell> Generate(Envelope bounds)
    {
        var gf = new GeometryFactory();
        var dx = ColumnSpacing;
        var dy = RowSpacing;
        // one extra row/column on every side so the hexagons fully tile the bounds (no corner gaps)
        var cols = (int)Math.Ceiling((bounds.MaxX - bounds.MinX) / dx) + 3;
        var rows = (int)Math.Ceiling((bounds.MaxY - bounds.MinY) / dy) + 3;

        var cells = new List<HexCell>(cols * rows);
        for (var r = -1; r < rows; r++)
        for (var q = -1; q < cols; q++)
        {
            var cx = bounds.MinX + dx / 2.0 + q * dx + (((r % 2) + 2) % 2 == 1 ? dx / 2.0 : 0.0);
            var cy = bounds.MinY + Circumradius + r * dy;
            var center = new Coordinate(cx, cy);
            cells.Add(new HexCell($"h{q}-{r}", q, r, center, CreateHexagon(gf, center)));
        }
        return cells;
    }

    /// <summary>Land hexes: the cells whose centre lies inside the (projected) country polygon.</summary>
    public static IReadOnlyList<HexCell> Land(IReadOnlyList<HexCell> cells, Geometry countryProjected)
    {
        var gf = new GeometryFactory();
        var prepared = PreparedGeometryFactory.Prepare(countryProjected);
        return cells.Where(c => prepared.Covers(gf.CreatePoint(c.Center))).ToList();
    }

    private static Polygon CreateHexagon(GeometryFactory gf, Coordinate center)
    {
        var ring = new Coordinate[7];
        for (var i = 0; i < 6; i++)
        {
            var angle = Math.PI / 180.0 * (90.0 + i * 60.0); // pointy-top: vertex at 90°
            ring[i] = new Coordinate(center.X + Circumradius * Math.Cos(angle), center.Y + Circumradius * Math.Sin(angle));
        }
        ring[6] = ring[0];
        return gf.CreatePolygon(ring);
    }
}

/// <summary>
/// Point-in-polygon lookup of hex cells. Hexagons tile the plane without gaps, so every point
/// inside the grid is covered by at least one cell; boundary points may be covered by several,
/// in which case the nearest centre (then id, for determinism) wins — every point gets exactly
/// one hex or none (outside the grid).
/// </summary>
public sealed class HexIndex
{
    private static readonly GeometryFactory Gf = new();
    private readonly STRtree<HexCell> _tree = new();

    public HexIndex(IReadOnlyList<HexCell> cells)
    {
        foreach (var cell in cells)
            _tree.Insert(cell.Polygon.EnvelopeInternal, cell);
        _tree.Build();
    }

    public HexCell? Find(Coordinate point)
    {
        var p = Gf.CreatePoint(point);
        HexCell? best = null;
        var bestDistance = double.MaxValue;
        foreach (var candidate in _tree.Query(p.EnvelopeInternal))
        {
            if (!candidate.Polygon.Covers(p))
                continue;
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
