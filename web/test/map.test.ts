// Regression tests for issue #19: minzoom/maxzoom are top-level MapLibre
// layer properties, not `layout` properties. A zoom limit inside `layout`
// fails style validation and addLayer() throws, so no layer ever renders.
import { beforeEach, describe, expect, it, vi } from 'vitest';

import type { Feature, FeatureCollection } from 'geojson';

import type { LensDefinition } from '../src/lenses';

import type { BaseData } from '../src/map';

import { HexMap } from '../src/map';

interface RecordedLayer {
    id: string;
    minzoom?: number;
    maxzoom?: number;
    layout?: Record<string, unknown>;
}

const maplibreMock = vi.hoisted(() => {
    const addedLayers: RecordedLayer[] = [];
    const handlers: Record<string, () => void> = {};
    class FakeMap {
        addControl(): void {
            // no-op
        }
        on(event: string, handler: () => void): void {
            handlers[event] = handler;
        }
        addImage(): void {
            // no-op
        }
        addSource(): void {
            // no-op
        }
        addLayer(layer: RecordedLayer): void {
            addedLayers.push(layer);
        }
        fitBounds(): void {
            // no-op
        }
        getSource(): undefined {
            return undefined;
        }
        getLayer(): undefined {
            return undefined;
        }
        setPaintProperty(): void {
            // no-op
        }
        setLayoutProperty(): void {
            // no-op
        }
        setFeatureState(): void {
            // no-op
        }
        queryRenderedFeatures(): unknown[] {
            return [];
        }
    }
    class FakeControl {
        constructor(_options?: unknown) {
            // no-op
        }
    }
    return {
        addedLayers,
        handlers,
        default: { Map: FakeMap, AttributionControl: FakeControl, NavigationControl: FakeControl }
    };
});

vi.mock('maplibre-gl', () => maplibreMock);

const fakeCanvasContext = {
    strokeStyle: '',
    lineWidth: 0,
    clearRect: () => undefined,
    beginPath: () => undefined,
    moveTo: () => undefined,
    lineTo: () => undefined,
    stroke: () => undefined,
    getImageData: (_x: number, _y: number, width: number, height: number) => ({
        data: new Uint8ClampedArray(width * height * 4)
    })
};

vi.stubGlobal('document', {
    createElement: () => ({ width: 0, height: 0, getContext: () => fakeCanvasContext })
});

const polygon: Feature = {
    type: 'Feature',
    id: 'ADM0',
    properties: { shapeID: 'ADM0' },
    geometry: { type: 'Polygon', coordinates: [[[22, 42], [28, 42], [28, 44.5], [22, 44.5], [22, 42]]] }
};

const point: Feature = {
    type: 'Feature',
    id: '00001',
    properties: { ekatte: '00001', name: 'Test', nameEn: 'Test' },
    geometry: { type: 'Point', coordinates: [25, 43] }
};

function collection(features: Feature[]): FeatureCollection {
    return { type: 'FeatureCollection', features };
}

const baseData: BaseData = {
    hex: collection([polygon]),
    adm0: collection([polygon]),
    adm1: collection([polygon]),
    adm2: collection([polygon]),
    settlements: collection([point])
};

function makeHexMap(): HexMap {
    const map = new HexMap({} as HTMLElement, {} as HTMLElement, baseData, () => null);
    maplibreMock.handlers['load']();
    return map;
}

describe('HexMap', () => {
    beforeEach(() => {
        maplibreMock.addedLayers.length = 0;
        for (const key of Object.keys(maplibreMock.handlers)) {
            delete maplibreMock.handlers[key];
        }
    });

    it('AddBaseLayers_ZoomLimitedLevel_PlacesMinMaxZoomAtTopLevelNotInLayout', () => {
        makeHexMap();
        // bands are the nominal level bands widened by the 0.9-zoom fade on
        // each side (levels cross-fade via opacity instead of hard cutoffs)
        const expectedZoom: Record<string, { minzoom?: number; maxzoom?: number }> = {
            'adm0-fill': {},
            'adm0-outline': {},
            'adm1-fill': { minzoom: 6.6, maxzoom: 9.9 },
            'adm1-outline': { minzoom: 6.6, maxzoom: 9.9 },
            'adm2-fill': { minzoom: 8.1, maxzoom: 11.4 },
            'adm2-outline': { minzoom: 8.1, maxzoom: 11.4 },
            'hex-fill': { maxzoom: 8.4 },
            'settlement-points': { minzoom: 9.6 },
            // click-selection highlight layers (own source, no zoom limits)
            'selection-halo': {},
            'selection-outline': {},
            'selection-halo-point': {},
            'selection-outline-point': {}
        };
        expect(maplibreMock.addedLayers.map((layer) => layer.id).sort()).toEqual(Object.keys(expectedZoom).sort());
        for (const layer of maplibreMock.addedLayers) {
            const expected = expectedZoom[layer.id];
            expect(layer.layout ?? {}).not.toHaveProperty('minzoom');
            expect(layer.layout ?? {}).not.toHaveProperty('maxzoom');
            expect(layer.layout?.visibility ?? 'visible').toBe('visible');
            expect(layer.minzoom).toBe(expected.minzoom);
            expect(layer.maxzoom).toBe(expected.maxzoom);
        }
    });

    it('ApplyLens_ZoomLimitedLevel_PlacesMinMaxZoomAtTopLevelNotInLayout', () => {
        const map = makeHexMap();
        maplibreMock.addedLayers.length = 0;
        const lens: LensDefinition = {
            id: 'test-lens',
            level: 'hex',
            year: 2025,
            palette: 'viridis',
            titles: { bg: 'Тест', en: 'Test' },
            unit: { bg: 'бр.', en: 'pcs' },
            sourceIds: ['test-source'],
            file: 'test-lens.json',
            values: { ADM0: 42 }
        };
        map.applyLens(lens);
        expect(maplibreMock.addedLayers.map((layer) => layer.id).sort()).toEqual([
            'hex-lens-fill',
            'hex-lens-hatch',
            'hex-lens-hover'
        ]);
        for (const layer of maplibreMock.addedLayers) {
            expect(layer.layout ?? {}).not.toHaveProperty('minzoom');
            expect(layer.layout ?? {}).not.toHaveProperty('maxzoom');
            expect(layer.minzoom).toBeUndefined();
            expect(layer.maxzoom).toBe(8.4);
        }
    });
});
