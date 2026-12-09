/* Hlavička na mobilu a tabletu (4.80): jeden řádek místo tří.
   Vlevo tlačítko menu, vedle logo, vpravo lupa a košík. Vyhledávání se rozbalí pod řádkem
   po klepnutí na lupu. Řádek je lepivý (sticky), takže zůstává nahoře i při posouvání.
   Na počítači se nic nemění. */
(function () {
    /* do 1100 px: telefony i tablety včetně iPadu Pro 13" na výšku (od 1.71.0) */
    var mq = window.matchMedia('(max-width: 1100px)');
    var ICON = '<svg viewBox="0 0 24 24" width="22" height="22" aria-hidden="true"><circle cx="10.5" cy="10.5" r="6.5" fill="none" stroke="currentColor" stroke-width="2.2"/><path d="M15.5 15.5 20 20" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"/></svg>';

    function setup() {
        var root = document.documentElement;
        if (!mq.matches || root.classList.contains('fw-hdr')) return;
        var header = document.querySelector('.header');
        var menu = document.querySelector('.header-menu');
        var logo = header && header.querySelector('.header-logo');
        if (!menu || !logo) return;

        var bar = document.createElement('div');
        bar.className = 'fw-hdr__bar';
        bar.appendChild(logo);
        menu.insertBefore(bar, menu.firstChild);

        /* košík vkládá skript šablony do původní hlavičky až po načtení, proto ho hlídáme */
        function moveCart() {
            var cart = header.querySelector('.fm-cart-icon');
            if (cart) bar.appendChild(cart);
            return !!cart;
        }
        if (!moveCart() && window.MutationObserver) {
            var watch = new MutationObserver(function () { if (moveCart()) watch.disconnect(); });
            watch.observe(header, { childList: true, subtree: true });
            setTimeout(function () { watch.disconnect(); }, 10000);
        }

        var search = header.querySelector('.search-box');
        if (search) {
            var panel = document.createElement('div');
            panel.className = 'fw-hdr__hledani';
            panel.id = 'fw-hdr-hledani';
            panel.hidden = true;
            panel.appendChild(search);
            bar.parentNode.insertBefore(panel, bar.nextSibling);

            var submit = search.querySelector('button');
            var btn = document.createElement('button');
            btn.type = 'button';
            btn.className = 'fw-hdr__lupa';
            btn.setAttribute('aria-label', submit ? submit.textContent.trim() : fwT('Hledat'));
            btn.setAttribute('aria-controls', panel.id);
            btn.setAttribute('aria-expanded', 'false');
            btn.innerHTML = ICON;
            bar.appendChild(btn);
            btn.addEventListener('click', function () {
                var open = panel.hidden;
                panel.hidden = !open;
                btn.setAttribute('aria-expanded', open ? 'true' : 'false');
                if (open) {
                    var input = panel.querySelector('input[type="text"],input[type="search"],input:not([type])');
                    if (input) input.focus();
                }
            });
        }
        root.classList.add('fw-hdr');
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', setup);
    else setup();
})();

/* Pruh výhod pod hlavičkou na všech stránkách (počítač i mobil).
   Jen ověřené výhody: akce 3+1, doručení do 8 zemí, vrácení zboží do 14 dnů a výroba v Česku. Odkaz akce 3+1 bere
   z hlavního menu, takže sedí na adresu kategorie v daném e-shopu. */
(function () {
    var TEXTY = {
        cs: { akce: 'Akce 3+1: nejlevnější kus zdarma', doruceni: 'Doručujeme do 8 zemí', vraceni: 'Vrácení zboží do 14 dnů', vyroba: 'Vyrobeno v Česku', popisek: 'Výhody nákupu' },
        en: { akce: '3+1 offer: the cheapest item is free', doruceni: 'We deliver to 8 countries', vraceni: '14-day returns', vyroba: 'Made in the Czech Republic', popisek: 'Shopping benefits' }
    };
    var IKONA_AKCE = '<svg viewBox="0 0 24 24" width="18" height="18" aria-hidden="true"><path d="M20 12v8H4v-8M2 7h20v5H2zM12 22V7M12 7H7.5a2.5 2.5 0 1 1 0-5C11 2 12 7 12 7zM12 7h4.5a2.5 2.5 0 1 0 0-5C13 2 12 7 12 7z" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg>';
    var IKONA_VYROBA = '<svg viewBox="0 0 24 24" width="18" height="18" aria-hidden="true"><path d="M12 21s-7-6.1-7-11.5A7 7 0 0 1 19 9.5C19 14.9 12 21 12 21z" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"/><circle cx="12" cy="9.5" r="2.5" fill="none" stroke="currentColor" stroke-width="2"/></svg>';
    var IKONA_DORUCENI = '<svg viewBox="0 0 24 24" width="18" height="18" aria-hidden="true"><path d="M1 4h14v12H1zM15 9h4l4 4v3h-8z" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"/><circle cx="6" cy="18.5" r="2" fill="#001B54" stroke="currentColor" stroke-width="2"/><circle cx="18" cy="18.5" r="2" fill="#001B54" stroke="currentColor" stroke-width="2"/></svg>';
    var IKONA_VRACENI = '<svg viewBox="0 0 24 24" width="18" height="18" aria-hidden="true"><path d="M3 12a9 9 0 1 0 3-6.7M3 3v6h6" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg>';

    function setup() {
        if (document.querySelector('.fw-vyhody')) return;
        var menu = document.querySelector('.header-menu');
        if (!menu) return;
        var lang = (document.documentElement.lang || 'cs').slice(0, 2).toLowerCase();
        var t = TEXTY[lang] || fwTM(TEXTY.cs);

        var odkaz = null;
        document.querySelectorAll('.header-menu a[href]').forEach(function (a) {
            if (!odkaz && /3\s*\+\s*1/.test(a.textContent)) odkaz = a.getAttribute('href');
        });

        var pruh = document.createElement('div');
        pruh.className = 'fw-vyhody';
        pruh.setAttribute('role', 'note');
        pruh.setAttribute('aria-label', t.popisek);
        var akce = document.createElement(odkaz ? 'a' : 'span');
        akce.className = 'fw-vyhody__polozka';
        if (odkaz) akce.href = odkaz;
        akce.innerHTML = IKONA_AKCE;
        akce.appendChild(document.createTextNode(t.akce));
        var doruceni = document.createElement('span');
        doruceni.className = 'fw-vyhody__polozka';
        doruceni.innerHTML = IKONA_DORUCENI;
        doruceni.appendChild(document.createTextNode(t.doruceni));
        var vraceni = document.createElement('span');
        vraceni.className = 'fw-vyhody__polozka';
        vraceni.innerHTML = IKONA_VRACENI;
        vraceni.appendChild(document.createTextNode(t.vraceni));
        var vyroba = document.createElement('span');
        vyroba.className = 'fw-vyhody__polozka';
        vyroba.innerHTML = IKONA_VYROBA;
        vyroba.appendChild(document.createTextNode(t.vyroba));
        pruh.appendChild(akce);
        pruh.appendChild(doruceni);
        pruh.appendChild(vraceni);
        pruh.appendChild(vyroba);
        menu.parentNode.insertBefore(pruh, menu.nextSibling);
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', setup);
    else setup();
})();

/* Detail produktu: Složení, Dávkování, Upozornění, Skladování a Distributor jako samostatné položky
   harmoniky šablony (.fm-accordions) za „Popis produktu“, ve výchozím stavu sbalené. Sekce se poznají
   podle nadpisů h3 v popisu: od prvního „Složení“ (i v dalších jazycích) dál, každá po další nadpis.
   Po sobě jdoucí části složení (např. „Složení v 1 dávce“ a „Složení“) jsou jedna položka.
   Obsah zůstává ve stránce (vyhledávače i AI ho čtou).

   Uspořádání podle výzkumu použitelnosti (Baymard, NN/g), funkce usporadat() a nahore():
   - v popisu zůstane úvod a první část s nadpisem h3, další části (např. „Co je tyndalizace?“,
     „Produktový manuál“) jsou samostatné sbalené položky za Složením, Dávkováním a Upozorněním,
   - Skladování je součástí položky Upozornění, Distributor je poslední a obsahuje i kód produktu,
   - krátký popis psaný po řádcích: první řádek je hlavní claim, další řádky benefity v odrážkách, řádek
     „Doplněk stravy“ jde nad název; krátký popis v jednom odstavci (tři a více vět) se zobrazí jako odrážky;
     pod ním odkaz „Celé složení“,
   - pod cenou počet dávek a cena za dávku (jen když jde spočítat z hmotnosti obsahu a velikosti dávky),
   - pod tlačítkem Koupit řádek s doručením a lhůtou pro vrácení. */
(function () {
    var START = /^(složení|zloženie|composition|composizione|composición|compoziți|composição|ingredient|ingrédient|zusammensetzung|inhaltsstoffe|zutaten|skład|összet|sastav|състав|состав)/i;
    var NECHAT = /(manuál|manual|handbuch|príručk|instrukcj|kézikönyv|manuale)/i;
    var hotovo = false;

    function sekce(popis) {
        var deti = Array.prototype.slice.call(popis.children);
        var start = -1;
        for (var i = 0; i < deti.length; i++)
            if (deti[i].tagName === 'H3' && START.test(deti[i].textContent.trim())) { start = i; break; }
        if (start < 0) return [];
        var vysledek = [];
        var i2 = start;
        while (i2 < deti.length) {
            var h = deti[i2];
            if (h.tagName !== 'H3' && h.tagName !== 'H2') { i2++; continue; }
            var konec = i2 + 1;
            while (konec < deti.length && deti[konec].tagName !== 'H3' && deti[konec].tagName !== 'H2') konec++;
            if (h.tagName === 'H3' && !NECHAT.test(h.textContent)) {
                var titulek = h.textContent.replace(/\s+/g, ' ').trim();
                var posledni = vysledek[vysledek.length - 1];
                var obsah = deti.slice(i2, konec);
                if (posledni && posledni.slozeni && START.test(titulek)) {
                    posledni.uzly = posledni.uzly.concat(obsah);
                    if (titulek.length < posledni.titulek.length) posledni.titulek = titulek;
                } else {
                    vysledek.push({ titulek: titulek, uzly: obsah, slozeni: START.test(titulek) });
                }
            }
            i2 = konec;
        }
        return vysledek;
    }

    var WARN = /^(upozorn|warning|hinweis|warnhinweis|ostrze|figyelm|avvertenz|advertenc|предупрежд|atenț|avertiz|précaution|avertissement|mises en garde)/i;
    var SKLAD = /^(skladov|storage|lagerung|aufbewahrung|przechowyw|tárolás|conserva|хранен|păstrare|depozitare)/i;
    var DIST = /^(distribut|výrobce|výrobca|manufacturer|hersteller|vertrieb|dystrybutor|forgalmaz|producent|производител|producător|gyártó|fabrican|produttore)/i;
    var DAVK = /^(dávkov|dosage|dosierung|verzehr|dawkowani|adagol|how to use|jak použ|ako použ|дозир|dozare|mod de administrare|conseils d|posologie|dosaggio|dosific|modo de empleo)/i;
    /* Texty podle jazyka stránky. Dodací lhůta: Česko 1–3 pracovní dny, ostatní země 3–5.
       Země se bere z adresy zákazníka (window.fmZeme, doručovací nebo fakturační); když ji e-shop
       nezná, platí čeština = Česko, jiný jazyk = zahraničí. Texty lze pro každý jazyk přepsat
       v administraci (Jazyky → Textové zdroje): Fermatigo.Delivery.Domestic, Fermatigo.Delivery.Abroad
       a Fermatigo.Returns.Short. Jazyk bez vestavěného překladu a bez textového zdroje dostane angličtinu. */
    var TEXTY = {
        cs: { slozeni: 'Celé složení', davek: 'dávek v balení', zaDavku: 'za dávku', doma: 'Doručení za 1–3 pracovní dny', cizina: 'Doručení za 3–5 pracovních dnů', vraceni: 'Vrácení do 14 dnů', titul: 'Doručení a vrácení', vraceniDlouhe: 'Vrácení do 14 dnů bez udání důvodu' },
        sk: { slozeni: 'Celé zloženie', davek: 'dávok v balení', zaDavku: 'za dávku', doma: 'Doručenie do 1–3 pracovných dní', cizina: 'Doručenie do 3–5 pracovných dní', vraceni: 'Vrátenie do 14 dní', titul: 'Doručenie a vrátenie', vraceniDlouhe: 'Vrátenie do 14 dní bez udania dôvodu' },
        en: { slozeni: 'Full ingredients list', davek: 'servings per pack', zaDavku: 'per serving', doma: 'Delivery in 1–3 working days', cizina: 'Delivery in 3–5 working days', vraceni: '14-day returns', titul: 'Delivery and returns', vraceniDlouhe: 'Returns within 14 days, no reason needed' },
        de: { slozeni: 'Alle Zutaten', davek: 'Portionen pro Packung', zaDavku: 'pro Portion', doma: 'Lieferung in 1–3 Werktagen', cizina: 'Lieferung in 3–5 Werktagen', vraceni: '14 Tage Rückgaberecht', titul: 'Lieferung und Rückgabe', vraceniDlouhe: 'Rückgabe innerhalb von 14 Tagen ohne Angabe von Gründen' },
        pl: { slozeni: 'Pełny skład', davek: 'porcji w opakowaniu', zaDavku: 'za porcję', doma: 'Dostawa w 1–3 dni robocze', cizina: 'Dostawa w 3–5 dni roboczych', vraceni: 'Zwrot do 14 dni', titul: 'Dostawa i zwroty', vraceniDlouhe: 'Zwrot do 14 dni bez podania przyczyny' },
        hu: { slozeni: 'Teljes összetétel', davek: 'adag csomagonként', zaDavku: 'adagonként', doma: 'Kiszállítás 1–3 munkanapon belül', cizina: 'Kiszállítás 3–5 munkanapon belül', vraceni: '14 napos visszaküldés', titul: 'Szállítás és visszaküldés', vraceniDlouhe: 'Visszaküldés 14 napon belül, indoklás nélkül' }
    };
    var JAZYK = (document.documentElement.lang || 'cs').slice(0, 2).toLowerCase();
    var T = TEXTY[JAZYK] || fwTM(TEXTY.cs);
    var VLASTNI = window.fmTexty || {};
    var ZEME = String(window.fmZeme || '').toUpperCase();
    var DOMA = ZEME ? ZEME === 'CZ' : JAZYK === 'cs';
    T.doruceni = DOMA ? (VLASTNI.doma || T.doma) : (VLASTNI.cizina || T.cizina);
    if (VLASTNI.vraceni) T.vraceni = VLASTNI.vraceni;

    // položka harmoniky „Doručení a vrácení“ (skript harmoniky ji vkládá česky) v jazyce stránky a se správnou lhůtou
    function dorVr(harmonika) {
        Array.prototype.forEach.call(harmonika.querySelectorAll(':scope > details'), function (d) {
            var s = d.querySelector('summary');
            if (!s || s.textContent.replace(/\s+/g, ' ').trim() !== 'Doručení a vrácení') return;
            var obsah = d.querySelector('.fm-accordion-content');
            if (!obsah) return;
            s.textContent = T.titul;
            obsah.textContent = '';
            [T.doruceni, VLASTNI.vraceni || T.vraceniDlouhe].forEach(function (t) {
                var p = document.createElement('p');
                p.textContent = t.replace(/\.$/, '') + '.';
                obsah.appendChild(p);
            });
        });
    }

    function titul(d) { var s = d.querySelector('summary'); return s ? s.textContent.replace(/\s+/g, ' ').trim() : ''; }

    function najdi(harmonika, vzor) {
        var d = harmonika.querySelectorAll(':scope > details');
        for (var i = 0; i < d.length; i++) if (vzor.test(titul(d[i]))) return d[i];
        return null;
    }

    function polozka(titulek, uzly) {
        var det = document.createElement('details');
        det.className = 'fm-accordion fw-akordeon';
        var sum = document.createElement('summary');
        sum.className = 'fm-accordion-summary';
        sum.textContent = titulek;
        var obal = document.createElement('div');
        obal.className = 'fm-accordion-content';
        var text = document.createElement('div');
        text.className = 'full-description';
        uzly.forEach(function (u) { text.appendChild(u); });
        obal.appendChild(text);
        det.appendChild(sum);
        det.appendChild(obal);
        return det;
    }

    // pořadí položek: Popis, Složení, Dávkování, Upozornění (+ Skladování), další části popisu, Doručení a vrácení, Distributor
    function usporadat(harmonika) {
        if (harmonika.dataset.fwUsporadano) return;
        harmonika.dataset.fwUsporadano = '1';
        var popis = harmonika.querySelector(':scope > details .full-description');
        var popisPolozka = popis && popis.closest('details');
        var navic = [];
        if (popis) {
            var h3 = Array.prototype.slice.call(popis.children).filter(function (u) { return u.tagName === 'H3'; });
            h3.slice(1).forEach(function (h) {
                var uzly = [], u = h.nextElementSibling;
                while (u && u.tagName !== 'H3' && u.tagName !== 'H2') { uzly.push(u); u = u.nextElementSibling; }
                var t = h.textContent.replace(/\s+/g, ' ').trim();
                popis.removeChild(h);
                navic.push(polozka(t, uzly));
            });
        }
        var upo = najdi(harmonika, WARN), skl = najdi(harmonika, SKLAD);
        if (upo && skl) {
            var cil = upo.querySelector('.full-description') || upo.querySelector('.fm-accordion-content');
            var zdroj = skl.querySelector('.full-description') || skl.querySelector('.fm-accordion-content');
            var nadpis = document.createElement('h3');
            nadpis.textContent = titul(skl);
            cil.appendChild(nadpis);
            while (zdroj.firstChild) cil.appendChild(zdroj.firstChild);
            skl.parentNode.removeChild(skl);
        }
        var za = popisPolozka;
        [START, DAVK, WARN].forEach(function (v) { var d = najdi(harmonika, v); if (d) za = d; });
        navic.forEach(function (d) {
            if (za) { za.parentNode.insertBefore(d, za.nextSibling); za = d; } else harmonika.appendChild(d);
        });
        var dist = najdi(harmonika, DIST);
        if (dist) {
            harmonika.appendChild(dist);
            var kod = document.querySelector('.product-details-page .overview .additional-details');
            var kam = dist.querySelector('.full-description') || dist.querySelector('.fm-accordion-content');
            if (kod && kam && kod.textContent.trim()) { kod.classList.add('fw-kod-v-harmonice'); kam.appendChild(kod); }
        }
    }

    // „1 332,00 Kč“ i „1,332.00“ na číslo
    function naCislo(t) {
        var m = t.replace(/[\s ]/g, '').match(/\d[\d.,]*/);
        if (!m) return null;
        var s = m[0], des = Math.max(s.lastIndexOf(','), s.lastIndexOf('.'));
        if (des >= 0 && s.length - des - 1 <= 2) s = s.slice(0, des).replace(/[.,]/g, '') + '.' + s.slice(des + 1);
        else s = s.replace(/[.,]/g, '');
        var n = parseFloat(s);
        return isNaN(n) ? null : n;
    }

    // částka ve stejném zápisu (měna, desetinná čárka) jako cena produktu
    function cenaText(vzor, hodnota) {
        var bez = vzor.replace(/[\s ]/g, '');
        var carka = /,\d{1,2}(?!\d)/.test(bez) || !/\.\d{1,2}(?!\d)/.test(bez);
        var cislo = hodnota.toFixed(2);
        if (carka) cislo = cislo.replace('.', ',');
        return vzor.replace(/\d[\d\s .,]*\d|\d/, cislo).replace(/\s+/g, ' ').trim();
    }

    /* PV body produktu jako kolečko vpravo od názvu.
       Plugin s PV body na ostrém e-shopu vypisuje pod název dva prvky bez obalu:
       <span class="label">Hodnota PV bodů:</span> <span class="value">22 PV</span>.
       Šablona je najde podle hodnoty „číslo PV“ (text popisku se liší podle jazyka), schová je
       a číslo ukáže v kolečku. Bez pluginu se kolečko nezobrazí; pro zkoušení vzhledu lze
       zadat číslo do textového zdroje Fermatigo.Pv.Demo (window.fmPvDemo). */
    function pv(prehled) {
        var nazev = prehled.querySelector('.product-name');
        if (!nazev || nazev.querySelector('.fw-pv')) return;
        /* 1.0.63: PV produktu z pluginu Hierix od IT (PV.Points) má přednost; řádek od IT jen schováme */
        var cislo = window.fmPvProduktIt ? String(window.fmPvProduktIt) : null, popisek = '';
        prehled.querySelectorAll('span.value').forEach(function (v) {
            var m = /^\s*(\d[\d\s .,]*)\s*PV\s*$/i.exec(v.textContent);
            if (!m || v.closest('.fw-pv, .prices, .product-price, .totals') || v.classList.contains('fw-pv-zdroj')) return;
            if (cislo !== null && popisek) return;
            if (cislo === null) cislo = m[1].trim();
            v.classList.add('fw-pv-zdroj');
            var l = v.previousElementSibling;
            if (l && l.matches('span.label')) {
                popisek = l.textContent.replace(/[:\s]+$/, '').trim();
                l.classList.add('fw-pv-zdroj');
            }
        });
        if (cislo === null && /^\d[\d\s .,]*$/.test(String(window.fmPvDemo || '').trim())) cislo = String(window.fmPvDemo).trim();
        if (cislo === null) return;
        popisek = popisek || fwT('Hodnota PV bodů');
        var k = document.createElement('div');
        k.className = 'fw-pv';
        k.setAttribute('role', 'img');
        k.setAttribute('aria-label', popisek + ': ' + cislo + ' PV');
        k.title = popisek + ': ' + cislo + ' PV';
        var c = document.createElement('strong');
        c.textContent = cislo;
        var j = document.createElement('span');
        j.textContent = 'PV';
        k.appendChild(c);
        k.appendChild(j);
        nazev.appendChild(k);
        nazev.classList.add('fw-ma-pv');
        umistitPv();
        window.addEventListener('resize', umistitPv);
        window.addEventListener('load', umistitPv);
        if (document.fonts && document.fonts.ready) document.fonts.ready.then(umistitPv);
        setTimeout(umistitPv, 300);
    }

    /* 1.99.2: na počítači (od 1025 px) kolečko PV volně v hlavičce produktu: pravým okrajem
       na konci hlavního claimu („…Na lžičku i do nápoje.“), svisle uprostřed mezi řádkem
       „Doplněk stravy · …“ a názvem. Pozici počítá skript, protože délka claimu se liší podle produktu. */
    function umistitPv() {
        var prehled = document.querySelector('.product-details-page .overview');
        var nazev = prehled && prehled.querySelector('.product-name.fw-ma-pv');
        var kolo = nazev && nazev.querySelector('.fw-pv');
        if (!kolo) return;
        if (window.innerWidth <= 1024) { nazev.classList.remove('fw-pv-volne'); return; }
        nazev.classList.add('fw-pv-volne');
        var h1 = nazev.querySelector('h1'), meta = prehled.querySelector('.fm-product-meta-line'),
            claim = prehled.querySelector('.short-description .fw-claim');
        var P = nazev.getBoundingClientRect(), w = kolo.offsetWidth, h = kolo.offsetHeight;
        if (!P.width || !h1) return;
        var t = h1.getBoundingClientRect();
        var konec = P.right;
        if (claim) {
            var r = document.createRange();
            r.selectNodeContents(claim);
            var obd = Array.prototype.filter.call(r.getClientRects(), function (x) { return x.width > 0; });
            konec = obd.length ? obd[obd.length - 1].right : claim.getBoundingClientRect().right;
        }
        var x = Math.min(Math.max(konec - w - P.left, t.right - P.left + 16), P.width - w);
        var stred = (t.top + t.bottom) / 2;
        if (meta) { var m = meta.getBoundingClientRect(); stred = ((m.top + m.bottom) / 2 + stred) / 2; }
        // kolečko nesmí zasahovat do linky pod názvem
        var y = Math.min(stred - h / 2 - P.top, P.height - h - 4);
        // 1.100.0: dlouhý řádek nad názvem (např. „… · AKCE 3+1“) nesmí kolečko překrýt:
        // nejdřív kolečko posunout pod řádek, když není místo, tak vpravo za konec textu
        if (meta) {
            var rm = document.createRange();
            rm.selectNodeContents(meta);
            var radkyMeta = Array.prototype.filter.call(rm.getClientRects(), function (q) { return q.width > 0; });
            radkyMeta.forEach(function (q) {
                var kx = P.left + x, ky = P.top + y;
                if (q.right > kx - 6 && q.left < kx + w + 6 && q.bottom > ky - 4 && q.top < ky + h + 4) {
                    y = Math.min(Math.max(y, q.bottom - P.top + 4), P.height - h - 4);
                    ky = P.top + y;
                    if (q.bottom > ky - 4) x = Math.min(Math.max(x, q.right - P.left + 10), P.width - w);
                }
            });
        }
        nazev.style.setProperty('--fw-pv-x', Math.round(x) + 'px');
        nazev.style.setProperty('--fw-pv-y', Math.round(y) + 'px');
    }

    // horní část detailu: odrážky, odkaz na složení, cena za dávku, řádek s doručením
    function nahore(harmonika) {
        var prehled = document.querySelector('.product-details-page .overview');
        if (!prehled || prehled.dataset.fwNahore) return;
        prehled.dataset.fwNahore = '1';
        pv(prehled);

        var kratky = prehled.querySelector('.short-description');
        // Krátký popis psaný po řádcích: řádek „Doplněk stravy“ (druh výrobku) jde do řádku nad názvem,
        // první další řádek je hlavní claim, ostatní řádky jsou benefity v odrážkách.
        var radky = kratky && !kratky.children.length
            ? kratky.textContent.split(/\r?\n/).map(function (r) { return r.replace(/[ \t]+/g, ' ').trim(); }).filter(Boolean)
            : [];
        var autor = null;
        if (radky.length >= 3) {
            var DRUH = /^(doplněk stravy|výživový doplnok|suplement diety|nahrungsergänzungsmittel|биологически активная добавка к пище|supliment alimentar|étrend-kiegészítő|complément alimentaire|integratore alimentare|complemento alimenticio|food supplement|kosmetický přípravek|kozmetický prípravok|kosmetyk|kosmetisches mittel|косметическое средство|produs cosmetic|kozmetikai termék|produit cosmétique|prodotto cosmetico|producto cosmético|cosmetic product)\.?$/i;
            var bezPevnych = function (r) { return r.replace(/\u00a0/g, ' '); };
            var druh = radky.filter(function (r) { return DRUH.test(bezPevnych(r)); })[0];
            radky = radky.filter(function (r) { return !DRUH.test(bezPevnych(r)); });
            // řádek „Vyvinul …“ (autor výrobku) se zobrazí pod claimem jako řádek důvěry
            var AUTOR = /^(vyvinul[ai]?|vyvinuli|vyvinuto|developed by|formulated by|opracował[a]?|entwickelt von|разработал[а]?|dezvoltat de|kifejlesztette:?|développé par|sviluppato da|desarrollado por|sukūrė)\s/i;
            autor = radky.filter(function (r) { return AUTOR.test(bezPevnych(r)); })[0];
            radky = radky.filter(function (r) { return !AUTOR.test(bezPevnych(r)); });
            var meta = prehled.querySelector('.fm-product-meta-line');
            if (druh && meta && !meta.querySelector('.fw-druh')) {
                var d = document.createElement('span');
                d.className = 'fw-druh';
                d.textContent = druh.replace(/\.$/, '') + ' · ';
                meta.insertBefore(d, meta.firstChild);
            }
            // 1.100.0: výrobce ve vlastním prvku, aby se řádek na mobilu lámal jen za „·“ (ne „WORLD / S.R.O.“)
            if (meta && !meta.querySelector('.fw-vyrobce')) {
                var texty = [].slice.call(meta.childNodes).filter(function (n) { return n.nodeType === 3 && n.textContent.trim(); });
                if (texty.length) {
                    var v = document.createElement('span');
                    v.className = 'fw-vyrobce';
                    v.textContent = texty.map(function (n) { return n.textContent.trim(); }).join(' ');
                    texty.forEach(function (n) { meta.removeChild(n); });
                    meta.appendChild(v);
                }
            }
            kratky.textContent = '';
            var claim = document.createElement('p');
            claim.className = 'fw-claim';
            claim.textContent = radky[0];
            kratky.appendChild(claim);
            // řádek důvěry hned pod hlavním claimem
            if (autor) {
                var au = document.createElement('div');
                au.className = 'fw-autor';
                au.textContent = autor.replace(/\.$/, '');
                kratky.appendChild(au);
            }
            var seznam = document.createElement('ul');
            seznam.className = 'fw-body';
            radky.slice(1).forEach(function (r) {
                var li = document.createElement('li');
                li.textContent = r.replace(/\.$/, '');
                seznam.appendChild(li);
            });
            // benefity jsou vlastní blok, aby šly na mobilu zařadit až pod tlačítko Koupit
            var benefity = document.createElement('div');
            benefity.className = 'fw-benefity';
            benefity.appendChild(seznam);
            kratky.parentNode.insertBefore(benefity, kratky.nextSibling);
            // akce je u ceny a na štítku fotky, v řádku nad názvem se neopakuje
            if (meta) Array.prototype.forEach.call(meta.childNodes, function (u) {
                if (u.nodeType === 3) u.nodeValue = u.nodeValue.replace(/\s*·\s*(akce|akcia|sale|offer)\s*\d\s*\+\s*\d/i, '');
            });
        } else if (kratky && !kratky.children.length) {
            // pevné mezery ( ) zůstávají, dělí se jen na běžné mezeře za koncem věty
            var vety = kratky.textContent.replace(/[ \t\r\n]+/g, ' ').trim()
                .replace(/([.!?])[ ]+(?=[A-ZÁČĎÉĚÍĽŇÓŘŠŤÚŮÝŽ])/g, '$1\n').split('\n');
            if (vety.length >= 3 && vety.every(function (v) { return v.length >= 12; })) {
                var ul = document.createElement('ul');
                ul.className = 'fw-body';
                vety.forEach(function (v) {
                    var li = document.createElement('li');
                    li.textContent = v.replace(/\.$/, '');
                    ul.appendChild(li);
                });
                kratky.textContent = '';
                kratky.appendChild(ul);
            }
        }

        var sloz = najdi(harmonika, START);
        if (sloz && kratky) {
            var odkaz = document.createElement('a');
            odkaz.className = 'fw-cele-slozeni';
            odkaz.href = '#';
            odkaz.textContent = T.slozeni;
            odkaz.addEventListener('click', function (e) {
                e.preventDefault();
                sloz.open = true;
                sloz.scrollIntoView({ behavior: 'smooth', block: 'start' });
            });
            // odkaz patří hned pod benefity, bez nich pod krátký popis
            var pred = prehled.querySelector('.fw-benefity') || kratky;
            pred.parentNode.insertBefore(odkaz, pred.nextSibling);
        }

        var kosik = prehled.querySelector('.add-to-cart');
        if (kosik) {
            var dor = document.createElement('div');
            dor.className = 'fw-doruceni';
            [T.doruceni, T.vraceni].forEach(function (t) {
                var s = document.createElement('span');
                s.textContent = t;
                dor.appendChild(s);
            });
            kosik.parentNode.insertBefore(dor, kosik.nextSibling);
        }

        // cena za dávku: hmotnost obsahu a velikost dávky musí být ve stejné jednotce a dát celé číslo
        var vse = (prehled.textContent + ' ' + harmonika.textContent).replace(/ /g, ' ');
        var obsah = vse.match(/(?:hmotnost obsahu|hmotnosť obsahu|objem|net weight|net volume|masa zawartości|masa netto|nettofüllmenge|füllmenge|масса нетто|cantitate netă|nettó tömeg|poids net|volume net|peso netto|peso neto|contenido neto)\s*:?\s*(\d+(?:[.,]\d+)?)\s*(g|ml)\b/i);
        var davka = vse.match(/(?:1 dávce|1 dávke|jedné dávce|jednej dávke|per serving|1 serving|porcji|portion|порции|doză|adagban|dose|dosis)\s*\((\d+(?:[.,]\d+)?)\s*(g|ml)\)/i);
        var cenaEl = prehled.querySelector('.product-price [class*="price-value"]');
        if (obsah && davka && cenaEl && obsah[2].toLowerCase() === davka[2].toLowerCase()) {
            var pocet = parseFloat(obsah[1].replace(',', '.')) / parseFloat(davka[1].replace(',', '.'));
            if (pocet >= 2 && pocet <= 500 && Math.abs(pocet - Math.round(pocet)) < 0.05) {
                pocet = Math.round(pocet);
                var radek = document.createElement('div');
                radek.className = 'fw-davka';
                cenaEl.closest('.prices').appendChild(radek);
                var prepocet = function () {
                    var cena = naCislo(cenaEl.textContent);
                    radek.textContent = cena ? pocet + ' ' + T.davek + ' · ' + cenaText(cenaEl.textContent, cena / pocet) + ' ' + T.zaDavku : '';
                };
                prepocet();
                if (window.MutationObserver) new MutationObserver(prepocet).observe(cenaEl, { childList: true, characterData: true, subtree: true });
            }
        }
    }

    /* Obrazový blok „co je uvnitř“: v popisu produktu je jako <section class="fw-slozky" data-nadpis="…">
       s položkami <figure><img><figcaption><strong>název</strong><span>text</span></figcaption></figure>.
       Šablona ho z popisu vyjme a zobrazí pod harmonikou jako řadu karet s nadpisem. */
    function slozky(popis, harmonika) {
        var blok = popis.querySelector('.fw-slozky');
        if (!blok || blok.dataset.fwHotovo) return;
        blok.dataset.fwHotovo = '1';
        var mrizka = document.createElement('div');
        mrizka.className = 'fw-slozky__mrizka';
        Array.prototype.slice.call(blok.querySelectorAll('figure')).forEach(function (f) { mrizka.appendChild(f); });
        blok.textContent = '';
        var nadpis = blok.getAttribute('data-nadpis');
        if (nadpis) {
            var h = document.createElement('h2');
            h.className = 'fw-slozky__nadpis';
            h.textContent = nadpis;
            blok.appendChild(h);
        }
        blok.appendChild(mrizka);
        blok.classList.add('fw-slozky--karty');
        harmonika.parentNode.insertBefore(blok, harmonika.nextSibling);
    }

    function setup() {
        if (hotovo) return true;
        var harmonika = document.querySelector('.product-details-page .fm-accordions');
        var popis = harmonika && harmonika.querySelector('.fm-accordion .full-description');
        if (!popis) return false;
        hotovo = true;
        slozky(popis, harmonika);
        dorVr(harmonika);
        var popisPolozka = popis.closest('.fm-accordion');
        // Popis produktu je vždy rozbalený a nejde sbalit, titulek slouží jen jako nadpis
        if (popisPolozka) {
            popisPolozka.open = true;
            popisPolozka.classList.add('fw-vzdy-otevreno');
            var titulek = popisPolozka.querySelector('summary');
            if (titulek) {
                titulek.addEventListener('click', function (e) { e.preventDefault(); });
                titulek.setAttribute('tabindex', '-1');
            }
        }
        var za = popisPolozka;
        sekce(popis).forEach(function (s) {
            var det = document.createElement('details');
            det.className = 'fm-accordion fw-akordeon';
            var sum = document.createElement('summary');
            sum.className = 'fm-accordion-summary';
            sum.textContent = s.titulek;
            var obal = document.createElement('div');
            obal.className = 'fm-accordion-content';
            var text = document.createElement('div');
            text.className = 'full-description';
            var nadpisu = s.uzly.filter(function (u) { return u.tagName === 'H3'; }).length;
            s.uzly.forEach(function (uzel) {
                // u jedné části se nadpis uvnitř neopakuje (je titulkem položky), u sloučeného složení zůstanou podnadpisy
                if (nadpisu === 1 && uzel.tagName === 'H3') return;
                if (uzel.tagName === 'H3') uzel.removeAttribute('style');
                text.appendChild(uzel);
            });
            s.uzly.forEach(function (uzel) { if (uzel.parentNode === popis) popis.removeChild(uzel); });
            obal.appendChild(text);
            det.appendChild(sum);
            det.appendChild(obal);
            za.parentNode.insertBefore(det, za.nextSibling);
            za = det;
        });
        usporadat(harmonika);
        nahore(harmonika);
        return true;
    }

    function start() {
        if (setup()) return;
        // harmoniku šablona skládá skriptem, počkat na ni
        var pokusy = 0;
        var t = setInterval(function () { if (setup() || ++pokusy > 40) clearInterval(t); }, 100);
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();

/* Detail produktu: rozmístění akčních prvků podle toho, kdy je zákazník potřebuje.
   - akce 3+1: jeden řádek mezi cenou a tlačítkem Koupit (mění počet kusů),
   - doprava zdarma: součást řádku s doručením pod tlačítkem, bez ukazatele průběhu,
   - dárek: na počítači karta s milníky pod galerií, na mobilu sbalený řádek pod doručením
     (klepnutím se milníky rozbalí); po vložení do košíku se stav dárku připíše do oznámení.
   Pluginy své bloky vkládají samy a některé až po načtení (dárek přes AJAX), proto se rozmisťují průběžně. */
(function () {
    var MOBIL = window.matchMedia('(max-width: 768px)');
    var SIROKE = window.matchMedia('(min-width: 1200px)');
    // 1.102.1: tablet (769–1024 px) má jeden sloupec jako mobil, dárek je proto ve stejném místě jako na mobilu
    var TABLET = window.matchMedia('(min-width: 769px) and (max-width: 1024px)');
    var casovac = null;

    function akce(prehled) {
        var tpo = document.querySelector('.product-details-page .tpo-widget');
        if (tpo && tpo.parentNode !== prehled) prehled.appendChild(tpo);
    }

    /* Doprava zdarma: dokud zbývá částka, je pod tlačítkem Koupit výrazný rámeček s částkou
       a ukazatelem postupu. Po dosažení zůstane jen krátká zpráva v řádku s doručením. */
    var KAMION = '<svg viewBox="0 0 24 24" width="22" height="22" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="1" y="3" width="15" height="13" rx="1"/><path d="M16 8h4l3 5v4h-7V8z"/><circle cx="5.5" cy="18.5" r="2.5"/><circle cx="18.5" cy="18.5" r="2.5"/></svg>';

    var KAMION_MALY = '<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="1" y="3" width="15" height="13" rx="1"/><path d="M16 8h4l3 5v4h-7V8z"/><circle cx="5.5" cy="18.5" r="2.5"/><circle cx="18.5" cy="18.5" r="2.5"/></svg>';

    var FAJFKA = '<svg viewBox="0 0 24 24" width="22" height="22" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12"/></svg>';

    function doprava(prehled) {
        var fsp = document.querySelector('.product-details-page .fsp-widget');
        var radek = prehled.querySelector('.fw-doruceni');
        if (!fsp || !radek) return;
        fsp.classList.add('fw-skryto');
        var zdroj = fsp.querySelector('.fsp-text > span:last-child');
        var text = zdroj ? zdroj.innerHTML.trim() : '';
        var span = radek.querySelector('.fw-doruceni__doprava');
        var box = prehled.querySelector('.fw-doprava-box');
        var pruh = fsp.querySelector('.fsp-fill');
        var hotovo = !!fsp.querySelector('.fsp-icon--ok') || (pruh && parseFloat(pruh.getAttribute('data-pct')) >= 100);
        /* zpráva je vždy ve výrazném rámečku pod tlačítkem Koupit: dokud částka zbývá, s ukazatelem
           postupu, po dosažení jako plný zelený rámeček se zatržítkem */
        if (span) span.parentNode.removeChild(span);
        var plovouci = document.querySelector('.fm-sticky-cta');
        var radekCta = plovouci && plovouci.querySelector('.fw-sticky-doprava');
        if (!text) {
            if (box) box.parentNode.removeChild(box);
            if (radekCta) radekCta.parentNode.removeChild(radekCta);
            return;
        }
        if (!box) {
            box = document.createElement('div');
            box.className = 'fw-doprava-box';
            box.setAttribute('role', 'status');
            box.innerHTML = '<span class="fw-doprava-box__ikona"></span><div class="fw-doprava-box__telo"><div class="fw-doprava-box__text"></div><div class="fw-doprava-box__pruh"><i></i></div></div>';
        }
        /* 1.96.0: doprava zdarma je nízký řádek uvnitř bílé nákupní karty pod množstvím a Koupit;
           bez nákupní karty (zakázané tlačítko) zůstává nad řádkem s doručením */
        var karta = prehled.querySelector('.add-to-cart-panel');
        if (karta) { if (box.parentNode !== karta || box.nextElementSibling) karta.appendChild(box); }
        else if (box.nextElementSibling !== radek) radek.parentNode.insertBefore(box, radek);
        box.classList.toggle('fw-doprava-box--v-karte', !!karta);
        /* 1.96.0: na mobilu je stav dopravy i nad plovoucím tlačítkem Koupit (jen dokud částka zbývá) */
        if (plovouci) {
            if (hotovo) { if (radekCta) radekCta.parentNode.removeChild(radekCta); }
            else {
                if (!radekCta) {
                    radekCta = document.createElement('div');
                    radekCta.className = 'fw-sticky-doprava';
                    plovouci.insertBefore(radekCta, plovouci.firstChild);
                }
                var obsah = KAMION_MALY + '<span>' + text + '</span>';
                if (radekCta.innerHTML !== obsah) radekCta.innerHTML = obsah;
            }
        }
        var stav = hotovo ? 'hotovo' : 'ceka';
        if (box.dataset.fwStav !== stav) {
            box.dataset.fwStav = stav;
            box.classList.toggle('fw-doprava-box--hotovo', hotovo);
            box.querySelector('.fw-doprava-box__ikona').innerHTML = hotovo ? FAJFKA : KAMION;
        }
        var t = box.querySelector('.fw-doprava-box__text');
        if (t.innerHTML !== text) t.innerHTML = text;
        var pct = pruh ? Math.max(4, Math.min(100, parseFloat(pruh.getAttribute('data-pct')) || 0)) : 0;
        box.querySelector('.fw-doprava-box__pruh i').style.width = (hotovo ? 100 : pct) + '%';
    }

    function darek(prehled) {
        var g = document.querySelector('.product-details-page .fm-gift-banner');
        if (!g) return;
        // 1.85.0: na počítači (od 769 px) je dárek v levém sloupci pod piktogramy vlastností produktu,
        // když na stránce jsou; jinak v přehledu pod řádkem s doručením a vrácením. Na mobilu je vždy
        // v přehledu sbalený do jednoho řádku (rozbalí se klepnutím).
        // 1.92.0: na širokém okně (od 1200 px) je dárek dlouhý pruh na 70 % šířky pod horní částí
        // produktu: ikona, text a úrovně dárků v jednom řádku. Užší počítač: pod piktogramy.
        var horni = prehled.closest('.product-essential');
        if (SIROKE.matches && horni && horni.parentNode) {
            if (g.previousElementSibling !== horni) horni.parentNode.insertBefore(g, horni.nextSibling);
            g.classList.add('fw-darek--stranka');
            g.classList.remove('fw-darek--pod-pikto');
            g.classList.add('fw-darek--pruh', 'fw-darek');
            return darekKlik(g);
        }
        // 1.102.1: na tabletu (jeden sloupec) ne pod piktogramy, ale v přehledu pod doručením a vrácením jako na mobilu
        var pikto = !MOBIL.matches && !TABLET.matches && document.querySelector('.product-details-page .gallery .fm-pikto');
        if (pikto) {
            if (g.previousElementSibling !== pikto) pikto.parentNode.insertBefore(g, pikto.nextSibling);
        } else if (g.parentNode !== prehled) {
            prehled.appendChild(g);
        }
        g.classList.toggle('fw-darek--pod-pikto', !!pikto);
        if (pikto) {
            // stejné odsazení zleva jako hlavní obrázek (vlevo je proužek náhledů)
            var obr = pikto.parentNode.querySelector('.picture');
            var od = obr ? Math.max(0, Math.round(obr.getBoundingClientRect().left - pikto.parentNode.getBoundingClientRect().left)) : 0;
            g.style.setProperty('--fw-darek-odsazeni', od + 'px');
        }
        g.classList.remove('fw-darek--stranka');
        g.classList.toggle('fw-darek--pruh', !MOBIL.matches);
        g.classList.add('fw-darek');
        darekKlik(g);
    }

    function darekKlik(g) {
        if (!g.dataset.fwKlik) {
            g.dataset.fwKlik = '1';
            g.addEventListener('click', function (e) {
                if (!MOBIL.matches || (e.target.closest && e.target.closest('a'))) return;
                g.classList.toggle('fw-darek--otevreno');
            });
        }
    }

    function rozmistit() {
        var prehled = document.querySelector('.product-details-page .overview');
        if (!prehled) return;
        akce(prehled);
        doprava(prehled);
        darek(prehled);
    }

    /* 1.86.0: po přidání do košíku (Ajax, stránka se nenačítá znovu) obnovíme blok akce 3+1, aby
       ikonky ukazovaly nový stav košíku. Server ho vykresluje jen při načtení stránky, proto si
       stránku produktu stáhneme znovu a blok vyměníme. */
    var tpoZadost = 0;
    function obnovit3plus1() {
        var stary = document.querySelector('.product-details-page .tpo-widget');
        if (!stary || !window.fetch || !window.DOMParser) return;
        var cislo = ++tpoZadost;
        fetch(location.pathname + location.search, { credentials: 'same-origin', cache: 'no-store', headers: { 'X-Requested-With': 'fw-3plus1' } })
            .then(function (r) { return r.ok ? r.text() : ''; })
            .then(function (html) {
                if (!html || cislo !== tpoZadost) return;
                var novy = new DOMParser().parseFromString(html, 'text/html').querySelector('.product-details-page .tpo-widget');
                var ted = document.querySelector('.product-details-page .tpo-widget');
                if (!novy || !ted) return;
                novy.removeAttribute('data-tpo-target');
                ted.className = novy.className;
                if (ted.innerHTML !== novy.innerHTML) ted.innerHTML = novy.innerHTML;
            })
            .catch(function () {});
    }

    // stav dárku do oznámení „Produkt byl přidán do košíku“
    function oznameni() {
        var bar = document.getElementById('bar-notification');
        if (!bar || !window.MutationObserver) return;
        new MutationObserver(function (zmeny) {
            zmeny.forEach(function (z) {
                Array.prototype.forEach.call(z.addedNodes, function (uzel) {
                    if (!uzel.classList || !uzel.classList.contains('success')) return;
                    // 1.141.4: jen oznámení o košíku (odkaz na košík); recenze, oblíbené a jiná
                    // úspěšná oznámení nedostanou stav dárku ani obnovu bloku 3+1
                    if (!uzel.querySelector('a[href*="/cart"]')) return;
                    obnovit3plus1();
                    // plugin dárku se po vložení do košíku přepočítává o chvíli později: počkáme na nový stav
                    // (nejdéle 3 s) a po dobu 6 s ho v oznámení držíme aktuální
                    var puvodni = (document.querySelector('.product-details-page .fm-gift-banner-callout') || {}).innerHTML;
                    var zacatek = Date.now();
                    var hlidac = setInterval(function () {
                        var uplynulo = Date.now() - zacatek;
                        if (!uzel.parentNode || uplynulo > 6000) { clearInterval(hlidac); return; }
                        var stav = document.querySelector('.product-details-page .fm-gift-banner-callout');
                        if (!stav || !stav.textContent.trim()) return;
                        if (stav.innerHTML === puvodni && uplynulo < 3000) return;
                        var p = uzel.querySelector('.fw-toast-darek');
                        if (!p) {
                            p = document.createElement('p');
                            p.className = 'fw-toast-darek';
                            (uzel.querySelector('.content') || uzel).appendChild(p);
                        }
                        if (p.innerHTML !== stav.innerHTML) p.innerHTML = stav.innerHTML;
                    }, 250);
                });
            });
        }).observe(bar, { childList: true });
    }

    function start() {
        var stranka = document.querySelector('.product-details-page');
        if (!stranka) return;
        rozmistit();
        oznameni();
        if (window.MutationObserver) {
            new MutationObserver(function () {
                clearTimeout(casovac);
                casovac = setTimeout(rozmistit, 80);
            }).observe(stranka, { childList: true, subtree: true, characterData: true });
        }
        if (MOBIL.addEventListener) MOBIL.addEventListener('change', rozmistit);
        if (SIROKE.addEventListener) SIROKE.addEventListener('change', rozmistit);
        if (TABLET.addEventListener) TABLET.addEventListener('change', rozmistit);
        // plovoucí tlačítko Koupit vzniká až po načtení stránky (mimo pozorovaný blok)
        setTimeout(rozmistit, 1200);
        window.addEventListener('load', function () { setTimeout(rozmistit, 300); });
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();

/* Ceny: „Stará cena“ je doporučená maloobchodní cena (DMOC), „Cena“ je „Vaše cena“.
   Vysvětlivka zkratky DMOC je v patičce na všech stránkách. */
(function () {
    var TEXTY = {
        cs: { dmoc: 'Doporučená maloobchodní cena (DMOC):', cena: 'Vaše cena:', pozn: 'DMOC je doporučená maloobchodní cena stanovená společností Fermatigo World s.r.o.' },
        sk: { dmoc: 'Odporúčaná maloobchodná cena (DMOC):', cena: 'Vaša cena:', pozn: 'DMOC je odporúčaná maloobchodná cena stanovená spoločnosťou Fermatigo World s.r.o.' },
        en: { dmoc: 'Recommended retail price (RRP):', cena: 'Your price:', pozn: 'RRP is the recommended retail price set by Fermatigo World s.r.o.' }
    };
    var T = TEXTY[(document.documentElement.lang || 'cs').slice(0, 2).toLowerCase()] || fwTM(TEXTY.cs);

    function start() {
        var stara = document.querySelector('.product-details-page .prices .old-product-price');
        if (stara) {
            var popisek = stara.querySelector('span');
            if (popisek) popisek.textContent = T.dmoc;
            stara.classList.add('fw-dmoc');
        }
        var cena = document.querySelector('.product-details-page .prices .product-price label');
        if (cena) cena.textContent = T.cena;
        var paticka = document.querySelector('.footer-lower .footer-info') || document.querySelector('.footer-lower');
        if (paticka && !paticka.querySelector('.fw-dmoc-pozn')) {
            var p = document.createElement('span');
            p.className = 'fw-dmoc-pozn';
            p.textContent = T.pozn;
            paticka.appendChild(p);
        }
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();

/* Kategorie: úprava názvů a piktogramy (společné pro pás na úvodní stránce a výpis podkategorií).
   Výpis podkategorií má stejné karty jako pás kategorií na úvodní stránce: piktogram ze šablony
   na světlém kruhu, název a odkaz Prohlédnout. */
(function () {
    /* Názvy psané celé verzálkami převedeme na běžný zápis, „Akce 3+1“ zůstane. */
    function niceName(name) {
        if (name !== name.toUpperCase()) return name;
        var lower = name.toLowerCase();
        return lower.charAt(0).toUpperCase() + lower.slice(1);
    }

    /* Piktogramy kategorií dodává šablona (Content/images/kategorie/*.webp). Kategorie se pozná podle
       adresy nebo podle názvu souboru obrázku z administrace, bez diakritiky a bez číselné přípony.
       Kategorie, kterou šablona nezná, si nechá obrázek z administrace. */
    var PIKTOGRAMY = [
        [/^akce/, 'akce'], [/^(vzork|sample)/, 'vzorky'], [/^pro-zeny|^for-women/, 'pro-zeny'], [/^pohyb/, 'pohyb'],
        [/^detox/, 'detox'], [/^zazivani|^traveni/, 'zazivani'], [/^imunit/, 'imunita'], [/^test/, 'testy'],
        [/^mocove/, 'mocove-cesty'], [/^pece-o-pejsky|^pejsci|^psi/, 'pece-o-pejsky'], [/^parfem/, 'parfemy'],
        [/^dutina/, 'dutina-ustni'], [/^kosmetik/, 'kosmetika'], [/^pokozka/, 'pokozka-vlasy-nehty'],
        [/^psychick/, 'psychicka-pohoda'], [/^kurz/, 'kurzy'], [/^merch/, 'merchandising']
    ];

    function bezDiakritiky(t) {
        try { t = decodeURIComponent(t); } catch (e) { }
        return t.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');
    }

    function piktogram(c) {
        if (!window.fmThemeName) return null;
        var soubor = (c.src || '').split('/').pop().replace(/^\d+_/, '').replace(/_\d+\.\w+$/, '');
        var klice = [bezDiakritiky((c.href || '').replace(/^.*\//, '')), bezDiakritiky(soubor)];
        for (var k = 0; k < klice.length; k++)
            for (var i = 0; i < PIKTOGRAMY.length; i++)
                if (PIKTOGRAMY[i][0].test(klice[k])) return '/Themes/' + window.fmThemeName + '/Content/images/kategorie/' + PIKTOGRAMY[i][1] + '.webp';
        return null;
    }

    window.fwKat = { niceName: niceName, piktogram: piktogram };

    var JAZYK = (document.documentElement.lang || 'cs').slice(0, 2).toLowerCase();
    var ODKAZ = fwT('Prohlédnout');

    function podkategorie() {
        var grid = document.querySelector('.sub-category-grid .item-grid');
        if (!grid || grid.dataset.fwPk) return;
        grid.dataset.fwPk = '1';
        var box = document.createElement('div');
        box.className = 'fw-pk';
        grid.querySelectorAll('.item-box').forEach(function (polozka) {
            var a = polozka.querySelector('.title a');
            var img = polozka.querySelector('.picture img');
            if (!a) return;
            var c = { href: a.getAttribute('href'), src: img ? img.getAttribute('src') : '' };
            var pikto = piktogram(c);
            var karta = document.createElement('a');
            karta.className = 'fw-pk__item';
            karta.href = c.href;
            if (pikto || c.src) {
                var ikona = document.createElement('span');
                ikona.className = 'fw-kv__ikona' + (pikto ? ' fw-kv__ikona--pikto' : '');
                var obr = document.createElement('img');
                obr.src = pikto || c.src;
                // kdyby soubor v šabloně chyběl, vrátí se obrázek z administrace
                if (pikto && c.src) obr.onerror = function () { obr.onerror = null; ikona.classList.remove('fw-kv__ikona--pikto'); obr.src = c.src; };
                obr.alt = '';
                obr.loading = 'lazy';
                ikona.appendChild(obr);
                karta.appendChild(ikona);
            }
            var nazev = document.createElement('span');
            nazev.className = 'fw-pk__nazev';
            nazev.textContent = niceName(a.textContent.trim());
            karta.appendChild(nazev);
            var odkaz = document.createElement('span');
            odkaz.className = 'fw-pk__odkaz';
            odkaz.textContent = ODKAZ;
            karta.appendChild(odkaz);
            box.appendChild(karta);
        });
        if (box.children.length) grid.parentNode.replaceChild(box, grid);
    }

    /* Boční blok Kategorie: místo hlavních kategorií ukazuje podkategorie té položky hlavního menu,
       která jich má nejvíc (kategorie KATEGORIE). Seznam se bere z hlavního menu, které je na každé
       stránce. Bez takové položky v menu zůstává blok beze změny. */
    function cesta(href) {
        var p = (href || '').replace(/^https?:\/\/[^/]+/, '').replace(/[?#].*$/, '');
        try { p = decodeURIComponent(p); } catch (e) { }
        return p.replace(/\/+$/, '').toLowerCase();
    }

    function bocniKategorie() {
        var seznam = document.querySelector('.block-category-navigation .list');
        if (!seznam || seznam.dataset.fwBok) return;
        var nej = null;
        document.querySelectorAll('.menu__item.menu-dropdown').forEach(function (d) {
            var odkazy = d.querySelectorAll('.menu__list-view a.menu__link');
            if (!nej || odkazy.length > nej.length) nej = odkazy;
        });
        if (!nej || nej.length < 3) return;
        seznam.dataset.fwBok = '1';
        var tady = cesta(location.pathname);
        var videt = {};
        seznam.textContent = '';
        Array.prototype.forEach.call(nej, function (o) {
            var href = o.getAttribute('href');
            var klic = cesta(href);
            if (!href || videt[klic]) return;
            videt[klic] = 1;
            var li = document.createElement('li');
            li.className = klic === tady ? 'active last' : 'inactive';
            var a = document.createElement('a');
            a.href = href;
            a.textContent = o.textContent.trim();
            li.appendChild(a);
            seznam.appendChild(li);
        });
    }

    function start() { podkategorie(); bocniKategorie(); }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();

/* Vynucený tmavý režim prohlížeče (Edge na iPadu a iPhonu aj.).
   Šablona je jen světlá a hlásí to značkou color-scheme, některé prohlížeče ji ale přesto
   přebarví vlastním skriptem: pozadí ztmaví, obrázky nechají. Tmavé logo a ikony
   s průhledným pozadím pak nejsou vidět. Tady poznáme, že pozadí stránky opravdu ztmavlo,
   a označíme <html> třídou fw-tmave; styly pak logo a ikony zesvětlí. */
(function () {
    function tmava(barva) {
        var m = /rgba?\(\s*(\d+)[,\s]+(\d+)[,\s]+(\d+)(?:[,\s\/]+([\d.]+))?/.exec(barva || '');
        if (!m || (m[4] !== undefined && parseFloat(m[4]) < 0.5)) return null;   // průhledné = nevíme
        return (0.2126 * m[1] + 0.7152 * m[2] + 0.0722 * m[3]) / 255 < 0.4;
    }
    function zkontroluj() {
        var root = document.documentElement;
        if (!document.body) return;
        /* zkušební prvek s bílým pozadím ve stylu: kdo přebarvuje stránku, přebarví i ten */
        var sonda = document.createElement('div');
        sonda.className = 'fw-sonda-pozadi';
        document.body.appendChild(sonda);
        var a = tmava(getComputedStyle(sonda).backgroundColor);
        document.body.removeChild(sonda);
        var b = tmava(getComputedStyle(document.body).backgroundColor);
        var menu = document.querySelector('.header-menu, .header');
        var c = menu ? tmava(getComputedStyle(menu).backgroundColor) : null;
        var je = a === true || b === true || c === true;
        root.classList.toggle('fw-tmave', je);
    }
    function start() {
        zkontroluj();
        /* přebarvovací skripty prohlížeče nabíhají se zpožděním */
        [300, 1000, 2500, 5000].forEach(function (t) { setTimeout(zkontroluj, t); });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
    window.addEventListener('load', zkontroluj);
})();

/* Oko u polí s heslem (od 1.73.0): klepnutím se heslo ukáže nebo zase skryje.
   Platí pro registraci, přihlášení, změnu i obnovu hesla a pokladnu. */
(function () {
    var OKO = '<svg viewBox="0 0 24 24" width="20" height="20" aria-hidden="true"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"/><circle cx="12" cy="12" r="3" fill="none" stroke="currentColor" stroke-width="1.8"/></svg>';
    var SKRYT = '<svg viewBox="0 0 24 24" width="20" height="20" aria-hidden="true"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"/><circle cx="12" cy="12" r="3" fill="none" stroke="currentColor" stroke-width="1.8"/><path d="M4 20 20 4" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/></svg>';
    function t(s) { return typeof window.fwT === 'function' ? window.fwT(s) : s; }
    function pripoj(inp) {
        if (inp.getAttribute('data-fw-oko')) return;
        inp.setAttribute('data-fw-oko', '1');
        var obal = document.createElement('span');
        obal.className = 'fw-heslo';
        inp.parentNode.insertBefore(obal, inp);
        obal.appendChild(inp);
        var b = document.createElement('button');
        b.type = 'button';
        b.className = 'fw-heslo-oko';
        function stav(videt) {
            inp.type = videt ? 'text' : 'password';
            b.innerHTML = videt ? SKRYT : OKO;
            var l = t(videt ? 'Skrýt heslo' : 'Zobrazit heslo');
            b.setAttribute('aria-label', l);
            b.title = l;
            b.setAttribute('aria-pressed', videt ? 'true' : 'false');
        }
        b.addEventListener('mousedown', function (e) { e.preventDefault(); });
        b.addEventListener('click', function () {
            var poz = inp.selectionStart;
            stav(inp.type === 'password');
            inp.focus();
            try { if (poz != null) inp.setSelectionRange(poz, poz); } catch (e) {}
        });
        /* před odesláním formuláře heslo vždy zase skryjeme, ať ho prohlížeč neuloží jako text */
        if (inp.form) inp.form.addEventListener('submit', function () { stav(false); });
        stav(false);
        obal.appendChild(b);
    }
    function start() {
        var pole = document.querySelectorAll('input[type="password"]');
        for (var i = 0; i < pole.length; i++) pripoj(pole[i]);
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();

/* 1.90.0: povinné textové pole u produktu (např. „Číslo testu“ u doobjednávek synbiotik na míru).
   Dokud zákazník povinné textové pole nevyplní, je tlačítko Koupit (i plovoucí na mobilu) zašedlé;
   klepnutí na něj přesune k poli. Vyplnění navíc kontroluje i server (atribut je povinný). */
(function () {
    var TEXTY = {
        cs: ['Vyplňte pole „{0}“, potom můžete produkt koupit.', 'Hotovo, produkt můžete koupit.'],
        sk: ['Vyplňte pole „{0}“, potom môžete produkt kúpiť.', 'Hotovo, produkt môžete kúpiť.'],
        en: ['Fill in “{0}” to buy this product.', 'Done, you can buy this product now.'],
        lt: ['Užpildykite laukelį „{0}“ ir galėsite pirkti šį produktą.', 'Atlikta, dabar galite pirkti šį produktą.']
    };
    function texty() {
        var l = (document.documentElement.lang || 'cs').slice(0, 2).toLowerCase();
        return TEXTY[l] || TEXTY.en;
    }
    function start() {
        var stranka = document.querySelector('.product-details-page');
        if (!stranka) return;
        var pole = [];
        stranka.querySelectorAll('.attributes dd input.textbox, .attributes dd textarea').forEach(function (inp) {
            var dd = inp.closest('dd'), dt = dd && dd.previousElementSibling;
            if (!dt || !dt.querySelector('.required')) return;
            var stitek = (dt.querySelector('.text-prompt') || dt).textContent.trim();
            var nap = document.createElement('p');
            nap.className = 'fw-povinne-napoveda';
            nap.setAttribute('aria-live', 'polite');
            nap.id = (inp.id || 'fw-pole') + '-napoveda';
            // 1.92.1: nápověda „Vyplňte pole…“ se nezobrazuje (stačí popis vlastnosti a zašedlé Koupit);
            // prvek zůstává mimo stránku, aby zbytek skriptu fungoval beze změny
            inp.setAttribute('required', 'required');
            inp.setAttribute('aria-required', 'true');
            var popis = dt.querySelector('.attribute-description');
            if (popis) {
                popis.id = popis.id || (inp.id || 'fw-pole') + '-popis';
                inp.setAttribute('aria-describedby', popis.id);
            }
            inp.setAttribute('autocomplete', 'off');
            // prázdný placeholder kvůli stylu prázdného pole (:placeholder-shown), nic se nezobrazí
            if (!inp.getAttribute('placeholder')) inp.setAttribute('placeholder', ' ');
            if (!inp.getAttribute('maxlength')) inp.setAttribute('maxlength', '50');
            pole.push({ inp: inp, nap: nap, stitek: stitek });
        });
        if (!pole.length) return;
        // blok s polem patří do bílé nákupní karty nad množství a Koupit (zůstává uvnitř formuláře)
        var karta = stranka.querySelector('.add-to-cart-panel');
        var blok = pole[0].inp.closest('.attributes');
        if (karta && blok && blok.parentNode !== karta) karta.insertBefore(blok, karta.firstChild);

        function chybi() {
            for (var i = 0; i < pole.length; i++) if (!pole[i].inp.value.trim()) return pole[i];
            return null;
        }
        function tlacitka() {
            return document.querySelectorAll('.product-details-page .add-to-cart-button, .fm-sticky-cta .fm-sticky-cta-btn');
        }
        function stav() {
            var t = texty(), zamceno = !!chybi();
            pole.forEach(function (p) {
                var ok = !!p.inp.value.trim();
                p.nap.textContent = ok ? t[1] : t[0].replace('{0}', p.stitek);
                p.nap.classList.toggle('fw-hotovo', ok);
                if (ok) p.inp.classList.remove('fw-chyba');
            });
            Array.prototype.forEach.call(tlacitka(), function (b) {
                b.classList.toggle('fw-zamceno', zamceno);
                b.setAttribute('aria-disabled', zamceno ? 'true' : 'false');
            });
        }
        function ukazPole(p) {
            p.inp.classList.add('fw-chyba');
            p.inp.scrollIntoView({ block: 'center', behavior: 'smooth' });
            setTimeout(function () { p.inp.focus({ preventScroll: true }); }, 250);
        }
        // klepnutí na zašedlé tlačítko produkt nepřidá, jen přesune k poli
        document.addEventListener('click', function (e) {
            var b = e.target.closest && e.target.closest('.product-details-page .add-to-cart-button, .fm-sticky-cta .fm-sticky-cta-btn');
            if (!b) return;
            var p = chybi();
            if (!p) return;
            e.preventDefault();
            e.stopImmediatePropagation();
            ukazPole(p);
        }, true);
        pole.forEach(function (p) {
            p.inp.addEventListener('input', stav);
            // Enter v poli neodešle formulář mimo Ajax; s vyplněným polem stiskne Koupit
            p.inp.addEventListener('keydown', function (e) {
                if (e.key !== 'Enter') return;
                e.preventDefault();
                var b = stranka.querySelector('.add-to-cart-button');
                if (!chybi() && b) b.click(); else ukazPole(chybi());
            });
        });
        stav();
        // plovoucí tlačítko na mobilu vzniká až po načtení
        setTimeout(stav, 600);
        setTimeout(stav, 2000);
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();

/* 1.97.0: podnázev na kartách produktů (druhý řádek pod názvem, menším písmem).
   Zdroj: plugin Fermatigo.ProductMarks 1.4.0 (atribut specifikace „Podnázev na kartě“, skrytý
   prvek .fm-podnazev-data v kartě). Když u produktu vyplněný není, šablona rozdělí název podle
   pomlčky: „FERMFOOD 900 g - jahoda a vanilka“ → název „FERMFOOD 900 g“, podnázev „jahoda a vanilka“.
   Celý název zůstává v popisku odkazu pro čtečky obrazovky. */
(function () {
    var DELENI = /^(.{2,}?)\s+[–—-]\s+(.{2,})$/;
    function zpracuj(karta) {
        if (karta.getAttribute('data-fw-podnazev')) return;
        var nadpis = karta.querySelector('.product-title');
        var odkaz = nadpis && (nadpis.querySelector('a') || nadpis);
        if (!odkaz) return;
        karta.setAttribute('data-fw-podnazev', '1');
        var data = karta.querySelector('.fm-podnazev-data');
        var text = data ? data.textContent.trim() : '';
        var cely = odkaz.textContent.replace(/\s+/g, ' ').trim();
        if (!text) {
            var m = cely.match(DELENI);
            if (!m) return;
            odkaz.textContent = m[1];
            text = m[2];
            if (odkaz.tagName === 'A') odkaz.setAttribute('aria-label', cely);
        }
        if (!text) return;
        var pod = document.createElement('div');
        pod.className = 'fw-podnazev';
        pod.textContent = text;
        nadpis.parentNode.insertBefore(pod, nadpis.nextSibling);
        karta.classList.add('fw-ma-podnazev');
    }
    function vse() {
        // karta je .product-item (uvnitř .item-box); .item-box bez .product-item bereme celý
        document.querySelectorAll('.product-item').forEach(zpracuj);
        document.querySelectorAll('.item-box').forEach(function (k) { if (!k.querySelector('.product-item')) zpracuj(k); });
    }
    var casovac = null;
    function start() {
        vse();
        if (window.MutationObserver) new MutationObserver(function () {
            clearTimeout(casovac);
            casovac = setTimeout(vse, 120);
        }).observe(document.body, { childList: true, subtree: true });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();

/* 1.98.0: vlastnosti položky (např. „Číslo testu: 12345678“) v košíku, ve shrnutí objednávky
   a v detailu objednávky jako zvýrazněný štítek: název pole menším písmem, hodnota tučně.
   nopCommerce je vypisuje jako prostý text „Název: hodnota“ oddělený <br>. */
(function () {
    var MISTA = '.order-details-page td.product .attributes, .shopping-cart-page td.product .attributes, .checkout-page td.product .attributes, .order-summary-content td.product .attributes';
    function zpracuj(blok) {
        if (blok.getAttribute('data-fw-attr')) return;
        blok.setAttribute('data-fw-attr', '1');
        var radky = [], aktualni = [];
        Array.prototype.slice.call(blok.childNodes).forEach(function (n) {
            if (n.nodeName === 'BR') { radky.push(aktualni); aktualni = []; }
            else aktualni.push(n);
        });
        radky.push(aktualni);
        radky.forEach(function (uzly) {
            var text = uzly.map(function (n) { return n.nodeType === 3 ? n.textContent : ''; }).join('').replace(/\s+/g, ' ').trim();
            var jenText = uzly.every(function (n) { return n.nodeType === 3; });
            var m = text.match(/^([^:]{1,60}):\s*(.+)$/);
            if (!jenText || !m) return;
            var stitek = document.createElement('span');
            stitek.className = 'fw-attr';
            var k = document.createElement('span');
            k.className = 'fw-attr__k';
            k.textContent = m[1];
            var v = document.createElement('strong');
            v.className = 'fw-attr__v';
            v.textContent = m[2];
            stitek.appendChild(k);
            stitek.appendChild(v);
            blok.insertBefore(stitek, uzly[0]);
            uzly.forEach(function (n) { n.parentNode.removeChild(n); });
        });
        Array.prototype.slice.call(blok.querySelectorAll(':scope > br')).forEach(function (br) { br.parentNode.removeChild(br); });
        blok.classList.add('fw-attrs');
    }
    function vse() { document.querySelectorAll(MISTA).forEach(zpracuj); }
    var casovac = null;
    function start() {
        vse();
        if (window.MutationObserver) new MutationObserver(function () {
            clearTimeout(casovac);
            casovac = setTimeout(vse, 120);
        }).observe(document.body, { childList: true, subtree: true });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();

/* 1.142.0: poděkování po přidání recenze. Při odeslání formuláře recenze si poznamenáme čas
   (sessionStorage); když se po odeslání načte stránka se zeleným oznámením o úspěchu
   a bez chyby ve formuláři, ukážeme okno s poděkováním. Zpráva serveru (např. že recenze se zobrazí po
   schválení) je v okně jako drobný text. Zelené oznámení vpravo nahoře v tu chvíli schováme. */
(function () {
    var KLIC = 'fwRecenzeOdeslana';
    function t(s) { return typeof window.fwT === 'function' ? window.fwT(s) : s; }
    function ulozit() { try { sessionStorage.setItem(KLIC, String(Date.now())); } catch (e) {} }
    document.addEventListener('submit', function (e) {
        var f = e.target;
        if (f && f.getAttribute && /productreviews/i.test(f.getAttribute('action') || '')) ulozit();
    }, true);
    function okno(zprava) {
        if (document.querySelector('.fw-dekujeme')) return;
        var o = document.createElement('div');
        o.className = 'fw-dekujeme';
        o.setAttribute('role', 'dialog');
        o.setAttribute('aria-modal', 'true');
        o.setAttribute('aria-labelledby', 'fw-dekujeme-nadpis');
        o.innerHTML =
            '<div class="fw-dekujeme__karta">' +
            '<button type="button" class="fw-dekujeme__zavrit" aria-label=""></button>' +
            '<div class="fw-dekujeme__ikona" aria-hidden="true"><svg viewBox="0 0 24 24" fill="currentColor"><path d="M12 2.25l2.94 5.95 6.57.95-4.75 4.63 1.12 6.54L12 17.27l-5.88 3.05 1.12-6.54L2.5 9.15l6.56-.95L12 2.25z"/></svg></div>' +
            '<h2 class="fw-dekujeme__nadpis" id="fw-dekujeme-nadpis"></h2>' +
            '<p class="fw-dekujeme__text"></p>' +
            '<div class="fw-dekujeme__podpis"><img class="fw-dekujeme__foto" src="/images/uploaded/petr_lq.webp" alt="" width="48" height="48"><span><strong>RNDr. Petr Ryšávka, Ph.D.</strong><span class="fw-dekujeme__tym"></span></span></div>' +
            '<p class="fw-dekujeme__pozn"></p>' +
            '<button type="button" class="fw-dekujeme__tlacitko"></button>' +
            '</div>';
        o.querySelector('.fw-dekujeme__zavrit').setAttribute('aria-label', t('Zavřít'));
        o.querySelector('.fw-dekujeme__zavrit').textContent = '×';
        o.querySelector('.fw-dekujeme__nadpis').textContent = t('Děkujeme za Vaše hodnocení!');
        o.querySelector('.fw-dekujeme__text').textContent = t('Moc si vážíme, že jste se podělili o svou zkušenost. Vaše hodnocení pomůže ostatním s výběrem.');
        o.querySelector('.fw-dekujeme__tym').textContent = t('a tým Fermatigo World');
        var foto = o.querySelector('.fw-dekujeme__foto');
        foto.addEventListener('error', function () { foto.parentNode.removeChild(foto); });
        var pozn = o.querySelector('.fw-dekujeme__pozn');
        if (zprava) pozn.textContent = zprava; else pozn.parentNode.removeChild(pozn);
        o.querySelector('.fw-dekujeme__tlacitko').textContent = t('Pokračovat v nákupu');
        var predtim = document.activeElement;
        function zavrit() {
            o.classList.remove('fw-dekujeme--videt');
            document.removeEventListener('keydown', klavesa);
            setTimeout(function () { if (o.parentNode) o.parentNode.removeChild(o); }, 250);
            if (predtim && predtim.focus) try { predtim.focus(); } catch (e) {}
        }
        function klavesa(e) { if (e.key === 'Escape') zavrit(); }
        o.addEventListener('click', function (e) {
            if (e.target === o || e.target.closest('.fw-dekujeme__zavrit, .fw-dekujeme__tlacitko')) zavrit();
        });
        document.addEventListener('keydown', klavesa);
        document.body.appendChild(o);
        requestAnimationFrame(function () { o.classList.add('fw-dekujeme--videt'); });
        o.querySelector('.fw-dekujeme__tlacitko').focus();
        // zelené oznámení se stejnou zprávou je v tu chvíli zbytečné
        [0, 300, 900].forEach(function (ms) {
            setTimeout(function () {
                document.querySelectorAll('.fm-toast-host .fm-toast').forEach(function (el) { if (el.parentNode) el.parentNode.removeChild(el); });
            }, ms);
        });
    }
    function start() {
        var cas = 0;
        try { cas = parseInt(sessionStorage.getItem(KLIC) || '0', 10); } catch (e) {}
        if (!cas) return;
        try { sessionStorage.removeItem(KLIC); } catch (e) {}
        if (Date.now() - cas > 120000) return;
        // 1.142.1: ve 4.80 se po úspěšném odeslání stránka produktu načte znovu a potvrzení přijde
        // jako zelené oznámení (#bar-notification). Při chybě se vrátí formulář s chybami.
        var chyba = document.querySelector('.write-review .message-error, .write-review .field-validation-error, .product-reviews .validation-summary-errors');
        if (chyba && chyba.textContent.trim()) return;
        var pokusy = 0;
        (function cekej() {
            var obsah = document.querySelector('#bar-notification .content');
            var text = obsah ? obsah.textContent.replace(/\s+/g, ' ').trim() : '';
            if (text) {
                if (document.querySelector('#bar-notification .success, #bar-notification.success')) okno(text);
                return;
            }
            if (++pokusy < 10) { setTimeout(cekej, 150); return; }
            okno('');
        })();
    }
    window.fwUkazDekujeme = okno; // pro ruční vyzkoušení v konzoli
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();

/* 1.143.0: recenze na detailu produktu sbalené. Zobrazí se první 3, tlačítko „Zobrazit další
   hodnocení (N)“ přidá po 5 dalších. Dlouhý text recenze (přes 280 znaků) je zkrácený na 4 řádky
   s odkazem „Číst dál“ / „Sbalit“. Délka se počítá ze znaků, protože recenze bývají ve sbalené
   záložce a výšku textu tam nejde změřit. */
(function () {
    var PRVNI = 3, DALSI = 5, DLOUHY = 280;
    function t(s) { return typeof window.fwT === 'function' ? window.fwT(s) : s; }
    function zkratit(item) {
        var tb = item.querySelector('.review-text .text-body') || item.querySelector('.text-body');
        if (!tb || tb.dataset.fwZkraceno) return;
        tb.dataset.fwZkraceno = '1';
        if ((tb.textContent || '').replace(/\s+/g, ' ').trim().length <= DLOUHY) return;
        tb.classList.add('fw-recenze-text');
        var b = document.createElement('button');
        b.type = 'button';
        b.className = 'fw-recenze-cist';
        b.setAttribute('aria-expanded', 'false');
        b.textContent = t('Číst dál');
        b.addEventListener('click', function () {
            var cela = tb.classList.toggle('fw-recenze-text--cela');
            b.textContent = cela ? t('Sbalit') : t('Číst dál');
            b.setAttribute('aria-expanded', cela ? 'true' : 'false');
        });
        tb.parentNode.insertBefore(b, tb.nextSibling);
    }
    // text, který se do 4 řádků vejde, odkaz „Číst dál“ nepotřebuje (měří se jen viditelné recenze)
    function prepocitat(root) {
        Array.prototype.forEach.call((root || document).querySelectorAll('.product-reviews .fw-recenze-text:not(.fw-recenze-text--cela)'), function (tb) {
            if (!tb.clientHeight) return;
            if (tb.scrollHeight <= tb.clientHeight + 2) {
                tb.classList.remove('fw-recenze-text');
                var b = tb.nextSibling;
                if (b && b.classList && b.classList.contains('fw-recenze-cist')) b.parentNode.removeChild(b);
            }
        });
    }
    function sbalit(list) {
        if (list.dataset.fwSbaleno) return;
        list.dataset.fwSbaleno = '1';
        var polozky = Array.prototype.slice.call(list.querySelectorAll('.product-review-item'));
        polozky.forEach(zkratit);
        if (polozky.length <= PRVNI) return;
        polozky.slice(PRVNI).forEach(function (p) { p.classList.add('fw-recenze-skryta'); });
        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'fw-recenze-dalsi';
        function popisek() {
            var zbyva = list.querySelectorAll('.fw-recenze-skryta').length;
            if (!zbyva) { if (btn.parentNode) btn.parentNode.removeChild(btn); return; }
            btn.textContent = t('Zobrazit další hodnocení ({0})').replace('{0}', zbyva);
        }
        btn.addEventListener('click', function () {
            var skryte = Array.prototype.slice.call(list.querySelectorAll('.fw-recenze-skryta'), 0, DALSI);
            skryte.forEach(function (p) { p.classList.remove('fw-recenze-skryta'); p.classList.add('fw-recenze-nova'); });
            popisek();
            requestAnimationFrame(function () { prepocitat(list); });
            if (skryte[0]) { var f = skryte[0].querySelector('.review-title'); if (f) { f.setAttribute('tabindex', '-1'); f.focus({ preventScroll: true }); } }
        });
        list.appendChild(btn);
        popisek();
    }
    function start() {
        Array.prototype.forEach.call(document.querySelectorAll('.product-reviews .product-review-list'), sbalit);
        requestAnimationFrame(function () { prepocitat(); });
        // recenze bývají ve sbalené záložce: přepočítat po jejím otevření a po změně šířky
        document.addEventListener('toggle', function (e) { if (e.target && e.target.open) setTimeout(function () { prepocitat(e.target); }, 30); }, true);
        window.addEventListener('resize', function () { prepocitat(); });
    }
    window.fwSbalitRecenze = start; // pro ruční vyzkoušení v konzoli
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();

/* Našeptávač vyhledávání (1.153.1): jQuery UI vkládá seznam návrhů do .search-box uvnitř hlavičky.
   .header a .header-lower mají overflow: hidden, takže na počítači se seznam ořízl a nebyl vidět.
   Seznam proto přesuneme do <body> (volba appendTo) a dáme mu z-index nad hlavičku. */
(function () {
    function presunout(input) {
        var $ = window.jQuery;
        if (!$ || !$.fn.autocomplete || !input) return;
        var $i = $(input);
        if (!$i.data('ui-autocomplete') || $i.data('fwAcBody')) return;
        $i.autocomplete('option', 'appendTo', 'body');
        $i.data('fwAcBody', 1);
    }
    function vse() { Array.prototype.forEach.call(document.querySelectorAll('.ui-autocomplete-input'), presunout); }
    var st = document.createElement('style');
    st.textContent = 'body>.ui-autocomplete{z-index:10050!important}';
    document.head.appendChild(st);
    /* inicializace našeptávače běží v patičce stránky, proto ještě při prvním kliknutí do pole */
    document.addEventListener('focusin', function (e) {
        if (e.target && e.target.classList && e.target.classList.contains('ui-autocomplete-input')) presunout(e.target);
    });
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', vse);
    else vse();
    window.addEventListener('load', vse);
})();

/* 1.0.61: štítek s hodnotou PV bodů vpravo dole na fotce produktu v katalogu (kategorie, vyhledávání,
   úvodní stránka, související produkty). Zapíná se v nastavení akce 3+1 (2.8.0) volbou
   „Štítek PV na fotce v katalogu“ (window.fmPvStitek). Hodnota: řádek „Hodnota PV bodů: N PV“
   od pluginu s PV body od IT v kartě (ten se pak v kartě skryje), jinak zkušební PV
   Fermatigo.Pv.Demo.<Id produktu> (window.fmPvKatalog). Na stránce produktu zůstává kolečko u názvu. */
(function () {
    var VZOR = /^\s*(\d[\d\s .,]*)\s*PV\s*$/i;
    function zpracuj(karta) {
        if (karta.getAttribute('data-fw-pv-stitek')) return;
        var obrazek = karta.querySelector('.picture');
        if (!obrazek) return;
        karta.setAttribute('data-fw-pv-stitek', '1');
        /* 1.0.63: PV.Points z pluginu Hierix od IT (data-fw-pv z _ProductBox) má přednost */
        var pvIt = (karta.getAttribute('data-fw-pv') || '').trim();
        var cislo = pvIt || null, popisek = '';
        karta.querySelectorAll('span.value').forEach(function (v) {
            var m = VZOR.exec(v.textContent);
            if (!m || v.closest('.prices, .product-price, .fw-pv-stitek') || v.classList.contains('fw-pv-zdroj')) return;
            if (cislo !== null && popisek) return;
            if (cislo === null) cislo = m[1].trim();
            v.classList.add('fw-pv-zdroj');
            var l = v.previousElementSibling;
            if (l && l.matches('span.label')) {
                popisek = l.textContent.replace(/[:\s]+$/, '').trim();
                l.classList.add('fw-pv-zdroj');
            }
        });
        if (cislo === null) {
            var nosic = karta.closest('[data-productid]');
            var id = nosic ? nosic.getAttribute('data-productid') : null;
            var demo = id && window.fmPvKatalog ? window.fmPvKatalog[id] : null;
            if (demo && /^\d+$/.test(String(demo).trim())) cislo = String(demo).trim();
        }
        if (cislo === null) return;
        popisek = popisek || (typeof window.fwT === 'function' ? window.fwT('Hodnota PV bodů') : 'Hodnota PV bodů');
        var s = document.createElement('span');
        s.className = 'fw-pv-stitek';
        s.setAttribute('role', 'img');
        s.setAttribute('aria-label', popisek + ': ' + cislo + ' PV');
        s.title = popisek + ': ' + cislo + ' PV';
        var c = document.createElement('strong');
        c.textContent = cislo;
        var j = document.createElement('span');
        j.textContent = 'PV';
        s.appendChild(c);
        s.appendChild(j);
        obrazek.appendChild(s);
        karta.classList.add('fw-ma-pv-stitek');
    }
    function vse() {
        document.querySelectorAll('.product-item').forEach(zpracuj);
    }
    var casovac = null;
    function start() {
        // přepínač nastavuje Head.cshtml, svazek skriptů se ale může načíst dřív, proto až tady
        if (!window.fmPvStitek) return;
        vse();
        if (window.MutationObserver) new MutationObserver(function () {
            clearTimeout(casovac);
            casovac = setTimeout(vse, 120);
        }).observe(document.body, { childList: true, subtree: true });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();

/* 1.0.65: v detailu hotové objednávky (Moje objednávky, tisk) vypisuje plugin od IT řádek
   „Hodnota PV bodů: N PV“ i s kusy zdarma z akce 3+1. Dosadíme hodnotu uloženou k objednávce
   (PV.Total od Hierixu, už bez kusů zdarma, window.fmPvObjednavka z Head.cshtml), stejnou jako v košíku a e-mailu. */
(function () {
    function uprav() {
        if (typeof window.fmPvObjednavka !== 'number') return;
        var text = String(window.fmPvObjednavka).replace('.', ',') + ' PV';
        document.querySelectorAll('.order-details-page .cart-total-right, .order-details-page .total-info td:last-child').forEach(function (td) {
            if (!/^\s*\d[\d\s.,]*\s*PV\s*$/i.test(td.textContent || '')) return;
            var cil = td.querySelector('.value-summary') || td.querySelector('span') || td;
            if (cil.textContent !== text) cil.textContent = text;
        });
    }
    /* 1.0.67: když objednávka nemá PV.Total uložené (Head ho nenašel), spočítá je plugin akce 3+1
       z položek objednávky (PV.Points produktů minus kusy zdarma), adresa /plugins/tpo/pv-objednavka/{id} */
    function nacist() {
        if (typeof window.fmPvObjednavka === 'number' || !document.querySelector('.order-details-page')) return;
        var m = location.pathname.match(/orderdetails\/(?:print\/)?(\d+)/i);
        if (!m || !window.fetch) return;
        fetch('/plugins/tpo/pv-objednavka/' + m[1], { credentials: 'same-origin', cache: 'no-store' })
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (d) { if (d && typeof d.body === 'number') { window.fmPvObjednavka = d.body; uprav(); } })
            .catch(function () {});
    }
    function start() { uprav(); nacist(); }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start); else start();
    window.addEventListener('load', uprav);
})();
