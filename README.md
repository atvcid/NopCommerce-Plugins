# NopCommerce-Plugins

Pluginy a šablona pro nopCommerce 4.80, autor Tom Tomčo.

Všechno kromě vstupenek je zatím **předprodukční**: otestované na testovací instanci, na produkčním e-shopu ještě nenasazené.

| Plugin | Verze | Popis | Zdrojový kód | Instalační ZIP |
|---|---|---|---|---|
| Fermatigo vstupenky s QR kódem | 1.11.0 | Vstupenky na akce s QR kódem: PDF v e-mailu, odbavení mobilem u vstupu, VIP vstupenky, záloha a obnova z Google Tabulky | [Fermatigo.EventTickets](Fermatigo.EventTickets/) | [ZIP](instalace/Fermatigo.EventTickets-4.80-1.11.0.zip) |
| Akce 3+1 zdarma | 2.11.2 | Kupte 3 kusy z vybraných kategorií, nejlevnější kus je zdarma; box na produktu a v košíku, minimální doplatek při platbě PV body | [Misc.ThreePlusOne](Misc.ThreePlusOne/) | [ZIP](instalace/Misc.ThreePlusOne-4.80-2.11.2.zip) |
| Doprava zdarma: ukazatel | 2.1.2 | Ukazatel, kolik zbývá do dopravy zdarma, hranice podle země a měny | [Misc.FreeShippingProgress](Misc.FreeShippingProgress/) | [ZIP](instalace/Misc.FreeShippingProgress-4.80-2.1.2.zip) |
| Dárek zdarma | 2.3.1 | Dárek do košíku podle výše objednávky, úrovně podle jazyka a měny | [Fermatigo.FreeGift](Fermatigo.FreeGift/) | [ZIP](instalace/Fermatigo.FreeGift-4.80-2.3.1.zip) |
| Zrovna v akci | 2.1.0 | Sekce akčních produktů na úvodní stránce (velká dlaždice a mřížka) | [Fermatigo.DealsCarousel](Fermatigo.DealsCarousel/) | [ZIP](instalace/Fermatigo.DealsCarousel-4.80-2.1.0.zip) |
| Úvodní banner | 1.0.0 | Banner se snímky na úvodní stránce, ukazatele a šipky, nastavení v administraci | [Fermatigo.HomeBanner](Fermatigo.HomeBanner/) | [ZIP](instalace/Fermatigo.HomeBanner-4.80-1.0.0.zip) |
| Swiper widget (úprava Fermatigo) | 2.0.0 | Oficiální Swiper carousel nopCommerce s obrázkem pro mobil a volbou zařízení u každého snímku (licence GPLv3) | [Widgets.Swiper](Widgets.Swiper/) | [ZIP](instalace/Widgets.Swiper-4.80-2.0.0.zip) |
| Piktogramy a štítky | 2.0.0 | Piktogramy (bez lepku, veganské…) a štítky (novinka, akce) u produktů, podnázev na kartě | [Fermatigo.ProductMarks](Fermatigo.ProductMarks/) | [ZIP](instalace/Fermatigo.ProductMarks-4.80-2.0.0.zip) |
| Vzhled e-mailů | 2.2.3 | Jednotný vzhled e-mailů nopCommerce ve 12 jazycích, výdejní místo a PV body v e-mailu objednávky | [Fermatigo.EmailDesign](Fermatigo.EmailDesign/) | [ZIP](instalace/Fermatigo.EmailDesign-4.80-2.2.3.zip) |
| Odstoupení od smlouvy | 2.1.1 | Formulář pro odstoupení od smlouvy a storno nezaplacené objednávky s potvrzením e-mailem | [Fermatigo.Withdrawal](Fermatigo.Withdrawal/) | [ZIP](instalace/Fermatigo.Withdrawal-4.80-2.1.1.zip) |
| Šablona FW - pre-production | 1.0.132 | Šablona (motiv) e-shopu Fermatigo World pro nopCommerce 4.80, 12 jazyků, texty v databázi (před nahráním naimportovat) | [FW-pre-production](FW-pre-production/) | [ZIP](instalace/FW-pre-production-1-0-132-4.80.zip) |

Úplný popis, nastavení, poznámky k datům a changelog každého pluginu jsou v README v jeho složce.

## Uspořádání repozitáře

