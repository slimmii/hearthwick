// The MCP protocol (Model Context Protocol, revision 2025-06-18, Streamable HTTP transport) without any I/O: one HTTP
// request in, one HTTP response out (docs/mcp.md).
//   * transport: POST <path> with one JSON-RPC 2.0 message -> application/json response (requests), 202 Accepted (client
//     notifications and responses); GET -> 405 (no server-initiated SSE stream is offered); DELETE ends the session;
//     the session id (Mcp-Session-Id) is issued by initialize; a request naming an unknown session gets 404;
//   * security: the Host header must name the loopback interface and an Origin header, when sent, a localhost origin
//     (DNS-rebinding protection; 403 otherwise); with a token configured every request needs "Authorization: Bearer
//     <token>" (401 otherwise); an unsupported MCP-Protocol-Version header is a 400;
//   * methods: initialize, notifications/initialized, ping, tools/list, tools/call, resources/list, resources/read; other
//     methods -32601, malformed messages -32700 / -32600, an unknown tool -32602; a tool's own failure is a normal result
//     with isError: true.
// The tools are called through the Invoke delegate (the Godot host runs them on the main thread); resources are read
// through ReadResource.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace Hearthwick.Mcp
{
    public sealed class McpHttpRequest
    {
        public string Method = "POST";
        public string Path = "/mcp";
        /// <summary>Header names lower-case.</summary>
        public Dictionary<string, string> Headers = new(StringComparer.OrdinalIgnoreCase);
        public string Body = "";
        public string Header(string name) => Headers.TryGetValue(name, out var v) ? v : null;
    }

    public sealed class McpHttpResponse
    {
        public int Status = 200;
        public string ContentType;
        public string Body = "";
        public Dictionary<string, string> Headers = new(StringComparer.OrdinalIgnoreCase);
    }

    public sealed class McpResourceInfo
    {
        public string Uri, Name, Description, MimeType = "application/json";
        public JsonObject ToJson() => new() { ["uri"] = Uri, ["name"] = Name, ["description"] = Description, ["mimeType"] = MimeType };
    }

    public sealed class McpServerCore
    {
        public const string LatestProtocol = "2025-06-18";
        public static readonly string[] SupportedProtocols = { "2025-11-25", "2025-06-18", "2025-03-26", "2024-11-05" };

        public string ServerName = "hearthwick";
        public string ServerTitle = "Hearthwick";
        public string ServerVersion = "1.0";
        public string Instructions;
        public string EndpointPath = "/mcp";
        /// <summary>Optional bearer token; null or empty = no authentication.</summary>
        public string Token;
        /// <summary>The port the server listens on (the Host header must name it); 0 = any port.</summary>
        public int Port;

        public readonly List<McpToolInfo> Tools = new();
        public readonly List<McpResourceInfo> Resources = new();
        /// <summary>Accept any Host / Origin (a server bound to the network rather than the loopback interface, as the agent
        /// gateway may be: docs/agents.md). Only with a Token: the token is then the lock.</summary>
        public bool AnyHost;

        /// <summary>Runs a tool (name, arguments) and returns its result; exceptions become isError results.</summary>
        public Func<string, JsonObject, Task<McpToolResult>> Invoke;
        /// <summary>Instead of Invoke, when set: runs a tool for one session (session id, name, arguments). The agent gateway
        /// sends each session's calls to that agent's own game.</summary>
        public Func<string, string, JsonObject, Task<McpToolResult>> InvokeIn;
        /// <summary>When set, the tools a session sees (tools/list, and what tools/call accepts) instead of Tools.</summary>
        public Func<string, Task<IReadOnlyList<McpToolInfo>>> ToolsFor;
        /// <summary>A session began (its id, the client's clientInfo) or ended (DELETE, or EndSession).</summary>
        public Action<string, JsonObject> SessionStarted;
        public Action<string> SessionEnded;
        /// <summary>Reads a resource by URI (text content); null: none.</summary>
        public Func<string, Task<string>> ReadResource;
        /// <summary>Log sink (one line per message).</summary>
        public Action<string> Log;

        readonly ConcurrentDictionary<string, DateTime> sessions = new();
        /// <summary>PORT-ONLY (File > MCP Server...): the open sessions.</summary>
        public int SessionCount => sessions.Count;
        /// <summary>PORT-ONLY: the server stops; every session ends (a client must initialize again after a restart).</summary>
        public void EndAllSessions()
        {
            foreach (var sid in sessions.Keys.ToList()) EndSession(sid);
        }

        /// <summary>Forgets a session (the client must initialize again) and says so (SessionEnded).</summary>
        public void EndSession(string sid)
        {
            if (sid != null && sessions.TryRemove(sid, out _)) SessionEnded?.Invoke(sid);
        }

        public McpToolInfo FindTool(string name) => Tools.FirstOrDefault(t => t.Name == name);

        // ---------------------------------------------------------------- HTTP

        public async Task<McpHttpResponse> HandleAsync(McpHttpRequest req)
        {
            // DNS rebinding: a page on another site that resolved its name to 127.0.0.1 sends its own Host and Origin.
            var reject = CheckSecurity(req);
            if (reject != null) return reject;
            string path = req.Path ?? "";
            int q = path.IndexOf('?');
            if (q >= 0) path = path[..q];
            if (path.TrimEnd('/') != EndpointPath.TrimEnd('/'))
                return Plain(404, "not found (the MCP endpoint is " + EndpointPath + ")");
            switch (req.Method?.ToUpperInvariant())
            {
                case "POST": return await PostAsync(req);
                case "GET":
                    {
                        var r = Plain(405, "this server does not offer an SSE stream; POST JSON-RPC messages to " + EndpointPath);
                        r.Headers["Allow"] = "POST, DELETE";
                        return r;
                    }
                case "DELETE":
                    {
                        EndSession(req.Header("mcp-session-id"));
                        return Plain(200, "session ended");
                    }
                case "OPTIONS":
                    {
                        var r = new McpHttpResponse { Status = 204 };
                        r.Headers["Allow"] = "POST, GET, DELETE, OPTIONS";
                        return r;
                    }
                default:
                    {
                        var r = Plain(405, "method not allowed");
                        r.Headers["Allow"] = "POST, DELETE";
                        return r;
                    }
            }
        }

        /// <summary>Host / Origin / token checks; null when the request may go on.</summary>
        public McpHttpResponse CheckSecurity(McpHttpRequest req)
        {
            bool open = AnyHost && !string.IsNullOrEmpty(Token);
            var host = req.Header("host");
            if (!open && host != null && !IsLoopbackHost(host, Port))
                return Plain(403, "forbidden: Host must be 127.0.0.1 / localhost (DNS rebinding protection)");
            var origin = req.Header("origin");
            if (!open && origin != null && !IsAllowedOrigin(origin))
                return Plain(403, "forbidden: Origin " + origin + " is not a localhost origin");
            if (!string.IsNullOrEmpty(Token))
            {
                var auth = req.Header("authorization") ?? "";
                if (!auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) || !FixedTimeEquals(auth[7..].Trim(), Token))
                {
                    var r = Plain(401, "unauthorized: send Authorization: Bearer <token> (--mcp-token / HW_MCP_TOKEN)");
                    r.Headers["WWW-Authenticate"] = "Bearer realm=\"hearthwick\"";
                    return r;
                }
            }
            return null;
        }

        static bool FixedTimeEquals(string a, string b)
        {
            var x = Encoding.UTF8.GetBytes(a);
            var y = Encoding.UTF8.GetBytes(b);
            return x.Length == y.Length && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(x, y);
        }

        /// <summary>A Host header value naming the loopback interface (127.0.0.1, localhost, [::1]) and, when given, the port.</summary>
        public static bool IsLoopbackHost(string host, int port)
        {
            host = host.Trim().ToLowerInvariant();
            string name = host, portPart = null;
            if (host.StartsWith('['))
            {
                int end = host.IndexOf(']');
                if (end < 0) return false;
                name = host[..(end + 1)];
                if (host.Length > end + 1)
                {
                    if (host[end + 1] != ':') return false;
                    portPart = host[(end + 2)..];
                }
            }
            else
            {
                int colon = host.LastIndexOf(':');
                if (colon >= 0) { name = host[..colon]; portPart = host[(colon + 1)..]; }
            }
            if (name != "127.0.0.1" && name != "localhost" && name != "[::1]") return false;
            if (portPart != null && port > 0 && portPart != port.ToString()) return false;
            return true;
        }

        /// <summary>An Origin of a page served from this machine (http(s)://localhost|127.0.0.1|[::1][:port]); "null" is refused.</summary>
        public static bool IsAllowedOrigin(string origin)
        {
            if (!Uri.TryCreate(origin.Trim(), UriKind.Absolute, out var u)) return false;
            if (u.Scheme != "http" && u.Scheme != "https") return false;
            string h = u.Host.ToLowerInvariant();
            return h == "localhost" || h == "127.0.0.1" || h == "[::1]" || h == "::1";
        }

        async Task<McpHttpResponse> PostAsync(McpHttpRequest req)
        {
            var pv = req.Header("mcp-protocol-version");
            if (pv != null && !SupportedProtocols.Contains(pv))
                return Json(400, Error(null, -32600, "unsupported MCP-Protocol-Version " + pv));
            var sid = req.Header("mcp-session-id");
            if (sid != null && !sessions.ContainsKey(sid))
                return Json(404, Error(null, -32001, "unknown or expired session; initialize again"));

            JsonNode msg;
            try { msg = JsonNode.Parse(string.IsNullOrWhiteSpace(req.Body) ? "null" : req.Body); }
            catch (JsonException e) { return Json(400, Error(null, -32700, "parse error: " + e.Message)); }
            if (msg is JsonArray)
                return Json(400, Error(null, -32600, "JSON-RPC batches are not supported (MCP 2025-06-18)"));
            if (msg is not JsonObject o || o["jsonrpc"]?.GetValue<string>() != "2.0")
                return Json(400, Error(null, -32600, "invalid request: expected a JSON-RPC 2.0 object"));

            JsonNode id = o["id"]?.DeepClone();
            string method = o["method"] is JsonValue mv && mv.TryGetValue(out string m) ? m : null;
            if (method == null)
            {
                // a response to a server request (none are sent) or garbage: accepted, nothing to answer
                return o.ContainsKey("result") || o.ContainsKey("error") ? new McpHttpResponse { Status = 202 } : Json(400, Error(id, -32600, "invalid request: no method"));
            }
            bool notification = !o.ContainsKey("id");
            var prm = o["params"] as JsonObject ?? new JsonObject();
            if (notification)
            {
                Log?.Invoke("notification " + method);
                return new McpHttpResponse { Status = 202 };
            }

            JsonObject response;
            var headers = new Dictionary<string, string>();
            try
            {
                switch (method)
                {
                    case "initialize":
                        {
                            string asked = prm["protocolVersion"] is JsonValue av && av.TryGetValue(out string a) ? a : null;
                            string version = asked != null && SupportedProtocols.Contains(asked) ? asked : LatestProtocol;
                            string newSession = Guid.NewGuid().ToString("N");
                            sessions[newSession] = DateTime.UtcNow;
                            headers["Mcp-Session-Id"] = newSession;
                            var client = prm["clientInfo"] as JsonObject;
                            SessionStarted?.Invoke(newSession, client);
                            Log?.Invoke($"initialize: client {client?["name"]} {client?["version"]}, protocol {asked} -> {version}, session {newSession}");
                            var result = new JsonObject
                            {
                                ["protocolVersion"] = version,
                                ["capabilities"] = new JsonObject
                                {
                                    ["tools"] = new JsonObject { ["listChanged"] = false },
                                    ["resources"] = new JsonObject { ["listChanged"] = false, ["subscribe"] = false },
                                    ["logging"] = new JsonObject(),
                                },
                                ["serverInfo"] = new JsonObject { ["name"] = ServerName, ["title"] = ServerTitle, ["version"] = ServerVersion },
                            };
                            if (!string.IsNullOrEmpty(Instructions)) result["instructions"] = Instructions;
                            response = Result(id, result);
                            break;
                        }
                    case "ping":
                        response = Result(id, new JsonObject());
                        break;
                    case "logging/setLevel":
                        response = Result(id, new JsonObject());
                        break;
                    case "tools/list":
                        {
                            var arr = new JsonArray();
                            foreach (var t in await ListTools(sid)) arr.Add(t.ToJson());
                            response = Result(id, new JsonObject { ["tools"] = arr });
                            break;
                        }
                    case "tools/call":
                        {
                            string name = prm["name"] is JsonValue nv && nv.TryGetValue(out string n) ? n : null;
                            if (name == null) { response = Error(id, -32602, "tools/call needs params.name"); break; }
                            if (!(await ListTools(sid)).Any(t => t.Name == name)) { response = Error(id, -32602, "unknown tool: " + name); break; }
                            JsonObject args;
                            if (prm["arguments"] == null) args = new JsonObject();
                            else if (prm["arguments"] is JsonObject ao) args = (JsonObject)ao.DeepClone();
                            else { response = Error(id, -32602, "params.arguments must be an object"); break; }
                            McpToolResult r;
                            try { r = InvokeIn != null ? await InvokeIn(sid, name, args) : Invoke != null ? await Invoke(name, args) : McpToolResult.Error("no tool host"); }
                            catch (McpToolException e) { r = McpToolResult.Error(e.Message); }
                            catch (Exception e) { r = McpToolResult.Error($"{name} failed: {e.GetType().Name}: {e.Message}"); }
                            response = Result(id, r.ToJson());
                            break;
                        }
                    case "resources/list":
                        {
                            var arr = new JsonArray();
                            foreach (var r in Resources) arr.Add(r.ToJson());
                            response = Result(id, new JsonObject { ["resources"] = arr });
                            break;
                        }
                    case "resources/templates/list":
                        response = Result(id, new JsonObject { ["resourceTemplates"] = new JsonArray() });
                        break;
                    case "resources/read":
                        {
                            string uri = prm["uri"] is JsonValue uv && uv.TryGetValue(out string u) ? u : null;
                            var info = Resources.FirstOrDefault(r => r.Uri == uri);
                            if (info == null || ReadResource == null) { response = Error(id, -32002, "resource not found: " + uri); break; }
                            string text = await ReadResource(uri);
                            response = Result(id, new JsonObject
                            {
                                ["contents"] = new JsonArray(new JsonObject { ["uri"] = uri, ["mimeType"] = info.MimeType, ["text"] = text }),
                            });
                            break;
                        }
                    case "prompts/list":
                        response = Result(id, new JsonObject { ["prompts"] = new JsonArray() });
                        break;
                    default:
                        response = Error(id, -32601, "method not found: " + method);
                        break;
                }
            }
            catch (Exception e)
            {
                response = Error(id, -32603, "internal error: " + e.Message);
            }
            var resp = Json(200, response);
            foreach (var kv in headers) resp.Headers[kv.Key] = kv.Value;
            return resp;
        }

        async Task<IReadOnlyList<McpToolInfo>> ListTools(string sid) => ToolsFor != null ? await ToolsFor(sid) : Tools;

        // ---------------------------------------------------------------- JSON-RPC helpers

        public static JsonObject Result(JsonNode id, JsonNode result) => new() { ["jsonrpc"] = "2.0", ["id"] = id?.DeepClone(), ["result"] = result };

        public static JsonObject Error(JsonNode id, int code, string message) => new()
        {
            ["jsonrpc"] = "2.0", ["id"] = id?.DeepClone(), ["error"] = new JsonObject { ["code"] = code, ["message"] = message },
        };

        static McpHttpResponse Json(int status, JsonObject body) => new() { Status = status, ContentType = "application/json", Body = body.ToJsonString(McpJson.Compact) };

        static McpHttpResponse Plain(int status, string text) => new() { Status = status, ContentType = "text/plain; charset=utf-8", Body = text };
    }
}
