// Zoom level table: which base layer is shown at which zoom. The same
// boundaries drive the MapLibre minzoom/maxzoom of the base layers.
export type Level = 'hex' | 'adm1' | 'adm2' | 'settlement';

export const LEVELS: Level[] = ['hex', 'adm1', 'adm2', 'settlement'];

export function levelAtZoom(zoom: number): Level {
    if (zoom < 7.5) {
        return 'hex';
    }
    if (zoom < 9) {
        return 'adm1';
    }
    if (zoom < 10.5) {
        return 'adm2';
    }
    return 'settlement';
}
