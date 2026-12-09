# Fermatigo.Withdrawal (odstoupení od smlouvy)

Verze 2.1.1 · autor Tom Tomčo · nopCommerce 4.80

Stav: předprodukční (testováno na testovací instanci, na produkčním e-shopu zatím nenasazeno).

## K čemu slouží

Tlačítko a formulář pro odstoupení od smlouvy online podle nového § 1830a občanského zákoníku
(„tlačítková novela“, transpozice čl. 11a směrnice 2011/83/EU ve znění směrnice (EU) 2023/2673).
Směrnice platí od 19. 6. 2026, česká novela má nabýt účinnosti 1. 1. 2027.

Požadavky zákona a jak je plugin plní:

| Požadavek | Řešení |
|---|---|
| Výrazné tlačítko s jednoznačným nápisem, dostupné po celou lhůtu | „Odstoupit od smlouvy“ v patičce na každé stránce (šablona Fermatigo od 1.77.0), v zápatí i jako odkaz ve sloupci Zákaznický servis |
| Spotřebitel uvede nebo potvrdí jméno, identifikaci smlouvy a e-mail pro potvrzení | Povinná pole Jméno a příjmení, Číslo objednávky, E-mail. Přihlášenému se jméno a e-mail předvyplní a nabídnou se jeho objednávky |
| Důvod nesmí být povinný | Důvod je nepovinný a stránka to říká |
| Druhý krok s tlačítkem „Potvrdit odstoupení od smlouvy“ | Krok Zkontrolujte údaje s tlačítkem Potvrdit odstoupení od smlouvy a odkazem Upravit údaje |
| Potvrzení o přijetí bez zbytečného odkladu na trvalém nosiči, s obsahem odstoupení a datem a časem | E-mail zákazníkovi v jeho jazyce: potvrzení, kopie všech údajů, datum a čas odeslání |

## Storno nezaplacené objednávky (od 2.1.0)

Zákazník si v **Moje objednávky** sám stornuje objednávku, kterou ještě nezaplatil (dřív samostatný plugin Fermatigo.OrderCancel 1.0.0, ten se už nepoužívá).

- Tlačítko **Stornovat objednávku** v seznamu Moje objednávky i v detailu objednávky. Ukáže se jen u objednávky přihlášeného zákazníka se stavem platby **Čeká**, která není dokončená ani zrušená. Na stavu dopravy nezáleží. U takové objednávky se schová Vrátit výrobek(ky). Zaplacená objednávka má dál jen Vrátit.
- Po potvrzení dotazu proběhne storno stejně jako **Zrušit objednávku** v administraci (`IOrderProcessingService.CancelOrderAsync` s upozorněním zákazníka): stav Zrušeno, vrácení skladu a věrnostních bodů, e-mail zákazníkovi podle šablony OrderCancelled.CustomerNotification.
- K objednávce se zapíše interní poznámka, do protokolu aktivit záznam EditOrder.
- E-shopu přijde e-mail „Storno objednávky N zákazníkem“ (číslo, datum, zákazník, e-mail, částka, platba, doprava, odkaz do administrace) na adresu **E-mail pro odstoupení a storno**, prázdné pole = výchozí e-mailový účet. Odpověď jde zákazníkovi.
- Podmínky se kontrolují znovu na serveru (antiforgery token). Adresa `POST /plugins/fw-storno/{id}`.
- Technicky jde o widget v zóně `body_end_html_tag_before`, zapne se sám při instalaci i při aktualizaci ze starší verze. Vypíná se v nastavení pluginu volbou Storno nezaplacené objednávky.
- Texty `Plugins.Fermatigo.Withdrawal.Cancel.Button`, `.Confirm`, `.Error` ve všech 12 jazycích.

## Co se stane po odeslání

1. E-mail správci (česky) na adresu z nastavení, jinak na výchozí e-mailový účet obchodu. Obsahuje všechny údaje, jazyk zákazníka, datum a čas a jestli se objednávka v e-shopu našla (s odkazem do administrace). Odpověď jde rovnou zákazníkovi.
2. Potvrzení o přijetí zákazníkovi (odpověď jde na adresu správce).
3. U nalezené objednávky interní poznámka (zákazník ji nevidí). Objednávka se hledá podle čísla a musí sedět e-mail zákazníka nebo fakturační adresy, nebo musí patřit přihlášenému zákazníkovi.

E-maily jdou přes frontu nopCommerce (Systém → Fronta zpráv), odchází do minuty.

## Nastavení

Konfigurace → Pluginy → Fermatigo odstoupení od smlouvy → Nastavit:
- Zapnuto (vypnutím zmizí tlačítko v patičce a stránka vrací 404),
- Storno nezaplacené objednávky (tlačítko Stornovat v Moje objednávky),
- E-mail pro odstoupení a storno,
- Odkaz pro reklamace (odkaz „Jak reklamovat“, prázdné = stránka Doprava a vrácení `/shipping-returns`),
- Lhůta pro odstoupení ve dnech (jen text na stránce).

Texty: Konfigurace → Jazyky → Textové zdroje, klíče `Plugins.Fermatigo.Withdrawal.*`. Vlastní překlady mají všechny jazyky obchodu: čeština, slovenština, angličtina, němčina, polština, rumunština, maďarština, francouzština, italština, španělština a ruština. Jiný jazyk dostane při instalaci angličtinu.

## Adresy

- `/odstoupeni-od-smlouvy` formulář,
- `/odstoupeni-od-smlouvy/odeslano` potvrzení po odeslání.

## Soukromí

