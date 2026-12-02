// @vitest-environment happy-dom
import { describe, expect, it } from 'vitest';

import { parseSummary } from '../src/summary';


const valid = {
    generatedAt: '2026-12-01T22:12:50+00:00',
    settlementsTotal: 5256,
    withCoordinates: 5252,
    withoutCoordinates: 4,
    withoutCoordinatesEkatte: ['51528'],
    admin: { adm0: 1, adm1: 28, adm2: 265 },
    hexGrid: {
        projection: 'Lambert_Azimuthal_Equal_Area',
        hexCornerToCornerM: 12500,
        hexAreaKm2: 101.487,
        gridHexes: 2080,
        landHexes: 1085
    },
    assignment: { settlementsAssignedToHex: 5252, settlementsUnassigned: 4 },
    elections: [],
    populationLens2025: {
        municipalities: 265,
        reconciliation: { nationalSum: 6423207, officialNationalTotal: 6423207 },
        adm2AreaKm2: 110877.26
    },
    attribution: {
        geometry: 'geoBoundaries (CC BY 4.0 / ODbL) — https://www.geoboundaries.org/',
        credits: 'credits text'
    }
};

describe('parseSummary', () => {
    it('extracts the country profile numbers and attribution from a valid summary', () => {
        const summary = parseSummary(valid);
        expect(summary.nationalPopulation).toBe(6423207);
        expect(summary.countryAreaKm2).toBe(110877.26);
        expect(summary.landHexes).toBe(1085);
        expect(summary.hexAreaKm2).toBe(101.487);
        expect(summary.adminAdm1).toBe(28);
        expect(summary.adminAdm2).toBe(265);
        expect(summary.settlementsTotal).toBe(5256);
        expect(summary.attributionGeometry).toContain('geoBoundaries');
    });

    it('keeps national population null when the population lens block is absent', () => {
        const { populationLens2025, ...rest } = valid;
        void populationLens2025;
        const summary = parseSummary(rest);
        expect(summary.nationalPopulation).toBeNull();
        expect(summary.countryAreaKm2).toBeNull();
    });

    it('rejects a summary without the grid and admin blocks', () => {
        expect(() => parseSummary({ generatedAt: 'x' })).toThrow('Invalid summary');
    });

    it('rejects non-numeric counts', () => {
        expect(() => parseSummary({ ...valid, admin: { adm0: 1, adm1: '28', adm2: 265 } })).toThrow(
            'Invalid summary'
        );
    });
});
