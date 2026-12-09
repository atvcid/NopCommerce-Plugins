namespace Nop.Plugin.Misc.FreeShippingProgress.Services;

/// <summary>
/// Hranice dopravy zdarma pro jednu zemi. Částka je v měně pravidla
/// (prázdná měna = hlavní měna obchodu). Autor Tom Tomčo.
/// </summary>
public class FreeShippingRule
{
    public string Country { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public decimal Amount { get; set; }

    public static List<FreeShippingRule> Parse(string? rulesJson, string? legacyJson)
    {
        var list = new List<FreeShippingRule>();
        var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        if (!string.IsNullOrWhiteSpace(rulesJson))
        {
            try
            {
                list = System.Text.Json.JsonSerializer.Deserialize<List<FreeShippingRule>>(rulesJson, options) ?? new();
            }
            catch { list = new(); }
        }
        else if (!string.IsNullOrWhiteSpace(legacyJson))
        {
            try
            {
                var dict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, decimal>>(legacyJson) ?? new();
                list = dict.Select(kv => new FreeShippingRule { Country = kv.Key, Currency = string.Empty, Amount = kv.Value }).ToList();
            }
            catch { list = new(); }
        }

        return list
            .Where(r => !string.IsNullOrWhiteSpace(r.Country) && r.Amount >= 0)
            .Select(r => new FreeShippingRule
            {
                Country = r.Country.Trim().ToUpperInvariant(),
                Currency = (r.Currency ?? string.Empty).Trim().ToUpperInvariant(),
                Amount = r.Amount
            })
            .ToList();
    }
}
