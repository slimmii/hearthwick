// The rock along the streets of the halls: the homes in it (ordinary lots, asleep until now: Building/LotNode.Rock.cs) are woken
// one after the other once the city stands, their meshes made off the main thread; the faces between them (RockFace) are made
// anew whenever a stretch of rock is carved or given back.
// Whoever walks into a home, or builds in one, looks down into it: what lies over it on its side of the hall (the streets of the
// terraces above, their homes and rock) is taken away, and the mountain round its rooms is cut level with their ceilings
// (HoldMeshes.Cut). All of it is each game's own picture.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Dwarves.Model;
using Hearthwick.SeaLife;
using Hearthwick.World;
using HP = Hearthwick.Dwarves.Model.HallsPlan;

namespace Hearthwick.Dwarves
{
    public sealed partial class HallsFeature
    {
        const float T = WorldLayout.Tile;
        LotsFeature lots;
        /// <summary>The lots of the halls: the dwarves' own homes and what players carved out.</summary>
        public IEnumerable<LotNode> Rooms => (lots ??= world.Feature<LotsFeature>())?.Lots.Where(l => l.Rock) ?? Enumerable.Empty<LotNode>();

        // ---------------------------------------------------------------- waking them

        sealed class Waking { public LotNode Lot; public int Revision; public Task<BuildingMeshes> Made; public bool Finished; }
        float wakeIn;
        readonly List<Waking> waking = new();
        /// <summary>Where a home still sleeps there is only rock: nobody falls into the hollow.</summary>
        readonly Dictionary<LotNode, StaticBody3D> plugs = new();
        /// <summary>The materials their meshes ask for, made one a frame before the first of them is begun (they are the main thread's to make).</summary>
        readonly Queue<string> patterns = new(new[] { "ashlar", "slabs", "planks", "stone", "boards", "weave", "quilt", "brick", "cobble" });
        bool homesUp;
        /// <summary>Are all homes there?</summary>
        public bool HomesUp => homesUp;

        void InitHomes() { }

        void NewHomes()
        {
            if (laid != null) Uncover();
            laid = null;
        }

        void WakeHomes(Vector3 here, float dt)
        {
            if (!unseen && patterns.Count > 0) { Mat.Pattern(patterns.Dequeue()); return; }
            // one a frame is put up, its meshes one a frame before that; with time between them while nobody is in there yet
            wakeIn -= dt;
            for (int i = 0; i < waking.Count; i++)
            {
                var w = waking[i];
                if (!w.Made.IsCompleted) continue;
                if (!w.Made.IsFaulted && !w.Finished) { w.Finished = w.Made.Result.FinishNext(); break; }
                if (wakeIn > 0f) continue;
                wakeIn = PlayerIn ? 0.06f : 0.2f;
                waking.RemoveAt(i);
                if (!IsInstanceValid(w.Lot) || !w.Lot.Asleep) break;
                if (w.Made.IsFaulted) { GD.PushError($"[halls] {w.Lot.Site.Id}: {w.Made.Exception}"); Wake(w.Lot, null); break; }
                // (changed while it was being made: once more)
                if (w.Lot.Revision == w.Revision) Wake(w.Lot, w.Made.Result);
                break;
            }
            if (waking.Count >= 2) return;
            LotNode next = null;
            float best = float.MaxValue;
            bool any = false;
            foreach (var l in Rooms)
            {
                if (!l.Asleep || Digs(l)) continue;
                any = true;
                if (waking.Exists(w => w.Lot == l)) continue;
                float d = l.CenterWorld.DistanceSquaredTo(here);
                if (d < best) { best = d; next = l; }
            }
            homesUp = !any;
            if (next == null) return;
            var model = next.Model;
            // (a mesh a frame, or the card has a whole home of them to take in at once; who is in there already wants to see them)
            bool hurry = PlayerIn && !Laid && best < 12f * 12f;
            waking.Add(new Waking { Lot = next, Revision = next.Revision, Made = Task.Run(() => BuildingMesher.Begin(model, false).Prepare(gently: !hurry)) });
        }

