/* Fermatigo — dárkové akce (free gift) ------------------------------------
   Vyčleněno z Views/Shared/Head.cshtml, kde se to nabalilo během vývoje.
   Vyžaduje plugin Fermatigo.FreeGift (endpointy /plugins/fm-freegift/*).
   Bez pluginu volání skončí na 404, vše je v try/catch — banner se prostě
   nezobrazí a zbytek webu funguje dál.

   Obsah (v původním pořadí):
     1) Fermatigo — gift widget v11
     2) fm gift title digit scale v1
     3) fm_related_title v1
     4) fm_remove_empty_boxes v1 — odstranit prazdne
     5) fm_gift_cart_refresh v4
   -------------------------------------------------------------------- */

/* Fermatigo — gift widget v11 — single-flight sync + auto-reload when DOM/backend diverge */
(function(){
    if (window.__fmGiftV11) return;
    window.__fmGiftV11 = true;
    var STATUS = '/plugins/fm-freegift/status';
    var TIERS  = '/plugins/fm-freegift/tiers';
    var SYNC   = '/plugins/fm-freegift/sync-cart';
    /* Částky ani texty tu nejsou natvrdo — chodí ze serveru přeložené a naformátované
       v měně a jazyce zákazníka (viz /plugins/fm-freegift/status). */

    var GIFT_SVG = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><polyline points="20 12 20 22 4 22 4 12"/><rect x="2" y="7" width="20" height="5" rx="1"/><line x1="12" y1="22" x2="12" y2="7"/><path d="M12 7H7.5a2.5 2.5 0 010-5C11 2 12 7 12 7z"/><path d="M12 7h4.5a2.5 2.5 0 000-5C13 2 12 7 12 7z"/></svg>';
    var CHECK_SVG = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12"/></svg>';

    /* Záložní formát, když server hodnotu nepošle (starší verze pluginu). */
    function fmtFallback(n){ try { return Math.round(n).toLocaleString(); } catch(e){ return String(Math.round(n)); } }
    /* Pozor: nepoužívat `c => ({...}[c])` — minifikátor v nopCommerce z toho udělá
       `c => {...}[c]`, což je blok, ne objekt, a celý bundle pak spadne na SyntaxError. */
    function esc(s){
        return String(s == null ? '' : s).replace(/[&<>"']/g, function(c){
            switch (c){
                case '&': return '&amp;';
                case '<': return '&lt;';
                case '>': return '&gt;';
                case '"': return '&quot;';
                default:  return '&#39;';
            }
        });
    }
    function txt(status, key, fallback){
        var t = status && status.Texts;
        var v = t && t[key];
        return (typeof v === 'string' && v.length) ? v : fallback;
    }
    /* Doplní {0}, {1} … do lokalizovaného textu. */
    function fill(template){
        var args = Array.prototype.slice.call(arguments, 1);
        return String(template).replace(/\{(\d+)\}/g, function(m, i){
            return typeof args[i] === 'undefined' ? m : args[i];
        });
    }

    /* Název dárku vždy na samostatném řádku pod textem. */
    function giftRow(info){ return '<span class="fm-gift-name-row">'+giftLink(info)+'</span>'; }
    function giftLink(info){ var l = esc(info.Label||''); return info.Url ? '<a href="'+esc(info.Url)+'" class="fm-gift-link">'+l+'</a>' : '<strong>'+l+'</strong>'; }
    async function fetchJSON(url){ try { var r=await fetch(url,{credentials:'same-origin',cache:'no-store'}); return r.ok?await r.json():null; } catch(e){ return null; } }

    var syncInFlight = false;
    async function postSync(){
        if (syncInFlight) return null;
        syncInFlight = true;
        try {
            var r = await fetch(SYNC, {credentials:'same-origin',cache:'no-store',method:'POST',headers:{'X-Requested-With':'XMLHttpRequest'}});
            return r.ok ? await r.json() : null;
        } catch(e){ return null; } finally { syncInFlight = false; }
    }

    function buildBannerHTML(status, tiers){
        if (!tiers || !tiers.length) return '';
        var subtotal = Math.max(0, status.Subtotal || 0);
        var maxThr = tiers[tiers.length - 1].Threshold;
        var fillPct = maxThr > 0 ? Math.min(100, (subtotal / maxThr) * 100) : 0;
        var checkpointsHTML = tiers.map(function(t){
            var reached = subtotal >= t.Threshold;
            var isNext = !reached && status.Next && status.Next.ProductId === t.ProductId;
            var url = '';
            if (status.Current && status.Current.ProductId === t.ProductId) url = status.Current.Url || '';
            if (status.Next    && status.Next.ProductId    === t.ProductId) url = status.Next.Url    || '';
            var iconHTML = reached ? CHECK_SVG : GIFT_SVG;
            var label = url ? '<a href="'+esc(url)+'" class="fm-gift-cp-label">'+esc(t.Label)+'</a>' : '<span class="fm-gift-cp-label">'+esc(t.Label)+'</span>';
            var pos = maxThr > 0 ? (t.Threshold / maxThr) * 100 : 0;
            var amount = t.ThresholdFormatted || fmtFallback(t.Threshold);
            return '<div class="fm-gift-cp '+(reached?'is-reached':'')+' '+(isNext?'is-next':'')+'" style="left:'+pos.toFixed(2)+'%"><div class="fm-gift-cp-marker">'+iconHTML+'</div><div class="fm-gift-cp-amount">'+esc(amount)+'</div>'+label+'</div>';
        }).join('');
        var callout;
        if (status.Next){
            var missing = '<strong>' + esc(status.MissingFormatted || fmtFallback(status.Missing || 0)) + '</strong>';
            callout = fill(txt(status, 'Missing', fwT('Fermatigo.Theme.GiftRemaining')), missing, giftRow(status.Next));
        } else if (status.Current){
            callout = fill(txt(status, 'HighestReached', fwT('Fermatigo.Theme.HaveUnlockedTopGift')), giftRow(status.Current));
        } else {
            callout = esc(txt(status, 'AddProducts', fwT('Fermatigo.Theme.AddProductsGetFirstFree')));
        }
        return '<div class="fm-gift-banner-inner"><div class="fm-gift-banner-header"><span class="fm-gift-banner-icon">'+GIFT_SVG+'</span><span class="fm-gift-banner-title">'+esc(txt(status,'BannerTitle',fwT('Fermatigo.Theme.GetGift')))+'</span></div><div class="fm-gift-banner-callout">'+callout+'</div><div class="fm-gift-timeline"><div class="fm-gift-track"><div class="fm-gift-track-fill" style="width:'+fillPct.toFixed(2)+'%"></div></div><div class="fm-gift-cps">'+checkpointsHTML+'</div></div></div>';
    }

    function insertCartBanner(html){
        var page = document.querySelector('.shopping-cart-page');
        if (!page) return;
        var host = page.querySelector('.fm-gift-banner');
        if (!host) {
            host = document.createElement('div');
            host.className = 'fm-gift-banner';
            var cart = page.querySelector('.cart, table.cart');
            if (cart && cart.parentNode) cart.parentNode.insertBefore(host, cart.nextSibling);
            else (page.querySelector('.page-body')||page).appendChild(host);
        }
        host.innerHTML = html;
    }
    function insertProductBanner(html){
        var page = document.querySelector('.product-details-page');
        if (!page) return;
        var host = page.querySelector('.fm-gift-banner');
        if (!host) {
            host = document.createElement('div');
            host.className = 'fm-gift-banner fm-gift-banner-in-product';
            var essential = page.querySelector('.product-essential');
            if (essential && essential.parentNode) essential.parentNode.insertBefore(host, essential.nextSibling);
            else (page.querySelector('.page-body')||page).appendChild(host);
        }
        host.innerHTML = html;
    }
    function removeAllWidgets(){ document.querySelectorAll('.fm-gift-widget, .fm-gift-banner').forEach(w=>w.remove()); }

    function cartHasItems(){
        var page = document.querySelector('.shopping-cart-page');
        if (!page) return false;
        return domCartItemIds().length > 0 || !!page.querySelector('table.cart tbody tr, .cart-item-row');
    }
    function domCartItemIds(){
        return [...document.querySelectorAll('input[name="removefromcart"]')].map(i=>parseInt(i.value,10)).filter(n=>!isNaN(n));
    }
    function markGiftLinesInCart(giftIds, giftBadgeText){
        giftBadgeText = giftBadgeText || window.fwT('Fermatigo.Theme.GiftBadge');
        (giftIds||[]).forEach(function(id){
            var input = document.querySelector('input[name="removefromcart"][value="'+id+'"]');
            if (!input) return;
            var row = input.closest('tr, li, .cart-item');
            if (!row || row.dataset.fmGiftMarked) return;
            row.dataset.fmGiftMarked = '1';
            row.classList.add('fm-gift-cart-line');
            /* 1.0.59: počet kusů dárku nejde měnit */
            var qty = row.querySelector('input.qty-input');
            if (qty) { qty.readOnly = true; qty.tabIndex = -1; qty.setAttribute('aria-readonly','true'); }
            var nameCell = row.querySelector('.product-name, .product a.product-name, td.product');
            if (nameCell) {
                var badge = document.createElement('span');
                badge.className = 'fm-gift-badge';
                badge.textContent = giftBadgeText;
                nameCell.appendChild(badge);
            }
        });
    }

    var lastReloadAt = 0;
    function maybeReloadForCartDiff(status){
        var wanted = new Set(status.GiftCartItemIds || []);
        var dom = new Set(domCartItemIds());
        // Cart is out of sync when: server-added gift not in DOM, OR DOM has gift-marked row not in wanted
        var missingInDom = [...wanted].some(id => !dom.has(id));
        var domMarked = [...document.querySelectorAll('.fm-gift-cart-line input[name="removefromcart"]')].map(i=>parseInt(i.value,10));
        var extraInDom = domMarked.some(id => !wanted.has(id));

        var now = new Date().getTime();
        if ((missingInDom || extraInDom) && now - lastReloadAt > 3000) {
            lastReloadAt = now;
            setTimeout(function(){ location.reload(); }, 250);
        }
    }

    async function refresh(){
        /* 1.103.1: na pokladně a po odeslání objednávky banner nikdy, v prázdném košíku taky ne */
        if (document.querySelector('.order-completed-page, .checkout-page, .opc, .order-confirm-page')) { removeAllWidgets(); return; }
        var isCart = !!document.querySelector('.shopping-cart-page');
        var isProduct = !!document.querySelector('.product-details-page');
        if (!isCart && !isProduct) return;
        if (isCart && !cartHasItems()) { removeAllWidgets(); return; }

        var status = isCart ? await postSync() : await fetchJSON(STATUS);
        if (!status) return;
        if (status.Enabled === false) { removeAllWidgets(); return; }

        /* Úrovně chodí rovnou ve /status (plugin ≥ 1.6). Starší verze je nemá,
           proto záložní dotaz na /tiers. */
        var tiers = (status.Tiers && status.Tiers.length) ? status.Tiers : await fetchJSON(TIERS);
        var html = buildBannerHTML(status, tiers);
        if (!html) return;
        if (isCart)    insertCartBanner(html);
        if (isProduct) insertProductBanner(html);

        if (isCart) {
            markGiftLinesInCart(status.GiftCartItemIds, txt(status, 'GiftBadge', window.fwT('Fermatigo.Theme.GiftBadge')));
            maybeReloadForCartDiff(status);
        }
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', refresh);
    else refresh();
    window.addEventListener('load', refresh);
    setTimeout(refresh, 800);
    setTimeout(refresh, 2000);
    /* jQuery se načítá až po tomto skriptu, takže v okamžiku spuštění ještě nemusí existovat.
       Bez pozdějšího pokusu se banner po vložení do košíku nepřepočítal (zůstal starý stav až do obnovení stránky). */
    function hookCartAjax(){
        if (!window.jQuery || window.__fmGiftAjaxHook) return !!window.__fmGiftAjaxHook;
        window.__fmGiftAjaxHook = true;
        jQuery(document).ajaxComplete(function(evt,xhr,settings){
            if (settings.url && /addproducttocart|shoppingcart|updatecart|removefromcart/i.test(settings.url)) setTimeout(refresh, 500);
        });
        return true;
    }
    if (!hookCartAjax()) {
        document.addEventListener('DOMContentLoaded', hookCartAjax);
        window.addEventListener('load', hookCartAjax);
    }
})();

/* fm gift title digit scale v1 — obalit cislice ve spanu a scale up (kompenzace kratkeho "1" glyphu) */
(function(){
    if (window.__fmDigitScale) return;
    window.__fmDigitScale = true;
    function wrap(el){
        if (!el || el.dataset.fmDigitWrapped) return;
        var raw = el.textContent;
        if (!/\d/.test(raw)) return;
        el.innerHTML = raw.replace(/(\d+)/g, '<span class="fm-digit">$1</span>');
        el.dataset.fmDigitWrapped = '1';
    }
    function apply(){
        document.querySelectorAll('.fm-gift-banner .fm-gift-banner-title').forEach(wrap);
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', apply);
    else apply();
    window.addEventListener('load', apply);
    new MutationObserver(function(m){
        for (var i=0;i<m.length;i++) if (m[i].addedNodes && m[i].addedNodes.length) { apply(); break; }
    }).observe(document.body,{childList:true,subtree:true});
})();

/* fm_related_title v1 — prepsani textu related products na "zakaznici nejvic voli" */
(function(){
    if (window.__fmRelatedTitle) return;
    window.__fmRelatedTitle = true;
    var NEW_TEXT = fwT('Fermatigo.Theme.CustomersChooseTheseProductsMost');
    /* nadpis doporučených produktů v košíku je text nopCommerce ShoppingCart.CrossSells v jazyce stránky */
    function bez(t){ return String(t || '').replace(/\s+/g, ' ').replace(/[:\s]+$/, '').trim().toLowerCase(); }
    var PUVODNI = bez(window.fwNop ? window.fwNop('ShoppingCart.CrossSells') : '');
    function replace(el){
        var t = el.textContent;
        if (!t || !PUVODNI || el.children.length > 1) return false;
        if (bez(t) === PUVODNI){
            el.textContent = NEW_TEXT;
            return true;
        }
        return false;
    }
    function scan(){
        // titles/strong/h2/h3 nejcasteji obsahuji text
        var candidates = document.querySelectorAll('.related-products-grid h2, .related-products-grid .product-grid .title, .related-products-grid .title strong, .related-products-grid .title, .product-collateral .related-products h2, section.related-products-grid .title, .related-products-grid strong');
        candidates.forEach(replace);
        // fallback: full-text scan pres headings kdyz selektor nesedi
        document.querySelectorAll('h2, h3, .title strong, .title').forEach(function(el){
            if (el.dataset.fmRelTitle) return;
            if (replace(el)) el.dataset.fmRelTitle = '1';
        });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', scan);
    else scan();
    window.addEventListener('load', scan);
    new MutationObserver(function(m){
        for (var i=0;i<m.length;i++) if (m[i].addedNodes && m[i].addedNodes.length) { scan(); break; }
    }).observe(document.body,{childList:true,subtree:true});
})();

/* fm_remove_empty_boxes v1 — odstranit prazdne dekorativni boxy (whitespace-only) z DOM */
(function(){
    if (window.__fmRemoveEmpty) return;
    window.__fmRemoveEmpty = true;
    var SELECTORS = [
        '.selected-checkout-attributes',
        '.checkout-attributes',
        '.shopping-cart-page .clear',
        '.order-summary-content > .selected-checkout-attributes'
    ];
    function purge(){
        SELECTORS.forEach(function(sel){
            document.querySelectorAll(sel).forEach(function(el){
                var txt = (el.textContent || '').replace(/\s+/g,'');
                if (txt.length === 0 && el.children.length === 0){
                    el.remove();
                }
            });
        });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', purge);
    else purge();
    window.addEventListener('load', purge);
    new MutationObserver(function(m){
        for (var i=0;i<m.length;i++) if (m[i].addedNodes && m[i].addedNodes.length) { purge(); break; }
    }).observe(document.body,{childList:true,subtree:true});
})();

/* fm_gift_cart_refresh v4 — dorovná vykreslený košík se serverem v OBOU směrech.

   Historie oprav:
   v2: přebývající dárek se poznával podle CSS třídy .fm-gift-cart-line, kterou ale přidává
       widget podle serverového seznamu dárků. Když server dárek odebere, seznam je prázdný,
       žádný řádek se neoznačí a odebraný dárek zůstal ve výpisu až do ručního F5.
   v3: porovnávalo se už podle ID řádků, ale pojistka proti zacyklení počítala VŠECHNY reloady
       v časovém okně. Dva legitimní cykly (přidat/odebrat) limit vyčerpaly a třetí nesoulad
       se pak neopravil — dárek zase zůstal viset.
   v4: pojistka je vázaná na STAV, ne na čas. Zacyklení = opakovaný reload pro tutéž dvojici
       (server, DOM), která se jím nevyřeší. Každá nová kombinace má vlastní počítadlo, takže
       uživatel může přidávat a odebírat libovolně dlouho a dorovnání funguje pokaždé.

   Záměrně se NEvyměňuje innerHTML: obsluha tlačítek množství i mazání je navázaná přes
   addEventListener a výměnou HTML by se ztratila (tlačítka by přestala fungovat).
*/
(function(){
    if (window.__fmGiftCartRefreshV4) return;
    window.__fmGiftCartRefreshV4 = true;
    // Umlč starší varianty, ať se refresh nespouští vícekrát
    window.__fmGiftCartRefresh = true;
    window.__fmGiftCartRefreshV2 = true;
    window.__fmGiftCartRefreshV3 = true;

    var STATUS    = '/plugins/fm-freegift/status';
    var GUARD_KEY = 'fmGiftReloadGuard';
    var MAX_PER_STATE = 2;   // kolikrát smíme zkusit srovnat tentýž nesoulad, než to vzdáme
    var checking = false;

    function onCartPage(){ return !!document.querySelector('.shopping-cart-page'); }

    function domIds(root){
        return [].slice.call((root || document).querySelectorAll('input[name="removefromcart"]'))
            .map(function(i){ return parseInt(i.value, 10); })
            .filter(function(n){ return !isNaN(n); })
            .sort(function(a, b){ return a - b; });
    }

    function sameIds(a, b){
        if (a.length !== b.length) return false;
        for (var i = 0; i < a.length; i++) if (a[i] !== b[i]) return false;
        return true;
    }

    /* Pojistka proti nekonečnému přenačítání.
       Klíčem je konkrétní nesoulad (co má server × co je vykresleno). Jakmile se stav změní,
       počítadlo začíná od nuly — běžné používání košíku tedy nikdy nevyčerpá limit.
       Zablokuje se jen situace, kdy reload tentýž nesoulad opakovaně nevyřeší. */
    function mayReload(signature){
        var rec = null;
        try { rec = JSON.parse(sessionStorage.getItem(GUARD_KEY) || 'null'); } catch(e){}
        if (!rec || rec.sig !== signature) rec = { sig: signature, count: 0 };
        if (rec.count >= MAX_PER_STATE) return false;
        rec.count++;
        try { sessionStorage.setItem(GUARD_KEY, JSON.stringify(rec)); } catch(e){}
        return true;
    }

    function reconcileWith(serverIds){
        var mine = domIds(document);
        if (sameIds(serverIds, mine)) return;                 // vše sedí
        var signature = serverIds.join(',') + '|' + mine.join(',');
        if (!mayReload(signature)) return;
        location.reload();
    }

    async function reconcile(status){
        if (checking || !onCartPage()) return;
        checking = true;
        try {
            // Plugin ≥ 1.5.1 posílá seznam všech řádků — porovnání bez dalšího requestu
            if (status && Object.prototype.toString.call(status.CartItemIds) === '[object Array]'){
                reconcileWith(status.CartItemIds.slice().sort(function(a, b){ return a - b; }));
                return;
            }
            // Starší plugin: porovnej proti čerstvě staženému /cart
            var r = await fetch('/cart', {credentials:'same-origin', cache:'no-store', headers:{'X-Requested-With':'XMLHttpRequest'}});
            if (!r.ok) return;
            var doc = new DOMParser().parseFromString(await r.text(), 'text/html');
            reconcileWith(domIds(doc));
        } catch(e){ /* ticho — dorovnání je best-effort */ }
        finally { checking = false; }
    }

    // Po každé odpovědi pluginu (status i sync-cart) zkontroluj soulad
    var origFetch = window.fetch;
    window.fetch = function(input){
        var url = typeof input === 'string' ? input : (input && input.url) || '';
        var isGiftEndpoint = /\/plugins\/fm-freegift\/(status|sync-cart)/.test(url);
        var p = origFetch.apply(this, arguments);
        if (isGiftEndpoint){
            p.then(function(res){
                if (!res || !res.ok) return;
                res.clone().json().then(reconcile).catch(function(){});
            }).catch(function(){});
        }
        return p;
    };

    // Kontrola po načtení košíku — nečekáme na widget
    function kick(){
        if (!onCartPage()) return;
        fetch(STATUS, {credentials:'same-origin', cache:'no-store'})
            .then(function(r){ return r.ok ? r.json() : null; })
            .then(reconcile)
            .catch(function(){});
    }
    if (document.readyState === 'loading')
        document.addEventListener('DOMContentLoaded', function(){ setTimeout(kick, 600); });
    else
        setTimeout(kick, 600);
})();

