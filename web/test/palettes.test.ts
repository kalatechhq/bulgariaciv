import { describe, expect, it } from 'vitest';
import {
    DataPalettes,
    DivergingPalettes,
    FlagGreen,
    SequentialPalettes,
    buildLensScale,
    buildScale,
    paletteByName
} from '../src/palettes';

function hexToRgb(hex: string): [number, number, number] {
    const value = parseInt(hex.slice(1), 16);
    return [(value >> 16) & 0xff, (value >> 8) & 0xff, value & 0xff];
}

function isRedDominant(hex: string): boolean {
    const [r, g, b] = hexToRgb(hex);
    return r > 120 && r > g + 30 && r > b + 30;
}

function isGreenDominant(hex: string): boolean {
    const [r, g, b] = hexToRgb(hex);
    return g > r + 20 && g > b + 20;
}

function isBlueDominant(hex: string): boolean {
    const [r, g, b] = hexToRgb(hex);
    return b > r + 20 && b > g;
}

describe('palettes', () => {
    it('contains no red-dominant and green-dominant stop together in any data palette', () => {
        for (const palette of DataPalettes) {
            const hasRed = palette.stops.some(isRedDominant);
            const hasGreen = palette.stops.some(isGreenDominant);
            expect({ palette: palette.name, redGreenPair: hasRed && hasGreen }).toEqual({
                palette: palette.name,
                redGreenPair: false
            });
        }
    });

    it('never uses FlagGreen as a data colour', () => {
        const flag = FlagGreen.toLowerCase();
        for (const palette of DataPalettes) {
            for (const stop of palette.stops) {
                expect(stop.toLowerCase()).not.toBe(flag);
            }
        }
    });

    it('has viridis endpoints matching the reference colormap', () => {
        const viridis = paletteByName('viridis');
        expect(viridis.kind).toBe('sequential');
        expect(viridis.stops[0]).toBe('#440154');
        expect(viridis.stops[viridis.stops.length - 1]).toBe('#FDE725');
    });

    it('offers viridis-family sequential palettes', () => {
        const names = SequentialPalettes.map((p) => p.name);
        expect(names).toEqual(expect.arrayContaining(['viridis', 'magma', 'inferno', 'plasma']));
    });

    it('has diverging palettes whose endpoints are not a red-green pair', () => {
        expect(DivergingPalettes.length).toBeGreaterThanOrEqual(2);
        for (const palette of DivergingPalettes) {
            const first = palette.stops[0];
            const last = palette.stops[palette.stops.length - 1];
            const endpointsAreRedGreen =
                (isRedDominant(first) && isGreenDominant(last)) ||
                (isGreenDominant(first) && isRedDominant(last));
            expect({ palette: palette.name, endpointsAreRedGreen }).toEqual({
                palette: palette.name,
                endpointsAreRedGreen: false
            });
        }
    });

    it('has a blue-to-vermillion diverging palette with Okabe-Ito endpoints', () => {
        const blueVermillion = paletteByName('blue-vermillion');
        expect(blueVermillion.kind).toBe('diverging');
        expect(blueVermillion.stops[0]).toBe('#0072B2');
        expect(isBlueDominant(blueVermillion.stops[0])).toBe(true);
        const last = blueVermillion.stops[blueVermillion.stops.length - 1];
        expect(last).toBe('#D55E00');
        expect(hexToRgb(last)[0] > hexToRgb(last)[2]).toBe(true);
    });

    it('has a purple-to-orange diverging palette', () => {
        const purpleOrange = paletteByName('purple-orange');
        expect(purpleOrange.kind).toBe('diverging');
        expect(purpleOrange.stops[0]).toBe('#CC79A7');
        const last = purpleOrange.stops[purpleOrange.stops.length - 1];
        expect(last).toBe('#E69F00');
        expect(hexToRgb(last)[0] > hexToRgb(last)[2]).toBe(true);
    });

    it('buildScale maps the domain endpoints to the palette endpoints', () => {
        const scale = buildScale('viridis', [0, 100]);
        const at0 = scale(0).match(/\d+/g)?.map(Number) ?? [];
        const at100 = scale(100).match(/\d+/g)?.map(Number) ?? [];
        const [r0, g0, b0] = hexToRgb('#440154');
        const [r1, g1, b1] = hexToRgb('#FDE725');
        expect(at0[0]).toBeCloseTo(r0, -1);
        expect(at0[1]).toBeCloseTo(g0, -1);
        expect(at0[2]).toBeCloseTo(b0, -1);
        expect(at100[0]).toBeCloseTo(r1, -1);
        expect(at100[1]).toBeCloseTo(g1, -1);
        expect(at100[2]).toBeCloseTo(b1, -1);
    });

    it('buildScale throws on an unknown palette', () => {
        expect(() => buildScale('red-green', [0, 1])).toThrow();
    });

    it('BuildLensScale_SkewedSequentialDomain_CompressesWithSqrtButKeepsEndpoints', () => {
        // hex population: median ~1.7k against a ~1.4M outlier
        const scale = buildLensScale('viridis', [1, 1432489]);
        expect(scale.isSqrt).toBe(true);
        const [r0, g0, b0] = hexToRgb('#440154');
        const [r1, g1, b1] = hexToRgb('#FDE725');
        const atMin = scale(1).match(/\d+/g)?.map(Number) ?? [];
        const atMax = scale(1432489).match(/\d+/g)?.map(Number) ?? [];
        expect(atMin[0]).toBeCloseTo(r0, -1);
        expect(atMin[1]).toBeCloseTo(g0, -1);
        expect(atMin[2]).toBeCloseTo(b0, -1);
        expect(atMax[0]).toBeCloseTo(r1, -1);
        expect(atMax[1]).toBeCloseTo(g1, -1);
        expect(atMax[2]).toBeCloseTo(b1, -1);
        // the median must land visibly past the darkest stop, not on it
        const linear = buildScale('viridis', [1, 1432489]);
        const sqrtPos = scale.input(1692);
        const linearPos = (1692 - 1) / (1432489 - 1);
        expect(sqrtPos / scale.input(1432489)).toBeGreaterThan(linearPos * 10);
        expect(scale(1692)).not.toBe(linear(1692));
    });

    it('BuildLensScale_MildlySkewedDomain_StaysLinear', () => {
        const scale = buildLensScale('viridis', [50000, 1200000]);
        expect(scale.isSqrt).toBe(false);
        expect(scale.input(700000)).toBe(700000);
    });

    it('BuildLensScale_DivergingPalette_StaysLinearEvenWhenSkewed', () => {
        const scale = buildLensScale('blue-vermillion', [0, 1000000]);
        expect(scale.isSqrt).toBe(false);
    });
});
