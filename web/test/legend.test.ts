// @vitest-environment happy-dom
import { describe, expect, it } from 'vitest';

import { renderLegend, type LegendModel } from '../src/legend';


function model(overrides: Partial<LegendModel> = {}): LegendModel {
    return {
        lang: 'en',
        title: 'Population density as of 31 Dec 2025',
        year: 2025,
        yearLabel: 'Year',
        sourcesLine: 'NSI · geoBoundaries',
        paletteName: 'plasma',
        domain: [3, 900],
        unit: 'people/km²',
        format: 'number',
        values: [3, 5, 5, 8, 12, 30, 60, 120, 400, 900],
        marker: { value: 58, label: 'Bulgaria 58 people/km²' },
        noDataLabel: 'No data',
        ...overrides
    };
}

describe('renderLegend', () => {
    it('clears the card when no lens is active', () => {
        const legend = document.createElement('div');
        legend.textContent = 'old';
        renderLegend(legend, null);
        expect(legend.textContent).toBe('');
    });

    it('renders the title, year, sources and the no-data row', () => {
        const legend = document.createElement('div');
        renderLegend(legend, model());
        expect(legend.querySelector('.legend-title')?.textContent).toContain('Population density');
        expect(legend.querySelector('.legend-year')?.textContent).toBe('Year 2025');
        expect(legend.querySelector('.legend-sources')?.textContent).toBe('NSI · geoBoundaries');
        expect(legend.querySelector('.legend-row')?.textContent).toContain('No data');
    });

    it('draws one bar per non-empty histogram bin and the marker with its label', () => {
        const legend = document.createElement('div');
        renderLegend(legend, model());
        const bars = legend.querySelectorAll('svg > rect');
        expect(bars.length).toBeGreaterThan(0);
        expect(bars.length).toBeLessThanOrEqual(24);
        const lines = legend.querySelectorAll('svg > line');
        expect(lines).toHaveLength(1);
        const texts = [...legend.querySelectorAll('svg > text')].map((el) => el.textContent);
        expect(texts).toContain('Bulgaria 58 people/km²');
        expect(texts.some((text) => text?.includes('900'))).toBe(true);
        expect(texts.some((text) => text?.includes('3'))).toBe(true);
    });

    it('skips the marker line when there is no marker', () => {
        const legend = document.createElement('div');
        renderLegend(legend, model({ marker: null }));
        expect(legend.querySelectorAll('svg > line')).toHaveLength(0);
    });

    it('formats percent lenses as percentages in the min/max labels', () => {
        const legend = document.createElement('div');
        renderLegend(legend, model({ domain: [0, 1], format: 'percent', values: [0, 0.5, 1], marker: { value: 0.71, label: 'median 71%' } }));
        const texts = [...legend.querySelectorAll('svg > text')].map((el) => el.textContent);
        expect(texts).toContain('≤ 0%');
        expect(texts).toContain('≥ 100%');
    });

    it('clamps the marker so a long Bulgarian label stays inside the chart', () => {
        const legend = document.createElement('div');
        const label = '0,26 дял гласували от избирателите';
        renderLegend(legend, model({ domain: [0, 1], values: [0, 0.26, 0.5, 1], marker: { value: 0.26, label } }));
        const line = legend.querySelector('svg > line');
        const x = Number(line?.getAttribute('x1'));
        expect(x).toBeGreaterThanOrEqual(label.length * 2.6 - 1);
        expect(x).toBeLessThanOrEqual(260 - label.length * 2.6 + 1);
    });
});
