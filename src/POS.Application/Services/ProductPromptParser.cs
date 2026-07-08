using System.Globalization;
using System.Text.RegularExpressions;
using POS.Domain.Entities;

namespace POS.Application.Services;

public record ParsedPrompt(
    int Quantity,
    string CategoryPhrase,
    decimal? MinPrice,
    decimal? MaxPrice,
    int? StockQuantity);

// Deterministic natural-language-ish parsing for prompts like "Add 20 beverages",
// "Generate 50 grocery products with price range $2-$10", "Create 15 bakery items
// with stock quantity 40". No external AI call — matches the rigid quantity +
// category (+ optional price/stock) shape of every supported prompt.
public static class ProductPromptParser
{
    private static readonly Regex PriceClauseRegex = new(
        @"(?:with\s+)?(?:price\s+range\s+of\s+|price\s+range\s+|priced\s+between\s+|between\s+)?\$?\s*(\d+(?:\.\d+)?)\s*(?:-|to|and)\s*\$?\s*(\d+(?:\.\d+)?)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex StockClauseRegex = new(
        @"(?:with\s+)?stock(?:\s+quantity)?\s*(?:of|:)?\s*(\d+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex QuantityRegex = new(@"\b(\d{1,4})\b", RegexOptions.Compiled);

    private static readonly HashSet<string> LeadingVerbs =
        new(StringComparer.OrdinalIgnoreCase) { "add", "generate", "create", "make" };

    private static readonly HashSet<string> TrailingNouns =
        new(StringComparer.OrdinalIgnoreCase) { "products", "product", "items", "item" };

    private static readonly (string Keyword, string CategoryHint)[] CategorySynonyms =
    [
        ("beverage", "beverage"), ("drink", "beverage"), ("soda", "beverage"),
        ("grocery", "grocery"), ("groceries", "grocery"),
        ("bakery", "bakery"), ("bread", "bakery"),
        ("pharmacy", "pharmacy"), ("medicine", "pharmacy"), ("medical", "pharmacy"),
        ("electronic", "electronic"), ("accessory", "electronic"), ("accessories", "electronic"),
        ("computer", "electronic"), ("gadget", "electronic"),
        ("dairy", "dairy"), ("milk", "dairy"),
        ("snack", "snack"),
        ("household", "household"), ("cleaning", "household"),
        ("personal care", "personal care"), ("beauty", "personal care"), ("cosmetic", "personal care"),
        ("frozen", "frozen"),
    ];

    public static ParsedPrompt Parse(string prompt)
    {
        var text = " " + prompt.Trim() + " ";

        decimal? minPrice = null, maxPrice = null;
        var priceMatch = PriceClauseRegex.Match(text);
        if (priceMatch.Success)
        {
            minPrice = decimal.Parse(priceMatch.Groups[1].Value, CultureInfo.InvariantCulture);
            maxPrice = decimal.Parse(priceMatch.Groups[2].Value, CultureInfo.InvariantCulture);
            text = text.Remove(priceMatch.Index, priceMatch.Length);
        }

        int? stock = null;
        var stockMatch = StockClauseRegex.Match(text);
        if (stockMatch.Success)
        {
            stock = int.Parse(stockMatch.Groups[1].Value);
            text = text.Remove(stockMatch.Index, stockMatch.Length);
        }

        var qtyMatch = QuantityRegex.Match(text);
        var quantity = qtyMatch.Success ? int.Parse(qtyMatch.Value) : 20;
        if (qtyMatch.Success)
            text = text.Remove(qtyMatch.Index, qtyMatch.Length);

        var categoryPhrase = ExtractCategoryPhrase(text);
        return new ParsedPrompt(quantity, categoryPhrase, minPrice, maxPrice, stock);
    }

    private static string ExtractCategoryPhrase(string text)
    {
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToList();
        if (words.Count > 0 && LeadingVerbs.Contains(words[0]))
            words.RemoveAt(0);
        while (words.Count > 0 && TrailingNouns.Contains(words[^1].TrimEnd('.', ',')))
            words.RemoveAt(words.Count - 1);
        return string.Join(' ', words).Trim();
    }

    // Matches a free-text category phrase against categories that actually exist in
    // the store — never invents or auto-creates a category (exact -> substring ->
    // synonym-assisted, in that order; null means "no match, show a validation error").
    public static Category? ResolveCategory(string categoryPhrase, IReadOnlyList<Category> categories)
    {
        if (string.IsNullOrWhiteSpace(categoryPhrase)) return null;
        var phrase = categoryPhrase.Trim().ToLowerInvariant();
        var singular = phrase.EndsWith('s') ? phrase[..^1] : phrase;

        var exact = categories.FirstOrDefault(c =>
            c.Name.Equals(phrase, StringComparison.OrdinalIgnoreCase) ||
            c.Name.Equals(singular, StringComparison.OrdinalIgnoreCase));
        if (exact is not null) return exact;

        var partial = categories.FirstOrDefault(c =>
        {
            var name = c.Name.ToLowerInvariant();
            return name.Contains(phrase) || phrase.Contains(name) ||
                   name.Contains(singular) || singular.Contains(name);
        });
        if (partial is not null) return partial;

        foreach (var (keyword, hint) in CategorySynonyms)
        {
            if (!phrase.Contains(keyword)) continue;
            var bySynonym = categories.FirstOrDefault(c => c.Name.ToLowerInvariant().Contains(hint));
            if (bySynonym is not null) return bySynonym;
        }

        return null;
    }
}
