// @vitest-environment happy-dom
import { describe, expect, it } from 'vitest';

import type { BaseData } from '../src/map';

import { buildSearchIndex, searchEntries } from '../src/search';


function feature(id: string, properties: Record<string, unknown>, coordinates: [number, number] | unknown) {
    return {
        type: 'Feature' as const,
        id,
        properties,
        geometry: { type: 'Point', coordinates } as never
    };
}

function polygonFeature(id: string, properties: Record<string, unknown>, ring: number[][]) {
    return {
        type: 'Feature' as const,
        id,
        properties,
        geometry: { type: 'Polygon', coordinates: [ring] } as never
    };
}

const baseData: BaseData = {
    hex: { type: 'FeatureCollection', features: [] },
    adm0: { type: 'FeatureCollection', features: [] },
    adm1: {
        type: 'FeatureCollection',
        features: [
            polygonFeature('22928101B16069235588997', { shapeID: '22928101B16069235588997', shapeName: 'Blagoevgrad' }, [
                [22, 41],
                [24, 41],
                [24, 42],
                [22, 42],
                [22, 41]
            ])
        ]
    },
    adm2: {
        type: 'FeatureCollection',
        features: [
            polygonFeature('11073933B77595570161149', { shapeID: '11073933B77595570161149', shapeName: 'Velingrad' }, [
                [23, 41.5],
                [23.9, 41.5],
                [23.9, 42],
                [23, 42],
                [23, 41.5]
            ])
        ]
    },
    settlements: {
        type: 'FeatureCollection',
        features: [
            feature('00014', { ekatte: '00014', name: 'Абланица', nameEn: 'Ablanitsa' }, [23.934077, 41.537781]),
            feature('68134', { ekatte: '68134', name: 'София', nameEn: 'Sofia' }, [23.3219, 42.6977])
        ]
    }
};

describe('buildSearchIndex', () => {
    it('indexes settlements with coordinates and admin shapes with a bbox centre', () => {
        const index = buildSearchIndex(baseData);
        const sofia = index.find((entry) => entry.key === '68134');
        expect(sofia).toMatchObject({ level: 'settlement', name: 'София', nameEn: 'Sofia', lon: 23.3219, lat: 42.6977 });
        const velingrad = index.find((entry) => entry.key === '11073933B77595570161149');
        expect(velingrad?.level).toBe('adm2');
        expect(velingrad?.lon).toBeCloseTo(23.45);
        expect(velingrad?.lat).toBeCloseTo(41.75);
        const blagoevgrad = index.find((entry) => entry.level === 'adm1');
        expect(blagoevgrad?.name).toBe('Blagoevgrad');
    });

    it('skips settlements without usable coordinates', () => {
        const data: BaseData = {
            ...baseData,
            settlements: {
                type: 'FeatureCollection',
                features: [feature('99999', { ekatte: '99999', name: 'НямаКоординати', nameEn: 'NoCoords' }, undefined)]
            }
        };
        expect(buildSearchIndex(data).some((entry) => entry.key === '99999')).toBe(false);
    });
});

describe('searchEntries', () => {
    const index = buildSearchIndex(baseData);

    it('matches Bulgarian names, Latin names and is case- and diacritic-insensitive', () => {
        expect(searchEntries(index, 'софия').map((e) => e.key)).toEqual(['68134']);
        expect(searchEntries(index, 'SOFIA').map((e) => e.key)).toEqual(['68134']);
        expect(searchEntries(index, 'ablanitsa').map((e) => e.key)).toEqual(['00014']);
        expect(searchEntries(index, 'vélíngrád'.normalize('NFD')).map((e) => e.level)).toEqual(['adm2']);
    });

    it('ranks prefix matches before substring matches and caps the results', () => {
        const many = buildSearchIndex({
            ...baseData,
            settlements: {
                type: 'FeatureCollection',
                features: [1, 2, 3, 4, 5, 6, 7, 8, 9, 10].map((n) =>
                    feature(`s${n}`, { ekatte: `s${n}`, name: `Село ${n}`, nameEn: `Village ${n}` }, [23, 42])
                )
            }
        });
        const results = searchEntries(many, 'село', 5);
        expect(results).toHaveLength(5);
        expect(results[0].name).toBe('Село 1');
    });

    it('returns nothing for an empty query or no matches', () => {
        expect(searchEntries(index, '   ')).toEqual([]);
        expect(searchEntries(index, 'zzz-no-such-place')).toEqual([]);
    });
});
