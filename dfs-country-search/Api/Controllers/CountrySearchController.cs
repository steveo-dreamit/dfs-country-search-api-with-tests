using dfs_country_search.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace dfs_country_search.Api.Controllers
{
    [Route("api/countries")]
    [ApiController]
    public class CountrySearchController(ICountrySearchManager manager) : ControllerBase
    {
        private readonly ICountrySearchManager _countryManager = manager;

        [HttpGet("search")]
        public async Task<ActionResult<IReadOnlyList<JsonElement>>> Search([FromQuery] string? term, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                return Ok(Array.Empty<JsonElement>());
            }

            var result = await _countryManager.SearchAsync(term, cancellationToken);

            return Ok(result);
        }
    }
}
