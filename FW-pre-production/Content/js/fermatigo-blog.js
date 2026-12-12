/* Fermatigo — doplnění karet ve výpisu blogu

   nopCommerce ve výpisu vykreslí jen nadpis, datum, perex a údaje o
   komentářích. Karta tak nemá odkaz „přečíst" a klikatelný je pouze nadpis,
   což je na dotykovém displeji zbytečně malý cíl. Doplňujeme proto odkaz
   do patičky karty a fotku v perexu zabalíme do odkazu na článek. */
(function () {
    if (window.__fmBlogKarty) return;
    window.__fmBlogKarty = true;

    var POPISEK = fwT('Fermatigo.Theme.ReadTheArticle');

    function uprav() {
        var vypis = document.querySelector('.blog-page .blog-posts');
        if (!vypis) return;

        vypis.querySelectorAll('.post').forEach(function (karta) {
            if (karta.dataset.fmKarta) return;
            karta.dataset.fmKarta = '1';

            var odkazNaClanek = karta.querySelector('.post-title');
            if (!odkazNaClanek) return;
            var adresa = odkazNaClanek.getAttribute('href');

            /* Fotka se stane součástí odkazu — větší plocha pro klik i dotyk. */
            var fotka = karta.querySelector('.post-thumb');
            if (fotka && !fotka.closest('a')) {
                var obal = document.createElement('a');
                obal.className = 'fm-post-thumb-link';
                obal.setAttribute('href', adresa);
                obal.setAttribute('tabindex', '-1');      /* nadpis už fokus má */
                obal.setAttribute('aria-hidden', 'true'); /* pro čtečku duplicita */
                fotka.parentNode.insertBefore(obal, fotka);
                obal.appendChild(fotka);
            }

            var paticka = karta.querySelector('.blog-details') || karta;
            if (!paticka.querySelector('.fm-post-more')) {
                var vice = document.createElement('a');
                vice.className = 'fm-post-more';
                vice.setAttribute('href', adresa);
                vice.textContent = POPISEK;
                paticka.appendChild(vice);
            }
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', uprav);
    } else {
        uprav();
    }
})();
