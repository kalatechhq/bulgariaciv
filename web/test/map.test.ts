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
    const movedLayers: string[] = [];
    const zoomRanges: Record<string, [number, number]> = {};
    const layers = new Map<string, RecordedLayer>();
    const handlers: Record<string, () => void> = {};
    let lastOptions: { style?: RecordedStyle } | undefined;
    class FakeMap {
        constructor(options?: { style?: RecordedStyle }) {
            lastOptions = options;
            for (const layer of options?.style?.layers ?? []) {
                if (layer.id) {
                    layers.set(layer.id, layer);
                }
            }
        }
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
            layers.set(layer.id as string, layer);
        }
        moveLayer(id: string): void {
            movedLayers.push(id);
        }
        setLayerZoomRange(id: string, minzoom: number, maxzoom: number): void {
            zoomRanges[id] = [minzoom, maxzoom];
        }
        fitBounds(): void {
            // no-op
        }
        getSource(): undefined {
            return undefined;
        }
        getLayer(id: string): RecordedLayer | undefined {
            return layers.get(id);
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
        movedLayers,
        zoomRanges,
        layers,
        handlers,
        getLastOptions: () => lastOptions,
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
        maplibreMock.movedLayers.length = 0;
        maplibreMock.layers.clear();
        for (const key of Object.keys(maplibreMock.zoomRanges)) {
            delete maplibreMock.zoomRanges[key];
        }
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
            // district borders show only in their level's band (exact edges,
            // no fade widening) at constant opacity, so they never flicker
            'adm1-outline': { minzoom: 7.5, maxzoom: 9 },
            'adm2-fill': { minzoom: 8.1, maxzoom: 11.4 },
            'adm2-outline': { minzoom: 9, maxzoom: 10.5 },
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

    it('Constructor_Load_RaisesHillshadeAboveTheBaseFillsSoTerrainIsVisible', () => {
        makeHexMap();
        // the style declares the hillshade under the fills; on load it is
        // moved above them, otherwise the opaque hex fill hides the relief
        expect(maplibreMock.movedLayers).toContain('hillshade');
    });

    it('AddBaseLayers_DistrictOutlines_AreConstantInkWithoutZoomFade', () => {
        makeHexMap();
        for (const id of ['adm1-outline', 'adm2-outline']) {
            const layer = maplibreMock.layers.get(id);
            expect(layer?.paint?.['line-color']).toContain('29, 39, 51');
            expect(layer?.paint ?? {}).not.toHaveProperty('line-opacity');
        }
    });

    it('ApplyLens_Adm2Level_KeepsDistrictBordersVisibleAtEveryZoom', () => {
        const map = makeHexMap();
        map.applyLens({
            id: 'adm2-lens',
            level: 'adm2',
            year: 2025,
            palette: 'viridis',
            titles: { bg: 'Тест', en: 'Test' },
            unit: { bg: 'бр.', en: 'pcs' },
            sourceIds: ['test-source'],
            file: 'adm2-lens.json',
            values: { ADM0: 42 }
        });
        // the active lens's borders match the zoom-persistent lens colours
        expect(maplibreMock.zoomRanges['adm2-outline']).toEqual([0, 24]);
        map.clearLens();
        expect(maplibreMock.zoomRanges['adm2-outline']).toEqual([9, 10.5]);
    });

    it('ApplyLens_RaisesHillshadeAboveTheLensLayers', () => {
        const map = makeHexMap();
        maplibreMock.movedLayers.length = 0;
        map.applyLens({
            id: 'test-lens',
            level: 'hex',
            year: 2025,
            palette: 'viridis',
            titles: { bg: 'Тест', en: 'Test' },
            unit: { bg: 'бр.', en: 'pcs' },
            sourceIds: ['test-source'],
            file: 'test-lens.json',
            values: { ADM0: 42 }
        });
        // hillshade above the lens fill, selection highlight above hillshade
        expect(maplibreMock.movedLayers.lastIndexOf('hillshade')).toBeGreaterThan(-1);
        expect(maplibreMock.movedLayers.lastIndexOf('hillshade')).toBeLessThan(
            maplibreMock.movedLayers.indexOf('selection-outline-point')
        );
    });

    it('ApplyLens_BeforeLoad_DefersUntilTheStyleLoads', () => {
        const map = new HexMap({} as HTMLElement, {} as HTMLElement, baseData, () => null);
        map.applyLens({
            id: 'test-lens',
            level: 'hex',
            year: 2025,
            palette: 'viridis',
            titles: { bg: 'Тест', en: 'Test' },
            unit: { bg: 'бр.', en: 'pcs' },
            sourceIds: ['test-source'],
            file: 'test-lens.json',
            values: { ADM0: 42 }
        });
        // not loaded yet: no lens layers may be added (addLayer would throw
        // on a real map) and nothing is painted
        expect(maplibreMock.addedLayers.some((layer) => layer.id === 'hex-lens-fill')).toBe(false);
        maplibreMock.handlers['load']();
        expect(maplibreMock.layers.get('hex-lens-fill')?.layout?.visibility).toBe('visible');
    });

    it('ApplyLens_Adm2Level_LensFillStaysOpaqueWhenZoomedOutBelowTheBand', () => {
        const map = makeHexMap();
        maplibreMock.addedLayers.length = 0;
        map.applyLens({
            id: 'adm2-lens',
            level: 'adm2',
            year: 2025,
            palette: 'viridis',
            titles: { bg: 'Тест', en: 'Test' },
            unit: { bg: 'бр.', en: 'pcs' },
            sourceIds: ['test-source'],
            file: 'adm2-lens.json',
            values: { ADM0: 42 }
        });
        const fill = maplibreMock.layers.get('adm2-lens-fill');
        // adm2 band tops out at 10.5 (+0.9 fade = 11.4): full opacity at and
        // below 10.5, fading to 0 only at 11.4 — never 0 at country zoom
        expect(fill?.paint?.['fill-opacity']).toEqual(['interpolate', ['linear'], ['zoom'], 10.5, 1, 11.4, 0]);
        const hatch = maplibreMock.layers.get('adm2-lens-hatch');
        expect(hatch?.paint?.['fill-opacity']).toEqual(['*', ['interpolate', ['linear'], ['zoom'], 10.5, 1, 11.4, 0], 0.55]);
    });

    it('ApplyLens_Adm2Level_LensLayersHaveNoMinZoomSoColoursPersistAtCountryZoom', () => {
        const map = makeHexMap();
        map.applyLens({
            id: 'adm2-lens',
            level: 'adm2',
            year: 2025,
            palette: 'viridis',
            titles: { bg: 'Тест', en: 'Test' },
            unit: { bg: 'бр.', en: 'pcs' },
            sourceIds: ['test-source'],
            file: 'adm2-lens.json',
            values: { ADM0: 42 }
        });
        // only the top of the band is capped; below it the lens stays rendered
        // down to zoom 0, so the district colours never vanish when zooming out
        for (const id of ['adm2-lens-fill', 'adm2-lens-hatch']) {
            const layer = maplibreMock.layers.get(id);
            expect(layer?.minzoom).toBeUndefined();
            expect(layer?.maxzoom).toBe(11.4);
        }
    });

    it('ApplyLens_SettlementLevel_KeepsBandMinZoomOnLensLayers', () => {
        const map = makeHexMap();
        map.applyLens({
            id: 'settlement-lens',
            level: 'settlement',
            year: 2025,
            palette: 'viridis',
            titles: { bg: 'Тест', en: 'Test' },
            unit: { bg: 'бр.', en: 'pcs' },
            sourceIds: ['test-source'],
            file: 'settlement-lens.json',
            values: { '00001': 42 }
        });
        // point lenses stay band-limited: settlement dots at country zoom would be clutter
        expect(maplibreMock.layers.get('settlement-lens-fill')?.minzoom).toBe(9.6);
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
});
