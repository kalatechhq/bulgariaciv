// @vitest-environment happy-dom
import { describe, expect, it } from 'vitest';

import { parseLensIndex } from '../src/lenses';

import { ensureMapView, renderAbout, renderHeader, renderLensSelect, renderLevelPills } from '../src/ui';


describe('ensureMapView', () => {
    it('reuses the same map canvas when the view is re-rendered after a route change', () => {
        const main = document.createElement('main');
        document.body.append(main);

        const first = ensureMapView(main);
        const second = ensureMapView(main);
        expect(second.canvas).toBe(first.canvas);
        expect(main.querySelectorAll('#map-canvas')).toHaveLength(1);
    });

    it('builds the shell: sidebar, lens dropdown, level pills, legend, provenance, attribution', () => {
        const main = document.createElement('main');
        document.body.append(main);

        const view = ensureMapView(main);
        for (const id of ['#sidebar', '#sidebar-toggle', '#top-bar', '#lens-bar', '#level-pills', '#legend', '#provenance-panel', '#map-tooltip', '#attribution-bar', '#city-labels']) {
            expect(main.querySelector(id), id).not.toBeNull();
        }
        // lens dropdown and level pills live in the shared top bar, so they
        // can never overlap at any viewport width
        const topBar = main.querySelector('#top-bar');
        expect(topBar?.contains(main.querySelector('#lens-bar'))).toBe(true);
        expect(topBar?.contains(main.querySelector('#level-pills'))).toBe(true);
        expect(view.panel.hidden).toBe(true);
    });
});

describe('route navigation', () => {
    it('Navigate_MapAboutMap_KeepsTheSameMapCanvasAttached', () => {
        const main = document.createElement('main');
        document.body.append(main);
        const before = ensureMapView(main);
        renderAbout(main, 'en');
        const mapView = main.querySelector<HTMLElement>('#map-view');
        expect(mapView).not.toBeNull();
        expect(mapView?.hidden).toBe(true);
        expect(main.querySelector('#about-view')).not.toBeNull();
        const after = ensureMapView(main);
        expect(after.canvas).toBe(before.canvas);
        expect(main.querySelectorAll('#map-canvas')).toHaveLength(1);
        expect(mapView?.hidden).toBe(false);
        expect(main.querySelector<HTMLElement>('#about-view')?.hidden).toBe(true);
    });

    it('RenderAbout_AgainOnSameContainer_ReusesAboutViewAndKeepsMapViewAttached', () => {
        const main = document.createElement('main');
        document.body.append(main);
        const map = ensureMapView(main);
        renderAbout(main, 'en');
        const aboutFirst = main.querySelector<HTMLElement>('#about-view');
        expect(aboutFirst?.textContent).toContain('About HexBG');
        renderAbout(main, 'bg');
        const aboutSecond = main.querySelector<HTMLElement>('#about-view');
        expect(aboutSecond).toBe(aboutFirst);
        expect(main.querySelectorAll('#about-view')).toHaveLength(1);
        expect(aboutSecond?.hidden).toBe(false);
        expect(aboutSecond?.textContent).toContain('Относно HexBG');
        expect(main.querySelector('#map-view')).toBe(map.view);
        expect(map.view.hidden).toBe(true);
    });
});