        void Wake(LotNode l, BuildingMeshes made)
        {
            l.Wake(made);
            if (plugs.Remove(l, out var plug)) plug.QueueFree();
            if (laid != null) Uncover();   // (it may lie over the one laid open)
        }

        /// <summary>What one walks on and into along the streets is there at once (somebody is in the halls or about to come in).</summary>
        IEnumerable<bool> SolidHomes()
        {
            foreach (var l in Rooms.ToList()) if (IsInstanceValid(l) && l.Asleep) { Plug(l); yield return true; }
            while (StepFaces()) yield return true;
            while (System.Array.Exists(faces, f => f.Making != null)) yield return StepFaces();
        }

        void Plug(LotNode l)
        {
            // (whoever is in one, a game loaded in there, finds it as it is)
            if (l.WorldToLocal(world.Player.Here) is var p && p.X > -0.5f && p.X < l.Site.Width * T + 0.5f && p.Z > -0.5f && p.Z < l.Site.Depth * T + 0.5f && p.Y > -1f && p.Y < HP.Rise) { l.Wake(); return; }
            var body = new StaticBody3D { Name = "Plug", CollisionLayer = Terrain.LayerWorld, CollisionMask = 0, Transform = l.Transform };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(l.Site.Width * T, HP.Rise, l.Site.Depth * T) }, Position = new Vector3(l.Site.Width * T * 0.5f, HP.Rise * 0.5f, l.Site.Depth * T * 0.5f) });
            AddChild(body);
            plugs[l] = body;
        }

        // ---------------------------------------------------------------- the rock between them

        sealed class Face
        {
            public int Side, Terrace;
            public string Key;
            public MeshInstance3D Node;
            public StaticBody3D Body;
            public Task<(Vector3[] Solid, MeshBuilder Mesh)> Making;
        }
        Face[] faces;

        /// <summary>The stretches of a face that are carved, along the hall.</summary>
        List<(float A, float B)> Carved(int side, int terrace)
        {
            var l = new List<(float A, float B)>();
            foreach (var r in Rooms)
                if (!Digs(r) && Plan.Find(r.Site, out int s, out int t, out int along) && s == side && t == terrace) l.Add((HP.BayZ + along * T, HP.BayZ + (along + r.Site.Width) * T));
            l.Sort();
            return l;
        }

        /// <summary>What a face is drawn as: the bare rock where nothing is carved, the wall behind the stairs.</summary>
        Action<MeshBuilder> Shape(int side, int terrace, List<(float A, float B)> carved)
        {
            float stair = terrace < HP.FlightBay.Length ? HP.BayZ + HP.FlightBay[terrace] * HP.BayW : float.NaN;
            var gone = new List<(float A, float B)>(carved);
            if (!float.IsNaN(stair)) gone.Add((stair, stair + HP.BayW));
            gone.Sort();
            return b =>
            {
                float at = HP.BayZ - 2f;
                foreach (var (a, c) in gone) { if (a - at > 0.05f) HoldMeshes.RockFace(b, side, terrace, at, a, true); at = Mathf.Max(at, c); }
                if (HP.BaysEnd + 4f - at > 0.05f) HoldMeshes.RockFace(b, side, terrace, at, HP.BaysEnd + 4f, true);
                if (!float.IsNaN(stair)) HoldMeshes.StairWall(b, side, terrace, stair, stair + HP.BayW);
            };
        }

        /// <summary>Makes one of them anew, or puts in one that was made. Was there anything to do?</summary>
        bool StepFaces()
        {
            faces ??= (from s in new[] { -1, 1 } from t in Enumerable.Range(0, HP.Terraces) select new Face { Side = s, Terrace = t }).ToArray();
            foreach (var f in faces)
            {
                if (f.Making is { IsCompleted: true } made)
                {
                    f.Making = null;
                    if (made.IsFaulted) GD.PushError("[halls] " + made.Exception);
                    else
                    {
                        if (f.Body == null) { f.Body = Block(f.Terrace); AddChild(f.Body); if (laid != null) Uncover(); }
                        foreach (var ch in f.Body.GetChildren()) ch.QueueFree();
                        f.Body.AddChild(new CollisionShape3D { Shape = World.Solids.Of(made.Result.Solid), Transform = City });
                        if (made.Result.Mesh is not { IsEmpty: false } b) return true;
                        if (f.Node == null) { f.Node = new MeshInstance3D { Name = $"Rock{f.Terrace}{(f.Side < 0 ? "L" : "R")}", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; deep.AddChild(f.Node); if (laid != null) Uncover(); }
                        f.Node.Mesh = b.ToMesh();
                        return true;
                    }
                }
                var carved = Carved(f.Side, f.Terrace);
                string key = string.Join(" ", carved.Select(c => $"{c.A:0.0}-{c.B:0.0}"));
                if (key == f.Key || f.Making != null) continue;
                f.Key = key;
                var shape = Shape(f.Side, f.Terrace, carved);
                bool seen = !unseen;
                f.Making = Task.Run(() => (HoldMeshes.Solid(shape), seen ? HoldMeshes.CityPart(shape) : null));
                return true;
            }
            return false;
        }

        static StaticBody3D Block(int terrace) => new() { Name = "Terrace" + terrace, CollisionLayer = Terrain.LayerWorld, CollisionMask = 0 };

        // ---------------------------------------------------------------- looking down into one

        LotNode laid;
        int laidLevel, laidRevision;
        MeshInstance3D cut;

        /// <summary>Is a home laid open (the camera may then be in the rock)?</summary>
        public bool Laid => laid != null || street != null && open == street;

        (int Side, int Terrace)? street, open;
        /// <summary>Lays a whole street open to mark out rock along it (Building/PlotController.Halls.cs); null: no longer.</summary>
        public void Lay((int Side, int Terrace)? s) { street = s; StepLaid(); }

        /// <summary>Is what stands at a point of the streets taken away with them (over a home or a street laid open)?</summary>
        public bool TakenAway(Vector3 p)
        {
            if (!Laid) return false;
            var (x, _) = Plan.Local(p.X, p.Z);
            return MathF.Sign(x) == over.Side && Mathf.Abs(x) > HP.Face(over.Terrace) && p.Y - Plan.Floor > HP.Street(over.Terrace) + HP.Rise - 1.5f;
        }
        (int Side, int Terrace) over;

        void StepLaid()
        {
            LotNode now = null;
            foreach (var l in Rooms) if (l.Laid) { now = l; break; }
            int level = now?.ShownLevel ?? 0;
            var row = now == null ? street : null;
            if (now == laid && row == open && (now == null || level == laidLevel && now.Revision == laidRevision)) return;
            Uncover();
            laid = now; laidLevel = level; laidRevision = now?.Revision ?? 0; open = row;
            int side, terrace;
            if (row is (int rs, int rt)) (side, terrace) = (rs, rt);
            else if (now == null || !Plan.Find(now.Site, out side, out terrace, out _)) return;
            over = (side, terrace);
            foreach (var (node, body, s, t) in storeys) if (s == side && t > terrace) Take(node, body);
            foreach (var f in faces ?? Array.Empty<Face>()) if (f.Side == side && f.Terrace >= terrace) Take(f.Node, f.Body);
            foreach (var l in Rooms) if (l != now && Plan.Find(l.Site, out int s, out int t, out _) && s == side && t >= terrace) l.Ghost(true);
            if (unseen) return;
            var b = HoldMeshes.City();
            HoldMeshes.Cut(b, Plan, side, terrace, now?.Site, now?.Model, level);
            if (cut == null) { cut = new MeshInstance3D { Name = "Cut", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; deep.AddChild(cut); }
            cut.Mesh = b.ToMesh();
            cut.Visible = true;
        }

        readonly List<(Node3D Node, StaticBody3D Body)> taken = new();
        void Take(Node3D node, StaticBody3D body)
        {
            if (node != null) node.Visible = false;
            if (body != null) body.CollisionLayer = Terrain.LayerHidden;   // (one still stands on it; the camera goes through)
            taken.Add((node, body));
        }

        void Uncover()
        {
            foreach (var (node, body) in taken) { if (node != null) node.Visible = true; if (body != null) body.CollisionLayer = Terrain.LayerWorld; }
            taken.Clear();
            foreach (var l in Rooms) l.Ghost(false);
            if (cut != null) cut.Visible = false;
            laid = null; open = null;
        }

        // ---------------------------------------------------------------- the dwarves at it

        sealed class Digging { public LotNode Lot; public float Left; public Node3D Site; public AudioStreamPlayer3D Sound; }
        readonly List<Digging> digs = new();
        /// <summary>So long the dwarves take over a home (seconds).</summary>
        const float DigTime = 14f;
        static Task<AudioStreamWav> picks;

        public bool Digs(LotNode l) { foreach (var d in digs) if (d.Lot == l) return true; return false; }

        /// <summary>A stretch of rock was just claimed: until it is hollowed out it stands there as it was, dust and splinters flying off
        /// it, the spoil heaping up before it. Only where somebody sees it; a plot of a loaded world is long done.</summary>
        public void Dig(LotNode l)
        {
            if (!Solid || unseen || !CameraDeep || Digs(l)) return;
            var site = new Node3D { Name = "Dig", Transform = l.Transform };
            float w = l.Site.Width * T;
            deep.GetParent().AddChild(site);
            for (int k = 0; k < 3; k++)
            {
                var at = new Vector3(w * (0.2f + 0.3f * k), 1.4f + 0.5f * (k % 2), -0.5f);
                site.AddChild(new CpuParticles3D
                {
                    Position = at, Amount = 14, Lifetime = 0.9f, Explosiveness = 0.55f, Randomness = 0.6f, Mesh = Chip, Direction = new Vector3(0f, 0.5f, -1f), Spread = 40f, InitialVelocityMin = 1.6f, InitialVelocityMax = 4.2f,
                    Gravity = new Vector3(0f, -9.8f, 0f), ScaleAmountMin = 0.4f, ScaleAmountMax = 1.3f, AngularVelocityMin = -400f, AngularVelocityMax = 400f, EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(w * 0.12f, 1f, 0.2f),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
                site.AddChild(Dust(at, new Vector3(w * 0.15f, 1f, 0.3f), 10, false));
            }
            var b = HoldMeshes.City();
            HoldMeshes.Spoil(b, w, l.Site.Width * 7 + l.Site.Depth);
            var heap = new MeshInstance3D { Name = "Heap", Mesh = b.ToMesh(), Scale = new Vector3(1f, 0.05f, 1f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            site.AddChild(heap);
            digs.Add(new Digging { Lot = l, Left = DigTime, Site = site });
        }

        static Mesh chip;
        internal static Mesh Chip { get { if (chip == null) { var b = HoldMeshes.City(); b.Lump(Vector3.Zero, new Vector3(0.09f, 0.07f, 0.08f), Palette.Hex("#8d8179"), 3, 0, 0.3f); chip = b.ToMesh(); } return chip; } }

        static StandardMaterial3D dust;
        internal static CpuParticles3D Dust(Vector3 at, Vector3 box, int n, bool once)
        {
            dust ??= new StandardMaterial3D
            {
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, VertexColorUseAsAlbedo = true,
                // (or what has not flown up yet, which has no size, would be drawn at its full one: a black disc)
                BillboardKeepScale = true,
                AlbedoTexture = new GradientTexture2D { Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(0.5f, 0f), Gradient = new Gradient { Colors = new[] { new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0f) }, Offsets = new[] { 0f, 1f } } },
            };
            return new CpuParticles3D
            {
                Position = at, Amount = n, Lifetime = 2.2f, OneShot = once, Explosiveness = once ? 0.9f : 0.1f, Mesh = new QuadMesh { Size = new Vector2(1.6f, 1.6f), Material = dust }, Direction = new Vector3(0f, 0.6f, -1f), Spread = 50f,
                InitialVelocityMin = 0.4f, InitialVelocityMax = 1.4f, Gravity = new Vector3(0f, 0.15f, 0f), ScaleAmountMin = 0.7f, ScaleAmountMax = 1.6f, EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = box,
                ColorRamp = new Gradient { Colors = new[] { new Color(0.24f, 0.19f, 0.17f, 0f), new Color(0.24f, 0.19f, 0.17f, once ? 0.7f : 0.4f), new Color(0.2f, 0.16f, 0.15f, 0f) }, Offsets = new[] { 0f, 0.2f, 1f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
        }

        void StepDigs(float dt)
        {
            for (int i = digs.Count - 1; i >= 0; i--)
            {
                var d = digs[i];
                if (!IsInstanceValid(d.Lot)) { d.Site.QueueFree(); digs.RemoveAt(i); continue; }
                if (d.Sound == null && SeaSound.Get(ref picks, HoldSounds.RenderPicks) is { } made)
                {
                    d.Site.AddChild(d.Sound = new AudioStreamPlayer3D { Stream = SeaSound.Looped(made), Position = new Vector3(d.Lot.Site.Width * T * 0.5f, 1.5f, 0f), UnitSize = 7f, MaxDistance = 70f });
                    d.Sound.Play();
                }
                d.Site.GetNode<Node3D>("Heap").Scale = new Vector3(1f, Mathf.Clamp(1f - d.Left / DigTime, 0.05f, 1f), 1f);
                if ((d.Left -= dt) > 0f) continue;
                DoneDigging(d.Lot, true);
            }
        }

        /// <summary>It is hollowed out: the front stands there in a cloud of dust. tell: say so (not to who goes in to build at once).</summary>
        public void DoneDigging(LotNode l, bool tell = false)
        {
            int i = digs.FindIndex(d => d.Lot == l);
            if (i < 0) { if (Solid && l.Asleep) Wake(l, null); return; }
            var site = digs[i].Site;
            digs.RemoveAt(i);
            site.QueueFree();
            Wake(l, null);
            float w = l.Site.Width * T;
            var puff = Dust(l.LocalToWorld(new Vector3(w * 0.5f, 2.5f, -0.6f)), new Vector3(w * 0.5f, 2.4f, 0.6f), 46, true);
            puff.Basis = l.Transform.Basis;
            AddChild(puff);
            puff.Position = l.LocalToWorld(new Vector3(w * 0.5f, 2.5f, -0.6f));
            puff.Emitting = true;
            puff.Finished += puff.QueueFree;
            if (tell && world.Mode == GameMode.Play) world.Toast(Loc.F("{0} is carved out: press E at its tablet to furnish it.", l.Site.Name));
        }

        void StepHomes(float dt, Vector3 here, Vector3 eye)
        {
            if ((lots ??= world.Feature<LotsFeature>()) == null) return;
            lots.StepHalls = PlayerIn;
            if (lots.Halls.Visible != (Shown || Posing)) lots.Halls.Visible = Shown || Posing;
            if (!Solid) return;
            if (Built || PlayerIn) WakeHomes(here, dt);
            StepDigs(dt);
            StepFaces();
            StepLaid();
        }

        void HomesJson(JsonObject s)
        {
            s["homes"] = Rooms.Count(); s["asleep"] = Rooms.Count(l => l.Asleep); s["laid_open"] = laid?.Site.Id;
        }
    }
}
