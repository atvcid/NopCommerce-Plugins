# Fermatigo piktogramy a štítky

Plugin pro nopCommerce 4.80, autor Tom Tomčo. Verze 2.0.0.

Stav: předprodukční (testováno na testovací instanci, na produkčním e-shopu zatím nenasazeno).

## K čemu slouží

Ikony vlastností produktu a štítky typu 3+1 už nemusí být součástí produktových
fotek. Plugin je kreslí sám, v barvách a písmech e-shopu Fermatigo World:

- **Piktogramy** (Bez GMO, Receptura rostlinného původu, Bez použití mléčných surovin,
  Bez histaminových surovin, Bez lepkových surovin, Vhodné pro vegany, Bez přidaného cukru a další) se
  zobrazí jen na detailu produktu pod fotkami jako řada kulatých ikon. Po najetí myší,
  při ovládání klávesnicí nebo po klepnutí na mobilu se nad ikonou ukáže, co znamená.
- **Štítky** (3+1, Novinka, Top, Výhodné balení a další) se zobrazí v pravém horním rohu fotky na
  kartách produktů všude, kde je šablona kreslí: kategorie, úvodní stránka, blok
  Zrovna v akci, vyhledávání, související produkty. Volitelně i na fotce v detailu.
  - 3+1: tmavě modrý štítek s limetkovým textem,
  - Novinka: limetkový štítek,
  - Top: bílý štítek s tmavě modrým okrajem a limetkovou hvězdou,
  - Výhodné balení: světle limetkový štítek s limetkovým okrajem,
  - ostatní: tmavě modrý štítek s bílým textem.

  Štítky drží pevně v rohu fotky i při najetí myší, kdy se karta nadzvedne.

## Jak se nastavuje

Při instalaci plugin založí dva atributy specifikace s výchozími možnostmi:
**Piktogramy** a **Štítky**. U produktu je přidáte v
*Katalog → Produkty → úprava produktu → Specifikace produktu*: zvolte atribut a možnost.
Doporučujeme zrušit zaškrtnutí *Zobrazit na stránce produktu*, aby se položky
neopakovaly v tabulce specifikací. Pro plugin to nastavení nehraje roli.

Pořadí ikon a štítků u produktu určuje pole *Pořadí zobrazení* u přiřazené specifikace.
Nové piktogramy a štítky přidáte jako novou možnost atributu v
*Katalog → Atributy → Atributy specifikace*.

## Překlady

Piktogramy, štítky (včetně automatické Novinky) i popisek seznamu pro čtečky obrazovky
se zobrazují v jazyce, který má návštěvník zvolený. Funguje to pro jakýkoliv jazyk e-shopu:

1. Platí překlad zadaný v adminu: *Katalog → Atributy → Atributy specifikace → Piktogramy
   nebo Štítky → možnost → jazykové záložky*.
2. Když v adminu překlad chybí, plugin použije vestavěný překlad výchozích položek
   pro češtinu, slovenštinu, angličtinu, němčinu, polštinu, maďarštinu, rumunštinu,
   slovinštinu, chorvatštinu, italštinu, francouzštinu, španělštinu a litevštinu.
3. Pro ostatní jazyky použije angličtinu. Vlastní možnosti bez překladu se ukážou
   pod svým základním názvem.

Vestavěné překlady plugin při instalaci a aktualizaci zapíše do jazykových záložek
všech jazyků e-shopu a stejně tak hned po přidání nového jazyka, takže jdou v adminu
rovnou upravit. Vyplněné překlady nikdy nepřepíše. Automatická Novinka (z „Označit jako
nový“) přebírá text z možnosti Novinka, platí tedy i její překlad.

Konfigurace pluginu (*Konfigurace → Widgety → Fermatigo piktogramy a štítky → Konfigurovat*):

| Pole | Význam |
|---|---|
| Novinka podle „Označit jako nový“ | štítek Novinka i u produktů se zaškrtnutým Označit jako nový (v zadaném termínu), výchozí zapnuto |
| Štítky i na detailu produktu | štítky také v rohu hlavní fotky na stránce produktu, výchozí zapnuto |
| Ikony piktogramů | ke každému piktogramu jde nahrát vlastní ikonu, jinak se použije výchozí ikona pluginu (bílý kruh, limetkový okraj, tmavě modrý symbol) |

## Umístění na stránce

Plugin používá standardní widgetové zóny nopCommerce: `productbox_addinfo_before`
(karta produktu), `productdetails_before_pictures` a `productdetails_after_pictures`
(detail produktu). Šablona Fermatigo je obsahuje, zásah do šablony není potřeba.

## Data a soukromí

Plugin ukládá jen nastavení (klíče `productmarkssettings.*`) a používá standardní
atributy specifikace. Žádná data neposílá ven. Odinstalace smaže nastavení a texty,
atributy Piktogramy a Štítky i jejich přiřazení k produktům zůstanou.

