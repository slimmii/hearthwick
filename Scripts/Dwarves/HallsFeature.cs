// The Halls of Emberhold: the dwarves' city in the mountain behind their gate (where it lies and what stands where:
// Model/HallsPlan.cs; its meshes: HoldMeshes.Halls.cs; its homes, plots and people: HallsFeature.Homes.cs).
//
// It costs the world outside nothing: none of it is built before somebody comes near the gate (Near), then it is made off
// the main thread and put in a part a frame; and while the camera is outside nothing of it is drawn, lit or stepped but what
// can be seen through the open gate (the passage and the round hall; the way turns there, so the great hall is never in
// sight). The other way round the whole valley is taken away while the camera is in the city (Outside): its ground,
// forests, sea, clouds and the sun with its shadows.
//
// Where the camera is decides about the look (World/DayNight.cs: Halls), where the player is about everything else. Nothing of the
// halls themselves is sent or saved; the gate is HoldGate's.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Campfire;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Dwarves.Model;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.SeaLife;
using Hearthwick.UI;
using Hearthwick.World;
using HP = Hearthwick.Dwarves.Model.HallsPlan;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Dwarves
{
    [GameFeature("halls", 349)]
    public sealed partial class HallsFeature : Node3D, IGameFeature, IMapMarks, IMcpState
    {
        /// <summary>So near the gate the city is begun with; so near it what lies right behind it is drawn while it is open.</summary>
        const float Near = 85f, Glimpse = 120f;

        GameWorld world;
        bool unseen;
        Node3D front, deep;

        public HallsPlan Plan { get; private set; }
        HoldGate Gate => world.Feature<DwarfHoldFeature>()?.Gate;
        JournalFeature Journal => world.Feature<JournalFeature>();
        /// <summary>Has this player been down in the great hall?</summary>
        public bool Been => Journal?.Book.Has(JournalFeature.Place, JournalBook.HallsId) ?? false;

        /// <summary>Is the camera in the halls (from the leaves of the gate on), and is it past the bend, in the city?</summary>
        public bool CameraIn { get; private set; }
        public bool CameraDeep { get; private set; }
        /// <summary>The camera is down in the mine (MineFeature): nothing of the city over it is drawn. Is the city?</summary>
        public bool Below;
        /// <summary>The player is on their way in the mine's lift: the camera may be in the rock.</summary>
        public bool Riding;
        public bool Shown => CameraDeep && !Below;
        /// <summary>Is this game's player in the halls? Is any player (what the authority steps the people for)?</summary>
        public bool PlayerIn { get; private set; }
        public bool AnyoneIn { get; private set; }

        public void Init(GameWorld w)
        {
            world = w;
            unseen = DisplayServer.GetName() == "headless" && !Core.Args.Has("build-unseen");     // (that builds it all the same: to check its meshes)
            Plan = HP.Get(w.HF);
            if (Plan == null) return;
            CookingFires();
            front = new Node3D { Name = "Front", Visible = false };
            AddChild(front);
            deep = new Node3D { Name = "Deep", Visible = false, Transform = City };
            AddChild(deep);
            // (what makes meshes off the main thread finds the materials made)
            _ = Mat.Toon; _ = Mat.NightGlow; _ = Mat.Emissive; _ = Mat.Fire;
            w.AfterStart(() => { if (Gate is { } g) g.Ready = () => Solid; });
            InitHomes();
        }

        /// <summary>The city's frame in the world.</summary>
        public Transform3D City => new(new Basis(Vector3.Up, Plan.Yaw), new Vector3(Plan.At.X, Plan.Floor, Plan.At.Z));
        Transform3D HoldFrame => new(new Basis(Vector3.Up, Plan.Hold.Yaw), new Vector3(Plan.Hold.At.X, Plan.Hold.Ground, Plan.Hold.At.Z));
        /// <summary>A point of the city's frame in the world.</summary>
        public Vector3 At(float x, float y, float z) => City * new Vector3(x, y, z);
        public bool In(Vector3 p, float margin = 0f) => Plan != null && Plan.Holds(p.X, p.Y + 0.3f, p.Z, margin);

        // ---------------------------------------------------------------- building it

        /// <summary>A part being made: its mesh, and what one bumps into of it (null: nothing).</summary>
        sealed class Work
        {
            public string Name;
            public Node3D To;
            public Action<MeshBuilder> Shape;
            public bool Faces = true;
            public HoldMeshes.HallsThing Thing;
            public int Side, Terrace = -1;
            public MeshBuilder Mesh;
            public Vector3[] Solid;
            public StaticBody3D Body;
            public bool Done, Put;
        }

        List<Work> works;
        Task making;
        CancellationTokenSource stop;
        int put;
        System.Diagnostics.Stopwatch watch;
        /// <summary>What one walks on is there; so is everything one sees.</summary>
        public bool Solid { get; private set; }
        public bool Built { get; private set; }
        public int BuiltIn { get; private set; }
        public int SolidIn { get; private set; }
        public int Triangles { get; private set; }
        /// <summary>What build mode takes away over a lot: the streets, homes and stairs of the terraces above it.</summary>
        readonly List<(Node3D Node, StaticBody3D Body, int Side, int Terrace)> storeys = new();

        /// <summary>Begins to make the city (once), off the main thread.</summary>
        public void Begin()
        {
            if (Plan == null || works != null) return;
            watch = System.Diagnostics.Stopwatch.StartNew();
            var plan = Plan;
            // (filled on the other thread: nobody looks into it before solidMade)
            var all = works = new();
            stop = new();
            var token = stop.Token;
            bool seen = !unseen;
            making = Task.Run(() =>
            {
                all.Add(new() { Name = "Passage", To = front, Shape = b => HoldMeshes.Passage(b, plan) });
                foreach (var p in HoldMeshes.HallsParts(plan)) all.Add(new() { Name = p.Name, To = p.Deep ? deep : front, Shape = p.Shape, Side = p.Side, Terrace = p.Terrace });
                foreach (var t in HoldMeshes.HallsThings())
                    foreach (var g in t.Places.GroupBy(p => On(p.At))) all.Add(new() { Name = t.Name, To = deep, Shape = t.Shape, Faces = t.Faces, Thing = t with { Places = g.ToList() }, Side = g.Key.Side, Terrace = g.Key.Terrace });
                // (what one stands on first; a few threads, so the game itself keeps its own)
                var few = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, System.Environment.ProcessorCount / 2), CancellationToken = token };
                Parallel.ForEach(all, few, w => { if (w.Faces) w.Solid = HoldMeshes.Solid(w.Shape); });
                Volatile.Write(ref solidMade, true);
                if (seen)
                    Parallel.ForEach(all, few, w =>
                    {
                        w.Mesh = HoldMeshes.CityPart(w.Shape);
                        Volatile.Write(ref w.Done, true);
                    });
            }, token);
        }
        bool solidMade;

        /// <summary>Whose street a thing stands on (-1: the hall's floor, or none's).</summary>
        static (int Side, int Terrace) On(Vector3 p)
        {
            int t = Mathf.RoundToInt((p.Y - 0.6f) / HP.Rise);
            return t > 0 && t < HP.Terraces && Mathf.Abs(p.X) > HP.Face(t - 1) && p.Z > HP.BayZ - 3f ? (p.X < 0f ? -1 : 1, t) : (0, -1);
        }

        /// <summary>The collision, now: somebody is in there (a loaded game, a teleport) or the gate is about to open.</summary>
        void MakeSolid()
        {
            if (Solid) return;
            Begin();
            while (!Volatile.Read(ref solidMade)) { if (making.IsFaulted) { GD.PushError("the halls: " + making.Exception); return; } Thread.Sleep(2); }
            solidifying ??= Solidify().GetEnumerator();
            while (solidifying.MoveNext()) if (!solidifying.Current) Thread.Sleep(1);
        }

        IEnumerator<bool> solidifying, lighting;

        /// <summary>So much of it as a frame can spare; a step that gives false waits for another thread.</summary>
        static bool Some(IEnumerator<bool> steps, double ms = 3.0)
        {
            long from = System.Diagnostics.Stopwatch.GetTimestamp();
            while (System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds < ms)
            {
                if (!steps.MoveNext()) return true;
                if (!steps.Current) break;
            }
            return false;
        }

        /// <summary>The collision, a part at a time (each has a body of its own: one is put in the world whole, at once).</summary>
        IEnumerable<bool> Solidify()
        {
            static void Shape(StaticBody3D to, Transform3D at, Shape3D s) => to.AddChild(new CollisionShape3D { Shape = s, Transform = at });
            var city = City;
            foreach (var w in works)
            {
                var frame = w.Name == "Passage" ? HoldFrame : city;
                // (what is over homes has a body of its own: it lets the camera through while one looks down into one)
                var body = Block(w.Terrace);
                if (w.Terrace >= 0)
                {
                    w.Body = body;
                    if (unseen) storeys.Add((null, w.Body, w.Side, w.Terrace));
                }
                if (w.Thing is { } t)
                    foreach (var (p, yaw) in t.Places)
                    {
                        var at = city * new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(yaw)), p);
                        if (w.Solid != null) Shape(body, at, World.Solids.Of(w.Solid));
                        else if (t.Radius > 0f) Shape(body, at.TranslatedLocal(new Vector3(0f, t.Height * 0.5f, 0f)), new CylinderShape3D { Radius = t.Radius, Height = t.Height });
                    }
                else if (w.Solid is { Length: > 0 })
                    Shape(body, frame, World.Solids.Of(w.Solid));
                w.Solid = null;
                AddChild(body);
                yield return true;
            }
            var walls = Block(-1);
            foreach (var (x0, x1, y0, y1, z0, z1) in HoldMeshes.HallsBoxes())
                Shape(walls, city * new Transform3D(Basis.Identity, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f)), new BoxShape3D { Size = new Vector3(x1 - x0, y1 - y0, z1 - z0) });
            AddChild(walls);
            yield return true;
            foreach (var step in SolidHomes()) yield return step;
            Solid = true;
            SolidIn = (int)watch.ElapsedMilliseconds;
        }

        /// <summary>A part a frame, once it is made.</summary>
        void PutNext()
        {
            if (Built || works == null) return;
            if (making.IsFaulted) { GD.PushError("the halls: " + making.Exception); Built = true; return; }
            if (!Solid) { if (Volatile.Read(ref solidMade)) Some(solidifying ??= Solidify().GetEnumerator()); return; }
            if (unseen) { Built = true; works.Clear(); return; }
            foreach (var w in works)
            {
                if (w.Put || !Volatile.Read(ref w.Done)) continue;
                w.Put = true;
                put++;
                PutPart(w);
                w.Mesh = null; w.Shape = null;
                break;
            }
            if (put < works.Count) return;
            if (!Some(lighting ??= Lights().GetEnumerator())) return;
            works.Clear();
            Built = true;
            BuiltIn = (int)watch.ElapsedMilliseconds;
        }

        void PutPart(Work w)
        {
            if (w.Mesh.IsEmpty) return;
            Triangles += w.Mesh.TriangleCount * (w.Thing?.Places.Count ?? 1);
            var mesh = w.Mesh.ToMesh();
            GeometryInstance3D node;
            if (w.Thing is { } t)
                node = Many(mesh, t.Places.Select(p => new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(p.Yaw)), p.At)).ToList());
            else node = new MeshInstance3D { Mesh = mesh };
            node.Name = w.Name;
            // (no light in there throws shadows)
            node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            if (w.To == front) node.Transform = w.Name == "Passage" ? HoldFrame : City;
            w.To.AddChild(node);
            if (w.Terrace >= 0) { storeys.Add((node, w.Body, w.Side, w.Terrace)); if (Laid) Uncover(); }
        }

        static MultiMeshInstance3D Many(Mesh mesh, List<Transform3D> at)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = at.Count };
            for (int i = 0; i < at.Count; i++) mm.SetInstanceTransform(i, at[i]);
            return new MultiMeshInstance3D { Multimesh = mm };
        }

        // ---------------------------------------------------------------- fire and light

        /// <summary>The braziers and the toolsmith's fire, to cook at (World/Hearths.cs): they burn day and night.</summary>
        void CookingFires()
        {
            foreach (var (at, size) in HoldMeshes.HallsFires())
            {
                var w = City * at;
                bool big = size > 1f;
                Hearths.Add(new Hearth { Owner = this, Kind = "brazier", At = w, Floor = w.Y - (big ? 1.9f : 1.45f), Reach = big ? 2.4f : 1.7f });
            }
            Hearths.AddProp(this, "dwarf_forge", City * HoldMeshes.SmithFire);
        }

        readonly List<(OmniLight3D Light, float Energy, float Beat, bool Hot)> lamps = new();
        SpotLight3D day;
        ShaderMaterial shaft;

        IEnumerable<bool> Lights()
        {
            ShaderMaterial Burning(float speed)
            {
                var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/flame.gdshader") };
                m.SetShaderParameter(Names.Of("speed"), speed);
                return m;
            }
            var burning = Burning(0.8f);
            foreach (var g in HoldMeshes.HallsFires().GroupBy(f => On(f.At)))
            {
                var fires = Many(CampfireMeshes.Flames, g.Select(f => new Transform3D(Basis.Identity.Scaled(Vector3.One * f.Size), f.At)).ToList());
                fires.Name = "Fires"; fires.MaterialOverride = burning; fires.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                deep.AddChild(fires);
                if (g.Key.Terrace >= 0) storeys.Add((fires, null, g.Key.Side, g.Key.Terrace));
                yield return true;
            }
            deep.AddChild(new MeshInstance3D { Name = "Molten", Mesh = HoldMeshes.HallsMolten(), MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/molten.gdshader") }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            yield return true;
            bool rich = !GraphicsFeature.Started.PlainShapes;
            int i = 0;
            foreach (var l in HoldMeshes.HallsLights(Plan))
            {
                i++;
                if (l.Rich && !rich) continue;
                bool inFront = l.At.Z < HP.LandFrom;
                var o = new OmniLight3D
                {
                    Position = inFront ? City * l.At : l.At, LightColor = Palette.Hex(l.Hex), LightEnergy = l.Energy, OmniRange = l.Range, ShadowEnabled = false,
                    DistanceFadeEnabled = true, DistanceFadeBegin = l.Range > 20f ? 170f : 75f, DistanceFadeLength = 25f, LightSpecular = 0.4f,
                };
                (inFront ? front : deep).AddChild(o);
                lamps.Add((o, l.Energy, i * 1.7f, l.Hex == "#ff7a2a"));
                yield return true;
            }
            // the daylight that falls onto the anvil down a shaft in the rock
            day = new SpotLight3D { Name = "Day", Position = new Vector3(0f, HP.Top - 2f, HP.PlazaZ), RotationDegrees = new Vector3(-90f, 0f, 0f), SpotRange = 62f, SpotAngle = 13f, SpotAngleAttenuation = 0.6f, SpotAttenuation = 0.4f, ShadowEnabled = false };
            deep.AddChild(day);
            yield return true;
            var b = new MeshBuilder { Finish = Finish.Plain, Bevel = 0f, Shade = 0f };
            const int n = 28;
            for (int k = 0; k < n; k++)
            {
                Vector3 P(int j, float r, float y) { float a = Mathf.Tau * j / n; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
                float u0 = k / (float)n, u1 = (k + 1f) / n;
                b.Quad(P(k, 3f, HP.Top), P(k + 1, 3f, HP.Top), P(k + 1, 8.4f, 1f), P(k, 8.4f, 1f), Colors.White, P(k, 1f, 0f).Normalized(), new[] { new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, 1f), new Vector2(u0, 1f) });
            }
            shaft = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/dayshaft.gdshader") };
            deep.AddChild(new MeshInstance3D { Name = "Shaft", Mesh = b.ToMesh(), MaterialOverride = shaft, Position = new Vector3(0f, 0f, HP.PlazaZ), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }

        void Flicker()
        {
            float t = (float)FilmFeature.Seconds;
            foreach (var (l, energy, beat, hot) in lamps)
                l.LightEnergy = energy * (hot ? 0.9f + 0.1f * Mathf.Sin(t * 0.9f + beat) : 0.96f + 0.025f * Mathf.Sin(t * 6.1f + beat) + 0.02f * Mathf.Sin(t * 10.7f + beat * 3f));
            // (the sun by day, the moon by night)
            float night = world.Time.Night, moon = world.Time.MoonLit;
            var c = Palette.Hex("#fff0d0").Lerp(Palette.Hex("#a9c4ff"), night);
            float bright = Mathf.Lerp(1f, 0.12f + 0.4f * moon, night);
            day.LightColor = c; day.LightEnergy = 5f * bright;
            shaft.SetShaderParameter(Names.Of("tint"), c);
            shaft.SetShaderParameter(Names.Of("strength"), 0.17f * bright);
        }

        // ---------------------------------------------------------------- what is seen

        /// <summary>What of the world is taken away while the camera is in the city: everything that lies out there.</summary>
        static readonly string[] Out =
        {
            "weather", "clouds", "vegetation", "dressing", "foliage_push", "decor", "snowfall", "lots", "caves", "railway", "cablecar", "horses", "boats", "villagers", "ambient", "dogs", "herding",
            "dolphins", "lawn", "campfire", "storm", "snowmen", "diving", "sea_crystal", "mermaid_glow", "shack", "sea_garden", "sea_ruins", "sea_creatures", "harvest", "lily_elves", "traders", "notices", "shops",
            "fishing", "runestones", "hold", "nereids",
        };
        readonly List<Node3D> hidden = new();
        /// <summary>Is the world outside drawn?</summary>
        public bool Outside { get; private set; } = true;
        float farWas;

        /// <summary>What is still to be taken away of it: a little a frame (all at once is thousands of nodes).</summary>
        readonly Queue<Node3D> leaving = new();
        void StepOutside()
        {
            long from = System.Diagnostics.Stopwatch.GetTimestamp();
            while (leaving.Count > 0 && System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds < 1.5)
                if (leaving.Dequeue() is { } n && IsInstanceValid(n) && n.Visible) { n.Visible = false; hidden.Add(n); }
        }

        void ShowOutside(bool on)
        {
            if (Outside == on || unseen) { StepOutside(); return; }
            Outside = on;
            var cam = world.Cam.Camera;
            if (on)
            {
                foreach (var n in hidden) if (IsInstanceValid(n)) n.Visible = true;
                hidden.Clear(); leaving.Clear();
                if (farWas > 0f) cam.Far = farWas;
                return;
            }
            void Hide(Node3D n) { if (n is { Visible: true }) leaving.Enqueue(n); }
            Hide(world.Terrain);
            foreach (var e in FeatureCatalog.All)
                if (Array.IndexOf(Out, e.Id) >= 0 && world.Features.FirstOrDefault(f => f.GetType() == e.Type) is Node3D n)
                {
                    if (n is not LotsFeature l) { Hide(n); continue; }
                    // (what build mode shows hangs under the same feature, and is wanted in here too)
                    foreach (var c in l.GetChildren()) if (c != l.Build) Hide(c as Node3D);
                }
            farWas = cam.Far;
            cam.Far = 330f;
        }

        public void NewGame() { NewHomes(); if (Plan != null) Tick(0); }

        public void Tick(double delta)
        {
            if (Plan == null || world.Player == null) return;
            float dt = (float)Math.Min(delta, 0.1);
            var eye = world.Cam?.Camera?.GlobalPosition ?? world.Player.GlobalPosition;
            var here = world.Player.Here;
            PlayerIn = !SharedWorld.LocalAbsent && In(here);
            AnyoneIn = PlayerIn;
            if (!AnyoneIn) foreach (var o in SharedWorld.Others) if (In(o.Ground)) { AnyoneIn = true; break; }
            var gate = HoldFrame.Origin;
            if (works == null && (PlayerIn || AnyoneIn && unseen || here.DistanceTo(gate) < Near || eye.DistanceTo(gate) < Near)) Begin();
            // (nobody falls through a floor that is still being made)
            if (PlayerIn && !Solid) MakeSolid();
            PutNext();
            // where the camera is: out there, on its way in, in the city
            CameraIn = In(eye, 0.6f) || Laid || Riding;
            var (_, cz) = Plan.Local(eye.X, eye.Z);
            CameraDeep = CameraIn && (cz > Plan.HubZ + 5f || Laid || Riding);
            var (_, hz) = Plan.Hold.Local(eye.X, eye.Z);
            bool shut = Gate is not { Ajar: true };
            float dark = !CameraIn ? 0f : CameraDeep || shut ? 1f : Smooth(3f, 17f, hz);
            world.Time.Halls = dark < world.Time.Halls && !CameraIn ? 0f : Mathf.MoveToward(world.Time.Halls, dark, dt * 1.6f + (Outside ? 0f : 1f));
            bool sees = CameraIn || !shut && eye.DistanceTo(gate) < Glimpse;
            if (front.Visible != sees) front.Visible = sees;
            StepPhoto();
            if (deep.Visible != (Shown || Posing)) deep.Visible = Shown || Posing;
            ShowOutside(!CameraIn || !CameraDeep && !shut);
            if (CameraIn && !Below && Built && !unseen) Flicker();
            Hum(dt);
            StepHomes(dt, here, eye);
            Poll(dt, here);
        }

        static float Smooth(float a, float b, float v) => World.Noise.Smooth(a, b, v);

        // ---------------------------------------------------------------- what is heard

        AudioStreamPlayer hum;
        static Task<AudioStreamWav> city;
        float loud;

        void Hum(float dt)
        {
            if (unseen || works == null) return;
            var made = SeaSound.Get(ref city, HoldSounds.RenderCity);
            var (_, cz) = Plan.Local(world.Player.GlobalPosition.X, world.Player.GlobalPosition.Z);
            loud = Mathf.MoveToward(loud, PlayerIn ? (0.12f + 0.88f * Smooth(Plan.HubZ, HP.LandFrom + 10f, cz)) * (Below ? 0.16f : 1f) : 0f, dt * 0.7f);
            if (made == null || loud <= 0f && hum == null) return;
            if (hum == null) { AddChild(hum = new AudioStreamPlayer { Name = "Hum", Stream = SeaSound.Looped(made) }); }
            hum.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0001f, loud * 0.55f));
            if (hum.Playing != loud > 0f) hum.Playing = loud > 0f;
        }

        // ---------------------------------------------------------------- the journal, the map

        float pollIn;

        void Poll(float dt, Vector3 here)
        {
            if ((pollIn -= dt) > 0f) return;
            pollIn = 0.5f;
            if (!PlayerIn || world.Mode != GameMode.Play || Been) return;
            var (_, cz) = Plan.Local(here.X, here.Z);
            if (cz < HP.LandFrom + 2f) return;
            if (Journal?.Note(JournalFeature.Place, JournalBook.HallsId, HP.Name, HP.Name).New == true)
                world.Toast(Loc.F("{0}, the dwarves' city in the mountain. Their free rock is anybody's to carve.", Loc.T(HP.Name)));
        }

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            // (the hold's own mark says where it is: one sign in the mountains, not two over each other)
            if (Plan != null && Been && world.Feature<DwarfHoldFeature>()?.Been != true) yield return new MapMark(At(0f, 0f, HP.PlazaZ), Loc.T(HP.Name), "halls", MapSign.Hold);
        }

        public override void _ExitTree() { stop?.Cancel(); Hearths.RemoveOf(this); }

        // ---------------------------------------------------------------- MCP

        public string StateKey => "halls";
        public JsonNode McpState() => Plan == null ? null : new JsonObject
        {
            ["in"] = PlayerIn, ["been"] = Been, ["built"] = Built, ["where"] = PlayerIn ? Where(world.Player.GlobalPosition) : null,
        };

        /// <summary>Which part of the halls a point is in, in words.</summary>
        public string Where(Vector3 p)
        {
            var (x, z) = Plan.Local(p.X, p.Z);
            if (p.Y < Plan.Floor - 2.5f && MinePlan.Holds(x, p.Y - Plan.Floor, z, 1f)) return z > MinePlan.Z0 ? "mine" : p.Y - Plan.Floor > MinePlan.StationY + 3f ? "mine shaft" : "mine station";
            if (z < Plan.HubZ + HP.HubR) return new Vector2(x, z - Plan.HubZ).Length() < HP.HubR + 1f ? "round hall" : "passage";
            if (z < HP.LandFrom) return "tunnel";
            if (z < HP.StairTo) return p.Y - Plan.Floor < 1f && Mathf.Abs(x) > 13f ? x < 0f ? "the mine's yard" : "Kaupi's stall" : "grand stair";
            float y = p.Y - Plan.Floor;
            for (int t = HP.Terraces - 1; t > 0; t--) if (y > HP.Street(t) - 1f && Mathf.Abs(x) > HP.Face(t) - 13f) return $"terrace {t}";
            return z > HP.BaysEnd ? "forge" : new Vector2(x, z - HP.PlazaZ).Length() < HP.PlazaR ? "plaza" : "avenue";
        }

        static readonly string[] Spots = { "gate", "hub", "tunnel", "landing", "avenue", "plaza", "terrace1", "terrace2", "bridge", "forge" };

        /// <summary>A place to stand (the world) and the yaw to look along.</summary>
        (Vector3 At, float Yaw) Spot(string go)
        {
            float into = Plan.Yaw + Mathf.Pi, face = Plan.Hold.Yaw + Mathf.Pi;
            Vector3 P(float x, float y, float z) => At(x, y + 0.15f, z);
            return go switch
            {
                "gate" => (HoldFrame * new Vector3(0f, 0.2f, 8f), face),
                "hub" => (P(0f, Plan.HubY, Plan.HubZ), into),
                "tunnel" => (P(0f, Plan.TunnelY((Plan.HubZ + HP.LandFrom) * 0.5f), (Plan.HubZ + HP.LandFrom) * 0.5f), into),
                "landing" => (P(0f, HP.LandY, -33f), into),
                "plaza" => (P(0f, 0f, HP.PlazaZ - 15f), into),
                "terrace1" => (P(HP.Face(1) - 6f, HP.Street(1), 20f), into),
                "terrace2" => (P(-(HP.Face(2) - 6f), HP.Street(2), 20f), into),
                "bridge" => (P(0f, HP.Rise, HP.SpanZ), into),
                "forge" => (P(0f, 0f, 106f), into),
                _ => (P(0f, 0f, 8f), into),
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("halls", "The Halls of Emberhold, the dwarves' city in the mountain behind the hold's gate (for tests): where it is, what is built, where the player is in it. " +
                "go: puts the player at a place in it, facing in. gate: opens or shuts the hold's gate. check: compares what is drawn with what one bumps into.", S.Object(
                    ("go", S.Str("where to put the player", Spots)), ("gate", S.Bool("Open (true) or shut the gate.")),
                    ("check", S.Int("So many rays (WallsCheck): holes and invisible walls, their places in the city's own frame."))), async (c, a) =>
                {
                    if (Plan == null) return McpToolResult.Json(new JsonObject { ["found"] = false, ["why"] = HP.Why });
                    if (a.OptBool("gate") is bool open) { Begin(); Gate?.Command(open); }
                    if (a.Str("go", "") is { Length: > 0 } go)
                    {
                        if (Array.IndexOf(Spots, go) < 0) throw new McpToolException($"no place '{go}': {string.Join(", ", Spots)}");
                        MakeSolid();
                        var (at, yaw) = Spot(go);
                        c.W.Player.Teleport(at, yaw);
                        c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.12f; c.W.Cam.Snap();
                        for (int i = 0; i < 3000 && !(Built && HomesUp); i++) await c.Frames(1);
                        await c.Frames(8);
                    }
                    var p = c.W.Player.GlobalPosition;
                    var (lx, lz) = Plan.Local(p.X, p.Z);
                    var s = (JsonObject)McpState();
                    s["report"] = Plan.Report; s["gate"] = Gate?.State; s["origin"] = McpCtx.V3(City.Origin); s["yaw_in_deg"] = Math.Round(Mathf.RadToDeg(Plan.Yaw + Mathf.Pi), 1);
                    s["position"] = McpCtx.V3(p); s["in_the_city"] = new JsonArray(Math.Round(lx, 2), Math.Round(p.Y - Plan.Floor, 2), Math.Round(lz, 2));
                    s["triangles"] = Triangles; s["built_in_ms"] = BuiltIn; s["solid_in_ms"] = SolidIn; s["outside_drawn"] = Outside; s["dark"] = Math.Round(world.Time.Halls, 2);
                    HomesJson(s);
                    if (a.Int("check", 0) is > 0 and int rays) s["check"] = await WallsCheck.Run(c, deep, deep.GetChildren().Concat(front.GetChildren()).OfType<MeshInstance3D>().Where(m => m.MaterialOverride == null && m.Mesh != null), rays, under: true,
                        // (in the air of the city, as far up as one gets; the faces and the homes in them are not the city's parts)
                        within: v => { var g = City * v; return v.Y < HP.Rise * 2f + 4f && Plan.Holds(g.X, g.Y, g.Z, -0.3f) && Mathf.Abs(v.X) < HP.Face(StreetAt(g.Y)) - 0.4f; },
                        // (the founders are bumped into as pillars, higher than anybody gets)
                        leave: v => v.Y > 4.5f && v.Z > HP.FounderZ - 9f || v.Z > HP.BayZ - 2f && v.Z < HP.BaysEnd + 2f && Enumerable.Range(0, HP.Terraces).Any(t => Mathf.Abs(v.X) > HP.Face(t) - 1.4f && v.Y > HP.Street(t) - 0.1f && v.Y < HP.Street(t) + HP.Rise));
                    return McpToolResult.Json(s);
                }, mutates: true);
        }
    }
}
