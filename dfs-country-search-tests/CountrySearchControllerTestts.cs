using dfs_country_search.Api.Controllers;
using dfs_country_search.Application.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using PactNet.Verifier;
using System.Text.Json;

namespace dfs_country_search_tests
{
    /// <summary>
    /// Provider-side contract tests verify that this API satisfies the HTTP interactions
    /// recorded in pact files written by its consumers.
    /// </summary>
    [TestFixture]
    public sealed class CountrySearchProviderContractTests
    {
        private WebApplication? _application;
        private Uri _providerUri = null!;

        /// <summary>
        /// Runs once before the tests in this fixture. It starts a small Kestrel web application
        /// using the real controller and a deterministic test implementation of the manager.
        /// </summary>
        [OneTimeSetUp]
        public async Task StartProvider()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton<ICountrySearchManager, ContractCountrySearchManager>();
            builder.Services
                .AddControllers()
                .AddApplicationPart(typeof(CountrySearchController).Assembly);

            _application = builder.Build();
            _application.MapControllers();
            await _application.StartAsync();

            var addresses = _application.Services
                .GetRequiredService<IServer>()
                .Features
                .Get<IServerAddressesFeature>()!
                .Addresses;

            _providerUri = new Uri(addresses.Single());
        }

        /// <summary>
        /// Runs once after the tests in this fixture. It stops and releases the temporary
        /// Kestrel application so the test does not leave a server running.
        /// </summary>
        [OneTimeTearDown]
        public async Task StopProvider()
        {
            if (_application is not null)
            {
                await _application.StopAsync();
                await _application.DisposeAsync();
            }
        }

        /// <summary>
        /// Loads the consumer-generated pact file and asks PactNet to replay every interaction
        /// against the provider URI. Each request and expected response in the pact is verified.
        /// </summary>
        [Test]
        public void SearchEndpointHonorsConsumerPact()
        {
            var pactPath = Path.Combine(
                TestContext.CurrentContext.TestDirectory,
                "Pacts",
                "Country Search Consumer-dfs-country-search.json");

            using var verifier = new PactVerifier("dfs-country-search");

            verifier
                .WithHttpEndpoint(_providerUri)
                .WithFileSource(new FileInfo(pactPath))
                .Verify();
        }

        /// <summary>
        /// Provides fixed search behavior for contract verification without using a database.
        /// This keeps the test deterministic: "Canada" returns a single matching country and
        /// every other search term returns an empty list.
        /// </summary>
        private sealed class ContractCountrySearchManager : ICountrySearchManager
        {
            /// <summary>
            /// Supplies a deterministic result for the country search request while ignoring
            /// the cancellation token because this implementation performs no asynchronous work.
            /// </summary>
            public Task<IReadOnlyList<JsonElement>> SearchAsync(string searchTerm, CancellationToken cancellationToken)
            {
                IReadOnlyList<JsonElement> result = string.Equals(searchTerm, "Canada", StringComparison.OrdinalIgnoreCase)
                    ? [JsonSerializer.SerializeToElement(new { name = "Canada", code = "CA" })]
                    : Array.Empty<JsonElement>();

                return Task.FromResult(result);
            }
        }
    }
}
