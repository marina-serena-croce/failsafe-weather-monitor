
using FailSafeWeatherMonitor.Core.Models;
using FailSafeWeatherMonitor.Data;
using Microsoft.EntityFrameworkCore;

namespace FailSafeWeatherMonitor.ConsoleApp.Services;

public class WeatherStatisticsService
{
    private readonly WeatherDbContext _db;

    public WeatherStatisticsService(WeatherDbContext db)
    {
        _db = db;
    }

    // Find every unique station stored in the database.
    public async Task<List<string>> GetStationNamesAsync()
    {
        return await _db.WeatherDataPoints
            .AsNoTracking()
            .Select(w => w.StationName)
            .Distinct()
            .OrderBy(name => name)
            .ToListAsync();
    }

    // Retrieve measurements for one station, sorted by time.
    public async Task<List<WeatherDataPoint>> GetMeasurementsAsync(
        string stationName)
    {
        return await _db.WeatherDataPoints
            .AsNoTracking()
            .Where(w => w.StationName == stationName)
            .OrderBy(w => w.Timestamp)
            .ToListAsync();
    }

    // Calculate temperature statistics using LINQ.
    public static (double Min, double Max, double Average)
        CalculateTemperatureStats(
            IReadOnlyCollection<WeatherDataPoint> measurements)
    {
        if (measurements.Count == 0)
        {
            throw new ArgumentException(
                "Cannot calculate statistics without measurements.");
        }

        return (
            measurements.Min(w => w.Temperature),
            measurements.Max(w => w.Temperature),
            measurements.Average(w => w.Temperature)
        );
    }
}