describe('renderLensSelect', () => {
    const index = parseLensIndex([
        {
            id: 'population-2021',
            level: 'hex',
            year: 2021,
            palette: 'viridis',
            titles: { bg: 'Население', en: 'Population' },
            unit: { bg: 'души', en: 'people' },
            sourceIds: ['ekatte'],
            file: 'population-2021.json'
        }
    ]);

    it('lists every lens with its year and marks the active one', () => {
        const bar = document.createElement('div');
        renderLensSelect(bar, 'en', index, 'population-2021', { onLensSelect: () => undefined });
        const select = bar.querySelector('select');
        expect(select).not.toBeNull();
        const options = [...bar.querySelectorAll('option')];
        expect(options).toHaveLength(1);
        expect(options[0].textContent).toBe('Population · 2021');
        expect(select?.value).toBe('population-2021');
    });

    it('labels the options in Bulgarian too', () => {
        const bar = document.createElement('div');
        renderLensSelect(bar, 'bg', index, null, { onLensSelect: () => undefined });
        expect(bar.querySelector('option')?.textContent).toBe('Население · 2021');
    });

    it('reports the picked lens through the callback', () => {
        const bar = document.createElement('div');
        const picked: (string | null)[] = [];
        renderLensSelect(bar, 'en', index, null, { onLensSelect: (lens) => picked.push(lens?.id ?? null) });
        const select = bar.querySelector('select') as HTMLSelectElement;
        select.value = 'population-2021';
        select.dispatchEvent(new Event('change'));
        expect(picked).toEqual(['population-2021']);
    });

    it('falls back to the first lens when nothing is active', () => {
        const bar = document.createElement('div');
        renderLensSelect(bar, 'en', index, null, { onLensSelect: () => undefined });
        expect(bar.querySelector('select')?.value).toBe('population-2021');
    });

    it('disables the select when no lens has landed yet', () => {
        const bar = document.createElement('div');
        renderLensSelect(bar, 'en', [], null, { onLensSelect: () => undefined });
        expect(bar.querySelector('select')?.disabled).toBe(true);
    });

    it('groups the options into optgroups ordered population, economy, elections', () => {
        const mixed = parseLensIndex([
            { id: 'cik-x-turnout', level: 'hex', year: 2026, palette: 'viridis', titles: { bg: 'Явка', en: 'Turnout' }, unit: { bg: 'дял', en: 'share' }, group: 'elections', sourceIds: ['cik'], file: 'cik-x-turnout.json' },
            { id: 'population-2025', level: 'adm2', year: 2025, palette: 'viridis', titles: { bg: 'Население', en: 'Population' }, unit: { bg: 'души', en: 'people' }, group: 'population', sourceIds: ['nsi'], file: 'population-2025.json' },
            { id: 'gdp-per-capita', level: 'adm1', year: 2024, palette: 'viridis', titles: { bg: 'БВП', en: 'GDP' }, unit: { bg: 'евро', en: 'EUR' }, group: 'economy', sourceIds: ['nsi'], file: 'gdp-per-capita.json' }
        ]);
        const bar = document.createElement('div');
        renderLensSelect(bar, 'en', mixed, null, { onLensSelect: () => undefined });
        const groups = [...bar.querySelectorAll('optgroup')].map((g) => g.label);
        expect(groups).toEqual(['Population', 'Economy', 'Elections']);
        const firstGroupOptions = [...bar.querySelectorAll('optgroup')][0].querySelectorAll('option');
        expect([...firstGroupOptions].map((o) => o.value)).toEqual(['population-2025']);
        // no standalone no-lens option: the select always shows a real lens
        expect(bar.querySelector('select')?.firstElementChild?.tagName).toBe('OPTGROUP');
    });

    it('keeps the census2021 lenses in their own section between economy and elections', () => {
        const mixed = parseLensIndex([
            { id: 'cik-x-turnout', level: 'hex', year: 2026, palette: 'viridis', titles: { bg: 'Явка', en: 'Turnout' }, unit: { bg: 'дял', en: 'share' }, group: 'elections', sourceIds: ['cik'], file: 'cik-x-turnout.json' },
            { id: 'census2021-ageing-index', level: 'adm2', year: 2021, palette: 'inferno', titles: { bg: 'Индекс на застаряване', en: 'Ageing index' }, unit: { bg: '65+ на 100 лица 0–14', en: '65+ per 100 persons 0–14' }, group: 'census2021', sourceIds: ['nsi-census2021-population'], file: 'census2021-ageing-index.json' },
            { id: 'gdp-per-capita', level: 'adm1', year: 2024, palette: 'viridis', titles: { bg: 'БВП', en: 'GDP' }, unit: { bg: 'евро', en: 'EUR' }, group: 'economy', sourceIds: ['nsi'], file: 'gdp-per-capita.json' },
            { id: 'population-2025', level: 'adm2', year: 2025, palette: 'viridis', titles: { bg: 'Население', en: 'Population' }, unit: { bg: 'души', en: 'people' }, group: 'population', sourceIds: ['nsi'], file: 'population-2025.json' }
        ]);
        const bar = document.createElement('div');
        renderLensSelect(bar, 'en', mixed, null, { onLensSelect: () => undefined });
        expect([...bar.querySelectorAll('optgroup')].map((g) => g.label)).toEqual(['Population', 'Economy', 'Census 2021', 'Elections']);
        const censusGroup = [...bar.querySelectorAll('optgroup')][2];
        expect([...censusGroup.querySelectorAll('option')].map((o) => o.value)).toEqual(['census2021-ageing-index']);

        const bgBar = document.createElement('div');
        renderLensSelect(bgBar, 'bg', mixed, null, { onLensSelect: () => undefined });
        expect([...bgBar.querySelectorAll('optgroup')].map((g) => g.label)).toEqual(['Население', 'Икономика', 'Преброяване 2021', 'Избори']);
    });

    it('localizes the group labels in Bulgarian', () => {
        const mixed = parseLensIndex([
            { id: 'cik-x-turnout', level: 'hex', year: 2026, palette: 'viridis', titles: { bg: 'Явка', en: 'Turnout' }, unit: { bg: 'дял', en: 'share' }, group: 'elections', sourceIds: ['cik'], file: 'cik-x-turnout.json' },
            { id: 'population-2025', level: 'adm2', year: 2025, palette: 'viridis', titles: { bg: 'Население', en: 'Population' }, unit: { bg: 'души', en: 'people' }, group: 'population', sourceIds: ['nsi'], file: 'population-2025.json' }
        ]);
        const bar = document.createElement('div');
        renderLensSelect(bar, 'bg', mixed, null, { onLensSelect: () => undefined });
        expect([...bar.querySelectorAll('optgroup')].map((g) => g.label)).toEqual(['Население', 'Избори']);
    });

    it('orders lenses within a group coarsest level first (hex before settlement)', () => {
        const mixed = parseLensIndex([
            { id: 'grao-settlement-present-2026', level: 'settlement', year: 2026, palette: 'viridis', titles: { bg: 'Настоящ адрес', en: 'Present address' }, unit: { bg: 'души', en: 'people' }, group: 'population', sourceIds: ['grao'], file: 'grao-settlement-present-2026.json' },
            { id: 'population-2025-hex', level: 'hex', year: 2025, palette: 'viridis', titles: { bg: 'Шестоъгълници', en: 'Hexagons' }, unit: { bg: 'души', en: 'people' }, group: 'population', sourceIds: ['nsi'], file: 'population-2025-hex.json' },
            { id: 'population-2025', level: 'adm2', year: 2025, palette: 'viridis', titles: { bg: 'Население', en: 'Population' }, unit: { bg: 'души', en: 'people' }, group: 'population', sourceIds: ['nsi'], file: 'population-2025.json' }
        ]);
        const bar = document.createElement('div');
        renderLensSelect(bar, 'en', mixed, null, { onLensSelect: () => undefined });
        const values = [...bar.querySelectorAll('optgroup option')].map((o) => (o as HTMLOptionElement).value);
        expect(values).toEqual(['population-2025-hex', 'population-2025', 'grao-settlement-present-2026']);
    });

    it('puts lenses without a group under Other, last', () => {
        const mixed = parseLensIndex([
            { id: 'corine-2024', level: 'hex', year: 2024, palette: 'viridis', titles: { bg: 'Земно покритие', en: 'Land cover' }, unit: { bg: 'клас', en: 'class' }, sourceIds: ['corine'], file: 'corine-2024.json' },
            { id: 'population-2025', level: 'adm2', year: 2025, palette: 'viridis', titles: { bg: 'Население', en: 'Population' }, unit: { bg: 'души', en: 'people' }, group: 'population', sourceIds: ['nsi'], file: 'population-2025.json' }
        ]);
        const bar = document.createElement('div');
        renderLensSelect(bar, 'en', mixed, null, { onLensSelect: () => undefined });
        expect([...bar.querySelectorAll('optgroup')].map((g) => g.label)).toEqual(['Population', 'Other']);
    });
});