Plugin nic neukládá do vlastních tabulek. Údaje jsou jen v odeslaných e-mailech (fronta zpráv nopCommerce) a v interní poznámce objednávky. Ochrana proti robotům: antiforgery token a skryté pole.

## Upozornění na stránce

Pod úvodem je modrý rámeček: od smlouvy lze odstoupit do 14 dnů bez udání důvodu, zboží je ale potřeba vrátit nepoužité a kompletní, nejlépe v původním obalu. Doplňky stravy a další zboží v uzavřeném obalu, které zákazník po dodání otevřel, z hygienických důvodů vrátit nelze (§ 1837 písm. g) OZ). Klíč `ReturnNote`.

## Instalace

1. V administraci Konfigurace → Místní pluginy → Nahrát plugin nebo motiv, vybrat ZIP z [instalace](../instalace/).
2. U pluginu kliknout na Instalovat (při aktualizaci tento krok odpadá) a restartovat aplikaci.

## Sestavení

```bash
cd Fermatigo.Withdrawal
dotnet build -c Release -p:NopLibs=/cesta/k/nopcommerce/app
```

## Changelog

### 2.1.1 (9. 12. 2026)
- Bezpečnost: přihlášený zákazník je ověřený jen se svou vlastní e-mailovou adresou. Dřív mohl vyplnit cizí adresu a obchod na ni poslal potvrzení s jeho volným textem. Datum objednávky (volný text) jde jen ověřené adrese.
- Příklad e-mailu v README: `jana@example.com`.

### 2.1.0 (8. 12. 2026)
- Storno nezaplacené objednávky zákazníkem v Moje objednávky (převzato ze samostatného pluginu Fermatigo.OrderCancel, který tím končí): bez ohledu na stav dopravy, e-mail e-shopu o stornu, vypínač v nastavení, texty ve 12 jazycích.
- Odkaz „Jak reklamovat“ vede bez vlastního nastavení na stránku Doprava a vrácení `/shipping-returns` (dřív Napište nám).

### 2.0.0 (2. 12. 2026)
- Verze pro ostrý e-shop (řada pre-production). Funkčně odpovídá verzi 1.4.0, číslo 2.0.0 je vyšší než všechny dřívější balíčky, aby nešly zaměnit.

### 1.4.0 (2. 12. 2026)
- Ochrana proti zneužití formuláře k rozesílání pošty jménem obchodu: nejvýš 3 odeslání na jednu e-mailovou adresu a 6 z jedné IP adresy za hodinu (počítá se v paměti aplikace), v kroku potvrzení CAPTCHA obchodu, pokud je zapnutá.
- Přísná kontrola údajů na serveru: e-mail musí být holá adresa (tvar „Jana <jana@example.com>“ se odmítne, dřív prošel a e-maily se pak neodeslaly), jméno bez odkazů, číslo objednávky nejvýš 40 znaků bez odkazů, délky všech polí, bez řídicích znaků.
- Potvrzení zákazníkovi: úplná kopie údajů jde jen na ověřenou adresu (přihlášený zákazník, nebo e-mail sedí na objednávku). Na neověřenou adresu jde potvrzení bez telefonu, zboží, účtu a poznámky. Obchod dostane vždy úplné znění a informaci, jaké potvrzení zákazník dostal.

### 1.3.0 (2. 12. 2026)
- Právní sjednocení všech 12 jazyků (směrnice 2011/83/EU ve znění 2023/2673, § 1829 až 1837 OZ):
  - lhůta 14 dnů je pro odstoupení, zboží se vrací do 14 dnů od odstoupení;
  - vypuštěna podmínka „nepoužité“, nahrazena odpovědností za snížení hodnoty zboží;
  - výjimka jen pro zapečetěné zboží rozpečetěné po dodání (ochrana zdraví, hygiena), podle národního znění zákona;
  - peníze lze zadržet do vrácení zboží nebo doložení jeho odeslání, podle toho, co nastane dříve;
  - tlačítko „Odstoupit od smlouvy zde“ (čl. 11a), v rumunštině vykání.

### 1.2.1 (2. 12. 2026)
- Litevské texty po auditu rodilým mluvčím: přesné zákonné znění výjimky z vrácení (zapečetěné zboží), vrácení peněz až po převzetí zboží nebo doložení jeho odeslání, opravené časy a termíny.

### 1.2.0 (2. 12. 2026)
- Litevské texty stránky i potvrzovacího e-mailu (jazyk LT). Tlačítko „Atsisakyti sutarties čia“.

### 1.1.2 (28. 11. 2026)
- Upozornění doplněné o výjimku: doplňky stravy a další zboží v uzavřeném obalu, které zákazník po dodání otevřel, nelze z hygienických důvodů vrátit (§ 1837 písm. g) OZ).

### 1.1.1 (28. 11. 2026)
- Upozornění na firemní nákupy odstraněné (na stránce i v e-mailu správci). Místo něj stránka říká, že zboží je potřeba vrátit nepoužité a kompletní.

### 1.1.0 (28. 11. 2026)
- Upozornění, že odstoupit do 14 dnů může jen spotřebitel (§ 1829 a § 419 OZ), ne firma nebo podnikatel nakupující pro podnikání.
- E-mail správci upozorní na objednávku s firmou ve fakturační adrese.
- Vlastní překlady pro všech 11 jazyků (přibyla rumunština, maďarština, francouzština, italština, španělština a ruština).

### 1.0.0 (28. 11. 2026)
- První verze: stránka ve dvou krocích, e-mail správci, potvrzení zákazníkovi, poznámka u objednávky, nastavení v administraci, texty v 11 jazycích (5 vlastních překladů).
