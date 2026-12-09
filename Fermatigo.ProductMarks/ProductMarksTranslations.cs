namespace Fermatigo.ProductMarks;

/// <summary>
/// Vestavěné překlady výchozích piktogramů, štítků a popisku seznamu.
/// Pořadí, ve kterém plugin hledá text pro jazyk návštěvníka:
/// 1. překlad zadaný v adminu (lokalizace možnosti atributu, jazykový řetězec),
/// 2. vestavěný překlad podle kultury jazyka (cs, sk, en, de, pl, hu, ro, sl, hr, it, fr, es, lt),
/// 3. pro jiné jazyky angličtina, u vlastních možností bez překladu jejich základní název.
/// </summary>
public static class ProductMarksTranslations
{
    /// <summary>Klíč popisku seznamu piktogramů pro čtečky obrazovky.</summary>
    public const string ListLabelKey = "@list-label";

    /// <summary>Jazyk, ve kterém jsou založené základní názvy možností.</summary>
    public const string BaseCulture = "cs";

    public const string FallbackCulture = "en";

    private static readonly string[] Keys =
    {
        "Bez použití mléčných surovin",
        "Receptura rostlinného původu",
        "Bez GMO",
        "Bez histaminových surovin",
        "Bez lepkových surovin",
        "Vhodné pro vegany",
        "Novinka",
        "Top",
        "3+1",
        "Výhodné balení",
        "Bez přidaného cukru",
        ListLabelKey
    };

    private static readonly Dictionary<string, string[]> Texts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cs"] = new[] { "Bez použití mléčných surovin", "Receptura rostlinného původu", "Bez GMO", "Bez histaminových surovin", "Bez lepkových surovin", "Vhodné pro vegany", "Novinka", "Top", "3+1", "Výhodné balení", "Bez přidaného cukru", "Vlastnosti produktu" },
        ["sk"] = new[] { "Bez použitia mliečnych surovín", "Receptúra rastlinného pôvodu", "Bez GMO", "Bez histamínových surovín", "Bez lepkových surovín", "Vhodné pre vegánov", "Novinka", "Top", "3+1", "Výhodné balenie", "Bez pridaného cukru", "Vlastnosti produktu" },
        ["en"] = new[] { "Free from dairy ingredients", "Plant-based recipe", "GMO-free", "Free from histamine-containing ingredients", "Free from gluten-containing ingredients", "Suitable for vegans", "New", "Top", "3+1", "Value pack", "No added sugar", "Product features" },
        ["de"] = new[] { "Ohne Milchzutaten", "Rezeptur pflanzlichen Ursprungs", "Ohne GVO", "Ohne histaminhaltige Zutaten", "Ohne glutenhaltige Zutaten", "Für Veganer geeignet", "Neu", "Top", "3+1", "Vorteilspackung", "Ohne Zuckerzusatz", "Produkteigenschaften" },
        ["pl"] = new[] { "Bez składników mlecznych", "Receptura pochodzenia roślinnego", "Bez GMO", "Bez składników zawierających histaminę", "Bez składników zawierających gluten", "Odpowiedni dla wegan", "Nowość", "Top", "3+1", "Opakowanie ekonomiczne", "Bez dodatku cukru", "Cechy produktu" },
        ["hu"] = new[] { "Tejtermék-összetevők nélkül", "Növényi eredetű receptúra", "GMO-mentes", "Hisztamintartalmú összetevők nélkül", "Gluténtartalmú összetevők nélkül", "Vegánoknak is alkalmas", "Újdonság", "Top", "3+1", "Előnyös kiszerelés", "Hozzáadott cukor nélkül", "Termékjellemzők" },
        ["ro"] = new[] { "Fără ingrediente lactate", "Rețetă de origine vegetală", "Fără OMG", "Fără ingrediente cu histamină", "Fără ingrediente cu gluten", "Potrivit pentru vegani", "Noutate", "Top", "3+1", "Pachet avantajos", "Fără zahăr adăugat", "Caracteristicile produsului" },
        ["sl"] = new[] { "Brez mlečnih sestavin", "Recept rastlinskega izvora", "Brez GSO", "Brez sestavin s histaminom", "Brez sestavin z glutenom", "Primerno za vegane", "Novost", "Top", "3+1", "Ugodno pakiranje", "Brez dodanega sladkorja", "Lastnosti izdelka" },
        ["hr"] = new[] { "Bez mliječnih sastojaka", "Receptura biljnog podrijetla", "Bez GMO-a", "Bez sastojaka s histaminom", "Bez sastojaka s glutenom", "Pogodno za vegane", "Novo", "Top", "3+1", "Povoljno pakiranje", "Bez dodanog šećera", "Svojstva proizvoda" },
        ["it"] = new[] { "Senza ingredienti lattiero-caseari", "Ricetta di origine vegetale", "Senza OGM", "Senza ingredienti contenenti istamina", "Senza ingredienti contenenti glutine", "Adatto ai vegani", "Novità", "Top", "3+1", "Confezione conveniente", "Senza zuccheri aggiunti", "Caratteristiche del prodotto" },
        ["fr"] = new[] { "Sans ingrédients laitiers", "Formule d'origine végétale", "Sans OGM", "Sans ingrédients contenant de l'histamine", "Sans ingrédients contenant du gluten", "Convient aux végans", "Nouveauté", "Top", "3+1", "Format avantageux", "Sans sucre ajouté", "Caractéristiques du produit" },
        ["es"] = new[] { "Sin ingredientes lácteos", "Receta de origen vegetal", "Sin OMG", "Sin ingredientes con histamina", "Sin ingredientes con gluten", "Apto para veganos", "Novedad", "Top", "3+1", "Pack ahorro", "Sin azúcar añadido", "Características del producto" },
        ["lt"] = new[] { "Be pieno žaliavų", "Augalinės kilmės receptūra", "Be GMO", "Be histamino turinčių žaliavų", "Be glitimo turinčių žaliavų", "Tinka veganams", "Naujiena", "Top", "3+1", "Ekonominė pakuotė", "Be pridėtinio cukraus", "Produkto savybės" }
    };

    /// <summary>Dvoupísmenný kód jazyka z kultury nopCommerce (en-US → en).</summary>
    public static string Lang(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
            return FallbackCulture;
        var dash = culture.IndexOf('-');
        return (dash > 0 ? culture[..dash] : culture).Trim().ToLowerInvariant();
    }

    public static bool HasCulture(string? culture) => Texts.ContainsKey(Lang(culture));

    private static int IndexOf(string baseName)
    {
        var slug = ProductMarksDefaults.Slug(baseName);
        for (var i = 0; i < Keys.Length; i++)
            if (Keys[i] == baseName || ProductMarksDefaults.Slug(Keys[i]) == slug)
                return i;
        return -1;
    }

    /// <summary>Vestavěný překlad pro jazyk, jen pokud ho plugin pro tuto kulturu zná.</summary>
    public static string? GetExact(string baseName, string? culture)
    {
        var index = IndexOf(baseName);
        return index >= 0 && Texts.TryGetValue(Lang(culture), out var texts) ? texts[index] : null;
    }

    /// <summary>Vestavěný překlad, pro neznámý jazyk anglicky, pro neznámý text null.</summary>
    public static string? Get(string baseName, string? culture)
    {
        var index = IndexOf(baseName);
        if (index < 0)
            return null;
        return (Texts.TryGetValue(Lang(culture), out var texts) ? texts : Texts[FallbackCulture])[index];
    }
}
