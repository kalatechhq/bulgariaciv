namespace HexBG.Lenses;

/// <summary>The parsed AZ workbook: municipality rates joined to the spine, plus the national reconciliation.</summary>
public sealed record AzUnemploymentLoad(
    IReadOnlyList<AzMunicipalityRate> Municipalities,
    IReadOnlyList<string> UnmatchedNames,
    IReadOnlyList<string> AmbiguousObshtina,
    LensReconciliation Reconciliation);
