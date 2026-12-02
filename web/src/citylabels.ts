// DOM side of the city labels: one absolutely-positioned div per picked
// settlement, re-projected on every map move. Hidden from the settlement
// zoom up, where the settlement points themselves appear.
import type maplibregl from 'maplibre-gl';

import type { Lang } from './i18n';

import { pickCityLabels, type CityLabel, type SettlementPoint } from './labels';

const SETTLEMENT_ZOOM = 10.5;

export class CityLabels {
    private readonly container: HTMLElement;
    private readonly map: maplibregl.Map;
    private readonly labels: CityLabel[];
    private readonly elements = new Map<string, HTMLElement>();
    private lang: Lang;

    constructor(
        container: HTMLElement,
        map: maplibregl.Map,
        settlements: SettlementPoint[],
        populationOf: (ekatte: string) => number | null,
        lang: Lang
    ) {
        this.container = container;
        this.map = map;
        this.lang = lang;
        this.labels = pickCityLabels(settlements, populationOf);
        this.map.on('move', () => this.update());
        this.update();
    }

    setLang(lang: Lang): void {
        this.lang = lang;
        this.update();
    }

    update(): void {
        const canvas = this.map.getCanvas();
        const width = canvas.clientWidth;
        const height = canvas.clientHeight;
        const showLabels = this.map.getZoom() < SETTLEMENT_ZOOM;
        for (const label of this.labels) {
            let element = this.elements.get(label.ekatte);
            if (!element) {
                element = document.createElement('div');
                element.className = 'city-label';
                this.container.append(element);
                this.elements.set(label.ekatte, element);
            }
            if (!showLabels) {
                element.style.display = 'none';
                continue;
            }
            const point = this.map.project([label.lon, label.lat]);
            if (point.x < -80 || point.y < -24 || point.x > width + 80 || point.y > height + 24) {
                element.style.display = 'none';
                continue;
            }
            element.textContent = this.lang === 'bg' ? label.name : label.nameEn || label.name;
            element.style.display = 'block';
            element.style.transform = `translate(${point.x}px, ${point.y}px) translate(-50%, -110%)`;
        }
    }
}
