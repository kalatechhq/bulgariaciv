// Tooltip lines for a hovered/clicked feature: the name (settlements have a
// bilingual one, admin shapes shapeName, hexes none) and — when a lens is
// active — the feature's value with the lens unit. A feature with no value
// under the active lens is labelled as missing (null is never zero).
import { t, type Lang } from './i18n';

import type { Level } from './levels';

import type { LensDefinition } from './lenses';

import { formatLensValue, formatNumber } from './stats';

export function tooltipLines(
    lang: Lang,
    lens: LensDefinition | null,
    level: Level,
    properties: Record<string, unknown>,
    pinned = false
): string[] {
    let name: string | null = null;
    if (level === 'settlement') {
        const candidate = lang === 'bg' ? properties.name : properties.nameEn;
        name = typeof candidate === 'string' && candidate !== '' ? candidate : null;
    } else if (level !== 'hex') {
        const candidate = properties.shapeName;
        name = typeof candidate === 'string' && candidate !== '' ? candidate : null;
    }
    const lines: string[] = [];
    if (name) {
        lines.push(name);
    }
    // A lens only colours/labels its own level; on other levels the feature
    // carries no value for it (stale value props from a previous lens must
    // not leak into the tooltip).
    const activeLens = lens && lens.level === level ? lens : null;
    if (activeLens) {
        const format = activeLens.format ?? 'number';
        if (properties.hasValue === true && typeof properties.value === 'number') {
            const formatted = formatLensValue(lang, properties.value, format);
            lines.push(format === 'percent' ? formatted : `${formatted} ${activeLens.unit[lang]}`);
        } else if (name) {
            lines.push(t(lang, 'legendNoData'));
        }
    }
    // Hexes carry their cell size (areaKm2 in the grid); it is secondary info,
    // so it goes after the lens value, never as the tooltip heading.
    if (level === 'hex' && typeof properties.areaKm2 === 'number') {
        lines.push(`${formatNumber(lang, properties.areaKm2, 1)} ${t(lang, 'km2Unit')}`);
    }
    // A pinned (clicked) card must never be empty-handed: with no lens it
    // points at the lens menu, with a lens from another level it says so.
    if (pinned) {
        if (!lens) {
            lines.push(t(lang, 'pickLensHint'));
        } else if (!activeLens) {
            lines.push(t(lang, 'wrongLevelHint'));
        }
    }
    return lines;
}
