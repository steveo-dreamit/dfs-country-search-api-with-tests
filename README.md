# dfs-country-search-api

An ASP.NET Core Web API targeting .NET 10 that searches a list of countries and their metadata stored in `Data/countries.json`. 
The API returns matching country records as JSON. Searches are case-insensitive, and can match values anywhere in the country record
Multiple space-separated terms are supported; all terms must match the same record.

Search Approach

The search implementation:

Searches all required text fields
Performs case-insensitive matching
Supports multi-word searches
Requires all supplied search terms to be present somewhere within a record
Returns an empty result set when no matches are found, this is not an error

This approach satisfies the functional requirements while keeping the implementation straightforward and easy to reason about.

## Run locally

### Prerequisites

- .NET 10 SDK

### Start the API

From the repository root, to run for configured local URL HTTP: `http://localhost:5298`:

	run the following command:
    dotnet run --project dfs-country-search/dfs-country-search.csproj
	
	Open a local browser, an example request would be
	http://localhost:5298/api/countries/search?term=Paris
	
	An expected response:
	[{"id":1,"name":"France","officialName":"French Republic","capital":"Paris","region":"Europe","subregion":"Western Europe","languages":["French"],"currency":{"name":"Euro","code":"EUR"},"landmarks":["Eiffel Tower","Mont Blanc"],"description":"Known for its wine, cheese and art galleries. Paris sits on the River Seine."}]

From the repository root, to run for configured local URL HTTPS: `https://localhost:7003`:

	run the following command:
    dotnet run --project dfs-country-search/dfs-country-search.csproj --launch-profile https
	
	Open a local browser, an example request would be:
	https://localhost:7003/api/countries/search?term=Paris
	
	An expected response:
	[{"id":1,"name":"France","officialName":"French Republic","capital":"Paris","region":"Europe","subregion":"Western Europe","languages":["French"],"currency":{"name":"Euro","code":"EUR"},"landmarks":["Eiffel Tower","Mont Blanc"],"description":"Known for its wine, cheese and art galleries. Paris sits on the River Seine."}]


When running in the Development environment, Swagger UI is available at `/swagger`, for example `https://localhost:7003/swagger`.

To run the project from Visual Studio, open the solution, select the `https` launch profile, and press `F5` or use Debug > Start Without Debugging.

## API

### Search countries

To search for countries, use the following endpoint:

    GET /api/countries/search?term={term}

The `term` query parameter is required for a meaningful search. Matching is case-insensitive and searches the values in each country record. 
Multiple terms separated by spaces are treated as an AND search.

#### Example request:

    GET https://localhost:7003/api/countries/search?term=united
    Accept: application/json

#### Example response:

    [
      {
		"id": 13,
		"name": "United States",
		"officialName": "United States of America",
		"capital": "Washington, D.C.",
		"region": "Americas",
		"subregion": "North America",
		"languages": [
		  "English"
		],
		"currency": {
		  "name": "United States Dollar",
		  "code": "USD"
		},
		"landmarks": [
		  "Grand Canyon",
		  "Statue of Liberty"
		],
		"description": "Known for its national parks, varied landscapes and the Mississippi River."
	  }
    ]

The response contains the matching records from `Data/countries.json`; the exact fields depend on that data file. 
If `term` is empty or omitted, the endpoint returns an empty JSON array.

## Project structure

- `Api/Controllers/CountrySearchController.cs` — HTTP API endpoints.
- `Application/Managers` — search request processing.
- `Application/Services` — country data loading and matching.
- `Data/countries.json` — source country data used to seed the database.
- `app.db` — the local SQLite database created by the application.
- `Model/AppDbContext.cs` — Entity Framework Core database mapping.

## Embedded SQLite database

The API uses SQLite through Entity Framework Core. The default connection in `appsettings.json` is `Data Source=app.db`, 
so the database is an application-local file rather than a separate database server. 
SQLite is therefore described as an embedded database in this project.

At startup, the application:

1. Opens or creates `app.db` using `EnsureCreatedAsync()`.
2. Checks whether the country table is empty.
3. Loads `Data/countries.json` only if the table needs initial data.
4. Stores the deserialized country records in SQLite.

