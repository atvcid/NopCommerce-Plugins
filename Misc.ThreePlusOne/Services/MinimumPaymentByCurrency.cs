using System.Globalization;

namespace Nop.Plugin.Misc.ThreePlusOne.Services;

/// <summary>
/// 2.4.0: převod nastavení "EUR:4;PLN:20" (minimální doplatek při platbě PV body v jednotlivých měnách).
/// </summary>
public static class MinimumPaymentByCurrency
{
    public static Dictionary<string, decimal> Parse(string value)
    {
        var result = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in (value ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var pair = part.Split(':', 2, StringSplitOptions.TrimEntries);
            if (pair.Length == 2 && pair[0].Length > 0
                && decimal.TryParse(pair[1].Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount)
                && amount >= decimal.Zero)
                result[pair[0].ToUpperInvariant()] = amount;
        }

        return result;
    }

    public static string Format(IDictionary<string, decimal> values)
    {
        return string.Join(";", values
            .Where(v => !string.IsNullOrWhiteSpace(v.Key) && v.Value >= decimal.Zero)
            .OrderBy(v => v.Key, StringComparer.OrdinalIgnoreCase)
            .Select(v => v.Key.ToUpperInvariant() + ":" + v.Value.ToString("0.####", CultureInfo.InvariantCulture)));
    }
}
