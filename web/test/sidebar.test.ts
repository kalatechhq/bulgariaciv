// @vitest-environment happy-dom
import { describe, expect, it } from 'vitest';

import { renderSidebar, type SidebarModel } from '../src/sidebar';

import { parseSummary } from '../src/summary';

import { buildSearchIndex, type SearchEntry } from '../src/search';

import type { BaseData } from '../src/map';


const summary = parseSummary({
    generatedAt: '2026-12-01T22:12:50+00:00',
    settlementsTotal: 5256,
    admin: { adm0: 1, adm1: 28, adm2: 265 },
    hexGrid: { landHexes: 1085, hexAreaKm2: 101.487, gridHexes: 2080 },
    populationLens2025: {
        reconciliation: { nationalSum: 6423207 },
        adm2AreaKm2: 110877.26
    },
    attribution: { geometry: 'geoBoundaries (CC BY 4.0)', credits: 'credits' }
});

const baseData: BaseData = {
    hex: { type: 'FeatureCollection', features: [] },
    adm0: { type: 'FeatureCollection', features: [] },
    adm1: { type: 'FeatureCollection', features: [] },
    adm2: {
        type: 'FeatureCollection',
        features: [
            {
                type: 'Feature',
                id: 'm1',
                properties: { shapeID: 'm1', shapeName: 'Velingrad' },
                geometry: { type: 'Polygon', coordinates: [[[23, 41], [24, 41], [24, 42], [23, 42], [23, 41]]] }
            }
        ]
    },
    settlements: {
        type: 'FeatureCollection',
        features: [
            {
                type: 'Feature',
                id: '68134',
                properties: { ekatte: '68134', name: 'София', nameEn: 'Sofia' },
                geometry: { type: 'Point', coordinates: [23.3219, 42.6977] }
            }
        ]
    }
};

function model(overrides: Partial<SidebarModel> = {}): SidebarModel {
    return {
        lang: 'en',
        provenanceOpen: false,
        summary,
        format: 'number',
        selected: null,
        headline: { value: 57.9, format: 'number', color: '#123456', unit: 'people/km²', label: 'Population density' },
        extremes: {
            highest: [{ key: 'm1', name: 'Velingrad', value: 328.9 }],
            lowest: [{ key: 'm2', name: 'Rudozem', value: 11.2 }]
        },
        extremesAmong: 'municipalities with data',
        extremesUnit: 'people/km²',
        searchIndex: buildSearchIndex(baseData),
        ...overrides
    };
}

function noopCallbacks(): { onLangChange: (lang: never) => void; onProvenanceToggle: () => void; onPick: (entry: SearchEntry) => void } {
    return { onLangChange: () => undefined, onProvenanceToggle: () => undefined, onPick: () => undefined };
}

