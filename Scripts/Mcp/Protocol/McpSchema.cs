// A small builder for the JSON schemas of the tools' arguments (JSON Schema draft 2020-12 subset: type, description,
// enum, minimum / maximum, items, properties, required, default). Engine-free.
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Hearthwick.Mcp
{
    public static class McpSchema
    {
        /// <summary>An object schema; properties as (name, schema) pairs, required names marked with a trailing '!'.</summary>
        public static JsonObject Object(params (string Name, JsonObject Schema)[] props)
        {
            var p = new JsonObject();
            var req = new JsonArray();
            foreach (var (rawName, schema) in props)
            {
                bool required = rawName.EndsWith('!');
                string name = required ? rawName[..^1] : rawName;
                p[name] = schema;
                if (required) req.Add((JsonNode)name);
            }
            var o = new JsonObject { ["type"] = "object", ["properties"] = p };
            if (req.Count > 0) o["required"] = req;
            return o;
        }

        public static JsonObject Str(string description, params string[] enumValues)
        {
            var o = new JsonObject { ["type"] = "string", ["description"] = description };
            if (enumValues.Length > 0) o["enum"] = new JsonArray(enumValues.Select(v => (JsonNode)JsonValue.Create(v)).ToArray());
            return o;
        }

        public static JsonObject Num(string description, double? min = null, double? max = null)
        {
            var o = new JsonObject { ["type"] = "number", ["description"] = description };
            if (min.HasValue) o["minimum"] = min.Value;
            if (max.HasValue) o["maximum"] = max.Value;
            return o;
        }

        public static JsonObject Int(string description, int? min = null, int? max = null)
        {
            var o = new JsonObject { ["type"] = "integer", ["description"] = description };
            if (min.HasValue) o["minimum"] = min.Value;
            if (max.HasValue) o["maximum"] = max.Value;
            return o;
        }

        public static JsonObject Bool(string description) => new() { ["type"] = "boolean", ["description"] = description };

        public static JsonObject Arr(string description, JsonObject items) => new() { ["type"] = "array", ["description"] = description, ["items"] = items };

        /// <summary>A map point [x, y] (tile units).</summary>
        public static JsonObject Point(string description) => new()
        {
            ["type"] = "array", ["description"] = description, ["minItems"] = 2, ["maxItems"] = 2,
            ["items"] = new JsonObject { ["type"] = "number" },
        };

        public static JsonObject Any(string description) => new() { ["description"] = description };

        public static JsonObject Obj(string description, params (string Name, JsonObject Schema)[] props)
        {
            var o = Object(props);
            o["description"] = description;
            return o;
        }

        public static JsonObject WithDefault(this JsonObject schema, JsonNode value)
        {
            schema["default"] = value;
            return schema;
        }
    }
}
