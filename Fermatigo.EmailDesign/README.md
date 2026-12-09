# Fermatigo vzhled e-mailů (Fermatigo.EmailDesign)

Plugin pro nopCommerce 4.80, autor Tom Tomčo. Verze 2.2.3.

Stav: předprodukční (testováno na testovací instanci, na produkčním e-shopu zatím nenasazeno).

E-maily, které nopCommerce posílá zákazníkům, dostanou vzhled e-shopu Fermatigo World: logo, zelená linka,
tmavě modrá tlačítka, přehledné bloky s adresami, tabulka položek v barvách e-shopu a patička s údaji firmy.
Texty jsou v 11 jazycích (čeština, angličtina, slovenština, polština, němčina, ruština, rumunština,
maďarština, francouzština, italština, španělština). Zákazník dostane e-mail v jazyce, ve kterém nakupoval.

## Co plugin dělá

1. **Šablony zpráv.** Instalace přepíše 25 šablon pro zákazníky (Systém → Šablony zpráv): výchozí text
   česky a překlad pro každý jazyk e-shopu podle kódu jazyka (cs, en, sk…). Jazyk, pro který překlad není,
   dostane angličtinu. Aktivaci šablon (zaškrtnutí *Aktivní*) ani e-mailový účet plugin nemění.
2. **Tabulka položek.** Tokeny `%Order.Product(s)%` a `%Shipment.Product(s)%` vykreslí položky ve vzhledu
   e-shopu: název, množství × cena, vlastnosti položky (např. „Číslo testu“ tučně), odkaz ke stažení,
   součty a tmavě modrý řádek „Objednávka celkem“. Součty (sleva, doprava, DPH, poukazy, body) počítá
   původní nopCommerce, plugin mění jen vzhled. Plugin k tomu nahrazuje službu IMessageTokenProvider.
3. **Výdejní místo nebo box (od 2.1.0).** Pluginy dopravců (GLS ParcelShop, Zásilkovna) drží vybrané
   místo jen ve svém widgetu v pokladně a k objednávce ho neuloží. Šablona Fermatigo (od 1.0.62) ho při výběru
   pošle na adresu `/plugins/fw-email/vydejni-misto`, plugin ho uloží k zákazníkovi a po dokončení objednávky
   k objednávce (atribut `Fermatigo.PickupPoint`) a do poznámky objednávky v administraci („Výdejní místo: …“).
   E-maily ho vypíšou pod způsobem dodání, šablony zpráv se kvůli tomu nemění (doplní se token `%Order.ShippingMethod%`).
4. **Záloha.** Před prvním zápisem uloží původní šablony do nastavení `fermatigoemaildesign.zaloha`.
   Odinstalace pluginu je z této zálohy vrátí.

Šablony: objednávka přijata, zaplacena, připravuje se, vyřízena, zrušena, vrácení peněz, zásilka odeslána,
doručena, připravena k vyzvednutí, uvítání, aktivace účtu, potvrzení nového e-mailu, obnovení hesla,
přihlášení a odhlášení novinek, znovu skladem, zpráva k objednávce, žádost o vrácení a změna jejího stavu,
odpověď na recenzi, dárkový poukaz, tip pro přítele, seznam přání, opakovaná platba zrušena a nezdařená.
Od verze 1.1.0 i 6 upozornění pro obchod (nová objednávka, zaplaceno, vrácení peněz, žádost o vrácení, nový zákazník, kontaktní formulář): česky ve všech jazycích, protože nopCommerce je posílá v jazyce administrace. Mají tlačítko do administrace a kontakt na zákazníka. Ostatní e-maily pro obchod zůstávají beze změny.

Průběh objednávky ukazuje jen dva kroky, *Přijata* a *Zaplacena*. U osobního odběru je místo doručovací
adresy *Místo vyzvednutí*.

## Doručitelnost (aby e-maily nekončily ve spamu)

Šablony jsou postavené pro Gmail, Seznam, Outlook i Apple Mail: rozložení z tabulek, šířka 600 px, styly přímo
u prvků, jediný obrázek (logo) s popisem, žádné skripty, formuláře ani externí styly, skrytý úvodní text,
odkazy jen na vlastní doménu, velikost kolem 10 kB (Gmail zkracuje až nad 102 kB).

