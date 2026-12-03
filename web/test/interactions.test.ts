// Click/hover behaviour of HexMap: hover shows the tooltip and a pointer
// cursor (no outline accent); click pins a persistent selection drawn by
// dedicated highlight layers (FlagGreen outline with a fade transition)
// plus a pinned card with a close button; clicking empty space or the close
// button clears it.
// @vitest-environment happy-dom
import { beforeAll, beforeEach, describe, expect, it, vi } from 'vitest';

import type { Feature } from 'geojson';

import type { LensDefinition } from '../src/lenses';

import type { BaseData } from '../src/map';

import { HexMap } from '../src/map';


interface FakeFeature {
    id: string | number;
    layer: { id: string };
    properties: Record<string, unknown>;
    geometry?: Feature['geometry'];
}

const state = vi.hoisted(() => {
    const handlers: Record<string, (event?: unknown) => void> = {};
    const featureStates: Record<string, Record<string, unknown>> = {};
    const sources: Record<string, { type: string; data: unknown; setData: (data: unknown) => void }> = {};
    const paintProps: Record<string, Record<string, unknown>> = {};
    const layers = new Map<string, object>();
    const canvasStub = { style: { cursor: '' } };
    let queried: FakeFeature[] = [];
    let zoom = 6;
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
        addSource(id: string, source: { type: string; data: unknown }): void {
            sources[id] = {
                type: source.type,
                data: source.data,
                setData: (data: unknown) => {
                    sources[id].data = data;
                }
            };
        }
        getSource(id: string): (typeof sources)[string] | undefined {
            return sources[id];
        }
        addLayer(layer: { id: string }): void {
            layers.set(layer.id, layer);
        }
        getLayer(id: string): object | undefined {
            return layers.get(id);
        }
        moveLayer(): void { /* no-op */ }
        setLayerZoomRange(): void { /* no-op */ }
        setPaintProperty(layer: string, prop: string, value: unknown): void {
            (paintProps[layer] ??= {})[prop] = value;
        }
        setLayoutProperty(): void { /* no-op */ }
        setFeatureState(target: { source: string; id: string | number }, states: Record<string, unknown>): void {
            const key = `${target.source}/${String(target.id)}`;
            featureStates[key] = { ...featureStates[key], ...states };
        }
        fitBounds(): void { /* no-op */ }
        getZoom(): number {
            return zoom;
        }
        getCanvas(): { style: { cursor: string } } {
            return canvasStub;
        }
        project(): { x: number; y: number } {
            return { x: 40, y: 50 };
        }
        queryRenderedFeatures(_point?: unknown, options?: { layers?: string[] }): FakeFeature[] {
            if (!options?.layers) {
                return queried;
            }
            return queried.filter((feature) => options.layers?.includes(feature.layer.id));
        }
    }
    return {
        handlers,
        featureStates,
        sources,
        paintProps,
        layers,
        canvasStub,
        setQueried: (features: FakeFeature[]): void => {
            queried = features;
        },
        setZoom: (value: number): void => {
            zoom = value;
        },
        FakeMap,
        fakeCanvasContext
    };
});

vi.mock('maplibre-gl', () => ({
    default: {
        Map: state.FakeMap,
        Marker: class {
            setLngLat(): this { return this; }
            addTo(): this { return this; }
            remove(): void { /* no-op */ }
        },
        AttributionControl: class { constructor(_options?: unknown) { /* no-op */ } },
        NavigationControl: class { /* no-op */ }
    }
}));

