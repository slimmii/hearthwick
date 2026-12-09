// Seats: what can be sat on. Whoever puts a seat prop in the world registers its places here (Building/Model/Seating.cs
// says where they are on each prop): a lot's chairs and benches (Building/LotNode.cs), the world plan's benches, log
// benches, stools and picnic tables (WorldDecor.cs), the plazas' benches (WorldDressing.cs), the stations' (Railway),
// the windmill's. The player sits down on the nearest free one with the interact key (Player/PlayerCharacter.Sit.cs);
// residents sit on their house's (Villagers/Resident.cs, the same places through HomeNav) and claim them here too, so
// nobody sits in anybody's lap. Another player's copy claims the seat it sits on as well (Net/RemotePlayer.cs).
//
// A seat is where the hips go (At: on the seat, under them), the way the sitter faces, how far the seat runs on in front
// (the rig's legs follow it: CharacterRig.SitReach) and where one stands to sit down and gets up to. The rig's origin sits
// CharacterRig.SitDrop below At, so every size of character rests on the seat.
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Building.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.World
{
    public sealed class Seat
    {
        /// <summary>Whose seat it is (Seats.RemoveOf takes them all away again).</summary>
        public object Owner;
        /// <summary>What it is ("bench", "chair"...), for the prompt.</summary>
        public string Name = "seat";
        /// <summary>The prop and its place on it (in a lot: the prop's uid and the place, as residents' NavSpot.Key).</summary>
        public (long, int) Key;
        /// <summary>On the seat right under the hips (world).</summary>
        public Vector3 At;
        /// <summary>The sitter's facing (a yaw of y faces (-sin y, 0, -cos y)).</summary>
        public float Yaw;
        /// <summary>How far the seat runs on in front of the hips (metres).</summary>
        public float Reach;
        /// <summary>Where one stands to sit down, and gets up to (on the floor in front).</summary>
        public Vector3 Stand;
        /// <summary>A backless seat sat on facing the other way: the same place, so one sitter between the two.</summary>
        public Seat Twin;
        /// <summary>This is the other way round of a backless seat (its Twin faces the prop's front).</summary>
        public bool Turned;
        /// <summary>A place to lie in a bed, not a seat: At is where the feet go on the mattress, Yaw the way the rig faces
        /// before it tips back onto the pillow (toward the foot of the bed), Stand beside the bed (Player/PlayerCharacter.Sit.cs
        /// lies them down; World/SleepFeature.cs sleeps there). Its Twin is the same place got into from the other side.</summary>
        public bool Bed;
        /// <summary>Can it be sat on right now? (Null: always.)</summary>
        public Func<bool> Usable;
        /// <summary>Who sits on it (the player, a resident, another player's copy), or null.</summary>
        public object Sitter { get; internal set; }
        /// <summary>Taken away (its prop moved or gone): whoever sat on it gets up.</summary>
        public bool Removed { get; internal set; }
        /// <summary>Is there room to stand where one sits down from (floor under it, no water, nothing in the way)? Found out
        /// the first time the player comes near (SeatsFeature).</summary>
        internal bool? StandClear;

        public Vector3 Facing => new(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
        public bool IsUsable => !Removed && (Usable == null || Usable());
        /// <summary>Nobody else sits on it (or on its other way round).</summary>
        public bool FreeFor(object who) => (Sitter == null || Sitter == who) && (Twin == null || Twin.Sitter == null || Twin.Sitter == who);
        /// <summary>Where a rig's origin goes to sit on it (in a bed: the feet, on the mattress).</summary>
        public Vector3 RigAt(CharacterRig rig) => Bed ? At : At - Vector3.Up * rig.SitDrop;
    }

    public static class Seats
    {
        const float Cell = 8f;
        static readonly Dictionary<(int, int), List<Seat>> grid = new();
        static readonly Dictionary<object, Seat> sitting = new(ReferenceEqualityComparer.Instance);
        static int count;
        public static int Count => count;

        static (int, int) CellOf(Vector3 p) => ((int)Mathf.Floor(p.X / Cell), (int)Mathf.Floor(p.Z / Cell));

        public static void Add(Seat s)
        {
            var c = CellOf(s.At);
            if (!grid.TryGetValue(c, out var l)) grid[c] = l = new List<Seat>();
            l.Add(s);
            count++;
        }

        /// <summary>Takes away an owner's seats (whoever sits on one gets up: Seat.Removed).</summary>
        public static void RemoveOf(object owner)
        {
            foreach (var l in grid.Values)
                count -= l.RemoveAll(s =>
                {
                    if (!ReferenceEquals(s.Owner, owner)) return false;
                    s.Removed = true;
                    return true;
                });
        }

        /// <summary>Registers the places of a seat prop standing at xf (its frame, scale included), each way round a backless
        /// one can be sat on. ground, when given, puts the stand points on it (out in the world); else they are on the
        /// prop's own floor. Returns how many were added.</summary>
        public static int AddProp(object owner, string propId, int color, Transform3D xf, Func<bool> usable = null, Func<Vector3, float> ground = null, long key = 0)
        {
            var places = Seating.Of(propId, color);
            float scale = xf.Basis.Scale.Y;
            for (int i = 0; i < places.Count; i++)
            {
                Seat first = null;
                foreach (var pl in places[i].TwoSided ? new[] { places[i], places[i].Turned } : new[] { places[i] })
                {
                    var fwd = xf.Basis * new Vector3(0, 0, pl.Back ? 1 : -1);
                    float yaw = Mathf.Atan2(-fwd.X, -fwd.Z);
                    var at = xf * new Vector3(pl.X, pl.Top, pl.Z);
                    var stand = xf * new Vector3(pl.X, 0, pl.Z + (pl.Back ? 1 : -1) * pl.Stand);
                    if (ground != null) stand.Y = ground(stand);
                    var s = new Seat
                    {
                        Owner = owner, Name = Pretty(propId), Key = (key, i), At = at, Yaw = yaw, Reach = pl.Reach * scale, Stand = stand, Usable = usable,
                        Turned = first != null,
                    };
                    if (first == null) first = s;
                    else { s.Twin = first; first.Twin = s; }
                    Add(s);
                }
            }
            return places.Count;
        }

        /// <summary>A lot's seats (lot-local, Seating.InLot), into the world with the lot's frame.</summary>
        public static void AddLot(object owner, LotModel m, Transform3D lot, Func<bool> usable)
        {
            var byKey = new Dictionary<(long, int), Seat>();
            foreach (var ls in Seating.InLot(m, bothWays: true))
            {
                var (sx, sz) = ls.Stand;
                var s = new Seat
                {
                    Owner = owner, Name = Pretty(m.Props.Find(p => p.Uid == ls.PropUid)?.Id), Key = ls.Key,
                    At = lot * new Vector3(ls.X, ls.Top, ls.Z), Yaw = ls.Yaw + lot.Basis.GetEuler().Y, Reach = ls.Reach,
                    Stand = lot * new Vector3(sx, ls.Floor, sz), Usable = usable, Turned = ls.Turned,
                };
                if (byKey.TryGetValue(ls.Key, out var twin)) { s.Twin = twin; twin.Twin = s; }
                else byKey[ls.Key] = s;
                Add(s);
            }
            // the beds: a place for each sleeper, got into from either side (the same place: one sleeper)
            float lotYaw = lot.Basis.GetEuler().Y;
            foreach (var b in Seating.BedsInLot(m))
            {
                Seat first = null;
                foreach (var (sx, sz) in b.Sides)
                {
                    var s = new Seat
                    {
                        Owner = owner, Name = Pretty(m.Props.Find(p => p.Uid == b.PropUid)?.Id), Key = b.Key, At = lot * new Vector3(b.X, b.Y, b.Z),
                        Yaw = b.Yaw + lotYaw, Stand = lot * new Vector3(sx, b.Floor, sz), Usable = usable, Bed = true, Turned = first != null,
                    };
                    if (first == null) first = s;
                    else { s.Twin = first; first.Twin = s; }
                    Add(s);
                }
            }
        }

        static string Pretty(string id) => id switch
        {
            null => "seat",
            "log_bench" => "log bench",
            "camp_log" => "log by the fire",
            "picnic_table" => "picnic bench",
            "mill_bench" => "bench",
            "bed_double" => "double bed",
            _ => id.Replace('_', ' '),
        };

        /// <summary>The seats within r (horizontally) of p.</summary>
        public static Nearby Near(Vector3 p, float r) => new(p, r);

        /// <summary>Near's seats, cell by cell of the grid. A struct with its own enumerator: the player's seat is looked for
        /// every frame, and a foreach over it makes no garbage (LINQ over it still works).</summary>
        public readonly struct Nearby : IEnumerable<Seat>
        {
            readonly Vector3 p; readonly float r;
            public Nearby(Vector3 p, float r) { this.p = p; this.r = r; }
            public Enumerator GetEnumerator() => new(p, r);
            IEnumerator<Seat> IEnumerable<Seat>.GetEnumerator() => GetEnumerator();
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

            public struct Enumerator : IEnumerator<Seat>
            {
                readonly Vector3 p; readonly float r;
                readonly int x0, x1, z0, z1;
                int x, z, i;
                List<Seat> cell;
                public Seat Current { get; private set; }
                object System.Collections.IEnumerator.Current => Current;

                public Enumerator(Vector3 p, float r)
                {
                    this.p = p; this.r = r;
                    x0 = (int)Mathf.Floor((p.X - r) / Cell); x1 = (int)Mathf.Floor((p.X + r) / Cell);
                    z0 = (int)Mathf.Floor((p.Z - r) / Cell); z1 = (int)Mathf.Floor((p.Z + r) / Cell);
                    x = x0; z = z0 - 1; i = 0; cell = null; Current = null;
                }

                public bool MoveNext()
                {
                    while (true)
                    {
                        if (cell != null)
                            while (i < cell.Count)
                            {
                                var s = cell[i++];
                                if (new Vector2(s.At.X - p.X, s.At.Z - p.Z).LengthSquared() <= r * r) { Current = s; return true; }
                            }
                        cell = null; i = 0;
                        // the next cell (z fastest, as the loops it stands for)
                        if (++z > z1) { z = z0; if (++x > x1) { x = x1 + 1; z = z1 + 1; Current = null; return false; } }
                        grid.TryGetValue((x, z), out cell);
                    }
                }

                public void Reset() { x = x0; z = z0 - 1; i = 0; cell = null; Current = null; }
                public void Dispose() { }
            }
        }

        /// <summary>A seat of an owner by its key (the way it faces first), or null.</summary>
        public static Seat Find(object owner, (long, int) key, bool turned = false)
        {
            foreach (var l in grid.Values)
                foreach (var s in l)
                    if (ReferenceEquals(s.Owner, owner) && s.Key == key && s.Turned == turned) return s;
            return null;
        }

        /// <summary>The seat a sitting rig at rigPos (its origin) is on: the one that would put it there (another player's
        /// copy, a resident's copy in someone else's game). Null: none near.</summary>
        public static Seat Under(Vector3 rigPos, float facing, CharacterRig rig)
        {
            Seat best = null; float bd = 0.3f * 0.3f;
            foreach (var s in Near(rigPos, 1f))
            {
                if (s.Bed) continue;
                var at = s.RigAt(rig);
                if (Mathf.Abs(at.Y - rigPos.Y) > 0.3f || Mathf.Abs(Mathf.AngleDifference(s.Yaw, facing)) > 1.2f) continue;
                float d = new Vector2(at.X - rigPos.X, at.Z - rigPos.Z).LengthSquared();
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        /// <summary>The bed place whose feet are at `feet` (another player's copy lying there, a resident's copy in someone
        /// else's game), or null.</summary>
        public static Seat BedUnder(Vector3 feet)
        {
            Seat best = null; float bd = 0.35f * 0.35f;
            foreach (var s in Near(feet, 1f))
            {
                if (!s.Bed || s.Turned || Mathf.Abs(s.At.Y - feet.Y) > 0.35f) continue;
                float d = new Vector2(s.At.X - feet.X, s.At.Z - feet.Z).LengthSquared();
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        /// <summary>Sits someone on a seat (getting up from any other first). False: someone else is on it.</summary>
        public static bool Claim(Seat s, object who)
        {
            if (s == null || !s.FreeFor(who)) return false;
            if (sitting.TryGetValue(who, out var was) && was != s) was.Sitter = null;
            s.Sitter = who;
            sitting[who] = s;
            return true;
        }

        /// <summary>Whoever it was gets up from their seat.</summary>
        public static void Release(object who)
        {
            if (who == null || !sitting.Remove(who, out var s)) return;
            if (s.Sitter == who) s.Sitter = null;
        }

        public static Seat Of(object who) => who != null && sitting.TryGetValue(who, out var s) ? s : null;

        /// <summary>Is a seat of an owner (any way round) taken by anyone but `except`?</summary>
        public static bool Taken(object owner, (long, int) key, object except = null)
        {
            foreach (var kv in sitting)
                if (kv.Key != except && ReferenceEquals(kv.Value.Owner, owner) && kv.Value.Key == key && !kv.Value.Removed) return true;
            return false;
        }

        public static void Clear()
        {
            grid.Clear(); sitting.Clear(); count = 0;
        }
    }

    /// <summary>The player sits down on the nearest free seat with the interact key; the MCP tools.</summary>
    [GameFeature("seats", 312)]
    public sealed class SeatsFeature : IGameFeature, IInteractable, IActionSource
    {
        GameWorld world;
        Seat pick;
        /// <summary>How near a seat (its stand point or the seat itself) the player sits down on it.</summary>
        const float Reach = 1.7f;

        public void Init(GameWorld w)
        {
            world = w;
            w.Interactables.Add(this);
        }

        public void Tick(double dt)
        {
            var p = world.Player;
            pick = CanSit(p) ? Best(p) : null;
            // seated with nothing else to use: the interact key gets up (talking to whoever sits beside comes first)
            if (p.Seated != null && world.Mode == GameMode.Play && world.Focus == null && !world.InteractUsed && !GameInput.Typing
                && GameInput.JustPressed(GameInput.Interact))
            {
                p.StandUp();
                world.InteractUsed = true;
            }
        }

        public void Actions(GameWorld w, List<PlayerAction> into)
        {
            // (the interact key gets up only when nothing else is in focus: see Tick)
            if (w.Player.Seated != null && w.Focus == null && w.Player.ControlsEnabled)
                into.Add(PlayerAction.Key(GameInput.Interact, Loc.T("Get up"), ActionSlot.Context, 50));
        }

        static bool CanSit(PlayerCharacter p) =>
            p.Seated == null && p.Riding == null && !p.Swimming && p.OnLadder == null && !p.Climbing && !p.OnCliff && p.IsOnFloor() && p.ControlsEnabled;

        /// <summary>The free seat the player would sit on: the nearest by where one stands to sit down, a little in favour of
        /// the ones ahead.</summary>
        static Seat Best(PlayerCharacter p)
        {
            var at = p.GlobalPosition;
            Seat best = null; float bs = float.MaxValue;
            foreach (var s in Seats.Near(at, Reach + 1f))
            {
                if (!s.FreeFor(p) || !s.IsUsable || Mathf.Abs(s.Stand.Y - at.Y) > 0.6f) continue;
                float ds = new Vector2(s.Stand.X - at.X, s.Stand.Z - at.Z).Length();
                float dSeat = new Vector2(s.At.X - at.X, s.At.Z - at.Z).Length();
                if (Mathf.Min(ds, dSeat) > Reach) continue;
                s.StandClear ??= RoomToStand(p, s);
                if (s.StandClear == false || !InSight(p, s.Stand)) continue;
                // (the way round a backless seat that faces away from the player: they would sit down from the side they are on)
                var to = new Vector3(s.At.X - at.X, 0, s.At.Z - at.Z);
                float score = ds - (to.LengthSquared() > 1e-4f ? to.Normalized().Dot(p.FacingDir) * 0.35f : 0f);
                if (score < bs) { bs = score; best = s; }
            }
            return best;
        }

        const uint Solid = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden;

        /// <summary>Floor under where one stands to sit down (not deep water), and nothing there to bump into: a backless bench
        /// at the water's edge is only sat on from the dry side, one against a fence from its open side.</summary>
        static bool RoomToStand(PlayerCharacter p, Seat s)
        {
            var space = p.GetWorld3D().DirectSpaceState;
            var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(s.Stand + Vector3.Up * 0.6f, s.Stand + Vector3.Down * 0.5f, Solid));
            if (hit.Count == 0) return false;
            var floor = hit["position"].AsVector3();
            if (hit["normal"].AsVector3().Y < 0.7f || Mathf.Abs(floor.Y - s.Stand.Y) > 0.3f) return false;
            var w = GameWorld.Current?.Terrain;
            if (w != null && w.WaterAt(s.Stand.X, s.Stand.Z) is float water && !float.IsNaN(water) && water > floor.Y + 0.25f) return false;
            // (at hip height: over the seat itself, but into a fence, a barrel, a table)
            var q = new PhysicsShapeQueryParameters3D
            {
                Shape = new SphereShape3D { Radius = 0.2f }, Transform = new Transform3D(Basis.Identity, s.Stand + Vector3.Up * 0.8f), CollisionMask = Solid,
            };
            return space.IntersectShape(q, 1).Count == 0;
        }

        /// <summary>Nothing (a wall, a table) between the player and where they would stand to sit down.</summary>
        static bool InSight(PlayerCharacter p, Vector3 stand)
        {
            var from = p.GlobalPosition + Vector3.Up * 0.8f;
            var q = PhysicsRayQueryParameters3D.Create(from, stand + Vector3.Up * 0.8f, Solid);
            q.Exclude = new Godot.Collections.Array<Rid> { p.GetRid() };
            return p.GetWorld3D().DirectSpaceState.IntersectRay(q).Count == 0;
        }

        public Vector3 InteractPoint => pick?.At ?? new Vector3(1e6f, -1e6f, 1e6f);
        public float InteractRadius => Reach + 0.6f;
        public string InteractPrompt => pick == null ? Loc.T("Sit down") : Prompt(pick);

        /// <summary>The interact prompt for a seat, whole sentences per kind (a seat's Name stays English: MCP reads it).</summary>
        static string Prompt(Seat s) => s.Name switch
        {
            "bed" => Loc.T("Lie down in the bed"),
            "double bed" => Loc.T("Lie down in the double bed"),
            "chair" => Loc.T("Sit on the chair"),
            "stool" => Loc.T("Sit on the stool"),
            "bench" => Loc.T("Sit on the bench"),
            "log bench" => Loc.T("Sit on the log bench"),
            "log by the fire" => Loc.T("Sit on the log by the fire"),
            "picnic bench" => Loc.T("Sit on the picnic bench"),
            _ => s.Bed ? Loc.F("Lie down in the {0}", s.Name) : Loc.F("Sit on the {0}", s.Name),
        };
        public bool CanInteract(PlayerCharacter p) => pick != null;
        public void Interact(PlayerCharacter p) { if (pick != null) p.SitOn(pick); }

        public void RegisterMcp(McpRegistry reg)
        {
            reg.AddSync("seat_list", "The seats near the player (chairs, stools, benches, log benches, picnic tables, and the beds (bed: true), in lots and out in " +
                "the world): where the hips go, where one stands to sit down, the yaw the sitter faces, who sits there. 'seated' is the " +
                "player's seat. Sit down with seat_sit (or the interact key near one), get up with seat_stand (or a move key).",
                S.Object(("radius", S.Num("how far from the player to look (default 12)", 0.5, 200))), (c, a) =>
            {
                var p = c.W.Player;
                float r = (float)a.Num("radius", 12);
                var list = new List<Seat>(Seats.Near(p.GlobalPosition, r));
                list.Sort((x, y) => x.At.DistanceSquaredTo(p.GlobalPosition).CompareTo(y.At.DistanceSquaredTo(p.GlobalPosition)));
                var arr = new JsonArray();
                foreach (var s in list)
                    arr.Add(new JsonObject
                    {
                        ["name"] = s.Name, ["at"] = McpCtx.V3(s.At), ["stand"] = McpCtx.V3(s.Stand), ["yaw_deg"] = Math.Round(Mathf.RadToDeg(s.Yaw), 1),
                        ["reach"] = Math.Round(s.Reach, 2), ["usable"] = s.IsUsable, ["free"] = s.FreeFor(p), ["two_sided"] = s.Twin != null, ["bed"] = s.Bed,
                        ["sitter"] = s.Sitter switch { null => null, PlayerCharacter => "player", Node n => n.Name.ToString(), var o => o.ToString() },
                        ["distance"] = Math.Round(s.At.DistanceTo(p.GlobalPosition), 2),
                    });
                return McpToolResult.Json(new JsonObject { ["count"] = Seats.Count, ["near"] = arr, ["seated"] = p.Seated != null ? McpCtx.V3(p.Seated.At) : null });
            });
            reg.AddSync("seat_sit", "Sits the player down on a seat: the nearest free one (or the one whose 'at' from seat_list is nearest " +
                "to x, z). The player walks to it, turns and sits down (a bed: lies down in it; bed=true picks only beds, false only seats).",
                S.Object(("x", S.Num("near this x (optional)")), ("z", S.Num("near this z (optional)")), ("teleport", S.Bool("first stand the player where one sits down from (default false)")),
                    ("bed", S.Bool("only beds (true) or only seats (false); default either"))), (c, a) =>
            {
                var p = c.W.Player;
                var from = a.Has("x") && a.Has("z") ? new Vector3((float)a.Num("x", 0), p.GlobalPosition.Y, (float)a.Num("z", 0)) : p.GlobalPosition;
                Seat best = null; float bd = float.MaxValue;
                bool? bed = a.Has("bed") ? a.Bool("bed", false) : null;
                foreach (var s in Seats.Near(from, 30f))
                {
                    if (!s.FreeFor(p) || !s.IsUsable || (bed is bool b && s.Bed != b)) continue;
                    float d = s.At.DistanceSquaredTo(from);
                    if (d < bd) { bd = d; best = s; }
                }
                if (best == null) throw new McpToolException("no free seat within 30 m");
                // (a bed against a wall: from its open side)
                if (best.Twin != null && (best.StandClear ??= RoomToStand(p, best)) == false && (best.Twin.StandClear ??= RoomToStand(p, best.Twin)) == true) best = best.Twin;
                if (p.Seated != null) p.StandUp(now: true);
                if (a.Bool("teleport", false) || best.Stand.DistanceTo(p.GlobalPosition) > 4f) p.Teleport(best.Stand, best.Yaw);
                p.SitOn(best);
                return McpToolResult.Json(new JsonObject { ["name"] = best.Name, ["at"] = McpCtx.V3(best.At), ["yaw_deg"] = Math.Round(Mathf.RadToDeg(best.Yaw), 1) });
            });
            reg.AddSync("seat_stand", "The player gets up from their seat.", S.Object(), (c, a) =>
            {
                var p = c.W.Player;
                if (p.Seated == null) throw new McpToolException("not sitting");
                p.StandUp();
                return McpToolResult.Text("getting up");
            });
        }
    }
}
