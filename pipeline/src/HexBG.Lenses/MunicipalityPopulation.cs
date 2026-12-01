namespace HexBG.Lenses;

/// <summary>One municipality row of an NSI population table, keyed by its obshtina ЕКАТТЕ code. Population is null when the cell is missing or "-".</summary>
public sealed record MunicipalityPopulation(string Obshtina, string Name, int? Population);
