using NetTopologySuite.Geometries;

namespace HexBG.Geo;

/// <summary>One administrative unit from geoBoundaries (WGS84).</summary>
public sealed record AdminFeature(string ShapeId, string ShapeName, string? ShapeIso, Geometry Geometry);
