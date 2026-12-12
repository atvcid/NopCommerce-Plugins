/*!
 * Fermatigo: sdílecí lišta na stránce produktu (Facebook, X, e-mail, kopírovat odkaz, QR kód, vlastní ID).
 * Stejné chování jako lišta v pluginu CarouselOne 0.11.2. Vlastní ID se přidá k odkazu jako ?sponsor=<ID>.
 * QR kód kreslí fermatigo-qr-480.js přímo v prohlížeči, odkaz se nikam neposílá.
 * (c) Tom Tomčo
 */
(function () {
    'use strict';
    var T = window.fwT || function (s) { return s; };
    var OWN_ID_KEY = 'fw_share_own_id';
    var PARAM = 'sponsor';
    var SVG = {
        fb: '<svg viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="M13.5 21v-8h2.7l.4-3.1h-3.1V7.8c0-.9.3-1.5 1.6-1.5h1.6V3.5c-.3 0-1.3-.1-2.5-.1-2.4 0-4.1 1.5-4.1 4.2v2.3H7.4V13h2.7v8h3.4z"/></svg>',
        x: '<svg viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="M17.53 3H20.3l-6.05 6.93L21.37 21h-5.55l-4.35-5.7L6.4 21H3.64l6.47-7.41L3 3h5.68l3.94 5.22L17.53 3zm-.97 16.17h1.54L7.52 4.76H5.87L16.56 19.17z"/></svg>',
        mail: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="3" y="5" width="18" height="14" rx="2"/><polyline points="3 7 12 13 21 7"/></svg>',
        copy: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" class="co-share-copy-icon"><path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71"/><path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"/></svg>',
        check: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12"/></svg>',
        qr: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="3" y="3" width="7" height="7" rx="1"/><rect x="14" y="3" width="7" height="7" rx="1"/><rect x="3" y="14" width="7" height="7" rx="1"/><path d="M14 14h3v3h-3zM20 14v.01M14 20h.01M17 20h3v-3"/></svg>',
        close: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6L6 18"/></svg>',
        down: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M12 4v11M7 10l5 5 5-5M5 20h14"/></svg>'
    };

    function cleanId(v) { return String(v || '').replace(/[^A-Za-z0-9_-]/g, '').slice(0, 40); }
    function getOwnId() { try { return cleanId(localStorage.getItem(OWN_ID_KEY)); } catch (_) { return ''; } }
    function esc(s) { return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }

    function baseUrl() {
        var c = document.querySelector('link[rel="canonical"]');
        var u;
        try { u = new URL((c && c.href) || window.location.href, window.location.href); } catch (_) { return window.location.href; }
        ['sponsor', 'sponsorid', 'ref', 'fbclid'].forEach(function (p) { u.searchParams.delete(p); });
        u.hash = '';
        return u.toString();
    }

    /* K odkazu se přidává jen vlastní ID. ID sponzora, se kterým návštěvník přišel, se dál nepředává. */
    function apply(box) {
        var ownId = getOwnId();
        var id = ownId;
        var url = box.getAttribute('data-share-base') || '';
        if (id) {
            try { var u = new URL(url); u.searchParams.set(PARAM, id); url = u.toString(); } catch (_) {}
        }
        var idBtn = box.querySelector('.co-share-id');
        idBtn.classList.toggle('co-share-id-set', !!ownId);
        var hint = T('Fermatigo.Theme.DistributorIDAddedSharedLink');
        idBtn.title = ownId ? hint + ': ' + ownId : hint;
        idBtn.setAttribute('aria-label', idBtn.title);
        box.setAttribute('data-share-url', url);
        var title = box.getAttribute('data-share-title') || document.title || '';
        var enc = encodeURIComponent(url);
        box.querySelector('.co-share-fb').href = 'https://www.facebook.com/sharer/sharer.php?u=' + enc;
        box.querySelector('.co-share-x').href = 'https://twitter.com/intent/tweet?url=' + enc + '&text=' + encodeURIComponent(title);
        box.querySelector('.co-share-email').href = 'mailto:?subject=' + encodeURIComponent(title) + '&body=' + enc;
    }

    function toast(anchor, label) {
        var old = document.querySelector('.co-copy-toast');
        if (old) old.remove();
        var t = document.createElement('div');
        t.className = 'co-copy-toast';
        t.setAttribute('role', 'status');
        t.setAttribute('aria-live', 'polite');
        t.innerHTML = SVG.check;
        var s = document.createElement('span');
        s.textContent = label;
        t.appendChild(s);
        document.body.appendChild(t);
        var r = anchor.getBoundingClientRect(), tr = t.getBoundingClientRect();
        var left = Math.max(8, Math.min(r.left + r.width / 2 - tr.width / 2, window.innerWidth - tr.width - 8));
        var top = r.top - tr.height - 10;
        if (top < 8) top = r.bottom + 10;
        t.style.left = left + 'px';
        t.style.top = top + 'px';
        requestAnimationFrame(function () { t.classList.add('co-copy-toast-visible'); });
        setTimeout(function () { t.classList.remove('co-copy-toast-visible'); setTimeout(function () { t.remove(); }, 260); }, 1800);
    }

    function copy(box, btn) {
        var url = box.getAttribute('data-share-url') || window.location.href;
        var done = function () {
            btn.classList.add('co-share-copied');
            toast(btn, T('Fermatigo.Theme.LinkCopiedClipboard'));
            setTimeout(function () { btn.classList.remove('co-share-copied'); }, 1800);
        };
        var fallback = function () {
            var ta = document.createElement('textarea');
            ta.value = url;
            ta.setAttribute('readonly', '');
            ta.style.cssText = 'position:fixed;left:-9999px;top:0;opacity:0';
            document.body.appendChild(ta);
            ta.select();
            try { if (document.execCommand('copy')) done(); } catch (_) {}
            ta.remove();
        };
        if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(url).then(done, fallback);
        else fallback();
    }

    function openQr(box, logoUrl) {
        if (!(box.getAttribute('data-share-url') || '') || !window.CarouselOneQR) return;
        var title = box.getAttribute('data-share-title') || document.title || '';
        var prev = document.activeElement;
        var wrap = document.createElement('div');
        wrap.className = 'co-qr-modal';
        wrap.setAttribute('role', 'dialog');
        wrap.setAttribute('aria-modal', 'true');
        wrap.setAttribute('aria-label', T('Fermatigo.Theme.QRCodeLink'));
        wrap.innerHTML = '<div class="co-qr-card">'
            + '<button type="button" class="co-qr-close" aria-label="' + esc(T('Fermatigo.Theme.Close')) + '" title="' + esc(T('Fermatigo.Theme.Close')) + '">' + SVG.close + '</button>'
            + '<div class="co-qr-title"></div>'
            + '<div class="co-qr-noid" hidden>'
            + '<span class="co-qr-noid-row"><input type="text" inputmode="numeric" autocomplete="off" spellcheck="false" maxlength="40" placeholder="' + esc(T('Fermatigo.Theme.EnterDistributorID')) + '" aria-label="' + esc(T('Fermatigo.Theme.EnterDistributorID')) + '">'
            + '<button type="button" class="co-qr-noid-ok" aria-label="' + esc(T('Fermatigo.Theme.ConfirmID')) + '" title="' + esc(T('Fermatigo.Theme.ConfirmID')) + '">' + SVG.check + '</button></span>'
            + '<p class="co-qr-noid-text">' + esc(T('Fermatigo.Theme.OnceFilledIDAddedLink')) + '</p></div>'
            + '<canvas class="co-qr-canvas"></canvas>'
            + '<div class="co-qr-url"></div>'
            + '<p class="co-qr-note"></p>'
            + '<a class="co-qr-download" href="#">' + SVG.down + '<span>' + esc(T('Fermatigo.Theme.DownloadQRCode')) + '</span></a>'
            + '</div>';
        wrap.querySelector('.co-qr-title').textContent = title;
        var closeBtn = wrap.querySelector('.co-qr-close');
        var noid = wrap.querySelector('.co-qr-noid');
        var input = noid.querySelector('input');
        var canvas = wrap.querySelector('.co-qr-canvas');
        var dl = wrap.querySelector('.co-qr-download');
        var slug = (title || 'qr').toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 40) || 'qr';
        var logoImg = null;
        var render = function () {
            var url = box.getAttribute('data-share-url') || '';
            var ownId = getOwnId();
            window.CarouselOneQR.toCanvas(url, canvas, { size: 640, margin: 4, dark: '#001B54', logo: logoImg });
            try { dl.href = canvas.toDataURL('image/png'); } catch (_) { dl.removeAttribute('href'); }
            dl.setAttribute('download', 'qr-' + slug + (ownId ? '-' + ownId : '') + '.png');
            wrap.querySelector('.co-qr-url').textContent = url;
            wrap.querySelector('.co-qr-note').textContent = ownId ? T('Fermatigo.Theme.ScanPhoneDownloadPassLink') : '';
            noid.hidden = !!ownId;
        };
        try { render(); } catch (err) { return; }
        if (logoUrl) {
            var img = new Image();
            img.onload = function () { logoImg = img; try { render(); } catch (_) {} };
            img.src = logoUrl;
        }
        var confirmId = function () {
            var id = cleanId(input.value);
            if (!id) { input.focus(); return; }
            try { localStorage.setItem(OWN_ID_KEY, id); } catch (_) {}
            apply(box);
            try { render(); } catch (_) {}
            closeBtn.focus();
        };
        input.addEventListener('input', function () { var id = cleanId(input.value); if (id !== input.value) input.value = id; });
        input.addEventListener('keydown', function (e) { if (e.key === 'Enter') { e.preventDefault(); confirmId(); } });
        noid.querySelector('.co-qr-noid-ok').addEventListener('click', confirmId);
        var close = function () {
            document.removeEventListener('keydown', onKey);
            wrap.remove();
            document.documentElement.classList.remove('co-qr-open');
            if (prev && prev.focus) prev.focus();
        };
        var onKey = function (e) { if (e.key === 'Escape') close(); };
        closeBtn.addEventListener('click', close);
        wrap.addEventListener('click', function (e) { if (e.target === wrap) close(); });
        document.addEventListener('keydown', onKey);
        document.body.appendChild(wrap);
        document.documentElement.classList.add('co-qr-open');
        if (getOwnId()) closeBtn.focus(); else input.focus();
    }

    function init() {
        var overview = document.querySelector('.product-details-page .overview');
        if (!overview || document.querySelector('.fw-sdilet')) return;
        var h1 = overview.querySelector('.product-name h1');
        /* Skripty jdou v balíčku, cestu k šabloně proto doplňuje build (tools/build-4.80.py). */
        var logoUrl = '/Themes/FW-pre-production-1-0-132/Content/images/qr-logo.png';
        var a = function (cls, key, svg) {
            return '<a class="co-share-btn ' + cls + '" href="#" target="_blank" rel="noopener noreferrer" aria-label="' + esc(T(key)) + '" title="' + esc(T(key)) + '">' + svg + '</a>';
        };
        var box = document.createElement('div');
        box.className = 'co-share co-product-share fw-sdilet';
        box.setAttribute('role', 'group');
        box.setAttribute('aria-label', T('Fermatigo.Theme.ShareProduct'));
        box.setAttribute('data-share-base', baseUrl());
        box.setAttribute('data-share-title', h1 ? h1.textContent.replace(/\s+/g, ' ').trim() : document.title);
        box.innerHTML = '<span class="co-share-label">' + esc(T('Fermatigo.Theme.ShareLabel')) + '</span>'
            + a('co-share-fb', 'Fermatigo.Theme.ShareFacebook', SVG.fb)
            + a('co-share-x', 'Fermatigo.Theme.ShareXTwitter', SVG.x)
            + a('co-share-email', 'Fermatigo.Theme.ShareViaEmail', SVG.mail).replace(' target="_blank" rel="noopener noreferrer"', '')
            + '<button type="button" class="co-share-btn co-share-copy" aria-label="' + esc(T('Fermatigo.Theme.CopyLink')) + '" title="' + esc(T('Fermatigo.Theme.CopyLink')) + '">' + SVG.copy + '<span class="co-share-copy-done" aria-hidden="true">' + SVG.check + '</span></button>'
            + '<button type="button" class="co-share-btn co-share-qr" aria-label="' + esc(T('Fermatigo.Theme.QRCodeLink')) + '" title="' + esc(T('Fermatigo.Theme.QRCodeLink')) + '">' + SVG.qr + '</button>'
            + '<span class="co-cat-share-id">'
            + '<button type="button" class="co-share-btn co-share-id" aria-expanded="false"><span aria-hidden="true">ID</span></button>'
            + '<span class="co-cat-share-id-pop" hidden>'
            + '<span class="co-cat-share-id-row">'
            + '<input type="text" inputmode="numeric" autocomplete="off" spellcheck="false" maxlength="40" placeholder="' + esc(T('Fermatigo.Theme.EnterDistributorID')) + '" aria-label="' + esc(T('Fermatigo.Theme.EnterDistributorID')) + '" aria-describedby="fw-sdilet-pozn">'
            + '<button type="button" class="co-cat-share-id-ok" aria-label="' + esc(T('Fermatigo.Theme.ConfirmID')) + '" title="' + esc(T('Fermatigo.Theme.ConfirmID')) + '">' + SVG.check + '</button>'
            + '</span>'
            + '<span class="co-cat-share-id-note" id="fw-sdilet-pozn">' + esc(T('Fermatigo.Theme.OnceFilledIDAddedShare')) + '</span>'
            + '</span></span>';
        /* Lišta je až na konci produktu: za popisem a složením, před karusely dalších produktů. */
        var essential = overview.closest('.product-essential');
        var parent = (essential && essential.parentNode) || overview;
        var before = null;
        for (var i = 0; i < parent.children.length; i++) {
            if (parent.children[i].classList.contains('product-grid')) { before = parent.children[i]; break; }
        }
        parent.insertBefore(box, before);

        var idBtn = box.querySelector('.co-share-id');
        var pop = box.querySelector('.co-cat-share-id-pop');
        var input = pop.querySelector('input');
        var setOpen = function (open) {
            pop.hidden = !open;
            idBtn.setAttribute('aria-expanded', open ? 'true' : 'false');
            if (open) { input.value = ''; input.focus(); }
        };
        /* Prázdné pole a potvrzení = vlastní ID se smaže (stejně jako v CarouselOne). */
        var confirm = function () {
            var id = cleanId(input.value);
            try { if (id) localStorage.setItem(OWN_ID_KEY, id); else localStorage.removeItem(OWN_ID_KEY); } catch (_) {}
            apply(box);
            setOpen(false);
            idBtn.focus();
        };
        idBtn.addEventListener('click', function () { setOpen(pop.hidden); });
        pop.querySelector('.co-cat-share-id-ok').addEventListener('click', confirm);
        input.addEventListener('input', function () { var id = cleanId(input.value); if (id !== input.value) input.value = id; });
        input.addEventListener('keydown', function (e) {
            if (e.key === 'Enter') { e.preventDefault(); confirm(); }
            if (e.key === 'Escape') { setOpen(false); idBtn.focus(); }
        });
        document.addEventListener('click', function (e) {
            if (!pop.hidden && !box.querySelector('.co-cat-share-id').contains(e.target)) setOpen(false);
        });
        box.querySelector('.co-share-qr').addEventListener('click', function () { if (!pop.hidden) setOpen(false); openQr(box, logoUrl); });
        box.querySelector('.co-share-copy').addEventListener('click', function () { copy(box, this); });
        apply(box);
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
})();
