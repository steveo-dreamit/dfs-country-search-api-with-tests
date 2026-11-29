using dfs_country_search.Application.Interfaces;
using dfs_country_search.Application.Managers;
using FluentAssertions;
using System.Text.Json;

namespace dfs_country_search_tests
{
    /// <summary>
    /// Unit tests for the manager: these call the manager directly and replace its service
    /// dependency with a recording fake. Unlike the Pact test, they do not send HTTP requests.
    /// </summary>
    [TestFixture]
    public sealed class CountrySearchManagerTests
    {
        /// <summary>
        /// Arrange a fake service, call the manager with a multi-word search, then assert
        /// that it split the words and forwarded both the words and cancellation token.
        /// </summary>
        [Test]
        public async Task SearchAsync_SplitsAndTrimsTermsThenPassesThemAndCancellationTokenToService()
        {
            var service = new RecordingCountrySearchService();
            var manager = new CountrySearchManager(service);

            using var cancellationSource = new CancellationTokenSource();

            var result = await manager.SearchAsync(" Northern   Europe ", cancellationSource.Token);

            result.Should().HaveCount(1);
            service.Calls.Should().Be(1);
            service.Terms.Should().ContainInOrder("Northern", "Europe");
            service.CancellationToken.Should().Be(cancellationSource.Token);
        }

        /// <summary>
        /// Each TestCase runs this same test with a different blank input. It checks that
        /// the manager returns no results early instead of making an unnecessary service call.
        /// </summary>
        [TestCase("")]
        [TestCase("   ")]
        [TestCase(" \t ")]
        public async Task SearchAsync_WhenSearchTermIsBlank_ReturnsEmptyWithoutCallingService(string searchTerm)
        {
            var service = new RecordingCountrySearchService();
            var manager = new CountrySearchManager(service);

            var result = await manager.SearchAsync(searchTerm, CancellationToken.None);

            result.Should().BeEmpty();
            service.Calls.Should().Be(0);
        }

        /// <summary>
        /// A small test double that records what the manager sends it and returns a known result.
        /// This lets the tests check manager behavior without involving the database.
        /// </summary>
        private sealed class RecordingCountrySearchService : ICountrySearchService
        {
            public int Calls { get; private set; }
            public IReadOnlyList<string>? Terms { get; private set; }
            public CancellationToken CancellationToken { get; private set; }
            public IReadOnlyList<JsonElement> Result { get; } =
                [JsonSerializer.SerializeToElement(new { id = 1 })];

            public Task<IReadOnlyList<JsonElement>> SearchAsync(
                IReadOnlyList<string> terms,
                CancellationToken cancellationToken)
            {
                Calls++;
                Terms = terms;
                CancellationToken = cancellationToken;

                return Task.FromResult(Result);
            }
        }
    }
}
