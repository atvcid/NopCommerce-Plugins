/* Fermatigo — odkaz na blog v hlavním menu

   Menu se skládá z kategorií a informačních stránek; blog mezi ně nepatří,
   proto v něm chybí. Doplňujeme položku před „Kontakt", ať je řazení stejné
   jako na ostatních stránkách webu. */
(function () {
    if (window.__fmBlogMenu) return;
    window.__fmBlogMenu = true;

    function pridej() {
        var menu = document.querySelector('.header-menu .top-menu, .header-menu > ul, .menu-container .menu');
        if (!menu || menu.dataset.fmBlog) return;
        if (menu.querySelector('a[href="/blog"]')) return;
        menu.dataset.fmBlog = '1';

        var vzor = menu.querySelector('li, .menu__item');
        if (!vzor) return;

        var polozka = vzor.cloneNode(true);
        polozka.querySelectorAll('ul, .menu__list-view, .sublist').forEach(function (s) { s.remove(); });

        var odkaz = polozka.querySelector('a');
        if (!odkaz) return;
        odkaz.setAttribute('href', '/blog');
        odkaz.textContent = window.fwT('Fermatigo.Theme.Blog');
        polozka.classList.remove('active');

        /* Před Kontakt, jinak na konec. */
        var kontakt = [...menu.querySelectorAll('a')].find(function (a) {
            return /kontakt/i.test((a.textContent || '').trim());
        });
        var cil = kontakt ? (kontakt.closest('li') || kontakt.closest('.menu__item')) : null;
        if (cil && cil.parentNode === menu) menu.insertBefore(polozka, cil);
        else menu.appendChild(polozka);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', pridej);
    } else {
        pridej();
    }
    window.addEventListener('load', pridej);
})();
