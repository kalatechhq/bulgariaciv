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
        const lines = tooltipLines('bg', lens, 'settlement', { name: 'София', nameEn: 'Sofia', hasValue: true, value: 1287117 });
        expect(lines[0]).toBe('София');
        expect(lines[1]).toContain('души/км²');
        expect(lines[1]).toContain('287');
        expect(lines).toHaveLength(2);
    });

    it('uses the English name and formats small shares with two digits', () => {
        const shareLens = { ...lens, unit: { bg: 'дял', en: 'share' } };
        const lines = tooltipLines('en', shareLens, 'hex', { hasValue: true, value: 0.712 });
        expect(lines).toEqual(['0.71 share']);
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
});
