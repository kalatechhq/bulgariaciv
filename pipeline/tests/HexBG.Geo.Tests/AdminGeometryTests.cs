using HexBG.Geo;
using Xunit;

namespace HexBG.Geo.Tests;

public class AdminGeometryTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "hexbg-geo-tests-" + Guid.NewGuid().ToString("N"));

    private string GeoJsonFixture
    {
        get
        {
            Directory.CreateDirectory(this.root);
            var path = Path.Combine(this.root, "adm1.geojson");
            var json = """
            {
              "type": "FeatureCollection",
              "features": [
                {"type":"Feature","properties":{"shapeID":"ID1","shapeName":"Blagoevgrad","shapeISO":"BG-01","shapeType":"ADM1"},
                 "geometry":{"type":"Polygon","coordinates":[[[22.0,41.5],[23.5,41.5],[23.5,42.5],[22.0,42.5],[22.0,41.5]]]}},
                {"type":"Feature","properties":{"shapeID":"ID2","shapeName":"Varna","shapeISO":"BG-03","shapeType":"ADM1"},
                 "geometry":{"type":"Polygon","coordinates":[[[27.5,43.0],[28.5,43.0],[28.5,43.5],[27.5,43.5],[27.5,43.0]]]}}
              ]
            }
            """;
            File.WriteAllText(path, json);
            return path;
        }
    }

    [Fact]
    public void Load_FeatureCollection_ReturnsFeaturesWithNamesIsoAndPolygons()
    {
        var layer = AdminGeometry.Load(this.GeoJsonFixture, "ADM1");

        Assert.Equal("ADM1", layer.Level);
        Assert.Equal(2, layer.Features.Count);
        var first = layer.Features[0];
        Assert.Equal("ID1", first.ShapeId);
        Assert.Equal("Blagoevgrad", first.ShapeName);
        Assert.Equal("BG-01", first.ShapeIso);
        Assert.Equal("Polygon", first.Geometry.GeometryType);
        Assert.True(first.Geometry.Area > 0);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(this.root, recursive: true);
        }
        catch (IOException)
        {
        }

        GC.SuppressFinalize(this);
    }
}
