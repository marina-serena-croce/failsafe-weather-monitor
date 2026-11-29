
using FailSafeWeatherMonitor.ConsoleApp.Services;
using FailSafeWeatherMonitor.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Set up the application.
var builder = Host.CreateApplicationBuilder(args);

// Read our database connection string.
var connectionString = builder.Configuration
    .GetConnectionString("WeatherDb")
    ?? throw new InvalidOperationException(
        "Connection string 'WeatherDb' was not found.");

// Register the database context.
builder.Services.AddDbContext<WeatherDbContext>(options =>
    options.UseSqlServer(connectionString));

// Register our services.
builder.Services.AddScoped<FileImportService>();

builder.Services.AddSingleton(new HttpClient
{
    Timeout = TimeSpan.FromSeconds(20)
});

builder.Services.AddScoped<WeatherApiService>();

using var host = builder.Build();

Console.WriteLine("FailSafe WeatherMonitor");
Console.WriteLine("Fetching current weather from Open-Meteo...");
Console.WriteLine();

try
{
    using var scope = host.Services.CreateScope();

    var weatherApi = scope.ServiceProvider
        .GetRequiredService<WeatherApiService>();

    var result = await weatherApi.FetchAndSaveAsync();

    Console.WriteLine("Weather data received!");
    Console.WriteLine($"Station: {result.Measurement.StationName}");
    Console.WriteLine($"Time: {result.Measurement.Timestamp}");
    Console.WriteLine($"Temperature: {result.Measurement.Temperature:F1} °C");
    Console.WriteLine($"Humidity: {result.Measurement.Humidity:F1}%");

    Console.WriteLine(result.Saved
        ? "Measurement saved to the database."
        : "Measurement already exists. Duplicate skipped.");
}
catch (Exception ex)
{
    Console.WriteLine($"Unable to fetch weather: {ex.Message}");
}
