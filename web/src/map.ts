// MapLibre GL map of Bulgaria. Base layers: optional OSM raster basemap with
// a default-on ESRI World Hillshade relief layer (raised above the admin/hex
// fills once the style loads, so the terrain is visible over land), then
// admin fills/outlines (adm0 strongest), land hexes, settlement points.
// Visibility per zoom matches levels.ts. No symbol/text layers (no external
// glyph server): top city names appear as HTML overlays (citylabels.ts), other
// feature names in a hover/click tooltip. When a lens
// is active, its values are joined onto the level layer's features by key
// (hex id / shapeID / ekatte) as value + hasValue, coloured with the lens
// palette, missing (null) shown with a runtime-generated hatch pattern.
// Admin-level (adm1/adm2) lens colours persist at every zoom below their
// band, and hover/click resolve to the lens's own level at any zoom, so an
// adm2-only lens stays visible and selectable on municipalities in the
// zoomed-out hex view. FlagGreen is reserved for the click-selection only;
// hover feedback is the pointer cursor and the tooltip, outlines stay at
// their default grey.
import maplibregl from 'maplibre-gl';
import type { ExpressionSpecification } from 'maplibre-gl';
import type { Feature, FeatureCollection, Geometry, Position } from 'geojson';
import { LEVEL_ZOOM_BANDS, LEVELS, levelAtZoom, type Level } from './levels';
import { buildLensScale, FlagGreen } from './palettes';
import { lensValue, type LensDefinition } from './lenses';

export interface SpineSettlement {
    ekatte: string;
    name: string;
    nameEn: string;
    lon?: number;
    lat?: number;
    kind?: number;
}

export interface BaseData {
    hex: FeatureCollection;
    adm0: FeatureCollection;
    adm1: FeatureCollection;
    adm2: FeatureCollection;
    settlements: FeatureCollection;
}

type FetchFn = typeof fetch;

async function fetchJson(url: string, fetchFn: FetchFn): Promise<unknown> {
    const response = await fetchFn(url);
    if (!response.ok) {
        throw new Error(`Failed to load ${url} (HTTP ${response.status})`);
    }
    return response.json();
}

export async function loadBaseData(fetchFn: FetchFn = fetch): Promise<BaseData> {
    const [hex, adm0, adm1, adm2, spine] = await Promise.all([
        fetchJson('data/hexgrid.geojson', fetchFn),
        fetchJson('data/admin/adm0.geojson', fetchFn),
        fetchJson('data/admin/adm1.geojson', fetchFn),
        fetchJson('data/admin/adm2.geojson', fetchFn),
        fetchJson('data/spine.json', fetchFn)
    ]);
    const hexCollection = hex as FeatureCollection;
    const landHexes: Feature[] = hexCollection.features
        .filter((feature) => feature.properties?.land === true)
        .map((feature) => ({ ...feature, id: String(feature.properties?.id ?? '') }));
    const withIds = (collection: FeatureCollection, key: string): FeatureCollection => ({
        ...collection,
        features: collection.features.map((feature) => ({
            ...feature,
            id: String(feature.properties?.[key] ?? '')
        }))
    });
    const settlementsSpine = (spine as { settlements?: SpineSettlement[] }).settlements ?? [];
    const settlementFeatures: Feature[] = settlementsSpine
        .filter((s) => typeof s.lon === 'number' && typeof s.lat === 'number')
        .map((s) => {
            const coordinates: Position = [s.lon as number, s.lat as number];
            const geometry: Geometry = { type: 'Point', coordinates };
            return {
                type: 'Feature',
                id: s.ekatte,
                geometry,
                properties: { ekatte: s.ekatte, name: s.name, nameEn: s.nameEn, kind: s.kind }
            };
        });
    return {
        hex: { ...hexCollection, features: landHexes },
        adm0: withIds(adm0 as FeatureCollection, 'shapeID'),
        adm1: withIds(adm1 as FeatureCollection, 'shapeID'),
        adm2: withIds(adm2 as FeatureCollection, 'shapeID'),
        settlements: { type: 'FeatureCollection', features: settlementFeatures }
    };
}

