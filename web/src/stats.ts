// Pure statistics helpers for the sidebar and the legend: which values count
// as data (missing is null, never zero), the median headline stat, the
// highest/lowest named entries, the distribution histogram and locale-aware
// number formatting.

export function numericValues(values: Record<string, number | null>): number[] {
    return Object.values(values).filter((v): v is number => typeof v === 'number' && Number.isFinite(v));
}

export function median(values: number[]): number | null {
    if (values.length === 0) {
        return null;
    }
    const sorted = [...values].sort((a, b) => a - b);
    const mid = Math.floor(sorted.length / 2);
    return sorted.length % 2 === 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
}

export interface ExtremeEntry {
    key: string;
    name: string;
    value: number;
}

export interface Extremes {
    highest: ExtremeEntry[];
    lowest: ExtremeEntry[];
}

// Top/bottom `count` named entries by value. Nulls are missing data and are
// never ranked as zero.
export function extremes(
    values: Record<string, number | null>,
    nameOf: (key: string) => string,
    count: number
): Extremes {
    const entries: ExtremeEntry[] = [];
    for (const [key, value] of Object.entries(values)) {
        if (typeof value === 'number' && Number.isFinite(value)) {
            entries.push({ key, name: nameOf(key), value });
        }
    }
    const byValueDesc = [...entries].sort((a, b) => b.value - a.value);
    const byValueAsc = [...entries].sort((a, b) => a.value - b.value);
    return { highest: byValueDesc.slice(0, count), lowest: byValueAsc.slice(0, count) };
}

export interface HistogramBin {
    x0: number;
    x1: number;
    count: number;
}

// Linear bins over [min, max]; the max value falls into the last bin.
export function histogram(values: number[], binCount: number): HistogramBin[] {
    if (values.length === 0 || binCount <= 0) {
        return [];
    }
    const min = Math.min(...values);
    const max = Math.max(...values);
    if (min === max) {
        return [{ x0: min, x1: max, count: values.length }];
    }
    const bins: HistogramBin[] = [];
    const width = (max - min) / binCount;
    for (let i = 0; i < binCount; i++) {
        bins.push({ x0: min + width * i, x1: min + width * (i + 1), count: 0 });
    }
    for (const value of values) {
        const index = Math.min(binCount - 1, Math.floor((value - min) / width));
        bins[index].count++;
    }
    return bins;
}

export function formatNumber(lang: string, value: number, maximumFractionDigits = 0): string {
    return new Intl.NumberFormat(lang === 'bg' ? 'bg-BG' : 'en-GB', { maximumFractionDigits }).format(value);
}

export type ValueFormat = 'number' | 'percent';

function fractionDigitsFor(value: number): number {
    const magnitude = Math.abs(value);
    if (magnitude !== 0 && magnitude < 1) {
        return 2;
    }
    return magnitude < 100 ? 1 : 0;
}

// Human display of a lens value: shares (0..1) become percentages
// ("71,2 %" in bg, "71.2%" in en), plain numbers stay grouped numbers.
export function formatLensValue(lang: string, value: number, format: ValueFormat = 'number'): string {
    if (format === 'percent') {
        const percent = value * 100;
        return `${formatNumber(lang, percent, fractionDigitsFor(percent))}${lang === 'bg' ? ' %' : '%'}`;
    }
    return formatNumber(lang, value, fractionDigitsFor(value));
}
