/* Úvodní stránka (4.80): pás kategorií, články blogu, na mobilu navíc karusel Oblíbené a mobilní banner. */
(function () {
    if (!document.querySelector('.home-page')) return;

    var IS_MOBILE = window.matchMedia('(max-width: 640px)').matches;

    var MAX_PRODUCTS = 12;

    function tuneProducts() {
        var el = document.querySelector('.fm-bestsellers-swiper');
        if (!el || !el.swiper) return false;
        var s = el.swiper;
        dedupeFavourites(s);
        s.off('reachEnd');
        s.off('reachBeginning');
        if (s.autoplay) s.autoplay.stop();
        s.params.breakpoints = null;
        s.params.slidesPerView = 2.2;
        s.params.spaceBetween = 10;
        if (s.slides.length > MAX_PRODUCTS) {
            var extra = [];
            for (var i = MAX_PRODUCTS; i < s.slides.length; i++) extra.push(i);
            s.removeSlide(extra);
        }
        if (s.pagination && s.params.pagination) {
            s.pagination.destroy();
            s.params.pagination.type = 'progressbar';
            s.pagination.init();
            s.pagination.render();
            s.pagination.update();
        }
        s.update();
        s.slideTo(0, 0);
        return true;
    }

    /* Banner s textem zapečeným v obrázku je na šířku telefonu nečitelný. Měníme jen tento
       konkrétní banner, jiné bannery z administrace zůstanou beze změny. */
    function swapBanner() {
        var slider = document.querySelector('.nop-slider');
        var img = slider && slider.querySelector('img');
        if (!img || !window.fmThemeName || img.src.indexOf('fermea-banner-web-osoba') === -1) return;
        /* snímek s vlastním obrázkem pro mobil nebo jen pro jedno zařízení (Swiper widget 4.80.2) se nenahrazuje */
        var snimek = img.closest('.swiper-slide');
        if (snimek && (snimek.hasAttribute('data-fw-mobile') || snimek.getAttribute('data-fw-device') !== null && snimek.getAttribute('data-fw-device') !== 'all')) return;
        var url = '/Themes/' + window.fmThemeName + '/Content/images/mobile-banner.webp';
        slider.classList.add('fm-mobile-banner');
        img.removeAttribute('srcset');
        img.src = url;
        if (slider.swiper) slider.swiper.update();
        /* text banneru je v obrázku, tlačítko ale chybělo: přidáme ho jako HTML odkaz
           na stejnou adresu, kam vede snímek z administrace */
        var link = img.closest('a');
        if (link && link.getAttribute('href') && !slider.querySelector('.fw-banner-cta')) {
            var cta = el('a', 'fw-banner-cta', fwT('Fermatigo.Theme.DiscoverFermea'));
            cta.href = link.getAttribute('href');
            slider.appendChild(cta);
        }
    }

    /* Úprava názvů a piktogramy kategorií jsou společné s výpisem podkategorií, viz fermatigo-header-480.js. */
    function niceName(name) { return window.fwKat ? window.fwKat.niceName(name) : name; }
    function piktogram(c) { return window.fwKat ? window.fwKat.piktogram(c) : null; }

    function katIcon(c, cls) {
        var pikto = piktogram(c);
        var span = el('span', 'fw-kv__ikona' + (pikto ? ' fw-kv__ikona--pikto' : '') + (cls ? ' ' + cls : ''));
        var img = document.createElement('img');
        img.src = pikto || c.src;
        // kdyby soubor v šabloně chyběl, vrátí se obrázek z administrace
        if (pikto) img.onerror = function () { img.onerror = null; span.classList.remove('fw-kv__ikona--pikto'); img.src = c.src; };
        img.alt = '';
        img.loading = 'lazy';
        span.appendChild(img);
        return span;
    }

    function katLink(c, cls) {
        var a = el('a', cls);
        a.href = c.href;
        return a;
    }

    function variantCircles(cats) {
        var box = el('div', 'fw-kv fw-kv--d');
        cats.forEach(function (c) {
            var a = katLink(c, 'fw-kv-d__item');
            a.appendChild(katIcon(c));
            a.appendChild(el('span', 'fw-kv-d__nazev', c.name));
            box.appendChild(a);
        });
        return box;
    }

    function variantStrip(cats) {
        var box = variantCircles(cats);
        box.classList.add('fw-kv--pas');
        return box;
    }

    /* 3D karusel: stejná matematika jako CarouselOne v katalogu fermatigo.world
       a blok Zrovna v akci (posun, hloubka a natočení podle vzdálenosti od středu). */
    function variantCoverflow(cats) {
        if (cats.length < 3) return variantCircles(cats);
        var outer = el('div', 'fw-kv fw-kv--e');
        var stage = el('div', 'fw-kv-e__scena');
        stage.tabIndex = 0;
        stage.setAttribute('aria-roledescription', 'karusel');
        var cards = cats.map(function (c) {
            var a = katLink(c, 'fw-kv-e__item');
            a.appendChild(katIcon(c));
            a.appendChild(el('span', 'fw-kv-e__nazev', c.name));
            a.appendChild(el('span', 'fw-kv-e__odkaz', fwT('Fermatigo.Theme.Browse')));
            stage.appendChild(a);
            return a;
        });
        outer.appendChild(stage);
        var total = cards.length;
        var reduced = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
        var st = { active: 0, target: null, hover: null, focus: false, last: null, amt: cards.map(function () { return 0; }) };
        var P = {};
        function params() {
            var mobile = window.innerWidth <= 640;
            P.slideW = mobile ? 120 : 215;
            P.depth = mobile ? 260 : 380;
            P.rotate = 15;
            P.maxVisible = mobile ? 2 : 3;
            P.hoverScale = mobile ? 0 : 0.08;
        }
        function wrapI(v) { return ((v % total) + total) % total; }
        function render() {
            var halfW = (stage.clientWidth || 1200) / 2;
            var fs = halfW * 0.70, fe = halfW * 0.97;
            var os = P.maxVisible - 0.4, oe = P.maxVisible + 1.6;
            cards.forEach(function (card, i) {
                var off = i - st.active;
                if (off > total / 2) off -= total;
                if (off < -total / 2) off += total;
                var abs = Math.abs(off), x = off * P.slideW, ax = Math.abs(x), t1, t2, u;
                if (ax >= fe) t1 = 0; else if (ax <= fs) t1 = 1; else { u = (ax - fs) / (fe - fs); t1 = 1 - u * u * (3 - 2 * u); }
                if (abs >= oe) t2 = 0; else if (abs <= os) t2 = 1; else { u = (abs - os) / (oe - os); t2 = 1 - u * u * (3 - 2 * u); }
                var op = Math.min(t1, t2), a = st.amt[i];
                card.style.transform = 'translate(-50%,-50%) translate3d(' + x.toFixed(1) + 'px,0,' + (-P.depth * abs).toFixed(1) + 'px) rotateY(' + (-P.rotate * off).toFixed(2) + 'deg) scale(' + (1 + a * P.hoverScale).toFixed(3) + ')';
                card.style.zIndex = a > 0.1 ? 200 : Math.max(0, Math.round(100 - abs * 10));
                card.style.opacity = op.toFixed(3);
                card.style.visibility = op < 0.01 ? 'hidden' : 'visible';
                card.style.pointerEvents = op > 0.5 ? 'auto' : 'none';
                card.tabIndex = abs > P.maxVisible ? -1 : 0;
            });
        }
        function tick(now) {
            var dt = st.last ? Math.min(now - st.last, 64) : 0;
            st.last = now;
            if (st.target !== null) {
                var d = st.target - st.active;
                if (Math.abs(d) < 0.005) { st.active = wrapI(st.target); st.target = null; }
                else st.active += d * (1 - Math.exp(-dt * 0.009));
            } else if (!reduced && !document.hidden && st.hover === null && !st.focus) {
                st.active = wrapI(st.active + dt / 9000);
            }
            var k = 1 - Math.exp(-dt * 0.014);
            for (var i = 0; i < total; i++) st.amt[i] += ((i === st.hover ? 1 : 0) - st.amt[i]) * k;
            render();
            requestAnimationFrame(tick);
        }
        function go(step) { st.target = Math.round(st.target !== null ? st.target : st.active) + step; }
        ['prev', 'next'].forEach(function (dir) {
            var b = el('button', 'fw-kv-sipka fw-kv-sipka--' + dir, dir === 'prev' ? '‹' : '›');
            b.type = 'button';
            b.setAttribute('aria-label', dir === 'prev' ? fwT('Fermatigo.Theme.Previous') : fwT('Fermatigo.Theme.Next'));
            b.addEventListener('click', function () { go(dir === 'prev' ? -1 : 1); });
            outer.appendChild(b);
        });
        cards.forEach(function (card, i) {
            card.addEventListener('mouseenter', function () { st.hover = i; });
            card.addEventListener('mouseleave', function () { if (st.hover === i) st.hover = null; });
        });
        stage.addEventListener('keydown', function (e) {
            if (e.key === 'ArrowRight') { go(1); e.preventDefault(); }
            if (e.key === 'ArrowLeft') { go(-1); e.preventDefault(); }
        });
        stage.addEventListener('focusin', function () { st.focus = true; });
        stage.addEventListener('focusout', function () { st.focus = false; });
        var sx = null, sy = null;
        stage.addEventListener('touchstart', function (e) { sx = e.touches[0].clientX; sy = e.touches[0].clientY; st.focus = true; }, { passive: true });
        stage.addEventListener('touchend', function (e) {
            if (sx !== null) {
                var dx = e.changedTouches[0].clientX - sx, dy = e.changedTouches[0].clientY - sy;
                if (Math.abs(dx) > 40 && Math.abs(dx) > Math.abs(dy)) go(dx < 0 ? 1 : -1);
            }
            sx = null;
            setTimeout(function () { st.focus = false; }, 3000);
        });
        params();
        window.addEventListener('resize', params);
        requestAnimationFrame(tick);
        return outer;
    }

    /* Kategorie na úvodní stránce jako 3D karusel (stejný efekt jako katalog na
       fermatigo.world a blok Zrovna v akci). Při méně než 3 kategoriích kruhy v mřížce. */
    function buildCategoryStrip() {
        var wrap = document.querySelector('.home-page-category-grid');
        var grid = wrap && wrap.querySelector('.item-grid');
        if (!grid) return;
        var cats = [];
        grid.querySelectorAll('.item-box').forEach(function (box) {
            var a = box.querySelector('.title a');
            var img = box.querySelector('.picture img');
            if (a && img) cats.push({ href: a.getAttribute('href'), src: img.getAttribute('src'), name: niceName(a.textContent.trim()) });
        });
        if (!cats.length) return;
        var holder = el('div', 'fw-kv-vse');
        var section = el('section', 'fw-kv-sekce');
        section.setAttribute('aria-label', fwT('Fermatigo.Theme.ChooseAccordingNeeds'));
        /* na telefonu místo 3D karuselu vodorovný pás kruhů, který jde posouvat prstem */
        section.appendChild(IS_MOBILE ? variantStrip(cats) : variantCoverflow(cats));
        holder.appendChild(section);
        grid.parentNode.replaceChild(holder, grid);
        wrap.classList.add('fw-kat-ready', 'fw-kv-ready');
    }

    /* Tři nejnovější články bereme přímo ze stránky blogu, takže sedí jazyk i obchod. */
    var BLOG_POSTS = 3;

    function el(tag, className, text) {
        var node = document.createElement(tag);
        node.className = className;
        if (text) node.textContent = text;
        return node;
    }

    function readPosts(html) {
        var page = new DOMParser().parseFromString(html, 'text/html');
        return Array.prototype.slice.call(page.querySelectorAll('.blog-posts .post'), 0, BLOG_POSTS).map(function (post) {
            var title = post.querySelector('.post-title');
            var date = post.querySelector('.post-date');
            var img = post.querySelector('.post-body img');
            var perex = Array.prototype.filter.call(post.querySelectorAll('.post-body p'), function (p) {
                return p.textContent.trim();
            })[0];
            return title && {
                href: title.getAttribute('href'),
                title: title.textContent.trim(),
                date: date ? date.textContent.trim().replace(/^[^\d]+/, '') : '',
                img: img ? img.getAttribute('src') : '',
                alt: img ? img.getAttribute('alt') || '' : '',
                perex: perex ? perex.textContent.trim() : ''
            };
        }).filter(Boolean);
    }

    function blogCard(post) {
        var a = el('a', 'fm-blog__card');
        a.href = post.href;
        var picture = el('span', 'fm-blog__foto');
        if (post.img) {
            var img = document.createElement('img');
            img.src = post.img;
            img.alt = post.alt;
            img.loading = 'lazy';
            picture.appendChild(img);
        }
        a.appendChild(picture);
        var body = el('span', 'fm-blog__text');
        if (post.date) body.appendChild(el('span', 'fm-blog__datum', post.date));
        body.appendChild(el('span', 'fm-blog__nazev', post.title));
        if (post.perex) body.appendChild(el('span', 'fm-blog__perex', post.perex));
        body.appendChild(el('span', 'fm-blog__dale', fwT('Fermatigo.Theme.ReadArticle')));
        a.appendChild(body);
        return a;
    }

    function fillBlog(section, url, posts) {
        if (!posts.length) {
            section.remove();
            return;
        }
        section.appendChild(el('h2', 'fm-blog__title', fwT('Fermatigo.Theme.FromOurBlog')));
        var row = el('div', 'fm-blog__row');
        posts.forEach(function (post) { row.appendChild(blogCard(post)); });
        section.appendChild(row);
        var all = el('a', 'fm-blog__vse', fwT('Fermatigo.Theme.AllArticles'));
        all.href = url;
        section.appendChild(all);
    }

    function buildBlog() {
        var body = document.querySelector('.home-page .page-body');
        if (!body || !window.fetch) return;
        var link = document.querySelector('a[href$="/blog"]');
        var url = link ? link.getAttribute('href') : '/blog';
        var section = el('section', 'fm-blog');
        section.setAttribute('aria-label', fwT('Fermatigo.Theme.FromOurBlog'));
        body.appendChild(section);

        function load() {
            fetch(url, { credentials: 'same-origin' })
                .then(function (r) { if (!r.ok) throw new Error(r.status); return r.text(); })
                .then(function (html) { fillBlog(section, url, readPosts(html)); })
                .catch(function () { section.remove(); });
        }

        if (!('IntersectionObserver' in window)) {
            load();
            return;
        }
        var observer = new IntersectionObserver(function (entries) {
            if (!entries.some(function (entry) { return entry.isIntersecting; })) return;
            observer.disconnect();
            load();
        }, { rootMargin: '800px 0px' });
        observer.observe(section);
    }

    /* Oblíbené: nadpis jako H2 (dosud div), aby měla sekce správný nadpis. */
    function headingFavourites() {
        var grid = document.querySelector('.home-page-product-grid');
        var title = grid && grid.querySelector(':scope > .title');
        if (!title || title.tagName === 'H2') return;
        var h = document.createElement('h2');
        h.className = title.className;
        h.innerHTML = title.innerHTML;
        title.parentNode.replaceChild(h, title);
    }

    /* Oblíbené: vynechat produkty, které už jsou v bloku Zrovna v akci nad nimi. */
    function dedupeFavourites(s) {
        var seen = {};
        document.querySelectorAll('.fm-deals .product-title a').forEach(function (a) { seen[a.getAttribute('href')] = true; });
        var drop = [];
        for (var i = 0; i < s.slides.length; i++) {
            var a = s.slides[i].querySelector('.product-title a');
            if (a && seen[a.getAttribute('href')]) drop.push(i);
        }
        if (drop.length && s.slides.length - drop.length >= 6) s.removeSlide(drop);
    }

    /* Počítač: karty jen celé (dřív byly uříznuté v okrajích karuselu) a šipky vedle karet,
       ne přes ně. Šipky přesuneme do obalu sekce, Swiper si drží odkazy na prvky. */
    var DESKTOP_MAX = 18;
    function tuneDesktopProducts() {
        var el = document.querySelector('.fm-bestsellers-swiper');
        if (!el || !el.swiper) return false;
        var s = el.swiper;
        dedupeFavourites(s);
        if (s.slides.length > DESKTOP_MAX) {
            var extra = [];
            for (var i = DESKTOP_MAX; i < s.slides.length; i++) extra.push(i);
            s.removeSlide(extra);
        }
        var grid = el.closest('.home-page-product-grid');
        if (grid) {
            grid.classList.add('fw-obl');
            [el.querySelector('.fm-bsc-prev'), el.querySelector('.fm-bsc-next')].forEach(function (b) {
                if (b) { b.classList.add('fw-obl__sipka'); grid.appendChild(b); }
            });
        }
        if (s.params.breakpoints && s.params.breakpoints[1200]) {
            s.params.breakpoints[1200] = { slidesPerView: 5, spaceBetween: 16 };
            s.currentBreakpoint = null;
            if (s.setBreakpoint) s.setBreakpoint();
        }
        s.update();
        s.slideTo(0, 0);
        return true;
    }

    function start() {
        buildCategoryStrip();
        buildBlog();
        headingFavourites();
        if (!IS_MOBILE) {
            var t = 0;
            var tm = setInterval(function () {
                if (tuneDesktopProducts() || ++t > 60) clearInterval(tm);
            }, 200);
            return;
        }
        swapBanner();
        var tries = 0;
        var timer = setInterval(function () {
            if (tuneProducts() || ++tries > 60) clearInterval(timer);
        }, 200);
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();
