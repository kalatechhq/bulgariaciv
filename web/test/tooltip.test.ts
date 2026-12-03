// @vitest-environment happy-dom
import { describe, expect, it } from 'vitest';

import type { LensDefinition } from '../src/lenses';

import { tooltipLines } from '../src/tooltip';


const lens: LensDefinition = {
    id: 'population-density-2025',
    level: 'adm2',
    year: 2025,
    palette: 'plasma',
    titles: { bg: 'Гъстота', en: 'Density' },
    unit: { bg: 'души/км²', en: 'people/km²' },
    sourceIds: ['nsi'],
    file: 'population-density-2025.json',
    values: {}
};

describe('tooltipLines', () => {
    it('shows the localized settlement name plus the lens value and unit', () => {
        const settlementLens = { ...lens, level: 'settlement' as const, unit: { bg: 'души', en: 'people' } };
        const lines = tooltipLines('bg', settlementLens, 'settlement', { name: 'София', nameEn: 'Sofia', hasValue: true, value: 1287117 });
        expect(lines[0]).toBe('София');
        expect(lines[1]).toContain('души');
        expect(lines[1]).toContain('287');
        expect(lines).toHaveLength(2);
    });

    it('uses the English name and formats small shares with two digits', () => {
        const shareLens = { ...lens, level: 'hex' as const, unit: { bg: 'дял', en: 'share' } };
        const lines = tooltipLines('en', shareLens, 'hex', { hasValue: true, value: 0.712 });
        expect(lines).toEqual(['0.71 share']);
    });

    it('renders percent lenses as percentages without repeating the unit', () => {
        const shareLens = { ...lens, level: 'hex' as const, format: 'percent' as const, unit: { bg: 'дял от действителните гласове', en: 'share of valid votes' } };
        expect(tooltipLines('en', shareLens, 'hex', { hasValue: true, value: 0.712 })).toEqual(['71.2%']);
        expect(tooltipLines('bg', shareLens, 'hex', { hasValue: true, value: 0.71 })).toEqual(['71 %']);
    });

    it('marks a named feature as no-data when the lens has no value for it', () => {
        expect(tooltipLines('en', lens, 'adm2', { shapeName: 'Velingrad', hasValue: false, value: null })).toEqual([
            'Velingrad',
            'No data'
        ]);
    });

    it('returns only the name when no lens is active', () => {
        expect(tooltipLines('bg', null, 'adm1', { shapeName: 'Blagoevgrad' })).toEqual(['Blagoevgrad']);
    });

    it('returns nothing for a nameless hex without a lens', () => {
        expect(tooltipLines('en', null, 'hex', { id: 'h6-17' })).toEqual([]);
    });

    it('shows the hex cell size (areaKm2) in the hex tooltip', () => {
        expect(tooltipLines('en', null, 'hex', { id: 'h6-17', areaKm2: 101.5 })).toEqual(['101.5 km²']);
        expect(tooltipLines('bg', null, 'hex', { id: 'h6-17', areaKm2: 101.5 })).toEqual(['101,5 км²']);
    });

    it('puts the lens value first and the hex size as the secondary line', () => {
        const hexLens = { ...lens, level: 'hex' as const };
        expect(tooltipLines('en', hexLens, 'hex', { id: 'h6-17', areaKm2: 101.5, hasValue: true, value: 42 })).toEqual([
            expect.stringContaining('42'),
            '101.5 km²'
        ]);
    });

    it('appends the pick-a-lens hint to a pinned card when no lens is active', () => {

        expect(tooltipLines('en', null, 'hex', { id: 'h6-17' }, true)).toEqual([
            'Pick a lens from the menu above to see values on the map.'
        ]);
        // hover (not pinned) stays silent on a nameless hex without a lens
        expect(tooltipLines('en', null, 'hex', { id: 'h6-17' })).toEqual([]);
    });

    it('appends the wrong-level hint to a pinned card when the lens lives on another level', () => {

        expect(tooltipLines('bg', lens, 'hex', { hasValue: true, value: 42 }, true)).toEqual([
            'Този слой няма данни на това ниво — сменете мащаба или слоя.'
        ]);
    });

    it('ignores a lens whose level differs from the hovered feature (no stale values)', () => {
        // the fixture lens is adm2; a hex carrying stale value props must not show them
        expect(tooltipLines('en', lens, 'hex', { hasValue: true, value: 42 })).toEqual([]);
        expect(tooltipLines('en', lens, 'adm2', { shapeName: 'Velingrad', hasValue: true, value: 42 })).toEqual([
            'Velingrad',
            expect.stringContaining('people/km²')
        ]);
    });
});
