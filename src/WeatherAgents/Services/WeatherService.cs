using WeatherAgents.Models;

namespace WeatherAgents.Services;

public class WeatherService : IWeatherService
{
    private static readonly string[] KnownLocations =
    [
        "New York", "Seattle", "Chicago", "Los Angeles", "Denver",
        "Rosslyn", "Washington", "Atlanta", "Boston", "Miami"
    ];

    public WeatherData GetWeather(string? prompt)
    {
        var location = KnownLocations.FirstOrDefault(loc =>
            prompt?.Contains(loc, StringComparison.OrdinalIgnoreCase) == true)
            ?? "Rosslyn, VA";

        return new WeatherData(
            Location: location,
            Condition: "Partly Cloudy",
            TemperatureF: 68,
            Humidity: 55,
            Wind: "NW 10 mph");
    }
}
