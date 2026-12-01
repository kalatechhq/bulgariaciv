namespace HexBG.Geo;

/// <summary>One administrative level (ADM0/ADM1/ADM2) with its features.</summary>
public sealed record AdminLayer(string Level, IReadOnlyList<AdminFeature> Features);
