// Colorblind-safe palettes only. FlagGreen is reserved exclusively for
// hover/selection accents and never appears in a data palette. No palette
// mixes a red-dominant and a green-dominant stop (no red-green ramps).
// Missing data is not a colour: it is rendered as a hatch (see legend.ts).
import { interpolateRgbBasis, scaleDiverging, scaleSequential } from 'd3';
import type { ScaleDiverging, ScaleSequential } from 'd3';

export const FlagGreen = '#00966E';

export type PaletteKind = 'sequential' | 'diverging';

export interface Palette {
    name: string;
    kind: PaletteKind;
    stops: string[];
}

// Viridis-family sequential ramps (matplotlib reference colormaps, sampled
// at five evenly spaced stops).
export const SequentialPalettes: Palette[] = [
    {
        name: 'viridis',
        kind: 'sequential',
        stops: ['#440154', '#3B528B', '#21918C', '#5EC962', '#FDE725']
    },
    {
        name: 'magma',
        kind: 'sequential',
        stops: ['#000004', '#51127C', '#B73779', '#FB8861', '#FCFFA4']
    },
    {
        name: 'inferno',
        kind: 'sequential',
        stops: ['#000004', '#57106E', '#BC3754', '#F98E09', '#FCFFA4']
    },
    {
        name: 'plasma',
        kind: 'sequential',
        stops: ['#0D0887', '#7E03A8', '#CC4778', '#F89540', '#F0F921']
    }
];

// Diverging ramps built from Okabe-Ito colourblind-safe hues through a
// neutral midpoint: blue <-> vermillion and purple <-> orange.
export const DivergingPalettes: Palette[] = [
    {
        name: 'blue-vermillion',
        kind: 'diverging',
        stops: ['#0072B2', '#7BAFDD', '#F0F0F0', '#F2A582', '#D55E00']
    },
    {
        name: 'purple-orange',
        kind: 'diverging',
        stops: ['#CC79A7', '#E3B8D4', '#F0F0F0', '#F5D9A8', '#E69F00']
    }
];

export const DataPalettes: Palette[] = [...SequentialPalettes, ...DivergingPalettes];

export function paletteByName(name: string): Palette {
    const palette = DataPalettes.find((candidate) => candidate.name === name);
    if (!palette) {
        throw new Error(`Unknown palette: ${name}`);
    }
    return palette;
}

export type ColorScale = ScaleSequential<string, never> | ScaleDiverging<string, never>;

export function buildScale(paletteName: string, domain: [number, number]): ColorScale {
    const palette = paletteByName(paletteName);
    const interpolator = interpolateRgbBasis(palette.stops);
    if (palette.kind === 'diverging') {
        const [min, max] = domain;
        const mid = (min + max) / 2;
        return scaleDiverging(interpolator).domain([min, mid, max]);
    }
    return scaleSequential(interpolator).domain(domain);
}

// A lens colour scale with square-root compression for heavily skewed
// non-negative domains (population counts: one Sofia hex at ~1.4M against a
// median of ~1.7k). A linear ramp over such a domain puts virtually every
// feature in the darkest stop, so the map shows no colour variation at all.
// The sqrt keeps both domain endpoints exact. Diverging palettes (they centre
// on zero) and mildly skewed domains stay linear.
const SKEW_RATIO = 100;

export interface LensScale {
    (value: number): string;
    // The transformed input the ramp runs on, for MapLibre expressions.
    input(value: number): number;
    isSqrt: boolean;
}

export function buildLensScale(paletteName: string, domain: [number, number]): LensScale {
    const palette = paletteByName(paletteName);
    const [min, max] = domain;
    const skewed = palette.kind === 'sequential' && min >= 0 && max > 0 && max > SKEW_RATIO * Math.max(min, 1);
    const transform = skewed ? (value: number) => Math.sqrt(Math.max(value, 0)) : (value: number) => value;
    const scale = buildScale(paletteName, [transform(min), transform(max)]);
    const lensScale = ((value: number) => scale(transform(value))) as LensScale;
    lensScale.input = transform;
    lensScale.isSqrt = skewed;
    return lensScale;
}
