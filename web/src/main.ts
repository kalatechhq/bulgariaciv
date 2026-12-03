// App entry point: hash routing ('#/' map, '#/about'), language state
// (localStorage + document.documentElement.lang), the lens dropdown, the level
// pills, the sidebar (search, whole-country profile, extremes), the legend
// card, the attribution bar, the provenance panel and the MapLibre map.
import 'maplibre-gl/dist/maplibre-gl.css';

import maplibregl from 'maplibre-gl';

import { DEFAULT_LANG, LANG_STORAGE_KEY, t, type Lang } from './i18n';

import { loadManifest, provenanceForSources, type Manifest } from './manifest';

import { defaultLens, loadLens, loadLensIndex, type LensDefinition, type LensIndexEntry } from './lenses';

import { LEVEL_FLY_ZOOM, lensChangeFlyZoom, levelAtZoom, type Level } from './levels';

import { bboxOf, HexMap, loadBaseData, type BaseData } from './map';

import { CityLabels } from './citylabels';

import type { SettlementPoint } from './labels';

import { tooltipLines } from './tooltip';

import { buildLensScale, FlagGreen } from './palettes';

import { renderLegend, type LegendModel } from './legend';

import { renderProvenance } from './provenance';

import { renderSidebar, type SidebarHeadline } from './sidebar';

import { buildSearchIndex, type SearchEntry } from './search';

import { extremes, formatLensValue, median, numericValues } from './stats';

import { loadSummary, type Summary } from './summary';

import {
    currentRoute,
    ensureMapView,
    levelName,
    renderAbout,
    renderEmptyState,
    renderHeader,
    renderLensSelect,
    renderLevelPills,
    type LevelChoice
} from './ui';

interface State {
    lang: Lang;
    manifest: Manifest | null;
    lensIndex: LensIndexEntry[];
    activeLens: LensDefinition | null;
    provenanceOpen: boolean;
    hexMap: HexMap | null;
    summary: Summary | null;
    baseData: BaseData | null;
    searchIndex: SearchEntry[];
    activeLevel: LevelChoice;
    marker: maplibregl.Marker | null;
    zoomSuppress: boolean;
    cityLabels: CityLabels | null;
    selected: { level: Level; key: string; properties: Record<string, unknown> } | null;
}

const state: State = {
    lang: loadLang(),
    manifest: null,
    lensIndex: [],
    activeLens: null,
    provenanceOpen: false,
    hexMap: null,
    summary: null,
    baseData: null,
    searchIndex: [],
    activeLevel: 'auto',
    marker: null,
    zoomSuppress: false,
    cityLabels: null,
    selected: null
};

function loadLang(): Lang {
    const stored = window.localStorage.getItem(LANG_STORAGE_KEY);
    return stored === 'en' || stored === 'bg' ? stored : DEFAULT_LANG;
}

function setLang(lang: Lang): void {
    state.lang = lang;
    window.localStorage.setItem(LANG_STORAGE_KEY, lang);
    document.documentElement.lang = lang;
    state.cityLabels?.setLang(lang);
    render();
}

function tooltipText(level: Level, properties: Record<string, unknown>, pinned: boolean): string[] | null {
    const lines = tooltipLines(state.lang, state.activeLens, level, properties, pinned);
    return lines.length > 0 ? lines : null;
}

// Display name for a lens key at the lens's level: hexes have no name (the id
// stands in), admin shapes carry shapeName, settlements the bilingual name.
function nameOf(level: Level, key: string): string {
    if (level === 'settlement') {
        const feature = state.baseData?.settlements.features.find((f) => f.id === key);
        const props = feature?.properties ?? {};
        const name = state.lang === 'bg' ? props.name : props.nameEn;
        return typeof name === 'string' && name !== '' ? name : key;
    }
    if (level === 'hex') {
        return key;
    }
    const source = level === 'adm1' ? state.baseData?.adm1 : state.baseData?.adm2;
    const feature = source?.features.find((f) => f.id === key);
    const name = feature?.properties?.shapeName;
    return typeof name === 'string' && name !== '' ? name : key;
}

