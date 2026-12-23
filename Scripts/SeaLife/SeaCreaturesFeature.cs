// What lives in the sea, besides the dolphins of the surface: shoals of fish that part round a diver, turtles, rays, a
// whale that sings, clouds of glowing jellyfish, an octopus at every ruin and sea horses on the shelf. Where they swim is
// a function of the seed and the shared clock (Model/SeaRoutes.cs), so every game sees the same ones in the same places
// and nothing of them is sent or saved; what they do about somebody near (a shoal parting, an octopus waving an arm) is
// each game's own. They are there only while the camera is under the water. Coming close to one writes it into the
// journal's chapter about the sea (JournalBook.SeaLife).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Diving;
using Hearthwick.Fishing;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.SeaLife.Model;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.SeaLife
{
    [GameFeature("sea_creatures", 341)]
    public sealed partial class SeaCreaturesFeature : Node3D, IGameFeature
    {
        /// <summary>Nothing further off than this is drawn.</summary>
        const float Sight = 80f, WhaleSight = 110f;
        const int PerShoal = 120, Jellies = 80, Seahorses = 15;

        /// <summary>One that swims a route by itself, with the parts that move.</summary>
        sealed class Swimmer
        {
            public SeaRoute Route;
            public Node3D Node;
            public readonly List<(Node3D Part, int Side, bool Front)> Fins = new();
            public float Size;
            public Vector3 At, Dir;
        }

        sealed class Octopus
        {
            public SeaHome Home;
            public Node3D Node, Head;
            public readonly Node3D[] Arms = new Node3D[8];
            public float Wave;
        }

        GameWorld world;
        SeaRoutes life;
        readonly List<Swimmer> swimmers = new();
        readonly List<Octopus> octopuses = new();
        List<SeaRoute> shoals;
        Swarm[] fish;
        Swarm jelly, horses;
        readonly Dictionary<(int, int), float> lit = new();
        double drifted;
        AudioStreamPlayer3D song;
        double frozenT;
        long sung = long.MinValue;
        float pollIn;
        bool made;

        /// <summary>The shared clock, in seconds (it goes on while the time of day is stopped).</summary>
        public double Clock => (world.Time.Day * 24.0 + world.Time.Hour) * 60.0 * world.Time.MinutesPerHour + frozenT;

        public void Init(GameWorld w)
        {
            world = w;
            Visible = false;
            life = SeaRoutes.Get(w.HF);
            shoals = life.Routes.Where(r => r.Kind == SeaCreature.Shoal).ToList();
            // (their meshes are built off the main thread from the start, made a frame each, and the creatures set up before
            // the first dive: going under for the first time costs nothing. The materials are made here, on the main thread.)
            _ = SeaMat.Still; _ = SeaMat.Fish; _ = SeaMat.Jelly; _ = SeaMat.Ray; _ = SeaMat.Whale; _ = Mat.Toon;
            shoalFish = SeaCreatureMeshes.Shoals.Select(s => new Baked(() => FishMeshes.Builder(s.Look, true))).ToArray();
            if (DisplayServer.GetName() != "headless")
                foreach (var b in shoalFish.Concat(SeaCreatureMeshes.All())) waiting.Add(b.Start());
        }

        Baked[] shoalFish;
        /// <summary>Meshes built off the main thread and not made yet: one a frame.</summary>
        readonly List<Baked> waiting = new();

        static Vector3 V((float X, float Y, float Z) p) => new(p.X, p.Y, p.Z);
        static float H(int a, int b) => Faceted.H(a, b);

        // ---------------------------------------------------------------- made ahead (Tick), or when one first goes under

        void Make()
        {
            made = true;
            fish = shoalFish.Select((b, i) => new Swarm("Shoal_" + SeaCreatureMeshes.Shoals[i].Look.Id, b.Mesh, SeaMat.Fish, PerShoal)).ToArray();
            foreach (var f in fish) AddChild(f.Node);
            jelly = new Swarm("Jellyfish", SeaCreatureMeshes.Jelly, SeaMat.Jelly, Jellies);
            horses = new Swarm("Seahorses", SeaCreatureMeshes.Seahorse, SeaMat.Still, Seahorses);
            AddChild(jelly.Node); AddChild(horses.Node);
            foreach (var r in life.Routes)
            {
                if (r.Kind == SeaCreature.Shoal) continue;
                var s = new Swimmer { Route = r, Node = new Node3D { Name = r.Kind.ToString(), Visible = false } };
                s.Size = r.Kind switch { SeaCreature.Turtle => Mathf.Lerp(0.85f, 1.45f, H(r.Seed, 1)), SeaCreature.Ray => Mathf.Lerp(0.9f, 1.6f, H(r.Seed, 1)), _ => 1.1f };
                s.Node.Scale = Vector3.One * s.Size;
                void Part(Mesh m, Vector3 at, int side, bool front)
                {
                    var n = new Node3D { Position = at };
                    n.AddChild(Draw(m));
                    s.Node.AddChild(n);
                    s.Fins.Add((n, side, front));
                }
                static Vector3 Side(Vector3 j, int side) => new(j.X * side, j.Y, j.Z);
                switch (r.Kind)
                {
                    case SeaCreature.Turtle:
                        s.Node.AddChild(Draw(SeaCreatureMeshes.Turtle));
                        foreach (int side in new[] { -1, 1 })
                            foreach (bool front in new[] { true, false }) Part(SeaCreatureMeshes.Flipper(side, front), Side(front ? SeaCreatureMeshes.FrontJoint : SeaCreatureMeshes.BackJoint, side), side, front);
                        break;
                    case SeaCreature.Ray: s.Node.AddChild(Draw(SeaCreatureMeshes.Ray)); break;
                    case SeaCreature.Whale:
                    {
                        s.Node.AddChild(Draw(SeaCreatureMeshes.Whale));
                        foreach (int side in new[] { -1, 1 }) Part(SeaCreatureMeshes.WhaleFin(side), Side(SeaCreatureMeshes.WhaleJoint, side), side, true);
                        // (one does not swim through a whale: it noses one aside)
                        var body = new AnimatableBody3D { CollisionLayer = Terrain.LayerCreature, CollisionMask = 0, SyncToPhysics = false };
                        body.AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 1.4f, Height = 9.4f }, Rotation = new Vector3(Mathf.Pi / 2f, 0, 0), Position = new Vector3(0, 0.05f, -0.8f) });
                        s.Node.AddChild(body);
                        break;
                    }
                }
                AddChild(s.Node);
                swimmers.Add(s);
            }
            foreach (var h in life.Homes.Where(h => h.Kind == SeaCreature.Octopus))
            {
                var o = new Octopus { Home = h, Node = new Node3D { Name = "Octopus", Position = new Vector3(h.X, h.Y - 0.02f, h.Z), Rotation = new Vector3(0, h.Yaw, 0), Visible = false } };
                o.Head = new Node3D();
                o.Head.AddChild(Draw(SeaCreatureMeshes.OctopusHead));
                o.Node.AddChild(o.Head);
                for (int k = 0; k < 8; k++) { o.Arms[k] = new Node3D { Rotation = new Vector3(0, Mathf.Tau * k / 8f + 0.2f, 0) }; o.Arms[k].AddChild(Draw(SeaCreatureMeshes.OctopusArm(k * 3))); o.Node.AddChild(o.Arms[k]); }
                AddChild(o.Node);
                octopuses.Add(o);
            }
            song = new AudioStreamPlayer3D { Name = "Song", UnitSize = 22f, MaxDistance = 260f, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance };
            AddChild(song);
            _ = SeaSound.Whale;
        }

        static MeshInstance3D Draw(Mesh m) => new() { Mesh = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };

        // ---------------------------------------------------------------- every frame

        public void Tick(double delta)
        {
            float dt = (float)delta;
            if (world.Time.Frozen) frozenT += dt;
            var cam = world.Cam?.Camera;
            bool under = cam != null && world.Time.Submerged > 0f;
            if (Visible != under)
            {
                Visible = under;
                if (!under) song?.Stop();
            }
            if (!under)
            {
                // (made ahead, a mesh a frame, then the creatures set up while nobody sees them)
                if (waiting.Count > 0) { if (waiting[^1].Built) { _ = waiting[^1].Mesh; waiting.RemoveAt(waiting.Count - 1); } }
                else if (!made && DisplayServer.GetName() != "headless") Make();
                return;
            }
            if (!made) Make();
            double now = Clock;
            var eye = cam.GlobalPosition; var me = world.Player.GlobalPosition + Vector3.Up * 0.6f;
            foreach (var s in swimmers) Swim(s, now, eye, dt);
            Shoals(now, eye, me);
            Drift(now, eye);
            foreach (var o in octopuses) Sit(o, now, eye, me, dt);
            Sing(now, eye);
            pollIn -= dt;
            if (pollIn <= 0f) { pollIn = 0.5f; Meet(now, me); Roofs(); }
        }

        /// <summary>The way over the houses on the seabed: a point of somebody's route lifted over the roof near one, as far as
        /// the water lets it (it begins to rise `from` metres off).</summary>
        Vector3 Over(Vector3 p, float clear, float from = 11f)
        {
            foreach (var (site, top) in roofs)
            {
                float d = WorldLayout.LotDist(new P2(p.X, p.Z), site);
                if (d > from || p.Y > top + clear) continue;
                float y = Mathf.Min(top + clear, world.Terrain.WaterAt(p.X, p.Z) - 0.8f);
                if (y > p.Y) p.Y = Mathf.Lerp(p.Y, y, Mathf.SmoothStep(from, 2f, d));
            }
            return p;
        }

        readonly List<(LotSite Site, float Top)> roofs = new();

        /// <summary>The houses on the seabed now, and how high their roofs come.</summary>
        void Roofs()
        {
            roofs.Clear();
            foreach (var lot in world.Feature<LotsFeature>()?.Lots ?? new List<LotNode>())
                if (lot.Sea && lot.Model.TopLevel >= 0) roofs.Add((lot.Site, lot.GroundY + BuildingDims.FloorY(lot.Model.TopLevel + 1) + 3.2f));
        }

        void Swim(Swimmer s, double now, Vector3 eye, float dt)
        {
            var r = s.Route;
            float clear = r.Kind == SeaCreature.Whale ? 3f : s.Size, from = r.Kind == SeaCreature.Whale ? 34f : 11f;
            var p = Over(V(r.Now(now)), clear, from);
            bool show = p.DistanceSquaredTo(eye) < (r.Kind == SeaCreature.Whale ? WhaleSight * WhaleSight : Sight * Sight);
            if (s.Node.Visible != show) s.Node.Visible = show;
            s.At = p;
            if (!show) return;
            // looking a little ahead along its way, and leaning into the bend
            float look = r.Kind == SeaCreature.Whale ? 5f : 1.4f;
            double at = now * r.Speed + (r.Seed & 1023); float way = MathF.Sign(r.Speed);
            Vector3 ahead = Over(V(r.At(at + way * look)), clear, from), behind = Over(V(r.At(at - way * look)), clear, from), dir = (ahead - behind).Normalized();
            if (dir.LengthSquared() < 0.5f) return;
            s.Dir = dir;
            var far = V(r.At(at + way * look * 3f)) - ahead;
            float bend = Mathf.AngleDifference(Mathf.Atan2(-dir.X, -dir.Z), Mathf.Atan2(-far.X, -far.Z));
            var basis = Basis.LookingAt(dir, Vector3.Up) * new Basis(Vector3.Back, Mathf.Clamp(bend * (r.Kind == SeaCreature.Whale ? 0.5f : 0.9f), -0.5f, 0.5f));
            float t = (float)(now % 10000.0) + (r.Seed & 63);
            if (r.Kind == SeaCreature.Turtle)
            {
                // a strong stroke down, a slow one back, and a glide now and then
                float a = t * 2.1f, glide = 0.35f + 0.65f * Mathf.SmoothStep(-0.4f, 0.4f, Mathf.Sin(t * 0.33f));
                foreach (var (part, side, front) in s.Fins)
                    part.Rotation = front ? new Vector3(0.3f * glide * Mathf.Cos(a), side * 0.12f, side * glide * 0.62f * Mathf.Sin(a)) : new Vector3(0f, side * 0.35f * glide * Mathf.Sin(a * 0.5f), side * -0.12f);
                p.Y += 0.07f * glide * Mathf.Sin(a + 0.8f);
            }
            else if (r.Kind == SeaCreature.Whale)
                foreach (var (part, side, _) in s.Fins) part.Rotation = new Vector3(0.12f * Mathf.Sin(t * 0.5f), 0f, side * (-0.22f + 0.2f * Mathf.Sin(t * 0.62f)));
            s.Node.Transform = new Transform3D(basis.Scaled(Vector3.One * s.Size), p);
        }

        /// <summary>The fish of the shoals within sight: each keeps its place in the shoal, more or less, and out of the way of
        /// whoever swims through it.</summary>
        void Shoals(double now, Vector3 eye, Vector3 me)
        {
            Span<int> used = stackalloc int[fish.Length];
            float t = (float)(now % 10000.0);
            foreach (var r in shoals)
            {
                var mid = V(r.Now(now));
                if (mid.DistanceSquaredTo(eye) > (Sight + 6f) * (Sight + 6f)) continue;
                int kind = (r.Seed >> 4) % fish.Length, n = 16 + (r.Seed >> 9) % 22;
                double at = now * r.Speed + (r.Seed & 1023); float way = MathF.Sign(r.Speed), speed = MathF.Abs(r.Speed);
                var (look, size) = SeaCreatureMeshes.Shoals[kind];
                for (int i = 0; i < n && used[kind] < PerShoal; i++)
                {
                    // where it keeps in the shoal: so far along the way, so far aside and over it
                    float ox = (H(r.Seed, i * 4) - 0.5f) * 4.6f, oy = (H(r.Seed, i * 4 + 1) - 0.5f) * 2.2f, oz = (H(r.Seed, i * 4 + 2) - 0.5f) * 6f, ph = H(r.Seed, i * 4 + 3);
                    float wob = t * (0.5f + 0.3f * ph) + ph * 20f;
                    Vector3 p = Over(V(r.At(at + way * (oz + 0.5f * Mathf.Sin(wob)))), 1.4f), q = Over(V(r.At(at + way * (oz + 1.2f))), 1.4f);
                    var dir = q - p; dir.Y *= 0.6f; dir = dir.Normalized();
                    if (dir.LengthSquared() < 0.5f) continue;
                    var right = dir.Cross(Vector3.Up).Normalized();
                    p += right * (ox + 0.35f * Mathf.Sin(wob * 1.3f + 1f)) + Vector3.Up * (oy + 0.25f * Mathf.Sin(wob * 0.9f + 2f));
                    float hurry = 0.25f;
                    var off = p - me; float d = off.Length();
                    if (d < 3.4f)
                    {
                        // the nearer, the further aside (the shoal opens, and closes behind one)
                        float f = 1f - d / 3.4f;
                        var aside = (off / Mathf.Max(d, 0.05f) + right * (ox >= 0f ? 0.3f : -0.3f)).Normalized();
                        p += aside * f * f * 3f;
                        dir = (dir + aside * f * 1.4f).Normalized();
                        hurry = 0.25f + f;
                    }
                    float ground = world.HF.Height(p.X, p.Z) + 0.35f;
                    if (p.Y < ground) p.Y = ground;
                    float sz = size * (1.2f + 0.6f * ph);
                    fish[kind].Set(used[kind]++, new Transform3D(Basis.LookingAt(dir, Vector3.Up).Scaled(Vector3.One * sz), p), Colors.White, new Color(ph, Mathf.Clamp(hurry + speed * 0.1f, 0f, 1f), 0f, 0f));
                }
            }
            for (int k = 0; k < fish.Length; k++)
            {
                fish[k].Node.Visible = used[k] > 0;
                for (int i = used[k]; i < PerShoal; i++) fish[k].Hide(i);
                if (used[k] > 0) fish[k].Commit();
            }
        }

        /// <summary>The jellyfish, rising and sinking round their home; and the sea horses, upright in the grass.</summary>
        void Drift(double now, Vector3 eye)
        {
            int j = 0, h = 0;
            float t = (float)(now % 100000.0);
            var glow = world.Feature<MermaidGlowFeature>();
            float since = (float)Math.Clamp(now - drifted, 0.0, 0.25);
            drifted = now;
            // (one a mermaid swims by lights up, and fades slowly behind her)
            float Lit((int, int) who, float stir)
            {
                if (!lit.TryGetValue(who, out float v) && stir <= 0f) return 0f;
                v = stir > v ? Mathf.MoveToward(v, stir, since * 2.5f) : Mathf.Max(v - since * 0.16f, 0f);
                if (v > 0f) lit[who] = v; else lit.Remove(who);
                return v;
            }
            foreach (var o in life.Homes)
            {
                if (o.Kind == SeaCreature.Jellyfish)
                {
                    var mid = new Vector3(o.X, o.Y, o.Z);
                    if (mid.DistanceSquaredTo(eye) > Sight * Sight) continue;
                    bool near = glow != null && glow.Stir(mid, 14f) > 0f;
                    var tint = SeaCreatureMeshes.JellyTints[(o.Seed >> 3) % SeaCreatureMeshes.JellyTints.Length];
                    int n = 12 + (o.Seed >> 7) % 12;
                    for (int i = 0; i < n && j < Jellies; i++)
                    {
                        float ph = H(o.Seed, i * 4), a = ph * Mathf.Tau + t * 0.012f * (i % 2 == 0 ? 1f : -1f), d = 1.2f + 6.5f * Mathf.Sqrt(H(o.Seed, i * 4 + 1));
                        var p = mid + new Vector3(Mathf.Cos(a) * d, (H(o.Seed, i * 4 + 2) - 0.5f) * 7f + 1.1f * Mathf.Sin(t * 0.11f + ph * 30f), Mathf.Sin(a) * d);
                        p = Over(p, 1.2f);
                        float size = Mathf.Lerp(0.6f, 2f, Mathf.Pow(H(o.Seed, i * 4 + 3), 2f));
                        var b = new Basis(new Vector3(Mathf.Sin(ph * 9f), 0f, Mathf.Cos(ph * 9f)), 0.18f * Mathf.Sin(t * 0.2f + ph * 12f)) * new Basis(Vector3.Up, ph * 6f);
                        jelly.Set(j++, new Transform3D(b.Scaled(Vector3.One * size), p), tint, new Color(ph, 0.6f * H(o.Seed, i + 90), Lit((o.Seed, i), near ? glow.Stir(p, 5.5f) : 0f), 0f));
                    }
                }
                else if (o.Kind == SeaCreature.Seahorse)
                {
                    var mid = new Vector3(o.X, o.Y, o.Z);
                    if (mid.DistanceSquaredTo(eye) > 34f * 34f) continue;
                    for (int i = 0; i < 3 && h < Seahorses; i++)
                    {
                        float ph = H(o.Seed, i);
                        var p = Horse(o, i, t);
                        var tint = SeaCreatureMeshes.SeahorseTints[((o.Seed >> 3) + i) % SeaCreatureMeshes.SeahorseTints.Length];
                        float turn = o.Yaw + i * 2.2f + 0.5f * Mathf.Sin(t * 0.21f + ph * 9f);
                        horses.Set(h++, new Transform3D((new Basis(Vector3.Up, turn) * new Basis(Vector3.Right, 0.08f * Mathf.Sin(t * 0.9f + ph * 7f))).Scaled(Vector3.One * (1.1f + 0.5f * ph)), p), Colors.White, new Color(tint.R, tint.G, tint.B, 1f));
                    }
                }
            }
            Show(jelly, j, Jellies); Show(horses, h, Seahorses);
            static void Show(Swarm s, int n, int max)
            {
                s.Node.Visible = n > 0;
                if (n == 0) return;
                for (int i = n; i < max; i++) s.Hide(i);
                s.Commit();
            }
        }

        Vector3 Horse(SeaHome o, int i, float t)
        {
            float a = o.Yaw + i * 2.1f, d = 0.45f + 0.3f * H(o.Seed, i + 5), ph = H(o.Seed, i);
            float x = o.X + Mathf.Cos(a) * d, z = o.Z + Mathf.Sin(a) * d;
            return new Vector3(x, world.HF.Height(x, z) + 0.28f + 0.1f * Mathf.Sin(t * 0.7f + ph * 8f), z);
        }

        /// <summary>An octopus: breathing, its arms creeping, and one arm up, waving, at whoever comes close.</summary>
        void Sit(Octopus o, double now, Vector3 eye, Vector3 me, float dt)
        {
            bool show = o.Node.Position.DistanceSquaredTo(eye) < 45f * 45f;
            if (o.Node.Visible != show) o.Node.Visible = show;
            if (!show) return;
            float t = (float)(now % 10000.0) + (o.Home.Seed & 63);
            var to = me - o.Node.Position;
            bool near = to.Length() < 5.5f;
            o.Wave = Mathf.MoveToward(o.Wave, near ? 1f : 0f, dt * 1.6f);
            float want = near ? Mathf.Atan2(-to.X, -to.Z) : o.Home.Yaw;
            o.Node.Rotation = new Vector3(0, Mathf.LerpAngle(o.Node.Rotation.Y, want, 1f - Mathf.Exp(-dt * 2f)), 0);
            float breath = 1f + 0.035f * Mathf.Sin(t * 1.7f);
            o.Head.Scale = new Vector3(breath, 2f - breath, breath);
            float ease = o.Wave * o.Wave * (3f - 2f * o.Wave);
            for (int k = 0; k < 8; k++)
            {
                // (the arm that waves is the one at the front on its right: its x axis there points at about -50 degrees)
                float up = k == 1 ? ease : 0f;
                o.Arms[k].Rotation = new Vector3(0.25f * up * Mathf.Sin(t * 6f), Mathf.Tau * k / 8f + 0.2f + 0.08f * Mathf.Sin(t * 0.6f + k * 1.9f), 0.05f * Mathf.Sin(t * 0.8f + k * 2.4f) + up * (1.05f + 0.22f * Mathf.Sin(t * 5f)));
            }
        }

        /// <summary>The whale's call, every so often on the shared clock, from wherever it is.</summary>
        void Sing(double now, Vector3 eye)
        {
            const double every = 47.0;
            long k = (long)Math.Floor(now / every);
            if (swimmers.Find(s => s.Route.Kind == SeaCreature.Whale) is not Swimmer w) return;
            song.GlobalPosition = w.At;
            if (k == sung) return;
            bool first = sung == long.MinValue;
            sung = k;
            if (!first && w.At.DistanceTo(eye) < 250f && SeaSound.Whale is AudioStreamWav s) { song.Stream = s; song.Play(); }
        }

        // ---------------------------------------------------------------- the journal

        static float Near(SeaCreature k) => k switch { SeaCreature.Whale => 16f, SeaCreature.Ray => 7f, SeaCreature.Turtle => 5.5f, SeaCreature.Jellyfish => 5f, SeaCreature.Octopus => 5f, _ => 3.5f };
        public static string IdOf(SeaCreature k) => k.ToString().ToLowerInvariant();

        /// <summary>How near the closest one of a kind is, and where.</summary>
        (float Dist, Vector3 At) Closest(SeaCreature k, double now, Vector3 me)
        {
            float best = float.MaxValue; Vector3 at = default;
            void Try(Vector3 p) { float d = p.DistanceTo(me); if (d < best) { best = d; at = p; } }
            foreach (var r in life.Routes) if (r.Kind == k) Try(V(r.Now(now)));
            foreach (var h in life.Homes) if (h.Kind == k) Try(new Vector3(h.X, h.Y + (k == SeaCreature.Jellyfish ? 0f : 0.3f), h.Z));
            return (best, at);
        }

        void Meet(double now, Vector3 me)
        {
            var p = world.Player;
            if (world.Mode != GameMode.Play || !p.Diving || p.Fainted || world.Feature<JournalFeature>() is not JournalFeature book) return;
            foreach (var id in JournalBook.SeaLife)
            {
                if (book.Book.Has(JournalBook.Sea, id) || !Enum.TryParse<SeaCreature>(id, true, out var k)) continue;
                // (a cloud of jellyfish is met at its edge, a whale anywhere along its side)
                float reach = Near(k) + (k == SeaCreature.Jellyfish ? 5f : 0f);
                if (Closest(k, now, me).Dist > reach) continue;
                book.Note(JournalBook.Sea, id, JournalBook.SeaName(id));
            }
        }

        // ---------------------------------------------------------------- MCP

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("sea_life", "What lives in the sea off the coast (for tests): the nearest of each kind (shoal, turtle, ray, whale, jellyfish, octopus, " +
                "seahorse), how far and how many there are, which are in the journal, and how much of the sea's garden is planted round the camera. go: a kind " +
                "floats the player (diving, breath full) beside the nearest one, facing it. sing: the whale calls now.", S.Object(
                    ("go", S.Str("the kind to swim up to", "shoal", "turtle", "ray", "whale", "jellyfish", "octopus", "seahorse")),
                    ("nth", S.Num("not the nearest but the nth nearest (0 the nearest)", 0, 40)), ("sing", S.Bool("the whale calls"))), async (c, a) =>
                {
                    var p = c.W.Player;
                    string go = a.Str("go", "");
                    if (go != "" && Enum.TryParse<SeaCreature>(go, true, out var kind))
                    {
                        // (over the ground and clear of the ruins, ahead of it and a little aside, looking back at it)
                        var all = life.Routes.Where(q => q.Kind == kind).Select(q => { var at = V(q.Now(Clock + 1.5)); return (At: at, Dir: (V(q.Now(Clock + 2.5)) - at).Normalized()); })
                            .Concat(life.Homes.Where(h => h.Kind == kind).Select(h => (At: new Vector3(h.X, h.Y + (kind == SeaCreature.Jellyfish ? 0f : 0.3f), h.Z), Dir: new Vector3(-Mathf.Sin(h.Yaw), 0, -Mathf.Cos(h.Yaw)))))
                            .OrderBy(q => q.At.DistanceSquaredTo(p.GlobalPosition)).ToList();
                        if (all.Count == 0) throw new McpToolException($"no {go} in this sea");
                        var (at, dir) = all[Math.Min((int)a.Num("nth", 0), all.Count - 1)];
                        float off = kind switch { SeaCreature.Whale => 14f, SeaCreature.Jellyfish => 9f, SeaCreature.Octopus => 3.4f, SeaCreature.Seahorse => 1.7f, SeaCreature.Shoal => 6f, _ => 4f };
                        var flat = new Vector3(dir.X, 0, dir.Z).Normalized();
                        var spot = at + flat * off * 0.8f + flat.Cross(Vector3.Up) * off * 0.6f;
                        float floor = c.W.HF.Height(spot.X, spot.Z), water = c.W.HF.WaterAt(spot.X, spot.Z);
                        spot.Y = Mathf.Clamp(at.Y - 0.4f, floor + 0.3f, water - 2f);
                        var to = at - spot;
                        await SeaRuinsFeature.DiveTo(c, spot, Mathf.Atan2(-to.X, -to.Z));
                    }
                    if (a.Bool("sing", false)) { sung = (long)Math.Floor(Clock / 47.0) - 1; await c.Frames(2); }
                    var me = p.GlobalPosition + Vector3.Up * 0.6f;
                    var kinds = new JsonObject();
                    var book = c.W.Feature<JournalFeature>()?.Book;
                    foreach (var k in Enum.GetValues<SeaCreature>())
                    {
                        var (d, at) = Closest(k, Clock, me);
                        if (d == float.MaxValue) continue;
                        kinds[IdOf(k)] = new JsonObject
                        {
                            ["count"] = life.Routes.Count(q => q.Kind == k) + life.Homes.Count(q => q.Kind == k), ["nearest"] = Math.Round(d, 1), ["at"] = McpCtx.V3(at),
                            ["in_journal"] = JournalBook.SeaLife.Contains(IdOf(k)) ? book?.Has(JournalBook.Sea, IdOf(k)) : null,
                        };
                    }
                    return McpToolResult.Json(new JsonObject { ["kinds"] = kinds, ["under_water"] = Visible, ["garden"] = c.W.Feature<SeaGardenFeature>()?.Report(), ["singing"] = song?.Playing ?? false, ["position"] = McpCtx.V3(p.GlobalPosition) });
                }, mutates: true);
        }
    }
}
