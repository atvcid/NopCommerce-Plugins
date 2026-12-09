# Fermatigo Zrovna v akci

Plugin pro nopCommerce 4.80, autor Tom Tomčo. Verze 2.1.0.

Stav: předprodukční (testováno na testovací instanci, na produkčním e-shopu zatím nenasazeno).

## K čemu slouží

Na úvodní stránce zobrazí karusel karet produktů z vybrané kategorie s nadpisem,
například „Zrovna v akci“. Karty kreslí šablona (`_ProductBox`), takže
vypadají a fungují stejně jako ostatní produkty včetně tlačítka Koupit.

Vzhled se volí v nastavení:

- **Bento dlaždice** (výchozí): první produkt je v široké tmavě modré dlaždici
  přes dva sloupce (fotka vlevo, vpravo název, krátký popis, cena a Koupit), ostatní
  v menších dlaždicích v jemných barvách. Název, popis a cena jsou ve všech dlaždicích vycentrované.
  Fotky vyplňují celé pole dlaždice bez okrajů. Ve velké dlaždici se produkty střídají:
  po každém načtení stránky je tam jiný, náhodně vybraný produkt z kategorie. Pod dlaždicemi je nízký limetkový pruh přes celou šířku,
  který vede do kategorie („Zobrazit všechny“). Aby v posledním řádku nezůstaly díry,
  schovají se menší dlaždice, které by řádek nedoplnily (podle počtu sloupců na daném zařízení).
  Na počítači 4 sloupce, na tabletu 3, na mobilu 2 (velká dlaždice přes celou šířku).
  Bento potřebuje aspoň 5 produktů, jinak se blok zobrazí jako 3D karusel.
- **3D karusel**: stejný efekt jako katalog na fermatigo.world. Karty stojí
  v prostoru, krajní jsou natočené a vzdálenější, celý karusel se sám pomalu otáčí.
  Při najetí myší na kartu se zastaví a karta se mírně zvětší, takže jde pohodlně
  kliknout na Koupit. Ovládá se šipkami, klávesami ← → a na mobilu přejetím prstem.
  Kdo má v systému zapnuté omezení pohybu, karusel se sám neotáčí.
  Při méně než 3 produktech se blok zobrazí jako řádek karet.
- **Řádek karet se šipkami**: vodorovný řádek, na počítači se posouvá šipkami,
  na mobilu prstem (2,2 karty na šířku).

## Nastavení

Konfigurace → Místní pluginy → Fermatigo Zrovna v akci → Konfigurovat:

| Pole | Význam |
|---|---|
| Zapnuto | zobrazení bloku |
| Nadpis | výchozí „Zrovna v akci“ |
| Kategorie | odkud se berou produkty, při instalaci se předvyplní kategorie AKCE, pokud existuje |
| Počet produktů | 1 až 48, výchozí 12 |
| Vzhled | Bento dlaždice (výchozí), 3D karusel nebo řádek karet se šipkami |
| Zobrazovat hodnotu PV bodů | zapnuto (výchozí): karty ukazují „Hodnota PV bodů: 22 PV“ od pluginu s PV body; vypnuto: řádek s PV body i s popiskem se v kartách bloku schová, jinde na webu zůstává |
| Umístění | kde na úvodní stránce se blok zobrazí, výchozí mezi kategoriemi a produkty |

Produkt do bloku přidáte zařazením do vybrané kategorie. Pořadí určuje Pořadí
zobrazení u produktu v kategorii. Plugin se při instalaci sám aktivuje jako widget.

## Data a soukromí

Plugin ukládá jen nastavení (klíče `dealscarouselsettings.*`), žádná data neposílá ven.
Ve vzhledu Bento si prohlížeč v technické cookie `.Fermatigo.DealsFirst` na jeden den pamatuje
Id produktu, který byl naposledy ve velké dlaždici, aby se při dalším načtení neopakoval.
Cookie neobsahuje osobní údaje a neslouží ke sledování.
Odinstalace nastavení i texty smaže.

## Instalace

1. V administraci Konfigurace → Místní pluginy → Nahrát plugin nebo motiv, vybrat ZIP z [instalace](../instalace/).
2. U pluginu kliknout na Instalovat (při aktualizaci tento krok odpadá) a restartovat aplikaci.

