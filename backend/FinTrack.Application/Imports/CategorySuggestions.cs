using System.Globalization;
using System.Text;

namespace FinTrack.Application.Imports;

/// <summary>
/// Best-effort guess of what an imported expense is, based on the merchant name.
/// Only used when the file has no category and no user keyword rule matched, so a
/// user rule always wins. Suggestions resolve to one of the user's own categories
/// by name — when no category with that name exists, nothing is suggested.
/// </summary>
public static class CategorySuggestions
{
    /// <summary>
    /// Ordered most specific first: "mercadolivre" must win over "mercad".
    /// Keywords are compared without accents, in lower case.
    /// </summary>
    private static readonly (string CategoryName, string[] Keywords)[] Rules =
    {
        ("Compras", new[]
        {
            "mercadolivre", "mercado livre", "mercadopago", "mercado pago", "amazon", "shopee",
            "aliexpress", "magalu", "magazine luiza", "americanas", "casas bahia", "shein",
            "renner", "riachuelo", "c&a", "centauro", "netshoes", "kabum", "pichau", "leroy",
            "shoptime", "submarino", "modas", "calcados", "papelaria", "floricultura"
        }),
        ("Assinaturas e entretenimento", new[]
        {
            "netflix", "spotify", "disney", "hbo", "max.com", "primevideo", "prime video",
            "amazonprime", "youtube", "crunchyroll", "deezer", "itunes", "apple.com",
            "google play", "googleplay", "playstation", "xbox", "steam", "nintendo", "nuuvem",
            "twitch", "paramount", "globoplay", "cinemark", "ingresso.com", "cinema"
        }),
        ("Saude", new[]
        {
            "farmacia", "drogaria", "drogasil", "droga raia", "drogaraia", "pacheco", "panvel",
            "pague menos", "laboratorio", "clinica", "hospital", "dentista", "odonto",
            "psicolog", "unimed", "hapvida", "amil", "smartfit", "smart fit", "academia",
            "wellhub", "gympass", "vacina"
        }),
        ("Transporte", new[]
        {
            "uber", "99app", "99 app", "99pop", "cabify", "indriver", "posto", "shell",
            "ipiranga", "petrobras", "br mania", "combustivel", "gasolina", "etanol",
            "estacionamento", "sem parar", "conectcar", "veloe", "pedagio", "mecanica",
            "autopec", "auto pec", "oficina", "pneu", "lava rapido", "detran", "ipva",
            "licenciamento", "localiza", "movida", "unidas", "buser", "passagem"
        }),
        ("Educacao", new[]
        {
            "uninter", "faculdade", "universidade", "mensalidade", "udemy", "alura",
            "coursera", "colegio", "escola", "curso", "livraria"
        }),
        ("Seguros", new[]
        {
            "seguro", "seguradora", "porto seguro", "prudential", "metlife"
        }),
        ("Moradia", new[]
        {
            "aluguel", "condominio", "iptu", "enel", "cemig", "copel", "cpfl", "light servicos",
            "energia", "sabesp", "copasa", "sanepar", "saneamento", "comgas", "gas natural",
            "vivo", "claro", "tim ", "oi fibra", "internet", "net servicos", "eletricista",
            "encanador", "material de construcao"
        }),
        ("Alimentacao", new[]
        {
            "ifood", "rappi", "restaurante", "pizzaria", "pizzar", "lanchonete", "hamburgueria",
            "burger", "mcdonald", "bobs", "subway", "outback", "habibs", "padaria", "confeitaria",
            "doceria", "cafeteria", "starbucks", "acai", "sorveteria", "churrascaria",
            "supermerc", "hipermerc", "mercadinho", "atacad", "assai", "carrefour", "big bompreco",
            "pao de acucar", "extra ", "sacolao", "hortifruti", "acougue", "mercearia", "macromix"
        })
    };

    /// <summary>Category name this description looks like, or null when nothing matches.</summary>
    public static string? Suggest(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var normalized = Normalize(description);

        foreach (var (categoryName, keywords) in Rules)
        {
            if (keywords.Any(keyword => normalized.Contains(keyword, StringComparison.Ordinal)))
            {
                return categoryName;
            }
        }

        return null;
    }

    /// <summary>Lower case without accents, so "Farmácia" matches the keyword "farmacia".</summary>
    public static string Normalize(string value)
    {
        var decomposed = value.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var current in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(current) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(current);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