describe('renderLevelPills', () => {
    it('renders Auto plus one pill per level and marks the active choice', () => {
        const bar = document.createElement('div');
        renderLevelPills(bar, 'en', 'adm2', { onLevel: () => undefined });
        const pills = [...bar.querySelectorAll('button')];
        expect(pills.map((pill) => pill.textContent)).toEqual([
            'Auto',
            'Hexagons',
            'Districts',
            'Municipalities',
            'Settlements'
        ]);
        expect(pills[3].getAttribute('aria-pressed')).toBe('true');
        expect(pills[0].getAttribute('aria-pressed')).toBe('false');
    });

    it('reports the clicked level in Bulgarian', () => {
        const bar = document.createElement('div');
        const picked: string[] = [];
        renderLevelPills(bar, 'bg', 'auto', { onLevel: (level) => picked.push(level) });
        const pills = [...bar.querySelectorAll('button')];
        expect(pills[1].textContent).toBe('Шестоъгълници');
        pills[1].click();
        pills[0].click();
        expect(picked).toEqual(['hex', 'auto']);
    });
});

describe('renderHeader', () => {
    it('marks the active language with aria-pressed', () => {
        const header = document.createElement('header');
        renderHeader(header, 'bg', 'about', {
            onLangChange: () => undefined
        });
        const buttons = [...header.querySelectorAll('button')];
        const bg = buttons.find((button) => button.textContent === 'BG');
        const en = buttons.find((button) => button.textContent === 'EN');
        expect(bg?.getAttribute('aria-pressed')).toBe('true');
        expect(en?.getAttribute('aria-pressed')).toBe('false');
    });
});
