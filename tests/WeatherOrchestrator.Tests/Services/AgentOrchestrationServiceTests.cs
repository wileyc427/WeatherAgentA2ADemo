using System.Net;
using WeatherOrchestrator.Models;
using WeatherOrchestrator.Services;
using WeatherOrchestrator.Tests.Helpers;

namespace WeatherOrchestrator.Tests.Services;

public class AgentOrchestrationServiceTests
{
    private static readonly DiscoveredAgent DataAgent =
        new("Weather Agent", "http://host/agents/weather", false, ["application/json"]);
    private static readonly DiscoveredAgent StreamAgent =
        new("Weather Stream Agent", "http://host/agents/weather-stream", true, ["application/json"]);
    private static readonly DiscoveredAgent ArtifactAgent =
        new("Weather Artifact Agent", "http://host/agents/weather-artifact", false, ["text/plain"]);

    private static IAgentOrchestrationService BuildService(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handlerFn)
    {
        var factory = new MockHttpClientFactory(new MockHttpMessageHandler(handlerFn));
        return new AgentOrchestrationService(factory);
    }

    [Fact]
    public async Task OrchestrateAsync_ClassifiesDataResponse()
    {
        var service = BuildService((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
            }));

        var results = await service.OrchestrateAsync([DataAgent], "Seattle", CancellationToken.None);

        Assert.Single(results);
        Assert.Equal(ResponseType.Data, results[0].ResponseType);
    }

    [Fact]
    public async Task OrchestrateAsync_ClassifiesStreamingResponse()
    {
        var service = BuildService((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("data: {}\n\n", System.Text.Encoding.UTF8, "text/event-stream")
            }));

        var results = await service.OrchestrateAsync([StreamAgent], "Seattle", CancellationToken.None);

        Assert.Single(results);
        Assert.Equal(ResponseType.Streaming, results[0].ResponseType);
    }

    [Fact]
    public async Task OrchestrateAsync_ClassifiesArtifactResponse()
    {
        var service = BuildService((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
            }));

        var results = await service.OrchestrateAsync([ArtifactAgent], "Seattle", CancellationToken.None);

        Assert.Single(results);
        Assert.Equal(ResponseType.Artifact, results[0].ResponseType);
    }

    [Fact]
    public async Task OrchestrateAsync_ClassifiesErrorOnNon2xx()
    {
        var service = BuildService((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        var results = await service.OrchestrateAsync([DataAgent], "Seattle", CancellationToken.None);

        Assert.Single(results);
        Assert.Equal(ResponseType.Error, results[0].ResponseType);
    }

    [Fact]
    public async Task OrchestrateAsync_FansOutToAllAgents()
    {
        var service = BuildService((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
            }));

        var results = await service.OrchestrateAsync(
            [DataAgent, StreamAgent, ArtifactAgent], "Seattle", CancellationToken.None);

        Assert.Equal(3, results.Count);
    }

    [Fact]
    public async Task OrchestrateAsync_SingleFailureDoesNotAbortOthers()
    {
        var service = BuildService((req, _) =>
        {
            if (req.RequestUri!.AbsolutePath.Contains("weather-stream"))
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
            });
        });

        var results = await service.OrchestrateAsync(
            [DataAgent, StreamAgent, ArtifactAgent], "Seattle", CancellationToken.None);

        Assert.Equal(3, results.Count);
        Assert.Equal(1, results.Count(r => r.ResponseType == ResponseType.Error));
        Assert.Equal(2, results.Count(r => r.ResponseType != ResponseType.Error));
    }
}