const LEVEL_SOURCE: Record<Level, keyof BaseData> = {
    hex: 'hex',
    adm1: 'adm1',
    adm2: 'adm2',
    settlement: 'settlements'
};

const LEVEL_KEY_PROP: Record<Level, string> = {
    hex: 'id',
    adm1: 'shapeID',
    adm2: 'shapeID',
    settlement: 'ekatte'
};

// District borders are a constant, subtle ink line at every zoom (no
// cross-fade, so they never flicker while zooming) and are raised above the
// lens fills and the hillshade; the click-selection (FlagGreen, drawn by the
// dedicated SELECTION_SOURCE layers, always on top, transitioned) is the only
// thing drawn over them. Hover feedback is the pointer cursor + tooltip.

// Levels switch by zoom, but not abruptly: each level's hard band is widened
// by FADE zoom units on each side and its layers cross-fade with a
// zoom-interpolated opacity, so e.g. hexes fade out while districts fade in
// instead of disappearing at a hard cutoff. The nominal bands (levels.ts)
// still drive the level pills.
const LEVEL_FADE = 0.9;

function levelZoom(level: Level): { minzoom?: number; maxzoom?: number } {
    const band = LEVEL_ZOOM_BANDS[level];
    switch (level) {
        case 'hex':
            return { maxzoom: band[1] + LEVEL_FADE };
        case 'settlement':
            return { minzoom: band[0] - LEVEL_FADE };
        default:
            return { minzoom: band[0] - LEVEL_FADE, maxzoom: band[1] + LEVEL_FADE };
    }
}

function fadeOpacity(level: Level): ExpressionSpecification {
    const zoom = levelZoom(level);
    const lo = zoom.minzoom ?? 0;
    const hi = zoom.maxzoom ?? 22;
    return [
        'interpolate',
        ['linear'],
        ['zoom'],
        lo,
        0,
        lo + LEVEL_FADE,
        1,
        hi - LEVEL_FADE,
        1,
        hi,
        0
    ] as unknown as ExpressionSpecification;
}

// Lens layers are different from the base fills: zooming out past a level's
// band must NOT fade the active lens away (zooming out to the country view is
// exactly when district colours should stay on screen to keep you oriented).
// Lens layers stay fully opaque down to zoom 0 and only fade out towards the
// top of their band, where a finer level takes over.
// The nominal band edges without the cross-fade widening: district borders
// switch exactly where the level itself switches, at constant opacity, so
// they never flicker mid-zoom.
function bandZoom(level: Level): { minzoom: number; maxzoom: number } {
    const band = LEVEL_ZOOM_BANDS[level];
    return { minzoom: band[0], maxzoom: band[1] };
}

function lensOpacity(level: Level): ExpressionSpecification {
    const hi = levelZoom(level).maxzoom ?? 22;
    return ['interpolate', ['linear'], ['zoom'], hi - LEVEL_FADE, 1, hi, 0] as unknown as ExpressionSpecification;
}

function makeHatchImage(): { width: number; height: number; data: Uint8ClampedArray } {
    const size = 16;
    const canvas = document.createElement('canvas');
    canvas.width = size;
    canvas.height = size;
    const ctx = canvas.getContext('2d');
    if (!ctx) {
        throw new Error('Canvas 2D context unavailable');
    }
    ctx.clearRect(0, 0, size, size);
    ctx.strokeStyle = 'rgba(70, 66, 56, 0.9)';
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.moveTo(-2, size + 2);
    ctx.lineTo(size + 2, -2);
    ctx.moveTo(-2, 2);
    ctx.lineTo(2, -2);
    ctx.moveTo(size - 2, size + 2);
    ctx.lineTo(size + 2, size - 2);
    ctx.stroke();
    const imageData = ctx.getImageData(0, 0, size, size);
    return { width: size, height: size, data: imageData.data };
}

