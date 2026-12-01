namespace HexBG.Lenses;

/// <summary>One municipality's population-lens values, keyed by obshtina ЕКАТТЕ code and joined to its ADM2 feature by shapeID.</summary>
public sealed record MunicipalityLensValue(
    string Obshtina,
    string ShapeId,
    string Name,
    int? Population2025,
    int? Population2015,
    int? Change2015To2025,
    double? DensityPerKm2,
    int? Over65);
