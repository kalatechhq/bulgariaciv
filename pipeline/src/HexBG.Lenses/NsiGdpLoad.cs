namespace HexBG.Lenses;

/// <summary>The parsed NSI workbook: NUTS3 regions plus the national row, with the GDP reconciliation.</summary>
public sealed record NsiGdpLoad(IReadOnlyList<NsiGdpRegion> Regions, NsiGdpRegion National, LensReconciliation Reconciliation);