export function bboxOfGeometry(geometry: Geometry): [number, number, number, number] {
    let minX = Infinity;
    let minY = Infinity;
    let maxX = -Infinity;
    let maxY = -Infinity;
    const visit = (coordinates: unknown): void => {
        if (Array.isArray(coordinates)) {
            if (typeof coordinates[0] === 'number' && typeof coordinates[1] === 'number') {
                const [x, y] = coordinates as [number, number];
                minX = Math.min(minX, x);
                minY = Math.min(minY, y);
                maxX = Math.max(maxX, x);
                maxY = Math.max(maxY, y);
            } else {
                for (const child of coordinates) {
                    visit(child);
                }
            }
        }
    };
    if (geometry.type === 'GeometryCollection') {
        for (const child of geometry.geometries) {
            const [a, b, c, d] = bboxOfGeometry(child);
            minX = Math.min(minX, a);
            minY = Math.min(minY, b);
            maxX = Math.max(maxX, c);
            maxY = Math.max(maxY, d);
        }
    } else if ('coordinates' in geometry) {
        visit(geometry.coordinates);
    }
    return [minX, minY, maxX, maxY];
}

export function bboxOf(collection: FeatureCollection): [number, number, number, number] {
    let minX = Infinity;
    let minY = Infinity;
    let maxX = -Infinity;
    let maxY = -Infinity;
    for (const feature of collection.features) {
        if (feature.geometry) {
            const [a, b, c, d] = bboxOfGeometry(feature.geometry);
            minX = Math.min(minX, a);
            minY = Math.min(minY, b);
            maxX = Math.max(maxX, c);
            maxY = Math.max(maxY, d);
        }
    }
    return [minX, minY, maxX, maxY];
}

export type TooltipText = (level: Level, properties: Record<string, unknown>, pinned: boolean) => string[] | null;

export type SelectCallback = (level: Level | null, key: string, properties: Record<string, unknown>) => void;

export interface MapLabels {
    closeLabel(): string;
}

// Dedicated top-most highlight for the clicked feature: a thick FlagGreen
// outline on the feature's own geometry, faded in/out with paint transitions
// so the selection appears smoothly. Kept in its own source so it works
// regardless of lens-layer stacking or feature-id coercion.
const SELECTION_SOURCE = 'selection-highlight';

const SELECTION_LAYER_IDS = ['selection-outline', 'selection-outline-point'] as const;

export class HexMap {
    readonly map: maplibregl.Map;
    private readonly data: BaseData;
    private readonly tooltip: HTMLElement;
    private tooltipText: TooltipText;
    private onSelect: SelectCallback | null = null;
    private readonly lensLayers: string[] = [];

    // Level of the currently applied lens; while set, hover/click resolve to
    // that level at any zoom (an adm2 lens stays selectable on municipalities
    // even in the zoomed-out hex view).
    private activeLensLevel: Level | null = null;
    private readonly labels: MapLabels;
    private selectionAnchor: [number, number] | null = null;
    private loaded = false;
    private pendingLens: LensDefinition | null = null;

