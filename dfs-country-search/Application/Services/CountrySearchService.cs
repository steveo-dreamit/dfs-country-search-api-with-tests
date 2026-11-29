using dfs_country_search.Application.Interfaces;
using dfs_country_search.Model;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace dfs_country_search.Application.Services
{
    public class CountrySearchService(AppDbContext db) : ICountrySearchService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public async Task<IReadOnlyList<JsonElement>> SearchAsync(IReadOnlyList<string> terms, CancellationToken cancellationToken)
        {
            string[] normalizedTerms = [.. terms
                .SelectMany(term => term.Split(
                    (char[]?)null,
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries))
                .Select(term => term.Trim('"'))
                .Where(term => !string.IsNullOrWhiteSpace(term))
                .Distinct(StringComparer.OrdinalIgnoreCase)];

            var countries = await db.Items
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            return [.. countries
                .Select(country => JsonSerializer.SerializeToElement(country, JsonOptions))
                .Where(record => normalizedTerms.All(term => ContainsTerm(record, term)))];
        }

        private static bool ContainsTerm(JsonElement element, string term)
        {
            string normalizedTerm = term.Trim().Trim('"');

            if (string.IsNullOrWhiteSpace(normalizedTerm))
            {
                return true;
            }

            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    return element.EnumerateObject()
                        .Any(property => ContainsTerm(property.Value, normalizedTerm));

                case JsonValueKind.Array:
                    return element.EnumerateArray()
                        .Any(item => ContainsTerm(item, normalizedTerm));

                case JsonValueKind.String:
                case JsonValueKind.Number:
                case JsonValueKind.True:
                case JsonValueKind.False:
                    return Regex.IsMatch(
                        element.ToString(),
                        $@"\b{Regex.Escape(term)}\b",
                        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

                default:
                    return false;
            }
        }
    }
}