O spamu ale víc než vzhled rozhoduje nastavení domény odesílatele:
- **SPF** domény fermatigo.world povoluje jen server 46.36.37.84 (`-all`). E-shop musí posílat přes SMTP tohoto
  serveru, jinak e-maily neprojdou.
- **DMARC** je `p=quarantine`, takže e-mail, který neprojde SPF ani DKIM, skončí ve spamu.
- **DKIM**: ověřte v Gmailu u přijaté zprávy *Zobrazit originál*, že SPF, DKIM i DMARC jsou PASS.

## Úpravy textů

Texty a vzhled se generují interním nástrojem autora (`tools/emaily/`, není součástí tohoto repozitáře); výsledek je v `Content/sablony.json`.
Po úpravě spusťte `python3 tools/emaily/generuj.py` (vytvoří `Content/sablony.json` a náhledy
v `emaily/nahledy/`), zvyšte verzi v `plugin.json` a plugin sestavte. Aktualizace pluginu šablony zapíše
znovu, ruční úpravy šablon v administraci se tím přepíšou.

Logo v e-mailu je `Content/logo-email.png`, adresa `%Store.URL%Plugins/Fermatigo.EmailDesign/Content/logo-email.png`. Musí být dostupné z internetu: Gmail stahuje obrázky přes vlastní servery, proto se v e-mailech z testovací instance (adresa v místní síti) logo nezobrazí.

Kód tabulky položek vychází z nopCommerce 4.80 (`MessageTokenProvider`). Při přechodu na jinou verzi
nopCommerce zkontrolujte `Services/FwMessageTokenProvider.cs`.

## Instalace

1. V administraci Konfigurace → Místní pluginy → Nahrát plugin nebo motiv, vybrat ZIP z [instalace](../instalace/).
2. U pluginu kliknout na Instalovat (při aktualizaci tento krok odpadá) a restartovat aplikaci.

## Data a soukromí

Plugin mění jen vzhled e-mailových šablon nopCommerce. Výdejní místo, které zákazník vybere v pokladně, uloží k zákazníkovi a po dokončení k objednávce (GenericAttribute), aby ho mohl uvést v e-mailu. Nic neposílá mimo e-shop.

## Známá omezení

- Adresa pro uložení výdejního místa (`plugins/fw-email/vydejni-misto`) nekontroluje antiforgery token. Zapisuje jen výdejní místo k aktuálnímu zákazníkovi (přihlášenému nebo anonymnímu), data jiných zákazníků změnit nejde. Cizí stránka by ale teoreticky mohla zákazníkovi, který má e-shop otevřený, podstrčit jiné výdejní místo (CSRF).

## Sestavení

```bash
cd Fermatigo.EmailDesign
dotnet build -c Release -p:NopLibs=/cesta/k/nopcommerce/app
```

## Changelog

### 2.2.3 (9. 12. 2026)
- Logo v hlavičce e-mailu má bílý zaoblený podklad přímo v obrázku, takže je čitelné i v tmavém režimu (Gmail, Apple Mail). Ve světlém režimu na bílé kartě podklad není vidět. Adresa obrázku má `?v=2`, aby poštovní klienti nevzali staré logo z mezipaměti.

### 2.2.2 (9. 12. 2026)
- Řádek s uplatněnými PV body v součtech e-mailu objednávky: místo „PV body (100):“ „Uplatněné PV body:“ ve 12 jazycích (zdroj `Messages.Order.RewardPoints`, nastaví se při instalaci a aktualizaci pluginu).

### 2.2.1 (8. 12. 2026)
- Oprava: PV body objednávky = `PV.Total` objednávky. Hierix ho ukládá už po odečtu kusů zdarma z akce 3+1, `PV.Free` je jen informace a znovu se neodečítá (verze 2.2.0 odečítala podruhé: 4 ks po 22 PV s jedním zdarma ukázaly 44 PV místo 66 PV).

