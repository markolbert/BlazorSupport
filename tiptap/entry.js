import { Editor, Node } from '@tiptap/core';
import StarterKit from '@tiptap/starter-kit';
import Underline from '@tiptap/extension-underline';
import Link from '@tiptap/extension-link';
import Image from '@tiptap/extension-image';
import CodeBlockLowlight from '@tiptap/extension-code-block-lowlight';
import Table from '@tiptap/extension-table';
import TableRow from '@tiptap/extension-table-row';
import TableHeader from '@tiptap/extension-table-header';
import TableCell from '@tiptap/extension-table-cell';
import { common, createLowlight } from 'lowlight';
import powershell from 'highlight.js/lib/languages/powershell';

const lowlight = createLowlight(common);
lowlight.register('powershell', powershell);

const validColumnLayouts = {
    '2': 2,
    '3': 3,
    '1-2': 2,
    '2-1': 2
};

const Column = Node.create({
    name: 'column',
    content: 'block+',
    isolating: true,
    defining: true,
    parseHTML() {
        return [{ tag: 'div.blog-column' }];
    },
    renderHTML() {
        return ['div', { class: 'blog-column' }, 0];
    }
});

const Columns = Node.create({
    name: 'columns',
    group: 'block',
    content: 'column+',
    defining: true,
    addAttributes() {
        return {
            layout: {
                default: '2',
                parseHTML: (el) => {
                    for (const layout of Object.keys(validColumnLayouts)) {
                        if (el.classList.contains(`blog-columns-${layout}`)) {
                            return layout;
                        }
                    }
                    return '2';
                }
            }
        };
    },
    parseHTML() {
        return [{ tag: 'div.blog-columns' }];
    },
    renderHTML({ HTMLAttributes }) {
        const layout = validColumnLayouts[HTMLAttributes.layout] ? HTMLAttributes.layout : '2';
        return ['div', { class: `blog-columns blog-columns-${layout}` }, 0];
    }
});

const MapEmbed = Node.create({
    name: 'mapEmbed',
    group: 'block',
    atom: true,
    selectable: true,
    draggable: true,
    addAttributes() {
        return {
            mapId: { default: '' },
            title: { default: 'Map' }
        };
    },
    parseHTML() {
        return [
            {
                tag: 'div.blog-map-embed[data-map-id]',
                getAttrs: (el) => ({
                    mapId: el.getAttribute('data-map-id') || '',
                    title: el.getAttribute('data-map-title') || el.textContent?.trim() || 'Map'
                })
            }
        ];
    },
    renderHTML({ HTMLAttributes }) {
        const mapId = String(HTMLAttributes.mapId || '');
        const title = String(HTMLAttributes.title || 'Map');
        return [
            'div',
            {
                class: 'blog-map-embed',
                'data-map-id': mapId,
                'data-map-title': title
            },
            `🗺 Map: ${title}`
        ];
    }
});

const AudioEmbed = Node.create({
    name: 'audioEmbed',
    group: 'block',
    atom: true,
    selectable: true,
    draggable: true,
    addAttributes() {
        return {
            src: { default: '' },
            title: { default: 'Audio' },
            contentType: { default: '' }
        };
    },
    parseHTML() {
        return [
            {
                tag: 'div.blog-audio-embed',
                getAttrs: (el) => {
                    const audio = el.querySelector('audio');
                    const source = audio?.querySelector('source');
                    const label = el.querySelector('.blog-embed-label');
                    return {
                        src: audio?.getAttribute('src') || source?.getAttribute('src') || '',
                        title: label?.textContent?.trim() || audio?.getAttribute('title') || 'Audio',
                        contentType: source?.getAttribute('type') || ''
                    };
                }
            }
        ];
    },
    renderHTML({ HTMLAttributes }) {
        const src = HTMLAttributes.src || '';
        const title = HTMLAttributes.title || 'Audio';
        const audioAttrs = { controls: 'controls', preload: 'metadata', src, title };
        const audioChildren = [
            ['a', { href: src, target: '_blank', rel: 'noopener noreferrer' }, `Download ${title}`]
        ];
        if (HTMLAttributes.contentType) {
            audioChildren.unshift(['source', { src, type: HTMLAttributes.contentType }]);
        }
        return [
            'div',
            { class: 'blog-audio-embed' },
            ['div', { class: 'blog-embed-label' }, title],
            ['audio', audioAttrs, ...audioChildren]
        ];
    }
});

