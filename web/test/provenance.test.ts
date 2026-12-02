// @vitest-environment happy-dom
import { describe, expect, it, vi } from 'vitest';

import { renderProvenance } from '../src/provenance';
import type { Manifest } from '../src/manifest';

const manifest: Manifest = {
    generatedAt: '2026-12-02',
    sources: [
        {
            id: 'grao-settlements-2026-09-15',
            name: 'GRAO register',
            url: 'https://example.invalid/grao',
            downloadedAt: '2026-09-15',
            sizeBytes: 123,
            sha256: 'abc123'
        },
        {
            id: 'geoboundaries-adm2',
            name: 'geoBoundaries ADM2',
            url: 'https://example.invalid/gb',
            downloadedAt: '2026-01-01',
            sizeBytes: 789,
            sha256: 'def456'
        }
    ]
};

describe('renderProvenance', () => {
    it('RenderProvenance_WithCallbacks_RendersCloseButtonThatFiresOnClose', () => {
        const container = document.createElement('aside');
        const onClose = vi.fn();
        renderProvenance(container, manifest, 'en', null, { onClose });
        const close = container.querySelector<HTMLButtonElement>('.provenance-close');
        expect(close).not.toBeNull();
        expect(close?.getAttribute('aria-label')).toBe('Close');
        close?.click();
        expect(onClose).toHaveBeenCalledTimes(1);
    });

    it('RenderProvenance_WithoutCallbacks_RendersNoCloseButton', () => {
        const container = document.createElement('aside');
        renderProvenance(container, manifest, 'bg', null);
        expect(container.querySelector('.provenance-close')).toBeNull();
        expect(container.querySelector('.provenance-header h2')?.textContent).toBe('Произход');
    });
});
