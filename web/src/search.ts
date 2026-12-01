// Search index over the named features: settlements (ЕКАТТЕ, with coordinates
// from the spine) and the admin shapes (districts, municipalities) centred on
// their bounding box. Matching is case- and diacritic-insensitive and covers
// both the Bulgarian and the Latin name, so "софия", "Sofia" and "SOFÍA" all
// find Sofia.
import type { Geometry } from 'geojson';

import type { Level } from './levels';

import { bboxOfGeometry, type BaseData } from './map';

export interface SearchEntry {
    key: string;
    level: Level;
    name: string;
    nameEn: string;
    lon: number;
    lat: number;
}

function centerOf(geometry: Geometry): [number, number] | null {
    const [minX, minY, maxX, maxY] = bboxOfGeometry(geometry);
    if (!Number.isFinite(minX) || !Number.isFinite(maxX)) {
        return null;
    }
    return [(minX + maxX) / 2, (minY + maxY) / 2];
}

export function buildSearchIndex(data: BaseData): SearchEntry[] {
    const entries: SearchEntry[] = [];
    for (const feature of data.settlements.features) {
        const props = feature.properties ?? {};
        const geometry = feature.geometry;
        if (geometry?.type !== 'Point' || !Array.isArray(geometry.coordinates)) {
            continue;
        }
        const [lon, lat] = geometry.coordinates;
        if (typeof lon !== 'number' || typeof lat !== 'number') {
            continue;
        }
        entries.push({
            key: String(props.ekatte ?? feature.id ?? ''),
            level: 'settlement',
            name: String(props.name ?? ''),
            nameEn: String(props.nameEn ?? ''),
            lon,
            lat
        });
    }
    for (const [collection, level] of [
        [data.adm1, 'adm1'],
        [data.adm2, 'adm2']
    ] as const) {
        for (const feature of collection.features) {
            const props = feature.properties ?? {};
            if (!feature.geometry) {
                continue;
            }
            const center = centerOf(feature.geometry);
            if (!center) {
                continue;
            }
            const name = String(props.shapeName ?? '');
            entries.push({
                key: String(props.shapeID ?? feature.id ?? ''),
                level: level as Level,
                name,
                nameEn: name,
                lon: center[0],
                lat: center[1]
            });
        }
    }
    return entries.filter((entry) => entry.key !== '' && entry.name !== '');
}

function normalize(text: string): string {
    return text
        .normalize('NFD')
        .replace(/\p{Diacritic}/gu, '')
        .toLowerCase();
}

// Prefix matches rank before substring matches; both name fields are searched.
export function searchEntries(index: SearchEntry[], query: string, limit = 8): SearchEntry[] {
    const needle = normalize(query.trim());
    if (needle === '') {
        return [];
    }
    const prefix: SearchEntry[] = [];
    const substring: SearchEntry[] = [];
    for (const entry of index) {
        const name = normalize(entry.name);
        const nameEn = normalize(entry.nameEn);
        if (name.startsWith(needle) || nameEn.startsWith(needle)) {
            prefix.push(entry);
        } else if (name.includes(needle) || nameEn.includes(needle)) {
            substring.push(entry);
        }
    }
    return [...prefix, ...substring].slice(0, limit);
}
