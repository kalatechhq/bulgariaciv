using NetTopologySuite.Geometries;

namespace HexBG.Geo;

/// <summary>One hexagon of the grid, in the projected (LAEA, metres) plane.</summary>
public sealed record HexCell(string Id, int Q, int R, Coordinate Center, Polygon Polygon);
