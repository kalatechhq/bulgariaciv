// Legend card for the active lens: title with year, the lens's source names,
// a histogram of the value distribution (d3) with a marker at the headline
// stat, min/max labels, and a hatched swatch for missing data (null is
// hatched, never coloured).
import { select } from 'd3';

import { buildLensScale } from './palettes';

import { formatLensValue, histogram, type ValueFormat } from './stats';

import type { Lang } from './i18n';

export interface LegendMarker {
    value: number;
    label: string;
}

export interface LegendModel {
    lang: Lang;
    title: string;
    year: number;
    yearLabel: string;
    sourcesLine: string;
    paletteName: string;
    domain: [number, number];
    unit: string;
    format: ValueFormat;
    values: number[];
    marker: LegendMarker | null;
    noDataLabel: string;
}

const HISTOGRAM_BINS = 24;

export function renderLegend(container: HTMLElement, model: LegendModel | null): void {
    container.replaceChildren();
    if (!model) {
        return;
    }
    const header = document.createElement('div');
    header.className = 'legend-header';
    const title = document.createElement('div');
    title.className = 'legend-title';
    title.textContent = model.title;
    const year = document.createElement('div');
    year.className = 'legend-year';
    year.textContent = `${model.yearLabel} ${model.year}`;
    header.append(title, year);
    const sources = document.createElement('div');
    sources.className = 'legend-sources';
    sources.textContent = model.sourcesLine;
    container.append(header, sources);

    const width = 260;
    const barAreaHeight = 52;
    const markerLabelHeight = 14;
    const minMaxHeight = 14;
    const svg = select(container)
        .append('svg')
        .attr('width', width)
        .attr('height', barAreaHeight + markerLabelHeight + minMaxHeight)
        .attr('role', 'img');
    const scale = buildLensScale(model.paletteName, model.domain);
    // Fewer values (e.g. 28 districts) get fewer, fuller bins instead of a
    // sparse 24-bin strip.
    const binCount = Math.max(4, Math.min(HISTOGRAM_BINS, Math.ceil(model.values.length / 2)));
    const bins = histogram(model.values, binCount);
    const maxCount = Math.max(1, ...bins.map((bin) => bin.count));
    const span = model.domain[1] - model.domain[0] || 1;
    const xOf = (value: number): number => ((value - model.domain[0]) / span) * width;
    const barWidth = width / binCount;
    for (const bin of bins) {
        if (bin.count === 0) {
            continue;
        }
        const mid = (bin.x0 + bin.x1) / 2;
        svg.append('rect')
            .attr('x', xOf(bin.x0) + 0.5)
            .attr('y', barAreaHeight - (bin.count / maxCount) * barAreaHeight)
            .attr('width', Math.max(barWidth - 1, 1))
            .attr('height', (bin.count / maxCount) * barAreaHeight)
            .attr('fill', scale(mid));
    }
    if (model.marker) {
        // Keep the whole label inside the svg: clamp the marker x by the
        // estimated half text width (10px font, ~5.2px per char average).
        const halfLabel = model.marker.label.length * 2.6;
        const markerX = Math.min(Math.max(xOf(model.marker.value), halfLabel), width - halfLabel);
        svg.append('line')
            .attr('x1', markerX)
            .attr('x2', markerX)
            .attr('y1', 0)
            .attr('y2', barAreaHeight)
            .attr('stroke', '#1d2733')
            .attr('stroke-width', 1)
            .attr('stroke-dasharray', '3 2');
        svg.append('text')
            .attr('x', markerX)
            .attr('y', barAreaHeight + markerLabelHeight - 3)
            .attr('font-size', 10)
            .attr('text-anchor', 'middle')
            .text(model.marker.label);
    }
    svg.append('text')
        .attr('x', 0)
        .attr('y', barAreaHeight + markerLabelHeight + minMaxHeight - 3)
        .attr('font-size', 10)
        .text(`≤ ${formatLensValue(model.lang, model.domain[0], model.format)}`);
    svg.append('text')
        .attr('x', width)
        .attr('y', barAreaHeight + markerLabelHeight + minMaxHeight - 3)
        .attr('font-size', 10)
        .attr('text-anchor', 'end')
        .text(`≥ ${formatLensValue(model.lang, model.domain[1], model.format)}`);

    const defs = svg.append('defs');
    const hatch = defs
        .append('pattern')
        .attr('id', 'legend-hatch')
        .attr('width', 8)
        .attr('height', 8)
        .attr('patternUnits', 'userSpaceOnUse')
        .attr('patternTransform', 'rotate(45)');
    hatch.append('rect').attr('width', 8).attr('height', 8).attr('fill', '#f0efe9');
    hatch.append('line').attr('x1', 0).attr('y1', 0).attr('x2', 0).attr('y2', 8).attr('stroke', '#46423a').attr('stroke-width', 2);
    const noDataRow = document.createElement('div');
    noDataRow.className = 'legend-row';
    const swatch = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
    swatch.setAttribute('width', '16');
    swatch.setAttribute('height', '12');
    const rect = document.createElementNS('http://www.w3.org/2000/svg', 'rect');
    rect.setAttribute('width', '16');
    rect.setAttribute('height', '12');
    rect.setAttribute('fill', 'url(#legend-hatch)');
    rect.setAttribute('stroke', '#8a8578');
    rect.setAttribute('stroke-width', '0.5');
    swatch.append(rect);
    const noDataText = document.createElement('span');
    noDataText.textContent = model.noDataLabel;
    noDataRow.append(swatch, noDataText);
    container.append(noDataRow);
}
