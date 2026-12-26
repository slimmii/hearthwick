// Fires one can cook at (Cooking/): whoever puts one in the world registers it here and takes it away again, as with the seats
// (Seats.cs). A lot's fireplaces, stoves, ovens, forges, campfires and cauldrons (Building/LotNode.cs), the camp in the woods
// (WorldDecor.cs), the braziers and the smith's fire in Emberhold (Dwarves/HallsFeature.cs) and the campfires players light, for
// as long as they burn (Campfire/CampfireFeature.cs).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Building;
using Hearthwick.Building.Model;

namespace Hearthwick.World
{
    public sealed class Hearth
    {
        public object Owner;
        /// <summary>What it is (a prop's id: "campfire", "stove"...).</summary>
        public string Kind = "campfire";
        /// <summary>Where the fire is (world), and the floor one stands on by it.</summary>
        public Vector3 At;
        public float Floor;
        /// <summary>The way it is open to (null: all round): nobody cooks through the wall behind it.</summary>
        public Vector3? Front;
        /// <summary>How near one stands (metres, on the floor).</summary>
        public float Reach = 1.9f;
        /// <summary>Does it burn now? (Null: always.)</summary>
        public Func<bool> Burns;

        public bool Lit => Burns == null || Burns();

        /// <summary>How far somebody standing here is from it, or a negative number: out of reach.</summary>
        public float From(Vector3 feet)
        {
            float dx = feet.X - At.X, dz = feet.Z - At.Z, d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d > Reach || Mathf.Abs(feet.Y - Floor) > 1f) return -1f;
            if (Front is Vector3 f && dx * f.X + dz * f.Z < 0.1f) return -1f;
            return d;
        }
    }

    public static class Hearths
    {
        const float Cell = 8f;
        static readonly Dictionary<(int, int), List<Hearth>> grid = new();

        static (int, int) CellOf(float x, float z) => ((int)Mathf.Floor(x / Cell), (int)Mathf.Floor(z / Cell));

        public static void Add(Hearth h)
        {
            var c = CellOf(h.At.X, h.At.Z);
            if (!grid.TryGetValue(c, out var l)) grid[c] = l = new List<Hearth>();
            l.Add(h);
        }

        public static void RemoveOf(object owner)
        {
            foreach (var l in grid.Values) l.RemoveAll(h => ReferenceEquals(h.Owner, owner));
        }

        /// <summary>The props with a fire in them: how near one stands, and whether they are open all round.</summary>
        static readonly Dictionary<string, (float Reach, bool Round)> props = new()
        {
            ["fireplace"] = (2.1f, false), ["stove"] = (1.9f, false), ["bread_oven"] = (1.9f, false), ["forge"] = (1.9f, false), ["campfire"] = (2.2f, true), ["cauldron"] = (1.9f, true),
            ["dwarf_hearth"] = (2.2f, false), ["dwarf_stove"] = (1.9f, false), ["dwarf_forge"] = (2.0f, false),
        };
        public static bool IsHearth(string prop) => prop != null && props.ContainsKey(prop);

        /// <summary>A prop with a fire in it, standing at xf (its frame, on the floor). False: there is none in it.</summary>
        public static bool AddProp(object owner, string prop, Transform3D xf, Func<bool> burns = null)
        {
            if (prop == null || !props.TryGetValue(prop, out var p)) return false;
            var fire = PropMeshes.Light(prop)?.Offset ?? new Vector3(0f, 0.5f, 0f);
            var front = (xf.Basis * Vector3.Forward).Normalized();
            Add(new Hearth { Owner = owner, Kind = prop, At = xf * fire, Floor = xf.Origin.Y, Front = p.Round ? null : front, Reach = p.Reach, Burns = burns });
            return true;
        }

        /// <summary>The nearest burning one in reach of somebody standing (or sitting) here, or null.</summary>
        public static Hearth Near(Vector3 feet)
        {
            Hearth best = null; float bd = float.MaxValue;
            var (cx, cz) = CellOf(feet.X, feet.Z);
            for (int i = -1; i <= 1; i++)
                for (int k = -1; k <= 1; k++)
                {
                    if (!grid.TryGetValue((cx + i, cz + k), out var l)) continue;
                    foreach (var h in l)
                    {
                        float d = h.From(feet);
                        if (d >= 0f && d < bd && h.Lit) { bd = d; best = h; }
                    }
                }
            return best;
        }

        /// <summary>The burning ones within so many metres (for the tools), nearest first.</summary>
        public static List<Hearth> Within(Vector3 p, float r)
        {
            var l = new List<Hearth>();
            foreach (var c in grid.Values) foreach (var h in c) if (h.At.DistanceTo(p) < r && h.Lit) l.Add(h);
            l.Sort((a, b) => a.At.DistanceTo(p).CompareTo(b.At.DistanceTo(p)));
            return l;
        }
    }
}
