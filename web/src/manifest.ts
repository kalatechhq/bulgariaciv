// data/manifest.json is a copy of pipeline/manifest.json (see
// scripts/collect-data.mjs): every downloaded source with URL, download
// date, size and SHA-256. The provenance panel and the per-lens source
// sections are built from it.
import { isRecord } from './json';

export interface ManifestSource {
    id: string;
    name: string;
    url: string;
    downloadedAt: string;
    sizeBytes: number;
    sha256: string;
}

export interface Manifest {
    generatedAt: string;
    sources: ManifestSource[];
}

const SOURCE_STRING_FIELDS = ['id', 'name', 'url', 'downloadedAt', 'sha256'] as const;

export function parseManifest(json: unknown): Manifest {
    if (!isRecord(json) || typeof json.generatedAt !== 'string' || !Array.isArray(json.sources)) {
        throw new Error('Invalid manifest: expected generatedAt and a sources array');
    }
    const sources = json.sources.map((entry) => {
        if (!isRecord(entry)) {
            throw new Error('Invalid manifest source: not an object');
        }
        for (const field of SOURCE_STRING_FIELDS) {
            if (typeof entry[field] !== 'string' || entry[field] === '') {
                throw new Error(`Invalid manifest source: missing ${field}`);
            }
        }
        if (typeof entry.sizeBytes !== 'number') {
            throw new Error('Invalid manifest source: missing sizeBytes');
        }
        return {
            id: entry.id as string,
            name: entry.name as string,
            url: entry.url as string,
            downloadedAt: entry.downloadedAt as string,
            sizeBytes: entry.sizeBytes,
            sha256: entry.sha256 as string
        };
    });
    return { generatedAt: json.generatedAt, sources };
}

export async function loadManifest(fetchFn: typeof fetch = fetch): Promise<Manifest> {
    const response = await fetchFn('data/manifest.json');
    if (!response.ok) {
        throw new Error(`Failed to load data/manifest.json (HTTP ${response.status})`);
    }
    return parseManifest(await response.json());
}

export function sourceById(manifest: Manifest, id: string): ManifestSource {
    const source = manifest.sources.find((candidate) => candidate.id === id);
    if (!source) {
        throw new Error(`Unknown source id in manifest: ${id}`);
    }
    return source;
}

// Per-lens provenance: the manifest entries for the lens's sourceIds.
// Throws when a lens references a source the manifest does not know.
export function provenanceForSources(manifest: Manifest, sourceIds: string[]): ManifestSource[] {
    return sourceIds.map((id) => sourceById(manifest, id));
}