describe('renderSidebar', () => {
    it('renders the brand, the whole-country profile and the headline stat', () => {
        const sidebar = document.createElement('aside');
        renderSidebar(sidebar, model(), noopCallbacks());
        expect(sidebar.querySelector('.brand-name')?.textContent).toBe('HexBG');
        expect(sidebar.querySelector('.brand-tagline')?.textContent).toContain('Bulgaria');
        expect(sidebar.querySelector('.country-name')?.textContent).toBe('Bulgaria');
        expect(sidebar.textContent).toContain('Population (2025)');
        expect(sidebar.textContent).toContain('6,423,207 people');
        expect(sidebar.querySelector('.headline-value')?.textContent).toBe('57.9');
        expect(sidebar.querySelector('.headline-label')?.textContent).toBe('people/km² · Population density');
        expect(sidebar.querySelector('.map-hint')?.textContent).toContain('Tap a hexagon');
    });

    it('renders the extremes in highest and lowest columns', () => {
        const sidebar = document.createElement('aside');
        renderSidebar(sidebar, model(), noopCallbacks());
        expect(sidebar.querySelector('.extremes-heading')?.textContent).toBe('Extremes');
        expect(sidebar.querySelector('.extremes-sub')?.textContent).toBe('municipalities with data · people/km²');
        const names = [...sidebar.querySelectorAll('.extreme-name')].map((el) => el.textContent);
        expect(names).toEqual(['Velingrad', 'Rudozem']);
        const values = [...sidebar.querySelectorAll('.extreme-value')].map((el) => el.textContent);
        expect(values[0]).toContain('329');
        expect(values[1]).toContain('11.2');
    });

    it('localizes to Bulgarian', () => {
        const sidebar = document.createElement('aside');
        renderSidebar(sidebar, model({ lang: 'bg' }), noopCallbacks());
        expect(sidebar.querySelector('.country-name')?.textContent).toBe('България');
        expect(sidebar.textContent).toContain(`${new Intl.NumberFormat('bg-BG').format(6423207)} души`);
        expect(sidebar.querySelector('.brand-name')?.textContent).toBe('HexBG');
    });

    it('omits the headline and extremes when no lens is active and no data given', () => {
        const sidebar = document.createElement('aside');
        renderSidebar(sidebar, model({ headline: null, extremes: null, extremesAmong: null }), noopCallbacks());
        expect(sidebar.querySelector('.headline')).toBeNull();
        expect(sidebar.querySelector('.extremes')).toBeNull();
        expect(sidebar.querySelector('.country-name')?.textContent).toBe('Bulgaria');
    });

    it('filters the search index on input and reports the picked entry', () => {
        const sidebar = document.createElement('aside');
        const picked: SearchEntry[] = [];
        renderSidebar(sidebar, model(), { ...noopCallbacks(), onPick: (entry) => picked.push(entry) });
        const input = sidebar.querySelector<HTMLInputElement>('.search-input');
        expect(input).not.toBeNull();
        input!.value = 'sofia';
        input!.dispatchEvent(new Event('input'));
        const results = [...sidebar.querySelectorAll('.search-result')];
        expect(results).toHaveLength(1);
        expect(results[0].textContent).toContain('Sofia');
        expect(results[0].textContent).toContain('settlement');
        (results[0] as HTMLButtonElement).click();
        expect(picked).toHaveLength(1);
        expect(picked[0].key).toBe('68134');
    });

    it('formats share lenses as percentages in headline and extremes', () => {
        const sidebar = document.createElement('aside');
        renderSidebar(
            sidebar,
            model({
                format: 'percent',
                headline: { value: 0.71, format: 'percent', color: '#cc4778', unit: 'share of valid votes', label: 'Hexagons · median' },
                extremes: {
                    highest: [{ key: 'h27-9', name: 'h27-9', value: 1 }],
                    lowest: [{ key: 'h10-15', name: 'h10-15', value: 0.5 }]
                },
                extremesUnit: 'share of valid votes'
            }),
            noopCallbacks()
        );
        expect(sidebar.querySelector('.headline-value')?.textContent).toBe('71%');
        const values = [...sidebar.querySelectorAll('.extreme-value')].map((el) => el.textContent);
        expect(values).toEqual(['100%', '50%']);
    });

    it('renders the clicked feature selection with its percent value', () => {
        const sidebar = document.createElement('aside');
        renderSidebar(
            sidebar,
            model({
                format: 'percent',
                selected: { name: 'h27-9', value: 0.95, unit: 'share of valid votes', format: 'percent' }
            }),
            noopCallbacks()
        );
        expect(sidebar.querySelector('.selected-name')?.textContent).toBe('h27-9');
        expect(sidebar.querySelector('.selected-value')?.textContent).toBe('95%');
    });

    it('shows the no-matches note for a query with no hits', () => {
        const sidebar = document.createElement('aside');
        renderSidebar(sidebar, model(), noopCallbacks());
        const input = sidebar.querySelector<HTMLInputElement>('.search-input')!;
        input.value = 'zzz';
        input.dispatchEvent(new Event('input'));
        expect(sidebar.querySelector('.search-empty')?.textContent).toBe('No matches');
    });
});
