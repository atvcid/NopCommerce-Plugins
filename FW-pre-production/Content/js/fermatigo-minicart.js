/* Fermatigo — náhled košíku pod ikonou v hlavičce

   nopCommerce už panel s obsahem košíku renderuje na každé stránce jako
   #flyout-cart, jenže v tomto tématu zůstává skrytý: sedí v .header-upper
   vedle původních textových odkazů, kdežto viditelná ikona košíku je vlastní
   prvek a.fm-cart-icon v .header-lower.

   Panel proto přesuneme přímo do <body> a pozicujeme jako `fixed` podle
   souřadnic ikony. Uvnitř hlavičky zůstat nemohl hned ze tří důvodů:
   .header-lower i .header mají overflow: hidden a ořízly by ho, hlavička
   zakládá vlastní stacking context, takže ho překrývala navigační lišta,
   a ikona sedí na úvodní stránce vlevo, kdežto v košíku vpravo — pevné
   zarovnání by ji jednou z těch dvou stran minulo.

   Protože panel není potomkem ikony, hlídáme hover na obou prvcích zvlášť
   a sdílíme jeden zavírací časovač; přejezd myší přes mezeru mezi nimi tak
   panel nezavře.

   Obsah panelu neřešíme — server ho posílá s každým načtením stránky a
   nopCommerce ho sám překresluje po AJAX přidání do košíku. */
(function () {
    if (window.__fmMiniCart) return;
    window.__fmMiniCart = true;

    var ZAVRIT_PO = 220;   /* ms — aby přejezd myší na panel stihl proběhnout */
    var MEZERA    = 12;    /* px mezi ikonou a panelem, překlenutá můstkem v CSS */
    var OKRAJ     = 12;    /* px minimální odstup od kraje okna */

    function init() {
        var ikona = document.querySelector('.header-lower a.fm-cart-icon, a.fm-cart-icon');
        var panel = document.getElementById('flyout-cart');
        if (!ikona || !panel || ikona.dataset.fmMiniCart) return;

        /* Na dotykových zařízeních hover neexistuje — tam klik vede rovnou do košíku. */
        if (!window.matchMedia('(hover: hover) and (pointer: fine)').matches) return;

        ikona.dataset.fmMiniCart = '1';
        panel.classList.add('fm-mini-cart');
        document.body.appendChild(panel);

        var casovac = null;

        function umisti() {
            var r = ikona.getBoundingClientRect();
            var sirka = panel.offsetWidth || 336;
            var maxLeft = Math.max(OKRAJ, window.innerWidth - sirka - OKRAJ);
            /* Panel drží pravou hranu u ikony, dokud se vejde do okna. */
            var left = Math.min(Math.max(OKRAJ, r.right - sirka), maxLeft);
            panel.style.top = (r.bottom + MEZERA) + 'px';
            panel.style.left = left + 'px';
            /* Špička míří na střed ikony. */
            panel.style.setProperty('--fm-sipka', Math.round(r.left + r.width / 2 - left - 6) + 'px');
        }

        function otevri() {
            clearTimeout(casovac);
            if (panel.querySelectorAll('.item').length === 0) return;   /* prázdný košík nemá co ukázat */
            panel.classList.add('fm-open');
            umisti();
        }

        function zavri() {
            clearTimeout(casovac);
            casovac = setTimeout(function () {
                panel.classList.remove('fm-open');
            }, ZAVRIT_PO);
        }

        [ikona, panel].forEach(function (el) {
            el.addEventListener('mouseenter', otevri);
            el.addEventListener('mouseleave', zavri);
            el.addEventListener('focusin', otevri);
            el.addEventListener('focusout', function (e) {
                if (!ikona.contains(e.relatedTarget) && !panel.contains(e.relatedTarget)) zavri();
            });
        });
        /* Ikona sama fokus nedostane přes focusin (nemá potomky s fokusem). */
        ikona.addEventListener('focus', otevri);

        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') panel.classList.remove('fm-open');
        });

        /* Fixní pozice se neposouvá se stránkou, proto ji za otevřeného panelu
           přepočítáváme. */
        function prepocitej() {
            if (panel.classList.contains('fm-open')) umisti();
        }
        window.addEventListener('scroll', prepocitej, { passive: true });
        window.addEventListener('resize', prepocitej);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
    window.addEventListener('load', init);
})();
