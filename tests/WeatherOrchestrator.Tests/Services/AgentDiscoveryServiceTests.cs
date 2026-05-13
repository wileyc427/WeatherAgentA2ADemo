using System.Net;
using Microsoft.Extensions.Configuration;
using WeatherOrchestrator.Services;
using WeatherOrchestrator.Tests.Helpers;

namespace WeatherOrchestrator.Tests.Services;

public class AgentDiscoveryServiceTests
{
    private static IAgentDiscoveryService BuildService(string responseJson, string baseUrl = "http://agents-host")
    {
        var handler = new MockHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseJson, System.Text.Encoding.UTF8, "application/json")
            }));

        var factory = new MockHttpClientFactory(handler);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["WeatherAgents:BaseUrl"] = baseUrl })
            .Build();

        return new AgentDiscoveryService(factory, config);
    }

    [Fact]
    public async Task DiscoverAgentsAsync_ReturnsAllAgents()
    {
        var service = BuildService(ThreeAgentJson);
        var agents = await service.DiscoverAgentsAsync();
        Assert.Equal(3, agents.Count);
    }

    [Fact]
    public async Task DiscoverAgentsAsync_ParsesAgentName()
    {
        var service = BuildService(ThreeAgentJson);
        var agents = await service.DiscoverAgentsAsync();
        Assert.Contains(agents, a => a.Name == "Weather Agent");
    }

    [Fact]
    public async Task DiscoverAgentsAsync_ParsesAgentUrl()
    {
        var service = BuildService(ThreeAgentJson);
        var agents = await service.DiscoverAgentsAsync();
        Assert.Contains(agents, a => a.Url == "http://agents-host/agents/weather");
    }

    [Fact]
    public async Task DiscoverAgentsAsync_ParsesStreamingFlag()
    {
        var service = BuildService(ThreeAgentJson);
        var agents = await service.DiscoverAgentsAsync();
        var stream = agents.Single(a => a.Name == "Weather Stream Agent");
        Assert.True(stream.Streaming);
    }

    [Fact]
    public async Task DiscoverAgentsAsync_ParsesOutputModes()
    {
        var service = BuildService(ThreeAgentJson);
        var agents = await service.DiscoverAgentsAsync();
        var artifact = agents.Single(a => a.Name == "Weather Artifact Agent");
        Assert.Contains("text/plain", artifact.DefaultOutputModes);
    }

    private const string ThreeAgentJson = """
        {
          "agents": [
            { "name": "Weather Agent", "url": "http://agents-host/agents/weather", "capabilities": { "streaming": false }, "defaultOutputModes": ["application/json"] },
            { "name": "Weather Stream Agent", "url": "http://agents-host/agents/weather-stream", "capabilities": { "streaming": true }, "defaultOutputModes": ["application/json"] },
            { "name": "Weather Artifact Agent", "url": "http://agents-host/agents/weather-artifact", "capabilities": { "streaming": false }, "defaultOutputModes": ["text/plain"] }
          ]
        }
        """;
}
