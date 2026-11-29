
using System.Globalization;
using FailSafeWeatherMonitor.ConsoleApp.Services;
using Spectre.Console;

namespace FailSafeWeatherMonitor.ConsoleApp.Menus;

public class WeatherMenu
{
    private readonly FileImportService _importer;
    private readonly WeatherApiService _api;
    private readonly WeatherStatisticsService _statistics;

    public WeatherMenu(
        FileImportService importer,
        WeatherApiService api,
        WeatherStatisticsService statistics)
    {
        _importer = importer;
        _api = api;
        _statistics = statistics;
    }

    public async Task RunAsync()
    {
        while (true)
        {
            AnsiConsole.Write(
                new FigletText("WeatherMonitor")
                    .Color(Color.Blue));

            string choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[bold]What would you like to do?[/]")
                    .PageSize(5)
                    .AddChoices(
                        "Import historical data",
                        "Fetch live weather",
                        "View weather statistics",
                        "Exit"));

            if (choice == "Exit")
            {
                AnsiConsole.MarkupLine("[green]Goodbye![/]");
                return;
            }

            try
            {
                switch (choice)
                {
                    case "Import historical data":
                        await ImportHistoricalAsync();
                        break;

                    case "Fetch live weather":
                        await FetchLiveWeatherAsync();
                        break;

                    case "View weather statistics":
                        await ShowStatisticsAsync();
                        break;
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine(
                    $"[red]Error:[/] {Markup.Escape(ex.Message)}");
            }

            AnsiConsole.MarkupLine(
                "\n[grey]Press Enter to return to the menu...[/]");

            Console.ReadLine();
            AnsiConsole.Clear();
        }
    }

    private async Task ImportHistoricalAsync()
    {
        string filePath = Path.Combine(
            AppContext.BaseDirectory,
            "SampleData",
            "weather_data.csv");

        var result = await _importer.ImportAsync(filePath);

        var table = new Table()
            .Border(TableBorder.Rounded);

        table.AddColumn("Import result");
        table.AddColumn("Records");

        table.AddRow("Imported", result.Imported.ToString());
        table.AddRow("Rejected", result.Rejected.ToString());
        table.AddRow("Duplicates", result.Duplicates.ToString());

        AnsiConsole.Write(table);
    }

    private async Task FetchLiveWeatherAsync()
    {
        var result = await _api.FetchAndSaveAsync();

        var weather = result.Measurement;

        var table = new Table()
            .Border(TableBorder.Rounded);

        table.AddColumn("Property");
        table.AddColumn("Value");

        table.AddRow("Station", Markup.Escape(weather.StationName));
        table.AddRow("Time", weather.Timestamp.ToString("yyyy-MM-dd HH:mm"));
        table.AddRow("Temperature",
            weather.Temperature.ToString("F1", CultureInfo.InvariantCulture) + " °C");
        table.AddRow("Humidity",
            weather.Humidity.ToString("F1", CultureInfo.InvariantCulture) + "%");
        table.AddRow("Status",
            result.Saved ? "Saved" : "Duplicate skipped");

        AnsiConsole.Write(table);
    }

    private async Task ShowStatisticsAsync()
    {
        var stations = await _statistics.GetStationNamesAsync();

        if (stations.Count == 0)
        {
            AnsiConsole.MarkupLine(
                "[yellow]No weather measurements found.[/]");
            return;
        }

        string selectedStation = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("[bold]Choose a weather station:[/]")
                .PageSize(10)
                .AddChoices(stations));

        var measurements =
            await _statistics.GetMeasurementsAsync(selectedStation);

        if (measurements.Count == 0)
        {
            AnsiConsole.MarkupLine(
                "[yellow]No measurements found for this station.[/]");
            return;
        }

        var table = new Table()
            .Border(TableBorder.Rounded);

        table.AddColumn("Timestamp");
        table.AddColumn("Temperature");
        table.AddColumn("Humidity");
        table.AddColumn("Source");

        foreach (var weather in measurements)
        {
            table.AddRow(
                weather.Timestamp.ToString("yyyy-MM-dd HH:mm"),
                weather.Temperature.ToString("F2", CultureInfo.InvariantCulture) + " °C",
                weather.Humidity.ToString("F1", CultureInfo.InvariantCulture) + "%",
                Markup.Escape(weather.DataSource));
        }

        AnsiConsole.MarkupLine(
            $"\n[bold blue]Station: {Markup.Escape(selectedStation)}[/]");

        AnsiConsole.Write(table);

        var stats =
            WeatherStatisticsService.CalculateTemperatureStats(measurements);

        var summary = new Table()
            .Border(TableBorder.Rounded);

        summary.AddColumn("Statistic");
        summary.AddColumn("Temperature");

        summary.AddRow("Lowest",
            stats.Min.ToString("F2", CultureInfo.InvariantCulture) + " °C");
        summary.AddRow("Highest",
            stats.Max.ToString("F2", CultureInfo.InvariantCulture) + " °C");
        summary.AddRow("Average",
            stats.Average.ToString("F2", CultureInfo.InvariantCulture) + " °C");

        AnsiConsole.Write(summary);
    }
}
