using System.Globalization;
using System.Text;
using NetTopologySuite.Geometries;
using ProjNet.CoordinateSystems;
using ProjNet.CoordinateSystems.Transformations;

namespace HexBG.Geo;

/// <summary>
/// Lambert azimuthal equal-area projection centred on Bulgaria (issue #2).
/// Equal-area, so hexagon areas in the projected plane are true areas.
/// Fixed parameters make the grid deterministic: same input, same grid.
/// </summary>
public static class BulgariaProjection
{
    public const double LatitudeOfCenter = 42.7;
    public const double LongitudeOfCenter = 25.5;
    public const string ProjectionName = "Lambert_Azimuthal_Equal_Area";

    private const string WktTemplate = """
        PROJCS["HexBG-LAEA-Bulgaria",
          GEOGCS["WGS 84",
            DATUM["WGS_1984", SPHEROID["WGS 84", 6378137, 298.257223563]],
            PRIMEM["Greenwich", 0], UNIT["degree", 0.0174532925199433]],
          PROJECTION["{0}"],
          PARAMETER["latitude_of_center", {1}],
          PARAMETER["longitude_of_center", {2}],
          PARAMETER["false_easting", 0],
          PARAMETER["false_northing", 0],
          UNIT["metre", 1], AXIS["Easting", EAST], AXIS["Northing", NORTH]]
        """;

    private static readonly CompositeFormat WktFormat = CompositeFormat.Parse(WktTemplate);

    private static readonly Lazy<ProjectedCoordinateSystem> CoordinateSystemValue =
        new(() => (ProjectedCoordinateSystem)new CoordinateSystemFactory().CreateFromWkt(Wkt));

    private static readonly Lazy<ICoordinateTransformation> Wgs84ToLaeaValue =
        new(() => new CoordinateTransformationFactory().CreateFromCoordinateSystems(GeographicCoordinateSystem.WGS84, CoordinateSystemValue.Value));

    public static string Wkt => string.Format(CultureInfo.InvariantCulture, WktFormat, ProjectionName, LatitudeOfCenter, LongitudeOfCenter);

    public static ProjectedCoordinateSystem CoordinateSystem => CoordinateSystemValue.Value;

    public static ICoordinateTransformation Wgs84ToLaea => Wgs84ToLaeaValue.Value;

    public static Coordinate Forward(double lon, double lat)
    {
        var r = Wgs84ToLaeaValue.Value.MathTransform.Transform(new[] { lon, lat });
        return new Coordinate(r[0], r[1]);
    }

    public static Coordinate Inverse(double x, double y)
    {
        var r = Wgs84ToLaeaValue.Value.MathTransform.Inverse().Transform(new[] { x, y });
        return new Coordinate(r[0], r[1]);
    }

    /// <summary>Projects a WGS84 polygon/multipolygon geometry into the LAEA plane.</summary>
    /// <param name="geom">The WGS84 geometry to project.</param>
    /// <returns>The geometry in the LAEA plane, in metres.</returns>
    public static Geometry Project(Geometry geom)
    {
        return geom switch
        {
            Polygon p => geom.Factory.CreatePolygon(
                geom.Factory.CreateLinearRing(p.Shell.Coordinates.Select(c => Forward(c.X, c.Y)).ToArray()),
                p.Holes.Select(h => geom.Factory.CreateLinearRing(h.Coordinates.Select(c => Forward(c.X, c.Y)).ToArray())).ToArray()),
            MultiPolygon mp => geom.Factory.CreateMultiPolygon(
                mp.Geometries.Select(g => (Polygon)Project(g)).ToArray()),
            _ => throw new NotSupportedException($"Unsupported geometry type {geom.GeometryType}"),
        };
    }

    /// <summary>Unprojects a LAEA-plane polygon back to WGS84 (for GeoJSON output).</summary>
    /// <param name="geom">The LAEA-plane geometry to unproject.</param>
    /// <returns>The geometry in WGS84.</returns>
    public static Geometry Unproject(Geometry geom)
    {
        return geom switch
        {
            Polygon p => geom.Factory.CreatePolygon(
                geom.Factory.CreateLinearRing(p.Shell.Coordinates.Select(c => Inverse(c.X, c.Y)).ToArray()),
                p.Holes.Select(h => geom.Factory.CreateLinearRing(h.Coordinates.Select(c => Inverse(c.X, c.Y)).ToArray())).ToArray()),
            MultiPolygon mp => geom.Factory.CreateMultiPolygon(
                mp.Geometries.Select(g => (Polygon)Unproject(g)).ToArray()),
            _ => throw new NotSupportedException($"Unsupported geometry type {geom.GeometryType}"),
        };
    }
}
