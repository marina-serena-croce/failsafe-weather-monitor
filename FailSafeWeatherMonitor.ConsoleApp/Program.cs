
using FailSafeWeatherMonitor.ConsoleApp.Menus;
using FailSafeWeatherMonitor.ConsoleApp.Services;
using FailSafeWeatherMonitor.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// Create the application builder.
var builder = Host.CreateApplicationBuilder(args);

// Read the database connection string.
var connectionString = builder.Configuration
    .GetConnectionString("WeatherDb")
    ?? throw new InvalidOperationException(
        "Connection string 'WeatherDb' was not found.");

// Keep EF Core's normal SQL queries out of the menu.
builder.Logging.AddFilter(
    "Microsoft.EntityFrameworkCore.Database.Command",
    LogLevel.Warning);

// Register the database context.
builder.Services.AddDbContext<WeatherDbContext>(options =>
    options.UseSqlServer(connectionString));

// Register the file importer.
builder.Services.AddScoped<FileImportService>();

// Register the HTTP client.
builder.Services.AddSingleton(new HttpClient
{
    Timeout = TimeSpan.FromSeconds(20)
});

// Register the weather API service.
builder.Services.AddScoped<WeatherApiService>();

// Register the statistics service.
builder.Services.AddScoped<WeatherStatisticsService>();

// Register our interactive menu.
builder.Services.AddScoped<WeatherMenu>();

// Build the application.
using var host = builder.Build();

// Create a scope for our services.
using var scope = host.Services.CreateScope();

// Get the menu and start the application.
var menu = scope.ServiceProvider
    .GetRequiredService<WeatherMenu>();

await menu.RunAsync();
