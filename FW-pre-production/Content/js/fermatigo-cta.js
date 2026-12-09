/* Fermatigo — pulz tlačítka "Vytvořit zákaznický účet"

   Efekt má pobídnout jen toho, kdo nepřišel přes doporučení. ID sponzora se
   ukládá do cookie fm_sponsor_id (plní se z odkazu ?sponsor= / ?ref= nebo
   ručně na registraci), takže vyplněná cookie znamená, že návštěvníka už
   někdo přivedl a pobízet ho netřeba.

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
        // 1.0.37: i cookie .Nop.SponsorID z pole sponzora od IT (odkaz ?sid=)
        var maSponzora = precistCookie('fm_sponsor_id') !== '' || precistCookie('.Nop.SponsorID') !== '';
        tlacitko.classList.toggle('fm-cta-pulse', !maSponzora);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', nastav);
    } else {
        nastav();
    }
    window.addEventListener('pageshow', nastav);
})();
