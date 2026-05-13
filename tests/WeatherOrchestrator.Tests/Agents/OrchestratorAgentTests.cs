using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using WeatherOrchestrator.Tests.Helpers;

namespace WeatherOrchestrator.Tests.Agents;

public class OrchestratorAgentTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public OrchestratorAgentTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(b => b.ConfigureServices(services =>
            services.AddHttpClient("WeatherAgentsClient")
                .ConfigurePrimaryHttpMessageHandler(
                    () => new MockHttpMessageHandler(DefaultMockHandler))));
    }

    private static Task<HttpResponseMessage> DefaultMockHandler(
        HttpRequestMessage req, CancellationToken ct)
    {
        return req.RequestUri!.AbsolutePath switch
        {
            "/.well-known/agents.json" => Task.FromResult(DiscoveryResponse()),
            "/agents/weather"          => Task.FromResult(DataResponse()),
            "/agents/weather-stream"   => Task.FromResult(StreamResponse()),
            "/agents/weather-artifact" => Task.FromResult(ArtifactResponse()),
            _                          => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound))
        };
    }

    private static HttpResponseMessage DiscoveryResponse() => JsonResponse("""
        {
          "agents": [
            { "name": "Weather Agent",         "url": "http://agents-host/agents/weather",          "capabilities": { "streaming": false }, "defaultOutputModes": ["application/json"] },
            { "name": "Weather Stream Agent",  "url": "http://agents-host/agents/weather-stream",   "capabilities": { "streaming": true  }, "defaultOutputModes": ["application/json"] },
            { "name": "Weather Artifact Agent","url": "http://agents-host/agents/weather-artifact", "capabilities": { "streaming": false }, "defaultOutputModes": ["text/plain"] }
          ]
        }
        """);

    private static HttpResponseMessage DataResponse() => JsonResponse("""
        {
          "jsonrpc": "2.0", "id": "d1",
          "result": { "task": { "status": { "state": "TASK_STATE_COMPLETED" }, "artifacts": [] } }
        }
        """);

    private static HttpResponseMessage StreamResponse()
        => new(HttpStatusCode.OK)
        {
            Content = new StringContent(
                "data: {\"state\":\"TASK_STATE_WORKING\"}\n\ndata: {\"state\":\"TASK_STATE_COMPLETED\"}\n\n",
                System.Text.Encoding.UTF8,
                "text/event-stream")
        };

    private static HttpResponseMessage ArtifactResponse() => JsonResponse("""
        {
          "jsonrpc": "2.0", "id": "a1",
          "result": { "task": { "status": { "state": "TASK_STATE_COMPLETED" }, "artifacts": [] } }
        }
        """);

    private static HttpResponseMessage JsonResponse(string json)
        => new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };

    private async Task<JsonElement> GetResults()
    {
        var client = _factory.CreateClient();
        var request = new
        {
            jsonrpc = "2.0",
            id = "orch-1",
            method = "SendMessage",
            @params = new
            {
                message = new
                {
                    role = "ROLE_USER",
                    messageId = Guid.NewGuid().ToString("N"),
                    parts = new[] { new { text = "Weather in Seattle" } }
                }
            }
        };
        var response = await client.PostAsJsonAsync("/agents/orchestrator", request);
        var body = await response.Content.ReadFromJsonAsync<JsonDocument>();
        return body!.RootElement
            .GetProperty("result")
            .GetProperty("task")
            .GetProperty("artifacts")[0]
            .GetProperty("parts")[0]
            .GetProperty("data");
    }

    [Fact]
    public async Task Orchestrator_ReturnsCompletedTask()
    {
        var client = _factory.CreateClient();
        var request = new
        {
            jsonrpc = "2.0", id = "orch-0", method = "SendMessage",
            @params = new
            {
                message = new
                {
                    role = "ROLE_USER",
                    messageId = Guid.NewGuid().ToString("N"),
                    parts = new[] { new { text = "Weather in Seattle" } }
                }
            }
        };
        var response = await client.PostAsJsonAsync("/agents/orchestrator", request);
        var body = await response.Content.ReadFromJsonAsync<JsonDocument>();
        var state = body!.RootElement
            .GetProperty("result").GetProperty("task")
            .GetProperty("status").GetProperty("state").GetString();
        Assert.Equal("TASK_STATE_COMPLETED", state);
    }

    [Fact]
    public async Task Orchestrator_ResultsContainAllThreeAgents()
    {
        var results = await GetResults();
        Assert.Equal(3, results.GetArrayLength());
    }

    [Fact]
    public async Task Orchestrator_ClassifiesDataResponseCorrectly()
    {
        var results = await GetResults();
        var entry = results.EnumerateArray()
            .First(r => r.GetProperty("agentName").GetString() == "Weather Agent");
        Assert.Equal("Data", entry.GetProperty("responseType").GetString());
    }

    [Fact]
    public async Task Orchestrator_ClassifiesStreamingResponseCorrectly()
    {
        var results = await GetResults();
        var entry = results.EnumerateArray()
            .First(r => r.GetProperty("agentName").GetString() == "Weather Stream Agent");
        Assert.Equal("Streaming", entry.GetProperty("responseType").GetString());
    }

    [Fact]
    public async Task Orchestrator_ClassifiesArtifactResponseCorrectly()
    {
        var results = await GetResults();
        var entry = results.EnumerateArray()
            .First(r => r.GetProperty("agentName").GetString() == "Weather Artifact Agent");
        Assert.Equal("Artifact", entry.GetProperty("responseType").GetString());
    }

    [Fact]
    public async Task Orchestrator_HandlesAgentFailureGracefully()
    {
        var factory = _factory.WithWebHostBuilder(b => b.ConfigureServices(services =>
            services.AddHttpClient("WeatherAgentsClient")
                .ConfigurePrimaryHttpMessageHandler(() => new MockHttpMessageHandler((req, ct) =>
                    req.RequestUri!.AbsolutePath switch
                    {
                        "/.well-known/agents.json" => Task.FromResult(DiscoveryResponse()),
                        "/agents/weather"          => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)),
                        "/agents/weather-stream"   => Task.FromResult(StreamResponse()),
                        "/agents/weather-artifact" => Task.FromResult(ArtifactResponse()),
                        _                          => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound))
                    }))));

        var client = factory.CreateClient();
        var request = new
        {
            jsonrpc = "2.0", id = "orch-err", method = "SendMessage",
            @params = new
            {
                message = new
                {
                    role = "ROLE_USER",
                    messageId = Guid.NewGuid().ToString("N"),
                    parts = new[] { new { text = "Seattle" } }
                }
            }
        };
        var response = await client.PostAsJsonAsync("/agents/orchestrator", request);
        var body = await response.Content.ReadFromJsonAsync<JsonDocument>();
        var results = body!.RootElement
            .GetProperty("result").GetProperty("task")
            .GetProperty("artifacts")[0]
            .GetProperty("parts")[0]
            .GetProperty("data");

        var errorEntry = results.EnumerateArray()
            .First(r => r.GetProperty("agentName").GetString() == "Weather Agent");
        Assert.Equal("Error", errorEntry.GetProperty("responseType").GetString());

        var successCount = results.EnumerateArray()
            .Count(r => r.GetProperty("responseType").GetString() != "Error");
        Assert.Equal(2, successCount);
    }
}
