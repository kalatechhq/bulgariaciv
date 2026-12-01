using HexBG.Geo;
using Xunit;

namespace HexBG.Geo.Tests;

public class AdminGeometryTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "hexbg-geo-tests-" + Guid.NewGuid().ToString("N"));

    private string GeoJsonFixture
    {
        get
        {
            Directory.CreateDirectory(_root);
            var path = Path.Combine(_root, "adm1.geojson");
            File.WriteAllText(path, """
            {
              "type": "FeatureCollection",
              "features": [
                {"type":"Feature","properties":{"shapeID":"ID1","shapeName":"Blagoevgrad","shapeISO":"BG-01","shapeType":"ADM1"},
                 "geometry":{"type":"Polygon","coordinates":[[[22.0,41.5],[23.5,41.5],[23.5,42.5],[22.0,42.5],[22.0,41.5]]]}},
                {"type":"Feature","properties":{"shapeID":"ID2","shapeName":"Varna","shapeISO":"BG-03","shapeType":"ADM1"},
                 "geometry":{"type":"Polygon","coordinates":[[[27.5,43.0],[28.5,43.0],[28.5,43.5],[27.5,43.5],[27.5,43.0]]]}}
              ]
            }
            """);
            return path;
        }
    }

    [Fact]
    public void Loads_features_with_names_iso_and_polygon_geometry()
    {
        var layer = AdminGeometry.Load(GeoJsonFixture, "ADM1");

        Assert.Equal("ADM1", layer.Level);
        Assert.Equal(2, layer.Features.Count);
        var first = layer.Features[0];
        Assert.Equal("ID1", first.ShapeId);
        Assert.Equal("Blagoevgrad", first.ShapeName);
        Assert.Equal("BG-01", first.ShapeIso);
        Assert.Equal("Polygon", first.Geometry.GeometryType);
        Assert.True(first.Geometry.Area > 0);
    }

    [Fact]
    public void Attribution_strings_are_defined()
    {
        Assert.Contains("geoboundaries.org", Attribution.GeoBoundaries);
        Assert.Contains("CC BY 4.0", Attribution.GeoBoundaries);
        Assert.Contains("usaciv", Attribution.Credits);
        Assert.Contains("Hexpaña", Attribution.Credits);
        Assert.Contains("MIT", Attribution.Credits);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }
}
