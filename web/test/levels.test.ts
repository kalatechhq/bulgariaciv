import { describe, expect, it } from 'vitest';
import { LEVEL_FLY_ZOOM, LEVEL_ZOOM_BANDS, LEVELS, levelAtZoom } from '../src/levels';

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
