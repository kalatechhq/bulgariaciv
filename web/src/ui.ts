// Header, hash routing views and the lens switcher. Routing: '#/' is the
// map view, '#/about' the About page.
import { about, LANGS, t, type Lang } from './i18n';
import type { LensIndexEntry } from './lenses';

export type Route = 'map' | 'about';

export function currentRoute(): Route {
    return window.location.hash.startsWith('#/about') ? 'about' : 'map';
}

export interface MapViewElements {
    view: HTMLElement;
    canvas: HTMLElement;
    lensBar: HTMLElement;
    legend: HTMLElement;
    panel: HTMLElement;
    tooltip: HTMLElement;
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
            lensBar: existing.querySelector<HTMLElement>('#lens-bar') as HTMLElement,
            legend: existing.querySelector<HTMLElement>('#legend') as HTMLElement,
            panel: existing.querySelector<HTMLElement>('#provenance-panel') as HTMLElement,
            tooltip: existing.querySelector<HTMLElement>('#map-tooltip') as HTMLElement
        };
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
    panel.hidden = true;
    const tooltip = document.createElement('div');
    tooltip.id = 'map-tooltip';
    view.append(canvas, lensBar, legend, panel, tooltip);
    main.append(view);
    return { view, canvas, lensBar, legend, panel, tooltip };
}

export interface HeaderCallbacks {
    onLangChange(lang: Lang): void;
    onProvenanceToggle(): void;
    provenanceOpen: boolean;
}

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
    if (route === 'map') {
        const provenanceButton = document.createElement('button');
        provenanceButton.type = 'button';
        provenanceButton.textContent = t(lang, 'provenance');
        provenanceButton.setAttribute('aria-pressed', String(callbacks.provenanceOpen));
        provenanceButton.addEventListener('click', callbacks.onProvenanceToggle);
        nav.append(provenanceButton);
    }
    container.append(title, nav);
}

export interface LensBarCallbacks {
    onLensSelect(lens: LensIndexEntry | null): void;
}

export function renderLensBar(
    container: HTMLElement,
    lang: Lang,
    lenses: LensIndexEntry[],
    activeLensId: string | null,
    callbacks: LensBarCallbacks
): void {
    container.replaceChildren();
    const heading = document.createElement('div');
    heading.style.fontWeight = '600';
    heading.textContent = t(lang, 'lensesHeading');
    container.append(heading);
    if (lenses.length === 0) {
        const empty = document.createElement('div');
        empty.id = 'lens-empty';
        empty.textContent = t(lang, 'emptyLenses');
        container.append(empty);
        return;
    }
    const noneButton = document.createElement('button');
    noneButton.type = 'button';
    noneButton.className = 'lens-button';
    noneButton.setAttribute('aria-pressed', String(activeLensId === null));
    noneButton.textContent = t(lang, 'noLens');
    noneButton.addEventListener('click', () => callbacks.onLensSelect(null));
    container.append(noneButton);
    for (const lens of lenses) {
        const button = document.createElement('button');
        button.type = 'button';
        button.className = 'lens-button';
        button.setAttribute('aria-pressed', String(lens.id === activeLensId));
        const title = document.createElement('span');
        title.textContent = lens.titles[lang];
        const year = document.createElement('span');
        year.className = 'lens-year';
        year.textContent = `${t(lang, 'yearLabel')} ${lens.year}`;
        button.append(title, year);
        button.addEventListener('click', () => callbacks.onLensSelect(lens));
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
