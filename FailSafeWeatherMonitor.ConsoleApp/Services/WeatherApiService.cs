
using System.Globalization;
using System.Text.Json;
using FailSafeWeatherMonitor.Core.Models;
using FailSafeWeatherMonitor.Data;
using Microsoft.EntityFrameworkCore;

namespace FailSafeWeatherMonitor.ConsoleApp.Services;

public class WeatherApiService
{
    private const string ApiUrl =
        "https://api.open-meteo.com/v1/forecast" +
        "?latitude=57.6832&longitude=11.9511" +
        "&current=temperature_2m,relative_humidity_2m" +
        "&timezone=Europe%2FStockholm";

    private readonly HttpClient _httpClient;
    private readonly WeatherDbContext _db;

    public WeatherApiService(
        HttpClient httpClient,
        WeatherDbContext db)
    {
        _httpClient = httpClient;
        _db = db;
    }

    public async Task<(WeatherDataPoint Measurement, bool Saved)>
        FetchAndSaveAsync()
    {
        // Request current weather data from Open-Meteo.
        using var response = await _httpClient.GetAsync(ApiUrl);

        response.EnsureSuccessStatusCode();

        // Read the API response as JSON.
        await using var stream =
            await response.Content.ReadAsStreamAsync();

        using var document =
            await JsonDocument.ParseAsync(stream);

        JsonElement current =
            document.RootElement.GetProperty("current");

        // Convert the API timestamp into a C# DateTime.
        string? timeText =
            current.GetProperty("time").GetString();

        bool validTime = DateTime.TryParseExact(
            timeText,
            new[] { "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss" },
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime timestamp);

        if (!validTime)
        {
            throw new InvalidDataException(
                "Open-Meteo returned an invalid timestamp.");
        }

        double temperature =
            current.GetProperty("temperature_2m").GetDouble();

        double humidity =
            current.GetProperty("relative_humidity_2m").GetDouble();

        // Reject impossible measurements.
        if (!double.IsFinite(temperature) ||
            temperature < -90 || temperature > 60 ||
            !double.IsFinite(humidity) ||
            humidity < 0 || humidity > 100)
        {
            throw new InvalidDataException(
                "Open-Meteo returned invalid weather measurements.");
        }

        var weather = new WeatherDataPoint
        {
            StationName = "Goteborg_OpenMeteo",
            Timestamp = timestamp,
            Temperature = temperature,
            Humidity = humidity,
            DataSource = "API"
        };

        // Prevent saving the same measurement twice.
        bool exists = await _db.WeatherDataPoints.AnyAsync(w =>
            w.StationName == weather.StationName &&
            w.Timestamp == weather.Timestamp);

        if (exists)
        {
            return (weather, false);
        }

        // Save the new measurement.
        await _db.WeatherDataPoints.AddAsync(weather);
        await _db.SaveChangesAsync();

        return (weather, true);
    }
}
