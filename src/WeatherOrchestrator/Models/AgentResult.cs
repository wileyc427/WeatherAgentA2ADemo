namespace WeatherOrchestrator.Models;

public record AgentResult(
    string AgentName,
    string AgentUrl,
    ResponseType ResponseType,
    string Content);
