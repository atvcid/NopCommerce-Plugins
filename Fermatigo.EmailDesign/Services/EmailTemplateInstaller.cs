using System.Text.Json;
using Nop.Core.Domain.Messages;
using Nop.Core.Infrastructure;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;

namespace Fermatigo.EmailDesign.Services;

/// <summary>
/// Zapíše šablony e-mailů ze souboru Content/sablony.json do šablon zpráv nopCommerce
/// (výchozí text + překlad pro každý jazyk podle kódu jazyka, chybějící jazyk dostane angličtinu).
/// Před prvním zápisem uloží zálohu původních šablon do nastavení, odinstalace je z ní vrátí.
/// </summary>
public class EmailTemplateInstaller
{
    public const string ZalohaKlic = "fermatigoemaildesign.zaloha";
    private const string Skupina = "MessageTemplate";

    private readonly ILanguageService _languageService;
    private readonly ILocalizationService _localizationService;
    private readonly ILocalizedEntityService _localizedEntityService;
    private readonly ILogger _logger;
    private readonly IMessageTemplateService _messageTemplateService;
    private readonly INopFileProvider _fileProvider;
    private readonly ISettingService _settingService;

    public EmailTemplateInstaller(ILanguageService languageService,
        ILocalizationService localizationService,
        ILocalizedEntityService localizedEntityService,
        ILogger logger,
        IMessageTemplateService messageTemplateService,
        INopFileProvider fileProvider,
        ISettingService settingService)
    {
        _languageService = languageService;
        _localizationService = localizationService;
        _localizedEntityService = localizedEntityService;
        _logger = logger;
        _messageTemplateService = messageTemplateService;
        _fileProvider = fileProvider;
        _settingService = settingService;
    }

    private sealed record Text(string Subject, string Body);

    private sealed class Zaloha
    {
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public Dictionary<int, Text> Preklady { get; set; } = new();
    }

    private (string vychozi, Dictionary<string, Dictionary<string, Text>> sablony) Nacti()
    {
        var cesta = _fileProvider.MapPath("~/Plugins/Fermatigo.EmailDesign/Content/sablony.json");
        using var doc = JsonDocument.Parse(_fileProvider.ReadAllText(cesta, System.Text.Encoding.UTF8));
        var vychozi = doc.RootElement.GetProperty("vychozi").GetString() ?? "cs";
        var sablony = new Dictionary<string, Dictionary<string, Text>>();
        foreach (var s in doc.RootElement.GetProperty("sablony").EnumerateObject())
        {
            var jazyky = new Dictionary<string, Text>(StringComparer.OrdinalIgnoreCase);
            foreach (var j in s.Value.EnumerateObject())
                jazyky[j.Name] = new Text(j.Value.GetProperty("Subject").GetString() ?? "", j.Value.GetProperty("Body").GetString() ?? "");
            sablony[s.Name] = jazyky;
        }
        return (vychozi, sablony);
    }

