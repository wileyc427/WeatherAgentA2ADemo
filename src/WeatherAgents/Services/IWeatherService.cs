using WeatherAgents.Models;

namespace WeatherAgents.Services;

public interface IWeatherService
{
    WeatherData GetWeather(string? prompt);
}
