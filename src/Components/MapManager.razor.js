const LEAFLET_CSS_URL = 'https://unpkg.com/leaflet@1.9.4/dist/leaflet.css';
const LEAFLET_JS_URL = 'https://unpkg.com/leaflet@1.9.4/dist/leaflet.js';

let leafletLoadPromise = null;
const editorInstances = new WeakMap();

export function loadLeaflet() {
    if (window.L && typeof window.L.map === 'function') {
        return Promise.resolve(window.L);
    }

    if (leafletLoadPromise) {
        return leafletLoadPromise;
    }

    leafletLoadPromise = new Promise((resolve, reject) => {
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
            leafletLoadPromise = null;
            reject(new Error('Failed to load Leaflet script.'));
        });
        document.head.appendChild(script);
    });

    return leafletLoadPromise;
}

function createPinIcon(L, color) {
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

export async function initEditorMap(container, options, dotNetRef) {
    if (!container) {
        return;
    }

    destroyEditorMap(container);

    const L = await loadLeaflet();
    const map = L.map(container, {
        center: [options.centerLat ?? 39.8283, options.centerLng ?? -98.5795],
        zoom: options.zoom ?? 4,
        scrollWheelZoom: true
    });

    L.tileLayer(options.tileUrl || 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        attribution: options.tileAttribution || '&copy; OpenStreetMap contributors',
        maxZoom: 19
    }).addTo(map);

    const markerLayer = L.layerGroup().addTo(map);

    map.on('click', (e) => {
        if (dotNetRef) {
            dotNetRef.invokeMethodAsync('OnMapClicked', e.latlng.lat, e.latlng.lng);
        }
    });

    map.on('moveend zoomend', () => {
        if (dotNetRef) {
            const center = map.getCenter();
            dotNetRef.invokeMethodAsync('OnViewChanged', center.lat, center.lng, map.getZoom());
        }
    });

    editorInstances.set(container, { L, map, markerLayer, dotNetRef });
    setTimeout(() => map.invalidateSize(), 50);
}

export function setEditorView(container, lat, lng, zoom) {
    const state = editorInstances.get(container);
    if (!state) {
        return;
    }

    state.map.setView([lat, lng], zoom ?? state.map.getZoom(), { animate: true });
}

export function syncEditorMarkers(container, markers) {
    const state = editorInstances.get(container);
    if (!state) {
        return;
    }

    const { L, markerLayer, dotNetRef } = state;
    markerLayer.clearLayers();

    if (!Array.isArray(markers)) {
        return;
    }

    markers.forEach((m, index) => {
        const marker = L.marker([m.latitude, m.longitude], {
            icon: createPinIcon(L, m.iconColor),
            draggable: true,
            title: m.title || `Marker ${index + 1}`
        });

        marker.on('click', (e) => {
            L.DomEvent.stopPropagation(e);
            if (dotNetRef) {
                dotNetRef.invokeMethodAsync('OnMarkerSelected', index);
            }
        });

        marker.on('dragend', () => {
            const pos = marker.getLatLng();
            if (dotNetRef) {
                dotNetRef.invokeMethodAsync('OnMarkerMoved', index, pos.lat, pos.lng);
            }
        });

        markerLayer.addLayer(marker);
    });
}

export function destroyEditorMap(container) {
    const state = editorInstances.get(container);
    if (!state) {
        return;
    }

    state.map.remove();
    editorInstances.delete(container);
}

