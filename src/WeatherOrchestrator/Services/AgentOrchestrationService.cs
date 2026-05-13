using System.Net.Http.Json;
using WeatherOrchestrator.Models;

namespace WeatherOrchestrator.Services;

public class AgentOrchestrationService(IHttpClientFactory httpClientFactory) : IAgentOrchestrationService
{
    public async Task<IReadOnlyList<AgentResult>> OrchestrateAsync(
        IReadOnlyList<DiscoveredAgent> agents,
        string location,
        CancellationToken ct = default)
    {
        var tasks = agents.Select(agent => CallAgentAsync(agent, location, ct));
        return await Task.WhenAll(tasks);
    }

    private async Task<AgentResult> CallAgentAsync(
        DiscoveredAgent agent, string location, CancellationToken ct)
    {
        try
        {
            var client = httpClientFactory.CreateClient("WeatherAgentsClient");
            var method = agent.Streaming ? "SendStreamingMessage" : "SendMessage";
            var requestBody = new
            {
                jsonrpc = "2.0",
                id = Guid.NewGuid().ToString("N"),
                method,
                @params = new
                {
                    message = new
                    {
                        role = "ROLE_USER",
                        messageId = Guid.NewGuid().ToString("N"),
                        parts = new[] { new { text = location } }
                    }
                }
            };

            using var response = await client.PostAsJsonAsync(agent.Url, requestBody, ct);

            if (!response.IsSuccessStatusCode)
                return new AgentResult(agent.Name, agent.Url, ResponseType.Error,
                    $"HTTP {(int)response.StatusCode}");

            var content = await response.Content.ReadAsStringAsync(ct);
            var responseType = ClassifyResponse(agent, response);

            return new AgentResult(agent.Name, agent.Url, responseType, content);
        }
        catch (Exception ex)
        {
            return new AgentResult(agent.Name, agent.Url, ResponseType.Error, ex.Message);
        }
    }

    private static ResponseType ClassifyResponse(DiscoveredAgent agent, HttpResponseMessage response)
    {
        var contentType = response.Content.Headers.ContentType?.MediaType ?? string.Empty;
        if (contentType.StartsWith("text/event-stream", StringComparison.OrdinalIgnoreCase))
            return ResponseType.Streaming;
        if (agent.DefaultOutputModes.Contains("text/plain", StringComparer.OrdinalIgnoreCase))
            return ResponseType.Artifact;
        return ResponseType.Data;
    }
}
