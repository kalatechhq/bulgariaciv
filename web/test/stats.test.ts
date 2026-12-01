// @vitest-environment happy-dom
import { describe, expect, it } from 'vitest';

import { extremes, formatLensValue, formatNumber, histogram, median, numericValues } from '../src/stats';


describe('numericValues', () => {
    it('keeps only finite numbers, dropping nulls (missing is null, never zero)', () => {
        expect(numericValues({ a: 1, b: null, c: 2.5, d: 'x' as unknown as null })).toEqual([1, 2.5]);
    });
});

describe('median', () => {
    it('returns the middle value of an odd count and the mean of the middle two for an even count', () => {
        expect(median([3, 1, 2])).toBe(2);
        expect(median([4, 1, 3, 2])).toBe(2.5);
    });

    it('returns null for an empty list', () => {
        expect(median([])).toBeNull();
    });
});

describe('extremes', () => {
    const nameOf = (key: string): string => `name-${key}`;

    it('returns the highest and lowest named entries, skipping missing values', () => {
        const result = extremes({ a: 10, b: null, c: 1, d: 7, e: 3, f: 9, g: 2 }, nameOf, 3);
        expect(result.highest.map((entry) => entry.key)).toEqual(['a', 'f', 'd']);
        expect(result.lowest.map((entry) => entry.key)).toEqual(['c', 'g', 'e']);
        expect(result.highest[0]).toEqual({ key: 'a', name: 'name-a', value: 10 });
    });

    it('caps each side at the requested count', () => {
        const result = extremes({ a: 1, b: 2, c: 3, d: 4 }, nameOf, 2);
        expect(result.highest).toHaveLength(2);
        expect(result.lowest).toHaveLength(2);
    });
});

describe('histogram', () => {
    it('bins values linearly between min and max, inclusive of both ends', () => {
        const bins = histogram([0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10], 5);
        expect(bins).toHaveLength(5);
        expect(bins.reduce((sum, bin) => sum + bin.count, 0)).toBe(11);
        expect(bins[0].x0).toBe(0);
        expect(bins[4].x1).toBe(10);
        expect(bins[0].count).toBe(2); // 0, 1 (2 lands in the next bin)
        expect(bins[4].count).toBe(3); // 8, 9, 10 (max included in the last bin)
    });

    it('returns a single bin when all values are equal', () => {
        const bins = histogram([5, 5, 5], 8);
        expect(bins).toHaveLength(1);
        expect(bins[0].count).toBe(3);
    });

    it('returns no bins for no values', () => {
        expect(histogram([], 8)).toEqual([]);
    });
});

describe('formatNumber', () => {
    it('formats with locale separators and limited fraction digits', () => {
        expect(formatNumber('en', 6423207)).toBe('6,423,207');
        // bg-BG groups with a narrow no-break space (U+202F)
        expect(formatNumber('bg', 6423207)).toBe(new Intl.NumberFormat('bg-BG').format(6423207));
        expect(formatNumber('bg', 6423207)).toContain('423');
        expect(formatNumber('en', 57.92, 1)).toBe('57.9');
    });
});

describe('formatLensValue', () => {
    it('formats percent lenses as locale percentages', () => {
        expect(formatLensValue('en', 0.712, 'percent')).toBe('71.2%');
        expect(formatLensValue('bg', 0.71, 'percent')).toBe('71 %');
        expect(formatLensValue('en', 1, 'percent')).toBe('100%');
    });

    it('formats plain numbers with magnitude-based digits', () => {
        expect(formatLensValue('en', 0.712, 'number')).toBe('0.71');
        expect(formatLensValue('en', 57.92, 'number')).toBe('57.9');
        expect(formatLensValue('en', 6423207, 'number')).toBe('6,423,207');
    });
});
