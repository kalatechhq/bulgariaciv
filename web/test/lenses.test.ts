import { describe, expect, it } from 'vitest';
import { defaultLens, lensValue, parseLensIndex, validateLens } from '../src/lenses';
import { parseManifest } from '../src/manifest';

const manifest = parseManifest({
    generatedAt: '2026-12-01T16:20:17.8959648+00:00',
    sources: [
        {
            id: 'ekatte',
            name: 'ЕКАТТЕ classifier',
            url: 'https://www.nsi.bg/nrnm/ekatte/zip/download?files_type=json',
            downloadedAt: '2026-12-01T15:22:59.2001283+00:00',
            sizeBytes: 225232,
            sha256: '42b647c7fdddf78095619234b97cf7136306b4f3d7fdc19a1e1f20fa9e5d9b8c'
        }
    ]
});

const validLens = {
    id: 'population-2025',
    level: 'settlement',
    year: 2025,
    palette: 'viridis',
    titles: { bg: 'Население 2025', en: 'Population 2025' },
    unit: { bg: 'души', en: 'people' },
    sourceIds: ['ekatte'],
    file: 'population-2025.json',
    values: { '00014': 1234, '51528': null }
};

describe('lenses', () => {
    it('accepts a valid lens definition', () => {
        const lens = validateLens(validLens, manifest);
        expect(lens.id).toBe('population-2025');
        expect(lens.year).toBe(2025);
    });

    it('accepts an optional percent format for share lenses', () => {
        const lens = validateLens({ ...validLens, format: 'percent' }, manifest);
        expect(lens.format).toBe('percent');
    });

    it('rejects an unknown format', () => {
        expect(() => validateLens({ ...validLens, format: 'permille' }, manifest)).toThrow('format');
    });

    it('accepts a group key and rejects an empty one', () => {
        expect(validateLens({ ...validLens, group: 'population' }, manifest).group).toBe('population');
        expect(() => validateLens({ ...validLens, group: '' }, manifest)).toThrow('group');
    });

    it('treats a null value as missing data, not zero', () => {
        const lens = validateLens(validLens, manifest);
        expect(lensValue(lens, '51528')).toBeNull();
        expect(lensValue(lens, '00014')).toBe(1234);
        expect(lensValue(lens, '99999')).toBeNull();
    });

    it('rejects a lens with a missing required field', () => {
        const { titles, ...withoutTitles } = validLens;
        void titles;
        expect(() => validateLens(withoutTitles, manifest)).toThrow();
    });

    it('rejects a non-numeric year', () => {
        expect(() => validateLens({ ...validLens, year: '2025' }, manifest)).toThrow();
    });

    it('rejects an unknown level', () => {
        expect(() => validateLens({ ...validLens, level: 'adm3' }, manifest)).toThrow();
    });

    it('rejects empty sourceIds', () => {
        expect(() => validateLens({ ...validLens, sourceIds: [] }, manifest)).toThrow();
    });

    it('rejects sourceIds that are not in the manifest', () => {
        expect(() => validateLens({ ...validLens, sourceIds: ['not-registered'] }, manifest)).toThrow();
    });

    it('rejects non-numeric, non-null values entries', () => {
        expect(() =>
            validateLens({ ...validLens, values: { '00014': 'many' } }, manifest)
        ).toThrow();
    });

    it('parses the lens index as metadata only, without the values map', () => {
        const index = parseLensIndex([validLens]);
        expect(index).toHaveLength(1);
        expect(index[0].id).toBe('population-2025');
        expect('values' in index[0]).toBe(false);
    });

    it('parses an empty lens index', () => {
        expect(parseLensIndex([])).toEqual([]);
    });

    it('rejects a malformed lens index', () => {
        expect(() => parseLensIndex([{ id: 'x' }])).toThrow();
        expect(() => parseLensIndex('nope')).toThrow();
    });
});

describe('defaultLens', () => {
    const entry = (id: string, level: string, group?: string) => ({
        id,
        level,
        year: 2026,
        palette: 'viridis',
        titles: { bg: id, en: id },
        unit: { bg: 'x', en: 'x' },
        ...(group ? { group } : {}),
        sourceIds: ['ekatte'],
        file: id + '.json'
    });

    it('prefers the hex-level population lens on first load', () => {
        const index = parseLensIndex([
            entry('elections-turnout', 'hex', 'elections'),
            entry('population-2025', 'adm2', 'population'),
            entry('population-hex-2026', 'hex', 'population')
        ]);
        expect(defaultLens(index)?.id).toBe('population-hex-2026');
    });

    it('falls back to any hex lens, then to the first lens, then to null', () => {
        expect(defaultLens(parseLensIndex([entry('elections-turnout', 'hex', 'elections'), entry('population-2025', 'adm2', 'population')]))?.id)
            .toBe('elections-turnout');
        expect(defaultLens(parseLensIndex([entry('population-2025', 'adm2', 'population')]))?.id).toBe('population-2025');
        expect(defaultLens([])).toBeNull();
    });
});
