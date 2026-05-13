# WeatherAgents

A demo of the [A2A (Agent-to-Agent) protocol](https://github.com/a2aproject/a2a-dotnet) built with .NET 10. Two ASP.NET Core services demonstrate the full A2A ecosystem: three weather agents covering every response mode, and an orchestrator agent that discovers and fans out to all of them.

The LLM call is stubbed — all agents return hardcoded weather data.

## Services

| Service              | Port   | Purpose                                          |
| -------------------- | ------ | ------------------------------------------------ |
| `WeatherAgents`      | `5000` | Three weather agents, one per A2A response mode  |
| `WeatherOrchestrator`| `5001` | Discovers all agents and orchestrates them       |

## Agents

### Weather Agents (`src/WeatherAgents`)

| Agent                  | Route                           | Response mode          |
| ---------------------- | ------------------------------- | ---------------------- |
| Weather Agent          | `POST /agents/weather`          | Single JSON payload    |
| Weather Stream Agent   | `POST /agents/weather-stream`   | SSE event stream       |
| Weather Artifact Agent | `POST /agents/weather-artifact` | Downloadable text file |

Each agent also exposes its metadata at `GET {route}/.well-known/agent-card.json`.

### Orchestrator Agent (`src/WeatherOrchestrator`)

| Agent                     | Route                       | Response mode       |
| ------------------------- | --------------------------- | ------------------- |
| Weather Orchestrator Agent | `POST /agents/orchestrator` | Single JSON payload |

The orchestrator is itself an A2A agent. When called, it:

1. Fetches `http://localhost:5000/.well-known/agents.json` to discover all downstream agents dynamically
2. Fans out to all three weather agents concurrently
3. Classifies each response as `Data`, `Streaming`, `Artifact`, or `Error`
4. Returns a merged flat array of results as a single A2A artifact

```bash
curl -s -X POST http://localhost:5001/agents/orchestrator \
  -H "Content-Type: application/json" \
  -d '{
    "jsonrpc": "2.0",
    "id": "1",
    "method": "SendMessage",
    "params": {
      "message": {
        "role": "ROLE_USER",
        "messageId": "msg-orch",
        "parts": [{ "text": "Weather in Seattle" }]
      }
    }
  }' | jq '.result.task.artifacts[0].parts[0].data'
```

Response — a flat array with one entry per discovered agent:

```json
[
  {
    "agentName": "Weather Agent",
    "agentUrl": "http://localhost:5000/agents/weather",
    "responseType": "Data",
    "content": "{...json-rpc response...}"
  },
  {
    "agentName": "Weather Stream Agent",
    "agentUrl": "http://localhost:5000/agents/weather-stream",
    "responseType": "Streaming",
    "content": "data: {...}\n\ndata: {...}\n\n"
  },
  {
    "agentName": "Weather Artifact Agent",
    "agentUrl": "http://localhost:5000/agents/weather-artifact",
    "responseType": "Artifact",
    "content": "{...json-rpc response with base64 file...}"
  }
]
```

## Agent discovery

Another agent (or orchestrator) uses the A2A agent card to learn what an agent can do before calling it. The orchestration flow is:

### 0. List all agents (optional)

Fetch the agent directory to get all cards in one request — no need to know individual agent URLs in advance:

```bash
curl http://localhost:5000/.well-known/agents.json
```

Returns `{ "agents": [ ...card, ...card, ...card ] }`. Each card includes the agent's `url`, which is what you POST to in step 2.

Individual cards are still available at their own well-known paths (useful if you already know which agent you want):

```bash
curl http://localhost:5000/agents/weather/.well-known/agent-card.json
curl http://localhost:5000/agents/weather-stream/.well-known/agent-card.json
curl http://localhost:5000/agents/weather-artifact/.well-known/agent-card.json
```

### 1. Select the right agent

Inspect the card fields to pick the agent that fits the task:

| If you need…                        | Agent card to fetch                                    | Key signal                       |
| ----------------------------------- | ------------------------------------------------------ | -------------------------------- |
| Structured JSON in one response     | `/agents/weather/.well-known/agent-card.json`          | `capabilities.streaming: false`  |
| Live updates as the work progresses | `/agents/weather-stream/.well-known/agent-card.json`   | `capabilities.streaming: true`   |
| A downloadable file artifact        | `/agents/weather-artifact/.well-known/agent-card.json` | `defaultOutputModes: text/plain` |

### 2. Call the agent

Use the `url` from the card as the POST endpoint. Send `SendMessage` for the payload and artifact agents, or `SendStreamingMessage` for the stream agent. See [Sending a request](#sending-a-request) for full payload examples.

## Running locally

**Prerequisites:** [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

Run each service in a separate terminal:

```bash
# Terminal 1 — weather agents on port 5000
dotnet run --project src/WeatherAgents

# Terminal 2 — orchestrator on port 5001
dotnet run --project src/WeatherOrchestrator
```

### Sending a request

All agents accept A2A JSON-RPC requests. Use `SendMessage` for the payload and artifact agents, or `SendStreamingMessage` for the stream agent.

**Single payload — `/agents/weather`:**

```bash
curl -s -X POST http://localhost:5000/agents/weather \
  -H "Content-Type: application/json" \
  -d '{
    "jsonrpc": "2.0",
    "id": "1",
    "method": "SendMessage",
    "params": {
      "message": {
        "role": "ROLE_USER",
        "messageId": "msg-1",
        "parts": [{ "text": "What is the weather in Seattle?" }]
      }
    }
  }'
```

**SSE stream — `/agents/weather-stream`:**

```bash
curl -s -X POST http://localhost:5000/agents/weather-stream \
  -H "Content-Type: application/json" \
  -d '{
    "jsonrpc": "2.0",
    "id": "2",
    "method": "SendStreamingMessage",
    "params": {
      "message": {
        "role": "ROLE_USER",
        "messageId": "msg-2",
        "parts": [{ "text": "Weather in Miami" }]
      }
    }
  }'
```

**File artifact — `/agents/weather-artifact`:**

```bash
curl -s -X POST http://localhost:5000/agents/weather-artifact \
  -H "Content-Type: application/json" \
  -d '{
    "jsonrpc": "2.0",
    "id": "3",
    "method": "SendMessage",
    "params": {
      "message": {
        "role": "ROLE_USER",
        "messageId": "msg-3",
        "parts": [{ "text": "Get me a weather report for Boston" }]
      }
    }
  }'
```

## Running with Docker

```bash
docker build -t weather-agents .
docker run --rm -p 8080:8080 weather-agents
```

The WeatherAgents API will be available at `http://localhost:8080`. The orchestrator does not yet have a Dockerfile — run it locally against the Docker-hosted weather agents by setting `WeatherAgents__BaseUrl=http://localhost:8080`.

## Running tests

```bash
dotnet test WeatherAgents.slnx
```

## Project structure

```
src/
  WeatherAgents/
    Agents/
      WeatherAgent.cs           # Single JSON payload
      WeatherStreamAgent.cs     # SSE streaming
      WeatherArtifactAgent.cs   # Text file artifact
    Models/
      WeatherData.cs            # Weather record
    Services/
      IWeatherService.cs        # Service interface
      WeatherService.cs         # Stub implementation
    Program.cs                  # App bootstrap and route wiring
  WeatherOrchestrator/
    Agents/
      OrchestratorAgent.cs      # A2A handler — discover, fan out, merge
    Models/
      AgentResult.cs            # Per-agent result (name, url, type, content)
      DiscoveredAgent.cs        # Parsed agent card from discovery endpoint
      ResponseType.cs           # Data | Streaming | Artifact | Error
    Services/
      IAgentDiscoveryService.cs
      AgentDiscoveryService.cs  # Fetches /.well-known/agents.json
      IAgentOrchestrationService.cs
      AgentOrchestrationService.cs  # Concurrent fan-out and classification
    Program.cs                  # App bootstrap and route wiring
tests/
  WeatherAgents.Tests/
    Agents/
      WeatherAgentTests.cs      # Integration tests for all three agents
    Services/
      WeatherServiceTests.cs    # Unit tests for location parsing
  WeatherOrchestrator.Tests/
    Agents/
      OrchestratorAgentTests.cs # Integration tests (mock HTTP, all 6 scenarios)
    Services/
      AgentDiscoveryServiceTests.cs
      AgentOrchestrationServiceTests.cs
    Helpers/
      MockHttpMessageHandler.cs
      MockHttpClientFactory.cs
Dockerfile
```
