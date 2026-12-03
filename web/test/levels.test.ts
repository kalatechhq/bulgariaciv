import { describe, expect, it } from 'vitest';
import { LEVEL_FLY_ZOOM, LEVEL_ZOOM_BANDS, LEVELS, lensChangeFlyZoom, levelAtZoom } from '../src/levels';

describe('levelAtZoom', () => {
    it('returns hex below zoom 7.5', () => {
        expect(levelAtZoom(0)).toBe('hex');
        expect(levelAtZoom(7.49)).toBe('hex');
    });

    it('returns adm1 from zoom 7.5 up to 9', () => {
        expect(levelAtZoom(7.5)).toBe('adm1');
        expect(levelAtZoom(8.99)).toBe('adm1');
    });

    it('returns adm2 from zoom 9 up to 10.5', () => {
        expect(levelAtZoom(9)).toBe('adm2');
        expect(levelAtZoom(10.49)).toBe('adm2');
    });

    it('returns settlement from zoom 10.5 up', () => {
        expect(levelAtZoom(10.5)).toBe('settlement');
        expect(levelAtZoom(20)).toBe('settlement');
    });
});

describe('level bands', () => {
    it('has a fly zoom inside every level band', () => {
        for (const level of LEVELS) {
            const [min, max] = LEVEL_ZOOM_BANDS[level];
            expect(LEVEL_FLY_ZOOM[level]).toBeGreaterThanOrEqual(min);
            expect(LEVEL_FLY_ZOOM[level]).toBeLessThan(max);
            expect(levelAtZoom(LEVEL_FLY_ZOOM[level])).toBe(level);
        }
    });
});

describe('lensChangeFlyZoom', () => {
    it('flies out to the lens level band when zoomed in past it', () => {
        expect(lensChangeFlyZoom(12, 'hex')).toBe(LEVEL_FLY_ZOOM.hex);
        expect(lensChangeFlyZoom(11.5, 'adm2')).toBe(LEVEL_FLY_ZOOM.adm2);
    });

    it('stays put when the lens level band is at or above the current zoom', () => {
        // adm2 lens picked in the country view: colours are zoom-persistent, no zoom-in
        expect(lensChangeFlyZoom(6, 'adm2')).toBeNull();
        expect(lensChangeFlyZoom(6, 'adm1')).toBeNull();
        // already inside the lens's own band
        expect(lensChangeFlyZoom(LEVEL_FLY_ZOOM.adm2, 'adm2')).toBeNull();
        expect(lensChangeFlyZoom(6, 'hex')).toBeNull();
    });
});
