// Tooltip lines for a hovered/clicked feature: the name (settlements have a
// bilingual one, admin shapes shapeName, hexes none) and — when a lens is
// active — the feature's value with the lens unit. A feature with no value
// under the active lens is labelled as missing (null is never zero).
import { t, type Lang } from './i18n';

import type { Level } from './levels';

import type { LensDefinition } from './lenses';

import { formatNumber } from './stats';

export function tooltipLines(
    lang: Lang,
    lens: LensDefinition | null,
    level: Level,
    properties: Record<string, unknown>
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
        if (properties.hasValue === true && typeof properties.value === 'number') {
            const value = properties.value;
            const digits = value !== 0 && Math.abs(value) < 1 ? 2 : Math.abs(value) < 100 ? 1 : 0;
            lines.push(`${formatNumber(lang, value, digits)} ${activeLens.unit[lang]}`);
        } else if (name) {
            lines.push(t(lang, 'legendNoData'));
        }
    }
    return lines;
}
