# dfs-country-search-api

An ASP.NET Core Web API targeting .NET 8 that searches a list of countries and their metadata stored in `Data/countries.json`. 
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

- .NET 8 SDK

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
- `Data/countries.json` — country metadata source.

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


## Why I did not use SQLite

SQLite was considered as an alternative approach, I will look at refactoring on the next iteration ?

Benefits of SQLite would include:

Fast indexed searches
Efficient querying of large datasets
Reduced memory usage
Ability to leverage SQL and Full-Text Search (FTS)

Introducing SQLite would require:

Importing the JSON data into a database.
Maintaining a database schema.
Managing data synchronisation between the JSON source and the database.

The implemented solution keeps the source data in its original JSON format and performs the required searches directly against it.