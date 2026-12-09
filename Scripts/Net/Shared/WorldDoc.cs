// The world as the server keeps it, in the save file's format (GameWorld.SaveState): what the server owns itself (the
// lots, the plots, the clock) and the rest of the world as an opaque document (the creatures, the train...), refreshed by
// the host. Engine-free.
using System.Linq;
using System.Text.Json.Nodes;

namespace Hearthwick.Net
{
    public static class WorldDoc
    {
        /// <summary>A save file as a world to share: without the player who made it (their look, where they stand, the
        /// horse, boat or train seat they are on). The same for the host's live world and for a save file a dedicated server
        /// loads.</summary>
        public static JsonObject ForServer(JsonObject save)
        {
            // (through text: numbers the game wrote as floats read back as any number type, as in a loaded save)
            var doc = JsonNode.Parse(NetJson.Text(save)) as JsonObject ?? new JsonObject();
            doc.Remove("player");
            doc.Remove("saved_at");
            if (doc["features"] is JsonObject f)
            {
                if (f["horses"] is JsonObject h) h["riding"] = null;
                if (f["boats"] is JsonObject bo) bo["riding"] = null;
                if (f["railway"] is JsonObject r) r["riding"] = null;
            }
            return doc;
        }

        public static JsonObject Features(JsonObject doc)
        {
            if (doc["features"] is not JsonObject f) doc["features"] = f = new JsonObject();
            return f;
        }

        public static int Seed(JsonObject doc) => (int?)doc["world_seed"] ?? 0;
    }
}