### 2.2.0 (8. 12. 2026)
- V součtech e-mailů objednávky přibyl řádek „PV body objednávky“ (v jazyce zákazníka), nad řádkem Objednávka celkem. Hodnota je z pluginu PV bodů (Hierix): `PV.Total` minus `PV.Free` objednávky (GenericAttribute), tedy bez kusů zdarma z akce 3+1, např. 88 − 22 = 66 PV.
- Když Hierix hodnoty k objednávce ještě nezapsal (e-mail „Objednávka přijata“ vzniká hned při dokončení), použijí se hodnoty košíku zákazníka, jen u objednávky mladší 10 minut. Bez PV bodů z tohoto pluginu se řádek neukáže.

### 2.1.0 (8. 12. 2026)
- Vybrané výdejní místo nebo box v e-mailech objednávky: pod „Doprava“ (např. „GLS - Výdejní místa včetně boxů“) přibude řádek „Výdejní místo: název (kód)“, v jazyce zákazníka. Platí pro e-maily zákazníkovi i obchodu (přijata, zaplacena, odeslána a další se způsobem dodání).
- Vybrané místo se uloží k objednávce a zapíše do poznámky objednávky v administraci.
- Potřebuje šablonu Fermatigo 1.0.62 a novější (posílá vybrané místo z pokladny).
- Při aktualizaci plugin znovu zapíše své šablony zpráv (stejně jako dosud). Ruční úpravy šablon v administraci se přepíšou.

### 2.0.0 (2. 12. 2026)
- Verze pro ostrý e-shop (řada pre-production). Funkčně odpovídá verzi 1.3.0, číslo 2.0.0 je vyšší než všechny dřívější balíčky, aby nešly zaměnit.

### 1.3.0 (2. 12. 2026)
- Bezpečné podmínky v šablonách: text zákazníka (jméno, firma, druhý řádek adresy, vzkaz, komentář) už není v podmínkách `%if (...)`. Plugin ke každému textovému tokenu doplňuje logický token `%Název.NotEmpty%` (třída `FwTokenizer`) a šablony používají jen ten. Dřív uvozovka ve jménu smazala oslovení a připravený text ve firmě se vyhodnotil jako výraz (při testu 572 MB paměti na jeden e-mail).
- `tools/emaily/generuj.py` zastaví sestavení, když je v podmínce textový token.
- Vlastní šablony v administraci: místo `%if (%Token% != "")` pište `%if (%Token.NotEmpty%)`.

### 1.2.3 (2. 12. 2026)
- Polské e-maily sjednocené na tykání (Ty), stejně jako polský web.

### 1.2.2 (2. 12. 2026)
- Opravy překladů po nezávislém auditu rodilými mluvčími ve všech jazycích (2. 12. 2026).

### 1.2.1 (2. 12. 2026)
- Opravy litevských textů po nezávislém auditu rodilým mluvčím (2. 12. 2026).

### 1.2.0 (2. 12. 2026)
- Šablony e-mailů pro zákazníky i v litevštině (jazyk LT). Aktualizace pluginu je zapíše do všech jazyků.

### 1.1.2
- Opravy překladů po nezávislém auditu (zpráva `emaily/AUDIT-PREKLADU.md`): němčina malé písmeno po oslovení a „Onlineshop“, polština velké písmeno po oslovení, italské a španělské kalky, francouzské pevné mezery, drobnosti v en, sk, ru, ro, hu.

### 1.1.1
- Upozornění pro obchod: neutrální formulace „nová objednávka od zákazníka…“ (shoda i u ženských jmen).

### 1.1.0
- Upozornění pro obchod ve stejném vzhledu (6 šablon, česky), tlačítko do administrace a kontakt na zákazníka.
- Vlastní ikonka pluginu (obálka).

### 1.0.3
- Poznámka pod e-mailem větším písmem (12 px), lépe čitelná.

### 1.0.2
- Patička: adresa firmy na samostatném řádku, PSČ se nezalomí.

### 1.0.1
- Osobní odběr: místo doručovací adresy „Místo vyzvednutí“. Popisky součtů bez dvojtečky.

### 1.0.0
- První verze: 25 šablon pro zákazníky v 11 jazycích, tabulka položek ve vzhledu e-shopu, záloha a obnovení původních šablon.
