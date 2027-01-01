// The mine under Emberhold. In the left front corner of the dwarves' city stands the head of a shaft; Gruvar, who minds it, lets nobody
// down with bare hands: Tinna, the toolsmith next door, makes them a pickaxe first (it stays in the bag for good). The lift goes down to
// a station, and from there galleries run into rock that is mined block by block (Model/MinePlan.cs: what is where; MineRock.cs: its
// look), for gems to sell to the traders. What cannot be had under a mountain Kaupi buys, at a stall across the hall.
//   MineFeature.cs           the mine itself: built, shown, shared, saved
//   MineFeature.Lift.cs      the cage, its gates, the bells and the lever
//   MineFeature.Digging.cs   the pickaxe: what it hits, the swing, what breaks
//   MineFeature.Rails.cs     the rails that lay themselves in what is dug, and the cart back to the lift
//   MineFeature.Folk.cs      Gruvar, Tinna, Kaupi
//   MineFeature.Tools.cs     the MCP's tools, the minimap's sheet
//
// It costs nothing while nobody is in the city: it is made off the main thread once somebody is, a part a frame; down there the city
// is not drawn, and the mine is not drawn up there but round the open shaft.
//
// Shared: which blocks are gone (the game that keeps the shared world says so: request `mine_break`, events `mine_broke`, `mine_gone`,
// and `mine`, all of it, to newcomers and when the rock closes again at six in the morning with nobody down there), and where the lift
// goes (`mine_lift`; each game runs it by itself). The rock is saved with the world. What the swing looks like others see from the pose.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Dwarves.Model;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.SeaLife;
using Hearthwick.Trade.Model;
using Hearthwick.UI;
using Hearthwick.World;
using MP = Hearthwick.Dwarves.Model.MinePlan;

namespace Hearthwick.Dwarves
{
    [GameFeature("mine", 350)]
    public sealed partial class MineFeature : Node3D, IGameFeature, IActionSource, IMapMarks, IMcpState
    {
        static MineFeature current;
        GameWorld world;
        HallsFeature halls;
        MP plan;
        bool unseen;
        Transform3D city, toCity;
        /// <summary>Down there (hung in the city's frame); what of it stands in the city's yard.</summary>
        Node3D below, yard;

        public MP Plan => plan;
        /// <summary>Is this game's player in the mine (its lift, station, galleries)? Is anybody?</summary>
        public bool PlayerIn { get; private set; }
        public bool AnyoneIn { get; private set; }
        BagFeature Bag => world.Feature<BagFeature>();
        JournalFeature Journal => world.Feature<JournalFeature>();
        public bool HasPick => Bag?.Has(BagItems.Pickaxe) ?? false;
        int Today => Market.Day(world.Time.Day, world.Time.Hour);

        /// <summary>A point of the city's frame in the world, and back.</summary>
        Vector3 At(float x, float y, float z) => city * new Vector3(x, y, z);
        Vector3 Local(Vector3 p) => toCity * p;

