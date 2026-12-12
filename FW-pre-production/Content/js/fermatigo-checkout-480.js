/* Fermatigo — pokladna 4.80: jedna adresa pro doručení i fakturaci.
   nopCommerce se ptá nejdřív na fakturační adresu a zaškrtávátkem
   „Doručit na stejnou adresu“ (ShipToSameAddress) krok doručovací adresy
   přeskočí. Zákazník ale přemýšlí obráceně: zadá, kam se má doručit,
   a fakturační adresu řeší jen výjimečně. Skript proto:
   - skryje původní zaškrtávátko a místo něj ukáže obrácené
     „Fakturační adresa se liší od doručovací“ (hodnoty drží v synchronu,
     server dostává původní ShipToSameAddress beze změny),
   - pojmenuje 1. krok „Doručovací adresa“, nebo „Fakturační adresa“,
     když se liší,
   - při shodné adrese označí seznam kroků třídou fm-same-address; CSS pak
     krok „Adresa pro doručení“ v ukazateli postupu skryje (o krok méně)
     a kroky se přečíslují průběžně,
   - dovolí pokračovat s osobním odběrem, i když není žádná doručovací
     metoda (viz patchPickupValidation).
   Pokladna část HTML po krocích znovu načítá AJAXem, proto se vše
   obnovuje přes MutationObserver. */
