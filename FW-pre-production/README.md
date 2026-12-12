# FW - pre-production (šablona e-shopu Fermatigo World)

Verze 1.0.132 · autor Tom Tomčo · nopCommerce 4.80

Stav: předprodukční (testováno na testovací instanci, na produkčním e-shopu zatím nenasazeno).

## K čemu slouží

Šablona (motiv) nopCommerce 4.80 pro e-shop Fermatigo World: hlavička s vyhledáváním a menu, úvodní stránka (banner, Vyberte podle potřeby, Zrovna v akci, Oblíbené, blog), karty a detail produktu, košík a pokladna na jedné stránce, účet zákazníka, patička, cookie lišta a okna „Doprava a ceny“ a „Často kladené otázky“. Vzhled je vždy světlý, i když má zařízení zapnutý tmavý režim. Šablona je přeložená do 12 jazyků: obecné texty jsou z jazykových balíčků nopCommerce, vlastní texty šablony jsou v databázi jako textové zdroje `Fermatigo.Theme.*`.

Šablona počítá s pluginy z tohoto repozitáře (akce 3+1, doprava zdarma, dárek zdarma, Zrovna v akci, úvodní banner, piktogramy, vzhled e-mailů, odstoupení od smlouvy). Bez nich funguje, jen se příslušné části nezobrazí.

## Instalace

1. **Nejdřív nahrát texty šablony** (od verze 1.0.91 povinné). Předtím zálohovat databázi, potom jedna z možností:
   - MS SQL Server: spustit `preklady/sablona-texty.sql` (SSMS, nebo `sqlcmd -f 65001 -b -i sablona-texty.sql`). Spustit ho jde i opakovaně, existující texty `Fermatigo.Theme.*` se přepíšou.
   - Bez přístupu k databázi: Konfigurace → Jazyky → jazyk → Importovat zdroje, u každého jazyka soubor `preklady/sablona-texty-<jazyk>.xml`.
2. Konfigurace → Místní pluginy → Nahrát plugin nebo motiv, vybrat `instalace/FW-pre-production-1-0-132-4.80.zip`.
3. Konfigurace → Nastavení → Obecná nastavení: vybrat šablonu „FW-pre-production 1.0.132“ jako výchozí a uložit.
4. Restartovat aplikaci.

Bez kroku 1 se na stránkách místo textů ukážou klíče začínající `Fermatigo.Theme.` a šablona nepozná nadpisy v popisu produktu (Složení, Dávkování a podobně).

Každá verze má vlastní systémový název (`FW-pre-production-1-0-132`), takže jde nahrát vedle předchozí a mezi verzemi přepínat. Složka `FW-pre-production/` v repozitáři obsahuje stejné soubory jako ZIP, navíc je v ní tento README a složka `preklady/`.

## Obsah

- `Views/`: přepsané pohledy nopCommerce (hlavička, patička, produkt, košík, pokladna, účet).
- `Content/css/styles.css`: styly šablony.
- `Content/js/`: skripty hlavičky, úvodní stránky, košíku a pokladny.
- `Content/fonts/`: písma Google Fonts (licence SIL Open Font License), načítaná z e-shopu, ne z Googlu. Celý web používá Inter.
- `Content/images/`: obrázky kategorií, loga dopravců a platebních metod.
- `preklady/`: 244 textů šablony ve 12 jazycích, SQL pro MS SQL Server a XML pro import v administraci (součástí ZIPu nejsou).

## Data a soukromí

Šablona načítá písma i skripty z vlastního e-shopu, ne z cizích serverů. Výjimkou jsou vložená videa z YouTube (doména youtube-nocookie.com) a odkazy na sdílení na sociálních sítích. Cookie lišta rozlišuje nezbytné, analytické a marketingové cookies; volbu si zákazník může kdykoli změnit.

## Changelog

### 1.0.132 (12. 12. 2026), souhrn velkých změn od 1.0.90

**Texty a jazyky**
- Šablona už nemá žádné texty napevno. Všech 244 textů je v databázi (`Fermatigo.Theme.*`) ve 12 jazycích, jdou upravit v administraci a nový jazyk nevyžaduje novou šablonu. **Před nahráním šablony je nutné texty naimportovat**, viz Instalace.
- Rozpoznávání obsahu (složení, dávkování, druh výrobku, výdejní místa) funguje ve všech jazycích, slova se nastavují v textech `Fermatigo.Theme.Match.*`.

**Nové funkce**
- Patička: okno „Doprava a ceny“ s výběrem země, ceny a hranice dopravy zdarma se čtou z nastavení pluginů dopravy.
- Patička: okno „Často kladené otázky“ se 17 otázkami v 6 skupinách.
- Registrace: ID sponzora se ověří hned po opuštění pole, zobrazí se jméno poradce s odkazem na jeho stránku.
- Cena za dávku i u kapslí a tablet a u balení s necelým počtem dávek, u jednotlivého produktu ji jde vypnout.
- Délka kúry (3 nebo 6 měsíců) jako řádek pod názvem produktu.
- Kategorie Akce 3+1 má nahoře box s vysvětlením akce.

**Opravy chyb**
- Dvojité odeslání přihlášení už nekončí prázdnou stránkou s chybou 400.
- Na úvodu a v kategoriích neproblikne původní mřížka kategorií.
- Cookie okno se vejde i na nejmenší telefony, bublina chatu nezakrývá menu ani tlačítko Koupit.

**Vzhled**
- Celý web používá jediné písmo Inter.
- Košík, pokladna, registrace a výpis produktů přepracované pro telefony a tablety (od 320 px), větší dotykové plochy.
- Vzhled zkontrolovaný na počítači až do 2560 px a ve všech 12 jazycích, delší překlady nepřetékají.

Přihlášená část (pokladna a účet) nebyla po posledních úpravách vzhledu pro počítač (1.0.131 a 1.0.132) znovu procházená.

### 1.0.90 (9. 12. 2026)
- Logo v patičce v linii s ikonami a tlačítkem i u souboru loga s průhledným okrajem.
- Podnázev produktu na tmavé hlavní dlaždici Zrovna v akci je čitelný.

### 1.0.89 (9. 12. 2026)
- Úvodní stránka na mobilu: vyrovnané mezery mezi sekcemi, větší šipky banneru, čitelné tlačítko „Povolit pouze nezbytné“ v cookie liště.

### 1.0.86 až 1.0.88 (9. 12. 2026)
- Štítek „zdarma“ u kusu z akce 3+1 v košíku, uhlazená karta PV bodů, odstraněný nepoužívaný kód.
