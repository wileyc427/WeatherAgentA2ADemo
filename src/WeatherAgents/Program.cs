using A2A;
using A2A.AspNetCore;
using Microsoft.Extensions.Logging;
using WeatherAgents.Agents;
using WeatherAgents.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IWeatherService, WeatherService>();

var weatherCard = new AgentCard
{
    Name = "Weather Agent",
    Description = "Returns current weather as a JSON payload.",
    Version = "1.0.0",
    DefaultInputModes = ["text/plain"],
    DefaultOutputModes = ["application/json"],
    Capabilities = new AgentCapabilities { Streaming = false },
    Skills =
    [
        new AgentSkill
        {
            Id = "weather",
            Name = "Weather Lookup",
            Description = "Returns weather for a location (defaults to Rosslyn, VA)."
        }
    ]
};

var streamCard = new AgentCard
{
    Name = "Weather Stream Agent",
    Description = "Returns current weather as a streaming SSE response.",
    Version = "1.0.0",
    DefaultInputModes = ["text/plain"],
    DefaultOutputModes = ["application/json"],
    Capabilities = new AgentCapabilities { Streaming = true },
    Skills =
    [
        new AgentSkill
        {
            Id = "weather-stream",
            Name = "Weather Lookup (Streaming)",
            Description = "Streams weather updates for a location (defaults to Rosslyn, VA)."
        }
    ]
};

var artifactCard = new AgentCard
{
    Name = "Weather Artifact Agent",
    Description = "Returns current weather as a file artifact.",
    Version = "1.0.0",
    DefaultInputModes = ["text/plain"],
    DefaultOutputModes = ["application/json"],
    Capabilities = new AgentCapabilities { Streaming = false },
    Skills =
    [
        new AgentSkill
        {
            Id = "weather-artifact",
            Name = "Weather Lookup (Artifact)",
            Description = "Returns weather for a location as a file artifact (defaults to Rosslyn, VA)."
        }
    ]
};

// This bootstraps all the dependencies for the A@A sdk, and registers the WeatherAgent in DI so it can 
// be served at /agents/weather with the provided card metadata.
// Remaining Agents will be manually constructed and served with their own A2AServer instances to demonstrate flexibility of the SDK, but could also be registered in DI and served with MapA2AAgent if desired.
builder.Services.AddA2AAgent<WeatherAgent>(weatherCard);

var app = builder.Build();

// Map the DI-registered WeatherAgent at /agents/weather
app.MapA2A("/agents/weather");

// Serve agent cards for manually-constructed agents
app.MapWellKnownAgentCard(streamCard, "/agents/weather-stream");
app.MapWellKnownAgentCard(artifactCard, "/agents/weather-artifact");

// Construct a second A2AServer for WeatherStreamAgent using shared DI services
var weatherStreamAgent = new WeatherStreamAgent(app.Services.GetRequiredService<IWeatherService>());
var streamHandler = new A2AServer(
    weatherStreamAgent,
    app.Services.GetRequiredService<ITaskStore>(),
    app.Services.GetRequiredService<ChannelEventNotifier>(),
    app.Services.GetRequiredService<ILogger<A2AServer>>(),
    app.Services.GetRequiredService<A2AServerOptions>());

app.MapA2A(streamHandler, "/agents/weather-stream");

var weatherArtifactAgent = new WeatherArtifactAgent(app.Services.GetRequiredService<IWeatherService>());
var artifactHandler = new A2AServer(
    weatherArtifactAgent,
    app.Services.GetRequiredService<ITaskStore>(),
    app.Services.GetRequiredService<ChannelEventNotifier>(),
    app.Services.GetRequiredService<ILogger<A2AServer>>(),
    app.Services.GetRequiredService<A2AServerOptions>());

app.MapA2A(artifactHandler, "/agents/weather-artifact");

app.MapGet("/.well-known/agents.json", (HttpContext ctx) =>
{
    var baseUrl = $"{ctx.Request.Scheme}://{ctx.Request.Host}";
    return Results.Json(
        new
        {
            agents = new[]
            {
                BuildCard(weatherCard,  $"{baseUrl}/agents/weather"),
                BuildCard(streamCard,   $"{baseUrl}/agents/weather-stream"),
                BuildCard(artifactCard, $"{baseUrl}/agents/weather-artifact"),
            }
        },
        new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
});

static object BuildCard(AgentCard card, string url) => new
{
    name = card.Name,
    url,
    description = card.Description,
    version = card.Version,
    capabilities = new { streaming = card.Capabilities?.Streaming ?? false },
    defaultInputModes = card.DefaultInputModes,
    defaultOutputModes = card.DefaultOutputModes,
};

app.Run();
