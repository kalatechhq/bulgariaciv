import { describe, expect, it } from 'vitest';
import {
    DataPalettes,
    DivergingPalettes,
    FlagGreen,
    SequentialPalettes,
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
    it('contains no red-green pair in any data palette', () => {
        for (const palette of DataPalettes) {
            const reds = palette.stops.filter(isRedDominant);
            const greens = palette.stops.filter(isGreenDominant);
            expect({ palette: palette.name, reds, greens }).toEqual({
                palette: palette.name,
                reds: [],
                greens: []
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

    it('has diverging palettes with a blue-ish and a red/orange-ish endpoint', () => {
        expect(DivergingPalettes.length).toBeGreaterThanOrEqual(2);
        for (const palette of DivergingPalettes) {
            const first = palette.stops[0];
            const last = palette.stops[palette.stops.length - 1];
            const firstIsBlueOrNeutral = isBlueDominant(first) || !isRedDominant(first);
            expect(firstIsBlueOrNeutral).toBe(true);
            expect(isRedDominant(last) || hexToRgb(last)[0] > hexToRgb(last)[2]).toBe(true);
        }
        const blueVermillion = paletteByName('blue-vermillion');
        expect(blueVermillion.stops[0]).toBe('#0072B2');
        expect(blueVermillion.stops[blueVermillion.stops.length - 1]).toBe('#D55E00');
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
});