// Headline stat of the sidebar: the median of the active lens's values at its
// level (labelled as a median, not as a national figure), or — with no lens —
// the national population density from the summary's reconciliation totals.
function headlineModel(): SidebarHeadline | null {
    const lens = state.activeLens;
    if (lens) {
        const values = numericValues(lens.values);
        const med = median(values);
        if (med === null) {
            return null;
        }
        const domain = values.length > 0 ? [Math.min(...values), Math.max(...values)] : [0, 1];
        return {
            value: med,
            format: lens.format ?? 'number',
            color: String(buildLensScale(lens.palette, domain as [number, number])(med)),
            unit: lens.unit[state.lang],
            label: `${levelName(state.lang, lens.level)} · ${t(state.lang, 'medianLabel')}`
        };
    }
    const summary = state.summary;
    if (summary?.nationalPopulation !== null && summary?.countryAreaKm2) {
        const density = (summary.nationalPopulation as number) / summary.countryAreaKm2;
        return {
            value: density,
            format: 'number',
            color: '#1d2733',
            unit: `${t(state.lang, 'peopleUnit')}/${t(state.lang, 'km2Unit')}`,
            label: t(state.lang, 'densityLabel')
        };
    }
    return null;
}

function legendModel(): LegendModel | null {
    const lens = state.activeLens;
    if (!lens || !state.manifest) {
        return null;
    }
    const values = numericValues(lens.values);
    const domain: [number, number] = values.length > 0 ? [Math.min(...values), Math.max(...values)] : [0, 1];
    const headline = headlineModel();
    return {
        lang: state.lang,
        title: lens.titles[state.lang],
        year: lens.year,
        yearLabel: t(state.lang, 'yearLabel'),
        sourcesLine: `${lens.sourceIds.join(' · ')} · ${lens.unit[state.lang]}`,
        paletteName: lens.palette,
        domain,
        unit: lens.unit[state.lang],
        format: lens.format ?? 'number',
        values,
        marker: headline
            ? {
                  value: headline.value,
                  label: `${t(state.lang, 'medianLabel')} ${formatLensValue(state.lang, headline.value, headline.format)}${headline.format === 'percent' ? '' : ` ${headline.unit}`}`
              }
            : null,
        noDataLabel: t(state.lang, 'legendNoData')
    };
}

function selectedModel(): { name: string; value: number | null; unit: string | null; format: 'number' | 'percent' } | null {
    const selected = state.selected;
    if (!selected) {
        return null;
    }
    const lens = state.activeLens;
    const props = selected.properties;
    let name: string;
    if (selected.level === 'settlement') {
        const candidate = state.lang === 'bg' ? props.name : props.nameEn;
        name = typeof candidate === 'string' && candidate !== '' ? candidate : selected.key;
    } else if (selected.level === 'hex') {
        name = selected.key;
    } else {
        const candidate = props.shapeName;
        name = typeof candidate === 'string' && candidate !== '' ? candidate : selected.key;
    }
    const value =
        lens && lens.level === selected.level && props.hasValue === true && typeof props.value === 'number'
            ? (props.value as number)
            : null;
    return {
        name,
        value,
        unit: lens ? lens.unit[state.lang] : null,
        format: lens?.format ?? 'number'
    };
}

function sidebarModel() {
    const lens = state.activeLens;
    const headline = headlineModel();
    const extremesModel = lens
        ? {
              extremes: extremes(lens.values, (key) => nameOf(lens.level, key), 5),
              extremesAmong: t(state.lang, 'extremesAmong').replace('{0}', levelName(state.lang, lens.level)),
              extremesUnit: lens.unit[state.lang]
          }
        : { extremes: null, extremesAmong: null, extremesUnit: null };
    return {
        lang: state.lang,
        provenanceOpen: state.provenanceOpen,
        summary: state.summary,
        format: lens?.format ?? 'number',
        headline,
        selected: selectedModel(),
        ...extremesModel,
        searchIndex: state.searchIndex
    };
}

async function selectLens(entry: LensIndexEntry | null): Promise<void> {
    if (!entry || !state.manifest) {
        state.activeLens = null;
        state.hexMap?.clearLens();
    } else {
        try {
            const lens = await loadLens(entry.file, state.manifest);
            state.activeLens = lens;
            state.hexMap?.applyLens(lens);
            // A lens lives on one level: fly out to that level's zoom band when
            // the map is zoomed in past it, but never zoom in — the lens colours
            // are zoom-persistent, so the data is already on screen where the
            // user is.
            const map = state.hexMap?.map;
            if (map && lensChangeFlyZoom(map.getZoom(), lens.level) !== null) {
                void chooseLevel(lens.level);
            }
        } catch (error) {
            showError(error);
            return;
        }
    }
    renderSidebarView();
    renderLensSelectView();
    renderLegendView();
    renderAttributionView();
    renderProvenanceView();
    renderEmptyStateView();
}

