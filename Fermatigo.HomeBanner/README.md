# Fermatigo Úvodní banner

Plugin pro nopCommerce 4.80, autor Tom Tomčo. Verze 1.0.0.

Stav: předprodukční (testováno na testovací instanci, na produkčním e-shopu zatím nenasazeno).

## K čemu slouží

Bannerový slider na úvodní stránce. Vychází ze skriptu banneru, který je na
shop.fermatigo.world vložený přímo v šabloně (blok `BANNER CARD`). Místo ručně
psaného JSONu s adresami obrázků se bannery spravují v administraci.

Vzhled a chování jsou stejné jako u původního skriptu:

- bannery se střídají posunem do strany (výchozí 6 s zobrazení, 0,8 s posun),
- dole je pruh s ukazatelem průběhu a popiskem každého banneru, aktuální je zvýrazněný (výchozí barva #f5c542),
- šipky vlevo a vpravo, kliknutím na popisek se přejde na daný banner,
- při najetí myší se střídání zastaví, výška se plynule přizpůsobí obrázku,
- na mobilu (do 600 px) se popisky schovají a šipky zmenší.

Navíc proti původnímu skriptu:

- **Nahrávání obrázků v administraci**: JPG, PNG i WebP (editor obrázků nopCommerce).
- **Obrázek pro mobil s jiným rozměrem**: ke každému banneru jde nahrát zvláštní obrázek,
  který se zobrazí do šířky nastavené v „Šířka pro mobil“ (výchozí 640 px), například čtverec
  1080 × 1080 px místo širokého 1980 × 459 px. Prohlížeč stáhne jen obrázek pro své zařízení.
- **Zobrazit na**: všude, jen počítač a tablet, nebo jen mobil. Tak jde mít na mobilu úplně jinou
  sadu bannerů. Banner jen s obrázkem pro mobil se uloží jako „Jen mobil“.
- **Jazyk**: banner se může zobrazit jen v jednom jazyce webu (například slovenská akce jen ve slovenštině).
- **Zveřejněno / skryto**, pořadí šipkami, otevření odkazu v novém okně.
- Bannery vykresluje server: první banner se načítá hned s vysokou prioritou (rychlejší načtení
  stránky) a je vidět i bez JavaScriptu. Ostatní se načítají líně, další vždy o krok dopředu.
- Ovládání klávesnicí (šipky i popisky jsou tlačítka), při ovládání klávesnicí se banner sám neposouvá.
  Kdo má v systému omezení pohybu, banner se přepne bez animace.

## Instalace

1. Konfigurace → Místní pluginy → Nahrát plugin nebo motiv, vybrat `Fermatigo.HomeBanner-4.80-1.0.0.zip`.
2. U pluginu „Fermatigo Úvodní banner“ **Instalovat**, nahoře **Restartovat aplikaci**.
3. **Konfigurovat**: přidat bannery a nastavit umístění (výchozí „Nahoře“ = zóna `home_page_top`).
4. Pokud je na stejném místě zapnutý Swiper widget nebo je banner vložený v šabloně
   (blok `BANNER CARD`), vypnout ho, jinak budou na úvodu dva slidery.

## Nastavení

| Pole | Popis |
|---|---|
| Zapnuto | Vypnutý banner se nezobrazí, bannery zůstanou uložené. |
| Doba zobrazení (ms) | Jak dlouho je jeden banner vidět (1000–60000, výchozí 6000). |
| Délka posunu (ms) | Délka animace (0–5000, výchozí 800). |
| Barva ukazatele | Barva ukazatele průběhu a aktivního popisku. |
| Šířka pro mobil (px) | Do této šířky se použijí obrázky pro mobil a bannery „Jen mobil“ (výchozí 640). |
| Zastavit při najetí myší | Výchozí zapnuto. |
| Zobrazovat popisky | Popisky nad ukazatelem průběhu (na mobilu skryté vždy). |
| Umístění | Zóna úvodní stránky: nahoře, před kategoriemi, mezi kategoriemi a produkty, před nejprodávanějšími, dole. |

U banneru: obrázek pro počítač, obrázek pro mobil, popisek (když je prázdný, použije se alternativní
text), alternativní text, odkaz (`https://…` nebo cesta `/…`, jiné adresy se neuloží), otevřít v novém
okně, zobrazit na, jazyk, zveřejněno.

## Poznámky

- Obrázky větší než „Maximální velikost obrázku“ v Nastavení médií (výchozí 1980 px) nopCommerce při
  nahrání zmenší. Banner 1980 × 459 px projde beze změny.
- Při smazání banneru nebo nahrazení obrázku se smaže i starý obrázek. Odinstalace pluginu smaže
  nastavení, texty i obrázky všech bannerů.
- Bannery se ukládají v nastavení `HomeBannerSettings.Slides` (JSON), plugin nezakládá tabulky.
- Plugin neukládá žádné údaje o zákaznících a nepoužívá cookies.

## Data a soukromí

Plugin ukládá jen nastavení banneru (snímky, obrázky, odkazy, texty) do tabulky Setting. O návštěvnících nic neukládá a nic neposílá ven.

## Sestavení

```bash
cd Fermatigo.HomeBanner
dotnet build -c Release -p:NopLibs=/cesta/k/nopcommerce/app
```

## Changelog

### 1.0.0 (7. 12. 2026)
- První verze: slider ze skriptu banneru na shop.fermatigo.world, správa bannerů v administraci,
  nahrávání JPG, PNG a WebP, obrázek pro mobil s jiným rozměrem, Zobrazit na, jazyk, pořadí, skrytí.
