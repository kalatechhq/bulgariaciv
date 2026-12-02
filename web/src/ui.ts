// Header (About page), hash routing views, the lens dropdown and the level
// pills. Routing: '#/' is the map view, '#/about' the About page. On the map
// view the header stays empty (CSS hides it) and the sidebar carries the
// brand, language, provenance and search controls.
import { about, LANGS, t, type Lang } from './i18n';

import { LEVELS, type Level } from './levels';
// LEVELS is ordered coarsest-first (hex, adm1, adm2, settlement), which is
// also the within-group display order of the lens dropdown.

import type { LensIndexEntry } from './lenses';

export type Route = 'map' | 'about';

export function currentRoute(): Route {
    return window.location.hash.startsWith('#/about') ? 'about' : 'map';
}

export interface MapViewElements {
    view: HTMLElement;
    canvas: HTMLElement;
    sidebar: HTMLElement;
    sidebarToggle: HTMLButtonElement;
    lensBar: HTMLElement;
    levelPills: HTMLElement;
    legend: HTMLElement;
    panel: HTMLElement;
    tooltip: HTMLElement;
    attribution: HTMLElement;
    labels: HTMLElement;
    emptyState: HTMLElement;
}

// Builds the map view skeleton once and reuses it on later renders: the
// MapLibre map is bound to its canvas element, so recreating the element on
// every route change (e.g. map -> about -> map) would detach it and leave a
// blank map.
export function ensureMapView(main: HTMLElement): MapViewElements {
    const existing = main.querySelector<HTMLElement>('#map-view');
    if (existing) {
        existing.hidden = false;
        const aboutView = main.querySelector<HTMLElement>('#about-view');
        if (aboutView) {
            aboutView.hidden = true;
        }
        return {
            view: existing,
            canvas: existing.querySelector<HTMLElement>('#map-canvas') as HTMLElement,
            sidebar: existing.querySelector<HTMLElement>('#sidebar') as HTMLElement,
            sidebarToggle: existing.querySelector<HTMLButtonElement>('#sidebar-toggle') as HTMLButtonElement,
            lensBar: existing.querySelector<HTMLElement>('#lens-bar') as HTMLElement,
            levelPills: existing.querySelector<HTMLElement>('#level-pills') as HTMLElement,
            legend: existing.querySelector<HTMLElement>('#legend') as HTMLElement,
            panel: existing.querySelector<HTMLElement>('#provenance-panel') as HTMLElement,
            tooltip: existing.querySelector<HTMLElement>('#map-tooltip') as HTMLElement,
            attribution: existing.querySelector<HTMLElement>('#attribution-bar') as HTMLElement,
            labels: existing.querySelector<HTMLElement>('#city-labels') as HTMLElement,
            emptyState: existing.querySelector<HTMLElement>('#empty-state') as HTMLElement
        };
    }
    main.replaceChildren();
    const view = document.createElement('div');
    view.id = 'map-view';
    const canvas = document.createElement('div');
    canvas.id = 'map-canvas';
    const sidebar = document.createElement('aside');
    sidebar.id = 'sidebar';
    const sidebarToggle = document.createElement('button');
    sidebarToggle.type = 'button';
    sidebarToggle.id = 'sidebar-toggle';
    sidebarToggle.textContent = '☰';
    sidebarToggle.setAttribute('aria-controls', 'sidebar');
    sidebarToggle.setAttribute('aria-expanded', 'false');
    sidebarToggle.addEventListener('click', () => {
        const open = sidebar.classList.toggle('open');
        sidebarToggle.setAttribute('aria-expanded', String(open));
        sidebarToggle.textContent = open ? '✕' : '☰';
    });
    const topBar = document.createElement('div');
    topBar.id = 'top-bar';
    const lensBar = document.createElement('div');
    lensBar.id = 'lens-bar';
    const levelPills = document.createElement('div');
    levelPills.id = 'level-pills';
    topBar.append(lensBar, levelPills);
    const emptyState = document.createElement('div');
    emptyState.id = 'empty-state';
    emptyState.hidden = true;
    const legend = document.createElement('div');
    legend.id = 'legend';
    const panel = document.createElement('aside');
    panel.id = 'provenance-panel';
    panel.hidden = true;
    const tooltip = document.createElement('div');
    tooltip.id = 'map-tooltip';
    const attribution = document.createElement('div');
    attribution.id = 'attribution-bar';
    const labels = document.createElement('div');
    labels.id = 'city-labels';
    view.append(canvas, labels, sidebarToggle, sidebar, topBar, emptyState, legend, panel, tooltip, attribution);
    main.append(view);
    return { view, canvas, sidebar, sidebarToggle, lensBar, levelPills, legend, panel, tooltip, attribution, labels, emptyState };
}

