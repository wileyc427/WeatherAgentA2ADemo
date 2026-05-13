using System.Text.Json;
using A2A;
using WeatherAgents.Models;
using WeatherAgents.Services;

namespace WeatherAgents.Agents;

public class WeatherAgent(IWeatherService weatherService) : IAgentHandler
{
    public async Task ExecuteAsync(RequestContext context, AgentEventQueue eventQueue, CancellationToken cancellationToken)
    {
        var updater = new TaskUpdater(eventQueue, context.TaskId, context.ContextId);
        await updater.SubmitAsync(cancellationToken);

        WeatherData weather = weatherService.GetWeather(context.UserText);
        JsonElement json = JsonSerializer.SerializeToElement(weather);

        await updater.AddArtifactAsync(
            [Part.FromData(json)],
            cancellationToken: cancellationToken);

        await updater.CompleteAsync(cancellationToken: cancellationToken);
    }
}
