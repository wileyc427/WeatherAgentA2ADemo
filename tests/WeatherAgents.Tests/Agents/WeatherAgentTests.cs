using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using WeatherAgents.Models;

namespace WeatherAgents.Tests.Agents;

public class WeatherAgentTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public WeatherAgentTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task WeatherAgent_SendMessage_ReturnsCompletedTaskWithDataArtifact()
    {
        var request = new
        {
            jsonrpc = "2.0",
            id = "test-1",
            method = "SendMessage",
            @params = new
            {
                message = new
                {
                    role = "ROLE_USER",
                    messageId = Guid.NewGuid().ToString("N"),
                    parts = new[] { new { text = "What is the weather?" } }
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/agents/weather", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonDocument>();
        var result = body!.RootElement.GetProperty("result");
        var task = result.GetProperty("task");

        Assert.Equal("TASK_STATE_COMPLETED", task.GetProperty("status").GetProperty("state").GetString());
        Assert.True(task.GetProperty("artifacts").GetArrayLength() > 0);
    }

    [Fact]
    public async Task WeatherAgent_SendMessage_ArtifactContainsWeatherData()
    {
        var request = new
        {
            jsonrpc = "2.0",
            id = "test-2",
            method = "SendMessage",
            @params = new
            {
                message = new
                {
                    role = "ROLE_USER",
                    messageId = Guid.NewGuid().ToString("N"),
                    parts = new[] { new { text = "Weather in Seattle please" } }
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/agents/weather", request);
        var body = await response.Content.ReadFromJsonAsync<JsonDocument>();
        var result = body!.RootElement.GetProperty("result");
        var task = result.GetProperty("task");
        var artifactData = task
            .GetProperty("artifacts")[0]
            .GetProperty("parts")[0]
            .GetProperty("data");

        var weather = artifactData.Deserialize<WeatherData>()!;
        Assert.Equal("Seattle", weather.Location);
        Assert.Equal("Partly Cloudy", weather.Condition);
    }

    [Fact]
    public async Task WeatherStreamAgent_SendStreamMessage_ReturnsSseStream()
    {
        var request = new
        {
            jsonrpc = "2.0",
            id = "stream-1",
            method = "SendStreamingMessage",
            @params = new
            {
                message = new
                {
                    role = "ROLE_USER",
                    messageId = Guid.NewGuid().ToString("N"),
                    parts = new[] { new { text = "What is the weather?" } }
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/agents/weather-stream", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("text/event-stream",
            response.Content.Headers.ContentType?.MediaType ?? "");
    }

    [Fact]
    public async Task WeatherStreamAgent_SendStreamMessage_StreamContainsCompletedEvent()
    {
        var request = new
        {
            jsonrpc = "2.0",
            id = "stream-2",
            method = "SendStreamingMessage",
            @params = new
            {
                message = new
                {
                    role = "ROLE_USER",
                    messageId = Guid.NewGuid().ToString("N"),
                    parts = new[] { new { text = "Weather in Miami" } }
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/agents/weather-stream", request);
        var sseBody = await response.Content.ReadAsStringAsync();

        Assert.Contains("TASK_STATE_COMPLETED", sseBody);
        Assert.Contains("TASK_STATE_WORKING", sseBody);
    }

    [Fact]
    public async Task WeatherArtifactAgent_SendMessage_ReturnsCompletedTaskWithFilePart()
    {
        var request = new
        {
            jsonrpc = "2.0",
            id = "artifact-1",
            method = "SendMessage",
            @params = new
            {
                message = new
                {
                    role = "ROLE_USER",
                    messageId = Guid.NewGuid().ToString("N"),
                    parts = new[] { new { text = "Get me a weather report." } }
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/agents/weather-artifact", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonDocument>();
        var task = body!.RootElement.GetProperty("result").GetProperty("task");

        Assert.Equal("TASK_STATE_COMPLETED", task.GetProperty("status").GetProperty("state").GetString());
        Assert.True(task.GetProperty("artifacts").GetArrayLength() > 0);
    }

    [Fact]
    public async Task WeatherArtifactAgent_SendMessage_ArtifactIsTextPlainFile()
    {
        var request = new
        {
            jsonrpc = "2.0",
            id = "artifact-2",
            method = "SendMessage",
            @params = new
            {
                message = new
                {
                    role = "ROLE_USER",
                    messageId = Guid.NewGuid().ToString("N"),
                    parts = new[] { new { text = "Weather in Boston" } }
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/agents/weather-artifact", request);
        var body = await response.Content.ReadFromJsonAsync<JsonDocument>();
        var task = body!.RootElement.GetProperty("result").GetProperty("task");

        var partJson = task.GetProperty("artifacts")[0].GetProperty("parts")[0].GetRawText();
        Assert.Contains("weather-report.txt", partJson);
        Assert.Contains("text/plain", partJson);
    }
}
