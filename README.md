# FailSafe WeatherMonitor

A C# console application for importing, validating, storing and analysing weather measurements using Entity Framework Core, SQL Server and the Open-Meteo API.

Developed as part of the **SQL Database Management** course at KYH.

## Project Overview

FailSafe WeatherMonitor collects weather measurements from two sources: a historical CSV file and the Open-Meteo weather API.

Measurements are validated before being stored in a SQL Server database using Entity Framework Core Code First. The application also provides an interactive console interface for viewing weather stations, measurements and temperature statistics.

The project follows a three-layer architecture to separate the domain model, database functionality and user interface.

## Technologies

- C# and .NET 11
- Entity Framework Core 11.0.0
- SQL Server LocalDB
- Open-Meteo REST API
- Spectre.Console 0.57.2
- LINQ
- Microsoft.Extensions.Hosting
- Asynchronous programming with `async` and `await`

## Features

### 1. Historical Weather Data Import

The application imports weather measurements from `weather_data.csv`.

The supplied file contains 200 measurements and uses tab-separated columns.

The importer:

- Reads and validates individual measurements.
- Checks station names, timestamps, temperatures and humidity values.
- Accepts temperatures between -90°C and 60°C and humidity values between 0% and 100%.
- Handles invalid or missing values without terminating the import.
- Corrects decimal-comma formatting, for example converting `6,83` to `6.83`.
- Writes rejected records to `bad_data.log`.
- Prevents duplicate measurements.

**Verified historical import results:**

| Result | Records |
|---|---:|
| Total measurements | 200 |
| Valid measurements | 191 |
| Rejected measurements | 9 |
| Recoverable decimal-comma records | 5 |

The error log is recreated on each import, preventing previous errors from accumulating.

### 2. Live Weather API

The application retrieves current weather measurements for Gothenburg using the Open-Meteo API.

The API integration:

- Uses `HttpClient` for asynchronous HTTP requests.
- Retrieves temperature, relative humidity and the measurement timestamp.
- Deserialises the JSON response.
- Validates the received measurements.
- Checks whether the measurement already exists.
- Saves new measurements with `DataSource = "API"`.
- Handles network and API errors without crashing the entire application.

API: https://open-meteo.com/

### 3. Duplicate Prevention

Measurements are identified using the combination of:

- `StationName`
- `Timestamp`

The application checks for existing measurements before inserting new records.

A unique composite index in SQL Server provides additional database-level protection against duplicates.

**Verified repeat-import result:**

| Result | Records |
|---|---:|
| Newly imported | 0 |
| Rejected | 9 |
| Duplicates skipped | 191 |

### 4. Interactive Console Interface

Spectre.Console provides an interactive menu navigated using the arrow keys.

The menu contains four options:

1. Import historical data
2. Fetch live weather
3. View weather statistics
4. Exit

The application presents results in formatted console tables and displays error messages without terminating unexpectedly.

### 5. Weather Statistics

Users can select a weather station to view its measurements.

The application uses LINQ to:

- Retrieve distinct station names.
- Filter measurements by station.
- Sort measurements chronologically.
- Calculate the lowest temperature.
- Calculate the highest temperature.
- Calculate the average temperature.

Data is retrieved asynchronously through Entity Framework Core.

## Project Architecture

The Visual Studio solution contains three projects.

### FailSafeWeatherMonitor.Core

The domain layer contains `WeatherDataPoint`, which defines a weather measurement with the following properties:

`Id`, `StationName`, `Timestamp`, `Temperature`, `Humidity` and `DataSource`.

This project has no dependencies on the other application projects.

### FailSafeWeatherMonitor.Data

The data-access layer contains:

- `WeatherDbContext`
- Entity Framework Core configuration
- Database migrations
- The unique station-and-timestamp index

It references the Core project.

### FailSafeWeatherMonitor.ConsoleApp

The presentation and application layer contains:

| Component | Responsibility |
|---|---|
| `Program.cs` | Configures dependency injection and starts the application |
| `WeatherMenu.cs` | Handles the interactive console menu |
| `FileImportService.cs` | Imports, validates and stores historical data |
| `WeatherApiService.cs` | Retrieves and stores live weather |
| `WeatherStatisticsService.cs` | Retrieves measurements and calculates statistics |
| `appsettings.json` | Contains local database configuration |
| `SampleData/weather_data.csv` | Contains historical weather measurements |

ConsoleApp references both Data and Core.

This structure separates user interaction, database operations and domain definitions to improve maintainability.

## Getting Started

### Prerequisites

- Windows with Visual Studio
- .NET 11 SDK
- SQL Server Express LocalDB
- Internet connection for Open-Meteo requests

### Installation

1. Clone the repository:

   `https://github.com/marina-serena-croce/failsafe-weather-monitor.git`

2. Open `FailSafeWeatherMonitor.slnx` in Visual Studio.

3. Restore NuGet packages if Visual Studio has not already restored them.

4. Verify that `appsettings.json` in ConsoleApp contains a valid LocalDB connection string under `ConnectionStrings:WeatherDb`.

   The default database name is `FailSafeWeatherMonitorDb`.

5. Open **Tools → NuGet Package Manager → Package Manager Console**.

6. Apply the existing EF Core migrations using:

   `Update-Database -Project FailSafeWeatherMonitor.Data -StartupProject FailSafeWeatherMonitor.ConsoleApp -Context WeatherDbContext`

7. Set `FailSafeWeatherMonitor.ConsoleApp` as the startup project.

8. Select **Debug → Start Without Debugging** to launch the application.

Use the arrow keys and Enter to navigate the menu.

## Database

The project uses **Entity Framework Core Code First**.

The database schema is generated from C# model classes through migrations.

The database contains:

- `WeatherDataPoints` — stores validated weather measurements.
- `__EFMigrationsHistory` — tracks applied migrations.

The initial migration is included in the Data project.

The local database uses Windows authentication. No database password is required in the default LocalDB configuration.

## Testing and Verification

The application has been tested locally using Visual Studio and SQL Server LocalDB.

| Test | Result |
|---|---|
| Solution builds successfully | Passed |
| Initial EF Core migration | Passed |
| LocalDB database creation | Passed |
| Historical CSV import | Passed |
| Decimal-comma recovery | Passed |
| Invalid-record logging | Passed — 9 records |
| Duplicate prevention on repeated CSV import | Passed |
| Open-Meteo API request and database insertion | Passed |
| Spectre.Console navigation | Passed |
| Weather station filtering | Passed |
| Minimum, maximum and average temperatures | Passed |
| Exit menu option | Passed |

A SQL query was used to verify that the database contained 191 historical weather measurements after the initial import.

## Error Handling and Reliability

The application validates external data before storing it.

It uses `TryParse` methods for historical data, range validation for weather measurements and exception handling around menu operations.

Database operations, file reading and API requests use asynchronous methods where appropriate.

The application also prevents duplicate records through application-level checks and a unique database index.

## Further Development

The application currently uses SQL Server LocalDB.

Planned improvements include:

- Deploying the database to Azure SQL.
- Applying EF Core migrations to the Azure SQL database.
- Documenting the cloud deployment with screenshots.
- Additional automated tests and interface refinements.

Azure SQL deployment is **not included in the current local implementation**.

## Repository

[FailSafe WeatherMonitor on GitHub](https://github.com/marina-serena-croce/failsafe-weather-monitor)

Developed for educational purposes as part of the SQL Database Management course at KYH.