// Lenses are self-describing JSON files under data/lenses/ (copied from
// pipeline/out/lenses/ by scripts/collect-data.mjs). index.json lists the
// lens metadata without the values map; each lens file carries its values.
// Later lens PRs plug in by dropping one file into pipeline/out/lenses/.
import { isRecord } from './json';
import { LEVELS, type Level } from './levels';
import { provenanceForSources, type Manifest } from './manifest';

export type LensLevel = Level;

// How values are displayed: plain numbers, or shares (0..1) shown as
// percentages. Election turnout/leader lenses carry "percent".
export type LensFormat = 'number' | 'percent';

export interface BilingualText {
    bg: string;
    en: string;
}

export interface LensDefinition {
    id: string;
    level: LensLevel;
    year: number;
    palette: string;
    titles: BilingualText;
    unit: BilingualText;
    format?: LensFormat;
    group?: string;
    sourceIds: string[];
    file: string;
    values: Record<string, number | null>;
}

export type LensIndexEntry = Omit<LensDefinition, 'values'>;

function isBilingualText(value: unknown): value is BilingualText {
    return (
        isRecord(value) &&
        typeof value.bg === 'string' &&
        value.bg !== '' &&
        typeof value.en === 'string' &&
        value.en !== ''
    );
}

function checkMetadata(json: Record<string, unknown>, context: string): void {
    for (const field of ['id', 'palette', 'file']) {
        if (typeof json[field] !== 'string' || json[field] === '') {
            throw new Error(`Invalid lens ${context}: missing ${field}`);
        }
    }
    if (typeof json.level !== 'string' || !LEVELS.includes(json.level as LensLevel)) {
        throw new Error(`Invalid lens ${context}: unknown level ${String(json.level)}`);
    }
    if (typeof json.year !== 'number' || !Number.isFinite(json.year)) {
        throw new Error(`Invalid lens ${context}: year must be a number`);
    }
    if (!Array.isArray(json.sourceIds) || json.sourceIds.length === 0 || json.sourceIds.some((id) => typeof id !== 'string')) {
        throw new Error(`Invalid lens ${context}: sourceIds must be a non-empty string array`);
    }
    if (!isBilingualText(json.titles) || !isBilingualText(json.unit)) {
        throw new Error(`Invalid lens ${context}: titles and unit must have bg and en`);
    }
    if (json.format !== undefined && json.format !== 'number' && json.format !== 'percent') {
        throw new Error(`Invalid lens ${context}: format must be "number" or "percent"`);
    }
    if (json.group !== undefined && (typeof json.group !== 'string' || json.group === '')) {
        throw new Error(`Invalid lens ${context}: group must be a non-empty string`);
    }
}

export function validateLens(json: unknown, manifest: Manifest): LensDefinition {
    if (!isRecord(json)) {
        throw new Error('Invalid lens: not an object');
    }
    checkMetadata(json, String(json.id ?? '(unknown)'));
    if (!isRecord(json.values)) {
        throw new Error(`Invalid lens ${String(json.id)}: missing values map`);
    }
    for (const [key, value] of Object.entries(json.values)) {
        if (value !== null && typeof value !== 'number') {
            throw new Error(`Invalid lens ${String(json.id)}: values["${key}"] must be a number or null`);
        }
    }
    // Throws when a sourceId is not registered in the manifest.
    provenanceForSources(manifest, json.sourceIds as string[]);
    return json as unknown as LensDefinition;
}

export function parseLensIndex(json: unknown): LensIndexEntry[] {
    if (!Array.isArray(json)) {
        throw new Error('Invalid lens index: expected an array');
    }
    return json.map((entry) => {
        if (!isRecord(entry)) {
            throw new Error('Invalid lens index entry: not an object');
        }
        checkMetadata(entry, String(entry.id ?? '(unknown)'));
        const { values, ...metadata } = entry;
        void values;
        return metadata as unknown as LensIndexEntry;
    });
}

export async function loadLensIndex(fetchFn: typeof fetch = fetch): Promise<LensIndexEntry[]> {
    const response = await fetchFn('data/lenses/index.json');
    if (!response.ok) {
        throw new Error(`Failed to load data/lenses/index.json (HTTP ${response.status})`);
    }
    return parseLensIndex(await response.json());
}

export async function loadLens(file: string, manifest: Manifest, fetchFn: typeof fetch = fetch): Promise<LensDefinition> {
    const response = await fetchFn(`data/lenses/${file}`);
    if (!response.ok) {
        throw new Error(`Failed to load data/lenses/${file} (HTTP ${response.status})`);
    }
    return validateLens(await response.json(), manifest);
}

// Missing is null, never zero: an absent key and an explicit null both mean
// "no data" and are hatched on the map.
export function lensValue(lens: LensDefinition, key: string): number | null {
    const value = lens.values[key];
    return typeof value === 'number' ? value : null;
}

// The lens selected on first load: the hex-level population lens when it
// exists (the country view is the hexagon mosaic), otherwise any hex lens,
// otherwise the first lens. Null only when the pipeline produced no lenses.
export function defaultLens(lenses: LensIndexEntry[]): LensIndexEntry | null {
    return (
        lenses.find((lens) => lens.level === 'hex' && lens.group === 'population') ??
        lenses.find((lens) => lens.level === 'hex') ??
        lenses[0] ??
        null
    );
}
