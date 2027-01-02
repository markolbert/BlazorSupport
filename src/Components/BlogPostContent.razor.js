const instances = new WeakMap();

function ensurePopupStyles() {
    if (document.getElementById('j4j-glossary-popup-styles')) {
        return;
    }

    const style = document.createElement('style');
    style.id = 'j4j-glossary-popup-styles';
    style.textContent = `
        .glossary-popup {
            position: absolute;
            z-index: 1080;
            max-width: 340px;
            min-width: 220px;
            background-color: var(--j4j-glossary-bg, var(--bs-body-bg, #fff));
            color: var(--j4j-glossary-fg, var(--bs-body-color, #212529));
            border: 1px solid var(--j4j-glossary-border, var(--bs-border-color, #dee2e6));
            border-radius: 0.5rem;
            box-shadow: 0 0.5rem 1rem rgba(0, 0, 0, 0.15);
            padding: 0.75rem;
            font-size: 0.9rem;
            line-height: 1.4;
        }
        .glossary-popup-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            gap: 0.75rem;
            margin-bottom: 0.35rem;
        }
        .glossary-popup-close {
            border: 0;
            background: transparent;
            color: inherit;
            font-size: 1.25rem;
            line-height: 1;
            padding: 0;
            cursor: pointer;
            opacity: 0.7;
        }
        .glossary-popup-close:hover {
            opacity: 1;
        }
        .glossary-popup-body p:last-child {
            margin-bottom: 0;
        }
    `;
    document.head.appendChild(style);
}

export function attachGlossaryPopups(container) {
    if (!container) {
        return;
    }

    ensurePopupStyles();
    detachGlossaryPopups(container);

    let activePopup = null;
    let activeTrigger = null;

    const getGlossaryMap = () => {
        const scriptEl = container.querySelector('script.glossary-data');
        if (!scriptEl) {
            return {};
        }

        try {
            return JSON.parse(scriptEl.textContent || '{}');
        } catch {
            return {};
        }
    };

    const closePopup = () => {
        if (activePopup) {
            activePopup.remove();
            activePopup = null;
        }
        if (activeTrigger) {
            activeTrigger.removeAttribute('aria-expanded');
            activeTrigger = null;
        }
    };

    const openPopup = (trigger) => {
        const id = trigger.getAttribute('data-glossary-id');
        if (!id) {
            return;
        }

        if (activeTrigger === trigger) {
            closePopup();
            return;
        }

        const map = getGlossaryMap();
        const item = map[id];
        if (!item) {
            return;
        }

        closePopup();

        const popup = document.createElement('div');
        popup.className = 'glossary-popup';
        popup.setAttribute('role', 'dialog');
        popup.setAttribute('aria-label', item.phrase || 'Definition');

        const header = document.createElement('div');
        header.className = 'glossary-popup-header';

        const title = document.createElement('strong');
        title.textContent = item.phrase || '';

        const closeBtn = document.createElement('button');
        closeBtn.type = 'button';
        closeBtn.className = 'glossary-popup-close';
        closeBtn.setAttribute('aria-label', 'Close');
        closeBtn.textContent = '×';
        closeBtn.addEventListener('click', closePopup);

        header.appendChild(title);
        header.appendChild(closeBtn);

        const body = document.createElement('div');
        body.className = 'glossary-popup-body';
        // Already sanitized on the server via BlogHtmlSanitizer.Sanitize
        body.innerHTML = item.descriptionHtml || '';

        popup.appendChild(header);
        popup.appendChild(body);
        document.body.appendChild(popup);

        // Position near the clicked term and keep inside viewport
        const rect = trigger.getBoundingClientRect();
        const popupRect = popup.getBoundingClientRect();
        const top = Math.min(
            window.scrollY + rect.bottom + 8,
            window.scrollY + window.innerHeight - popupRect.height - 12);
        const left = Math.max(
            12,
            Math.min(
                window.scrollX + rect.left,
                window.scrollX + window.innerWidth - popupRect.width - 12));

        popup.style.top = `${Math.max(window.scrollY + 12, top)}px`;
        popup.style.left = `${left}px`;

        activePopup = popup;
        activeTrigger = trigger;
        trigger.setAttribute('aria-expanded', 'true');
    };

    const onClick = (event) => {
        const trigger = event.target?.closest?.('.blog-glossary-term[data-glossary-id]');
        if (trigger && container.contains(trigger)) {
            event.preventDefault();
            event.stopPropagation();
            openPopup(trigger);
            return;
        }

        if (activePopup && !activePopup.contains(event.target)) {
            closePopup();
        }
    };

    const onKeyDown = (event) => {
        if (event.key === 'Escape') {
            closePopup();
            return;
        }

        if (event.key === 'Enter' || event.key === ' ') {
            const trigger = event.target?.closest?.('.blog-glossary-term[data-glossary-id]');
            if (trigger && container.contains(trigger)) {
                event.preventDefault();
                openPopup(trigger);
            }
        }
    };

    container.addEventListener('click', onClick);
    container.addEventListener('keydown', onKeyDown);
    document.addEventListener('click', onClick);
    document.addEventListener('keydown', onKeyDown);

    instances.set(container, { onClick, onKeyDown, closePopup });
}

