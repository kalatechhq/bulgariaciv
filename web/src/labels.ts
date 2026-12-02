// City labels overlay: the biggest settlements as HTML labels projected onto
// the map (no glyph server needed — the basemap stays raster OSM). Ranking
// uses the GRAO present-address population lens when available, otherwise
// falls back to the ЕКАТТЕ kind (1 = town/city).
export interface SettlementPoint {
    ekatte: string;
    name: string;
    nameEn: string;
    lon: number;
    lat: number;
    kind?: number;
}

export interface CityLabel {
    ekatte: string;
    name: string;
    nameEn: string;
    lon: number;
    lat: number;
    population: number | null;
}

export function pickCityLabels(
    settlements: SettlementPoint[],
    populationOf: (ekatte: string) => number | null,
    count = 15
): CityLabel[] {
    const withCoords = settlements.filter((s) => Number.isFinite(s.lon) && Number.isFinite(s.lat));
    const anyPopulation = withCoords.some((s) => populationOf(s.ekatte) !== null);
    const ranked = withCoords
        .map((s) => ({ s, pop: populationOf(s.ekatte) }))
        .sort((a, b) =>
            anyPopulation ? (b.pop ?? -1) - (a.pop ?? -1) : (b.s.kind === 1 ? 1 : 0) - (a.s.kind === 1 ? 1 : 0)
        );
    return ranked.slice(0, count).map(({ s, pop }) => ({
        ekatte: s.ekatte,
        name: s.name,
        nameEn: s.nameEn,
        lon: s.lon,
        lat: s.lat,
        population: pop
    }));
}