const PdfEmbed = Node.create({
    name: 'pdfEmbed',
    group: 'block',
    atom: true,
    selectable: true,
    draggable: true,
    addAttributes() {
        return {
            src: { default: '' },
            title: { default: 'PDF Document' }
        };
    },
    parseHTML() {
        return [
            {
                tag: 'div.blog-pdf-embed',
                getAttrs: (el) => {
                    const iframe = el.querySelector('iframe');
                    const label = el.querySelector('.blog-embed-label');
                    return {
                        src: iframe?.getAttribute('src') || '',
                        title: label?.textContent?.trim() || iframe?.getAttribute('title') || 'PDF Document'
                    };
                }
            }
        ];
    },
    renderHTML({ HTMLAttributes }) {
        const src = HTMLAttributes.src || '';
        const title = HTMLAttributes.title || 'PDF Document';
        return [
            'div',
            { class: 'blog-pdf-embed' },
            [
                'div',
                { class: 'blog-embed-header' },
                ['span', { class: 'blog-embed-label' }, title],
                ['a', { href: src, target: '_blank', rel: 'noopener noreferrer', class: 'blog-doc-link' }, 'Open / Download PDF']
            ],
            ['iframe', { src, title, loading: 'lazy' }]
        ];
    }
});

const DocumentCard = Node.create({
    name: 'documentCard',
    group: 'block',
    atom: true,
    selectable: true,
    draggable: true,
    addAttributes() {
        return {
            src: { default: '' },
            title: { default: 'Document' },
            meta: { default: '' }
        };
    },
    parseHTML() {
        return [
            {
                tag: 'div.blog-doc-card',
                getAttrs: (el) => {
                    const link = el.querySelector('a.blog-doc-link');
                    const titleEl = el.querySelector('.blog-doc-title');
                    const metaEl = el.querySelector('.blog-doc-meta');
                    return {
                        src: link?.getAttribute('href') || '',
                        title: titleEl?.textContent?.trim() || 'Document',
                        meta: metaEl?.textContent?.trim() || ''
                    };
                }
            }
        ];
    },
    renderHTML({ HTMLAttributes }) {
        const src = HTMLAttributes.src || '';
        const title = HTMLAttributes.title || 'Document';
        const meta = HTMLAttributes.meta || '';
        const infoChildren = [['div', { class: 'blog-doc-title' }, title]];
        if (meta) {
            infoChildren.push(['div', { class: 'blog-doc-meta' }, meta]);
        }
        return [
            'div',
            { class: 'blog-doc-card' },
            ['div', { class: 'blog-doc-info' }, ...infoChildren],
            ['a', { href: src, target: '_blank', rel: 'noopener noreferrer', class: 'blog-doc-link' }, 'Open / Download']
        ];
    }
});

const editors = new WeakMap();

const alignToClass = {
    left: 'img-float-left',
    right: 'img-float-right',
    center: 'img-center'
};

const classToAlign = (el) => {
    if (!el) return 'none';
    if (el.classList.contains('img-float-left')) return 'left';
    if (el.classList.contains('img-float-right')) return 'right';
    if (el.classList.contains('img-center')) return 'center';
    return 'none';
};

