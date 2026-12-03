// Zoom level table: which base layer is shown at which zoom. The same
// boundaries drive the MapLibre minzoom/maxzoom of the base layers.
export type Level = 'hex' | 'adm1' | 'adm2' | 'settlement';

export const LEVELS: Level[] = ['hex', 'adm1', 'adm2', 'settlement'];

// Zoom band in which each level is the visible one. levelAtZoom reads the band
// edges; the level pills fly into LEVEL_FLY_ZOOM, a comfortable zoom inside
// each band (lens changes use it too, but only to zoom out — see
// lensChangeFlyZoom).
export const LEVEL_ZOOM_BANDS: Record<Level, [number, number]> = {
    hex: [0, 7.5],
    adm1: [7.5, 9],
    adm2: [9, 10.5],
    settlement: [10.5, 22]
};

export const LEVEL_FLY_ZOOM: Record<Level, number> = {
    hex: 6.5,
    adm1: 8.2,
    adm2: 9.8,
    settlement: 11.5
};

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

// On a lens change the map flies to the lens's level band only when that means
// zooming out (revealing the data's own view from a deeper zoom); it never
// zooms in, because lens colours are zoom-persistent and already visible at
// the current zoom. Returns the fly target zoom, or null to stay put.
export function lensChangeFlyZoom(currentZoom: number, level: Level): number | null {
    const target = LEVEL_FLY_ZOOM[level];
    return currentZoom > target ? target : null;
}
