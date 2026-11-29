
using System.Globalization;
using FailSafeWeatherMonitor.Core.Models;
using FailSafeWeatherMonitor.Data;
using Microsoft.EntityFrameworkCore;

namespace FailSafeWeatherMonitor.ConsoleApp.Services;

public class FileImportService
{
    private readonly WeatherDbContext _db;

    public FileImportService(WeatherDbContext db)
    {
        _db = db;
    }

    public async Task<(int Imported, int Rejected, int Duplicates)> ImportAsync(
        string filePath)
    {
        string logPath = Path.Combine(
            AppContext.BaseDirectory, "bad_data.log");

        await using var logWriter = new StreamWriter(logPath, append: false);
        using var reader = new StreamReader(filePath);

        // The first line contains column names.
        await reader.ReadLineAsync();

        int imported = 0;
        int rejected = 0;
        int duplicates = 0;

        var seenInFile = new HashSet<(string, DateTime)>();

        string? line;

        while ((line = await reader.ReadLineAsync()) != null)
        {
            if (!TryParseWeather(line, out var weather))
            {
                await logWriter.WriteLineAsync(line);
                rejected++;
                continue;
            }

            var key = (weather.StationName, weather.Timestamp);

            bool alreadyExists =
                !seenInFile.Add(key) ||
                await _db.WeatherDataPoints.AnyAsync(w =>
                    w.StationName == weather.StationName &&
                    w.Timestamp == weather.Timestamp);

            if (alreadyExists)
            {
                duplicates++;
                continue;
            }

            await _db.WeatherDataPoints.AddAsync(weather);
            imported++;
        }

        await _db.SaveChangesAsync();

        return (imported, rejected, duplicates);
    }

    private static bool TryParseWeather(
        string line, out WeatherDataPoint weather)
    {
        weather = new WeatherDataPoint();

        string[] columns = line.Split('\t');

        if (columns.Length != 4 ||
            string.IsNullOrWhiteSpace(columns[0]))
        {
            return false;
        }

        bool validDate = DateTime.TryParseExact(
            columns[1].Trim(),
            "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime timestamp);

        if (!validDate)
            return false;

        bool validTemperature = double.TryParse(
            columns[2].Trim().Replace(',', '.'),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out double temperature);

        if (!validTemperature || temperature < -90 || temperature > 60)
            return false;

        bool validHumidity = double.TryParse(
            columns[3].Trim().Replace(',', '.'),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out double humidity);

        if (!validHumidity || humidity < 0 || humidity > 100)
            return false;

        weather = new WeatherDataPoint
        {
            StationName = columns[0].Trim(),
            Timestamp = timestamp,
            Temperature = temperature,
            Humidity = humidity,
            DataSource = "CSV-File"
        };

        return true;
    }
}
