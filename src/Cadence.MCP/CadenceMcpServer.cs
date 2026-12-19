using System.Text.Json;
using Cadence.Core.Store;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.MCP;

/// <summary>
/// MCP server over stdio. No listener of any kind — matches macOS Cadence MCP.
/// Implements initialize, tools/list, tools/call, resources/list, resources/read, prompts/list, prompts/get.
/// </summary>
public sealed class CadenceMcpServer : IDisposable
{
    private readonly StoreDb _store;
    private bool _disposed;
    private string? _clientName;
    private string? _clientVersion;

    public CadenceMcpServer(string dbPath)
    {
        _store = new StoreDb(dbPath);
    }

    public void Run()
    {
        // stdio loop: read lines from stdin, write JSON-RPC responses to stdout
        while (true)
        {
            var line = Console.In.ReadLine();
            if (line == null)
                break;

            var response = Handle(line);
            Console.Out.WriteLine(response);
            Console.Out.Flush();
        }
    }

    private string Handle(string line)
    {
        var req = JsonRpc.ParseRequest(line);
        if (req == null)
            return JsonRpc.SerializeResponse(new JsonRpc.Response
            {
                Id = string.Empty,
                Error = new JsonRpc.RpcError { Code = McpErrors.ParseError, Message = "Parse error" },
            });

        try
        {
            JsonElement? result = req.Method switch
            {
                "initialize" => HandleInitialize(req),
                "initialized" => null, // notification, no response
                "tools/list" => HandleToolsList(),
                "tools/call" => HandleToolsCall(req),
                "resources/list" => HandleResourcesList(),
                "resources/read" => HandleResourcesRead(req),
                "prompts/list" => HandlePromptsList(),
                "prompts/get" => HandlePromptsGet(req),
                _ => throw new McpException(McpErrors.MethodNotFound, $"Method not found: {req.Method}"),
            };

            if (result == null)
                return ""; // notification, no response

            return JsonRpc.SerializeResponse(new JsonRpc.Response { Id = req.Id, Result = result });
        }
        catch (McpException ex)
        {
            return JsonRpc.SerializeResponse(new JsonRpc.Response
            {
                Id = req.Id,
                Error = new JsonRpc.RpcError { Code = ex.Code, Message = ex.Message },
            });
        }
        catch (Exception ex)
        {
            return JsonRpc.SerializeResponse(new JsonRpc.Response
            {
                Id = req.Id,
                Error = new JsonRpc.RpcError { Code = McpErrors.InternalError, Message = ex.Message },
            });
        }
    }

    private JsonElement HandleInitialize(JsonRpc.Request req)
    {
        _clientName = req.Params.GetProperty("clientInfo").GetProperty("name").GetString();
        _clientVersion = req.Params.GetProperty("clientInfo").GetProperty("version").GetString();

        return JsonSerializer.SerializeToElement(new
        {
            protocolVersion = "2024-11-05",
            capabilities = new
            {
                tools = new { },
                resources = new { },
                prompts = new { },
            },
            serverInfo = new
            {
                name = "cadence",
                version = "0.2.0",
            },
        });
    }