    /// <summary>
    /// 2.2.2: řádek s uplatněnými PV body v součtech e-mailu objednávky (zdroj Messages.Order.RewardPoints).
    /// Místo „PV body (100):“ zní „Uplatněné PV body:“, počet bodů se nevypisuje. Jazyk, který tu není, se nemění.
    /// </summary>
    private static readonly Dictionary<string, string> UplatnenePv = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cs"] = "Uplatněné PV body:",
        ["sk"] = "Uplatnené PV body:",
        ["en"] = "Redeemed PV points:",
        ["de"] = "Eingelöste PV-Punkte:",
        ["pl"] = "Wykorzystane punkty PV:",
        ["ru"] = "Использованные PV-баллы:",
        ["ro"] = "Puncte PV folosite:",
        ["hu"] = "Beváltott PV pontok:",
        ["fr"] = "Points PV utilisés :",
        ["it"] = "Punti PV utilizzati:",
        ["es"] = "Puntos PV canjeados:",
        ["lt"] = "Panaudoti PV taškai:"
    };

    /// <summary>Nastaví texty e-mailů, které nejsou v šablonách, ale v jazykových zdrojích (viz UplatnenePv).</summary>
    public async Task NastavTextyAsync()
    {
        foreach (var jazyk in await _languageService.GetAllLanguagesAsync(showHidden: true))
        {
            if (!UplatnenePv.TryGetValue(Kod(jazyk.LanguageCulture), out var text))
                continue;
            await _localizationService.AddOrUpdateLocaleResourceAsync(
                new Dictionary<string, string> { ["Messages.Order.RewardPoints"] = text }, jazyk.Id);
        }
    }

    private static string Kod(string culture) => (culture ?? "en").Split('-')[0].ToLowerInvariant();

    /// <summary>Zapíše šablony. Zálohu původních vytvoří jen tehdy, když ještě není.</summary>
    public async Task<int> PouzijAsync()
    {
        var (vychozi, data) = Nacti();
        var jazyky = await _languageService.GetAllLanguagesAsync(showHidden: true);
        var sablony = await _messageTemplateService.GetAllMessageTemplatesAsync(0);

        var maZalohu = !string.IsNullOrEmpty(await _settingService.GetSettingByKeyAsync<string>(ZalohaKlic));
        var zaloha = new Dictionary<int, Zaloha>();
        var pocet = 0;

        foreach (var sablona in sablony)
        {
            if (!data.TryGetValue(sablona.Name, out var texty))
                continue;

            if (!maZalohu)
            {
                var z = new Zaloha { Subject = sablona.Subject, Body = sablona.Body };
                foreach (var jazyk in jazyky)
                {
                    var predmet = await _localizedEntityService.GetLocalizedValueAsync(jazyk.Id, sablona.Id, Skupina, nameof(MessageTemplate.Subject));
                    var telo = await _localizedEntityService.GetLocalizedValueAsync(jazyk.Id, sablona.Id, Skupina, nameof(MessageTemplate.Body));
                    if (!string.IsNullOrEmpty(predmet) || !string.IsNullOrEmpty(telo))
                        z.Preklady[jazyk.Id] = new Text(predmet ?? "", telo ?? "");
                }
                zaloha[sablona.Id] = z;
            }

            var zaklad = texty.GetValueOrDefault(vychozi) ?? texty.Values.First();
            sablona.Subject = zaklad.Subject;
            sablona.Body = zaklad.Body;
            await _messageTemplateService.UpdateMessageTemplateAsync(sablona);

            foreach (var jazyk in jazyky)
            {
                var t = texty.GetValueOrDefault(Kod(jazyk.LanguageCulture)) ?? texty.GetValueOrDefault("en") ?? zaklad;
                await _localizedEntityService.SaveLocalizedValueAsync(sablona, x => x.Subject, t.Subject, jazyk.Id);
                await _localizedEntityService.SaveLocalizedValueAsync(sablona, x => x.Body, t.Body, jazyk.Id);
            }
            pocet++;
        }

        if (!maZalohu && zaloha.Count > 0)
            await _settingService.SetSettingAsync(ZalohaKlic, JsonSerializer.Serialize(zaloha));

        await _logger.InformationAsync($"Fermatigo vzhled e-mailů: zapsáno {pocet} šablon v {jazyky.Count} jazycích.");
        return pocet;
    }

    /// <summary>Vrátí šablony ze zálohy (při odinstalaci pluginu).</summary>
    public async Task ObnovAsync()
    {
        var json = await _settingService.GetSettingByKeyAsync<string>(ZalohaKlic);
        if (string.IsNullOrEmpty(json))
            return;
        var zaloha = JsonSerializer.Deserialize<Dictionary<int, Zaloha>>(json) ?? new();
        var jazyky = await _languageService.GetAllLanguagesAsync(showHidden: true);

        foreach (var (id, z) in zaloha)
        {
            var sablona = await _messageTemplateService.GetMessageTemplateByIdAsync(id);
            if (sablona == null)
                continue;
            sablona.Subject = z.Subject;
            sablona.Body = z.Body;
            await _messageTemplateService.UpdateMessageTemplateAsync(sablona);
            foreach (var jazyk in jazyky)
            {
                var t = z.Preklady.GetValueOrDefault(jazyk.Id);
                //prázdná hodnota záznam překladu smaže
                await _localizedEntityService.SaveLocalizedValueAsync(sablona, x => x.Subject, t?.Subject ?? string.Empty, jazyk.Id);
                await _localizedEntityService.SaveLocalizedValueAsync(sablona, x => x.Body, t?.Body ?? string.Empty, jazyk.Id);
            }
        }

        var nastaveni = await _settingService.GetSettingAsync(ZalohaKlic);
        if (nastaveni != null)
            await _settingService.DeleteSettingAsync(nastaveni);
        await _logger.InformationAsync($"Fermatigo vzhled e-mailů: obnoveno {zaloha.Count} původních šablon.");
    }
}