// While no lens is active, the map shows an empty-state card whose button
// nudges (pulses) the lens dropdown and opens it.
function renderEmptyStateView(): void {
    const element = document.getElementById('empty-state');
    if (!element) {
        return;
    }
    renderEmptyState(element, state.lang, state.activeLens === null, {
        onPickLens: () => {
            const bar = document.getElementById('lens-bar');
            if (!bar) {
                return;
            }
            bar.classList.remove('nudge');
            void bar.offsetWidth; // restart the pulse animation
            bar.classList.add('nudge');
            const select = bar.querySelector('select');
            select?.focus();
            select?.click();
        }
    });
}

function showError(error: unknown): void {
    const main = document.getElementById('app-main');
    if (main) {
        main.replaceChildren();
        const p = document.createElement('p');
        p.textContent = `${t(state.lang, 'errorLoadData')} ${error instanceof Error ? error.message : String(error)}`;
        main.append(p);
    }
}

function renderSidebarView(): void {
    const sidebar = document.getElementById('sidebar');
    if (sidebar) {
        renderSidebar(sidebar, sidebarModel(), {
            onLangChange: setLang,
            onProvenanceToggle: () => {
                state.provenanceOpen = !state.provenanceOpen;
                render();
            },
            onPick: (entry) => void pickSearchEntry(entry)
        });
    }
}

function renderLensSelectView(): void {
    const bar = document.getElementById('lens-bar');
    if (bar) {
        renderLensSelect(bar, state.lang, state.lensIndex, state.activeLens?.id ?? null, {
            onLensSelect: (entry) => void selectLens(entry)
        });
    }
}

function renderLevelPillsView(): void {
    const pills = document.getElementById('level-pills');
    if (pills) {
        renderLevelPills(pills, state.lang, state.activeLevel, { onLevel: (level) => void chooseLevel(level) });
    }
}

function renderLegendView(): void {
    const legend = document.getElementById('legend');
    if (legend) {
        renderLegend(legend, legendModel());
    }
}

function renderAttributionView(): void {
    const bar = document.getElementById('attribution-bar');
    if (!bar) {
        return;
    }
    const data = state.activeLens && state.manifest
        ? provenanceForSources(state.manifest, state.activeLens.sourceIds).map((source) => source.name).join(' · ')
        : t(state.lang, 'allSourcesHeading');
    const geometry = state.summary?.attributionGeometry ?? 'geoBoundaries (CC BY 4.0)';
    bar.textContent = `${t(state.lang, 'dataAttribution')}: ${data} | ${t(state.lang, 'geometryAttribution')}: ${geometry} | © OpenStreetMap contributors | ${t(state.lang, 'reliefAttribution')}: Esri World Hillshade`;
}

function renderProvenanceView(): void {
    const panel = document.getElementById('provenance-panel');
    if (panel && state.manifest) {
        panel.hidden = !state.provenanceOpen;
        if (state.provenanceOpen) {
            renderProvenance(panel, state.manifest, state.lang, state.activeLens, {
                onClose: () => {
                    state.provenanceOpen = false;
                    render();
                }
            });
        }
    }
}

function setActiveLevel(level: LevelChoice): void {
    state.activeLevel = level;
    renderLevelPillsView();
}

async function chooseLevel(level: LevelChoice): Promise<void> {
    const map = state.hexMap?.map;
    if (!map || !state.baseData) {
        setActiveLevel(level);
        return;
    }
    // Only 'auto' (fitBounds lands wherever the viewport fits) needs to keep
    // its pill across the resulting zoomend; explicit level pills are derived
    // from the zoom itself, so the pill can never disagree with the map.
    state.zoomSuppress = level === 'auto';
    if (level === 'auto') {
        const [minX, minY, maxX, maxY] = bboxOf(state.baseData.adm0);
        map.fitBounds([minX, minY, maxX, maxY], { padding: 20, animate: true });
    } else {
        map.flyTo({ center: [25.5, 42.7], zoom: LEVEL_FLY_ZOOM[level], animate: true });
    }
    setActiveLevel(level);
}