export function detachGlossaryPopups(container) {
    const state = instances.get(container);
    if (!state) {
        return;
    }

    state.closePopup();
    container.removeEventListener('click', state.onClick);
    container.removeEventListener('keydown', state.onKeyDown);
    document.removeEventListener('click', state.onClick);
    document.removeEventListener('keydown', state.onKeyDown);
    instances.delete(container);
}

const mapInstances = new WeakMap();
const LEAFLET_CSS_URL = 'https://unpkg.com/leaflet@1.9.4/dist/leaflet.css';
const LEAFLET_JS_URL = 'https://unpkg.com/leaflet@1.9.4/dist/leaflet.js';
let viewerLeafletPromise = null;

function ensureMapViewerStyles() {
    if (document.getElementById('j4j-map-viewer-styles')) {
        return;
    }

    const style = document.createElement('style');
    style.id = 'j4j-map-viewer-styles';
    style.textContent = `
        .blog-map-embed {
            margin: 1.25rem 0;
            border: 1px solid var(--bs-border-color, #dee2e6);
            border-radius: 0.375rem;
            overflow: hidden;
            background: var(--bs-tertiary-bg, #f8f9fa);
            z-index: 1;
        }
        .j4j-map-pin-icon {
            background: transparent;
            border: none;
        }
    `;
    document.head.appendChild(style);
}

function loadViewerLeaflet() {
    if (window.L && typeof window.L.map === 'function') {
        return Promise.resolve(window.L);
    }

    if (viewerLeafletPromise) {
        return viewerLeafletPromise;
    }

    viewerLeafletPromise = new Promise((resolve, reject) => {
        if (!document.querySelector('link[data-j4j-leaflet]')) {
            const link = document.createElement('link');
            link.rel = 'stylesheet';
            link.href = LEAFLET_CSS_URL;
            link.crossOrigin = '';
            link.setAttribute('data-j4j-leaflet', '1');
            document.head.appendChild(link);
        }

        const existing = document.querySelector('script[data-j4j-leaflet]');
        if (existing) {
            existing.addEventListener('load', () => resolve(window.L));
            existing.addEventListener('error', () => reject(new Error('Failed to load Leaflet script.')));
            return;
        }

        const script = document.createElement('script');
        script.src = LEAFLET_JS_URL;
        script.crossOrigin = '';
        script.setAttribute('data-j4j-leaflet', '1');
        script.addEventListener('load', () => resolve(window.L));
        script.addEventListener('error', () => {
            viewerLeafletPromise = null;
            reject(new Error('Failed to load Leaflet script.'));
        });
        document.head.appendChild(script);
    });

    return viewerLeafletPromise;
}

