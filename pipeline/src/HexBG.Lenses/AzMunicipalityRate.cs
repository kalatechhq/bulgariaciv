namespace HexBG.Lenses;

/// <summary>One municipality row of the Employment Agency annual review: unemployment rate keyed by ЕКАТТЕ obshtina code.</summary>
public sealed record AzMunicipalityRate(string ObshtinaCode, string OblastCode, string Name, double? RatePercent);