function pickSearchEntry(entry: SearchEntry): void {
    const map = state.hexMap?.map;
    if (!map) {
        return;
    }
    state.marker?.remove();
    state.marker = new maplibregl.Marker({ color: FlagGreen }).setLngLat([entry.lon, entry.lat]).addTo(map);
    const zoom =
        entry.level === 'settlement' ? 12 : entry.level === 'adm2' ? LEVEL_FLY_ZOOM.adm2 : entry.level === 'adm1' ? LEVEL_FLY_ZOOM.adm1 : LEVEL_FLY_ZOOM.hex;
    map.flyTo({ center: [entry.lon, entry.lat], zoom, animate: true });
    setActiveLevel(entry.level);
}

function renderMapView(): void {
    const main = document.getElementById('app-main');
    if (!main) {
        return;
    }
    const elements = ensureMapView(main);
    elements.sidebarToggle.setAttribute('aria-label', t(state.lang, 'menuLabel'));
    renderSidebarView();
    renderLensSelectView();
    renderLevelPillsView();
    renderLegendView();
    renderAttributionView();
    renderProvenanceView();
    if (!state.hexMap) {
        void initMap(elements.canvas, elements.tooltip);
    } else {
        state.hexMap.map.resize();
        state.hexMap.setTooltipText(tooltipText);
    }
}

function settlementsOf(baseData: BaseData): SettlementPoint[] {
    return baseData.settlements.features.flatMap((f) => {
        if (f.geometry?.type !== 'Point') {
            return [];
        }
        const [lon, lat] = f.geometry.coordinates;
        const props = f.properties ?? {};
        return [{
            ekatte: String(props.ekatte ?? f.id ?? ''),
            name: String(props.name ?? ''),
            nameEn: String(props.nameEn ?? ''),
            lon,
            lat,
            kind: typeof props.kind === 'number' ? props.kind : undefined
        }];
    });
}

// Population per ЕКАТТЕ for ranking the city labels, from the GRAO
// present-address lens file. If it is absent the labels fall back to the
// ЕКАТТЕ kind (town/city); a failed fetch is not an error.
async function populationLookup(fetchFn: typeof fetch = fetch): Promise<(ekatte: string) => number | null> {
    try {
        const response = await fetchFn('data/lenses/grao-settlement-present-2026.json');
        if (!response.ok) {
            return () => null;
        }
        const json = (await response.json()) as { values?: Record<string, unknown> };
        const values = json.values ?? {};
        return (ekatte) => (typeof values[ekatte] === 'number' ? (values[ekatte] as number) : null);
    } catch {
        return () => null;
    }
}

async function initMap(canvas: HTMLElement, tooltip: HTMLElement): Promise<void> {
    try {
        const [manifest, lensIndex, baseData, summary] = await Promise.all([
            loadManifest(),
            loadLensIndex(),
            loadBaseData(),
            loadSummary()
        ]);
        state.manifest = manifest;
        state.lensIndex = lensIndex;
        state.baseData = baseData;
        state.summary = summary;
        state.searchIndex = buildSearchIndex(baseData);
        state.hexMap = new HexMap(canvas, tooltip, baseData, tooltipText, { closeLabel: () => t(state.lang, 'close') });
        state.hexMap.setOnSelect((level, key, properties) => {
            state.selected = level ? { level, key, properties } : null;
            renderSidebarView();
        });
        state.cityLabels = new CityLabels(
            document.getElementById('city-labels') as HTMLElement,
            state.hexMap.map,
            settlementsOf(baseData),
            await populationLookup(),
            state.lang
        );
        state.hexMap.map.on('zoomend', () => {
            if (state.zoomSuppress) {
                state.zoomSuppress = false;
                return;
            }
            setActiveLevel(levelAtZoom(state.hexMap?.map.getZoom() ?? 6));
        });
        // open on the hex-level population lens: the country view is the hexagon mosaic
        void selectLens(defaultLens(state.lensIndex));
        renderSidebarView();
        renderLensSelectView();
        renderAttributionView();
        renderProvenanceView();
    } catch (error) {
        showError(error);
    }
}

function render(): void {
    document.documentElement.lang = state.lang;
    const header = document.getElementById('app-header');
    const route = currentRoute();
    if (header) {
        if (route === 'about') {
            renderHeader(header, state.lang, route, { onLangChange: setLang });
        } else {
            header.replaceChildren();
        }
    }
    const main = document.getElementById('app-main');
    if (!main) {
        return;
    }
    if (route === 'about') {
        renderAbout(main, state.lang);
    } else {
        renderMapView();
    }
}

window.addEventListener('hashchange', render);
render();