const LinkedImage = Image.extend({
    addAttributes() {
        return {
            ...this.parent?.(),
            href: {
                default: null
            },
            width: {
                default: null,
                parseHTML: (el) => {
                    const raw = el.getAttribute('width');
                    const parsed = raw ? parseInt(raw, 10) : NaN;
                    return Number.isFinite(parsed) && parsed > 0 ? parsed : null;
                }
            },
            height: {
                default: null,
                parseHTML: (el) => {
                    const raw = el.getAttribute('height');
                    const parsed = raw ? parseInt(raw, 10) : NaN;
                    return Number.isFinite(parsed) && parsed > 0 ? parsed : null;
                }
            },
            align: {
                default: 'none',
                parseHTML: (el) => {
                    const fromEl = classToAlign(el);
                    return fromEl !== 'none' ? fromEl : classToAlign(el.parentElement);
                }
            }
        };
    },
    parseHTML() {
        return [
            {
                tag: 'a[href] > img[src]',
                priority: 60,
                getAttrs: (el) => {
                    const anchor = el.parentElement;
                    const w = parseInt(el.getAttribute('width') || '', 10);
                    const h = parseInt(el.getAttribute('height') || '', 10);
                    const alignFromImg = classToAlign(el);
                    return {
                        src: el.getAttribute('src'),
                        alt: el.getAttribute('alt') || '',
                        title: el.getAttribute('title') || null,
                        href: anchor?.getAttribute('href') || null,
                        width: Number.isFinite(w) && w > 0 ? w : null,
                        height: Number.isFinite(h) && h > 0 ? h : null,
                        align: alignFromImg !== 'none' ? alignFromImg : classToAlign(anchor)
                    };
                }
            },
            {
                tag: 'img[src]',
                priority: 50
            }
        ];
    },
    renderHTML({ HTMLAttributes }) {
        const { href, width, height, align, ...imgAttrs } = HTMLAttributes;
        const alignClass = alignToClass[align] || null;
        if (width) {
            imgAttrs.width = width;
        }
        if (height) {
            imgAttrs.height = height;
        }
        if (href) {
            const anchorAttrs = { href, target: '_blank', rel: 'noopener noreferrer' };
            if (alignClass) {
                anchorAttrs.class = alignClass;
            }
            return ['a', anchorAttrs, ['img', imgAttrs]];
        }
        if (alignClass) {
            imgAttrs.class = alignClass;
        }
        return ['img', imgAttrs];
    },
    addNodeView() {
        const directions = ['nw', 'n', 'ne', 'e', 'se', 's', 'sw', 'w'];

        return ({ node, view, getPos }) => {
            const container = document.createElement('div');
            container.className = 'tiptap-image-node';

            const wrapper = document.createElement('div');
            wrapper.className = 'tiptap-image-wrapper';

            const img = document.createElement('img');
            img.draggable = false;

            const applyAttrs = (currentNode) => {
                img.src = currentNode.attrs.src || '';
                img.alt = currentNode.attrs.alt || '';
                if (currentNode.attrs.title) {
                    img.title = currentNode.attrs.title;
                } else {
                    img.removeAttribute('title');
                }

                if (currentNode.attrs.width) {
                    img.style.width = `${currentNode.attrs.width}px`;
                } else {
                    img.style.width = '';
                }

                if (currentNode.attrs.height) {
                    img.style.height = `${currentNode.attrs.height}px`;
                } else {
                    img.style.height = '';
                }

                if (currentNode.attrs.href) {
                    wrapper.classList.add('has-link');
                    wrapper.title = `Link: ${currentNode.attrs.href}`;
                } else {
                    wrapper.classList.remove('has-link');
                    wrapper.removeAttribute('title');
                }

                container.classList.remove('img-float-left', 'img-float-right', 'img-center');
                const alignClass = alignToClass[currentNode.attrs.align];
                if (alignClass) {
                    container.classList.add(alignClass);
                }
            };

            applyAttrs(node);
            wrapper.appendChild(img);

            const minSize = 40;
            let activeNode = node;

            for (const dir of directions) {
                const handle = document.createElement('span');
                handle.className = `tiptap-resize-handle tiptap-resize-${dir}`;
                handle.dataset.dir = dir;

                handle.addEventListener('pointerdown', (downEvent) => {
                    downEvent.preventDefault();
                    downEvent.stopPropagation();

                    const startX = downEvent.clientX;
                    const startY = downEvent.clientY;
                    const rect = img.getBoundingClientRect();
                    const startWidth = rect.width;
                    const startHeight = rect.height;
                    const aspectRatio = startHeight > 0 ? startWidth / startHeight : 1;

                    let latestWidth = Math.round(startWidth);
                    let latestHeight = Math.round(startHeight);

                    const onMove = (moveEvent) => {
                        const dx = moveEvent.clientX - startX;
                        const dy = moveEvent.clientY - startY;
                        const proportional = moveEvent.shiftKey;

                        let nextWidth = startWidth;
                        let nextHeight = startHeight;

                        const hasE = dir.includes('e');
                        const hasW = dir.includes('w');
                        const hasS = dir.includes('s');
                        const hasN = dir.includes('n');

                        if (hasE) {
                            nextWidth = startWidth + dx;
                        } else if (hasW) {
                            nextWidth = startWidth - dx;
                        }

                        if (hasS) {
                            nextHeight = startHeight + dy;
                        } else if (hasN) {
                            nextHeight = startHeight - dy;
                        }

                        if (proportional) {
                            if (hasE || hasW) {
                                nextWidth = Math.max(minSize, nextWidth);
                                nextHeight = nextWidth / aspectRatio;
                            } else {
                                nextHeight = Math.max(minSize, nextHeight);
                                nextWidth = nextHeight * aspectRatio;
                            }
                        }

                        nextWidth = Math.max(minSize, nextWidth);
                        nextHeight = Math.max(minSize, nextHeight);

                        // If only a horizontal edge is dragged without Shift, keep natural height unless already explicitly set
                        if ((hasE || hasW) && !hasN && !hasS && !proportional && !activeNode.attrs.height) {
                            latestWidth = Math.round(nextWidth);
                            latestHeight = null;
                            img.style.width = `${latestWidth}px`;
                            img.style.height = 'auto';
                        } else {
                            latestWidth = Math.round(nextWidth);
                            latestHeight = Math.round(nextHeight);
                            img.style.width = `${latestWidth}px`;
                            img.style.height = `${latestHeight}px`;
                        }
                    };

                    const onUp = () => {
                        window.removeEventListener('pointermove', onMove);
                        window.removeEventListener('pointerup', onUp);

                        if (typeof getPos !== 'function') {
                            return;
                        }

                        const pos = getPos();
                        if (typeof pos !== 'number') {
                            return;
                        }

                        const tr = view.state.tr.setNodeMarkup(pos, undefined, {
                            ...activeNode.attrs,
                            width: latestWidth,
                            height: latestHeight
                        });
                        view.dispatch(tr);
                    };

                    window.addEventListener('pointermove', onMove);
                    window.addEventListener('pointerup', onUp);
                });

                wrapper.appendChild(handle);
            }

            container.appendChild(wrapper);

            return {
                dom: container,
                update: (updatedNode) => {
                    if (updatedNode.type !== activeNode.type) {
                        return false;
                    }
                    activeNode = updatedNode;
                    applyAttrs(updatedNode);
                    return true;
                },
                selectNode: () => {
                    container.classList.add('is-selected');
                },
                deselectNode: () => {
                    container.classList.remove('is-selected');
                }
            };
        };
    }
});

