// The MCP server's engine-free types (docs/mcp.md): a tool's description (name, JSON schema of its arguments), its
// result (MCP content blocks: text, image; isError), the argument reader the tools use, and the exception a tool throws to
// report a failure as a tool result with isError (never as a crash). No Godot here: the protocol test
// (godot/Tests/McpProtocolTest) compiles this folder on its own.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Hearthwick.Mcp
{
    /// <summary>A tool failure the client should see (tools/call result with isError: true and this message).</summary>
    public sealed class McpToolException : Exception
    {
        public McpToolException(string message) : base(message) { }
    }

    /// <summary>One tool as tools/list describes it.</summary>
    public sealed class McpToolInfo
    {
        public string Name;
        public string Title;
        public string Description;
        public JsonObject InputSchema;
        /// <summary>MCP tool annotations: readOnlyHint, destructiveHint, idempotentHint, openWorldHint.</summary>
        public bool ReadOnly;
        public bool Destructive;

        /// <summary>A tool as another MCP server's tools/list describes it.</summary>
        public static McpToolInfo FromJson(JsonObject o) => new()
        {
            Name = o["name"]?.GetValue<string>(),
            Title = o["title"] is JsonValue t && t.TryGetValue(out string ts) ? ts : null,
            Description = o["description"] is JsonValue d && d.TryGetValue(out string ds) ? ds : "",
            InputSchema = o["inputSchema"]?.DeepClone() as JsonObject,
            ReadOnly = o["annotations"]?["readOnlyHint"] is JsonValue ro && ro.TryGetValue(out bool rb) && rb,
            Destructive = o["annotations"]?["destructiveHint"] is JsonValue de && de.TryGetValue(out bool db) && db,
        };

        public JsonObject ToJson()
        {
            var o = new JsonObject
            {
                ["name"] = Name,
                ["description"] = Description ?? "",
                ["inputSchema"] = (InputSchema ?? McpSchema.Object()).DeepClone(),
            };
            if (Title != null) o["title"] = Title;
            var ann = new JsonObject { ["readOnlyHint"] = ReadOnly, ["destructiveHint"] = Destructive, ["openWorldHint"] = false };
            if (Title != null) ann["title"] = Title;
            o["annotations"] = ann;
            return o;
        }
    }

    /// <summary>A tools/call result: content blocks, isError, and optionally structured content.</summary>
    public sealed class McpToolResult
    {
        public readonly List<JsonObject> Content = new();
        public bool IsError;
        public JsonNode Structured;

        public static McpToolResult Text(string text) => new McpToolResult().AddText(text);

        /// <summary>A JSON value as the result: pretty-printed text plus the same value as structuredContent (objects only).</summary>
        public static McpToolResult Json(JsonNode value)
        {
            var r = new McpToolResult();
            r.AddText(value?.ToJsonString(McpJson.Pretty) ?? "null");
            if (value is JsonObject) r.Structured = value.DeepClone();
            return r;
        }

        /// <summary>A JSON value on one line (fewer tokens for an agent that reads it often), plus structuredContent.</summary>
        public static McpToolResult Compact(JsonNode value)
        {
            var r = new McpToolResult();
            r.AddText(value?.ToJsonString(McpJson.Compact) ?? "null");
            if (value is JsonObject) r.Structured = value.DeepClone();
            return r;
        }

        public static McpToolResult Error(string message)
        {
            var r = new McpToolResult { IsError = true };
            r.AddText(message);
            return r;
        }

        public McpToolResult AddText(string text)
        {
            Content.Add(new JsonObject { ["type"] = "text", ["text"] = text ?? "" });
            return this;
        }

        /// <summary>Adds something for the reader both as text and into the structured content under key: a client that
        /// has structuredContent may show only that (Claude Code does), and would miss a text added after it.</summary>
        public McpToolResult AddNote(string key, JsonNode value, string text)
        {
            AddText(text);
            if (Structured is JsonObject so) so[key] = value;
            return this;
        }

        public McpToolResult AddImage(byte[] data, string mimeType)
        {
            Content.Add(new JsonObject { ["type"] = "image", ["data"] = Convert.ToBase64String(data), ["mimeType"] = mimeType });
            return this;
        }

        /// <summary>A result as another MCP server returned it (the agent gateway passes its agents' results on).</summary>
        public static McpToolResult FromJson(JsonObject o)
        {
            var r = new McpToolResult { IsError = o?["isError"] is JsonValue e && e.TryGetValue(out bool b) && b };
            if (o?["content"] is JsonArray arr)
                foreach (var c in arr) if (c is JsonObject co) r.Content.Add((JsonObject)co.DeepClone());
            if (o?["structuredContent"] is JsonNode sc) r.Structured = sc.DeepClone();
            return r;
        }

        public JsonObject ToJson()
        {
            var arr = new JsonArray();
            foreach (var c in Content) arr.Add(c.DeepClone());
            var o = new JsonObject { ["content"] = arr, ["isError"] = IsError };
            if (Structured != null) o["structuredContent"] = Structured.DeepClone();
            return o;
        }
    }

    public static class McpJson
    {
        // non-ASCII text as is (names, labels): the HTTP body is UTF-8
        public static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        public static readonly JsonSerializerOptions Compact = new() { WriteIndented = false, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        /// <summary>A short one-line rendering of arguments for the log.</summary>
        public static string Short(JsonNode n, int max = 300)
        {
            var s = n?.ToJsonString(Compact) ?? "{}";
            return s.Length <= max ? s : s[..max] + "...";
        }
    }

    /// <summary>The arguments of a tools/call, with typed getters that throw McpToolException on bad input.</summary>
    public sealed class McpArgs
    {
        public readonly JsonObject Raw;
        public McpArgs(JsonObject raw) { Raw = raw ?? new JsonObject(); }

        public bool Has(string name) => Raw.TryGetPropertyValue(name, out var v) && v != null;
        public JsonNode Node(string name) => Raw.TryGetPropertyValue(name, out var v) ? v : null;

        public string Str(string name, string def = null)
        {
            var n = Node(name);
            if (n == null) return def;
            if (n is JsonValue v)
            {
                if (v.TryGetValue(out string s)) return s;
                return v.ToJsonString().Trim('"');
            }
            throw new McpToolException($"argument '{name}' must be a string");
        }

        public string ReqStr(string name)
        {
            var s = Str(name);
            if (string.IsNullOrEmpty(s)) throw new McpToolException($"missing required argument '{name}'");
            return s;
        }

        public double Num(string name, double def)
        {
            var n = Node(name);
            if (n == null) return def;
            if (n is JsonValue v)
            {
                if (v.TryGetValue(out double d)) return d;
                if (v.TryGetValue(out float f)) return f;   // (put there by another tool)
                if (v.TryGetValue(out string s) && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
            }
            throw new McpToolException($"argument '{name}' must be a number");
        }

        public double? OptNum(string name) => Has(name) ? Num(name, 0) : null;

        public double ReqNum(string name)
        {
            if (!Has(name)) throw new McpToolException($"missing required argument '{name}'");
            return Num(name, 0);
        }

        public int Int(string name, int def) => (int)Math.Round(Num(name, def));
        public int? OptInt(string name) => Has(name) ? Int(name, 0) : null;
        public int ReqInt(string name) => (int)Math.Round(ReqNum(name));

        public bool Bool(string name, bool def)
        {
            var n = Node(name);
            if (n == null) return def;
            if (n is JsonValue v)
            {
                if (v.TryGetValue(out bool b)) return b;
                if (v.TryGetValue(out string s) && bool.TryParse(s, out b)) return b;
                if (v.TryGetValue(out double d)) return d != 0;
            }
            throw new McpToolException($"argument '{name}' must be a boolean");
        }

        public bool? OptBool(string name) => Has(name) ? Bool(name, false) : null;

        public JsonArray Arr(string name)
        {
            var n = Node(name);
            if (n == null) return null;
            if (n is JsonArray a) return a;
            throw new McpToolException($"argument '{name}' must be an array");
        }

        public JsonObject Obj(string name)
        {
            var n = Node(name);
            if (n == null) return null;
            if (n is JsonObject o) return o;
            throw new McpToolException($"argument '{name}' must be an object");
        }

        public List<string> StrList(string name)
        {
            var a = Arr(name);
            if (a == null) return null;
            return a.Select(x => x is JsonValue v && v.TryGetValue(out string s) ? s : x?.ToJsonString()).ToList();
        }

        /// <summary>A point given as [x, y] or {"x":..,"y":..}.</summary>
        public static (double X, double Y) Point(JsonNode n, string what)
        {
            if (n is JsonArray a && a.Count >= 2) return (ToNum(a[0], what), ToNum(a[1], what));
            if (n is JsonObject o && o["x"] != null && o["y"] != null) return (ToNum(o["x"], what), ToNum(o["y"], what));
            throw new McpToolException($"{what} must be [x, y] or {{\"x\": .., \"y\": ..}}");
        }

        public (double X, double Y)? OptPoint(string name) => Has(name) ? Point(Node(name), name) : null;

        public List<(double X, double Y)> Points(string name)
        {
            var a = Arr(name);
            if (a == null) return null;
            return a.Select((p, i) => Point(p, $"{name}[{i}]")).ToList();
        }

        public static double ToNum(JsonNode n, string what)
        {
            if (n is JsonValue v && v.TryGetValue(out double d)) return d;
            throw new McpToolException($"{what}: expected a number");
        }

        /// <summary>An enum value by name (case-insensitive) or number.</summary>
        public T Enum<T>(string name, T def) where T : struct, System.Enum
        {
            var s = Str(name);
            if (s == null) return def;
            if (System.Enum.TryParse<T>(s.Replace(" ", ""), true, out var r)) return r;
            throw new McpToolException($"argument '{name}': unknown value '{s}' (one of {string.Join(", ", System.Enum.GetNames(typeof(T)))})");
        }
    }
}
