using System.Text.Json;
using NetTopologySuite.Geometries;

namespace HexBG.Geo;

/// <summary>Attribution strings used wherever the data is displayed (docs/SOURCES.md, credits line).</summary>
public static class Attribution
{
    public const string GeoBoundaries = "geoBoundaries (CC BY 4.0 / ODbL) — https://www.geoboundaries.org/";
    public const string Credits =
        "The hex-mosaic idea comes from Andrej Karpathy's usaciv; the statistical-lens design follows " +
        "Jose Fresco Benaim's Hexpaña; HexBG is an independent implementation for Bulgaria, developed with Mistral Large 4. Licence: MIT.";
}

/// <summary>One administrative unit from geoBoundaries (WGS84).</summary>
public sealed record AdminFeature(string ShapeId, string ShapeName, string? ShapeIso, Geometry Geometry);

public sealed record AdminLayer(string Level, IReadOnlyList<AdminFeature> Features);

/// <summary>Loads geoBoundaries ADM0/ADM1/ADM2 GeoJSON into NetTopologySuite geometries.</summary>
public static class AdminGeometry
{
    public static AdminLayer Load(string geojsonPath, string level)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(geojsonPath));
        var root = doc.RootElement;
        if (!root.TryGetProperty("features", out var features) || features.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException($"Expected a FeatureCollection in {geojsonPath}");

        var gf = new GeometryFactory();
        var list = new List<AdminFeature>();
        foreach (var f in features.EnumerateArray())
        {
            var props = f.GetProperty("properties");
            var geom = f.GetProperty("geometry");
            list.Add(new AdminFeature(
                ShapeId: props.TryGetProperty("shapeID", out var id) ? id.GetString() ?? "" : "",
                ShapeName: props.TryGetProperty("shapeName", out var n) ? n.GetString() ?? "" : "",
                ShapeIso: props.TryGetProperty("shapeISO", out var iso) && iso.ValueKind == JsonValueKind.String ? iso.GetString() : null,
                Geometry: ParseGeometry(geom, gf)));
        }
        return new AdminLayer(level, list);
    }

    private static Geometry ParseGeometry(JsonElement geom, GeometryFactory gf)
    {
        var type = geom.GetProperty("type").GetString();
        var coords = geom.GetProperty("coordinates");
        return type switch
        {
            "Polygon" => gf.CreatePolygon(ParseRing(coords[0], gf), coords.GetArrayLength() > 1 ? ParseHoles(coords, gf) : Array.Empty<LinearRing>()),
            "MultiPolygon" => gf.CreateMultiPolygon(coords.EnumerateArray().Select(p => gf.CreatePolygon(ParseRing(p[0], gf), p.GetArrayLength() > 1 ? ParseHoles(p, gf) : Array.Empty<LinearRing>())).ToArray()),
            _ => throw new NotSupportedException($"Unsupported GeoJSON geometry type '{type}'")
        };
    }

    private static LinearRing[] ParseHoles(JsonElement polygon, GeometryFactory gf) =>
        polygon.EnumerateArray().Skip(1).Select(r => ParseRing(r, gf)).ToArray();

    private static LinearRing ParseRing(JsonElement ring, GeometryFactory gf) =>
        gf.CreateLinearRing(ring.EnumerateArray()
            .Select(c => new Coordinate(c[0].GetDouble(), c[1].GetDouble()))
            .ToArray());
}
