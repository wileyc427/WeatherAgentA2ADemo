using System.Text.Json;
using WeatherOrchestrator.Models;

namespace WeatherOrchestrator.Services;

public class AgentDiscoveryService(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration) : IAgentDiscoveryService
{
    public async Task<IReadOnlyList<DiscoveredAgent>> DiscoverAgentsAsync(CancellationToken ct = default)
    {
        var baseUrl = configuration["WeatherAgents:BaseUrl"]
            ?? throw new InvalidOperationException("WeatherAgents:BaseUrl is not configured.");

        var client = httpClientFactory.CreateClient("WeatherAgentsClient");
        var response = await client.GetAsync($"{baseUrl}/.well-known/agents.json", ct);
        response.EnsureSuccessStatusCode();

        using var doc = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);

        var agents = new List<DiscoveredAgent>();
        foreach (var element in doc.RootElement.GetProperty("agents").EnumerateArray())
        {
            var name = element.GetProperty("name").GetString() ?? string.Empty;
            var url = element.GetProperty("url").GetString() ?? string.Empty;
            var streaming = element.TryGetProperty("capabilities", out var caps)
                && caps.TryGetProperty("streaming", out var s)
                && s.GetBoolean();
            var outputModes = element.TryGetProperty("defaultOutputModes", out var modes)
                ? modes.EnumerateArray().Select(m => m.GetString()!).ToArray()
                : Array.Empty<string>();

            agents.Add(new DiscoveredAgent(name, url, streaming, outputModes));
        }

        return agents;
    }
}
