# Doprava zdarma: ukazatel (Misc.FreeShippingProgress)

Verze 2.1.2 · autor Tom Tomčo · nopCommerce 4.80

Stav: předprodukční (testováno na testovací instanci, na produkčním e-shopu zatím nenasazeno).

## K čemu slouží

Plugin ukazuje zákazníkovi ukazatel (progress bar), kolik mu zbývá do dopravy zdarma, například „Do dopravy zdarma zbývá 260 Kč“. Po dosažení hranice ukáže, že má dopravu zdarma. Hranice se nastavuje podle země zákazníka a každá může být ve své měně.

Plugin dopravu sám nezlevňuje, jen ji ukazuje. Doprava zdarma se nastavuje u způsobů dopravy v nopCommerce a hranice v pluginu musí odpovídat.

## Jak to funguje

- Zbývající částka = hranice − mezisoučet košíku po slevách (s DPH), zaokrouhleno nahoru na celé jednotky měny. Tisíce jsou oddělené pevnou mezerou („1 490 Kč“).
- Země se bere z doručovací adresy zákazníka, jinak z fakturační. Pro zemi bez pravidla (nebo zákazníka bez adresy) platí výchozí hranice. Částka v měně pravidla se převede kurzem do měny, ve které zákazník nakupuje.
- Ukazatel se vykreslí v košíku, v plovoucím košíku a volitelně na detailu produktu.

## Nastavení

Konfigurace → Místní pluginy → Free Shipping Progress Bar → Konfigurovat. Nastavení se ukládá pro každý obchod zvlášť.

| Nastavení | Výchozí | Popis |
|---|---|---|
| Zapnuto | ano | |
| Pravidla | CZ 1 490 Kč | tabulka země, měna, částka (od 2.1.0); prázdná měna = hlavní měna obchodu |
| Výchozí hranice a měna | 1 490, hlavní měna | pro země, které v pravidlech nejsou |
| Zobrazit v košíku, v plovoucím košíku, na detailu produktu | ano, ano, ne | |
| Animace při načtení | ano | |
| Barvy | #22c55e, #16a34a | barva ukazatele a barva po dosažení |

Texty jsou v textových zdrojích `Plugins.Misc.FreeShippingProgress.*`.

## Instalace

1. Konfigurace → Místní pluginy → Nahrát plugin nebo motiv, vybrat ZIP z `instalace/`.
2. Instalovat (při aktualizaci odpadá) a restartovat aplikaci.
3. V konfiguraci doplnit pravidla pro země, kam e-shop doručuje.

## Sestavení

```bash
cd Misc.FreeShippingProgress
dotnet build -c Release -p:NopLibs=/cesta/k/nopcommerce/app
```

## Data a soukromí

Plugin nic neukládá o zákaznících, čte jen košík a doručovací zemi při vykreslení stránky.

## Známá omezení

- Hranice se přepočítává při každém načtení stránky (v rámci jednoho načtení jen jednou), bez mezipaměti mezi požadavky.
- Hranice v pluginu se neprovazuje s nastavením dopravy zdarma u dopravců, je potřeba je držet stejné ručně.

## Changelog

### 2.1.2 (9. 12. 2026)
- Jen komentáře ve zdrojích, funkce beze změny.

### 2.1.1 (9. 12. 2026)
- Výchozí hranice po čisté instalaci jako pravidla s měnou, výchozí hranice 1 490 Kč, nastavení podle obchodu návštěvníka.

### 2.1.0
- Pravidla hranic s vlastní měnou pro každou zemi (`ThresholdRulesJson`), přepočet kurzem do měny zákazníka.

### 2.0.0
- Sestavení pro nopCommerce 4.80, hranice podle země zákazníka.

### 1.2.5 (25. 11. 2026)
- Souhrn košíku se počítá jednou na stránku, i když se ukazatel vykresluje víckrát.

### 1.2.3
- Zbývající částka s oddělenými tisíci a pevnými mezerami.