export function createEditor(element, options = {}) {
    if (!element) {
        return;
    }

    destroyEditor(element);

    const {
        initialHtml = '',
        mediaUploadUrl = null,
        antiforgeryFieldName = null,
        antiforgeryToken = null
    } = options;

    const uploadImageFile = async (editor, file) => {
        if (!mediaUploadUrl) {
            return;
        }

        const formData = new FormData();
        if (antiforgeryFieldName && antiforgeryToken) {
            formData.append(antiforgeryFieldName, antiforgeryToken);
        }
        formData.append('files', file);

        try {
            const response = await fetch(mediaUploadUrl, {
                method: 'POST',
                body: formData
            });

            if (!response.ok) {
                return;
            }

            const data = await response.json();
            const uploaded = data?.uploaded;
            if (Array.isArray(uploaded) && uploaded.length > 0) {
                const asset = uploaded[0];
                const prefix = mediaUploadUrl.replace(/\/$/, '');
                editor.chain().focus().setImage({
                    src: `${prefix}/${asset.id}`,
                    alt: asset.originalFileName || ''
                }).run();
            }
        } catch {
            // Swallow upload errors inside paste/drop handler
        }
    };

    const editor = new Editor({
        element,
        extensions: [
            StarterKit.configure({
                codeBlock: false
            }),
            CodeBlockLowlight.configure({
                lowlight
            }),
            Underline,
            Link.configure({
                openOnClick: false,
                autolink: true,
                HTMLAttributes: {
                    rel: 'noopener noreferrer'
                }
            }),
            LinkedImage.configure({
                allowBase64: false
            }),
            Column,
            Columns,
            Table.configure({
                resizable: true
            }),
            TableRow,
            TableHeader,
            TableCell,
            AudioEmbed,
            PdfEmbed,
            DocumentCard,
            MapEmbed
        ],
        content: initialHtml || '',
        editorProps: {
            handleDOMEvents: {
                click: (view, event) => {
                    const anchor = event.target?.closest?.('a[href]');
                    if (anchor && view.dom.contains(anchor)) {
                        event.preventDefault();
                    }
                    return false;
                },
                auxclick: (view, event) => {
                    const anchor = event.target?.closest?.('a[href]');
                    if (anchor && view.dom.contains(anchor)) {
                        event.preventDefault();
                    }
                    return false;
                }
            },
            handlePaste: (view, event) => {
                const items = event.clipboardData?.items;
                if (!items) {
                    return false;
                }

                for (const item of items) {
                    if (item.type && item.type.startsWith('image/')) {
                        const file = item.getAsFile();
                        if (file) {
                            event.preventDefault();
                            uploadImageFile(editor, file);
                            return true;
                        }
                    }
                }

                return false;
            },
            handleDrop: (view, event) => {
                const files = event.dataTransfer?.files;
                if (!files || files.length === 0) {
                    return false;
                }

                let handled = false;
                for (const file of files) {
                    if (file.type && file.type.startsWith('image/')) {
                        event.preventDefault();
                        uploadImageFile(editor, file);
                        handled = true;
                    }
                }

                return handled;
            }
        }
    });

    editors.set(element, editor);
}

