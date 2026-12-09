# Fermatigo.FreeGift: dárek zdarma podle výše objednávky

Plugin pro nopCommerce 4.80, autor Tom Tomčo. Verze 2.3.1.

Stav: předprodukční (testováno na testovací instanci, na produkčním e-shopu zatím nenasazeno).

## Co dělá

- Správce nastaví úrovně: od jaké částky náleží který dárek (ID produktu) a jak se jmenuje.
- Zákazník dostane vždy jen dárek nejvyšší dosažené úrovně, v košíku 1 kus.
- Dárek stojí v košíku částku z nastavení „Cena dárku“ (výchozí 1 Kč), rozdíl proti ceně produktu se ukáže jako sleva. Od 2.3.1 platí zvýhodněná cena jen pro 1 kus a jen se zapnutou volbou „Automaticky přidat do košíku“.
- Úrovně jdou nastavit zvlášť pro každý jazyk. Prahy jsou v hlavní měně obchodu, pro jinou měnu se u úrovně uvede `"Currency":"EUR"` a práh se přepočte kurzem (od 2.3.1).
- Do nároku se počítá mezisoučet zboží bez dárku.
- Veřejné API pro šablonu: `GET /plugins/fm-freegift/status` (stav košíku a úrovní v měně a jazyce zákazníka), `GET /plugins/fm-freegift/tiers`, `POST /plugins/fm-freegift/sync-cart`.

## Nastavení

Konfigurace pluginu v administraci:

```json
[
  {"Threshold":1500,"ProductId":269,"Label":"Propiska"},
  {"Threshold":3000,"ProductId":270,"Label":"Hrnek"}
]
```

Úrovně podle jazyka: `{"sk":[{"Threshold":60,"Currency":"EUR","ProductId":269,"Label":"Pero"}]}`. Jazyk bez vlastního záznamu použije výchozí úrovně.

## Instalace

ZIP pro 4.80 nahrát v administraci (Konfigurace → Místní pluginy → Nahrát plugin nebo motiv), nainstalovat a restartovat aplikaci. Vlastní build: `dotnet build -c Release -p:NopLibs=<cesta ke knihovnám nopCommerce 4.80>`.

## Data a soukromí

Plugin neukládá žádné osobní údaje. Pracuje jen s košíkem zákazníka: podle mezisoučtu přidá nebo odebere dárkový produkt (volitelně automaticky) a u dárkového řádku si v košíku pamatuje, že jde o dárek. Nastavení je v tabulce Setting.

## Sestavení

```bash
cd Fermatigo.FreeGift
dotnet build -c Release -p:NopLibs=/cesta/k/nopcommerce/app
```

## Changelog

### 2.3.1 (9. 12. 2026)
- Oprava: prahy úrovní podle jazyka se dřív porovnávaly v hlavní měně, i když administrace psala „v měně trhu“ (slovenský práh 60 by platil od 60 Kč). Nově volitelné `Currency` u úrovně a přepočet kurzem, neznámá měna úroveň vyřadí.
- Oprava: zvýhodněná cena dárku jen pro 1 kus a jen s automatickou správou košíku, další kusy stojí běžnou cenu.
- README přepsané pro 4.80.

### 2.3.0 (7. 12. 2026)
- Cena dárku v košíku z nastavení (výchozí 1 Kč), rozdíl jako sleva.
