using System.Text.Json;

namespace dfs_country_search.Application.Interfaces
{
    public interface ICountrySearchService
    {
        Task<IReadOnlyList<JsonElement>> SearchAsync(IReadOnlyList<string> terms, CancellationToken cancellationToken);
    }
}
