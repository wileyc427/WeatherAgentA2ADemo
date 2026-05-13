using System.Text;
using A2A;
using WeatherAgents.Services;

namespace WeatherAgents.Agents;

public class WeatherArtifactAgent(IWeatherService weatherService) : IAgentHandler
{
    public async Task ExecuteAsync(RequestContext context, AgentEventQueue eventQueue, CancellationToken cancellationToken)
    {
        var updater = new TaskUpdater(eventQueue, context.TaskId, context.ContextId);
        await updater.SubmitAsync(cancellationToken);

        var weather = weatherService.GetWeather(context.UserText);

        var report = $"""
            Weather Report — {weather.Location}
            Condition:   {weather.Condition}
            Temperature: {weather.TemperatureF}°F
            Humidity:    {weather.Humidity}%
            Wind:        {weather.Wind}
            """;

        var bytes = Encoding.UTF8.GetBytes(report);

        await updater.AddArtifactAsync(
            [Part.FromRaw(bytes, "text/plain", "weather-report.txt")],
            name: "weather-report.txt",
            cancellationToken: cancellationToken);

        await updater.CompleteAsync(cancellationToken: cancellationToken);
    }
}
