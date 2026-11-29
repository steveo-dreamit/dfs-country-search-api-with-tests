using System.Text.Json;

namespace dfs_country_search.Application.Interfaces
{
    public interface ICountrySearchManager
    {
        Task<IReadOnlyList<JsonElement>> SearchAsync(string searchTerm, CancellationToken cancellationToken);
    }
}