function createViewerPinIcon(L, color) {
    const safeColor = /^#[0-9a-fA-F]{3,8}$/.test(color || '') ? color : '#2b6cb0';
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="28" height="38" viewBox="0 0 28 38">
        <path d="M14 1C6.82 1 1 6.82 1 14c0 9.75 13 23 13 23s13-13.25 13-23C27 6.82 21.18 1 14 1z"
              fill="${safeColor}" stroke="#ffffff" stroke-width="2"/>
        <circle cx="14" cy="14" r="5" fill="#ffffff"/>
    </svg>`;

    return L.divIcon({
        className: 'j4j-map-pin-icon',
        html: svg,
        iconSize: [28, 38],
        iconAnchor: [14, 38],
        popupAnchor: [0, -34]
    });
}

function isSafeLinkUrl(url) {
    if (!url || typeof url !== 'string') {
        return false;
    }

    const trimmed = url.trim();
    if (trimmed.startsWith('/') && !trimmed.startsWith('//')) {
        return true;
    }

    try {
        const parsed = new URL(trimmed);
        return parsed.protocol === 'http:' || parsed.protocol === 'https:' || parsed.protocol === 'mailto:';
    } catch {
        return false;
    }
}

export async function attachMaps(container, options) {
    if (!container) {
        return;
    }

    detachMaps(container);

    const placeholders = container.querySelectorAll('.blog-map-embed[data-map-id]');
    if (!placeholders.length) {
        return;
    }

    if (!options || !options.enabled) {
        placeholders.forEach((el) => {
            el.style.display = 'none';
        });
        return;
    }

    ensureMapViewerStyles();
    const L = await loadViewerLeaflet();
    const prefix = (options.apiRoutePrefix || '/maps-api').replace(/\/+$/, '');
    const createdMaps = [];

    for (const el of placeholders) {
        const mapId = el.getAttribute('data-map-id');
        if (!mapId) {
            continue;
        }

        try {
            const response = await fetch(`${prefix}/${encodeURIComponent(mapId)}`);
            if (!response.ok) {
                el.style.display = 'none';
                continue;
            }

            const data = await response.json();
            el.textContent = '';
            const height = Math.max(200, Math.min(900, Number(data.heightPx) || 400));
            el.style.height = `${height}px`;

            const map = L.map(el, {
                center: [data.centerLat ?? 39.8283, data.centerLng ?? -98.5795],
                zoom: data.zoom ?? 4,
                scrollWheelZoom: true
            });

            L.tileLayer(options.tileUrl || 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
                attribution: options.tileAttribution || '&copy; OpenStreetMap contributors',
                maxZoom: 19
            }).addTo(map);

            if (Array.isArray(data.markers)) {
                for (const m of data.markers) {
                    const marker = L.marker([m.latitude, m.longitude], {
                        icon: createViewerPinIcon(L, m.iconColor),
                        title: m.title || ''
                    }).addTo(map);

                    if (m.popupHtml && m.popupHtml.trim()) {
                        // Already sanitized server-side via BlogHtmlSanitizer.Sanitize
                        marker.bindPopup(m.popupHtml);
                    } else if (m.linkUrl && isSafeLinkUrl(m.linkUrl)) {
                        marker.on('click', () => {
                            if (m.openInNewTab) {
                                window.open(m.linkUrl, '_blank', 'noopener,noreferrer');
                            } else {
                                window.location.assign(m.linkUrl);
                            }
                        });
                    } else if (m.title) {
                        const div = document.createElement('div');
                        div.textContent = m.title;
                        marker.bindPopup(div);
                    }
                }
            }

            createdMaps.push(map);
        } catch {
            el.style.display = 'none';
        }
    }

    if (createdMaps.length > 0) {
        mapInstances.set(container, createdMaps);
    }
}

export function detachMaps(container) {
    const maps = mapInstances.get(container);
    if (!maps) {
        return;
    }

    for (const map of maps) {
        try {
            map.remove();
        } catch {
            // Ignore cleanup errors
        }
    }

    mapInstances.delete(container);
}
