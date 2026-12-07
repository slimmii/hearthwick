// A small MCP client (Streamable HTTP, JSON responses), engine-free: the agent gateway talks to each agent's game with it.
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Hearthwick.Mcp;

namespace Hearthwick.Agents
{
    public sealed class McpClient
    {
        static readonly HttpClient http = new() { Timeout = Timeout.InfiniteTimeSpan };
        readonly string url, token;
        string sid;
        int n;

        public McpClient(string url, string token) { this.url = url; this.token = token; }

        public async Task Initialize(CancellationToken ct = default)
        {
            sid = null;
            await Request("initialize", new JsonObject
            {
                ["protocolVersion"] = McpServerCore.LatestProtocol, ["capabilities"] = new JsonObject(),
                ["clientInfo"] = new JsonObject { ["name"] = "hearthwick-gateway", ["version"] = "1" },
            }, ct);
            await Post(new JsonObject { ["jsonrpc"] = "2.0", ["method"] = "notifications/initialized" }, ct);
        }

        /// <summary>A JSON-RPC request: its result, or McpToolException with the error.</summary>
        public async Task<JsonObject> Request(string method, JsonObject prm, CancellationToken ct = default)
        {
            var r = await Post(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = Interlocked.Increment(ref n), ["method"] = method, ["params"] = prm ?? new JsonObject() }, ct);
            if (r?["error"] is JsonObject e) throw new McpToolException($"{method}: {e["message"]}");
            return r?["result"] as JsonObject ?? throw new McpToolException($"{method}: no result");
        }

        async Task<JsonObject> Post(JsonObject msg, CancellationToken ct)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(msg.ToJsonString(), Encoding.UTF8, "application/json") };
            req.Headers.TryAddWithoutValidation("Accept", "application/json, text/event-stream");
            if (sid != null) { req.Headers.TryAddWithoutValidation("Mcp-Session-Id", sid); req.Headers.TryAddWithoutValidation("MCP-Protocol-Version", McpServerCore.LatestProtocol); }
            if (!string.IsNullOrEmpty(token)) req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token);
            using var resp = await http.SendAsync(req, ct);
            if (resp.Headers.TryGetValues("Mcp-Session-Id", out var ids)) foreach (var id in ids) sid = id;
            string body = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode && (int)resp.StatusCode != 202) throw new McpToolException($"HTTP {(int)resp.StatusCode}: {body}");
            return string.IsNullOrWhiteSpace(body) ? null : JsonNode.Parse(body) as JsonObject;
        }

        /// <summary>Ends the session (DELETE), as a client that is done does.</summary>
        public async Task Close(CancellationToken ct = default)
        {
            if (sid == null) return;
            using var req = new HttpRequestMessage(HttpMethod.Delete, url);
            req.Headers.TryAddWithoutValidation("Mcp-Session-Id", sid);
            if (!string.IsNullOrEmpty(token)) req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token);
            try { using var resp = await http.SendAsync(req, ct); } catch (HttpRequestException) { }
            sid = null;
        }

        public async Task<List<McpToolInfo>> ListTools(CancellationToken ct = default)
        {
            var r = await Request("tools/list", new JsonObject(), ct);
            var l = new List<McpToolInfo>();
            if (r["tools"] is JsonArray arr) foreach (var t in arr) if (t is JsonObject o) l.Add(McpToolInfo.FromJson(o));
            return l;
        }

        public async Task<McpToolResult> Call(string name, JsonObject args, CancellationToken ct = default)
        {
            var r = await Request("tools/call", new JsonObject { ["name"] = name, ["arguments"] = args ?? new JsonObject() }, ct);
            return McpToolResult.FromJson(r);
        }
    }
}
