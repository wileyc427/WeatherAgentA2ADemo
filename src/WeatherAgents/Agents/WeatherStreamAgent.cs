using System.Text.Json;
using A2A;
using WeatherAgents.Services;

namespace WeatherAgents.Agents;

public class WeatherStreamAgent(IWeatherService weatherService) : IAgentHandler
{
    public async Task ExecuteAsync(RequestContext context, AgentEventQueue eventQueue, CancellationToken cancellationToken)
    {
        var updater = new TaskUpdater(eventQueue, context.TaskId, context.ContextId);
        await updater.SubmitAsync(cancellationToken);

        await updater.StartWorkAsync(
            new Message
            {
                Role = Role.Agent,
                MessageId = Guid.NewGuid().ToString("N"),
                Parts = [Part.FromText("Fetching weather data...")]
            },
            cancellationToken);

        await Task.Delay(500, cancellationToken);

        var weather = weatherService.GetWeather(context.UserText);
        var json = JsonSerializer.SerializeToElement(weather);

        await updater.AddArtifactAsync(
            [Part.FromData(json)],
            cancellationToken: cancellationToken);

        await updater.CompleteAsync(cancellationToken: cancellationToken);
    }
}
