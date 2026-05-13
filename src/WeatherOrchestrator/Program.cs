using A2A;
using A2A.AspNetCore;
using WeatherOrchestrator.Agents;
using WeatherOrchestrator.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient("WeatherAgentsClient");
builder.Services.AddSingleton<IAgentDiscoveryService, AgentDiscoveryService>();
builder.Services.AddSingleton<IAgentOrchestrationService, AgentOrchestrationService>();

var orchestratorCard = new AgentCard
{
    Name = "Weather Orchestrator Agent",
    Description = "Discovers all registered weather agents and fans out requests to each, returning a merged flat list of classified responses.",
    Version = "1.0.0",
    DefaultInputModes = ["text/plain"],
    DefaultOutputModes = ["application/json"],
    Capabilities = new AgentCapabilities { Streaming = false },
    Skills =
    [
        new AgentSkill
        {
            Id = "orchestrate-weather",
            Name = "Orchestrate Weather Agents",
            Description = "Discovers agents via /.well-known/agents.json, fans out concurrently, and returns merged results."
        }
    ]
};

builder.Services.AddA2AAgent<OrchestratorAgent>(orchestratorCard);

var app = builder.Build();

app.MapA2A("/agents/orchestrator");
app.MapWellKnownAgentCard(orchestratorCard, "/agents/orchestrator");
app.MapGet("/.well-known/agents.json",
    () => Results.Ok(new { agents = new[] { orchestratorCard } }));

app.Run();
