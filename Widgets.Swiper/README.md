# Swiper widget (úprava Fermatigo)

Oficiální plugin nopCommerce **Widgets.Swiper** (hero carousel na úvodní stránce, autor nopCommerce team,
licence GPLv3) s úpravou pro Fermatigo World, autor úprav Tom Tomčo. Verze 2.0.0, pro nopCommerce 4.80.

Stav: předprodukční (testováno na testovací instanci, na produkčním e-shopu zatím nenasazeno).
Šablona Fermatigo od 9. 12. 2026 používá na úvodní stránce plugin Fermatigo Úvodní banner (`Fermatigo.HomeBanner`), Swiper widget zůstává jako alternativa.

## Co úprava přidává

- **Obrázek pro mobil** u každého snímku (nepovinný). Na mobilu (šířka do 640 px) se zobrazí místo hlavního
  obrázku. Prohlížeč stáhne jen obrázek pro své zařízení (`<picture>` s `media`), takže mobil nestahuje velký
  obrázek pro počítač.
- **Zobrazit na:** všude, jen počítač a tablet, nebo jen mobil. Tím jde mít na mobilu úplně jiný carousel:
  stávajícím snímkům nastavit „Jen počítač a tablet“ a přidat mobilní snímky s „Jen mobil“. Snímky pro jiné
  zařízení se před spuštěním carouselu odeberou a jejich obrázky se nestahují.
- **Rychlejší načtení:** první snímek pro počítač i první pro mobil se načítají hned s vysokou prioritou
  (`fetchpriority="high"`), ostatní líně (pokud je zapnuté líné načítání).

## Administrace

Konfigurace → Widgety → Swiper widget → Konfigurovat.

- **Přidat snímek:** hlavní obrázek, titulek, alternativní text, odkaz, obrázek pro mobil a Zobrazit na.
  Stačí nahrát jen obrázek pro mobil: snímek se pak uloží jako „Jen mobil“.
- **Seznam snímků:** sloupec Mobil ukazuje obrázek pro mobil a kde se snímek zobrazí. Tlačítko
  **Mobilní verze** otevře formulář, kde jde u existujícího snímku nahrát, změnit nebo odebrat obrázek pro mobil
  a změnit Zobrazit na.
- Smazáním snímku se smaže i jeho obrázek pro mobil.

## Doporučené rozměry

- **Počítač:** 1980 × 459 px (poměr cca 4,3 : 1), WebP do 250 kB.
- **Mobil:** 1080 × 1080 px (čtverec), WebP do 200 kB. Text a tlačítko aspoň 80 px od okrajů,
  písmo aspoň 48 px vysoké, aby bylo na telefonu čitelné.

## Instalace a aktualizace

Konfigurace → Místní pluginy → Nahrát plugin nebo motiv → ZIP `Widgets.Swiper-4.80-2.0.0.zip`, u pluginu **Instalovat** a nahoře **Restartovat aplikaci**.
Nahrazuje oficiální Swiper widget se stejným systémovým názvem, stávající snímky a nastavení zůstanou.
Šablona Fermatigo od verze 1.46.1 u snímků s vlastním obrázkem pro mobil nepoužívá svou náhradu banneru FERMEA.

## Data a soukromí

Plugin ukládá jen snímky a jejich nastavení (obrázky, titulky, alternativní texty, odkazy, obrázek pro mobil, zobrazit na) do tabulky Setting a obrázky do úložiště obrázků nopCommerce. O návštěvnících nic neukládá, nepoužívá cookies a nic neposílá ven.

## Známá omezení

- Přidání snímku v administraci má `[IgnoreAntiforgeryToken]` převzaté z oficiálního pluginu nopCommerce. Akce je dostupná jen přihlášenému administrátorovi s oprávněním spravovat widgety.

## Sestavení

```bash
cd Widgets.Swiper
dotnet build -c Release -p:NopLibs=/cesta/k/nopcommerce/app
```

## Changelog

### 2.0.0 (2. 12. 2026)
- Verze pro ostrý e-shop (řada pre-production). Funkčně odpovídá verzi 4.80.3, číslo 2.0.0 je vyšší než všechny dřívější balíčky, aby nešly zaměnit.

### 4.80.3
- Nový snímek jde přidat jen s obrázkem pro mobil (dřív hlásil „Picture is required“), uloží se jako „Jen mobil“. Česká hláška, když chybí oba obrázky.

### 4.80.2
- Obrázek pro mobil u snímku, volba Zobrazit na (všude, jen počítač a tablet, jen mobil), formulář Mobilní verze
  pro existující snímky, první snímky se načítají hned s vysokou prioritou.

### 4.80.1
- Oficiální verze nopCommerce 4.80 beze změn.