    constructor(container: HTMLElement, tooltip: HTMLElement, data: BaseData, tooltipText: TooltipText, labels?: MapLabels) {
        this.data = data;
        this.tooltip = tooltip;
        this.tooltipText = tooltipText;
        this.labels = labels ?? { closeLabel: () => 'Close' };
        this.map = new maplibregl.Map({
            container,
            style: {
                version: 8,
                sources: {
                    osm: {
                        type: 'raster',
                        tiles: ['https://tile.openstreetmap.org/{z}/{x}/{y}.png'],
                        tileSize: 256,
                        attribution: '© OpenStreetMap contributors'
                    },
                    hillshade: {
                        type: 'raster',
                        tiles: [
                            'https://server.arcgisonline.com/ArcGIS/rest/services/Elevation/World_Hillshade/MapServer/tile/{z}/{y}/{x}'
                        ],
                        tileSize: 256,
                        attribution: 'Esri World Hillshade'
                    }
                },
                layers: [
                    { id: 'osm', type: 'raster', source: 'osm' },
                    {
                        id: 'hillshade',
                        type: 'raster',
                        source: 'hillshade',
                        layout: { visibility: 'visible' },
                        paint: { 'raster-opacity': 0.4 }
                    }
                ]
            },
            center: [25.5, 42.7],
            zoom: 6,
            attributionControl: false
        });
        this.map.addControl(
            new maplibregl.AttributionControl({
                customAttribution: '© OpenStreetMap contributors · geoBoundaries (CC BY 4.0) — geoboundaries.org'
            })
        );
        this.map.addControl(new maplibregl.NavigationControl());
        this.map.on('load', () => {
            this.loaded = true;
            this.map.addImage('hatch', makeHatchImage());
            for (const [id, collection] of Object.entries({
                hex: data.hex,
                adm0: data.adm0,
                adm1: data.adm1,
                adm2: data.adm2,
                settlements: data.settlements
            })) {
                this.map.addSource(id, { type: 'geojson', data: collection });
            }
            this.addBaseLayers();
            this.ensureSelectionLayers();
            const bounds = bboxOf(data.adm0);
            const sw: [number, number] = [bounds[0], bounds[1]];
            const ne: [number, number] = [bounds[2], bounds[3]];
            this.map.fitBounds([sw, ne], { padding: 20, animate: false });
            this.addHoverHandlers();
            // a lens applied before the style finished loading (the default
            // lens is requested right after construction) waits here
            if (this.pendingLens) {
                const lens = this.pendingLens;
                this.pendingLens = null;
                this.applyLens(lens);
            }
        });
    }

    setTooltipText(tooltipText: TooltipText): void {
        this.tooltipText = tooltipText;
    }

    setOnSelect(callback: SelectCallback | null): void {
        this.onSelect = callback;
    }

    private addBaseLayers(): void {
        const map = this.map;
        map.addLayer({
            id: 'adm0-fill',
            type: 'fill',
            source: 'adm0',
            paint: { 'fill-color': 'rgba(240, 238, 230, 0.55)' }
        });
        map.addLayer({
            id: 'adm1-fill',
            type: 'fill',
            source: 'adm1',
            ...levelZoom('adm1'),
            layout: { visibility: 'visible' },
            paint: {
                'fill-color': 'rgba(233, 230, 219, 0.5)',
                'fill-outline-color': 'rgba(120, 114, 100, 0.25)',
                'fill-opacity': fadeOpacity('adm1')
            }
        });
        map.addLayer({
            id: 'adm2-fill',
            type: 'fill',
            source: 'adm2',
            ...levelZoom('adm2'),
            layout: { visibility: 'visible' },
            paint: {
                'fill-color': 'rgba(226, 222, 210, 0.5)',
                'fill-outline-color': 'rgba(120, 114, 100, 0.25)',
                'fill-opacity': fadeOpacity('adm2')
            }
        });
        map.addLayer({
            id: 'hex-fill',
            type: 'fill',
            source: 'hex',
            ...levelZoom('hex'),
            layout: { visibility: 'visible' },
            paint: {
                'fill-color': '#ded9c8',
                'fill-outline-color': 'rgba(120, 114, 100, 0.35)',
                'fill-opacity': fadeOpacity('hex')
            }
        });
        // Subtle near-black district borders, shown only in their level's
        // zoom band at constant opacity (no fade, so they never flicker).
        // While a lens of that level is active the border stays visible at
        // every zoom, next to the zoom-persistent lens colours (see
        // ensureLensLayers / clearLens).
        map.addLayer({
            id: 'adm2-outline',
            type: 'line',
            source: 'adm2',
            ...bandZoom('adm2'),
            layout: { visibility: 'visible' },
            paint: { 'line-color': 'rgba(29, 39, 51, 0.4)', 'line-width': 0.7 }
        });
        map.addLayer({
            id: 'adm1-outline',
            type: 'line',
            source: 'adm1',
            ...bandZoom('adm1'),
            layout: { visibility: 'visible' },
            paint: { 'line-color': 'rgba(29, 39, 51, 0.55)', 'line-width': 1 }
        });
        map.addLayer({
            id: 'adm0-outline',
            type: 'line',
            source: 'adm0',
            paint: { 'line-color': '#4c463c', 'line-width': 1.8 }
        });
        map.addLayer({
            id: 'settlement-points',
            type: 'circle',
            source: 'settlements',
            ...levelZoom('settlement'),
            layout: { visibility: 'visible' },
            paint: {
                'circle-radius': ['interpolate', ['linear'], ['zoom'], 10.5, 3, 14, 5],
                'circle-color': '#6b655a',
                'circle-stroke-color': 'rgba(29, 39, 51, 0.45)',
                'circle-stroke-width': 0.7,
                'circle-opacity': fadeOpacity('settlement')
            }
        });
        // The hillshade starts under the (opaque) hex fill, which hides the
        // relief over land; raise it above the base fills but keep it below
        // the district borders, so the terrain shades the fills while the
        // borders stay crisp. Lens layers re-raise everything in
        // ensureLensLayers.
        map.moveLayer('hillshade', 'adm2-outline');
    }

