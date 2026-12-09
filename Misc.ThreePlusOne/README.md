# Akce 3+1 zdarma (Misc.ThreePlusOne)

Verze 2.11.2 · autor Tom Tomčo · nopCommerce 4.80

Stav: předprodukční (testováno na testovací instanci, na produkčním e-shopu zatím nenasazeno).

## K čemu slouží

Plugin dělá akci „kupte 3 kusy, čtvrtý máte zdarma“ nad vybranými kategoriemi. Zdarma je vždy nejlevnější kus z akce. Pořadí kusů se určuje podle ceny **před** slevovým kuponem, takže kupon logiku akce nenaruší. Sleva se v košíku, pokladně, na objednávce i v e-mailu ukáže jako samostatný řádek „Sleva 3+1“.

## Jak to funguje pro zákazníka

- **Na detailu produktu** ze zapojené kategorie je box s řadou ikonek (3 placené kusy a 1 zdarma). Podle košíku ukazuje, kolik kusů zbývá do kusu zdarma, nebo který kus je už zdarma. Po vložení do košíku se obnoví hned.
- **V košíku** je stejný box nad souhrnem ceny. Když zákazník na kus zdarma ještě nedosáhl, box může jemně pulzovat. U řádku produktu, který je zdarma, šablona ukáže štítek.
- **Souhrn ceny:** sleva se odečte od mezisoučtu objednávky. Kupony nopCommerce platí dál a přičtou se ke slevě 3+1.

## Nastavení

Konfigurace → Místní pluginy → Akce 3+1 zdarma → Konfigurovat.

| Nastavení | Výchozí | Popis |
|---|---|---|
| Akce je aktivní | ne | hlavní vypínač |
| Kategorie | prázdné | kategorie zapojené do akce, včetně podkategorií (lze vypnout) |
| Kupte / zdarma | 3 / 1 | kolik kusů je nutné koupit a kolik je zdarma |
| Max. kusů zdarma na objednávku | 0 | 0 = bez limitu |
| Podle jaké ceny hledat nejlevnější kus | cena před kuponem | |
| Jaká částka se odečte | cena kusu | |
| Box v košíku, box na detailu produktu | | widget zóna a umístění (CSS selektor, před nebo za prvkem) |
| Ukázat, který produkt je zdarma | ano | vypnuto: obecný text „Jeden produkt máte zdarma“ nebo „Získali jste produkt zdarma“ |
| Popisek řádku slevy | „Sleva 3+1“ | |
| Barvy | #A6CE38, #001B54 | akcent a hlavní tmavá barva |
| Ignorovat 3+1 jiného pluginu | ano | když jiný plugin s výpočtem objednávky (u nás plugin PV bodů) počítá vlastní 3+1, vynechá se jen jeho sleva stejná jako naše, aby se kus zdarma neodečetl dvakrát; ostatní slevy a kupony zůstávají |
| Při platbě PV body doplatit aspoň | 100 | částka v hlavní měně, kterou musí zákazník vždy doplatit jinou platební metodou; 0 = bez omezení |
| Doplatek v ostatních měnách | prázdné | vlastní částka pro každou měnu (např. EUR 4, PLN 20), jinak přepočet kurzem |
| Za kus zdarma nepočítat PV body | ne | stránce se předá, které kusy jsou zdarma, odečet PV dělá šablona |
| Používat zkušební (demo) PV body | ano | pro testování bez pluginu PV bodů; na produkčním e-shopu vypnout |
| Štítek PV na fotce v katalogu | ne | čte šablona |
| Přepsat řádek dopravy na „Zdarma“ | ano | v souhrnu košíku, když zákazník dosáhl na dopravu zdarma (vlastní hranice, 0 = podle nastavení nopCommerce) |
| Diagnostický komentář v HTML | ano | neviditelný komentář ve zdroji stránky pro ladění; na produkčním e-shopu doporučeno vypnout |

Texty pro zákazníka jsou v textových zdrojích `Plugins.Misc.ThreePlusOne.*` (Konfigurace → Jazyky). Plugin je při instalaci zapíše česky, překlady do dalších jazyků se importují z jazykových balíčků šablony.

## Instalace

1. Konfigurace → Místní pluginy → Nahrát plugin nebo motiv, vybrat ZIP z `instalace/`.
2. U pluginu kliknout na Instalovat (při aktualizaci tento krok odpadá) a restartovat aplikaci.
3. V konfiguraci vybrat kategorie a zapnout akci.

Aktualizace nastavení nemaže.

## Sestavení

```bash
cd Misc.ThreePlusOne
dotnet build -c Release -p:NopLibs=/cesta/k/nopcommerce/app
```

## Data a soukromí

Plugin nic neukládá o zákaznících, pracuje jen s obsahem košíku při výpočtu ceny. Nastavení je v tabulce Setting (`threeplusonesettings.*`).

## Známá omezení

- Plugin přebíjí výpočet objednávky nopCommerce (`IOrderTotalCalculationService`). Jiný plugin, který dělá totéž, se s ním může přepisovat, proto je volba „Ignorovat 3+1 jiného pluginu“.
- PV body (věrnostní body) bere šablona z pluginu PV bodů třetí strany; bez něj fungují jen zkušební PV.

## Changelog

### 2.11.2 (9. 12. 2026)
- Jen komentáře ve zdrojích, funkce beze změny.

### 2.11.1 (9. 12. 2026)
- S kuponem nopCommerce a pluginem PV bodů se kus zdarma odečítal dvakrát. Nově se nejdřív odečte část kuponů a vynechá se jen sleva jiného pluginu stejná jako naše 3+1. Ladicí výpis přes Trace místo Console.

### 2.11.0 (9. 12. 2026)
- Stránce se předávají řádky košíku s kusy zdarma (štítek u produktu), výchozí texty „nejlevnější kus zdarma“, nový textový zdroj `Plugins.Misc.ThreePlusOne.Public.CartLineFree`.

### 2.10.0 až 2.10.4 (8. 12. 2026)
- Sleva 3+1 vedle pluginu PV bodů: volba „Ignorovat 3+1 jiného pluginu“, vynechá se jen sleva stejné výše (tolerance 0,05 Kč). PV body i za produkty mimo akci.

### 2.9.0, 2.9.1 (8. 12. 2026)
- PV body z pluginu PV bodů (GenericAttribute `PV.Points`, `PV.Total`) bez dvojího odečtu kusů zdarma.

### 2.8.0 (7. 12. 2026)
- Volba „Štítek PV na fotce v katalogu“.

### 2.7.0 (7. 12. 2026)
- Dárkový řádek z pluginu Dárek zdarma do akce nepatří (za 1 Kč by vyšel jako nejlevnější kus).

### 2.6.0 (7. 12. 2026)
- Souhrn košíku s pluginem PV bodů a kuponem, popisek „Sleva 3+1“.

### 2.3.0 až 2.5.0 (7. 12. 2026)
- Minimální doplatek při platbě PV body (výchozí 100 Kč), vlastní částka pro každou měnu, vypínač zkušebních PV bodů.

### 2.1.0, 2.2.0 (7. 12. 2026)
- Volba, jestli ukazovat název produktu zdarma, texty ve 12 jazycích. Volba „Za kus zdarma nepočítat PV body“.

### 1.4.0 (1. 12. 2026)
- Řada ikonek kusů i na detailu produktu.

### 1.3.1 (25. 11. 2026)
- Výkon: výpočet po řádcích košíku místo po kusech, výsledek jednou na načtení stránky.

### 1.2.0, 1.2.1
- Box na detailu produktu podle stavu košíku, texty sjednocené na vykání.
