namespace WeatherOrchestrator.Models;

public record DiscoveredAgent(
    string Name,
    string Url,
    bool Streaming,
    string[] DefaultOutputModes);
