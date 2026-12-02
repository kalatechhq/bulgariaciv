// Left sidebar card: brand (hexagon tricolour logo + name + tagline), About
// link, BG/EN pills and the provenance toggle; a search box over the named
// features; the whole-country profile with the headline stat of the active
// lens (or the national density when no lens is active); the highest/lowest
// extremes of the active lens; and the map hint.
import { LANGS, t, type Lang } from './i18n';

import type { Level } from './levels';

import { formatLensValue, formatNumber, type Extremes, type ValueFormat } from './stats';

import { searchEntries, type SearchEntry } from './search';

import type { Summary } from './summary';

export interface SidebarHeadline {
    value: number;
    format: ValueFormat;
    color: string;
    unit: string;
    label: string;
}

export interface SelectedFeature {
    name: string;
    value: number | null;
    unit: string | null;
    format: ValueFormat;
}

export interface SidebarModel {
    lang: Lang;
    provenanceOpen: boolean;
    summary: Summary | null;
    format: ValueFormat;
    headline: SidebarHeadline | null;
    selected: SelectedFeature | null;
    extremes: Extremes | null;
    extremesAmong: string | null;
    extremesUnit: string | null;
    searchIndex: SearchEntry[];
}

export interface SidebarCallbacks {
    onLangChange(lang: Lang): void;
    onProvenanceToggle(): void;
    onPick(entry: SearchEntry): void;
}

function logoSvg(): SVGSVGElement {
    const wrapper = document.createElement('div');
    wrapper.innerHTML =
        '<svg viewBox="0 0 32 32" width="30" height="30" aria-hidden="true" focusable="false">' +
        '<defs><clipPath id="hexbg-logo-clip"><path d="M16 2 28 9.5 28 22.5 16 30 4 22.5 4 9.5Z"/></clipPath></defs>' +
        '<g clip-path="url(#hexbg-logo-clip)">' +
        '<rect x="0" y="0" width="32" height="11" fill="#ffffff"/>' +
        '<rect x="0" y="11" width="32" height="10" fill="#00966E"/>' +
        '<rect x="0" y="21" width="32" height="11" fill="#D62612"/>' +
        '</g>' +
        '<path d="M16 2 28 9.5 28 22.5 16 30 4 22.5 4 9.5Z" fill="none" stroke="#1d2733" stroke-width="1.6"/>' +
        '</svg>';
    return wrapper.firstElementChild as SVGSVGElement;
}

function resultKindLabel(lang: Lang, level: Level): string {
    switch (level) {
        case 'adm1':
            return t(lang, 'resultDistrict');
        case 'adm2':
            return t(lang, 'resultMunicipality');
        default:
            return t(lang, 'resultSettlement');
    }
}

function renderSearch(
    container: HTMLElement,
    model: SidebarModel,
    callbacks: SidebarCallbacks
): void {
    const box = document.createElement('div');
    box.className = 'search';
    const input = document.createElement('input');
    input.type = 'search';
    input.className = 'search-input';
    input.placeholder = t(model.lang, 'searchPlaceholder');
    input.setAttribute('aria-label', t(model.lang, 'searchPlaceholder'));
    const results = document.createElement('ul');
    results.className = 'search-results';
    results.hidden = true;
    const showResults = (entries: SearchEntry[]): void => {
        results.replaceChildren();
        if (entries.length === 0) {
            const item = document.createElement('li');
            item.className = 'search-empty';
            item.textContent = t(model.lang, 'searchNoResults');
            results.append(item);
        } else {
            for (const entry of entries) {
                const item = document.createElement('li');
                const button = document.createElement('button');
                button.type = 'button';
                button.className = 'search-result';
                const name = document.createElement('span');
                name.className = 'search-result-name';
                name.textContent = model.lang === 'bg' ? entry.name : entry.nameEn || entry.name;
                const kind = document.createElement('span');
                kind.className = 'search-result-kind';
                kind.textContent = resultKindLabel(model.lang, entry.level);
                button.append(name, kind);
                button.addEventListener('click', () => {
                    results.hidden = true;
                    callbacks.onPick(entry);
                });
                item.append(button);
                results.append(item);
            }
        }
        results.hidden = false;
    };
    input.addEventListener('input', () => {
        const query = input.value.trim();
        if (query === '') {
            results.hidden = true;
            results.replaceChildren();
            return;
        }
        showResults(searchEntries(model.searchIndex, query));
    });
    input.addEventListener('focus', () => {
        if (input.value.trim() !== '') {
            showResults(searchEntries(model.searchIndex, input.value));
        }
    });
    box.append(input, results);
    container.append(box);
}

function statRow(label: string, value: string): HTMLElement {
    const row = document.createElement('div');
    row.className = 'stat-row';
    const labelElement = document.createElement('span');
    labelElement.className = 'stat-label';
    labelElement.textContent = label;
    const valueElement = document.createElement('span');
    valueElement.className = 'stat-value';
    valueElement.textContent = value;
    row.append(labelElement, valueElement);
    return row;
}