export function setContent(element, html) {
    const editor = editors.get(element);
    if (!editor) {
        return;
    }

    editor.commands.setContent(html || '', false);
}

export function getHtml(element) {
    const editor = editors.get(element);
    return editor ? editor.getHTML() : '';
}

export function runCommand(element, command, arg = null) {
    const editor = editors.get(element);
    if (!editor) {
        return;
    }

    const chain = editor.chain().focus();

    switch (command) {
        case 'bold': chain.toggleBold().run(); break;
        case 'italic': chain.toggleItalic().run(); break;
        case 'underline': chain.toggleUnderline().run(); break;
        case 'strike': chain.toggleStrike().run(); break;
        case 'heading': chain.toggleHeading({ level: Number(arg) || 2 }).run(); break;
        case 'bulletList': chain.toggleBulletList().run(); break;
        case 'orderedList': chain.toggleOrderedList().run(); break;
        case 'blockquote': chain.toggleBlockquote().run(); break;
        case 'codeBlock': chain.toggleCodeBlock().run(); break;
        case 'setCodeBlockLanguage': {
            const language = (arg || '').trim() || null;
            if (editor.isActive('codeBlock')) {
                chain.updateAttributes('codeBlock', { language }).run();
            } else {
                chain.setCodeBlock({ language }).run();
            }
            break;
        }
        case 'setImageAlign': {
            const align = alignToClass[arg] ? arg : 'none';
            if (editor.isActive('image')) {
                chain.updateAttributes('image', { align }).run();
            }
            break;
        }
        case 'setColumns': {
            if (arg === 'remove') {
                const { $from } = editor.state.selection;
                for (let depth = $from.depth; depth > 0; depth--) {
                    const node = $from.node(depth);
                    if (node.type.name === 'columns') {
                        const start = $from.before(depth);
                        const end = $from.after(depth);
                        const blocks = [];
                        node.forEach((col) => {
                            col.forEach((block) => {
                                blocks.push(block);
                            });
                        });
                        const tr = editor.state.tr.replaceWith(start, end, blocks.length > 0 ? blocks : editor.schema.nodes.paragraph.create());
                        editor.view.dispatch(tr);
                        break;
                    }
                }
                break;
            }

            const layout = validColumnLayouts[arg] ? String(arg) : null;
            if (!layout) {
                break;
            }

            const count = validColumnLayouts[layout];
            const columnsContent = Array.from({ length: count }, () => ({
                type: 'column',
                content: [{ type: 'paragraph' }]
            }));

            chain.insertContent([
                {
                    type: 'columns',
                    attrs: { layout },
                    content: columnsContent
                },
                {
                    type: 'paragraph'
                }
            ]).run();
            break;
        }
        case 'insertAudio': {
            if (arg && arg.src) {
                chain.insertContent([
                    {
                        type: 'audioEmbed',
                        attrs: {
                            src: String(arg.src),
                            title: String(arg.title || 'Audio'),
                            contentType: String(arg.contentType || '')
                        }
                    },
                    { type: 'paragraph' }
                ]).run();
            }
            break;
        }
        case 'insertPdf': {
            if (arg && arg.src) {
                chain.insertContent([
                    {
                        type: 'pdfEmbed',
                        attrs: {
                            src: String(arg.src),
                            title: String(arg.title || 'PDF Document')
                        }
                    },
                    { type: 'paragraph' }
                ]).run();
            }
            break;
        }
        case 'insertMap': {
            if (arg && arg.mapId) {
                chain.insertContent([
                    {
                        type: 'mapEmbed',
                        attrs: {
                            mapId: String(arg.mapId),
                            title: String(arg.title || 'Map')
                        }
                    },
                    { type: 'paragraph' }
                ]).run();
            }
            break;
        }
        case 'insertDocument': {
            if (arg && arg.src) {
                chain.insertContent([
                    {
                        type: 'documentCard',
                        attrs: {
                            src: String(arg.src),
                            title: String(arg.title || 'Document'),
                            meta: String(arg.meta || '')
                        }
                    },
                    { type: 'paragraph' }
                ]).run();
            }
            break;
        }
        case 'insertTextPreview': {
            if (arg && arg.src) {
                chain.insertContent([
                    {
                        type: 'documentCard',
                        attrs: {
                            src: String(arg.src),
                            title: String(arg.title || 'Text Document'),
                            meta: String(arg.meta || '')
                        }
                    },
                    {
                        type: 'codeBlock',
                        attrs: { language: arg.language || null },
                        content: arg.text ? [{ type: 'text', text: String(arg.text) }] : []
                    },
                    { type: 'paragraph' }
                ]).run();
            }
            break;
        }
        case 'table': {
            switch (arg) {
                case 'insert':
                    chain.insertTable({ rows: 3, cols: 3, withHeaderRow: true }).run();
                    break;
                case 'addColumnBefore': chain.addColumnBefore().run(); break;
                case 'addColumnAfter': chain.addColumnAfter().run(); break;
                case 'deleteColumn': chain.deleteColumn().run(); break;
                case 'addRowBefore': chain.addRowBefore().run(); break;
                case 'addRowAfter': chain.addRowAfter().run(); break;
                case 'deleteRow': chain.deleteRow().run(); break;
                case 'toggleHeaderRow': chain.toggleHeaderRow().run(); break;
                case 'mergeCells': chain.mergeCells().run(); break;
                case 'splitCell': chain.splitCell().run(); break;
                case 'deleteTable': chain.deleteTable().run(); break;
            }
            break;
        }
        case 'horizontalRule': chain.setHorizontalRule().run(); break;
        case 'undo': chain.undo().run(); break;
        case 'redo': chain.redo().run(); break;
        case 'insertLinkWithText': {
            if (arg && arg.href) {
                const href = String(arg.href).trim();
                const text = String(arg.text || href);
                chain.insertContent([
                    {
                        type: 'text',
                        text,
                        marks: [
                            {
                                type: 'link',
                                attrs: {
                                    href,
                                    target: '_blank',
                                    rel: 'noopener noreferrer'
                                }
                            }
                        ]
                    },
                    {
                        type: 'text',
                        text: ' '
                    }
                ]).run();
            }
            break;
        }
        case 'link': {
            const url = (arg || '').trim();
            if (editor.isActive('image')) {
                chain.updateAttributes('image', { href: url || null }).run();
            } else if (!url) {
                chain.extendMarkRange('link').unsetLink().run();
            } else {
                chain.extendMarkRange('link').setLink({ href: url, target: '_blank' }).run();
            }
            break;
        }
        case 'image': {
            if (arg && typeof arg === 'object' && arg.src) {
                const src = String(arg.src).trim();
                if (src) {
                    const attrs = { src, alt: arg.alt || '' };
                    const href = arg.href ? String(arg.href).trim() : '';
                    if (href) {
                        attrs.href = href;
                    }
                    chain.setImage(attrs).run();
                }
            } else {
                const src = (arg || '').trim();
                if (src) {
                    chain.setImage({ src }).run();
                }
            }
            break;
        }
    }
}

