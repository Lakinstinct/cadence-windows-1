using System.Text.Json;

namespace Cadence.MCP;

/// <summary>
/// JSON-RPC 2.0 message types for MCP over stdio.
/// Matches macOS Cadence MCP protocol negotiation.
/// </summary>
public static class JsonRpc
{
    public sealed class Request
    {
        public string JsonRpc { get; set; } = "2.0";
        public string Id { get; set; } = string.Empty;
        public string Method { get; set; } = string.Empty;
        public JsonElement Params { get; set; }
    }

    public sealed class Response
    {
        public string JsonRpc { get; set; } = "2.0";
        public string Id { get; set; } = string.Empty;
        public JsonElement? Result { get; set; }
        public RpcError? Error { get; set; }
    }

    public sealed class RpcError
    {
        public int Code { get; set; }
        public string Message { get; set; } = string.Empty;
        public object? Data { get; set; }
    }

    public const int ParseError = McpErrors.ParseError;
    public const int MethodNotFound = McpErrors.MethodNotFound;
    public const int InternalError = McpErrors.InternalError;

    public static string SerializeResponse(Response resp) =>
        JsonSerializer.Serialize(resp, new JsonSerializerOptions { WriteIndented = false });

    public static Request? ParseRequest(string line) =>
        JsonSerializer.Deserialize<Request>(line, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
}

/// <summary>
/// MCP protocol error codes.
/// </summary>
public static class McpErrors
{
    public const int ParseError = -32700;
    public const int InvalidRequest = -32600;
    public const int MethodNotFound = -32601;
    public const int InvalidParams = -32602;
    public const int InternalError = -32603;
}
