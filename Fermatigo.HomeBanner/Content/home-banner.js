/* Fermatigo Úvodní banner 1.0.0 (Tom Tomčo).
   Vychází ze skriptu banneru na shop.fermatigo.world: posun do strany, ukazatel průběhu
   s popisky, šipky, pauza při najetí myší. Bannery vykresluje server (obrázky se načítají hned,
   i bez JavaScriptu je vidět první banner). Skript bere jen bannery pro aktuální zařízení
   (počítač / mobil) a při změně šířky okna přes hranici mobilu se sestaví znovu. */
(function () {
    'use strict';

    function init(root) {
        if (root.getAttribute('data-fw-init')) return;
        root.setAttribute('data-fw-init', '1');

        var interval = parseInt(root.getAttribute('data-interval'), 10) || 6000;
        var duration = parseInt(root.getAttribute('data-transition'), 10);
        if (isNaN(duration)) duration = 800;
        var bp = parseInt(root.getAttribute('data-mobile'), 10) || 640;
        var pauseOnHover = root.getAttribute('data-pause') !== '0';
        var mq = window.matchMedia('(max-width: ' + bp + 'px)');
        var reduced = window.matchMedia('(prefers-reduced-motion: reduce)');
        var all = Array.prototype.slice.call(root.querySelectorAll('.fw-slide'));

        var slides = [], items = [], nav = null;
        var current = 0, busy = false, hover = false, focus = false, elapsed = 0, last = null, timer = null, raf = null;

        function dur() { return reduced.matches ? 0 : duration; }

        function setHeight() {
            var s = slides[current];
            if (!s) return;
            var h = s.offsetHeight;
            if (h) root.style.height = h + 'px';
        }

        function build() {
            // úklid předchozího sestavení
            if (nav) { nav.parentNode.removeChild(nav); nav = null; }
            if (timer) { clearTimeout(timer); timer = null; }
            busy = false; elapsed = 0; last = null; items = [];
            all.forEach(function (s) {
                s.classList.remove('fw-active', 'fw-entering');
                s.style.transition = '';
                s.style.transform = '';
            });

            var device = mq.matches ? 'desktop' : 'mobile'; // zařízení, které se NEzobrazí
            slides = all.filter(function (s) { return s.getAttribute('data-device') !== device; });
            current = 0;
            if (!slides.length) { root.style.display = 'none'; return; }
            root.style.display = '';

            slides[0].classList.add('fw-active');
            root.classList.add('fw-ready');
            var img = slides[0].querySelector('img');
            if (img) img.loading = 'eager';
            setHeight();
            if (slides.length < 2) return;

            nav = document.createElement('div');
            nav.className = 'fw-nav';
            var prevBtn = button('fw-arrow', root.getAttribute('data-prev') || 'Previous', '❮');
            var nextBtn = button('fw-arrow', root.getAttribute('data-next') || 'Next', '❯');
            var itemsEl = document.createElement('div');
            itemsEl.className = 'fw-items';

            items = slides.map(function (s, i) {
                var text = s.getAttribute('data-label') || ('Banner ' + (i + 1));
                var item = button('fw-item' + (i === 0 ? ' fw-current' : ''), text, '');
                var label = document.createElement('span');
                label.className = 'fw-label';
                label.textContent = text;
                var bar = document.createElement('span');
                bar.className = 'fw-bar';
                var fill = document.createElement('span');
                fill.className = 'fw-fill';
                bar.appendChild(fill);
                item.appendChild(label);
                item.appendChild(bar);
                item.addEventListener('click', function () {
                    if (i !== current) go(i, i > current ? 1 : -1);
                });
                itemsEl.appendChild(item);
                return { el: item, fill: fill };
            });

            nav.appendChild(prevBtn);
            nav.appendChild(itemsEl);
            nav.appendChild(nextBtn);
            root.appendChild(nav);

            prevBtn.addEventListener('click', function () { go((current - 1 + slides.length) % slides.length, -1); });
            nextBtn.addEventListener('click', function () { go((current + 1) % slides.length, 1); });
            preload(1);
        }

        function button(cls, label, text) {
            var b = document.createElement('button');
            b.type = 'button';
            b.className = cls;
            b.setAttribute('aria-label', label);
            if (text) b.textContent = text;
            return b;
        }

        // další banner načíst dopředu, aby při posunu nebylo prázdné místo
        function preload(i) {
            var s = slides[i % slides.length];
            var img = s && s.querySelector('img');
            if (img && img.loading === 'lazy') img.loading = 'eager';
        }

        function go(target, dir) {
            if (busy || target === current || !slides[target]) return;
            busy = true;
            var prev = slides[current];
            items[current].el.classList.remove('fw-current');
            items[current].fill.style.width = '0';
            current = target;
            elapsed = 0;
            items[current].el.classList.add('fw-current');
            items[current].fill.style.width = '0';

            var incoming = slides[current];
            preload(current);
            var d = dur();
            incoming.style.transition = 'none';
            incoming.style.transform = 'translateX(' + (dir * 100) + '%)';
            incoming.classList.add('fw-entering');
            void incoming.offsetWidth;
            incoming.style.transition = 'transform ' + d + 'ms ease-in-out';
            incoming.style.transform = 'translateX(0)';
            setHeight();

            timer = setTimeout(function () {
                timer = null;
                prev.classList.remove('fw-active');
                prev.style.transition = 'none';
                prev.style.transform = '';
                incoming.classList.add('fw-active');
                incoming.classList.remove('fw-entering');
                incoming.style.transition = '';
                incoming.style.transform = '';
                busy = false;
                preload(current + 1);
            }, d);
        }

        function tick(ts) {
            if (last === null) last = ts;
            var dt = ts - last;
            last = ts;
            var paused = (pauseOnHover && hover) || focus;
            if (items.length && !paused && !busy) {
                elapsed += dt;
                var p = Math.min(elapsed / interval, 1);
                items[current].fill.style.width = (p * 100) + '%';
                if (p >= 1) go((current + 1) % slides.length, 1);
            }
            raf = requestAnimationFrame(tick);
        }

        all.forEach(function (s) {
            var img = s.querySelector('img');
            if (img) img.addEventListener('load', function () { if (slides[current] === s) setHeight(); });
        });

        root.addEventListener('mouseenter', function () { hover = true; });
        root.addEventListener('mouseleave', function () { hover = false; });
        // při ovládání klávesnicí se banner neposouvá sám
        root.addEventListener('focusin', function () { focus = true; });
        root.addEventListener('focusout', function (e) { if (!root.contains(e.relatedTarget)) focus = false; });
        document.addEventListener('visibilitychange', function () { last = null; });
        window.addEventListener('resize', setHeight);
        if (mq.addEventListener) mq.addEventListener('change', build); else if (mq.addListener) mq.addListener(build);

        build();
        raf = requestAnimationFrame(tick);
    }

    function initAll() {
        Array.prototype.forEach.call(document.querySelectorAll('.fw-home-banner'), init);
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', initAll);
    else initAll();
})();