export async function loadEntryViaHttp(element, url) {
    const response = await fetch(url, {
        method: 'GET',
        headers: { 'Accept': 'application/json' }
    });

    if (!response.ok) {
        const text = await response.text();
        return {
            ok: false,
            status: response.status,
            error: text || `Failed to load blog entry (${response.status}).`
        };
    }

    const entry = await response.json();
    setContent(element, entry.content || '');

    // Return only lightweight metadata over SignalR
    return {
        ok: true,
        status: response.status,
        id: entry.id,
        authorId: entry.authorId,
        createdUtc: entry.createdUtc,
        lastEditedUtc: entry.lastEditedUtc,
        category: entry.category,
        title: entry.title,
        tags: entry.tags,
        imageId: entry.imageId ?? null,
        imageWidth: entry.imageWidth ?? null,
        imageHeight: entry.imageHeight ?? null
    };
}

export async function saveEntryViaHttp(element, url, method, metadata, antiforgeryHeaderName, antiforgeryToken) {
    const content = getHtml(element);
    const headers = {
        'Content-Type': 'application/json',
        'Accept': 'application/json'
    };

    if (antiforgeryHeaderName && antiforgeryToken) {
        headers[antiforgeryHeaderName] = antiforgeryToken;
    }

    const response = await fetch(url, {
        method,
        headers,
        body: JSON.stringify({
            category: metadata?.category ?? null,
            title: metadata?.title ?? null,
            tags: metadata?.tags ?? null,
            content,
            imageId: metadata?.imageId ?? null,
            imageWidth: metadata?.imageWidth ?? null,
            imageHeight: metadata?.imageHeight ?? null
        })
    });

    if (!response.ok) {
        let errorMessage = `Failed to save blog entry (${response.status}).`;
        try {
            const data = await response.json();
            if (data?.error) {
                errorMessage = data.error;
            }
        } catch {
            const text = await response.text();
            if (text) {
                errorMessage = text;
            }
        }

        return { ok: false, status: response.status, error: errorMessage };
    }

    const entry = await response.json();

    // Return only lightweight metadata over SignalR
    return {
        ok: true,
        status: response.status,
        id: entry.id,
        authorId: entry.authorId,
        createdUtc: entry.createdUtc,
        lastEditedUtc: entry.lastEditedUtc,
        category: entry.category,
        title: entry.title,
        tags: entry.tags,
        imageId: entry.imageId ?? null,
        imageWidth: entry.imageWidth ?? null,
        imageHeight: entry.imageHeight ?? null
    };
}

