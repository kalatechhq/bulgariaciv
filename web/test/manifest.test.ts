import { describe, expect, it } from 'vitest';
import { parseManifest, provenanceForSources, sourceById } from '../src/manifest';

const fixture = {
    generatedAt: '2026-12-01T16:20:17.8959648+00:00',
    sources: [
        {
            id: 'ekatte',
            name: 'ЕКАТТЕ classifier — EK_* files (NSI, Ekatte.zip)',
            url: 'https://www.nsi.bg/nrnm/ekatte/zip/download?files_type=json',
            downloadedAt: '2026-12-01T15:22:59.2001283+00:00',
            sizeBytes: 225232,
            sha256: '42b647c7fdddf78095619234b97cf7136306b4f3d7fdc19a1e1f20fa9e5d9b8c'
        },
        {
            id: 'geoboundaries-adm0',
            name: 'geoBoundaries BGR ADM0 GeoJSON (country boundary)',
            url: 'https://www.geoboundaries.org/gbOpen/BGR/ADM0/geoBoundaries-BGR-ADM0.geojson',
            downloadedAt: '2026-12-01T16:06:50.7507124+00:00',
            sizeBytes: 68737,
            sha256: 'c9b8f164da8d54e95b8e431a632754b136e4e67fa4b0f8e83ddf0a53c6b46206'
        }
    ]
};

describe('manifest', () => {
    it('parses a valid manifest', () => {
        const manifest = parseManifest(fixture);
        expect(manifest.sources).toHaveLength(2);
        expect(manifest.sources[0].id).toBe('ekatte');
    });

    it('rejects a manifest without a sources array', () => {
        expect(() => parseManifest({ generatedAt: 'x' })).toThrow();
        expect(() => parseManifest(null)).toThrow();
    });

    it('rejects a source missing required provenance fields', () => {
        const broken = {
            generatedAt: 'x',
            sources: [{ id: 'ekatte', name: 'n', url: 'u', downloadedAt: 'd', sizeBytes: 1 }]
        };
        expect(() => parseManifest(broken)).toThrow();
    });

    it('looks up a source by id', () => {
        const manifest = parseManifest(fixture);
        expect(sourceById(manifest, 'ekatte').sha256).toBe(fixture.sources[0].sha256);
    });

    it('throws on an unknown source id', () => {
        const manifest = parseManifest(fixture);
        expect(() => sourceById(manifest, 'nope')).toThrow();
    });

    it('returns per-lens provenance entries with name, url, download date and SHA-256', () => {
        const manifest = parseManifest(fixture);
        const entries = provenanceForSources(manifest, ['ekatte', 'geoboundaries-adm0']);
        expect(entries).toHaveLength(2);
        for (const entry of entries) {
            expect(typeof entry.name).toBe('string');
            expect(entry.url).toMatch(/^https?:\/\//);
            expect(typeof entry.downloadedAt).toBe('string');
            expect(entry.sha256).toMatch(/^[0-9a-f]{64}$/);
        }
        expect(entries[0].id).toBe('ekatte');
    });

    it('throws when a lens references a source id missing from the manifest', () => {
        const manifest = parseManifest(fixture);
        expect(() => provenanceForSources(manifest, ['ekatte', 'unknown-source'])).toThrow();
    });
});
