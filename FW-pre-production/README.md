# FW - pre-production (šablona e-shopu Fermatigo World)

Verze 1.0.90 · autor Tom Tomčo · nopCommerce 4.80

Stav: předprodukční (testováno na testovací instanci, na produkčním e-shopu zatím nenasazeno).

## K čemu slouží

Šablona (motiv) nopCommerce 4.80 pro e-shop Fermatigo World: hlavička s vyhledáváním a menu, úvodní stránka (banner, Vyberte podle potřeby, Zrovna v akci, Oblíbené, blog), karty a detail produktu, košík a pokladna na jedné stránce, účet zákazníka, patička, cookie lišta a tmavý režim. Je přeložená do 12 jazyků (texty z jazykových balíčků nopCommerce, drobné texty skriptů v `Content/js/i18n/`).

Šablona počítá s pluginy z tohoto repozitáře (akce 3+1, doprava zdarma, dárek zdarma, Zrovna v akci, úvodní banner, piktogramy, vzhled e-mailů, odstoupení od smlouvy). Bez nich funguje, jen se příslušné části nezobrazí.

## Instalace

1. V administraci Konfigurace → Místní pluginy → Nahrát plugin nebo motiv, vybrat `instalace/FW-pre-production-1-0-90-4.80.zip`.
2. Konfigurace → Nastavení → Obecná nastavení: vybrat šablonu „FW - pre-production 1.0.90“ jako výchozí a uložit.
3. Restartovat aplikaci.

Každá verze má vlastní systémový název (`FW-pre-production-1-0-90`), takže jde nahrát vedle předchozí a mezi verzemi přepínat. Složka `FW-pre-production/` v repozitáři obsahuje stejné soubory jako ZIP.

## Obsah

- `Views/`: přepsané pohledy nopCommerce (hlavička, patička, produkt, košík, pokladna, účet).
- `Content/css/styles.css`: styly šablony včetně tmavého režimu.
- `Content/js/`: skripty hlavičky, košíku a pokladny, překlady skriptů.
- `Content/fonts/`: písma Inter, Playfair Display, DM Serif Display, Merriweather a Plus Jakarta Sans (Google Fonts, licence SIL Open Font License), načítaná z e-shopu, ne z Googlu.
- `Content/images/`: obrázky kategorií, loga dopravců a platebních metod.

## Data a soukromí

Šablona načítá písma i skripty z vlastního e-shopu, ne z cizích serverů. Výjimkou jsou vložená videa z YouTube (doména youtube-nocookie.com) a odkazy na sdílení na sociálních sítích. Cookie lišta rozlišuje nezbytné, analytické a marketingové cookies; volbu si zákazník může kdykoli změnit.

## Changelog

### 1.0.90 (9. 12. 2026)
- Logo v patičce v linii s ikonami a tlačítkem i u souboru loga s průhledným okrajem.
- Podnázev produktu na tmavé hlavní dlaždici Zrovna v akci je čitelný.

### 1.0.89 (9. 12. 2026)
- Úvodní stránka na mobilu: vyrovnané mezery mezi sekcemi, větší šipky banneru, čitelné tlačítko „Povolit pouze nezbytné“ v cookie liště.

### 1.0.86 až 1.0.88 (9. 12. 2026)
- Štítek „zdarma“ u kusu z akce 3+1 v košíku, uhlazená karta PV bodů, odstraněný nepoužívaný kód.