beforeAll(() => {
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(state.fakeCanvasContext as never);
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

const hexFeature: FakeFeature = {
    id: 'h6-17',
    layer: { id: 'hex-fill' },
    properties: { id: 'h6-17', hasValue: true, value: 0.6 },
    geometry: { type: 'Polygon', coordinates: [[[24, 42], [25, 42], [25, 43], [24, 43], [24, 42]]] }
};

// a municipality as seen through the zoom-persistent adm2 lens layers
// (rendered at every zoom while an adm2 lens is active)
const adm2LensFeature: FakeFeature = {
    id: 'BG001',
    layer: { id: 'adm2-lens-fill' },
    properties: { shapeID: 'BG001', shapeName: 'София-град', hasValue: true, value: 1200000 },
    geometry: polygon.geometry
};

function lens(id: string, level: LensDefinition['level'], values: Record<string, number>): LensDefinition {
    return {
        id,
        level,
        year: 2021,
        palette: 'viridis',
        titles: { bg: 'Тест', en: 'Test' },
        unit: { bg: 'бр.', en: 'pcs' },
        sourceIds: ['src'],
        file: `${id}.json`,
        values
    };
}

function makeMap(): { map: HexMap; tooltip: HTMLElement } {
    const tooltip = document.createElement('div');
    const map = new HexMap(document.createElement('div'), tooltip, baseData, (_level, props, _pinned) =>
        props.hasValue === true ? [`${String(props.value)} бр.`] : null
    );
    state.handlers['load']?.();
    return { map, tooltip };
}

function selectionData(): { features: unknown[] } {
    return state.sources['selection-highlight'].data as { features: unknown[] };
}

describe('HexMap interactions', () => {
    beforeEach(() => {
        for (const key of Object.keys(state.handlers)) {
            delete state.handlers[key];
        }
        for (const key of Object.keys(state.featureStates)) {
            delete state.featureStates[key];
        }
        for (const key of Object.keys(state.sources)) {
            delete state.sources[key];
        }
        for (const key of Object.keys(state.paintProps)) {
            delete state.paintProps[key];
        }
        state.layers.clear();
        state.canvasStub.style.cursor = '';
        state.setQueried([]);
        state.setZoom(6);
    });

    it('Mousemove_OverFeature_ShowsTooltipHoverStateAndPointerCursor', () => {
        const { tooltip } = makeMap();
        state.setQueried([hexFeature]);
        state.handlers['mousemove']?.({ point: { x: 10, y: 10 } });
        expect(tooltip.style.display).toBe('block');
        expect(tooltip.textContent).toContain('0.6 бр.');
        expect(state.canvasStub.style.cursor).toBe('pointer');
        expect(tooltip.classList.contains('pinned')).toBe(false);
    });

    it('Mousemove_OverEmptySpace_ResetsCursorAndHidesTooltip', () => {
        const { tooltip } = makeMap();
        state.setQueried([hexFeature]);
        state.handlers['mousemove']?.({ point: { x: 10, y: 10 } });
        state.setQueried([]);
        state.handlers['mousemove']?.({ point: { x: 500, y: 500 } });
        expect(state.canvasStub.style.cursor).toBe('');
        expect(tooltip.style.display).toBe('none');
    });

    it('Click_OnFeature_PinsCardAndDrawsSelectionHighlight', () => {
        const { map, tooltip } = makeMap();
        const selections: (string | null)[] = [];
        map.setOnSelect((level, key) => selections.push(level ? key : null));
        state.setQueried([hexFeature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        // dedicated highlight source carries the clicked geometry…
        expect(selectionData().features).toHaveLength(1);
        // …and the outline fades in via paint properties
        expect(state.paintProps['selection-outline']?.['line-opacity']).toBe(1);
        expect(tooltip.classList.contains('pinned')).toBe(true);
        expect(tooltip.querySelector('.tooltip-close')).not.toBeNull();
        expect(selections).toEqual(['h6-17']);
    });

    it('Move_Map_RepositionsThePinnedCardToTheFeature', () => {
        const { map, tooltip } = makeMap();
        map.setOnSelect(() => undefined);
        state.setQueried([hexFeature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        expect(tooltip.style.left).toBe('24px');
        state.handlers['move']?.();
        expect(tooltip.style.left).toBe('54px'); // project() => 40 + 14
        expect(tooltip.style.top).toBe('64px'); // 50 + 14
    });

    it('Click_OnPinnedCardCloseButton_ClearsSelection', () => {
        const { map, tooltip } = makeMap();
        const selections: (string | null)[] = [];
        map.setOnSelect((level, key) => selections.push(level ? key : null));
        state.setQueried([hexFeature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        const close = tooltip.querySelector<HTMLButtonElement>('.tooltip-close');
        close?.click();
        expect(selections).toEqual(['h6-17', null]);
        expect(selectionData().features).toHaveLength(0);
        expect(state.paintProps['selection-outline']?.['line-opacity']).toBe(0);
        expect(tooltip.style.display).toBe('none');
        expect(tooltip.classList.contains('pinned')).toBe(false);
    });

    it('Click_KeysTheSelectionByProperties_NotByCoercedFeatureId', () => {
        const { map } = makeMap();
        const selections: string[] = [];
        map.setOnSelect((level, key) => {
            if (level) {
                selections.push(key);
            }
        });
        // MapLibre may coerce a long numeric-looking feature id; the key must
        // come from properties.shapeID so the sidebar can resolve the name.
        state.setZoom(8.2); // adm1 band: the district, not the hex mosaic, is picked
        state.setQueried([
            { id: 2.2928101e19, layer: { id: 'adm1-fill' }, properties: { shapeID: '22928101B16069235588997', shapeName: 'Sofia City', hasValue: true, value: 35412 } }
        ]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        expect(selections).toEqual(['22928101B16069235588997']);
    });

    it('Click_AtAdm2Zoom_PrefersTheDistrictOverTheHexMosaic', () => {
        const { map } = makeMap();
        const selections: string[] = [];
        map.setOnSelect((level, key) => {
            if (level) {
                selections.push(`${level}:${key}`);
            }
        });
        state.setZoom(9.8); // adm2 band
        const adm2Feature: FakeFeature = {
            id: 'BG001',
            layer: { id: 'adm2-fill' },
            properties: { shapeID: 'BG001', shapeName: 'Sofia-grad', hasValue: true, value: 1200000 }
        };
        // hex-fill renders on top of adm2-fill, but at this zoom the district wins
        state.setQueried([hexFeature, adm2Feature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        expect(selections).toEqual(['adm2:BG001']);
    });

    it('Click_AtHexZoom_FallsBackToHexWhenNoDistrictIsRendered', () => {
        const { map } = makeMap();
        const selections: string[] = [];
        map.setOnSelect((level, key) => {
            if (level) {
                selections.push(`${level}:${key}`);
            }
        });
        state.setZoom(6); // hex band
        state.setQueried([hexFeature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        expect(selections).toEqual(['hex:h6-17']);
    });

    it('Click_AtHexZoom_IgnoresFinerLevelFeaturesUnderTheCursor', () => {
        const { map } = makeMap();
        const selections: (string | null)[] = [];
        map.setOnSelect((level, key) => selections.push(level ? key : null));
        state.setZoom(6); // hex band: only the hex layer is queried
        const adm2Feature: FakeFeature = {
            id: 'BG001',
            layer: { id: 'adm2-fill' },
            properties: { shapeID: 'BG001', shapeName: 'Sofia-grad' }
        };
        state.setQueried([adm2Feature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        expect(selections).toEqual([]);
    });

    it('Mouseleave_Map_KeepsThePinnedCardVisible', () => {
        const { map, tooltip } = makeMap();
        map.setOnSelect(() => undefined);
        state.setQueried([hexFeature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        expect(tooltip.style.display).toBe('block');
        state.handlers['mouseleave']?.();
        expect(tooltip.style.display).toBe('block');
        expect(tooltip.classList.contains('pinned')).toBe(true);
        expect(selectionData().features).toHaveLength(1);
        expect(state.canvasStub.style.cursor).toBe('');
    });

    it('Mousemove_WhilePinned_KeepsThePinnedCardUntouched', () => {
        const { map, tooltip } = makeMap();
        map.setOnSelect(() => undefined);
        state.setQueried([hexFeature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        expect(tooltip.classList.contains('pinned')).toBe(true);
        const pinnedText = tooltip.textContent;
        state.handlers['mousemove']?.({ point: { x: 20, y: 20 } });
        expect(tooltip.classList.contains('pinned')).toBe(true);
        expect(tooltip.textContent).toBe(pinnedText);
        expect(tooltip.style.display).toBe('block');
    });

    it('Mouseleave_Map_HidesHoverTooltip', () => {
        const { tooltip } = makeMap();
        state.setQueried([hexFeature]);
        state.handlers['mousemove']?.({ point: { x: 10, y: 10 } });
        expect(tooltip.style.display).toBe('block');
        state.handlers['mouseleave']?.();
        expect(tooltip.style.display).toBe('none');
    });

    it('Click_WithAdm2LensActive_AtHexZoom_PicksTheMunicipalityThroughTheLensLayer', () => {
        const { map } = makeMap();
        const selections: string[] = [];
        map.setOnSelect((level, key) => {
            if (level) {
                selections.push(`${level}:${key}`);
            }
        });
        map.applyLens(lens('census2021-test', 'adm2', { BG001: 1200000 }));
        state.setZoom(6); // hex band: the base adm2-fill is outside its zoom band
        state.setQueried([adm2LensFeature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        expect(selections).toEqual(['adm2:BG001']);
    });

    it('Mousemove_WithAdm2LensActive_AtHexZoom_ShowsTheMunicipalityTooltip', () => {
        const { map, tooltip } = makeMap();
        map.applyLens(lens('census2021-test', 'adm2', { BG001: 1200000 }));
        state.setZoom(6);
        state.setQueried([adm2LensFeature]);
        state.handlers['mousemove']?.({ point: { x: 10, y: 10 } });
        expect(tooltip.style.display).toBe('block');
        expect(tooltip.textContent).toContain('1200000');
        expect(state.canvasStub.style.cursor).toBe('pointer');
    });

    it('Click_WithHexLensActive_AtAdm2Zoom_PrefersTheHexLensLevel', () => {
        const { map } = makeMap();
        const selections: string[] = [];
        map.setOnSelect((level, key) => {
            if (level) {
                selections.push(`${level}:${key}`);
            }
        });
        map.applyLens(lens('hex-lens', 'hex', { 'h6-17': 0.6 }));
        state.setZoom(9.8); // adm2 band: without a lens the district would win
        state.setQueried([hexFeature, adm2LensFeature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        expect(selections).toEqual(['hex:h6-17']);
    });

    it('Click_OnEmptySpace_ClearsSelectionAndTooltip', () => {
        const { map, tooltip } = makeMap();
        const selections: (string | null)[] = [];
        map.setOnSelect((level, key) => selections.push(level ? key : null));
        state.setQueried([hexFeature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        state.setQueried([]);
        state.handlers['click']?.({ point: { x: 500, y: 500 } });
        expect(selections).toEqual(['h6-17', null]);
        expect(selectionData().features).toHaveLength(0);
        expect(tooltip.style.display).toBe('none');
    });
});
