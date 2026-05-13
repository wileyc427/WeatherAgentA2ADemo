using WeatherOrchestrator.Models;

namespace WeatherOrchestrator.Services;

public interface IAgentDiscoveryService
{
    Task<IReadOnlyList<DiscoveredAgent>> DiscoverAgentsAsync(CancellationToken ct = default);
}