    // Selection highlight lives in its own source, always raised above the
    // lens layers, with paint transitions so it fades in/out smoothly.
    private ensureSelectionLayers(): void {
        const map = this.map;
        if (!map.getSource(SELECTION_SOURCE)) {
            map.addSource(SELECTION_SOURCE, {
                type: 'geojson',
                data: { type: 'FeatureCollection', features: [] }
            });
        }
        const polyFilter = ['!', ['==', ['geometry-type'], 'Point']] as unknown as maplibregl.FilterSpecification;
        const pointFilter = ['==', ['geometry-type'], 'Point'] as unknown as maplibregl.FilterSpecification;
        const transition = { duration: 220, delay: 0 };
        const defs: Record<string, unknown>[] = [
            { id: 'selection-outline', type: 'line', filter: polyFilter, paint: { 'line-color': FlagGreen, 'line-width': 3.5, 'line-opacity': 0, 'line-opacity-transition': transition } },
            { id: 'selection-outline-point', type: 'circle', filter: pointFilter, paint: { 'circle-radius': 7, 'circle-color': 'rgba(0,0,0,0)', 'circle-stroke-color': FlagGreen, 'circle-stroke-width': 3, 'circle-opacity': 0, 'circle-opacity-transition': transition } }
        ];
        for (const def of defs) {
            if (!map.getLayer(def.id as string)) {
                map.addLayer({
                    ...def,
                    source: SELECTION_SOURCE,
                    layout: { visibility: 'visible' }
                } as unknown as maplibregl.LayerSpecification);
            }
        }
    }

    private raiseSelectionLayers(): void {
        for (const id of SELECTION_LAYER_IDS) {
            if (this.map.getLayer(id)) {
                this.map.moveLayer(id);
            }
        }
    }

    private setSelectionHighlight(geometry: Geometry | null, anchor: [number, number] | null): void {
        this.ensureSelectionLayers();
        this.raiseSelectionLayers();
        const source = this.map.getSource(SELECTION_SOURCE);
        if (source && source.type === 'geojson') {
            (source as maplibregl.GeoJSONSource).setData({
                type: 'FeatureCollection',
                features: geometry ? [{ type: 'Feature', geometry, properties: {} }] : []
            });
        }
        const on = geometry !== null;
        this.selectionAnchor = on ? anchor : null;
        const map = this.map;
        map.setPaintProperty('selection-outline', 'line-opacity', on ? 1 : 0);
        map.setPaintProperty('selection-outline-point', 'circle-opacity', on ? 1 : 0);
        if (on && anchor) {
            this.repositionPinnedCard();
        }
    }

    // The pinned card follows its feature while the map pans/zooms.
    private repositionPinnedCard(): void {
        const anchor = this.selectionAnchor;
        if (!anchor || this.tooltip.style.display === 'none') {
            return;
        }
        const point = this.map.project(anchor);
        this.tooltip.style.left = `${Math.round(point.x) + 14}px`;
        this.tooltip.style.top = `${Math.round(point.y) + 14}px`;
    }

