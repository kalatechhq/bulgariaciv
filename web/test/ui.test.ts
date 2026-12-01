// @vitest-environment happy-dom
import { describe, expect, it } from 'vitest';

import { parseLensIndex } from '../src/lenses';

import { ensureMapView, renderAbout, renderHeader, renderLensBar } from '../src/ui';

describe('ensureMapView', () => {
    it('reuses the same map canvas when the view is re-rendered after a route change', () => {
        const main = document.createElement('main');
        document.body.append(main);
        const first = ensureMapView(main);
        const second = ensureMapView(main);
        expect(second.canvas).toBe(first.canvas);
        expect(main.querySelectorAll('#map-canvas')).toHaveLength(1);
    });

    it('replaces a non-map view (the About page) with a fresh map view', () => {
        const main = document.createElement('main');
        document.body.append(main);
        renderAbout(main, 'en');
        const view = ensureMapView(main);
        expect(main.querySelector('#about-view')).toBeNull();
        expect(view.canvas.id).toBe('map-canvas');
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

describe('renderLensBar', () => {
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

    it('shows the year label on the lens button in both languages', () => {
        const bar = document.createElement('div');
        renderLensBar(bar, 'en', index, null, { onLensSelect: () => undefined });
        expect(bar.textContent).toContain('Year 2021');
        renderLensBar(bar, 'bg', index, null, { onLensSelect: () => undefined });
        expect(bar.textContent).toContain('Година 2021');
    });

    it('shows the empty state when no lens has landed yet', () => {
        const bar = document.createElement('div');
        renderLensBar(bar, 'en', [], null, { onLensSelect: () => undefined });
        expect(bar.querySelector('#lens-empty')?.textContent).toBeTruthy();
    });
});

describe('renderHeader', () => {
    it('marks the active language with aria-pressed', () => {
        const header = document.createElement('header');
        renderHeader(header, 'bg', 'map', {
            onLangChange: () => undefined,
            onProvenanceToggle: () => undefined,
            provenanceOpen: false
        });
        const buttons = [...header.querySelectorAll('button')];
        const bg = buttons.find((button) => button.textContent === 'BG');
        const en = buttons.find((button) => button.textContent === 'EN');
        expect(bg?.getAttribute('aria-pressed')).toBe('true');
        expect(en?.getAttribute('aria-pressed')).toBe('false');
    });
});
