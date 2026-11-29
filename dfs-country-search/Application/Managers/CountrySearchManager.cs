using dfs_country_search.Application.Interfaces;
using System.Text.Json;

namespace dfs_country_search.Application.Managers
{
    public class CountrySearchManager(ICountrySearchService service) : ICountrySearchManager
    {
        private readonly ICountrySearchService countryService = service;

        public Task<IReadOnlyList<JsonElement>> SearchAsync(string searchTerm, CancellationToken cancellationToken)
        {
            string[] terms = searchTerm
               .Split(
                   (char[]?)null,
                   StringSplitOptions.RemoveEmptyEntries |
                   StringSplitOptions.TrimEntries)
               .Select(term => term.Trim('"'))
               .Where(term => !string.IsNullOrWhiteSpace(term))
               .ToArray();

            return terms.Length == 0
                ? Task.FromResult<IReadOnlyList<JsonElement>>([])
                : countryService.SearchAsync(terms, cancellationToken);
        }
    }
}
