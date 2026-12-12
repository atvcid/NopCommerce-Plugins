/* Fermatigo — pulz tlačítka "Vytvořit zákaznický účet"

   Efekt má pobídnout jen toho, kdo nepřišel přes doporučovací odkaz. Příchod
   přes odkaz (?sid= / ?sponsor= / ?ref=) značí cookie fm_sponsor_ref (30 dní);
   ručně napsané ID sponzora pulz nevypíná.

   Třídu přepínáme i po návratu na stránku z historie prohlížeče, kdy se
   skript znovu nespouští, ale cookie se mezitím mohla změnit. */
(function () {
    if (window.__fmCtaPulse) return;
    window.__fmCtaPulse = true;

    function precistCookie(nazev) {
        var m = document.cookie.match('(^|;)\\s*' + nazev + '\\s*=\\s*([^;]+)');
        return m ? decodeURIComponent(m[2]).trim() : '';
    }

    function nastav() {
        var tlacitko = document.querySelector('.login-page button.register-button');
        if (!tlacitko) return;
        // 1.0.101: pulz vypíná jen příchod přes doporučovací odkaz (?sid=, ?sponsor=, ?ref=),
        // značku fm_sponsor_ref zapisuje Head.cshtml. Dřív stačilo cookie s ID sponzora,
        // které se ukládá i ručním napsáním do registrace, a pulz pak zmizel každému,
        // kdo registraci jen zkusil.
        var maSponzora = precistCookie('fm_sponsor_ref') !== '';
        tlacitko.classList.toggle('fm-cta-pulse', !maSponzora);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', nastav);
    } else {
        nastav();
    }
    window.addEventListener('pageshow', nastav);
})();