## Instalace

1. V administraci Konfigurace → Místní pluginy → Nahrát plugin nebo motiv, vybrat ZIP z [instalace](../instalace/).
2. U pluginu kliknout na Instalovat (při aktualizaci tento krok odpadá) a restartovat aplikaci.

## Sestavení

```bash
cd Fermatigo.ProductMarks
dotnet build -c Release -p:NopLibs=/cesta/k/nopcommerce/app
```

## Podnázev na kartě produktu

Druhý řádek pod názvem produktu na kartách (kategorie, úvodní stránka, vyhledávání, související
produkty), menším písmem. Plugin při instalaci a aktualizaci založí atribut specifikace
**Podnázev na kartě**. U produktu ho přidáte v *Specifikace produktu* jedním ze dvou způsobů:

1. **Vlastní text** (nejrychlejší): Typ atributu *Vlastní text*, atribut *Podnázev na kartě*,
   možnost *vlastní text*, do hodnoty napíšete podnázev, např. „jahoda a vanilka“. Překlady
   v jazykových záložkách hodnoty.
2. **Možnost atributu** (když se stejný podnázev opakuje u více produktů): v
   *Katalog → Atributy → Atributy specifikace → Podnázev na kartě* přidáte možnost s textem
   a překlady v jazykových záložkách, u produktu ji pak vyberete.

Zrušte zaškrtnutí *Zobrazit na stránce produktu*, aby se podnázev neopakoval v tabulce specifikací.
Plugin podnázev vloží do karty skrytý, pod název ho přesune šablona Fermatigo (od verze 1.97.0).
Když podnázev u produktu vyplněný není, šablona rozdělí název podle pomlčky
(„FERMFOOD 900 g - jahoda a vanilka“ → „FERMFOOD 900 g“ a pod ním „jahoda a vanilka“).

## Changelog

### 2.0.0 (2. 12. 2026)
- Verze pro ostrý e-shop (řada pre-production). Funkčně odpovídá verzi 1.8.2, číslo 2.0.0 je vyšší než všechny dřívější balíčky, aby nešly zaměnit.

### 1.8.2 (2. 12. 2026)
- Opravy překladů po nezávislém auditu rodilými mluvčími ve všech jazycích (2. 12. 2026).

### 1.8.1 (2. 12. 2026)
- Opravy litevských textů po nezávislém auditu rodilým mluvčím (2. 12. 2026).

### 1.8.0 (2. 12. 2026)
- Vestavěné litevské překlady piktogramů, štítků a popisku seznamu.

### 1.7.0
- Výchozí ikony piktogramů z grafiky Fermatigo World (PiktogramyProducts-02: zelený kruh, černý symbol), bez anglického popisku, ten ukazuje vysvětlivka v jazyce návštěvníka. Vegan zatím původní ikona.
- Nový piktogram „Bez přidaného cukru“ s překlady pro 12 jazyků. Aktualizace ho přidá do atributu Piktogramy, k produktům se přiřazuje ručně.

### 1.6.0
- Odebrána úprava PDF faktury z verze 1.5.0. Faktury vystavuje firma mimo nopCommerce, plugin už nenahrazuje službu IPdfService a PDF z nopCommerce je zase původní.

### 1.5.0
- PDF faktura: vlastnosti položky (Číslo testu apod.) v rámečku, hodnota výrazně. Náhrada služby IPdfService.

### 1.4.0
- Podnázev na kartě produktu: nový atribut specifikace „Podnázev na kartě“ (vlastní text nebo možnost, s překlady). Plugin ho vloží do karty produktu, šablona ho zobrazí menším písmem pod názvem.

### 1.3.0
- Štítky jsou v pravém horním rohu fotky (na kartách i na detailu produktu), zarovnané doprava.

### 1.2.2
- Oprava: na mobilu mají štítky Výhodné balení a Top zase svůj okraj.

### 1.2.1
- Menší štítky na mobilu (karty i detail produktu), aby méně zakrývaly fotku.

### 1.2.0
- Nový štítek Výhodné balení (s překlady). Při aktualizaci se sám přidá do atributu Štítky.
- Oprava: štítky se při najetí myší na kartu už neposouvají, drží pevně v rohu fotky.

### 1.1.0
- Překlady pro jakýkoliv jazyk: názvy piktogramů a štítků podle jazyka návštěvníka, vestavěné překlady pro 12 jazyků, angličtina jako záloha, automatické doplnění překladů do adminu při aktualizaci a po přidání jazyka.
- Automatická Novinka a popisek seznamu piktogramů už nejsou napevno česky.

### 1.0.0
- První verze: piktogramy s vysvětlivkou na detailu produktu, štítky 3+1, Novinka a Top na kartách a v detailu, výchozí ikony, nahrávání vlastních ikon v nastavení.
