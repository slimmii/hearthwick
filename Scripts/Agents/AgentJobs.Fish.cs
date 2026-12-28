// The job fish: a fish on the line, one after the other, till there are so many. It looks for one in sight (Fishing/FishingFeature.cs: the same
// fish that fish_list lists), stands on the bank by it or stays where it is if the water is in reach there (a jetty, a boat), casts, waits for the
// bite as anybody does, and keeps what was asked for. With boat it takes the nearest rowboat, rows up to them (a way over water deep enough, GridRoute), turns the
// stern to them, where the rower looks, and in the end brings the boat back to its mooring.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents.Model;
using Hearthwick.Bags;
using Hearthwick.Boats;
using Hearthwick.Boats.Model;
using Hearthwick.Core;
using Hearthwick.Fishing;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Agents
{
    public sealed partial class AgentJobs
    {
        /// <summary>A fish comes to a float this near it (a little less than it really does).</summary>
        const float Lure = 6.3f;
        /// <summary>How long a line is out before one tries elsewhere, if no fish comes.</summary>
        const float Patience = 14f;

        void RegisterFish(McpRegistry r)
        {
            r.Add("fish", "A job: fishes till it has count fish. It finds the fish near you (fish_list), walks to the bank by them (or fishes where you stand, on a jetty or in a boat), casts, waits for the bite, pulls and keeps them for the bag. " +
                "boat: takes the nearest rowboat, rows out to the fish and brings it back afterwards (many lakes and the sea have few fish near the bank). Which fish there are changes with the water and the hour; kept ones are gone till the next part of the day. " +
                "It keeps going while you talk, look or wait; with no arguments it waits for the job again, stop ends it.", S.Object(
                    ("count", S.Int("How many (default 5).", 1, 60)),
                    ("species", S.Arr("Only these (ids from fish_list); others are let go again.", S.Str("id"))),
                    ("keep", S.Bool("Into the bag, to sell or cook (default), or false: let them all go again.")),
                    ("x", S.Num("Fish near this place (with z); left out: near you.")), ("z", S.Num("... its z.")),
                    ("boat", S.Bool("From a rowboat (default false).")), WaitArg), (c, a) => Tool(c, a, "fish", () =>
                {
                    var ff = W.Feature<FishingFeature>() ?? throw new McpToolException("there is no fishing in this world");
                    var only = a.Node("species") is JsonValue one && one.TryGetValue(out string text) ? text.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList() : a.StrList("species");
                    only = only?.Select(s => s.Trim().ToLowerInvariant()).Select(s => FishKinds.All.All.FirstOrDefault(k => k.Id == s || k.Name.Equals(s, StringComparison.OrdinalIgnoreCase))?.Id
                                                                                    ?? throw new McpToolException($"no fish called '{s}': {string.Join(", ", FishKinds.All.Ids)}")).ToList();
                    bool keep = a.Bool("keep", true), boat = a.Bool("boat", false);
                    if (keep && Bag == null) throw new McpToolException("you have no bag to keep them in");
                    if (a.Has("x") != a.Has("z")) throw new McpToolException("pass both x and z");
                    Vector3? at = a.Has("x") ? W.Terrain.OnGround((float)a.Num("x", 0), (float)a.Num("z", 0)) : null;
                    int count = a.Int("count", 5);
                    return j => new Angling(this, j, ff, count, only?.ToHashSet(), keep, boat, at).Go();
                }), mutates: true, timeout: 280);
        }

        /// <summary>One job of fishing.</summary>
        sealed class Angling
        {
            readonly AgentJobs jobs;
            readonly Job j;
            readonly FishingFeature ff;
            readonly BoatsFeature boats;
            readonly int count;
            readonly HashSet<string> only;
            readonly bool keep, byBoat;
            readonly Vector3? place;
            /// <summary>Fish that could not be got at: till when they are left alone.</summary>
            readonly Dictionary<int, double> leave = new();
            GameWorld W => jobs.W;
            Player.PlayerCharacter P => jobs.P;
            Boat Mine => P.Riding as Boat;
            Vector3 Me => jobs.f.Me;
            static double Now => Godot.Time.GetTicksMsec() / 1000.0;
            static Vector3 V(Vector2 p, float y) => new(p.X, y, p.Y);

            public Angling(AgentJobs jobs, Job j, FishingFeature ff, int count, HashSet<string> only, bool keep, bool byBoat, Vector3? place)
            { this.jobs = jobs; this.j = j; this.ff = ff; this.count = count; this.only = only; this.keep = keep; this.byBoat = byBoat; this.place = place; boats = jobs.W.Feature<BoatsFeature>(); }

            bool Room(FishSpecies s) => !keep || jobs.Bag.Room(BagItems.FishId(s.Id)) > 0;
            bool Wanted(FishSpecies s) => (only == null || only.Contains(s.Id)) && Room(s);

            public async Task<string> Go()
            {
                Boat took = null;
                if (Mine == null) await jobs.OnFoot(j);
                ff.WindIn();
                if (place is Vector3 at && Mine == null && Flat(at - Me) > 12f)
                {
                    j.Doing = "on the way to the water";
                    if (await jobs.Walk(j, () => at, 8f, "the water", null, true) is string no) throw new McpToolException("could not walk to the water: " + no);
                }
                if (byBoat && Mine == null) took = await GetBoat();
                string why;
                try { why = await Fish(); }
                finally { if (!j.Cancel.IsCancellationRequested) ff.WindIn(); }
                if (took != null && Mine == took) await Home(took);
                if (j.All == 0) throw new McpToolException(why ?? "nothing caught");
                return why;
            }

            /// <summary>Till there are enough. Null, or why not.</summary>
            async Task<string> Fish()
            {
                var start = Me;
                double idle = 0;
                int looked = 0, dull = 0;
                while (j.All < count)
                {
                    // (the fish round a place one just got to come up a few a frame)
                    if (looked++ == 0) await j.C.Seconds(1.0);
                    var seen = ff.InSight();
                    var about = seen.Where(s => Wanted(s.Species) && Flat(V(s.At, 0f) - start) < 90f).ToList();
                    var ready = about.Where(s => !s.Shy && (!leave.TryGetValue(s.Code, out double till) || till < Now)).ToList();
                    if (ready.Count == 0)
                    {
                        string none = Why(seen, about);
                        // (those let go or missed come back after a while)
                        if (!about.Any(s => s.Shy) || idle > 60) return none;
                        j.Doing = "waiting for the fish to come back";
                        idle += 1; await j.C.Seconds(1.0);
                        continue;
                    }
                    idle = 0;
                    j.Doing = "looking for a place to cast";
                    var goal = Mine != null ? await PlaceBoat(ready) : await PlaceSelf(ready);
                    if (goal == null) { if (++dull > 60) return "the fish here cannot be got at"; continue; }
                    if (ff.CastOut() is string no) { j.Note(no); foreach (int c in goal) leave[c] = Now + 40; if (++dull > 12) return "no good place to cast from: " + no; continue; }
                    j.Doing = "the line is out";
                    if (await Wait()) { dull = 0; continue; }
                    // (nothing came: those near the float are not for having now)
                    foreach (int c in goal) leave[c] = Now + 40;
                    if (++dull > 10) return "nothing bites here now";
                }
                return null;
            }

            string Why(List<FishingFeature.Seen> seen, List<FishingFeature.Seen> about)
            {
                if (about.Count > 0) return Mine != null ? "the fish left here cannot be reached" : "the fish left here are too far from the bank to cast to (boat=true rows out to them, or try elsewhere)";
                var full = seen.Select(s => s.Species).Distinct().Where(s => (only == null || only.Contains(s.Id)) && !Room(s)).Select(s => s.Id).ToList();
                if (full.Count > 0) return $"your bag is full of {string.Join(" and ", full)}, and there is nothing else you want here";
                string of = only != null ? "of those " : "";
                return $"no {(j.All > 0 ? "more " : "")}fish {of}in sight here{(seen.Count > 0 && only != null ? $" (there are {string.Join(", ", seen.Select(s => s.Species.Id).Distinct())})" : "")}: try other water, or another part of the day";
            }

            /// <summary>The line is out: till a fish is in the bag or back in the water (true), or none came (false).</summary>
            async Task<bool> Wait()
            {
                int catches = ff.Catches, kept = ff.Kept;
                double since = Now;
                FishSpecies on = null;
                while (ff.Phase != FishPhase.None)
                {
                    if (ff.Holding is { } h)
                    {
                        on = h.Species;
                        ff.KeepIt(keep && Wanted(on));
                        j.Doing = $"a {on.Id} on the line";
                    }
                    else if (ff.Tempted) since = Now;
                    else if (Now - since > Patience) { ff.WindIn(); break; }
                    await j.C.Frames(1);
                }
                if (ff.Catches <= catches || on == null) return false;
                if (keep ? ff.Kept > kept : only == null || only.Contains(on.Id)) j.Add(on.Id);
                else j.More["let_go"] = (j.More["let_go"]?.GetValue<int>() ?? 0) + 1;
                return true;
            }

            /// <summary>The fish near enough to a float.</summary>
            static List<FishingFeature.Seen> By(Vector3 at, List<FishingFeature.Seen> fish) => fish.Where(s => Flat(V(s.At, at.Y) - at) < Lure).ToList();

            /// <summary>Stands (or stays) where a cast comes near a fish, facing the water. The fish it is for; null: none to be got at from here.</summary>
            async Task<List<int>> PlaceSelf(List<FishingFeature.Seen> fish)
            {
                // from here?
                (float Score, float Yaw, List<int> For) best = (0f, 0f, null);
                void Try(Vector3 o)
                {
                    for (int i = 0; i < 24; i++)
                    {
                        float yaw = Mathf.Tau * i / 24f;
                        if (ff.SpotFrom(o, new Vector3(-Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw))) is not Vector3 at) continue;
                        var near = By(at, fish);
                        if (near.Count == 0) continue;
                        float score = near.Sum(s => 1f / (1f + Flat(V(s.At, at.Y) - at)));
                        if (score > best.Score) best = (score, yaw, near.Select(s => s.Code).ToList());
                    }
                }
                if (!P.Swimming) Try(P.GlobalPosition);
                if (best.For == null)
                {
                    // the nearest dry ground from which one reaches one of the nearest few
                    var hf = W.HF;
                    Vector3? stand = null; float bd = float.MaxValue; int whose = 0;
                    foreach (var s in fish.OrderBy(s => Flat(V(s.At, 0f) - Me)).Take(10))
                    {
                        float level = FishSchool.Surface(hf, s.At.X, s.At.Y);
                        for (float rad = 2.25f; rad <= 10.6f; rad += 0.75f)
                            for (int i = 0; i < 24; i++)
                            {
                                float ang = Mathf.Tau * i / 24f, x = s.At.X + Mathf.Cos(ang) * rad, z = s.At.Y + Mathf.Sin(ang) * rad;
                                float far = new Vector2(x - Me.X, z - Me.Z).Length() + rad;
                                if (far >= bd || FishSchool.Depth(hf, x, z) > 0.05f) continue;
                                float gy = hf.Height(x, z);
                                if (Mathf.Abs(gy - level) > 1.4f || World.WorldLayout.NearLot(new World.P2(x, z), 0.5f)) continue;
                                var to = (V(s.At, gy) - new Vector3(x, gy, z)).Normalized();
                                if (ff.SpotFrom(new Vector3(x, gy, z), to) is not Vector3 at || Flat(V(s.At, at.Y) - at) >= Lure) continue;
                                (stand, bd, whose) = (new Vector3(x, gy, z), far, s.Code);
                            }
                    }
                    if (stand is not Vector3 there) { foreach (var s in fish) leave[s.Code] = Now + 60; return null; }
                    j.Doing = "on the way to the bank by a fish";
                    if (await jobs.Walk(j, () => there, 0.8f, "the bank", null, true, 120) is string no) { j.Note("could not get to the bank by a fish: " + no); leave[whose] = Now + 120; return null; }
                    fish = ff.InSight().Where(s => Wanted(s.Species) && !s.Shy).ToList();
                    Try(P.GlobalPosition);
                    if (best.For == null) { leave[whose] = Now + 30; return null; }
                }
                await jobs.f.FaceTowards(j.C, P.GlobalPosition + new Vector3(-Mathf.Sin(best.Yaw), 0f, -Mathf.Cos(best.Yaw)) * 3f);
                await j.C.Frames(8);
                return best.For;
            }

            // ---------------------------------------------------------------- the boat

            async Task<Boat> GetBoat()
            {
                if (boats == null) throw new McpToolException("there are no boats in this world");
                var b = boats.Boats.Where(x => x.CanInteract(P)).OrderBy(x => Flat(x.GlobalPosition - Me)).FirstOrDefault(x => Flat(x.GlobalPosition - Me) < 250f)
                        ?? throw new McpToolException("no free rowboat within 250 m (boat_list)");
                j.Doing = "on the way to a rowboat";
                var bank = b.AtHome ? W.Terrain.OnGround(b.Home.Bank.X, b.Home.Bank.Z) : b.GlobalPosition;
                if (!jobs.f.InReach(b) && await jobs.Walk(j, () => bank, b.AtHome ? 0.6f : 2.2f, "a rowboat", () => b.CanInteract(P), !b.AtHome) is string no) throw new McpToolException("could not get to a rowboat: " + no);
                // (some lie a step or two out: on into the shallows, till a hand is on it)
                if (!jobs.f.InReach(b)) await jobs.Walk(j, () => b.GlobalPosition, 2.3f, "the rowboat", () => !jobs.f.InReach(b), most: 20);
                if (!jobs.f.InReach(b)) throw new McpToolException("the rowboat is out of reach from the bank");
                await jobs.f.FaceTowards(j.C, b.GlobalPosition);
                W.Interact(b);
                await j.C.WaitUntil(() => Mine == b, 5, "getting into the boat");
                j.More["boat"] = b.Id;
                await j.C.Frames(10);
                return b;
            }

            async Task Home(Boat b)
            {
                j.Doing = "rowing the boat back";
                var at = new Vector2(b.Home.At.X, b.Home.At.Z);
                bool there = await Row(b, at, 1.2f, 240);
                for (int i = 0; i < 60 && Mathf.Abs(b.Speed) > 0.2f; i++) await j.C.Frames(1);
                if (boats.Landing(b) != null) { boats.GetOut(false); j.More["boat"] = there ? "back at its mooring" : "left by the bank"; await j.C.Frames(5); }
                else j.Note("you are still in the boat: boat_row to a bank, then boat_leave");
            }

            /// <summary>Rows till a cast over the stern comes near a fish. The fish it is for; null: they cannot be got at.</summary>
            async Task<List<int>> PlaceBoat(List<FishingFeature.Seen> fish)
            {
                var b = Mine;
                Vector3 Stern() => -b.Forward;
                List<int> Now_(List<FishingFeature.Seen> l) => ff.SpotFrom(P.GlobalPosition, Stern()) is Vector3 at && By(at, l) is { Count: > 0 } near ? near.Select(s => s.Code).ToList() : null;
                async Task Still() { b.AutoUntil = 0; for (int i = 0; i < 150 && b.MoveSpeed > 0.25f; i++) await j.C.Frames(1); }
                await Still();
                if (Now_(fish) is { } here) return here;
                var s = fish.OrderBy(x => Flat(V(x.At, 0f) - b.GlobalPosition)).First();
                if (Flat(V(s.At, 0f) - b.GlobalPosition) > 6.5f)
                {
                    j.Doing = $"rowing to a {s.Species.Id}";
                    if (!await Row(b, s.At, 6f, 120)) { leave[s.Code] = Now + 120; j.Note($"a {s.Species.Id} is where the boat does not get"); return null; }
                    await Still();
                }
                var again = ff.InSight().Where(x => x.Code == s.Code).ToList();
                if (again.Count > 0) s = again[0];
                // turn the stern to it
                for (int i = 0; i < 240; i++)
                {
                    var d = V(s.At, 0f) - b.GlobalPosition;
                    float off = Mathf.AngleDifference(b.Yaw + Mathf.Pi, Mathf.Atan2(-d.X, -d.Z));
                    if (Mathf.Abs(off) < 0.25f) break;
                    Oars(b, 0f, Mathf.Clamp(-off * 2f, -1f, 1f));
                    await j.C.Frames(1);
                }
                await Still();
                var near = Now_(ff.InSight().Where(x => Wanted(x.Species) && !x.Shy).ToList());
                if (near == null) leave[s.Code] = Now + 20;
                return near;
            }

            static void Oars(Boat b, float forward, float steer, bool fast = false) { b.AutoForward = forward; b.AutoSteer = steer; b.AutoFast = fast; b.AutoUntil = Boat.Now + 0.25; }

            const float Cell = 1.5f;

            /// <summary>Rows to a place on the water. False: it does not get there.</summary>
            async Task<bool> Row(Boat b, Vector2 to, float within, double most)
            {
                double end = Now + most;
                for (int tries = 0; tries < 5 && Now < end; tries++)
                {
                    if (Flat(V(to, 0f) - b.GlobalPosition) <= within) return true;
                    var way = Course(b, to, out float left);
                    if (way == null || left > Mathf.Max(within, 2.5f)) return false;
                    int i = 0;
                    double moved = Now; var was = b.GlobalPosition;
                    while (Now < end)
                    {
                        var me = b.GlobalPosition;
                        float rest = Flat(V(to, 0f) - me);
                        if (rest <= within) { b.AutoUntil = 0; return true; }
                        while (i < way.Count - 1 && Flat(V(way[i], 0f) - me) < 2.2f) i++;
                        if (i == way.Count - 1 && Flat(V(way[i], 0f) - me) < 0.9f) { b.AutoUntil = 0; return rest <= Mathf.Max(within, 2.5f); }
                        var d = V(way[i], 0f) - me;
                        float off = Mathf.AngleDifference(b.Yaw, Mathf.Atan2(-d.X, -d.Z)), last = Flat(V(way[^1], 0f) - me);
                        // (slowly into a corner and up to the end)
                        float go = Mathf.Abs(off) > 1f ? 0f : Mathf.Abs(off) > 0.45f ? 0.4f : last < 5f ? 0.5f : 1f;
                        Oars(b, go, Mathf.Clamp(-off * 1.8f, -1f, 1f));
                        await j.C.Frames(1);
                        if (Mine != b) throw new McpToolException("you are out of the boat");
                        if (Flat(b.GlobalPosition - was) > 0.6f) { was = b.GlobalPosition; moved = Now; }
                        else if (Now - moved > 5)
                        {
                            // aground, or up against something: back water, and find another way
                            for (int k = 0; k < 60; k++) { Oars(b, -1f, tries % 2 == 0 ? 0.6f : -0.6f); await j.C.Frames(1); }
                            break;
                        }
                    }
                }
                b.AutoUntil = 0;
                return Flat(V(to, 0f) - b.GlobalPosition) <= within;
            }

            /// <summary>A way over water deep enough for the hull (null: none at all), and how far from the place it ends.</summary>
            List<Vector2> Course(Boat b, Vector2 to, out float left)
            {
                var me = b.GlobalPosition;
                float level = me.Y;
                var mid = (new Vector2(me.X, me.Z) + to) * 0.5f;
                int n = Mathf.Clamp((int)((new Vector2(me.X, me.Z) - to).Length() / Cell) + 60, 60, 420);
                var corner = mid - Vector2.One * (n * Cell * 0.5f);
                Vector2 At(int x, int z) => corner + new Vector2(x + 0.5f, z + 0.5f) * Cell;
                (int, int) Of(Vector2 p) => ((int)((p.X - corner.X) / Cell), (int)((p.Y - corner.Y) / Cell));
                var start = Of(new Vector2(me.X, me.Z));
                float Deep(Vector2 p) { float w = W.Terrain.WaterAt(p.X, p.Y); return float.IsNaN(w) || Mathf.Abs(w - level) > 0.4f ? -1f : w - W.HF.Height(p.X, p.Y); }
                float Cost(int x, int z)
                {
                    if ((x, z) == start) return 1f;
                    var p = At(x, z);
                    float d = Mathf.Min(Deep(p), Mathf.Min(Mathf.Min(Deep(p + new Vector2(1.2f, 0f)), Deep(p - new Vector2(1.2f, 0f))), Mathf.Min(Deep(p + new Vector2(0f, 1.2f)), Deep(p - new Vector2(0f, 1.2f)))));
                    return d < Rowing.MinDepth + 0.08f ? -1f : d < 0.8f ? 2f : 1f;
                }
                var path = GridRoute.Find(n, n, start, Of(to), Cost, null, 1f, 60000, out _);
                left = float.MaxValue;
                if (path == null || path.Count == 0) return null;
                var way = GridRoute.Smooth(path, Cost, null).Select(c => At(c.X, c.Z)).ToList();
                left = (way[^1] - to).Length();
                return way;
            }
        }
    }
}
