# ETL – NYC taxi trips CSV → SQL Server

An ASP.NET Core Web API that **extracts** taxi trip records from a CSV file, **transforms** them (column selection, type parsing, time zone conversion, flag normalization, de-duplication) and **loads** them into SQL Server in batches. Query endpoints then answer analytical questions over the imported data.

Originally a 2024 test assignment; later upgraded to .NET 10, with a de-duplication fix, unit tests and server-side queries.

## What it does

### Import (`POST /ETLData/ImportData`)

1. **Extract** – reads `sample-cab-data.csv` (30,000 rows, NYC yellow-cab format) with CsvHelper and keeps only these columns:
   `tpep_pickup_datetime`, `tpep_dropoff_datetime`, `passenger_count`, `trip_distance`, `store_and_fwd_flag`, `PULocationID`, `DOLocationID`, `fare_amount`, `tip_amount`.
2. **Transform** (`TripCsvReader`, `TripDeduplicator`)
   - parses dates in the `M/d/yyyy H:mm` format and converts them from **US Eastern time to UTC** (DST-aware: UTC−5 in winter, UTC−4 in summer);
   - maps `store_and_fwd_flag` `N` → `No`, `Y` → `Yes`, missing → `null`; trims all values;
   - parses numbers with the invariant culture; money is stored as `decimal(10,2)`; a missing `passenger_count` is stored as `null`;
   - skips rows with invalid required values (dates, locations, distance, amounts) and reports how many were skipped;
   - detects duplicates by **pickup time + drop-off time + passenger count**, keeps the first record of each group and writes the removed records to `duplicates.csv`.
3. **Load** – in one transaction, deletes the previous import and inserts the new records with EF Core in batches of 1,000 (configurable). Running the import twice gives the same result.

Response example (for the bundled sample file):

```json
{ "rowsRead": 30000, "rowsSkipped": 0, "duplicatesRemoved": 17097, "rowsImported": 12903, "duplicatesFile": ".../duplicates.csv" }
```

### Queries

| Endpoint | Returns |
|---|---|
| `GET /ETLData/LocationWithHighestTipAmount` | `PULocationID` with the highest **average** tip amount (`404` if there is no data) |
| `GET /ETLData/LongestTripsByDistance` | Top 100 trips by `TripDistance` |
| `GET /ETLData/LongestTripsByTimeSpent` | Top 100 trips by duration, computed in SQL (`DATEDIFF`) |
| `GET /ETLData/SearchByPULocationId?pULocationId={id}` | All trips that started at the given pickup location |

The database has indexes on `PULocationID`, `PickupDatetime` and `DropoffDatetime`. Dates are returned in UTC (ISO 8601 with `Z`).

## Tech stack

- .NET 10, ASP.NET Core Web API (controllers), Swagger / Swashbuckle
- Entity Framework Core 10 + SQL Server (code-first migrations)
- CsvHelper (reading the source CSV and writing `duplicates.csv`)
- xUnit (unit tests), Docker, Azure Pipelines

## Project structure

```
ETLWebApi/
├── Controllers/ETLDataController.cs   # HTTP endpoints
├── Services/
│   ├── TripCsvReader.cs               # extract + transform (parsing, UTC conversion, flags)
│   ├── TripDeduplicator.cs            # duplicate detection (keeps the first record)
│   └── ETLDataService.cs              # load + queries
├── Models/                            # ETLData entity, ImportResult
├── ETLDbContext.cs                    # EF Core context, indexes, precision
├── EtlOptions.cs                      # file paths and batch size ("Etl" config section)
├── Migrations/
└── sample-cab-data.csv                # source data (copied to the build output)
ETLWebApi.Tests/                       # unit tests
```

## How to run

**Prerequisites:** .NET 10 SDK and SQL Server. The default connection string in `ETLWebApi/appsettings.json` uses **SQL Server LocalDB** (Windows):

```json
"DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=ETLDB;Trusted_Connection=True;"
```

Any other SQL Server works too: override the connection string with user secrets or an environment variable, for example:

```bash
export ConnectionStrings__DefaultConnection="Server=localhost,1433;Database=ETLDB;User Id=sa;Password=<password>;TrustServerCertificate=True"
```

```bash
# 1. Create the database
dotnet tool install --global dotnet-ef   # if not installed
cd ETLWebApi
dotnet ef database update

# 2. Run the API
dotnet run
```

3. Open Swagger at `https://localhost:7268/swagger` (Development environment), call `POST /ETLData/ImportData`, then the query endpoints.

### Docker

```bash
docker build -f ETLWebApi/Dockerfile -t etl-webapi .
docker run -p 8080:8080 -e ConnectionStrings__DefaultConnection="<connection string>" etl-webapi
```

The sample CSV is included in the image. Swagger is enabled only in the Development environment (`-e ASPNETCORE_ENVIRONMENT=Development`).

## Tests

```bash
dotnet test
```

`ETLWebApi.Tests` contains 12 unit tests for the transform steps:

- column mapping and Eastern → UTC conversion in winter and summer;
- missing optional values stay `null`; rows with invalid dates (including times skipped by DST) or numbers are skipped;
- `store_and_fwd_flag` mapping;
- de-duplication keeps the first record of each group;
- the bundled sample file gives 30,000 rows → 17,097 duplicates → 12,903 imported.

The CI pipeline (`azure-pipelines.yml`) builds the solution and runs the tests.

## Known limitations

- Source timestamps have minute precision, so the duplicate key (pickup + drop-off + passenger count) also matches some trips that differ in distance, locations or fare. The key follows the original task.
- The whole CSV is loaded into memory before inserting (fine for 30k rows, not for millions).
- The query endpoints are not paginated; `SearchByPULocationId` returns all matching rows.

## What I would improve next

- Stream the CSV and use `SqlBulkCopy` for large files.
- Accept the CSV as an upload instead of a bundled file.
- Pagination and integration tests against a real SQL Server (Testcontainers).
- A `docker-compose.yml` with SQL Server for one-command local setup.
