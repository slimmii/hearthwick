// Rowboats by the water (Model/Moorings.cs says where: the lake dock, the port's pier, by the towns, along the coast).
// E by one gets in; in it, W / S / A / D row (Boat.cs), Space steps ashore onto a bank or a jetty in reach (or into
// the water when there is none), E with nothing in focus does the same. T lets go of the oars and drifts (free
// float), and G brings out the guitar to play while drifting (Campfire/GuitarFeature.cs). From a boat that lies still
// one can fish (Fishing/FishingFeature.cs).
//
// A boat stays where it was left (saved). Rowed into the storm at the world's end the rower is thrown overboard and
// wakes up in town, and the boat drifts back to its mooring (World/Storm.cs calls Lost). In multiplayer a boat moves
// as a horse does (Boat.cs); bringing one home is asked of the authority ("boat_home").
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Boats.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.World;
using R = Hearthwick.Boats.Model.Rowing;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Boats
{
    [GameFeature("boats", 205)]
    public sealed partial class BoatsFeature : Node3D, IGameFeature, IMcpState, IActionSource
    {
        public readonly List<Boat> Boats = new();
        public List<Mooring> Moorings { get; private set; } = new();
        GameWorld world;
        readonly List<(Mooring M, MeshInstance3D Post, MeshInstance3D Rope)> posts = new();
        Vector3? landing;
        float landingIn, rowed;
        bool toldDrift;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Boats";
            Moorings = Model.Moorings.Get(w.HF);
            var postMesh = BoatMeshes.Post().ToMesh();
            foreach (var m in Moorings)
            {
                var b = new Boat { Index = m.Index, Home = m, Name = "Boat_" + m.Index };
                AddChild(b);
                b.Place(new Vector3(m.At.X, m.Water, m.At.Z), m.Yaw);
                Boats.Add(b);
                w.Interactables.Add(b);
                if (!m.HasPost) continue;
                // the post at the water's edge, its rope to the bow while the boat lies at its mooring
                var toBank = m.Bank - m.At;
                var at = m.At + toBank * ((toBank.Length - 0.55f) / toBank.Length);
                var post = new MeshInstance3D { Name = "MooringPost", Mesh = postMesh, VisibilityRangeEnd = 180f };
                AddChild(post);
                post.GlobalPosition = new Vector3(at.X, w.HF.Height(at.X, at.Z), at.Z);
                var bow = new Transform3D(new Basis(Vector3.Up, m.Yaw), new Vector3(m.At.X, m.Water - R.Draft, m.At.Z)) * BoatMeshes.BowRing;
                var rope = new MeshInstance3D { Name = "Rope", Mesh = BoatMeshes.MooringRope(bow - post.GlobalPosition).ToMesh(), VisibilityRangeEnd = 120f };
                post.AddChild(rope);
                posts.Add((m, post, rope));
            }
            SharedWorld.On("boat_home", (who, arg) => { if (int.TryParse(arg, out int i) && i >= 0 && i < Boats.Count) Boats[i].GoHome(); });
            Events.On(Events.GroundChanged, o => { if (o is GroundChange ch) OnGroundChanged(ch); });
            GD.Print($"[boats] {Boats.Count} rowboats: " + string.Join(", ", Moorings.Select(m => $"{m.Kind.ToString().ToLowerInvariant()} by {m.Near}")));
        }

        void OnGroundChanged(GroundChange ch)
        {
            foreach (var (m, post, _) in posts)
            {
                var p = post.GlobalPosition;
                if (!ch.Contains(p.X, p.Z)) continue;
                post.GlobalPosition = new Vector3(p.X, world.HF.Height(p.X, p.Z), p.Z);
                post.Visible = !ch.Cleared(p.X, p.Z, 0.3f);
            }
        }

        // ---- new game, save, load

        public void NewGame()
        {
            if (world.Player.Riding is Boat) GetOut(false);
            foreach (var b in Boats) b.GoHome();
        }

        public JsonNode Save() => new JsonObject
        {
            ["boats"] = new JsonArray(Boats.Select(b => (JsonNode)b.ToJson()).ToArray()),
            ["riding"] = (world.Player.Riding as Boat)?.Index,
        };

        public void Load(JsonNode data)
        {
            if (world.Player.Riding is Boat) GetOut(false);
            var arr = data?["boats"] as JsonArray;
            for (int i = 0; i < Boats.Count; i++)
            {
                var b = Boats[i];
                b.GoHome();
                if (arr == null || i >= arr.Count || arr[i]?["pos"] is not JsonArray pa || pa.Count != 3) continue;
                var pos = new Vector3((float)pa[0], (float)pa[1], (float)pa[2]);
                float water = world.Terrain.WaterAt(pos.X, pos.Z);
                // (a boat left where the water is no more, a world of another seed: home)
                if (float.IsNaN(water) || water - world.Terrain.HeightAt(pos) < R.Draft + 0.05f) continue;
                b.Place(new Vector3(pos.X, water, pos.Z), (float?)arr[i]["yaw"] ?? b.Home.Yaw);
            }
            if ((int?)data?["riding"] is int ri && ri >= 0 && ri < Boats.Count) CallDeferred(MethodName.BoardDeferred, ri);
        }

        void BoardDeferred(int i) => Board(Boats[i]);

        // ---- in and out

        public void Board(Boat b)
        {
            var p = world.Player;
            if (p.Riding != null || b.Rider != null || b.Puppet) return;
            if (p.Seated != null) p.StandUp(now: true);
            p.Riding = b;
            p.CollisionLayer = 0;
            p.CollisionMask = 0;
            p.Velocity = Vector3.Zero;
            p.Strumming = false;
            p.Rig.Pose = RigPose.Row;
            p.Rig.Grounded = true;
            b.SetRider(p);
            world.SetMode(GameMode.Play);
            world.Cam.Target = b;
            world.Cam.TargetHeight = 1.3f;
            world.Cam.Distance = 7.5f;
            world.Cam.Yaw = b.Yaw;
            landing = null; landingIn = 0f;
            world.Toast(Loc.T("In the boat! W rows, A / D turn, Shift pulls hard. T lets it drift, Space steps ashore."));
        }

        /// <summary>Gets out: onto the landing in reach, or (none, or `water`) over the side into the water.</summary>
        public void GetOut(bool water)
        {
            var p = world.Player;
            if (p.Riding is not Boat b) return;
            var land = water ? null : Landing(b);
            b.SetRider(null);
            p.Riding = null;
            p.Strumming = false;
            p.Rig.Pose = RigPose.Normal;
            p.Rig.RideBounce = 0f;
            p.Rig.RowGripL = null; p.Rig.RowGripR = null; p.Rig.RowLean = 0f;
            p.CollisionLayer = Terrain.LayerPlayer;
            p.CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerCreature | Terrain.LayerProp | Terrain.LayerHidden;
            if (land is Vector3 to)
            {
                var d = to - b.GlobalPosition;
                p.Teleport(to + Vector3.Up * 0.05f, Mathf.Atan2(-d.X, -d.Z));
            }
            else
            {
                // over the side, the one nearer the camera (or the port side)
                var side = new Vector3(-b.Forward.Z, 0, b.Forward.X);
                var cam = world.Cam?.Camera?.GlobalPosition ?? b.GlobalPosition;
                if ((cam - b.GlobalPosition).Dot(side) < 0) side = -side;
                var spot = b.GlobalPosition + side * (R.Beam * 0.5f + 0.55f);
                float w = world.Terrain.WaterAt(spot.X, spot.Z);
                spot.Y = float.IsNaN(w) ? world.Terrain.HeightAt(spot) + 0.1f : w - PlayerCharacter.FloatDepth;
                p.Teleport(spot, b.Yaw + Mathf.Pi);
                if (!float.IsNaN(w)) world.Feature<WaterFx>()?.Splash(new Vector3(spot.X, w, spot.Z), 0.5f);
            }
            world.Cam.Target = p;
            world.Cam.TargetHeight = 1.25f;
            world.Cam.Distance = 6.5f;
        }

        /// <summary>A boat back to its mooring (the storm took it): the authority does it, the others see it go.</summary>
        public void SendHome(Boat b)
        {
            SharedWorld.Ask("boat_home", b.Index.ToString());
            b.GoHome();
        }

        /// <summary>The storm throws the rower overboard: out into the water, the boat home. The boat's mooring (for the
        /// toast), or null when the player was not in one.</summary>
        public Mooring Lost()
        {
            if (world.Player.Riding is not Boat b) return null;
            GetOut(true);
            SendHome(b);
            return b.Home;
        }

        /// <summary>Where the rower can step ashore from here: a bank, a jetty, a quay in reach (walkable, not far over the
        /// water, room to stand), the nearest to them; or null.</summary>
        public Vector3? Landing(Boat b)
        {
            var space = GetWorld3D().DirectSpaceState;
            float water = b.GlobalPosition.Y;
            var rider = world.Player.GlobalPosition;
            var capsule = new CapsuleShape3D { Radius = 0.3f, Height = 1.35f };
            var ex = new Godot.Collections.Array<Rid> { b.GetRid() };
            const uint Floor = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp;
            Vector3? best = null; float bestD = float.MaxValue;
            for (int k = 0; k < 24; k++)
            {
                float a = Mathf.Tau * k / 24f, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                for (float r = 0.45f; r <= 1.9f; r += 0.35f)
                {
                    var q = b.GlobalTransform * new Vector3(ca * (R.Beam * 0.5f + r), 0, sa * (R.HalfLen * 0.7f + r));
                    var ray = PhysicsRayQueryParameters3D.Create(new Vector3(q.X, water + 2.4f, q.Z), new Vector3(q.X, water - 0.6f, q.Z), Floor, ex);
                    var hit = space.IntersectRay(ray);
                    if (hit.Count == 0) continue;
                    var top = hit["position"].AsVector3();
                    // (dry footing: not the shallows round the boat, nor too high a quay to climb)
                    if (hit["normal"].AsVector3().Y < 0.75f || top.Y - water < -0.1f || top.Y - water > 1.7f) continue;
                    float wt = world.Terrain.WaterAt(top.X, top.Z);
                    if (!float.IsNaN(wt) && wt - top.Y > 0.1f) continue;
                    var query = new PhysicsShapeQueryParameters3D
                    {
                        Shape = capsule, Transform = new Transform3D(Basis.Identity, top + Vector3.Up * 0.73f),
                        CollisionMask = Floor | Terrain.LayerCreature, Margin = 0.02f, Exclude = ex,
                    };
                    if (space.IntersectShape(query, 1).Count > 0) continue;
                    float d = top.DistanceTo(rider);
                    if (d < bestD) { bestD = d; best = top; }
                    break;
                }
            }
            return best;
        }

        /// <summary>Is (x, z) within margin of a boat's hull, seen from above? (The dolphins keep out of that.)</summary>
        public bool ByHull(float x, float z, float margin)
        {
            float far = R.HalfLen + R.Beam + margin;
            foreach (var b in Boats)
            {
                var at = b.GlobalPosition;
                float dx = x - at.X, dz = z - at.Z;
                if (dx * dx + dz * dz > far * far) continue;
                float s = Mathf.Sin(b.Yaw), c = Mathf.Cos(b.Yaw);
                float along = -dx * s - dz * c, across = dx * c - dz * s;
                if (Mathf.Abs(along) < R.HalfLen + margin && Mathf.Abs(across) < R.Beam * 0.5f + margin) return true;
            }
            return false;
        }

        // ---- every frame

        static readonly StringName[] Holes = { "hw_boat0", "hw_boat1", "hw_boat2", "hw_boat3" };
        readonly List<Boat> nearCam = new();

        public override void _ExitTree()
        {
            foreach (var h in Holes) RenderingServer.GlobalShaderParameterSet(Names.Of(h), new Vector4());
        }

        /// <summary>The hulls' floors lie under the waterline: the water shader cuts the water away inside the four boats
        /// nearest the camera (Shaders/water.gdshader, hw_boat0..3).</summary>
        void CutWater()
        {
            var cam = world.Cam?.Camera?.GlobalPosition ?? world.Player.GlobalPosition;
            nearCam.Clear();
            foreach (var b in Boats) if (b.GlobalPosition.DistanceSquaredTo(cam) < 90f * 90f) nearCam.Add(b);
            if (nearCam.Count > Holes.Length) nearCam.Sort((a, b) => a.GlobalPosition.DistanceSquaredTo(cam).CompareTo(b.GlobalPosition.DistanceSquaredTo(cam)));
            for (int i = 0; i < Holes.Length; i++)
            {
                if (i >= nearCam.Count) { RenderingServer.GlobalShaderParameterSet(Names.Of(Holes[i]), new Vector4()); continue; }
                var p = nearCam[i].GlobalPosition;
                RenderingServer.GlobalShaderParameterSet(Names.Of(Holes[i]), new Vector4(p.X, p.Z, nearCam[i].Yaw, 1f));
            }
        }

        public void Tick(double delta)
        {
            float dt = (float)delta;
            CutWater();
            foreach (var (m, post, rope) in posts)
            {
                var b = Boats[m.Index];
                rope.Visible = post.Visible && b.Rider == null && !b.Puppet && b.AtHome;
            }
            var p = world.Player;
            if (p.Riding is not Boat boat) { landing = null; rowed = 0f; return; }
            landingIn -= dt;
            if (landingIn <= 0f) { landingIn = 0.25f; landing = Landing(boat); }
            if (world.Mode != GameMode.Play || p.Fainted || GameInput.Typing) return;
            if (GameInput.JustPressed(GameInput.Jump) || (GameInput.JustPressed(GameInput.Interact) && world.Focus == null))
            {
                GetOut(landing == null);
                world.InteractUsed = true;
                return;
            }
            if (GameInput.JustPressed(GameInput.Skip)) SetDrift(boat, !boat.Drifting);
            // the guitar comes out adrift (G: Campfire/GuitarFeature.cs)
            if (p.Strumming && !boat.Drifting) SetDrift(boat, true);
            rowed += Mathf.Abs(boat.Speed) * dt;
            if (rowed > 40f) world.Feature<JournalFeature>()?.Deed("rowboat");
        }

        public void SetDrift(Boat b, bool on)
        {
            b.Drifting = on;
            if (!on) world.Player.Strumming = false;
            else if (!toldDrift) { toldDrift = true; world.Toast(Loc.T("Adrift. G plays the guitar; take the oars (W) to row again.")); }
        }

        /// <summary>The HUD's keys (Core/PlayerActions.cs) in a boat.</summary>
        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            var p = world.Player;
            if (p.Fainted || p.Riding is not Boat b) yield break;
            if (b.Drifting) yield return PlayerAction.Note(Loc.T("Adrift: W to take the oars again"));
            yield return PlayerAction.Keys(Loc.T("Row / back water"), ActionSlot.Move, 0, GameInput.Forward, GameInput.Back);
            yield return PlayerAction.Keys(Loc.T("Turn"), ActionSlot.Move, 1, GameInput.Left, GameInput.Right);
            yield return PlayerAction.Key(GameInput.Sprint, Loc.T("Pull hard"), ActionSlot.Move, 2);
            yield return PlayerAction.Key(GameInput.Walk, Loc.T("Row gently"), ActionSlot.Move, 3, more: true);
            yield return PlayerAction.Key(GameInput.Skip, b.Drifting ? Loc.T("Take the oars") : Loc.T("Let it drift"), ActionSlot.Context, 30);
            yield return PlayerAction.Key(GameInput.Emote, p.Strumming ? Loc.T("Put the guitar away") : Loc.T("Play the guitar"), ActionSlot.Context, 31);
            yield return PlayerAction.Key(GameInput.Jump, landing != null ? Loc.T("Step ashore") : Loc.T("Jump in the water"), ActionSlot.Context, 40);
        }

        // ---- MCP

        public string StateKey => "boats";
        public JsonNode McpState()
        {
            var b = world.Player.Riding as Boat;
            return new JsonObject
            {
                ["count"] = Boats.Count, ["in_boat"] = b?.Index, ["speed"] = b != null ? Math.Round(b.Speed, 2) : null,
                ["drifting"] = b?.Drifting, ["can_step_ashore"] = b != null ? landing != null : null,
                ["landing"] = landing is Vector3 l ? McpCtx.V3(l) : null,
            };
        }

        JsonObject Describe(Boat b) => new()
        {
            ["index"] = b.Index, ["id"] = b.Id, ["position"] = McpCtx.V3(b.GlobalPosition), ["yaw"] = Math.Round(b.Yaw, 3),
            ["water"] = b.Home.Kind.ToString().ToLowerInvariant(), ["near"] = Loc.T(b.Home.Near ?? ""), ["at_home"] = b.AtHome,
            ["home"] = new JsonArray(Math.Round(b.Home.At.X, 2), Math.Round(b.Home.At.Z, 2)), ["bank"] = new JsonArray(Math.Round(b.Home.Bank.X, 2), Math.Round(b.Home.Bank.Z, 2)),
            ["rowed_by"] = b.Rider != null ? "me" : b.Puppet ? "another player" : null, ["speed"] = Math.Round(b.Speed, 2), ["drifting"] = b.Drifting,
            ["distance"] = Math.Round(b.GlobalPosition.DistanceTo(world.Player.GlobalPosition), 1),
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("boat_list", "The rowboats: index, where each is and where it is moored (home, and the bank to stand on to get in), " +
                "the water (lake, river, sea), the town it is by, who rows it, nearest first.", S.Object(), (c, a) =>
            {
                var arr = new JsonArray();
                foreach (var b in Boats.OrderBy(b => b.GlobalPosition.DistanceSquaredTo(world.Player.GlobalPosition))) arr.Add(Describe(b));
                return McpToolResult.Json(new JsonObject { ["boats"] = arr, ["state"] = McpState() });
            });
            r.Add("boat_board", "Gets into a rowboat (as E by it). boat: its index (boat_list; default the nearest). teleport=true first stands " +
                "the player on its bank (it may be anywhere); otherwise the boat must be within reach.", S.Object(
                    ("boat", S.Int("The boat's index.")), ("teleport", S.Bool("Stand on its bank first."))), async (c, a) =>
                {
                    var p = world.Player;
                    if (p.Riding is Boat) throw new McpToolException("already in a boat");
                    if (p.Riding != null) throw new McpToolException("get off what you ride first");
                    var b = a.Has("boat") ? Boats.ElementAtOrDefault((int)a.Num("boat", -1)) : Boats.OrderBy(x => x.GlobalPosition.DistanceSquaredTo(p.GlobalPosition)).FirstOrDefault();
                    if (b == null) throw new McpToolException("no such boat (boat_list)");
                    if (a.Bool("teleport", false))
                    {
                        // (beside it, on the bank: its landing if it has one there, else its mooring's bank)
                        var bank = b.AtHome ? new Vector3(b.Home.Bank.X, 0, b.Home.Bank.Z) : (Landing(b) ?? b.GlobalPosition);
                        var g = world.Terrain.OnGround(bank.X, bank.Z);
                        if (Landing(b) is Vector3 l) g = l;
                        var d = b.GlobalPosition - g;
                        p.Teleport(g + Vector3.Up * 0.1f, Mathf.Atan2(-d.X, -d.Z));
                        await c.Frames(3);
                    }
                    if (b.GlobalPosition.DistanceTo(p.GlobalPosition) > b.InteractRadius + 2f) throw new McpToolException($"the boat is {b.GlobalPosition.DistanceTo(p.GlobalPosition):0} m away (teleport=true, or walk to it)");
                    if (!b.CanInteract(p)) throw new McpToolException("that boat cannot be boarded now (someone rows it?)");
                    Board(b);
                    await c.Frames(5);
                    return McpToolResult.Json(Describe(b));
                }, mutates: true);
            r.Add("boat_row", "Rows the boat the player is in for a while, as if the keys were held: forward (-1 backing .. 1 rowing), steer " +
                "(-1 left .. 1 right), fast (Shift), seconds (default 3, at most 30). drift=true / false lets it drift or takes the oars. " +
                "Returns where it got to.", S.Object(
                    ("forward", S.Num("Forward -1..1.", -1, 1)), ("steer", S.Num("Steer -1..1.", -1, 1)), ("fast", S.Bool("Pull hard.")),
                    ("seconds", S.Num("How long (default 3).", 0, 30)), ("drift", S.Bool("Let it drift (true) or take the oars (false)."))), async (c, a) =>
                {
                    if (world.Player.Riding is not Boat b) throw new McpToolException("not in a boat (boat_board)");
                    if (a.Has("drift")) SetDrift(b, a.Bool("drift", false));
                    double secs = Math.Clamp(a.Num("seconds", a.Has("forward") || a.Has("steer") ? 3 : 0), 0, 30);
                    if (secs > 0)
                    {
                        b.AutoForward = (float)a.Num("forward", 0); b.AutoSteer = (float)a.Num("steer", 0); b.AutoFast = a.Bool("fast", false);
                        b.AutoUntil = Boat.Now + secs;
                        await c.Seconds(secs);
                    }
                    await c.Frames(2);
                    return McpToolResult.Json(Describe(b));
                }, mutates: true, timeout: 40);
            r.Add("boat_leave", "Gets out of the boat: onto the bank or jetty in reach (as Space), or into the water (water=true, or when there " +
                "is no landing).", S.Object(("water", S.Bool("Over the side into the water."))), async (c, a) =>
                {
                    if (world.Player.Riding is not Boat) throw new McpToolException("not in a boat");
                    GetOut(a.Bool("water", false));
                    await c.Frames(3);
                    return McpToolResult.Json(new JsonObject { ["position"] = McpCtx.V3(world.Player.GlobalPosition), ["swimming"] = world.Player.Swimming });
                }, mutates: true);
            r.AddSync("boat_home", "Sends a boat back to its mooring (as the storm does). boat: its index (default the one the player is in, " +
                "who is put in the water first).", S.Object(("boat", S.Int("The boat's index."))), (c, a) =>
                {
                    var b = a.Has("boat") ? Boats.ElementAtOrDefault((int)a.Num("boat", -1)) : world.Player.Riding as Boat;
                    if (b == null) throw new McpToolException("which boat? (boat_list)");
                    if (world.Player.Riding == b) GetOut(true);
                    if (b.Puppet) throw new McpToolException("another player rows that boat");
                    SendHome(b);
                    return McpToolResult.Json(Describe(b));
                }, mutates: true);
        }
    }
}
