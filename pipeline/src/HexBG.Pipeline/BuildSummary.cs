using HexBG.Lenses;

namespace HexBG.Pipeline;

/// <summary>Summary of one end-to-end build, printed by the pipeline and written to summary.json.</summary>
public sealed record BuildSummary(
    int SettlementsTotal,
    int WithCoordinates,
    IReadOnlyList<string> WithoutCoordinates,
    int Adm0Features,
    int Adm1Features,
    int Adm2Features,
    int GridHexes,
    int LandHexes,
    int SettlementsAssignedToHex,
    int SettlementsUnassigned,
    IReadOnlyList<ElectionsDetail> Elections,
    string OutDir);
