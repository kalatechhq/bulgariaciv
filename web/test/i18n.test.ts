import { describe, expect, it } from 'vitest';
import { about, dictionaries, t } from '../src/i18n';

describe('i18n', () => {
    it('has identical key sets in bg and en', () => {
        expect(Object.keys(dictionaries.bg).sort()).toEqual(Object.keys(dictionaries.en).sort());
    });

    it('has no empty strings in either dictionary', () => {
        for (const lang of ['bg', 'en'] as const) {
            for (const [key, value] of Object.entries(dictionaries[lang])) {
                expect({ lang, key, empty: value.trim() === '' }).toEqual({ lang, key, empty: false });
            }
        }
    });

    it('t returns the dictionary entry for the language', () => {
        expect(t('en', 'navAbout')).toBe(dictionaries.en.navAbout);
        expect(t('bg', 'navAbout')).toBe(dictionaries.bg.navAbout);
    });

    it('credits OSM, geoBoundaries and the hillshade provider in the attribution bar in both languages', () => {
        for (const lang of ['bg', 'en'] as const) {
            const attribution = dictionaries[lang].mapAttribution;
            expect(attribution).toContain('OpenStreetMap');
            expect(attribution).toContain('geoBoundaries');
            expect(attribution).toContain('Esri');
        }
    });

    it('has the same number of About paragraphs in both languages', () => {
        expect(about.bg.length).toBeGreaterThan(0);
        expect(about.bg.length).toBe(about.en.length);
    });

    it('keeps the EN About text verbatim, including the credit sentence and the EU hosting line', () => {
        const text = about.en.join('\n');
        expect(text).toContain(
            'HexBG is an independent implementation for Bulgaria, developed with Mistral Large 4 and hosted in the EU by Codeberg.'
        );
        expect(text).toContain('hosted in the EU by Codeberg');
        expect(text).toContain('DOI: [placeholder]');
    });

    it('mirrors the About text in BG, preserving Codeberg and the EU hosting', () => {
        const text = about.bg.join('\n');
        expect(text).toContain('Codeberg');
        expect(text).toContain('ЕС');
        expect(text).toContain('[placeholder]');
    });
});