        public void Init(GameWorld w)
        {
            world = w;
            unseen = DisplayServer.GetName() == "headless" && !Core.Args.Has("build-unseen");     // (that builds it all the same: to check its meshes)
            halls = w.Feature<HallsFeature>();
            plan = halls?.Plan?.Mine;
            if (plan == null) return;
            current = this;
            city = halls.City; toCity = city.AffineInverse();
            below = new Node3D { Name = "Below", Transform = city, Visible = false };
            yard = new Node3D { Name = "Yard", Transform = city, Visible = false };
            AddChild(below); AddChild(yard);
            // (what makes meshes off the main thread finds the materials made)
            _ = HoldMeshes.GemMat; _ = Mat.Emissive;
            SharedWorld.On("mine_break", (who, arg) => { if (Two(arg, out int day, out int at)) Grant(who, day, at); });
            SharedWorld.On("mine_lift", (who, arg) => { if (arg is "0" or "1") Send(arg == "1" ? 1 : 0); });
            SharedWorld.OnEvent("mine_broke", data =>
            {
                var t = data.Split(' ');
                if (t.Length == 3 && Two(data, out int day, out int at) && int.TryParse(t[2], out int who) && day == plan.Epoch) Broke(at, SharedWorld.ById(world.Player, who));
            });
            SharedWorld.OnEvent("mine_gone", data => { if (int.TryParse(data, out int at)) asked.Remove(at); });
            SharedWorld.OnEvent("mine_lift", data => { if (Two(data, out int to, out _)) Run(to); });
            SharedWorld.OnEvent("mine_bell", data => { if (float.TryParse(data, NumberStyles.Float, CultureInfo.InvariantCulture, out float left)) Toll(left); });
            SharedWorld.OnEvent("mine_up", _ => ComeUp());
            SharedWorld.OnEvent("mine", data =>
            {
                var t = data.Split(' ', 4);
                if (t.Length != 4 || !Two(data, out int at, out int to) || !float.TryParse(t[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float gone)) return;
                if (plan.Unpack(t[3])) Changed();
                PutLift(at, to, gone);
            });
            InitFolk();
            w.AfterStart(() => { plan.Renew(Today); });
        }

        static bool Two(string s, out int a, out int b)
        {
            a = b = 0;
            var t = (s ?? "").Split(' ');
            return t.Length >= 2 && int.TryParse(t[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out a) && int.TryParse(t[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out b);
        }

        // ---------------------------------------------------------------- the shared rock

        public JsonNode Save() => plan == null ? null : new JsonObject { ["v"] = 1, ["rock"] = plan.Pack() };
        public void Load(JsonNode data)
        {
            if (plan == null) return;
            if (!plan.Unpack((string)data?["rock"])) plan.Renew(Today);
            Changed();
            PutLift(0, 0, 0f);
            NewFolk();
        }
        public void NewGame()
        {
            if (plan == null) return;
            plan.Renew(Today);
            Changed();
            PutLift(0, 0, 0f);
            NewFolk();
        }

        readonly HashSet<int> known = new();

        /// <summary>The game that keeps the shared world: the rock closes at six, once nobody is down there (whoever is hears the bell, and is
        /// brought up when it has rung); a newcomer hears of all of it.</summary>
        void Keep(float dt)
        {
            bool tell = false;
            if (plan.Epoch != Today)
            {
                if (!AnyoneIn && !Running) { plan.Renew(Today); Changed(); tell = true; }
                else if (AnyoneIn && closeIn < 0f)
                {
                    SharedWorld.Tell(null, "mine_bell", Notice.ToString(CultureInfo.InvariantCulture));
                    Toll(Notice);
                }
                else if (AnyoneIn && closeIn == 0f && (again -= dt) <= 0f)
                {
                    // (said again to whoever is still there: one who came down meanwhile, one whose game did not hear it)
                    again = 3f;
                    SharedWorld.Tell(null, "mine_up", "");
                    ComeUp();
                }
            }
            else if (closeIn >= 0f) { closeIn = -1f; tell = true; }
            foreach (var o in SharedWorld.Others) if (known.Add(o.NetId)) tell = true;
            SharedWorld.KeepPresent(known);
            if (tell) SharedWorld.Tell(null, "mine", FormattableString.Invariant($"{liftAt} {liftTo} {liftT:0.00} {plan.Pack()}"));
        }

        // ---- the bell at six

        /// <summary>How long the bell gives whoever is below, seconds.</summary>
        const float Notice = 30f;
        /// <summary>The mine is about to close: in so many seconds (0: any moment now), -1: it is not.</summary>
        float closeIn = -1f;
        float again;
        public bool Closing => closeIn >= 0f;

        void Toll(float left)
        {
            closeIn = Math.Max(0f, left); again = 0f;
            strokes = 4; strokeIn = 0f;
            if (PlayerIn) world.Toast(Loc.T("The bell! The mountain is about to close. In half a minute everybody is hauled up."));
        }

        int strokes;
        float strokeIn;

        /// <summary>The bell while it rings: four strokes at first, four more for the last ten seconds.</summary>
        void StepBell(float dt)
        {
            if (closeIn > 0f)
            {
                float was = closeIn;
                closeIn = Math.Max(0f, closeIn - dt);
                if (was > 10f && closeIn <= 10f)
                {
                    strokes = 4; strokeIn = 0f;
                    if (PlayerIn) world.Toast(Loc.T("Ten more seconds, says the bell."));
                }
            }
            if (strokes <= 0 || (strokeIn -= dt) > 0f) return;
            strokes--; strokeIn = 0.9f;
            // (rung up in the yard, and heard all through the mine)
            if (PlayerIn) Chime(Local(world.Player.GlobalPosition) + new Vector3(0f, 3f, -2f));
            else if (halls.PlayerIn) Chime(new Vector3(MP.LiftX, 1.5f, MP.LiftZ + 3f));
        }

        /// <summary>The bell has rung: this game's player is up in the yard, wherever in the mine they were. Who is on the way up in the lift gets there.</summary>
        void ComeUp()
        {
            if (!PlayerIn || riding && liftTo == 0) return;
            HopOut();
            Board(false);
            int n = Math.Abs(SharedWorld.MyId) % 9;
            Stand(0, -2.9f + n / 3 * 0.9f, (n % 3 - 1) * 1.1f);
            PlayerIn = false;
            world.Toast(Loc.T("The dwarves have hauled you up. The rock has closed, with new gems in it."));
        }

        /// <summary>The whole of the rock is another: all of it is made anew.</summary>
        void Changed()
        {
            closeIn = -1f;
            asked.Clear(); hits.Clear(); target = -1;
            if (chunks == null) return;
            foreach (var c in chunks) c.Loose = c.Dirty = true;
            laidAnew = true;
        }

        // ---------------------------------------------------------------- building it

        sealed class Chunk { public MeshInstance3D Node; public StaticBody3D Body; public CollisionShape3D Shape; public bool Loose = true, Dirty = true; }
        Chunk[] chunks;
        sealed class Part { public string Name; public Action<MeshBuilder> Shape; public Vector3[] Solid; public MeshBuilder Mesh; public StaticBody3D Body; public bool Put; }
        Part[] parts;
        Task making;
        volatile bool solidMade, meshesMade;
        StaticBody3D shaftBody;
        /// <summary>What is made with them and hung where it goes, a mesh a frame: the lift's pieces, what is first wanted below.</summary>
        sealed class Ahead { public Action<MeshBuilder> Shape; public Action<Mesh> To; public MeshBuilder Mesh; }
        readonly List<Ahead> ahead = new();
        int aheadPut;
        Vector3[] cageSolid;
        CollisionShape3D cageShape;
        /// <summary>One can stand on all of it; so much as is drawn is there.</summary>
        public bool Solid { get; private set; }
        public bool Built { get; private set; }

        void Begin()
        {
            if (parts != null) return;
            parts = new Part[] { new() { Name = "Shaft", Shape = HoldMeshes.Shaft }, new() { Name = "Station", Shape = HoldMeshes.Station }, new() { Name = "Galleries", Shape = HoldMeshes.Galleries } };
            chunks = Enumerable.Range(0, MineRock.Chunks).Select(_ => new Chunk()).ToArray();
            BuildLift();
            var (all, more) = (parts, ahead.ToArray());
            bool seen = !unseen;
            making = Task.Run(() =>
            {
                foreach (var p in all) p.Solid = HoldMeshes.Solid(p.Shape);
                cageSolid = HoldMeshes.Solid(HoldMeshes.Cage);
                solidMade = true;
                if (seen)
                {
                    // (the lift first: it stands in the city's yard)
                    foreach (var p in more) p.Mesh = HoldMeshes.CityPart(p.Shape);
                    Parallel.ForEach(all, p => p.Mesh = HoldMeshes.CityPart(p.Shape));
                }
                meshesMade = true;
            });
        }

        static StaticBody3D Block(string name, uint layer) => new() { Name = name, CollisionLayer = layer, CollisionMask = 0 };

        /// <summary>What one stands on, a piece at a time; all: now (somebody is down there already). Is it all there?</summary>
        bool MakeSolid(bool all)
        {
            if (!solidMade)
            {
                if (!all) return false;
                while (!solidMade) { if (making.IsFaulted) { GD.PushError("the mine: " + making.Exception); return false; } System.Threading.Thread.Sleep(1); }
            }
            if (cageShape.Shape == null) { cageShape.Shape = new ConcavePolygonShape3D { Data = cageSolid, BackfaceCollision = true }; cageSolid = null; }
            foreach (var p in parts)
            {
                if (p.Body != null) continue;
                p.Body = Block(p.Name, Terrain.LayerWorld);
                p.Body.AddChild(new CollisionShape3D { Shape = World.Solids.Of(p.Solid), Transform = city });
                p.Solid = null;
                AddChild(p.Body);
                if (p.Name == "Shaft") shaftBody = p.Body;
                if (!all) return false;
            }
            int n = 0;
            for (int i = 0; i < chunks.Length; i++)
            {
                if (!chunks[i].Loose) continue;
                Fasten(i);
                if (!all && ++n >= 6) return false;
            }
            return Solid = true;
        }

        /// <summary>What one bumps into of a chunk, as it is now.</summary>
        void Fasten(int i)
        {
            var c = chunks[i];
            c.Loose = false;
            var faces = MineRock.Faces(plan, i);
            if (faces.Length == 0) { if (c.Shape != null) c.Shape.Disabled = true; return; }
            if (c.Body == null)
            {
                c.Body = Block("Rock" + i, Terrain.LayerWorld);
                c.Body.AddChild(c.Shape = new CollisionShape3D { Transform = city });
                AddChild(c.Body);
            }
            c.Shape.Shape = new ConcavePolygonShape3D { Data = faces, BackfaceCollision = true };
            c.Shape.Disabled = false;
        }

        Task<List<(int Chunk, MeshBuilder Mesh)>> shaping;
        List<(int Chunk, MeshBuilder Mesh)> shaped;

        /// <summary>The look of the rock: whatever changed is made anew off the main thread, from a copy of how it is now, and put in at once
        /// (a few a frame while all of it is new).</summary>
        void Shape()
        {
            if (shaping is { IsCompleted: true })
            {
                if (shaping.IsFaulted) GD.PushError("the mine: " + shaping.Exception); else shaped = shaping.Result;
                shaping = null;
            }
            if (shaped != null)
            {
                int most = shaped.Count > 12 ? 3 : shaped.Count;
                long from = System.Diagnostics.Stopwatch.GetTimestamp();
                for (int k = 0; k < most; k++)
                {
                    if (most == 3 && k > 0 && System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds > 2.5) break;
                    var (i, mesh) = shaped[^1];
                    shaped.RemoveAt(shaped.Count - 1);
                    var c = chunks[i];
                    if (mesh == null) { if (c.Node != null) c.Node.Mesh = null; continue; }
                    if (c.Node == null) below.AddChild(c.Node = new MeshInstance3D { Name = "Rock" + i, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                    c.Node.Mesh = mesh.ToMesh(new ArrayMesh());
                }
                if (shaped.Count == 0) shaped = null; else return;
            }
            if (shaping != null) return;
            List<int> dirty = null;
            for (int i = 0; i < chunks.Length; i++) if (chunks[i].Dirty) { chunks[i].Dirty = false; (dirty ??= new()).Add(i); }
            if (dirty == null) { Built = aheadPut == ahead.Count && parts.All(p => p.Put); return; }
            var now = new MP(plan);
            shaping = Task.Run(() =>
            {
                var made = new (int, MeshBuilder)[dirty.Count];
                Parallel.For(0, dirty.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, System.Environment.ProcessorCount / 2) }, k => made[k] = (dirty[k], MineRock.Shape(now, dirty[k])?.Prepare()));
                return made.ToList();
            });
        }

        readonly List<(OmniLight3D Light, float Energy, float Beat)> lamps = new();

        /// <summary>Hangs a part or a piece, if one is ready. Did it?</summary>
        bool PutParts()
        {
            if (!meshesMade || unseen) return false;
            if (aheadPut < ahead.Count)
            {
                var a = ahead[aheadPut++];
                a.To(a.Mesh.ToMesh());
                a.Mesh = null;
                return true;
            }
            foreach (var p in parts)
            {
                if (p.Put) continue;
                p.Put = true;
                below.AddChild(new MeshInstance3D { Name = p.Name, Mesh = p.Mesh.ToMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                p.Mesh = null;
                if (p.Name == "Galleries")
                    foreach (var l in HoldMeshes.MineLights())
                    {
                        if (l.Rich && GraphicsFeature.Started.PlainShapes) continue;
                        var o = new OmniLight3D { Position = l.At, LightColor = Palette.Hex(l.Hex), LightEnergy = l.Energy, OmniRange = l.Range, ShadowEnabled = false, LightSpecular = 0.4f, DistanceFadeEnabled = true, DistanceFadeBegin = 45f, DistanceFadeLength = 12f };
                        below.AddChild(o);
                        lamps.Add((o, l.Energy, lamps.Count * 1.7f));
                    }
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- every frame

        public void Tick(double delta)
        {
            if (plan == null || world.Player == null) return;
            float dt = (float)Math.Min(delta, 0.1);
            var here = Local(world.Player.Here);
            PlayerIn = !SharedWorld.LocalAbsent && halls.PlayerIn && here.Y < -1f && MP.Holds(here.X, here.Y, here.Z, 1f);
            // (who stands in the cage while it is up is in nobody's way)
            AnyoneIn = PlayerIn;
            if (!AnyoneIn) foreach (var o in SharedWorld.Others) { var q = Local(o.Ground); if (q.Y < -1f && MP.Holds(q.X, q.Y, q.Z, 1f)) { AnyoneIn = true; break; } }
            StepBell(dt);
            if (!SharedWorld.Follower) Keep(dt);
            if (halls.PlayerIn && halls.Solid) Begin();
            StepLift(dt);
            if (parts == null) return;
            if (!Solid || PlayerIn || chunksLoose) { MakeSolid(PlayerIn); }
            var eye = world.Cam?.Camera?.GlobalPosition ?? world.Player.GlobalPosition;
            var e = Local(eye);
            bool deep = halls.CameraDeep;
            halls.Below = deep && e.Y < -4f;
            float dark = deep ? 1f - World.Noise.Smooth(-13f, -2f, e.Y) : 0f;
            world.Time.Mine = dark;
            bool seen = halls.Posing || deep && (e.Y < -1.5f || new Vector2(e.X - MP.LiftX, e.Z - MP.LiftZ).Length() < 26f);
            if (below.Visible != seen) below.Visible = seen;
            if (yard.Visible != (deep || halls.Posing)) yard.Visible = deep || halls.Posing;
            if (!unseen)
            {
                // (one or the other: each is a few meshes)
                if (!PutParts()) Shape();
                float t = (float)FilmFeature.Seconds;
                if (seen) foreach (var (l, energy, beat) in lamps) l.LightEnergy = energy * (0.96f + 0.03f * Mathf.Sin(t * 6.1f + beat) + 0.025f * Mathf.Sin(t * 10.7f + beat * 3f));
            }
            else Built = Solid;
            StepFolk(dt);
            if (PlayerIn && Solid) Rescue(here);
            StepRails(dt, here);
            StepDigging(dt, here);
            StepGear(dt);
        }
        /// <summary>Some of the rock has changed under nobody's feet: put right a few chunks a frame.</summary>
        bool chunksLoose { get { foreach (var c in chunks) if (c.Loose) return true; return false; } }

        /// <summary>Nobody stays where there is no room for them: a game loaded in rock that has closed since, in the shaft with the lift away.</summary>
        void Rescue(Vector3 p)
        {
            if (world.Player.Carried != null || world.Player.Fainted) return;
            bool shaft = Mathf.Abs(p.X - MP.LiftX) < MP.ShaftHalf + 0.1f && Mathf.Abs(p.Z - MP.LiftZ) < MP.ShaftHalf + 0.1f;
            // (with the cage standing there one is on its threshold or in it: that is how one walks in)
            if (shaft && Mathf.Abs(p.Y - CageY) > 1.6f) { Stand(p.Y > MP.StationY + 4f ? 0 : 1); return; }
            if (p.Z > MP.Z0 + 0.05f)
            {
                var (i, j, k) = MP.CellAt(p.X, p.Y + 0.7f, p.Z);
                if (MP.Inside(i, j, k) && !plan.Air(i, j, k) || p.Y < MP.Y0 - 1f) Stand(1);
            }
            else if (p.Y < MP.StationY - 1.2f) Stand(1);
        }

        /// <summary>Puts the player before the lift: up in the yard (0), down in the station (1).</summary>
        void Stand(int end, float z = -2.9f, float aside = 0f)
        {
            float into = halls.Plan.Yaw + Mathf.Pi;
            world.Player.Teleport(At(MP.LiftX + aside, end == 0 ? 0.15f : MP.StationY + 0.15f, z), into);
            world.Cam.Yaw = into; world.Cam.Snap();
        }

        public override void _ExitTree() { if (current == this) current = null; }
    }
}