    private JsonElement HandleToolsList()
    {
        dynamic[] tools =
        {
            new
            {
                name = "cadence.log",
                description = "Parse one line and record it as a ledger entry",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        text = new { type = "string", description = "The log line to record" },
                    },
                    required = new[] { "text" },
                },
            },
            new
            {
                name = "cadence.plan.add",
                description = "Add a task to today's plan",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        task = new { type = "string", description = "The plan task description" },
                    },
                    required = new[] { "task" },
                },
            },
            new
            {
                name = "cadence.read",
                description = "Read today's ledger entries",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        day = new { type = "string", description = "Day YYYY-MM-DD (default: today)" },
                    },
                },
            },
        };

        return JsonSerializer.SerializeToElement(new { tools });
    }

    private JsonElement HandleToolsCall(JsonRpc.Request req)
    {
        var name = req.Params.GetProperty("name").GetString()!;
        var args = req.Params.GetProperty("arguments");

        var result = name switch
        {
            "cadence.log" => HandleLogTool(args),
            "cadence.plan.add" => HandlePlanAddTool(args),
            "cadence.read" => HandleReadTool(args),
            _ => throw new McpException(McpErrors.MethodNotFound, $"Unknown tool: {name}"),
        };

        return JsonSerializer.SerializeToElement(new { content = new[] { new { type = "text", text = result } } });
    }

    private string HandleLogTool(JsonElement args)
    {
        var text = args.GetProperty("text").GetString()!;
        var parser = new Cadence.Core.Parse.CaptureParser();
        var candidate = parser.Parse(text);

        var day = Cadence.Core.Time.LocalDate.Today();
        var occurredAt = DateTimeOffset.UtcNow;

        var payload = new
        {
            description = candidate.Description,
            ticket = candidate.Ticket,
            time = candidate.Time,
            duration = candidate.Duration,
            tags = candidate.Tags,
            origin = "self",
        };

        var eventId = _store.AppendEvent(
            day, occurredAt,
            new Cadence.Core.Store.Actor { Id = "mcp-client", Type = "agent", Name = _clientName },
            "entry.created",
            JsonSerializer.Serialize(payload));

        return $"Logged: {candidate.Description}{(candidate.Ticket != null ? $" [{candidate.Ticket}]" : "")} (event {eventId})";
    }

    private string HandlePlanAddTool(JsonElement args)
    {
        var task = args.GetProperty("task").GetString()!;
        var day = Cadence.Core.Time.LocalDate.Today();
        var occurredAt = DateTimeOffset.UtcNow;

        var payload = new
        {
            description = task,
            day,
            action = "plan_add",
        };

        var eventId = _store.AppendEvent(
            day, occurredAt,
            new Cadence.Core.Store.Actor { Id = "mcp-client", Type = "agent", Name = _clientName },
            "plan.added",
            JsonSerializer.Serialize(payload));

        return $"Plan added for {day}: {task} (event {eventId})";
    }

    private string HandleReadTool(JsonElement args)
    {
        var day = args.TryGetProperty("day", out var dayProp) ? dayProp.GetString() : Cadence.Core.Time.LocalDate.Today();
        var events = _store.ReadLedger(day);
        return JsonSerializer.Serialize(events, new JsonSerializerOptions { WriteIndented = true });
    }

    private JsonElement HandleResourcesList()
    {
        var resources = new[]
        {
            new
            {
                uri = "cadence://today",
                name = "Today",
                description = "Today's ledger entries and plan",
                mimeType = "application/json",
            },
            new
            {
                uri = "cadence://ledger",
                name = "Full Ledger",
                description = "Complete hash-chained ledger",
                mimeType = "application/json",
            },
        };

        return JsonSerializer.SerializeToElement(new { resources });
    }

    private JsonElement HandleResourcesRead(JsonRpc.Request req)
    {
        var uri = req.Params.GetProperty("uri").GetString()!;
        var day = uri == "cadence://today" ? Cadence.Core.Time.LocalDate.Today() : null;
        var events = _store.ReadLedger(day);
        return JsonSerializer.SerializeToElement(new
        {
            contents = new[]
            {
                new
                {
                    uri,
                    mimeType = "application/json",
                    text = JsonSerializer.Serialize(events, new JsonSerializerOptions { WriteIndented = true }),
                },
            },
        });
    }

    private JsonElement HandlePromptsList()
    {
        var prompts = new[]
        {
            new
            {
                name = "cadence.standup",
                description = "Generate stand-up text with witness code",
                arguments = new[]
                {
                    new { name = "day", description = "Day YYYY-MM-DD (default: today)", required = false },
                },
            },
        };

        return JsonSerializer.SerializeToElement(new { prompts });
    }

    private JsonElement HandlePromptsGet(JsonRpc.Request req)
    {
        var name = req.Params.GetProperty("name").GetString()!;
        if (name != "cadence.standup")
            throw new McpException(McpErrors.MethodNotFound, $"Unknown prompt: {name}");

        var day = Cadence.Core.Time.LocalDate.Today();
        var events = _store.ReadLedger(day);
        var witness = _store.WitnessCheckpoint(day, Cadence.Core.Witness.Witness.StandUp,
            new Cadence.Core.Store.Actor { Id = "mcp-client", Type = "agent", Name = _clientName });

        var text = $"Stand-up for {day}\nEvents: {events.Count}\nWitness: {witness}";

        return JsonSerializer.SerializeToElement(new
        {
            description = "Stand-up text with witness code",
            messages = new[]
            {
                new
                {
                    role = "user",
                    content = new { type = "text", text },
                },
            },
        });
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _store.Dispose();
            _disposed = true;
        }
    }
}

/// <summary>
/// MCP protocol exception.
/// </summary>
public sealed class McpException : Exception
{
    public int Code { get; }
    public McpException(int code, string message) : base(message) => Code = code;
}
