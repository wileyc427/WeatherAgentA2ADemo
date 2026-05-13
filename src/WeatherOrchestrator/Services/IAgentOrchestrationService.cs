using WeatherOrchestrator.Models;

namespace WeatherOrchestrator.Services;

public interface IAgentOrchestrationService
{
    Task<IReadOnlyList<AgentResult>> OrchestrateAsync(
        IReadOnlyList<DiscoveredAgent> agents,
        string location,
        CancellationToken ct = default);
}