export interface EmptyStateCallbacks {
    onPickLens(): void;
}

// Shown while no lens is active: the map is plain grey, so say outright that
// a lens must be picked and offer a button that opens the lens dropdown.
export function renderEmptyState(container: HTMLElement, lang: Lang, visible: boolean, callbacks: EmptyStateCallbacks): void {
    container.hidden = !visible;
    container.replaceChildren();
    if (!visible) {
        return;
    }
    const text = document.createElement('p');
    text.className = 'empty-state-text';
    text.textContent = t(lang, 'emptyStateHint');
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'empty-state-cta';
    button.textContent = t(lang, 'emptyStateCta');
    button.addEventListener('click', () => callbacks.onPickLens());
    container.append(text, button);
}

export interface HeaderCallbacks {
    onLangChange(lang: Lang): void;
}

// Slim top bar, rendered on the About page only; on the map view the header
// element stays empty and CSS hides it.
export function renderHeader(container: HTMLElement, lang: Lang, route: Route, callbacks: HeaderCallbacks): void {
    container.replaceChildren();
    const title = document.createElement('span');
    title.className = 'app-title';
    title.textContent = t(lang, 'appTitle');
    const nav = document.createElement('nav');

    const mapLink = document.createElement('a');
    mapLink.className = 'nav-link';
    mapLink.href = '#/';
    mapLink.textContent = t(lang, 'navMap');
    const aboutLink = document.createElement('a');
    aboutLink.className = 'nav-link';
    aboutLink.href = '#/about';
    aboutLink.textContent = t(lang, 'navAbout');
    aboutLink.setAttribute('aria-current', route === 'about' ? 'page' : 'false');

    const langGroup = document.createElement('span');
    langGroup.setAttribute('aria-label', t(lang, 'langToggleLabel'));
    for (const candidate of LANGS) {
        const button = document.createElement('button');
        button.type = 'button';
        button.textContent = candidate.toUpperCase();
        button.setAttribute('aria-pressed', String(candidate === lang));
        button.addEventListener('click', () => callbacks.onLangChange(candidate));
        langGroup.append(button);
    }

    nav.append(mapLink, aboutLink, langGroup);
    container.append(title, nav);
}

export interface LensSelectCallbacks {
    onLensSelect(lens: LensIndexEntry | null): void;
}

// Lens groups in display order: generic demographic/economic lenses first,
// elections last; unknown groups after, alphabetically.
const GROUP_ORDER = ['population', 'economy', 'elections'];

const GROUP_LABEL_KEYS: Record<string, string> = {
    population: 'groupPopulation',
    economy: 'groupEconomy',
    elections: 'groupElections',
    other: 'groupOther'
};

function groupLabel(lang: Lang, group: string): string {
    const key = GROUP_LABEL_KEYS[group];
    return key ? t(lang, key) : group;
}

function orderedGroups(lenses: LensIndexEntry[]): string[] {
    const groups = [...new Set(lenses.map((lens) => lens.group ?? 'other'))];
    return groups.sort((a, b) => {
        const ia = GROUP_ORDER.indexOf(a);
        const ib = GROUP_ORDER.indexOf(b);
        if (ia !== -1 || ib !== -1) {
            return (ia === -1 ? GROUP_ORDER.length : ia) - (ib === -1 ? GROUP_ORDER.length : ib);
        }
        return a.localeCompare(b);
    });
}