Subsequent starts use the populated database instead of re-importing the JSON file. 
The JSON file remains the initial seed source; the SQLite database becomes the runtime data store. Search results are not currently read directly from JSON by the running API.

### Scaling and larger datasets

SQLite is more suitable than a plain JSON file for structured storage, indexing, transactions, and persistent local data. 
It can handle a considerably larger country dataset and avoids rereading and reparsing a JSON file on every application start.

However, the current search service loads all country records from SQLite into memory and then applies regular-expression matching in C#. 
Therefore, SQLite alone does not remove every scaling limitation. Its benefits will become more limited as the dataset grows or the API receives more concurrent traffic. 
A future implementation may need to:

- Define indexes and use server-side SQL filtering instead of loading every record.
- Add pagination or a maximum page size.
- Add caching for repeated searches.
- Use full-text search or an external search service for large or complex text datasets.
- Move to a server-based database or a horizontally scalable data tier when multiple application instances need shared, concurrent data writes.

For a very large JSON file, the startup import may also require streaming or batched import instead of deserializing the complete file into a single list. 
SQLite's embedded nature is generally a good fit for a single-instance, low-to-medium workload, but it is not a drop-in replacement for a distributed database.

### Security considerations

SQLite operations in this project use Entity Framework Core rather than concatenated SQL strings, reducing the risk of SQL injection. 
The API should still validate and limit query input, especially if search is later implemented as raw SQL or full-text search. Because `app.db` contains application data, deployment should restrict filesystem read/write permissions to the application identity and protect backups, containers, and volumes that contain the database.

For public deployments, use HTTPS, configure `AllowedHosts` appropriately rather than relying on `*`, apply request limits and timeouts, and decide whether API authentication or rate limiting is required. A local JSON file and SQLite are not authentication or authorization mechanisms. The database should not contain secrets merely because it is embedded.

## Testing

The test project includes provider-side contract tests using PactNet. These tests load a consumer-generated Pact file and replay its HTTP requests against a temporary provider application using the real `CountrySearchController`. 
The contract defines the externally observable behavior shared between the consumer and provider, including the `GET /api/countries/search` route, query parameter, and response shape.

Contract tests complement the existing tests rather than replacing them:

- Unit tests verify the behavior of individual components, such as the search manager and service, in isolation.
- Integration tests verify that components work together within the application. The service tests use a real in-memory SQLite database, so database mapping and persisted country-search behavior are tested without the production `app.db` file.
- A contract test provides an additional, consumer-led check at the HTTP boundary and helps detect incompatible route, request, status, header, or response changes.

Contract tests verify the provider against recorded consumer interactions; they do not replace unit tests for search logic or integration tests for database behavior. Together, these test levels help ensure that internal code changes do not break the public HTTP contract.

## Design Decisions
PipeReader would be a good choice for processing very large JSON files with constant memory usage and handling buffer boundaries safely.

However, this exercise was completed within a limited time window. The dataset is relatively small and can be loaded into memory without issue. 
Using PipeReader would have added significant implementation complexity for relatively little practical benefit in this scenario.

## Example invalid requests will return an empty response :
GET /api/countries/search
GET /api/countries/search?term=
GET /api/countries/search?term=%20%20

## Why I did not use Utf8JsonReader

Utf8JsonReader was considered as a way to perform a streaming search directly against the JSON file.

While this would reduce memory usage and provide better scalability for very large datasets, 
it would also introduce additional complexity around low-level JSON parsing and object mapping.

Given the limited time available for the exercise, I prioritised delivering a complete, correct, and maintainable solution over implementing a more complex streaming parser.

If the dataset were expected to grow significantly, Utf8JsonReader would be a strong candidate for future optimisation.

## Why I did not use PipeReader

PipeReader is well suited to high-performance streaming scenarios and very large files.

However, it is typically most beneficial when combined with incremental parsing techniques and careful buffer management.

For this exercise, the additional complexity was not justified by the size of the dataset or the functional requirements.

The current implementation favours clarity and maintainability while still providing acceptable performance.