- **Každý plugin má vlastní složku** pojmenovanou podle systémového názvu (například `Fermatigo.EventTickets/`).
  V ní jsou zdrojové kódy, projekt `.csproj` a README s popisem a changelogem pluginu.
- **Složka `instalace/`** obsahuje hotové ZIPy k nahrání do nopCommerce, od každého pluginu jen aktuální verzi.
  Název ZIPu je `<SystémovýNázev>-<verze nopCommerce>-<verze pluginu>.zip`.
- **Tabulka nahoře** je přehled všech pluginů s aktuální verzí a odkazy.
- **Verze** se značí tagem `<SystémovýNázev>-v<verze>` (první vydání vstupenek má ještě tag `v1.11.0`).
- **Šablona** je ve složce `FW-pre-production/` (stejné soubory jako ZIP a navíc texty k importu v `preklady/`), tag `FW-pre-production-v<verze>-preprod`.
- **Předprodukční verze** mají tag s příponou `-preprod` (například `Misc.ThreePlusOne-v2.11.2-preprod`). Po nasazení na produkční e-shop dostane stejná verze tag bez přípony.

## Instalace hotového pluginu

Ve složce [instalace](instalace/) jsou hotové ZIPy aktuálních verzí, sestavené pro nopCommerce 4.80.

1. V administraci Konfigurace → Místní pluginy → Nahrát plugin nebo motiv, vybrat ZIP.
2. U pluginu kliknout na Instalovat (při aktualizaci tento krok odpadá) a restartovat aplikaci.
3. U šablony nejdřív naimportovat texty podle [README šablony](FW-pre-production/README.md), po nahrání ji vybrat v Konfigurace → Nastavení → Obecná nastavení a restartovat aplikaci.

Aktualizace pluginů nemaže data ani nastavení.

## Sestavení

Potřebujete .NET SDK 9 a knihovny nopCommerce 4.80 (obsah složky `/app` z instalace e-shopu).

```bash
cd Fermatigo.EventTickets   # složka pluginu
dotnet build -c Release -p:NopLibs=/cesta/k/nopcommerce/app
```

Výsledek je ve složce `out/`. Pro nahrání v administraci (Konfigurace → Místní pluginy → Nahrát plugin nebo motiv)
zabalte obsah `out/` do ZIPu s jednou kořenovou složkou pojmenovanou jako plugin (například `Fermatigo.EventTickets/`).

## Knihovny

Vstupenky: jediná knihovna, kterou plugin nese s sebou, je **QRCoder 1.4.3** (NuGet, licence MIT). Verze je v souboru
`Fermatigo.EventTickets.csproj` (`PackageReference`) a musí být stejná jako v oficiálním pluginu nopCommerce
Google Authenticator, jinak nopCommerce hlásí kolizi sestav. Postup při kolizi je v README pluginu, v tomto
repozitáři se verze mění přímo v `.csproj` (zmínky o skriptu `tools/build-plugins-4.80.py` se týkají interního
sestavovacího nástroje autora).

## Changelog repozitáře

- 2026-12-12: šablona FW - pre-production 1.0.132 (předtím 1.0.90): texty šablony v databázi ve 12 jazycích, okna Doprava a ceny a Často kladené otázky, ověření ID sponzora, cena za dávku u kapslí a tablet, přepracovaný košík a pokladna na mobilu, písmo Inter. Před nahráním je nutné naimportovat texty, souhrn změn je v [README šablony](FW-pre-production/README.md#changelog).
- 2026-12-09: tagy předprodukčních verzí přejmenované na `<SystémovýNázev>-v<verze>-preprod`.
- 2026-12-09: instalační ZIPy pluginů znovu sestavené bez cesty k disku, na kterém se sestavovalo (v `.csproj` nastavení `PathMap`, v DLL a PDB je místo ní `/_/<projekt>`). Zdrojový kód a verze beze změny.
- 2026-12-09: přidány pluginy Akce 3+1 zdarma 2.11.2, Doprava zdarma 2.1.2, Dárek zdarma 2.3.1, Zrovna v akci 2.1.0, Úvodní banner 1.0.0, Piktogramy a štítky 2.0.0, Vzhled e-mailů 2.2.3, Odstoupení od smlouvy 2.1.1 a šablona FW - pre-production 1.0.90 (předprodukční)
- 2026-11-20: Fermatigo.EventTickets 1.11.0, přidán instalační ZIP, popsáno uspořádání repozitáře