// The lens picker is a dropdown grouped by lens group (population, economy,
// elections, …): with a dozen lenses a flat list is hard to scan. The year
// rides along in each option label.
export function renderLensSelect(
    container: HTMLElement,
    lang: Lang,
    lenses: LensIndexEntry[],
    activeLensId: string | null,
    callbacks: LensSelectCallbacks
): void {
    container.replaceChildren();
    const select = document.createElement('select');
    select.className = 'lens-select';
    select.setAttribute('aria-label', t(lang, 'lensSelectLabel'));
    const noneOption = document.createElement('option');
    noneOption.value = '';
    noneOption.textContent = t(lang, 'noLens');
    select.append(noneOption);
    for (const group of orderedGroups(lenses)) {
        const optgroup = document.createElement('optgroup');
        optgroup.label = groupLabel(lang, group);
        // within a group: the coarsest level first (what the country view
        // shows), settlements last
        const inGroup = lenses
            .filter((candidate) => (candidate.group ?? 'other') === group)
            .sort((a, b) => LEVELS.indexOf(a.level) - LEVELS.indexOf(b.level));
        for (const lens of inGroup) {
            const option = document.createElement('option');
            option.value = lens.id;
            option.textContent = `${lens.titles[lang]} · ${lens.year}`;
            optgroup.append(option);
        }
        select.append(optgroup);
    }
    select.value = activeLensId ?? '';
    select.disabled = lenses.length === 0;
    select.addEventListener('change', () => {
        const id = select.value;
        callbacks.onLensSelect(id === '' ? null : (lenses.find((lens) => lens.id === id) ?? null));
    });
    container.append(select);
}

export type LevelChoice = 'auto' | Level;

export interface LevelPillsCallbacks {
    onLevel(level: LevelChoice): void;
}

// Auto refits the whole country; a level pill flies the map into that level's
// zoom band (the levels themselves are zoom-driven, see levels.ts).
export function renderLevelPills(
    container: HTMLElement,
    lang: Lang,
    active: LevelChoice,
    callbacks: LevelPillsCallbacks
): void {
    container.replaceChildren();
    const choices: { value: LevelChoice; label: string }[] = [
        { value: 'auto', label: t(lang, 'levelAuto') },
        ...LEVELS.map((level) => ({ value: level as LevelChoice, label: levelName(lang, level) }))
    ];
    for (const choice of choices) {
        const button = document.createElement('button');
        button.type = 'button';
        button.className = 'level-pill';
        button.textContent = choice.label;
        button.setAttribute('aria-pressed', String(choice.value === active));
        button.addEventListener('click', () => callbacks.onLevel(choice.value));
        container.append(button);
    }
}

const LICENCE_KEYS = [
    'licenceNsi',
    'licenceGrao',
    'licenceCik',
    'licenceAz',
    'licenceCorine',
    'licenceGb',
    'licenceOsm'
] as const;

export function renderAbout(container: HTMLElement, lang: Lang): void {
    // Keep #map-view in the DOM (hidden): the MapLibre canvas is bound to it,
    // and detaching it would leave a blank map when navigating back.
    const mapView = container.querySelector<HTMLElement>('#map-view');
    if (mapView) {
        mapView.hidden = true;
    }
    let view = container.querySelector<HTMLElement>('#about-view');
    if (!view) {
        view = document.createElement('div');
        view.id = 'about-view';
    }
    view.hidden = false;
    view.replaceChildren();
    const h1 = document.createElement('h1');
    h1.textContent = t(lang, 'aboutHeading');
    view.append(h1);
    for (const paragraph of about[lang]) {
        const p = document.createElement('p');
        p.textContent = paragraph;
        view.append(p);
    }
    const licencesHeading = document.createElement('h2');
    licencesHeading.textContent = t(lang, 'aboutSourcesLicences');
    const list = document.createElement('ul');
    for (const key of LICENCE_KEYS) {
        const item = document.createElement('li');
        item.textContent = t(lang, key);
        list.append(item);
    }
    view.append(licencesHeading, list);

    const limitationsHeading = document.createElement('h2');
    limitationsHeading.textContent = t(lang, 'aboutKnownLimitations');
    const limitation = document.createElement('p');
    limitation.textContent = t(lang, 'limitationCache');
    view.append(limitationsHeading, limitation);

    const credits = document.createElement('p');
    credits.className = 'credits';
    credits.textContent = t(lang, 'credits');
    view.append(credits);
    container.append(view);
}

export function levelName(lang: Lang, level: string): string {
    switch (level) {
        case 'hex':
            return t(lang, 'levelHex');
        case 'adm1':
            return t(lang, 'levelAdm1');
        case 'adm2':
            return t(lang, 'levelAdm2');
        case 'settlement':
            return t(lang, 'levelSettlement');
        default:
            return level;
    }
}
