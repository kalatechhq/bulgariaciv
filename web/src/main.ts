// App entry point: hash routing ('#/' map, '#/about'), language state
// (localStorage + document.documentElement.lang), lens switcher, provenance
// panel and the MapLibre map.
import 'maplibre-gl/dist/maplibre-gl.css';
import { DEFAULT_LANG, LANG_STORAGE_KEY, t, type Lang } from './i18n';
import { loadManifest, type Manifest } from './manifest';
import { loadLens, loadLensIndex, type LensDefinition, type LensIndexEntry } from './lenses';
import type { Level } from './levels';
import { HexMap, loadBaseData } from './map';
import { renderLegend } from './legend';
import { renderProvenance } from './provenance';
import { currentRoute, renderAbout, renderHeader, renderLensBar } from './ui';

interface State {
    lang: Lang;
    manifest: Manifest | null;
    lensIndex: LensIndexEntry[];
    activeLens: LensDefinition | null;
    provenanceOpen: boolean;
    hexMap: HexMap | null;
}

const state: State = {
    lang: loadLang(),
    manifest: null,
    lensIndex: [],
    activeLens: null,
    provenanceOpen: false,
    hexMap: null
};

function loadLang(): Lang {
    const stored = window.localStorage.getItem(LANG_STORAGE_KEY);
    return stored === 'en' || stored === 'bg' ? stored : DEFAULT_LANG;
}

function setLang(lang: Lang): void {
    state.lang = lang;
    window.localStorage.setItem(LANG_STORAGE_KEY, lang);
    document.documentElement.lang = lang;
    render();
}

function tooltipText(level: Level, properties: Record<string, unknown>): string | null {
    if (level === 'settlement') {
        const name = state.lang === 'bg' ? properties.name : properties.nameEn;
        return typeof name === 'string' && name !== '' ? name : null;
    }
    const shapeName = properties.shapeName;
    return typeof shapeName === 'string' && shapeName !== '' ? shapeName : null;
}

function legendModel(): import('./legend').LegendModel | null {
    const lens = state.activeLens;
    if (!lens) {
        return null;
    }
    const values = Object.values(lens.values).filter((v): v is number => typeof v === 'number');
    const domain: [number, number] = values.length > 0 ? [Math.min(...values), Math.max(...values)] : [0, 1];
    return {
        title: lens.titles[state.lang],
        year: lens.year,
        yearLabel: t(state.lang, 'yearLabel'),
        paletteName: lens.palette,
        domain,
        unit: lens.unit[state.lang],
        noDataLabel: t(state.lang, 'legendNoData')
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
        } catch (error) {
            showError(error);
            return;
        }
    }
    renderLensBarView();
    renderLegendView();
    renderProvenanceView();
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

function renderLensBarView(): void {
    const bar = document.getElementById('lens-bar');
    if (bar) {
        renderLensBar(bar, state.lang, state.lensIndex, state.activeLens?.id ?? null, {
            onLensSelect: (entry) => void selectLens(entry)
        });
    }
}

function renderLegendView(): void {
    const legend = document.getElementById('legend');
    if (legend) {
        renderLegend(legend, legendModel());
    }
}

function renderProvenanceView(): void {
    const panel = document.getElementById('provenance-panel');
    if (panel && state.manifest) {
        panel.hidden = !state.provenanceOpen;
        if (state.provenanceOpen) {
            renderProvenance(panel, state.manifest, state.lang, state.activeLens);
        }
    }
}

function renderMapView(): void {
    const main = document.getElementById('app-main');
    if (!main) {
        return;
    }
    main.replaceChildren();
    const view = document.createElement('div');
    view.id = 'map-view';
    const canvas = document.createElement('div');
    canvas.id = 'map-canvas';
    const lensBar = document.createElement('div');
    lensBar.id = 'lens-bar';
    const legend = document.createElement('div');
    legend.id = 'legend';
    const panel = document.createElement('aside');
    panel.id = 'provenance-panel';
    panel.hidden = !state.provenanceOpen;
    const tooltip = document.createElement('div');
    tooltip.id = 'map-tooltip';
    view.append(canvas, lensBar, legend, panel, tooltip);
    main.append(view);
    renderLensBarView();
    renderLegendView();
    renderProvenanceView();
    if (!state.hexMap) {
        void initMap(canvas, tooltip);
    } else {
        state.hexMap.map.resize();
        state.hexMap.setTooltipText(tooltipText);
    }
}

async function initMap(canvas: HTMLElement, tooltip: HTMLElement): Promise<void> {
    try {
        const [manifest, lensIndex, baseData] = await Promise.all([
            loadManifest(),
            loadLensIndex(),
            loadBaseData()
        ]);
        state.manifest = manifest;
        state.lensIndex = lensIndex;
        state.hexMap = new HexMap(canvas, tooltip, baseData, tooltipText);
        renderLensBarView();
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
        renderHeader(header, state.lang, route, {
            onLangChange: setLang,
            onProvenanceToggle: () => {
                state.provenanceOpen = !state.provenanceOpen;
                render();
            },
            provenanceOpen: state.provenanceOpen
        });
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