    // Join the lens values onto the level layer's features and (re)paint the
    // lens layers for that level: a colour fill where hasValue, hatch where
    // missing.
    applyLens(lens: LensDefinition): void {
        // Before the style has loaded there are no sources/layers to paint;
        // defer to the load handler instead of silently skipping setData.
        if (!this.loaded) {
            this.pendingLens = lens;
            return;
        }
        // Switching lenses (possibly across levels) must hide the previous
        // lens's layers first, otherwise stale hex fills stay on top.
        this.clearLens();
        this.activeLensLevel = lens.level;
        const level = lens.level;
        const sourceId = LEVEL_SOURCE[level];
        const keyProp = LEVEL_KEY_PROP[level];
        const collection = { ...this.data[sourceId] };
        for (const feature of collection.features) {
            const key = String(feature.properties?.[keyProp] ?? '');
            const value = lensValue(lens, key);
            feature.properties = {
                ...feature.properties,
                value,
                hasValue: value !== null
            };
        }
        const source = this.map.getSource(sourceId);
        if (source && source.type === 'geojson') {
            (source as maplibregl.GeoJSONSource).setData(collection);
        }
        this.ensureLensLayers(level, lens);
    }

    clearLens(): void {
        this.pendingLens = null;
        this.activeLensLevel = null;
        for (const id of this.lensLayers) {
            if (this.map.getLayer(id)) {
                this.map.setLayoutProperty(id, 'visibility', 'none');
            }
        }
        // restore the band limits of the district borders widened for a lens
        for (const level of ['adm1', 'adm2'] as const) {
            const outlineId = `${level}-outline`;
            if (this.map.getLayer(outlineId)) {
                this.map.setLayerZoomRange(outlineId, ...LEVEL_ZOOM_BANDS[level]);
            }
        }
    }

    private ensureLensLayers(level: Level, lens: LensDefinition): void {
        const map = this.map;
        const sourceId = LEVEL_SOURCE[level];
        const zoom = levelZoom(level);
        // Admin-level lens colours stay on screen at every zoom below their
        // band (the zoomed-out country view keeps the district colours); only
        // the top of the band fades, where a finer level takes over. Hex and
        // settlement lens layers keep their full band range.
        const lensZoom = level === 'adm1' || level === 'adm2' ? { maxzoom: zoom.maxzoom } : zoom;
        const values = Object.values(lens.values).filter((v): v is number => typeof v === 'number');
        const domain: [number, number] =
            values.length > 0 ? [Math.min(...values), Math.max(...values)] : [0, 1];
        const scale = buildLensScale(lens.palette, domain);
        const valueExpression = scale.isSqrt ? ['sqrt', ['get', 'value']] : ['get', 'value'];
        const stops: unknown[] = ['interpolate', ['linear'], valueExpression];
        const steps = 9;
        for (let i = 0; i < steps; i++) {
            const v = domain[0] + ((domain[1] - domain[0]) * i) / (steps - 1);
            stops.push(scale.input(v), scale(v));
        }
        const colorExpression = stops as unknown as ExpressionSpecification;
        // Settlement lens circles scale with sqrt(value): big cities visibly
        // larger than villages, without letting Sofia swallow the map.
        const radiusScale = 5.5 / Math.sqrt(Math.max(domain[1], 1));
        const settlementRadius = [
            '+',
            ['interpolate', ['linear'], ['zoom'], 10.5, 3, 14, 5],
            ['*', ['sqrt', ['coalesce', ['get', 'value'], 0]], radiusScale]
        ] as unknown as ExpressionSpecification;
        const fillId = `${level}-lens-fill`;
        const hatchId = `${level}-lens-hatch`;
        for (const id of [fillId, hatchId]) {
            if (!map.getLayer(id)) {
                this.lensLayers.push(id);
            }
        }
        const isSettlement = level === 'settlement';
        if (!map.getLayer(fillId)) {
            const common = {
                id: fillId,
                source: sourceId,
                ...lensZoom,
                layout: { visibility: 'visible' as const },
                filter: ['boolean', ['get', 'hasValue'], false] as unknown as maplibregl.FilterSpecification
            };
            if (isSettlement) {
                map.addLayer({
                    ...common,
                    type: 'circle',
                    paint: {
                        'circle-radius': settlementRadius,
                        'circle-color': colorExpression,
                        'circle-stroke-color': 'rgba(29, 39, 51, 0.45)',
                        'circle-stroke-width': 0.7,
                        'circle-opacity': lensOpacity(level)
                    }
                });
            } else {
                map.addLayer({
                    ...common,
                    type: 'fill',
                    paint: {
                        'fill-color': colorExpression,
                        'fill-outline-color': 'rgba(29, 39, 51, 0.22)',
                        'fill-opacity': lensOpacity(level)
                    }
                });
            }
        } else {
            map.setPaintProperty(fillId, isSettlement ? 'circle-color' : 'fill-color', colorExpression);
            map.setLayoutProperty(fillId, 'visibility', 'visible');
        }
        if (!map.getLayer(hatchId)) {
            map.addLayer({
                id: hatchId,
                type: 'fill',
                source: sourceId,
                ...lensZoom,
                layout: { visibility: 'visible' },
                filter: ['!', ['boolean', ['get', 'hasValue'], false]],
                paint: { 'fill-pattern': 'hatch', 'fill-opacity': ['*', lensOpacity(level), 0.55] }
            });
        } else {
            map.setLayoutProperty(hatchId, 'visibility', 'visible');
        }
        // the relief shades the lens colours too; the stable district borders
        // stay above it, and only the selection highlight is drawn over them
        if (map.getLayer('hillshade')) {
            map.moveLayer('hillshade');
        }
        for (const id of ['adm2-outline', 'adm1-outline', 'adm0-outline']) {
            if (map.getLayer(id)) {
                map.moveLayer(id);
            }
        }
        // while a lens of an admin level is active, its district borders stay
        // visible at every zoom, matching the zoom-persistent lens colours
        if (level === 'adm1' || level === 'adm2') {
            const outlineId = `${level}-outline`;
            if (map.getLayer(outlineId)) {
                map.setLayerZoomRange(outlineId, 0, 24);
            }
        }
        this.raiseSelectionLayers();
    }

