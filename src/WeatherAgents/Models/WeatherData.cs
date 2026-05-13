namespace WeatherAgents.Models;

public record WeatherData(
    string Location,
    string Condition,
    int TemperatureF,
    int Humidity,
    string Wind);