export async function fetchAndInsertTextPreview(element, src, title, meta, language) {
    const editor = editors.get(element);
    if (!editor || !src) {
        return { ok: false, error: 'Editor is not initialized.' };
    }

    const response = await fetch(src, { method: 'GET' });
    if (!response.ok) {
        return { ok: false, error: `Failed to fetch text file (${response.status}).` };
    }

    let text = await response.text();
    const maxChars = 65536;
    if (text.length > maxChars) {
        text = text.slice(0, maxChars) + '\n… [truncated]';
    }

    runCommand(element, 'insertTextPreview', { src, title, meta, language, text });
    return { ok: true };
}

export function destroyEditor(element) {
    const editor = editors.get(element);
    if (editor) {
        editor.destroy();
        editors.delete(element);
    }
}

const croppers = new WeakMap();

export function getSelectedImageInfo(element, mediaPrefix = '/media') {
    const editor = editors.get(element);
    if (!editor || !editor.isActive('image')) {
        return null;
    }

    const attrs = editor.getAttributes('image');
    const src = attrs?.src || '';
    const prefix = (mediaPrefix || '/media').replace(/\/$/, '');
    const escapedPrefix = prefix.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
    const match = src.match(new RegExp(`^${escapedPrefix}/(\\d+)(?:[?#].*)?$`));

    return {
        src,
        mediaId: match ? parseInt(match[1], 10) : null,
        alt: attrs?.alt || '',
        href: attrs?.href || null
    };
}

export function initCropper(containerElement, imageUrl) {
    if (!containerElement) {
        return;
    }

    destroyCropper(containerElement);
    containerElement.innerHTML = '';

    const stage = document.createElement('div');
    stage.className = 'tiptap-crop-stage';

    const img = document.createElement('img');
    img.src = imageUrl;
    img.draggable = false;
    img.className = 'tiptap-crop-image';

    const box = document.createElement('div');
    box.className = 'tiptap-crop-box';

    const state = {
        img,
        box,
        // Normalized rectangle [0..1] relative to displayed image size
        x: 0.1,
        y: 0.1,
        w: 0.8,
        h: 0.8
    };

    const renderBox = () => {
        const iw = img.clientWidth;
        const ih = img.clientHeight;
        if (iw <= 0 || ih <= 0) {
            return;
        }
        box.style.left = `${state.x * iw}px`;
        box.style.top = `${state.y * ih}px`;
        box.style.width = `${state.w * iw}px`;
        box.style.height = `${state.h * ih}px`;
    };

    const attachDrag = (target, mode) => {
        target.addEventListener('pointerdown', (downEvent) => {
            downEvent.preventDefault();
            downEvent.stopPropagation();

            const iw = img.clientWidth;
            const ih = img.clientHeight;
            if (iw <= 0 || ih <= 0) {
                return;
            }

            const startX = downEvent.clientX;
            const startY = downEvent.clientY;
            const sx = state.x;
            const sy = state.y;
            const sw = state.w;
            const sh = state.h;
            const minW = Math.min(0.9, 24 / iw);
            const minH = Math.min(0.9, 24 / ih);

            const onMove = (moveEvent) => {
                const dx = (moveEvent.clientX - startX) / iw;
                const dy = (moveEvent.clientY - startY) / ih;

                if (mode === 'move') {
                    state.x = Math.max(0, Math.min(1 - sw, sx + dx));
                    state.y = Math.max(0, Math.min(1 - sh, sy + dy));
                } else {
                    let nx = sx;
                    let ny = sy;
                    let nw = sw;
                    let nh = sh;

                    if (mode.includes('e')) {
                        nw = Math.max(minW, Math.min(1 - sx, sw + dx));
                    }
                    if (mode.includes('w')) {
                        const clamped = Math.max(-sx, Math.min(sw - minW, dx));
                        nx = sx + clamped;
                        nw = sw - clamped;
                    }
                    if (mode.includes('s')) {
                        nh = Math.max(minH, Math.min(1 - sy, sh + dy));
                    }
                    if (mode.includes('n')) {
                        const clamped = Math.max(-sy, Math.min(sh - minH, dy));
                        ny = sy + clamped;
                        nh = sh - clamped;
                    }

                    state.x = nx;
                    state.y = ny;
                    state.w = nw;
                    state.h = nh;
                }

                renderBox();
            };

            const onUp = () => {
                window.removeEventListener('pointermove', onMove);
                window.removeEventListener('pointerup', onUp);
            };

            window.addEventListener('pointermove', onMove);
            window.addEventListener('pointerup', onUp);
        });
    };

    attachDrag(box, 'move');

    for (const dir of ['nw', 'ne', 'se', 'sw']) {
        const handle = document.createElement('span');
        handle.className = `tiptap-crop-handle tiptap-resize-${dir}`;
        attachDrag(handle, dir);
        box.appendChild(handle);
    }

    img.addEventListener('load', renderBox);
    if (img.complete) {
        requestAnimationFrame(renderBox);
    }

    stage.appendChild(img);
    stage.appendChild(box);
    containerElement.appendChild(stage);

    croppers.set(containerElement, state);
}

