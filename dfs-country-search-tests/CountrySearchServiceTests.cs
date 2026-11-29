using dfs_country_search.Application.Services;
using dfs_country_search.Entities;
using dfs_country_search.Model;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace dfs_country_search_tests
{
    /// <summary>
    /// Tests the search service against a real in-memory SQLite database. These verify
    /// search/data behavior, but do not test the HTTP API or replace a Pact contract test.
    /// </summary>
    [TestFixture]
    public sealed class CountrySearchServiceTests
    {
        private SqliteConnection _connection = null!;
        private AppDbContext _db = null!;
        private CountrySearchService _service = null!;
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        /// <summary>
        /// Create one temporary SQLite database for this fixture, then seed it with the
        /// same country JSON used by the application so every test sees known data.
        /// </summary>
        [OneTimeSetUp]
        public async Task CreateDatabase()
        {
            _connection = new SqliteConnection("Data Source=:memory:");
            await _connection.OpenAsync();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .Options;

            _db = new AppDbContext(options);

            await _db.Database.EnsureCreatedAsync();

            var dataPath = Path.Combine(TestContext.CurrentContext.TestDirectory, "Data", "countries.json");
            var json = await File.ReadAllTextAsync(dataPath);

            var countries = JsonSerializer.Deserialize<List<Countries>>(
                json,
                JsonOptions)
                ?? throw new InvalidOperationException($"Could not deserialize country data from '{dataPath}'.");

            _db.Items.AddRange(countries);

            await _db.SaveChangesAsync();

            _service = new CountrySearchService(_db);
        }

        /// <summary>
        /// Close the Entity Framework context and SQLite connection after all tests finish.
        /// The in-memory database exists only while its connection remains open.
        /// </summary>
        [OneTimeTearDown]
        public async Task DisposeDatabase()
        {
            await _db.DisposeAsync();
            await _connection.DisposeAsync();
        }

        /// <summary>
        /// TestCase supplies a search phrase and the expected matching record IDs. NUnit runs
        /// this method once per case; it passes the phrase to the service, extracts IDs from
        /// the returned JSON records, and compares them with the expected IDs.
        /// </summary>
        [TestCase("Paris", new[] { 1 })]
        [TestCase("PARIS", new[] { 1 })]
        [TestCase("Spanish", new[] { 3, 14, 16, 17, 18 })]
        [TestCase("EUR", new[] { 1, 2, 3, 4, 5, 6, 11 })]
        [TestCase("Rupee", new[] { 21, 22 })]
        [TestCase("landlocked", new[] { 10, 11, 22 })]
        [TestCase("Northern Europe", new[] { 6, 7, 8, 9 })]
        [TestCase("active volcano", new[] { 4, 8, 19, 24, 30 })]
        [TestCase("island nation", new[] { 7, 8, 19, 24, 30 })]
        [TestCase("Iguazu Falls", new[] { 15, 16 })]
        [TestCase("machu picchu", new[] { 17 })]
        [TestCase("Amazon River", new[] { 15 })]
        [TestCase("English French", new[] { 12 })]
        [TestCase("ancient pyramids", new[] { 14, 25 })]
        [TestCase("Atlantis", new int[0])]
        public async Task SearchAsync_ReturnsExpectedCountryIdsForEverySearchTerm(string searchTerm, int[] expectedIds)
        {
            string[] terms = searchTerm.Split(
                (char[]?)null,
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            IReadOnlyList<JsonElement> results = await _service.SearchAsync(terms, CancellationToken.None);

            int[] actualIds = [.. results.Select(result => result.GetProperty("id").GetInt32())];

            actualIds.Should().ContainInOrder(expectedIds);
        }
    }
}
