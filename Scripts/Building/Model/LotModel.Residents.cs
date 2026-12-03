// Who lives in a lot's house: villagers the player creates for it (Villagers/ResidentsFeature.cs walks them). They are
// part of the lot like its furniture, so they are saved, undone and shared over the network with everything else built
// there. The look is the character's appearance as JSON (Characters/Appearance.ToJson), kept opaque here: the model is
// engine-free.
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Hearthwick.Building.Model
{
    public sealed class Resident
    {
        /// <summary>Unique within its lot (never reused there).</summary>
        public long Uid;
        public string Name = "Villager";
        /// <summary>The appearance (Appearance.ToJson); null: a look made up from the uid.</summary>
        public JsonObject Look;
    }

    public sealed partial class LotModel
    {
        public const int MaxResidents = 6;
        public readonly List<Resident> Residents = new();
        long nextResident = 1;

        public Resident ResidentById(long uid) => Residents.FirstOrDefault(r => r.Uid == uid);

        /// <summary>A new resident (null when the house is full).</summary>
        public Resident AddResident(string name, JsonObject look)
        {
            if (Residents.Count >= MaxResidents) return null;
            var r = new Resident { Uid = nextResident++, Name = string.IsNullOrWhiteSpace(name) ? "Villager" : name.Trim(), Look = look?.DeepClone() as JsonObject };
            Residents.Add(r);
            return r;
        }

        public bool RemoveResident(long uid) => Residents.RemoveAll(r => r.Uid == uid) > 0;

        public bool RenameResident(long uid, string name)
        {
            var r = ResidentById(uid);
            if (r == null || string.IsNullOrWhiteSpace(name) || r.Name == name.Trim()) return false;
            r.Name = name.Trim();
            return true;
        }

        public bool SetResidentLook(long uid, JsonObject look)
        {
            var r = ResidentById(uid);
            if (r == null) return false;
            r.Look = look?.DeepClone() as JsonObject;
            return true;
        }

        JsonArray ResidentsJson()
        {
            var arr = new JsonArray();
            foreach (var r in Residents)
                arr.Add(new JsonObject { ["uid"] = r.Uid, ["name"] = r.Name, ["look"] = r.Look?.DeepClone() });
            return arr;
        }

        void ResidentsFromJson(JsonObject o)
        {
            if (o["residents"] is JsonArray arr)
                foreach (var n in arr)
                {
                    if (n is not JsonObject ro) continue;
                    Residents.Add(new Resident { Uid = (long?)ro["uid"] ?? 0, Name = (string)ro["name"] ?? "Villager", Look = ro["look"]?.DeepClone() as JsonObject });
                }
            nextResident = System.Math.Max((long?)o["next_resident"] ?? 1, (Residents.Count > 0 ? Residents.Max(r => r.Uid) : 0) + 1);
            foreach (var r in Residents.Where(r => r.Uid == 0)) r.Uid = nextResident++;
        }
    }
}
