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
    type?: string;
    source?: string;
    minzoom?: number;
    maxzoom?: number;
    layout?: Record<string, unknown>;
    paint?: Record<string, unknown>;
}

interface RecordedStyle {
    sources?: Record<string, { type?: string; tiles?: string[]; attribution?: string }>;
    layers?: RecordedLayer[];
}

const maplibreMock = vi.hoisted(() => {
    const addedLayers: RecordedLayer[] = [];
    const handlers: Record<string, () => void> = {};
    const addedControls: { options?: { customAttribution?: string } }[] = [];
    let removedControls = 0;
    let lastOptions: { style?: RecordedStyle } | undefined;
    class FakeMap {
        constructor(options?: { style?: RecordedStyle }) {
            lastOptions = options;
        }
        addControl(control: { options?: { customAttribution?: string } }): void {
            addedControls.push(control);
        }
        removeControl(): void {
            removedControls += 1;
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
        options?: { customAttribution?: string };
        constructor(options?: { customAttribution?: string }) {
            this.options = options;
        }
    }
    return {
        addedLayers,
        handlers,
        addedControls,
        getRemovedControls: () => removedControls,
        getLastOptions: () => lastOptions,
        reset: () => {
            addedControls.length = 0;
            removedControls = 0;
            lastOptions = undefined;
        },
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
    const map = new HexMap({} as HTMLElement, {} as HTMLElement, baseData, () => null, 'attribution');
    maplibreMock.handlers['load']();
    return map;
}

describe('HexMap', () => {
    beforeEach(() => {
        maplibreMock.addedLayers.length = 0;
        maplibreMock.reset();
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
            'selection-outline': {},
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
        ]);
        for (const layer of maplibreMock.addedLayers) {
            expect(layer.layout ?? {}).not.toHaveProperty('minzoom');
            expect(layer.layout ?? {}).not.toHaveProperty('maxzoom');
            expect(layer.minzoom).toBeUndefined();
            expect(layer.maxzoom).toBe(8.4);
        }
    });

    it('Constructor_Style_DeclaresEsriWorldHillshadeRasterSource', () => {
        makeHexMap();
        const hillshade = maplibreMock.getLastOptions()?.style?.sources?.hillshade;
        expect(hillshade?.type).toBe('raster');
        expect(hillshade?.tiles?.[0]).toContain('server.arcgisonline.com');
        expect(hillshade?.tiles?.[0]).toContain('World_Hillshade');
        expect(hillshade?.attribution ?? '').toContain('Esri');
    });

    it('Constructor_Style_HillshadeLayerIsInsertedBelowHexAndAdminLayers', () => {
        makeHexMap();
        const baseIds = (maplibreMock.getLastOptions()?.style?.layers ?? []).map((layer) => layer.id);
        expect(baseIds).toEqual(['osm', 'hillshade']);
        const addedIds = maplibreMock.addedLayers.map((layer) => layer.id);
        expect(addedIds).toContain('hex-fill');
        const order = [...baseIds, ...addedIds];
        expect(order.indexOf('hillshade')).toBeLessThan(order.indexOf('adm0-fill'));
        expect(order.indexOf('hillshade')).toBeLessThan(order.indexOf('hex-fill'));
    });

    it('Constructor_Style_HillshadeLayerIsVisibleByDefaultWithLowOpacity', () => {
        makeHexMap();
        const hillshade = (maplibreMock.getLastOptions()?.style?.layers ?? []).find((layer) => layer.id === 'hillshade');
        expect(hillshade?.type).toBe('raster');
        expect(hillshade?.source).toBe('hillshade');
        expect(hillshade?.layout?.visibility ?? 'visible').toBe('visible');
        const opacity = hillshade?.paint?.['raster-opacity'] as number;
        expect(opacity).toBeGreaterThan(0);
        expect(opacity).toBeLessThanOrEqual(0.5);
    });

    it('SetAttribution_ReplacesAttributionControlWithTheNewCredit', () => {
        const map = makeHexMap();
        const controlsBefore = maplibreMock.addedControls.length;
        map.setAttribution('© OpenStreetMap contributors · geoBoundaries (CC BY 4.0) · Esri World Hillshade');
        expect(maplibreMock.getRemovedControls()).toBe(1);
        expect(maplibreMock.addedControls.length).toBe(controlsBefore + 1);
        const last = maplibreMock.addedControls.at(-1);
        expect(last?.options?.customAttribution).toContain('Esri World Hillshade');
    });
});
