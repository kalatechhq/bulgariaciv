// Regression test: switching lenses across levels must hide the previous
// level's lens layers (previously a hex-level lens's fills stayed visible
// after switching to an adm-level lens).
// @vitest-environment happy-dom
import { beforeEach, describe, expect, it, vi } from 'vitest';

import type { Feature } from 'geojson';

import type { LensDefinition } from '../src/lenses';

import type { BaseData } from '../src/map';

import { HexMap } from '../src/map';


interface RecordedLayer {
    id: string;
    minzoom?: number;
    maxzoom?: number;
    layout?: Record<string, unknown>;
    paint?: Record<string, unknown>;
    type?: string;
    source?: string;
    filter?: unknown;
}

const maplibreMock = vi.hoisted(() => {
    const layers = new Map<string, RecordedLayer>();
    const handlers: Record<string, (event?: unknown) => void> = {};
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
    class FakeMap {
        addControl(): void { /* no-op */ }
        on(event: string, handler: (event?: unknown) => void): void {
            handlers[event] = handler;
        }
        addImage(): void { /* no-op */ }
        addSource(): void { /* no-op */ }
        addLayer(layer: RecordedLayer): void {
            layers.set(layer.id, layer);
        }
        getLayer(id: string): RecordedLayer | undefined {
            return layers.get(id);
        }
        moveLayer(): void { /* no-op */ }
        getSource(): undefined {
            return undefined;
        }
        setPaintProperty(): void { /* no-op */ }
        setLayoutProperty(id: string, name: string, value: unknown): void {
            const layer = layers.get(id);
            if (layer) {
                layer.layout = { ...layer.layout, [name]: value };
            }
        }
        setFeatureState(): void { /* no-op */ }
        fitBounds(): void { /* no-op */ }
        queryRenderedFeatures(): unknown[] {
            return [];
        }
    }
    return {
        layers,
        handlers,
        FakeMap,
        Marker: class { setLngLat(): this { return this; } addTo(): this { return this; } remove(): void { /* no-op */ } },
        AttributionControl: class { constructor(_options?: unknown) { /* no-op */ } },
        NavigationControl: class { /* no-op */ },
        fakeCanvasContext
    };
});

vi.mock('maplibre-gl', () => ({
    default: {
        Map: maplibreMock.FakeMap,
        Marker: maplibreMock.Marker,
        AttributionControl: maplibreMock.AttributionControl,
        NavigationControl: maplibreMock.NavigationControl
    }
}));

vi.stubGlobal('document', {
    createElement: () => ({ width: 0, height: 0, getContext: () => maplibreMock.fakeCanvasContext })
});

const polygon: Feature = {
    type: 'Feature',
    id: 'X',
    properties: { shapeID: 'X' },
    geometry: { type: 'Polygon', coordinates: [[[22, 42], [28, 42], [28, 44.5], [22, 44.5], [22, 42]]] }
};

const baseData: BaseData = {
    hex: { type: 'FeatureCollection', features: [polygon] },
    adm0: { type: 'FeatureCollection', features: [polygon] },
    adm1: { type: 'FeatureCollection', features: [polygon] },
    adm2: { type: 'FeatureCollection', features: [polygon] },
    settlements: { type: 'FeatureCollection', features: [] }
};

function lens(id: string, level: LensDefinition['level']): LensDefinition {
    return {
        id,
        level,
        year: 2025,
        palette: 'viridis',
        titles: { bg: id, en: id },
        unit: { bg: 'бр.', en: 'pcs' },
        sourceIds: ['src'],
        file: `${id}.json`,
        values: { X: 1 }
    };
}

describe('switching lenses across levels', () => {
    beforeEach(() => {
        maplibreMock.layers.clear();
        for (const key of Object.keys(maplibreMock.handlers)) {
            delete maplibreMock.handlers[key];
        }
    });

    it('ApplyLens_OtherLevel_HidesThePreviousLevelsLensLayers', () => {
        const map = new HexMap({} as HTMLElement, {} as HTMLElement, baseData, () => null);
        maplibreMock.handlers['load']?.();
        map.applyLens(lens('hex-lens', 'hex'));
        expect(maplibreMock.layers.get('hex-lens-fill')?.layout?.visibility).toBe('visible');
        map.applyLens(lens('adm1-lens', 'adm1'));
        expect(maplibreMock.layers.get('hex-lens-fill')?.layout?.visibility).toBe('none');
        expect(maplibreMock.layers.get('hex-lens-hatch')?.layout?.visibility).toBe('none');
        expect(maplibreMock.layers.get('hex-lens-hover')?.layout?.visibility).toBe('none');
        expect(maplibreMock.layers.get('adm1-lens-fill')?.layout?.visibility).toBe('visible');
    });

    it('ApplyLens_SameLevel_KeepsLayersVisibleAndRepaints', () => {
        const map = new HexMap({} as HTMLElement, {} as HTMLElement, baseData, () => null);
        maplibreMock.handlers['load']?.();
        map.applyLens(lens('hex-a', 'hex'));
        map.applyLens(lens('hex-b', 'hex'));
        expect(maplibreMock.layers.get('hex-lens-fill')?.layout?.visibility).toBe('visible');
    });
});
