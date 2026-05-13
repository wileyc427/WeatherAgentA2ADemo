using System.Text.Json;
using System.Text.Json.Serialization;
using A2A;
using WeatherOrchestrator.Services;

namespace WeatherOrchestrator.Agents;

public class OrchestratorAgent(
    IAgentDiscoveryService discoveryService,
    IAgentOrchestrationService orchestrationService) : IAgentHandler
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task ExecuteAsync(
        RequestContext context,
        AgentEventQueue eventQueue,
        CancellationToken cancellationToken)
    {
        var updater = new TaskUpdater(eventQueue, context.TaskId, context.ContextId);
        await updater.SubmitAsync(cancellationToken);

        var agents = await discoveryService.DiscoverAgentsAsync(cancellationToken);
        var results = await orchestrationService.OrchestrateAsync(
            agents, context.UserText ?? string.Empty, cancellationToken);

        var json = JsonSerializer.SerializeToElement(results, SerializerOptions);
        await updater.AddArtifactAsync([Part.FromData(json)], cancellationToken: cancellationToken);

        await updater.CompleteAsync(cancellationToken: cancellationToken);
    }
}
