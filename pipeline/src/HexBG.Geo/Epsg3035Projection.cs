using NetTopologySuite.Geometries;

using ProjNet.CoordinateSystems;

using ProjNet.CoordinateSystems.Transformations;

namespace HexBG.Geo;

/// <summary>
/// EPSG:3035 (ETRS89-extended / LAEA Europe), the CRS of the CORINE Land Cover
/// rasters (issue #7). Equal-area like the Bulgaria LAEA plane, so areas measured
/// in EPSG:3035 are true areas. WGS84 is used as the interchange datum (ETRS89 and
/// WGS84 differ by less than a metre and ProjNet applies no datum shift).
/// </summary>
public static class Epsg3035Projection
{
    public const int EpsgCode = 3035;

    public const string Wkt = """

        PROJCS["ETRS89-extended / LAEA Europe",
          GEOGCS["ETRS89",
            DATUM["European_Terrestrial_Reference_System_1989",
              SPHEROID["GRS 1980", 6378137, 298.257222101]],
            PRIMEM["Greenwich", 0], UNIT["degree", 0.0174532925199433]],
          PROJECTION["Lambert_Azimuthal_Equal_Area"],
          PARAMETER["latitude_of_center", 52],
          PARAMETER["longitude_of_center", 10],
          PARAMETER["false_easting", 4321000],
          PARAMETER["false_northing", 3210000],
          UNIT["metre", 1], AXIS["Easting", EAST], AXIS["Northing", NORTH]]
        """;

    private static readonly Lazy<ProjectedCoordinateSystem> CoordinateSystemValue =
        new(() => (ProjectedCoordinateSystem)new CoordinateSystemFactory().CreateFromWkt(Wkt));

    private static readonly Lazy<ICoordinateTransformation> Wgs84ToEpsg3035Value =
        new(() => new CoordinateTransformationFactory().CreateFromCoordinateSystems(GeographicCoordinateSystem.WGS84, CoordinateSystemValue.Value));

    public static ProjectedCoordinateSystem CoordinateSystem => CoordinateSystemValue.Value;

    public static ICoordinateTransformation Wgs84ToEpsg3035 => Wgs84ToEpsg3035Value.Value;

    public static Coordinate Forward(double lon, double lat)
    {
        var r = Wgs84ToEpsg3035Value.Value.MathTransform.Transform(new[] { lon, lat });
        return new Coordinate(r[0], r[1]);
    }

    public static Coordinate Inverse(double x, double y)
    {
        var r = Wgs84ToEpsg3035Value.Value.MathTransform.Inverse().Transform(new[] { x, y });
        return new Coordinate(r[0], r[1]);
    }

    /// <summary>Projects a WGS84 polygon/multipolygon geometry into EPSG:3035.</summary>
    /// <param name="geom">The WGS84 geometry to project.</param>
    /// <returns>The geometry in EPSG:3035, in metres.</returns>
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
}
