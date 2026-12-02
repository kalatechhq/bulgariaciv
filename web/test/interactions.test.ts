// Click/hover behaviour of HexMap: hover shows the tooltip and a hover
// feature-state, click pins a persistent selection (feature-state + tooltip
// survive moving away), clicking empty space clears it.
// @vitest-environment happy-dom
import { beforeAll, beforeEach, describe, expect, it, vi } from 'vitest';

import type { Feature } from 'geojson';

import type { BaseData } from '../src/map';

import { HexMap } from '../src/map';


interface FakeFeature {
    id: string | number;
    layer: { id: string };
    properties: Record<string, unknown>;
}

const state = vi.hoisted(() => {
    const handlers: Record<string, (event?: unknown) => void> = {};
    const featureStates: Record<string, Record<string, unknown>> = {};
    let queried: FakeFeature[] = [];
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
        addLayer(): void { /* no-op */ }
        getLayer(): object {
            return {};
        }
        getSource(): undefined {
            return undefined;
        }
        setPaintProperty(): void { /* no-op */ }
        setLayoutProperty(): void { /* no-op */ }
        setFeatureState(target: { source: string; id: string | number }, states: Record<string, unknown>): void {
            const key = `${target.source}/${String(target.id)}`;
            featureStates[key] = { ...featureStates[key], ...states };
        }
        fitBounds(): void { /* no-op */ }
        queryRenderedFeatures(): FakeFeature[] {
            return queried;
        }
    }
    return {
        handlers,
        featureStates,
        setQueried: (features: FakeFeature[]): void => {
            queried = features;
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
    properties: { id: 'h6-17', hasValue: true, value: 0.6 }
};

function makeMap(): { map: HexMap; tooltip: HTMLElement } {
    const tooltip = document.createElement('div');
    const map = new HexMap(document.createElement('div'), tooltip, baseData, (_level, props) =>
        props.hasValue === true ? [`${String(props.value)} бр.`] : null
    );
    state.handlers['load']?.();
    return { map, tooltip };
}

describe('HexMap interactions', () => {
    beforeEach(() => {
        for (const key of Object.keys(state.handlers)) {
            delete state.handlers[key];
        }
        for (const key of Object.keys(state.featureStates)) {
            delete state.featureStates[key];
        }
        state.setQueried([]);
    });

    it('Mousemove_OverFeature_ShowsTooltipAndHoverState', () => {
        const { tooltip } = makeMap();
        state.setQueried([hexFeature]);
        state.handlers['mousemove']?.({ point: { x: 10, y: 10 } });
        expect(tooltip.style.display).toBe('block');
        expect(tooltip.textContent).toContain('0.6 бр.');
        expect(state.featureStates['hex/h6-17']?.hover).toBe(true);
        expect(state.featureStates['hex/h6-17']?.selected).toBeUndefined();
    });

    it('Click_OnFeature_PinsSelectionThatSurvivesMovingAway', () => {
        const { map, tooltip } = makeMap();
        const selections: (string | null)[] = [];
        map.setOnSelect((level, key) => selections.push(level ? key : null));
        state.setQueried([hexFeature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        expect(state.featureStates['hex/h6-17']?.selected).toBe(true);
        expect(selections).toEqual(['h6-17']);
        // move away: hover clears, selection and tooltip stay
        state.setQueried([]);
        state.handlers['mousemove']?.({ point: { x: 500, y: 500 } });
        expect(state.featureStates['hex/h6-17']?.hover).toBe(false);
        expect(state.featureStates['hex/h6-17']?.selected).toBe(true);
        expect(tooltip.style.display).toBe('block');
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
        state.setQueried([
            { id: 2.2928101e19, layer: { id: 'adm1-fill' }, properties: { shapeID: '22928101B16069235588997', shapeName: 'Sofia City', hasValue: true, value: 35412 } }
        ]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        expect(selections).toEqual(['22928101B16069235588997']);
    });

    it('Mouseleave_Map_HidesTooltipEvenWhenASelectionIsPinned', () => {
        const { map, tooltip } = makeMap();
        map.setOnSelect(() => undefined);
        state.setQueried([hexFeature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        expect(tooltip.style.display).toBe('block');
        expect(state.featureStates['hex/h6-17']?.selected).toBe(true);
        state.handlers['mouseleave']?.();
        expect(tooltip.style.display).toBe('none');
        // the selection itself persists (outline + sidebar card)
        expect(state.featureStates['hex/h6-17']?.selected).toBe(true);
    });

    it('Mouseleave_Map_HidesHoverTooltip', () => {
        const { tooltip } = makeMap();
        state.setQueried([hexFeature]);
        state.handlers['mousemove']?.({ point: { x: 10, y: 10 } });
        expect(tooltip.style.display).toBe('block');
        state.handlers['mouseleave']?.();
        expect(tooltip.style.display).toBe('none');
        expect(state.featureStates['hex/h6-17']?.hover).toBe(false);
    });

    it('Click_OnEmptySpace_ClearsSelectionAndTooltip', () => {
        const { map, tooltip } = makeMap();
        const selections: (string | null)[] = [];
        map.setOnSelect((level, key) => selections.push(level ? key : null));
        state.setQueried([hexFeature]);
        state.handlers['click']?.({ point: { x: 10, y: 10 } });
        state.setQueried([]);
        state.handlers['click']?.({ point: { x: 500, y: 500 } });
        expect(state.featureStates['hex/h6-17']?.selected).toBe(false);
        expect(selections).toEqual(['h6-17', null]);
        expect(tooltip.style.display).toBe('none');
    });
});