export function renderSidebar(container: HTMLElement, model: SidebarModel, callbacks: SidebarCallbacks): void {
    const lang = model.lang;
    container.replaceChildren();

    const brand = document.createElement('div');
    brand.className = 'brand';
    const logo = document.createElement('span');
    logo.className = 'brand-logo';
    logo.append(logoSvg());
    const brandText = document.createElement('div');
    brandText.className = 'brand-text';
    const name = document.createElement('span');
    name.className = 'brand-name';
    name.textContent = t(lang, 'appTitle');
    const tagline = document.createElement('span');
    tagline.className = 'brand-tagline';
    tagline.textContent = t(lang, 'tagline');
    brandText.append(name, tagline);
    const actions = document.createElement('div');
    actions.className = 'brand-actions';
    const aboutLink = document.createElement('a');
    aboutLink.className = 'nav-link';
    aboutLink.href = '#/about';
    aboutLink.textContent = t(lang, 'navAbout');
    const langGroup = document.createElement('span');
    langGroup.className = 'lang-pills';
    langGroup.setAttribute('aria-label', t(lang, 'langToggleLabel'));
    for (const candidate of LANGS) {
        const button = document.createElement('button');
        button.type = 'button';
        button.textContent = candidate.toUpperCase();
        button.setAttribute('aria-pressed', String(candidate === lang));
        button.addEventListener('click', () => callbacks.onLangChange(candidate));
        langGroup.append(button);
    }
    const provenanceButton = document.createElement('button');
    provenanceButton.type = 'button';
    provenanceButton.className = 'provenance-toggle';
    provenanceButton.textContent = t(lang, 'provenance');
    provenanceButton.setAttribute('aria-pressed', String(model.provenanceOpen));
    provenanceButton.addEventListener('click', callbacks.onProvenanceToggle);
    actions.append(aboutLink, langGroup, provenanceButton);
    brand.append(logo, brandText, actions);
    container.append(brand);

    renderSearch(container, model, callbacks);

    const scope = document.createElement('section');
    scope.className = 'scope';
    const scopeLabel = document.createElement('div');
    scopeLabel.className = 'scope-label';
    scopeLabel.textContent = t(lang, 'wholeCountry');
    const country = document.createElement('div');
    country.className = 'country-name';
    country.textContent = t(lang, 'countryName');
    scope.append(scopeLabel, country);
    if (model.summary) {
        if (model.summary.nationalPopulation !== null) {
            scope.append(
                statRow(
                    t(lang, 'population2025Label'),
                    `${formatNumber(lang, model.summary.nationalPopulation)} ${t(lang, 'peopleUnit')}`
                )
            );
        }
        if (model.summary.countryAreaKm2 !== null) {
            scope.append(
                statRow(t(lang, 'areaLabel'), `${formatNumber(lang, model.summary.countryAreaKm2, 0)} ${t(lang, 'km2Unit')}`)
            );
        }
    }
    if (model.headline) {
        const headline = document.createElement('div');
        headline.className = 'headline';
        const swatch = document.createElement('span');
        swatch.className = 'headline-swatch';
        swatch.style.backgroundColor = model.headline.color;
        const value = document.createElement('span');
        value.className = 'headline-value';
        value.textContent = formatLensValue(lang, model.headline.value, model.headline.format);
        const label = document.createElement('div');
        label.className = 'headline-label';
        label.textContent = `${model.headline.unit} · ${model.headline.label}`;
        headline.append(swatch, value, label);
        scope.append(headline);
    }
    container.append(scope);

    if (model.selected) {
        const section = document.createElement('section');
        section.className = 'selected';
        const name = document.createElement('div');
        name.className = 'selected-name';
        name.textContent = model.selected.name;
        section.append(name);
        if (model.selected.value !== null) {
            const value = document.createElement('div');
            value.className = 'selected-value';
            const formatted = formatLensValue(lang, model.selected.value, model.selected.format);
            value.textContent =
                model.selected.format === 'percent' || !model.selected.unit ? formatted : `${formatted} ${model.selected.unit}`;
            section.append(value);
        }
        container.append(section);
    }

    if (model.extremes && model.extremesAmong) {
        const section = document.createElement('section');
        section.className = 'extremes';
        const heading = document.createElement('div');
        heading.className = 'extremes-heading';
        heading.textContent = t(lang, 'extremesHeading');
        const sub = document.createElement('div');
        sub.className = 'extremes-sub';
        sub.textContent = model.extremesUnit ? `${model.extremesAmong} · ${model.extremesUnit}` : model.extremesAmong;
        section.append(heading, sub);
        const columns = document.createElement('div');
        columns.className = 'extremes-columns';
        for (const [labelKey, entries] of [
            ['highestLabel', model.extremes.highest],
            ['lowestLabel', model.extremes.lowest]
        ] as const) {
            const column = document.createElement('div');
            column.className = 'extreme-column';
            const columnTitle = document.createElement('div');
            columnTitle.className = 'extreme-column-title';
            columnTitle.textContent = t(lang, labelKey);
            column.append(columnTitle);
            const list = document.createElement('ol');
            for (const entry of entries) {
                const item = document.createElement('li');
                const itemName = document.createElement('span');
                itemName.className = 'extreme-name';
                itemName.textContent = entry.name;
                const itemValue = document.createElement('span');
                itemValue.className = 'extreme-value';
                itemValue.textContent = formatLensValue(lang, entry.value, model.format);
                item.append(itemName, itemValue);
                list.append(item);
            }
            column.append(list);
            columns.append(column);
        }
        section.append(columns);
        container.append(section);
    }

    const hint = document.createElement('p');
    hint.className = 'map-hint';
    hint.textContent = t(lang, 'mapHint');
    container.append(hint);
}