    private addHoverHandlers(): void {
        const map = this.map;
        // Click selects: the feature gets the dedicated highlight layers plus
        // a pinned card that stays until the next click on empty space or on
        // the card's close button.
        let selected: { level: Level; source: string; id: string | number } | null = null;
        const levelLayers: Record<string, Level> = {
            'hex-fill': 'hex',
            'adm1-fill': 'adm1',
            'adm2-fill': 'adm2',
            'settlement-points': 'settlement'
        };
        const sourceOf = (level: Level): string => (level === 'hex' ? 'hex' : level === 'settlement' ? 'settlements' : level);
        const setCursor = (cursor: string): void => {
            map.getCanvas().style.cursor = cursor;
        };
        const hideCard = (): void => {
            this.tooltip.classList.remove('pinned');
            this.tooltip.style.pointerEvents = 'none';
            this.tooltip.style.display = 'none';
        };
        const clearSelection = (): void => {
            if (selected) {
                selected = null;
                this.setSelectionHighlight(null, null);
                hideCard();
                this.onSelect?.(null, '', {});
            }
        };
        const showAt = (level: Level, source: string, feature: maplibregl.MapGeoJSONFeature, x: number, y: number, pin: boolean): void => {
            const id = feature.id as string | number;
            if (pin) {
                selected = { level, source, id };
                const geometry = feature.geometry ?? null;
                let anchor: [number, number] | null = null;
                if (geometry) {
                    if (geometry.type === 'Point') {
                        anchor = [geometry.coordinates[0], geometry.coordinates[1]];
                    } else {
                        const b = bboxOfGeometry(geometry);
                        anchor = [(b[0] + b[2]) / 2, (b[1] + b[3]) / 2];
                    }
                }
                this.setSelectionHighlight(geometry, anchor);
                // Key from properties, not feature.id: MapLibre may coerce
                // long numeric-looking ids, while properties keep the exact
                // shapeID / ЕКАТТЕ / hex id the lens values are keyed by.
                const props = feature.properties ?? {};
                const key = String(props.shapeID ?? props.ekatte ?? props.id ?? id);
                this.onSelect?.(level, key, props);
            }
            const lines = this.tooltipText(level, feature.properties ?? {}, pin);
            if (lines && lines.length > 0) {
                this.tooltip.replaceChildren();
                lines.forEach((line, index) => {
                    const div = document.createElement('div');
                    if (index === 0) {
                        div.className = 'tooltip-title';
                    }
                    div.textContent = line;
                    this.tooltip.append(div);
                });
                if (pin) {
                    const close = document.createElement('button');
                    close.type = 'button';
                    close.className = 'tooltip-close';
                    close.textContent = '×';
                    close.setAttribute('aria-label', this.labels.closeLabel());
                    close.addEventListener('click', (event) => {
                        event.stopPropagation();
                        clearSelection();
                    });
                    this.tooltip.append(close);
                    this.tooltip.classList.add('pinned');
                    this.tooltip.style.pointerEvents = 'auto';
                } else {
                    this.tooltip.classList.remove('pinned');
                    this.tooltip.style.pointerEvents = 'none';
                }
                this.tooltip.style.display = 'block';
                this.tooltip.style.left = `${x + 14}px`;
                this.tooltip.style.top = `${y + 14}px`;
            } else {
                this.tooltip.style.display = 'none';
            }
        };
        // Pick the active lens's level first (an adm2 lens stays selectable on
        // its municipalities even in the zoomed-out hex view, where the base
        // district fill is outside its zoom band and only the zoom-persistent
        // lens layers are rendered), then the visually dominant level at the
        // current zoom, then coarser levels so clicking empty space still works.
        const pickAt = (point: maplibregl.PointLike): { level: Level; source: string; feature: maplibregl.MapGeoJSONFeature } | null => {
            const current = levelAtZoom(map.getZoom());
            const order = [
                ...(this.activeLensLevel ? [this.activeLensLevel] : []),
                current,
                ...LEVELS.slice(0, LEVELS.indexOf(current))
            ].filter((level, index, all) => all.indexOf(level) === index);
            for (const level of order) {
                const baseLayerId = Object.keys(levelLayers).find((id) => levelLayers[id] === level);
                const candidateLayers = baseLayerId ? [baseLayerId] : [];
                if (this.activeLensLevel === level) {
                    candidateLayers.push(`${level}-lens-fill`, `${level}-lens-hatch`);
                }

                for (const layerId of candidateLayers) {
                    if (!map.getLayer(layerId)) {
                        continue;
                    }

                    const found = map.queryRenderedFeatures(point, { layers: [layerId] });
                    const feature = found[0];
                    if (feature && feature.id !== undefined) {
                        return { level, source: sourceOf(level), feature };
                    }
                }
            }
            return null;
        };
        map.on('mousemove', (event) => {
            const picked = pickAt(event.point);
            setCursor(picked ? 'pointer' : '');
            if (!picked) {
                if (!selected) {
                    this.tooltip.style.display = 'none';
                }
                return;
            }
            // A pinned selection card stays put; the hover tooltip resumes
            // once the selection is cleared.
            if (selected) {
                return;
            }
            showAt(picked.level, picked.source, picked.feature, event.point.x, event.point.y, false);
        });
        map.on('click', (event) => {
            const picked = pickAt(event.point);
            if (!picked) {
                clearSelection();
                hideCard();
                return;
            }
            showAt(picked.level, picked.source, picked.feature, event.point.x, event.point.y, true);
        });
        // the pinned card follows its feature while panning/zooming
        map.on('move', () => this.repositionPinnedCard());
        map.on('mouseleave', () => {
            setCursor('');
            // only the hover tooltip hides; a pinned selection card stays
            if (!selected) {
                this.tooltip.style.display = 'none';
            }
        });
        map.on('touchstart', () => {
            if (!selected) {
                this.tooltip.style.display = 'none';
            }
        });
    }
}
