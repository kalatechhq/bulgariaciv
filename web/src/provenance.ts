// Provenance panel: reads data/manifest.json and lists every source with
// name, URL link, localized download date, size and monospaced SHA-256.
// When a lens is selected, a per-lens section lists its sourceIds' manifest
// entries; a geometry/spine section groups the geoboundaries-* and ekatte*
// sources.
import { provenanceForSources, type Manifest, type ManifestSource } from './manifest';
import { t, type Lang } from './i18n';
import type { LensDefinition } from './lenses';

function formatDate(iso: string, lang: Lang): string {
    const date = new Date(iso);
    if (Number.isNaN(date.getTime())) {
        return iso;
    }
    return date.toLocaleDateString(lang === 'bg' ? 'bg-BG' : 'en-GB', { dateStyle: 'long' });
}

function formatSize(bytes: number): string {
    if (bytes >= 1024 * 1024) {
        return `${(bytes / (1024 * 1024)).toFixed(2)} MiB (${bytes} B)`;
    }
    if (bytes >= 1024) {
        return `${(bytes / 1024).toFixed(1)} KiB (${bytes} B)`;
    }
    return `${bytes} B`;
}

function sourceEntry(lang: Lang, source: ManifestSource): HTMLElement {
    const wrapper = document.createElement('div');
    const name = document.createElement('div');
    name.textContent = source.name;
    name.style.fontWeight = '600';
    const link = document.createElement('a');
    link.href = source.url;
    link.textContent = source.url;
    link.target = '_blank';
    link.rel = 'noopener noreferrer';
    const meta = document.createElement('div');
    meta.textContent = `${t(lang, 'downloadedLabel')}: ${formatDate(source.downloadedAt, lang)} · ${t(lang, 'sizeLabel')}: ${formatSize(source.sizeBytes)}`;
    const sha = document.createElement('div');
    sha.className = 'sha256';
    sha.textContent = `${t(lang, 'shaLabel')}: ${source.sha256}`;
    wrapper.append(name, link, meta, sha);
    return wrapper;
}

function section(lang: Lang, heading: string, sources: ManifestSource[]): HTMLElement {
    const element = document.createElement('section');
    const h = document.createElement('h3');
    h.textContent = heading;
    element.append(h);
    for (const source of sources) {
        element.append(sourceEntry(lang, source));
    }
    return element;
}

export function renderProvenance(
    container: HTMLElement,
    manifest: Manifest,
    lang: Lang,
    lens: LensDefinition | null
): void {
    container.replaceChildren();
    const h = document.createElement('h2');
    h.textContent = t(lang, 'provenance');
    container.append(h);
    if (lens) {
        container.append(
            section(lang, `${t(lang, 'lensSourcesHeading')}: ${lens.titles[lang]} (${lens.year})`, provenanceForSources(manifest, lens.sourceIds))
        );
    }
    const geometry = manifest.sources.filter(
        (source) => source.id.startsWith('geoboundaries-') || source.id.startsWith('ekatte')
    );
    container.append(section(lang, t(lang, 'geometryHeading'), geometry));
    container.append(section(lang, t(lang, 'allSourcesHeading'), manifest.sources));
}
