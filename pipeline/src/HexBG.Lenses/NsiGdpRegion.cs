namespace HexBG.Lenses;

/// <summary>One NUTS3 region row of the NSI regional GDP export (2024, EUR).</summary>
public sealed record NsiGdpRegion(string Nuts3, string Name, double GdpMlnEur, double PerCapitaEur);