## Sestavení

```bash
cd Fermatigo.DealsCarousel
dotnet build -c Release -p:NopLibs=/cesta/k/nopcommerce/app
```

## Changelog

### 2.1.0 (7. 12. 2026)
- Nové nastavení „Zobrazovat hodnotu PV bodů“. Po vypnutí se v kartách bloku schová hodnota PV bodů i s popiskem (dvojice `span.label` a `span.value` „číslo PV“ od pluginu s PV body, případně i její prázdný obal). Ostatní místa webu se nemění.

### 2.0.0 (2. 12. 2026)
- Verze pro ostrý e-shop (řada pre-production). Funkčně odpovídá verzi 1.4.0, číslo 2.0.0 je vyšší než všechny dřívější balíčky, aby nešly zaměnit.
- Odstraněn převod vzhledu podle čísla verze (z 1.1.0 na Bento), byl potřeba jen pro dávnou verzi 1.1.0.

### 1.4.0
- Veřejné texty bloku (nadpis, Zobrazit všechny, popisky šipek) jsou textové zdroje `Plugins.Fermatigo.DealsCarousel.Public.*`, takže se dají přeložit pro každý jazyk e-shopu. Jazyk bez překladu dostane nadpis z nastavení pluginu a české popisky.

### 1.3.5
- Štítky (Novinka, 3+1, Výhodné balení) ve velké dlaždici Bento jsou v levém horním rohu fotky, nepřekrývají název produktu.

### 1.3.4
- Na mobilu ukazuje Bento jen velkou dlaždici a 4 menší (dva řádky), ostatní produkty jsou v kategorii přes pruh Zobrazit všechny. Blok je tak na mobilu asi o polovinu kratší.

### 1.3.3
- Karty bez volby počtu kusů, jen tlačítko Koupit přes celou šířku (přidá 1 ks).

### 1.3.2
- Název produktu ve velké dlaždici může mít až tři řádky, dlouhé názvy se nezkracují tak brzy.

### 1.3.1
- Název, popis a cena jsou vycentrované i ve velké dlaždici.

### 1.3.0
- Velká dlaždice Bento ukazuje po každém načtení stránky jiný produkt (náhodně, nikdy stejný dvakrát po sobě). Ostatní produkty drží pořadí z kategorie.
- V menších dlaždicích jsou název a cena vycentrované pod fotkou.

### 1.2.2
- „Zobrazit všechny“ je místo velké dlaždice nízký pruh přes celou šířku pod dlaždicemi. Neúplný poslední řádek se schová, aby nezůstaly díry.

### 1.2.1
- Hlavní dlaždice Bento je široká přes dva sloupce a vysoká jen jeden řádek, takže se blok vejde na obrazovku. Fotka vlevo, texty vpravo.
- Fotky v dlaždicích vyplní celé pole bez bílých okrajů (čtvercový výřez místo 4 : 3 s odsazením).

### 1.2.0
- Nový vzhled Bento dlaždice, je výchozí. Při aktualizaci z 1.1.0 se 3D karusel přepne na Bento, zvolený řádek karet zůstane.

### 1.1.0
- Nový vzhled 3D karusel podle katalogu na fermatigo.world, je výchozí. Původní řádek karet jde v nastavení vrátit volbou Vzhled.

### 1.0.6
- Krajní karty už nemají oříznuté zaoblené rohy ani stín, řádek karuselu má po stranách rezervu.

### 1.0.5
- Karty v bloku zobrazují jen prodejní cenu, přeškrtnutá DOMC je skrytá.

### 1.0.4
- Opravené šipky na počítači: skript nově najde blok i po přesunutí na konec stránky.
- Menší názvy (nejvýše dva řádky bez přetékání) a ceny, větší fotka produktu.

### 1.0.3
- Obrázek pluginu 53 × 53 px, stejně velký jako u standardních pluginů nopCommerce.

### 1.0.2
- Obrázek pluginu zmenšený na 120 × 120 px.

### 1.0.1
- Vlastní obrázek pluginu (cenovka s procentem v limetkovém kruhu).

### 1.0.0
- První verze: karusel karet produktů z kategorie na úvodní stránce.
