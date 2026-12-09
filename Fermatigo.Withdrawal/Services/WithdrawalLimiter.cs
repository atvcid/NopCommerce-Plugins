using System.Collections.Concurrent;

namespace Fermatigo.Withdrawal.Services;

/// <summary>
/// Omezení počtu odeslaných odstoupení, aby formulář nešel zneužít k rozesílání pošty jménem obchodu.
/// Počítá se v paměti procesu (po restartu se nuluje, při více instancích má každá vlastní počítadlo):
/// nejvýš <see cref="PerEmail"/> odeslání na jednu e-mailovou adresu a <see cref="PerIp"/> z jedné
/// IP adresy za hodinu. Přihlášený zákazník a host mají stejný limit.
/// </summary>
public static class WithdrawalLimiter
{
    public const int PerEmail = 3;
    public const int PerIp = 6;
    private static readonly TimeSpan Window = TimeSpan.FromHours(1);
    private const int MaxKeys = 20000;

    private static readonly ConcurrentDictionary<string, List<DateTime>> Hits = new(StringComparer.OrdinalIgnoreCase);

    private static int Count(string key, DateTime now)
    {
        if (!Hits.TryGetValue(key, out var list))
            return 0;
        lock (list)
        {
            list.RemoveAll(t => now - t > Window);
            return list.Count;
        }
    }

    private static void Add(string key, DateTime now)
    {
        var list = Hits.GetOrAdd(key, _ => new List<DateTime>());
        lock (list)
            list.Add(now);
    }

    /// <summary>True = smí se odeslat (a odeslání se rovnou započítá).</summary>
    public static bool TryAcquire(string? ip, string email)
    {
        var now = DateTime.UtcNow;
        var ipKey = "ip:" + (string.IsNullOrWhiteSpace(ip) ? "?" : ip.Trim());
        var mailKey = "mail:" + email.Trim();

        if (Hits.Count > MaxKeys)
        {
            // úklid starých záznamů, ať slovník neroste donekonečna
            foreach (var pair in Hits)
            {
                bool empty;
                lock (pair.Value)
                {
                    pair.Value.RemoveAll(t => now - t > Window);
                    empty = pair.Value.Count == 0;
                }
                if (empty)
                    Hits.TryRemove(pair.Key, out _);
            }
        }

        if (Count(ipKey, now) >= PerIp || Count(mailKey, now) >= PerEmail)
            return false;
        Add(ipKey, now);
        Add(mailKey, now);
        return true;
    }
}
