// @vitest-environment happy-dom
import { describe, expect, it } from 'vitest';

import { pickCityLabels, type SettlementPoint } from '../src/labels';


const settlements: SettlementPoint[] = [
    { ekatte: '68134', name: 'София', nameEn: 'Sofia', lon: 23.32, lat: 42.7, kind: 1 },
    { ekatte: '56784', name: 'Пловдив', nameEn: 'Plovdiv', lon: 24.74, lat: 42.15, kind: 1 },
    { ekatte: '10135', name: 'Варна', nameEn: 'Varna', lon: 27.91, lat: 43.21, kind: 1 },
    { ekatte: '00014', name: 'Абланица', nameEn: 'Ablanitsa', lon: 23.93, lat: 41.54, kind: 3 },
    { ekatte: '99999', name: 'БезКоординати', nameEn: 'NoCoords', lon: NaN, lat: NaN, kind: 3 }
];

describe('pickCityLabels', () => {
    it('ranks by the population lookup and caps the count', () => {
        const populationOf = (ekatte: string): number | null =>
            ({ '68134': 1287117, '56784': 377252, '10135': 354742 }[ekatte] ?? null);
        const labels = pickCityLabels(settlements, populationOf, 2);
        expect(labels.map((l) => l.ekatte)).toEqual(['68134', '56784']);
        expect(labels[0].population).toBe(1287117);
    });

    it('falls back to towns/cities (kind 1) first when no populations are available', () => {
        const labels = pickCityLabels(settlements, () => null, 10);
        expect(labels.every((l) => l.population === null)).toBe(true);
        expect(labels.slice(0, 3).map((l) => l.ekatte)).toEqual(['68134', '56784', '10135']);
    });

    it('skips settlements without usable coordinates', () => {
        const labels = pickCityLabels(settlements, () => 5, 15);
        expect(labels.some((l) => l.ekatte === '99999')).toBe(false);
    });
});
