using Nop.Core.Domain.Messages;
using Nop.Services.Messages;

namespace Fermatigo.EmailDesign.Services;

/// <summary>
/// Bezpečné podmínky v šablonách e-mailů. nopCommerce vkládá hodnotu tokenu do podmínky
/// <c>%if (...) ... endif%</c> jen obalenou uvozovkami a výraz pak vyhodnotí. Text od zákazníka
/// (jméno, firma, adresa, vzkaz) s uvozovkou podmínku rozbije a jde jím i podstrčit vlastní výraz.
/// Ke každému textovému tokenu proto přidáváme logický token <c>%Název.NotEmpty%</c> (True nebo False)
/// a šablony Fermatigo v podmínkách používají jen logické tokeny, nikdy text.
/// </summary>
public class FwTokenizer : ITokenizer
{
    public const string Suffix = ".NotEmpty";

    // Tokenizer jádra nemá ve 4.80 virtuální metody, proto ho obalujeme místo dědění
    private readonly Tokenizer _inner;

    public FwTokenizer(MessageTemplatesSettings settings)
    {
        _inner = new Tokenizer(settings);
    }

    public string Replace(string template, IEnumerable<Token> tokens, bool htmlEncode)
    {
        var all = tokens?.ToList() ?? new List<Token>();
        var keys = new HashSet<string>(all.Select(t => t.Key), StringComparer.OrdinalIgnoreCase);
        foreach (var token in all.ToList())
        {
            if (token.Value is bool || token.Key.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase))
                continue;
            var key = token.Key + Suffix;
            if (keys.Add(key))
                all.Add(new Token(key, !string.IsNullOrWhiteSpace(token.Value?.ToString())));
        }
        return _inner.Replace(template, all, htmlEncode);
    }
}