(function () {
    var DIFF_ID = 'fm-billing-differs';

    function original() { return document.getElementById('ShipToSameAddress'); }

    function update() {
        var steps = document.getElementById('checkout-steps');
        var orig = original();
        if (!steps || !orig) return;
        var same = orig.checked;
        steps.classList.toggle('fm-same-address', same);

        var title = document.querySelector('#opc-billing .step-title .title');
        var wanted = same ? fwT('Fermatigo.Theme.DeliveryAddress') : fwT('Fermatigo.Theme.BillingAddress');
        if (title && title.textContent.trim() !== wanted) title.textContent = wanted;

        var label = document.querySelector('#opc-billing .select-billing-address > label');
        var wantedLabel = same
            ? fwT('Fermatigo.Theme.SelectAddressFromAddressBook')
            : fwT('Fermatigo.Theme.SelectBillingAddressFromAddress');
        if (label && label.textContent.trim() !== wantedLabel) label.textContent = wantedLabel;

        var diff = document.getElementById(DIFF_ID);
        if (diff && diff.checked === same) diff.checked = !same;

        /* čísla kroků vypisuje server napevno — po skrytí doručovací adresy
           by v ukazateli chyběla dvojka, proto se číslují průběžně */
        /* 1.0.69: při shodné adrese není „Doručovací adresa“ samostatný krok, patří ke kroku
           Způsob doručení (karta s adresou, potom karta dopravců se shrnutím adresy) */
        var sloucit = same && !!document.getElementById('opc-shipping_method');
        steps.classList.toggle('fw-adresa-v-doprave', sloucit);
        adresaVDoprave(sloucit);

        var n = 0;
        Array.prototype.forEach.call(steps.children, function (li) {
            var num = li.querySelector('.step-title .number');
            if (!num) return;
            if (same && li.id === 'opc-shipping') return;
            if (sloucit && li.id === 'opc-billing') return;
            if (li.id === 'opc-payment_info') return;
            n++;
            if (num.textContent.trim() !== String(n)) num.textContent = String(n);
        });
    }

    /* Shrnutí doručovací adresy nahoře na kartě Způsob doručení s tlačítkem Změnit.
       Text adresy se zapamatuje při Pokračovat v kroku adresy (vybraná adresa z adresáře,
       jinak vyplněný formulář). */
    var ADRESA_KEY = 'fw-doruc-adresa';
    function zapamatovatAdresu() {
        var t = '';
        var sel = document.getElementById('billing-address-select');
        if (sel && sel.value && sel.offsetParent !== null) {
            t = (sel.options[sel.selectedIndex] || {}).text || '';
        } else {
            var v = function (id) { var el = document.getElementById('BillingNewAddress_' + id); return el && el.value ? el.value.trim() : ''; };
            var zeme = document.getElementById('BillingNewAddress_CountryId');
            zeme = zeme && zeme.value && zeme.value !== '0' ? (zeme.options[zeme.selectedIndex] || {}).text || '' : '';
            t = [(v('FirstName') + ' ' + v('LastName')).trim(), v('Company'), v('Address1'), (v('ZipPostalCode') + ' ' + v('City')).trim(), zeme]
                .filter(Boolean).join(', ');
        }
        try { if (t) sessionStorage.setItem(ADRESA_KEY, t.replace(/\s+/g, ' ').trim()); } catch (e) {}
    }
    function adresaVDoprave(sloucit) {
        var billing = document.getElementById('checkout-step-billing');
        var nad = billing && billing.querySelector('.fw-krok-nadpis');
        if (billing && sloucit && !nad) {
            nad = document.createElement('h2');
            nad.className = 'fw-krok-nadpis';
            nad.textContent = fwT('Fermatigo.Theme.DeliveryAddress');
            billing.insertBefore(nad, billing.firstChild);
        } else if (nad && !sloucit) nad.remove();

        var doprava = document.getElementById('checkout-step-shipping-method');
        if (!doprava) return;
        var box = doprava.querySelector('.fw-doruc-adresa');
        var text = null;
        try { text = sessionStorage.getItem(ADRESA_KEY); } catch (e) {}
        if (!sloucit || !text) { if (box) box.remove(); return; }
        if (!box) {
            box = document.createElement('div');
            box.className = 'fw-doruc-adresa';
            box.innerHTML = '<div class="fw-doruc-adresa__text"><span class="fw-doruc-adresa__popis"></span><strong></strong></div>'
                + '<button type="button" class="fw-doruc-adresa__zmenit"></button>';
            box.querySelector('.fw-doruc-adresa__popis').textContent = fwT('Fermatigo.Theme.DeliveryAddress');
            var b = box.querySelector('button');
            b.textContent = fwT('Fermatigo.Theme.Change');
            b.addEventListener('click', function () {
                if (window.Checkout && typeof Checkout.gotoSection === 'function') Checkout.gotoSection('billing');
            });
            doprava.insertBefore(box, doprava.firstChild);
        }
        var s = box.querySelector('strong');
        if (s.textContent !== text) s.textContent = text;
    }

    function enhance() {
        var orig = original();
        if (!orig) return;
        var row = orig.closest('.selector') || orig.parentNode;
        if (!row.classList.contains('fm-original-same-address')) {
            row.classList.add('fm-original-same-address');
            var p = document.createElement('p');
            p.className = 'selector fm-billing-differs';
            p.innerHTML = '<input type="checkbox" id="' + DIFF_ID + '" />' +
                          '<label for="' + DIFF_ID + '">' + fwT('Fermatigo.Theme.BillingAddressDifferentFromDelivery') + '</label>';
            row.parentNode.insertBefore(p, row.nextSibling);
            var cb = p.querySelector('input');
            cb.checked = !orig.checked;
            cb.addEventListener('change', function () {
                orig.checked = !cb.checked;
                if (window.jQuery) window.jQuery(orig).trigger('change');
                else orig.dispatchEvent(new Event('change', { bubbles: true }));
                update();
            });
            orig.addEventListener('change', update);
        }
        update();
    }

    /* Osobní odběr bez doručovací metody: ShippingMethod.validate ve 4.80
       vždy vyžaduje zvolenou volbu „shippingoption“, i když zákazník vybral
       osobní odběr (pole PickupInStore). Je-li osobní odběr jedinou možností
       (skryté PickupInStore=True) nebo zaškrtnutý, kontrola projde — server
       takový výběr zpracuje správně. Jinak se chová původní kontrola. */
    function patchPickupValidation() {
        var sm = window.ShippingMethod;
        if (!sm || typeof sm.validate !== 'function' || sm.fmPickupPatched) return;
        var original = sm.validate;
        sm.validate = function () {
            var p = document.querySelector('#co-shipping-method-form [name="PickupInStore"]');
            if (p && (p.type === 'checkbox' ? p.checked : String(p.value).toLowerCase() === 'true')) return true;
            return original.apply(this, arguments);
        };
        sm.fmPickupPatched = true;
    }

    /* Krok „Informace o platbě“ (od 1.169.0): v ukazateli postupu je skrytý
       (CSS) a přeskakuje se. Platby s přesměrováním (ComGate, Stripe) ani
       převod v něm nic nevyplňují, platební brána se otevře až po potvrzení
       objednávky (standardní PostProcessPayment nopCommerce). Když krok
       nemá žádné pole k vyplnění, rovnou se uloží; pokud ho platební metoda
       potřebuje (např. formulář karty), zůstane zobrazený. Při návratu
       z Kontroly objednávky tlačítkem Zpět se jde rovnou na Způsob platby. */
    var lastActive = null;
    function activeStep() {
        var li = document.querySelector('#checkout-steps > li.active');
        return li ? li.id : null;
    }
    function hasFields(box) {
        var els = box.querySelectorAll('input, select, textarea, iframe');
        for (var i = 0; i < els.length; i++) {
            var el = els[i];
            if (el.type === 'hidden') continue;
            if (el.offsetParent === null && el.getClientRects().length === 0) continue;
            return true;
        }
        return false;
    }
    function skipPaymentInfo() {
        var now = activeStep();
        var prev = lastActive;
        lastActive = now;
        var box = document.getElementById('checkout-payment-info-load');
        if (!box) return;
        if (now !== 'opc-payment_info') {
            if (now === 'opc-payment_method') delete box.dataset.fwSkipped;
            return;
        }
        if (hasFields(box)) return;
        if (prev === 'opc-confirm_order' && window.Checkout && typeof Checkout.gotoSection === 'function') {
            Checkout.gotoSection('payment_method');
            return;
        }
        if (box.dataset.fwSkipped) return;
        box.dataset.fwSkipped = '1';
        if (window.PaymentInfo && typeof PaymentInfo.save === 'function') PaymentInfo.save();
    }

    function init() {
        if (!document.getElementById('checkout-steps')) return;
        /* Pokračovat v kroku adresy: zapamatovat text adresy pro kartu Způsob doručení */
        document.addEventListener('click', function (e) {
            var b = e.target && e.target.closest && e.target.closest('#opc-billing button, #opc-billing input[type="button"]');
            if (b && /next-step|continue|save/i.test((b.className || '') + ' ' + (b.getAttribute('onclick') || ''))) zapamatovatAdresu();
        }, true);
        patchPickupValidation();
        window.addEventListener('load', patchPickupValidation);
        enhance();
        var pending = false;
        new MutationObserver(function () {
            if (pending) return;
            pending = true;
            setTimeout(function () { pending = false; patchPickupValidation(); enhance(); skipPaymentInfo(); }, 50);
        }).observe(document.getElementById('checkout-steps'), { childList: true, subtree: true, attributes: true, attributeFilter: ['class'] });
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
})();

/* PV body v košíku (od 1.74.0, přepočet od 1.75.0). Zaškrtávátko .fw-cart-pv v košíku vykresluje
   šablona OrderSummary. Po změně pošleme volbu jednorázovou cookie fw_pv_cmd, šablona ji uloží
   do atributu zákazníka UseRewardPointsDuringCheckout (stejný jako v pokladně) a souhrn ceny
   načteme znovu. Volbu si navíc pamatujeme (sessionStorage) a v pokladně ji předvyplníme do
   pole #UseRewardPoints, protože krok Způsob platby ji jinak přepíše podle svého zaškrtávátka. */
(function () {
    var KEY = 'fw_pv_body';
    function t(s) { return typeof window.fwT === 'function' ? window.fwT(s) : s; }
    function get() { try { return sessionStorage.getItem(KEY); } catch (e) { return null; } }
    function set(v) { try { sessionStorage.setItem(KEY, v ? '1' : '0'); } catch (e) {} }

    function cookie(v) {
        document.cookie = 'fw_pv_cmd=' + (v === null ? '; max-age=0' : v + '; max-age=120') + '; path=/; SameSite=Lax';
    }

    /* Po přepnutí se volba uloží na serveru (cookie fw_pv_cmd přečte šablona košíku)
       a košík se načte znovu na stejném místě stránky. Celou stránku načítáme proto,
       aby souhrn znovu prošly i ostatní úpravy šablony (Celkem, doprava, slevový kód).
       Načítáme ji jako GET, i když košík přišel z formuláře (jinak by prohlížeč
       nabízel odeslat formulář znovu). */
    var SCROLL = 'fw_pv_scroll';
    function prepocitat(cb) {
        var box = cb.closest('.fw-pv');
        cookie(cb.checked ? '1' : '0');
        if (box) { box.classList.add('fw-pv--nacitam'); box.classList.toggle('fw-pv--on', cb.checked); }
        /* Pamatujeme si, kde na obrazovce karta byla, a po načtení na ni stránku
           posuneme. Pevná pozice stránky by na mobilu nestačila, výška se při
           načítání obrázků a karuselů ještě mění. */
        var top = box ? Math.round(box.getBoundingClientRect().top) : 0;
        try { sessionStorage.setItem(SCROLL, String(top)); } catch (e) {}
        location.replace(location.pathname + location.search);
    }
    function obnovitPozici() {
        var top = null;
        try { top = sessionStorage.getItem(SCROLL); sessionStorage.removeItem(SCROLL); } catch (e) {}
        cookie(null);
        if (top === null) return;
        top = +top || 0;
        function srovnat() {
            var box = document.querySelector('.fw-pv');
            if (box) window.scrollBy(0, Math.round(box.getBoundingClientRect().top) - top);
        }
        if ('scrollRestoration' in history) history.scrollRestoration = 'manual';
        srovnat();
        requestAnimationFrame(srovnat);
        window.addEventListener('load', function () { srovnat(); setTimeout(srovnat, 300); });
        setTimeout(srovnat, 600);
        var konec = Date.now() + 1500;
        function stop() { konec = 0; }
        window.addEventListener('touchstart', stop, { once: true, passive: true });
        window.addEventListener('wheel', stop, { once: true, passive: true });
        (function hlidat() { if (Date.now() < konec) { srovnat(); setTimeout(hlidat, 150); } })();
        var cb = document.getElementById('UseRewardPointsCart');
        if (cb) cb.focus({ preventScroll: true });
    }

    /* Texty karty vykresluje server česky; tady je přeložíme. Předloha může mít
       zástupné znaky {0}, {1}, … a hodnoty jsou v data-fw-a oddělené svislítkem. */
    function prelozit(box) {
        box.querySelectorAll('[data-fw-t]').forEach(function (el) {
            var txt = t(el.getAttribute('data-fw-t'));
            var args = (el.getAttribute('data-fw-a') || '').split('|');
            if (!args[0]) { el.textContent = txt; return; }
            /* 1.0.74: tučně jsou hodnoty uvedené v data-fw-b (částky), jinak poslední */
            var tucne = (el.getAttribute('data-fw-b') || String(args.length - 1)).split(',');
            /* Hodnoty vkládáme jako uzly, poslední (částka) tučně a nezalomitelně. */
            el.textContent = '';
            txt.split(/(\{\d\})/).forEach(function (cast) {
                var m = cast.match(/^\{(\d)\}$/);
                if (!m) { if (cast) el.appendChild(document.createTextNode(cast)); return; }
                var v = args[+m[1]] !== undefined ? args[+m[1]] : cast;
                if (tucne.indexOf(m[1]) >= 0) {
                    var b = document.createElement('strong');
                    b.className = 'fw-pv-castka';
                    b.textContent = v;
                    el.appendChild(b);
                } else el.appendChild(document.createTextNode(v));
            });
            if (el.classList.contains('fw-pv-popis')) uhladit(el);
        });
    }

    /* 1.0.86: uhlazený popis karty PV. Částka i s „(100 PV)“ stojí na vlastním
       řádku pod popiskem, takže se nic neodtrhne a text je zarovnaný. */
    function uhladit(el) {
        el.normalize();
        el.querySelectorAll('strong.fw-pv-castka').forEach(function (b) {
            var span = document.createElement('span');
            span.className = 'fw-pv-hodnota';
            b.parentNode.insertBefore(span, b);
            span.appendChild(b);
            var za = span.nextSibling;
            if (za && za.nodeType === 3) {
                var m = za.nodeValue.match(/^\s*\((\d[\d\s\u00a0]*?)\s*(PV)\)\.?/);
                if (m) {
                    var pv = document.createElement('span');
                    pv.className = 'fw-pv-body';
                    pv.textContent = '(' + m[1].replace(/\s/g, '\u00a0') + '\u00a0' + m[2] + ')';
                    span.appendChild(document.createTextNode(' '));
                    span.appendChild(pv);
                    za.nodeValue = za.nodeValue.slice(m[0].length).replace(/^\s+/, '');
                }
            }
            var pred = span.previousSibling;
            if (pred && pred.nodeType === 3) pred.nodeValue = pred.nodeValue.replace(/\s+$/, '');
        });
    }

    function kosik() {
        var cb = document.getElementById('UseRewardPointsCart');
        if (!cb || cb.getAttribute('data-fw-pv')) return;
        cb.setAttribute('data-fw-pv', '1');
        var box = cb.closest('.fw-pv');
        set(cb.checked);
        cb.addEventListener('change', function () { set(cb.checked); prepocitat(cb); });
        if (box) prelozit(box);
    }

    function pokladna() {
        var cb = document.getElementById('UseRewardPoints');
        if (!cb || cb.type !== 'checkbox' || cb.getAttribute('data-fw-pv')) return;
        cb.setAttribute('data-fw-pv', '1');
        var chci = get();
        /* click() místo checked, aby proběhly i obsluhy nopCommerce (body na celou objednávku) */
        if (chci === '1' && !cb.checked) cb.click();
        else if (chci === '0' && cb.checked) cb.click();
        cb.addEventListener('change', function () { set(cb.checked); });
    }

    function start() {
        if (document.querySelector('.fw-pv')) obnovitPozici();
        kosik();
        pokladna();
        if (document.getElementById('checkout-steps') || document.querySelector('.order-summary-content')) {
            new MutationObserver(function () { kosik(); pokladna(); })
                .observe(document.body, { childList: true, subtree: true });
        }
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();

/* 1.145.0: Pokladna, Způsob doručení a Způsob platby jako přehledné karty.
   Doprava je rozdělená na „Doručení na adresu“ a „Výdejní místo nebo box“ (podle systémového
   názvu metody a jejího názvu), každá karta má štítek dopravce v jeho barvě, cenu vpravo
   („Zdarma“ při 0) a „(doporučujeme)“ z popisu se mění na štítek. Rádio, popisy a prvky,
   které do karty vkládají pluginy dopravců (výběr výdejního místa), zůstávají na svém místě. */
(function () {
    function t(s) { return typeof window.fwT === 'function' ? window.fwT(s) : s; }
    /* výdejní místo: značky dopravců, nebo slova „výdejní místo“ ve všech jazycích (Fermatigo.Theme.Match.PickupPoint) */
    var PICKUP_ZNACKY = /(GLSPS|ParcelShop|Packeta|Z[aá]silkovna|Bal[ií]kovna|Box|PickPoint|Parcel ?Point|Paczkomat|InPost)/i;
    var PICKUP_SLOVA = fwRe('Fermatigo.Theme.Match.PickupPoint');
    var PICKUP = { test: function (t) { return PICKUP_ZNACKY.test(t) || PICKUP_SLOVA.test(t); } };
    // Packeta má v Česku značku Zásilkovna (podle země jazyka stránky, LanguageCulture cs-CZ)
    var CZ = String(window.fmZemeJazyka || '').toUpperCase() === 'CZ';
    var CARRIERS = [
        { re: /Z[aá]silkovna|Packeta/i, cls: 'packeta', txt: CZ ? 'Zásilkovna' : 'Packeta', img: function () { return CZ ? 'zasilkovna.svg' : 'packeta.svg'; } },
        { re: /GLS/i, cls: 'gls', txt: 'GLS', img: function () { return 'gls.webp'; } },
        { re: /DPD/i, cls: 'dpd', txt: 'DPD', img: function () { return 'dpd.webp'; } },
        { re: /PPL/i, cls: 'ppl', txt: 'PPL' },
        { re: /Bal[ií]kovna/i, cls: 'balikovna', txt: 'Balíkovna' },
        { re: /[CČ]esk[aá] po[sš]ta|CPost|CP\b/i, cls: 'cp', txt: 'Česká pošta' },
        { re: /InPost|Paczkomat/i, cls: 'inpost', txt: 'InPost' },
        { re: /Geis/i, cls: 'geis', txt: 'Geis' },
        { re: /Toptrans/i, cls: 'toptrans', txt: 'Toptrans' }
    ];
    /* „(doporučujeme)“ v popisu dopravy, slova ve všech jazycích: Fermatigo.Theme.Match.Recommended */
    var RECOMMEND = fwRe('Fermatigo.Theme.Match.Recommended', '\\s*\\(', '\\)\\s*');
    var ICON_HOME = '<svg viewBox="0 0 24 24" width="22" height="22" aria-hidden="true" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M3 10.5 12 4l9 6.5"/><path d="M5 9.5V20h14V9.5"/><path d="M10 20v-5h4v5"/></svg>';
    var ICON_BOX = '<svg viewBox="0 0 24 24" width="22" height="22" aria-hidden="true" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="4" width="18" height="16" rx="2"/><path d="M3 10h18M9 4v16M15 4v16"/></svg>';

    function cenaZNazvu(label) {
        var m = (label.textContent || '').match(/^(.*?)\s*\(([^()]*\d[^()]*)\)\s*$/);
        if (!m) return null;
        return { nazev: m[1].trim(), cena: m[2].trim() };
    }
    function jeNula(cena) { return /^[^1-9]*0([.,]0+)?[^0-9]*$/.test(cena.replace(/\s/g, '')); }

    function doprava(list) {
        if (!list || list.dataset.fwShip) return;
        var items = Array.prototype.slice.call(list.children).filter(function (li) { return li.querySelector('input[name="shippingoption"]'); });
        if (!items.length) return;
        list.dataset.fwShip = '1';
        list.classList.add('fw-ship-list');
        var skupiny = { adresa: [], box: [] };
        items.forEach(function (li) {
            var input = li.querySelector('input[name="shippingoption"]');
            var label = li.querySelector('label[for="' + input.id + '"]') || li.querySelector('label');
            var popis = li.querySelector('.method-description');
            var klic = (input.value || '') + ' ' + (label ? label.textContent : '');
            var typ = PICKUP.test(klic) ? 'box' : 'adresa';
            li.classList.add('fw-ship', 'fw-ship--' + typ);
            var dop = CARRIERS.filter(function (c) { return c.re.test(klic); })[0];
            var logo = document.createElement('span');
            logo.className = 'fw-ship-logo fw-ship-logo--' + (dop ? dop.cls : 'jiny');
            logo.setAttribute('aria-hidden', 'true');
            /* Oficiální loga (Content/images/dopravci, z tiskových balíků a manuálů dopravců pro košík),
               ostatní dopravci barevný štítek s názvem, neznámý dopravce ikona. */
            if (dop && dop.img && window.fwTheme) {
                var img = document.createElement('img');
                img.src = window.fwTheme + '/Content/images/dopravci/' + dop.img();
                img.alt = dop.txt;
                img.loading = 'lazy';
                logo.classList.add('fw-ship-logo--img');
                logo.appendChild(img);
                img.addEventListener('error', function () { logo.classList.remove('fw-ship-logo--img'); logo.textContent = dop.txt; });
            }
            else if (dop) logo.textContent = dop.txt; else logo.innerHTML = typ === 'box' ? ICON_BOX : ICON_HOME;
            var name = li.querySelector('.method-name');
            /* 1.0.42: logo patří ZA popisek (vizuálně je před ním díky CSS order). Pluginy dopravců
               (Zásilkovna, GLS ParcelShop od IT) hledají popisek přes $(rádio).next('label'):
               s logem mezi rádiem a popiskem nenašly nic, nepoznaly svou dopravu a okno s výběrem
               výdejního místa se po kliknutí neotevřelo. */
            if (name && label && label.parentNode === name) name.insertBefore(logo, label.nextSibling);
            else if (name) name.appendChild(logo);
            if (label) {
                var c = cenaZNazvu(label);
                if (c) {
                    /* název metody je v nopCommerce jen jeden (česky), překlad dává slovník šablony.
                       1.0.42: původní český název zůstává v popisku skrytý, protože pluginy dopravců
                       poznávají svou dopravu podle textu popisku (v cizích jazycích by ho nenašly). */
                    var prelozeny = t(c.nazev);
                    label.textContent = '';
                    if (prelozeny !== c.nazev) {
                        var orig = document.createElement('span');
                        orig.className = 'fw-ship-orig';
                        orig.setAttribute('aria-hidden', 'true');
                        orig.textContent = c.nazev;
                        label.appendChild(orig);
                    }
                    label.appendChild(document.createTextNode(prelozeny));
                    var cena = document.createElement('span');
                    cena.className = 'fw-ship-cena' + (jeNula(c.cena) ? ' fw-ship-cena--zdarma' : '');
                    cena.textContent = jeNula(c.cena) ? t('Fermatigo.Theme.Free') : c.cena;
                    name.appendChild(cena);
                }
            }
            if (popis && RECOMMEND.test(popis.textContent)) {
                popis.textContent = popis.textContent.replace(RECOMMEND, ' ').trim();
                var b = document.createElement('span');
                b.className = 'fw-ship-doporuc';
                b.textContent = t('Fermatigo.Theme.Recommended');
                if (label) label.appendChild(b);
            }
            skupiny[typ].push(li);
        });
        /* 1.0.42: blok „Vybrané místo“ pluginů dopravců je pod celým seznamem; přesuneme ho do karty
           jeho dopravy, aby bylo vidět, ke které patří. Id zůstávají, skripty pluginů dál fungují. */
        [['packeta-widget', /Packeta|Z[aá]silkovna/i], ['glsps-widget', /GLSPS|ParcelShop/i]].forEach(function (w) {
            var blok = document.getElementById(w[0]);
            if (!blok) return;
            var cil = items.filter(function (li) { var i = li.querySelector('input[name="shippingoption"]'); return i && w[1].test(i.value || ''); })[0];
            if (!cil) return;
            blok.classList.add('fw-ship-misto');
            cil.appendChild(blok);
        });
        [['adresa', 'Fermatigo.Theme.DeliveryToAddress', ICON_HOME], ['box', 'Fermatigo.Theme.PickupPointParcelLocker', ICON_BOX]].forEach(function (g) {
            if (!skupiny[g[0]].length) return;
            var h = document.createElement('li');
            h.className = 'fw-ship-skupina';
            h.setAttribute('role', 'presentation');
            h.innerHTML = '<span class="fw-ship-skupina-ikona">' + g[2] + '</span><span class="fw-ship-skupina-text"></span>';
            h.querySelector('.fw-ship-skupina-text').textContent = t(g[1]);
            list.appendChild(h);
            skupiny[g[0]].forEach(function (li) { list.appendChild(li); });
        });
        minulaDoprava(items);
        zmenitMisto();
    }

    /* 1.0.81: přihlášenému zákazníkovi předvybere dopravu z jeho poslední objednávky
       (window.fwMinulaDoprava vypisuje Head.cshtml). Jen dokud v této návštěvě pokladny
       sám dopravu nezvolil; když minulá doprava pro tuto adresu není, nechá výběr nopCommerce. */
    var KLIC_ZVOLENA = 'fwDopravaZvolena';
    var predvyber = false;
    /* po dokončené objednávce se u další objednávky zase předvybírá */
    if (/\/checkout\/completed/i.test(location.pathname)) { try { sessionStorage.removeItem(KLIC_ZVOLENA); } catch (e) { } }
    function minulaDoprava(items) {
        var m = window.fwMinulaDoprava;
        if (!m || !m.nazev) return;
        var hodnota = function (x) { var i = x.querySelector('input[name="shippingoption"]'); return i ? (i.value || '') : ''; };
        var cil = (m.nazev + '___' + (m.sys || '')).toLowerCase();
        var podleSys = m.sys ? items.filter(function (x) { return hodnota(x).toLowerCase().split('___')[1] === m.sys.toLowerCase(); }) : [];
        var li = items.filter(function (x) { return hodnota(x).toLowerCase() === cil; })[0]
            || items.filter(function (x) { return hodnota(x).split('___')[0].toLowerCase() === m.nazev.toLowerCase(); })[0]
            || (podleSys.length === 1 ? podleSys[0] : null);
        if (!li) return;
        li.classList.add('fw-ship--minule');
        var r = li.querySelector('input[name="shippingoption"]');
        var gls = /GLSPS/i.test(r.value), pk = /Packeta/i.test(r.value);
        /* připomenutí minulého výdejního místa (Zásilkovna kód místa do objednávky neukládá,
           místo proto vybere zákazník sám, okno pluginu ho najde podle názvu) */
        if (m.misto && (gls || pk) && !li.querySelector('.fw-ship-minule-misto')) {
            var h = document.createElement('div');
            h.className = 'fw-ship-minule-misto';
            h.textContent = t('Fermatigo.Theme.LastTimeChose').replace('{0}', m.misto);
            (li.querySelector('.method-name') || li).appendChild(h);
        }
        try { if (sessionStorage.getItem(KLIC_ZVOLENA)) return; } catch (e) { }
        if (!li.classList.contains('fw-ship--box')) {
            /* change po click() hlásí prohlížeč jako skutečný, předvýběr se ale nemá brát jako volba zákazníka */
            if (!r.checked) { predvyber = true; try { r.click(); } finally { predvyber = false; } }
            return;
        }
        /* GLS výdejní místo: rádio označit bez click() (ten by hned otevřel mapu) a do bloku pluginu
           vepsat minulé místo; plugin GLS si změnu kódu sám pohlídá a místo uloží na server */
        if (gls && m.kod && m.misto) {
            var kod = document.getElementById('psGlsId1'), jm = document.getElementById('psGlsName'), w = document.getElementById('glsps-widget');
            if (!kod || !jm || !w) return;
            if ((kod.value !== undefined ? kod.value : kod.textContent).trim()) return;
            r.checked = true;
            w.style.display = 'block';
            w.setAttribute('aria-hidden', 'false');
            jm.textContent = m.misto;
            kod.textContent = m.kod;
            zmenitMisto();
        }
    }

    /* 1.0.81: v bloku „Vybrané místo“ výrazné tlačítko pro změnu výdejního místa,
       otevře okno pluginu dopravce (GLS findGlsPs, Zásilkovna openPacketaWidget) */
    function zmenitMisto() {
        [['glsps-widget', 'findGlsPs', 'psGlsName'], ['packeta-widget', 'openPacketaWidget', 'selectedPacketaPoint']].forEach(function (d) {
            var blok = document.getElementById(d[0]);
            if (!blok) return;
            var b = blok.querySelector('.fw-zmenit-misto');
            if (!b) {
                b = document.createElement('button');
                b.type = 'button';
                b.className = 'fw-zmenit-misto';
                b.addEventListener('click', function (e) {
                    e.preventDefault();
                    if (typeof window[d[1]] === 'function') window[d[1]]();
                });
                blok.appendChild(b);
            }
            var jm = document.getElementById(d[2]);
            var ma = jm && jm.textContent.trim();
            var text = t(ma ? 'Fermatigo.Theme.ChangePickupPoint' : 'Fermatigo.Theme.ChoosePickupPoint');
            if (b.textContent !== text) b.textContent = text;
        });
    }
    document.addEventListener('change', function (e) {
        if (e.isTrusted && !predvyber && e.target && e.target.name === 'shippingoption') {
            try { sessionStorage.setItem(KLIC_ZVOLENA, '1'); } catch (x) { }
        }
    }, true);

    function platba(list) {
        if (!list || list.dataset.fwPay) return;
        if (!list.querySelector('input[name="paymentmethod"]')) return;
        list.dataset.fwPay = '1';
        list.classList.add('fw-pay-list');
    }

    /* 1.0.80: celá karta dopravy i platby vybírá svou možnost, ne jen rádio a název.
       Klik do karty pošle click() na rádio (proběhnou i obsluhy nopCommerce a pluginů dopravců,
       např. okno s výběrem výdejního místa); už vybranou možnost znovu nevybírá. Odkazy, tlačítka,
       pole a blok „Vybrané místo“ uvnitř karty fungují dál po svém. */
    document.addEventListener('click', function (e) {
        var li = e.target.closest && e.target.closest('ul.fw-ship-list > li, ul.fw-pay-list > li');
        if (!li) return;
        if (e.target.closest('input, label, a, button, select, textarea, .fw-ship-misto, [role="button"]')) return;
        var r = li.querySelector('input[type="radio"]');
        if (!r || r.checked || r.disabled) return;
        if (r.name === 'shippingoption') { try { sessionStorage.setItem('fwDopravaZvolena', '1'); } catch (x) { } }
        r.click();
    });

    function projit() {
        if (document.querySelector('.fw-zmenit-misto')) zmenitMisto();
        doprava(document.querySelector('#checkout-step-shipping-method ul.method-list, .shipping-method-page ul.method-list, .shipping-method ul.method-list'));
        platba(document.querySelector('#checkout-step-payment-method ul.method-list, .payment-method-page ul.method-list, .payment-method ul.method-list'));
    }
    function start() {
        if (!document.querySelector('.opc, .checkout-page, .shipping-method-page, .payment-method-page')) return;
        projit();
        new MutationObserver(projit).observe(document.body, { childList: true, subtree: true });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();

/* 1.0.54: V Potvrzení objednávky u dopravy do výdejního místa ukážeme vybrané místo nebo box.
   Pluginy dopravců (GLS ParcelShop, Zásilkovna) mají výběr jen ve svém widgetu v kroku Doprava
   (#psGlsName, #psGlsId1, #selectedPacketaPoint), do souhrnu ho nepíšou. Vybrané místo si při
   každé změně zapamatujeme (sessionStorage) a v potvrzení ho připíšeme pod „Způsob dodání“. */
(function () {
    var KEY = 'fw_ship_misto';
    function t(s) { return typeof window.fwT === 'function' ? window.fwT(s) : s; }
    function txt(el) { return el ? (el.textContent || '').replace(/\s+/g, ' ').trim() : ''; }

    function zapamatovat() {
        var r = document.querySelector('input[name="shippingoption"]:checked');
        if (!r) return;
        var li = r.closest('li');
        var w = li && li.querySelector('.fw-ship-misto, #glsps-widget, #packeta-widget');
        var data = null;
        if (w) {
            var odkaz = w.querySelector('#psGlsName a');
            var nazev = txt(w.querySelector('#psGlsName')) || txt(w.querySelector('#selectedPacketaPoint'));
            var kod = txt(w.querySelector('#psGlsId1'));
            if (nazev) data = { metoda: (r.value || '').split('___')[0], nazev: nazev, kod: kod, odkaz: odkaz && /^https:\/\//.test(odkaz.href) ? odkaz.href : '' };
        }
        try {
            if (data) sessionStorage.setItem(KEY, JSON.stringify(data));
            else if (li) sessionStorage.removeItem(KEY);
        } catch (e) {}
        if (data || li) odeslat(data);
    }

    /* 1.0.62: vybrané místo pošleme i na server (plugin Fermatigo vzhled e-mailů 2.1.0), aby ho
       e-mail objednávky vypsal pod „Způsob dodání“ a administrace ho měla v poznámce objednávky.
       Bez pluginu adresa vrátí 404 a nic se neděje. Posílá se jen změna. */
    var posledni = null;
    function odeslat(data) {
        var obsah = data ? JSON.stringify([data.metoda, data.nazev, data.kod]) : '';
        if (obsah === posledni) return;
        posledni = obsah;
        var telo = new URLSearchParams();
        if (data) { telo.set('metoda', data.metoda || ''); telo.set('nazev', data.nazev || ''); telo.set('kod', data.kod || ''); }
        try {
            fetch('/plugins/fw-email/vydejni-misto', { method: 'POST', credentials: 'same-origin', headers: { 'X-Requested-With': 'XMLHttpRequest' }, body: telo }).catch(function () {});
        } catch (e) {}
    }

    function potvrzeni() {
        var li = document.querySelector('.shipping-method-info li.shipping-method');
        if (!li || (li.nextElementSibling && li.nextElementSibling.classList.contains('fw-ship-misto-info'))) return;
        var data = null;
        try { data = JSON.parse(sessionStorage.getItem(KEY) || 'null'); } catch (e) {}
        if (!data || !data.nazev) return;
        var metoda = txt(li.querySelector('.value'));
        if (data.metoda && metoda && metoda !== data.metoda) return;
        var n = document.createElement('li');
        n.className = 'fw-ship-misto-info';
        var lab = document.createElement('span');
        lab.className = 'label';
        lab.textContent = t('Fermatigo.Theme.PickupPoint') + ': ';
        var val = document.createElement('span');
        val.className = 'value';
        var jmeno;
        if (data.odkaz) {
            jmeno = document.createElement('a');
            jmeno.href = data.odkaz; jmeno.target = '_blank'; jmeno.rel = 'noopener';
        } else jmeno = document.createElement('strong');
        jmeno.textContent = data.nazev;
        val.appendChild(jmeno);
        if (data.kod && data.nazev.indexOf(data.kod) < 0) {
            var k = document.createElement('span');
            k.className = 'fw-ship-misto-kod';
            k.textContent = ' (' + data.kod + ')';
            val.appendChild(k);
        }
        n.appendChild(lab); n.appendChild(val);
        li.parentNode.insertBefore(n, li.nextSibling);
    }

    function projit() { zapamatovat(); potvrzeni(); }
    function start() {
        if (!document.querySelector('.opc, .checkout-page, .shipping-method-page, .confirm-order-page, .order-confirm-page')) return;
        projit();
        document.addEventListener('change', function (e) { if (e.target && e.target.name === 'shippingoption') setTimeout(zapamatovat, 0); }, true);
        new MutationObserver(projit).observe(document.body, { childList: true, subtree: true, characterData: true });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();