export async function applyCrop(
    editorElement,
    containerElement,
    cropEndpointUrl,
    mediaPrefix,
    antiforgeryHeaderName,
    antiforgeryToken) {
    const state = croppers.get(containerElement);
    const editor = editors.get(editorElement);
    if (!state || !editor) {
        return { ok: false, error: 'Cropper or editor is not initialized.' };
    }

    const natW = state.img.naturalWidth;
    const natH = state.img.naturalHeight;
    if (natW <= 0 || natH <= 0) {
        return { ok: false, error: 'Image dimensions are not available yet.' };
    }

    const x = Math.round(state.x * natW);
    const y = Math.round(state.y * natH);
    const width = Math.max(1, Math.round(state.w * natW));
    const height = Math.max(1, Math.round(state.h * natH));

    const headers = {
        'Content-Type': 'application/json',
        'Accept': 'application/json'
    };
    if (antiforgeryHeaderName && antiforgeryToken) {
        headers[antiforgeryHeaderName] = antiforgeryToken;
    }

    const response = await fetch(cropEndpointUrl, {
        method: 'POST',
        headers,
        body: JSON.stringify({ x, y, width, height })
    });

    if (!response.ok) {
        let errorMessage = `Crop failed (${response.status}).`;
        try {
            const data = await response.json();
            if (data?.error) {
                errorMessage = data.error;
            }
        } catch {
            // Keep default error
        }
        return { ok: false, error: errorMessage };
    }

    const asset = await response.json();
    const prefix = (mediaPrefix || '/media').replace(/\/$/, '');
    const newSrc = `${prefix}/${asset.id}`;

    editor.chain().focus().updateAttributes('image', {
        src: newSrc,
        width: null,
        height: null
    }).run();

    return { ok: true, id: asset.id, src: newSrc };
}

export async function cropFeaturedImage(
    containerElement,
    cropEndpointUrl,
    antiforgeryHeaderName,
    antiforgeryToken) {
    const state = croppers.get(containerElement);
    if (!state) {
        return { ok: false, error: 'Cropper is not initialized.' };
    }

    const natW = state.img.naturalWidth;
    const natH = state.img.naturalHeight;
    if (natW <= 0 || natH <= 0) {
        return { ok: false, error: 'Image dimensions are not available yet.' };
    }

    const x = Math.round(state.x * natW);
    const y = Math.round(state.y * natH);
    const width = Math.max(1, Math.round(state.w * natW));
    const height = Math.max(1, Math.round(state.h * natH));

    const headers = {
        'Content-Type': 'application/json',
        'Accept': 'application/json'
    };
    if (antiforgeryHeaderName && antiforgeryToken) {
        headers[antiforgeryHeaderName] = antiforgeryToken;
    }

    const response = await fetch(cropEndpointUrl, {
        method: 'POST',
        headers,
        body: JSON.stringify({ x, y, width, height })
    });

    if (!response.ok) {
        let errorMessage = `Crop failed (${response.status}).`;
        try {
            const data = await response.json();
            if (data?.error) {
                errorMessage = data.error;
            }
        } catch {
            // Keep default error
        }
        return { ok: false, error: errorMessage };
    }

    const asset = await response.json();
    return {
        ok: true,
        id: asset.id,
        width: asset.width ?? null,
        height: asset.height ?? null
    };
}

export function destroyCropper(containerElement) {
    if (containerElement) {
        croppers.delete(containerElement);
        containerElement.innerHTML = '';
    }
}

