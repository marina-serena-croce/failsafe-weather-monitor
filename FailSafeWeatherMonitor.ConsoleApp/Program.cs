
using FailSafeWeatherMonitor.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Create the application builder.
var builder = Host.CreateApplicationBuilder(args);

// Read the connection string from appsettings.json.
var connectionString = builder.Configuration
    .GetConnectionString("WeatherDb")
    ?? throw new InvalidOperationException(
        "Connection string 'WeatherDb' was not found.");

// Register our database context.
builder.Services.AddDbContext<WeatherDbContext>(options =>
    options.UseSqlServer(connectionString));

// Build the application host.
using var host = builder.Build();

Console.WriteLine("FailSafe WeatherMonitor");
Console.WriteLine("Database configuration loaded successfully.");
