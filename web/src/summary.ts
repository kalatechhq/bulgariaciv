// data/summary.json is the pipeline's build summary (copied into public/data/
// by scripts/collect-data.mjs): national reconciliation totals, grid and admin
// counts, and the attribution strings. The sidebar's whole-country profile and
// the bottom attribution bar read it; the lens files carry the per-lens values.
import { isRecord } from './json';

export interface Summary {
    generatedAt: string;
    settlementsTotal: number;
    landHexes: number;
    hexAreaKm2: number;
    adminAdm0: number;
    adminAdm1: number;
    adminAdm2: number;
    nationalPopulation: number | null;
    countryAreaKm2: number | null;
    attributionGeometry: string;
    attributionCredits: string;
}

function requiredNumber(json: Record<string, unknown>, field: string, context: string): number {
    const value = json[field];
    if (typeof value !== 'number' || !Number.isFinite(value)) {
        throw new Error(`Invalid summary: ${context} must be a number (${field})`);
    }
    return value;
}

export function parseSummary(json: unknown): Summary {
    if (!isRecord(json) || typeof json.generatedAt !== 'string') {
        throw new Error('Invalid summary: expected generatedAt');
    }
    const admin = json.admin;
    const hexGrid = json.hexGrid;
    const attribution = json.attribution;
    if (!isRecord(admin) || !isRecord(hexGrid) || !isRecord(attribution)) {
        throw new Error('Invalid summary: missing admin, hexGrid or attribution block');
    }
    if (typeof attribution.geometry !== 'string' || typeof attribution.credits !== 'string') {
        throw new Error('Invalid summary: attribution must carry geometry and credits strings');
    }
    const population = isRecord(json.populationLens2025) ? json.populationLens2025 : null;
    const reconciliation = population && isRecord(population.reconciliation) ? population.reconciliation : null;
    return {
        generatedAt: json.generatedAt,
        settlementsTotal: requiredNumber(json, 'settlementsTotal', 'root'),
        landHexes: requiredNumber(hexGrid, 'landHexes', 'hexGrid'),
        hexAreaKm2: requiredNumber(hexGrid, 'hexAreaKm2', 'hexGrid'),
        adminAdm0: requiredNumber(admin, 'adm0', 'admin'),
        adminAdm1: requiredNumber(admin, 'adm1', 'admin'),
        adminAdm2: requiredNumber(admin, 'adm2', 'admin'),
        nationalPopulation:
            reconciliation !== null && typeof reconciliation.nationalSum === 'number'
                ? reconciliation.nationalSum
                : null,
        countryAreaKm2:
            population !== null && typeof population.adm2AreaKm2 === 'number' ? population.adm2AreaKm2 : null,
        attributionGeometry: attribution.geometry,
        attributionCredits: attribution.credits
    };
}

export async function loadSummary(fetchFn: typeof fetch = fetch): Promise<Summary> {
    const response = await fetchFn('data/summary.json');
    if (!response.ok) {
        throw new Error(`Failed to load data/summary.json (HTTP ${response.status})`);
    }
    return parseSummary(await response.json());
}
