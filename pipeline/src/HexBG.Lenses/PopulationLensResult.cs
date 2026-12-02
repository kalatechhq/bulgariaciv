using HexBG.Geo;

namespace HexBG.Lenses;

/// <summary>The built population lens (issue #3): municipality values, the reconciliation against the published official total, the obshtina→ADM2 map and the hex aggregation.</summary>
public sealed record PopulationLensResult(
    IReadOnlyList<MunicipalityLensValue> Municipalities,
    long NationalSum2025,
    long OfficialNationalTotal2025,
    double? FileCountryTotal2025,
    IReadOnlyList<string> ObshtinasWithoutPopulation,
    IReadOnlyList<string> ObshtinasWithoutAdm2,
    IReadOnlyDictionary<string, AdminFeature> ObshtinaAdm2,
    HexAggregation HexPopulation,
    int HexYear,
    IReadOnlyList<string> HexSourceIds,
    double TotalAreaKm2);
