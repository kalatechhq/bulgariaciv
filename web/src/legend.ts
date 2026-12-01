// d3-rendered legend: gradient bar for the active lens palette, a hatched
// swatch for missing data (null is hatched, never coloured), and the lens
// year label.
import { format, select } from 'd3';
import { buildScale } from './palettes';

export interface LegendModel {
    title: string;
    year: number;
    yearLabel: string;
    paletteName: string;
    domain: [number, number];
    unit: string;
    noDataLabel: string;
}

const numberFormat = format('~s');

export function renderLegend(container: HTMLElement, model: LegendModel | null): void {
    container.replaceChildren();
    if (!model) {
        return;
    }
    const title = document.createElement('div');
    title.className = 'legend-title';
    title.textContent = model.title;
    const year = document.createElement('div');
    year.className = 'legend-year';
    year.textContent = `${model.yearLabel} ${model.year}`;
    container.append(title, year);

    const width = 180;
    const height = 12;
    const svg = select(container)
        .append('svg')
        .attr('width', width + 40)
        .attr('height', height + 44)
        .attr('role', 'img');
    const defs = svg.append('defs');
    const gradient = defs.append('linearGradient').attr('id', 'legend-gradient');
    const scale = buildScale(model.paletteName, model.domain);
    const steps = 9;
    for (let i = 0; i < steps; i++) {
        const v = model.domain[0] + ((model.domain[1] - model.domain[0]) * i) / (steps - 1);
        gradient
            .append('stop')
            .attr('offset', `${(i / (steps - 1)) * 100}%`)
            .attr('stop-color', scale(v));
    }
    svg.append('rect')
        .attr('x', 20)
        .attr('y', 0)
        .attr('width', width)
        .attr('height', height)
        .attr('fill', 'url(#legend-gradient)')
        .attr('stroke', '#8a8578')
        .attr('stroke-width', 0.5);
    svg.append('text')
        .attr('x', 20)
        .attr('y', height + 13)
        .attr('font-size', 11)
        .text(`${numberFormat(model.domain[0])} ${model.unit}`);
    svg.append('text')
        .attr('x', 20 + width)
        .attr('y', height + 13)
        .attr('font-size', 11)
        .attr('text-anchor', 'end')
        .text(`${numberFormat(model.domain[1])} ${model.unit}`);

    const hatch = defs
        .append('pattern')
        .attr('id', 'legend-hatch')
        .attr('width', 8)
        .attr('height', 8)
        .attr('patternUnits', 'userSpaceOnUse')
        .attr('patternTransform', 'rotate(45)');
    hatch.append('rect').attr('width', 8).attr('height', 8).attr('fill', '#f0efe9');
    hatch.append('line').attr('x1', 0).attr('y1', 0).attr('x2', 0).attr('y2', 8).attr('stroke', '#46423a').attr('stroke-width', 2);
    svg.append('rect')
        .attr('x', 20)
        .attr('y', height + 22)
        .attr('width', 16)
        .attr('height', 12)
        .attr('fill', 'url(#legend-hatch)')
        .attr('stroke', '#8a8578')
        .attr('stroke-width', 0.5);
    svg.append('text')
        .attr('x', 42)
        .attr('y', height + 32)
        .attr('font-size', 11)
        .text(model.noDataLabel);
}
