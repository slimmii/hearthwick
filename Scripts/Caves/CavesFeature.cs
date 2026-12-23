// The caves of the mountains in the game (Model/CaveLayout.cs lays them out, Model/CaveMesher.cs makes their surface):
// faceted rock in beds and ledges over flat floors, frosted near the mouth, wet and stained deeper in (Shaders/cave.gdshader);
// the piece of ground each mouth brings where the terrain has a hole for it (drawn with the ground's own material and colours,
// so the seam does not show). What is in them, the dripstone, the crystals, the bears' den: CavesFeature.Decor.cs. The chasms,
// jumped across pillar to pillar, and what happens to whoever falls in: CavesFeature.Chasm.cs.
//
// Each cave is worked out off the main thread (Make: its rock, its dripstone, all but the ground at the mouth), all of them
// at once, and only put into the world on it (Put). What is deep inside (Inner) is drawn only while the camera is in the
// cave or stands before its mouth: nobody sees it through the mountain.
//
// Inside it is dark: the deeper the camera is in a cave, the more the sun and the sky give way to a dim cave light
// (DayNight.Underground), and the player carries a lantern's warm glow (it lights up once they are a few metres in).
// Dogs wait at the mouth (DogsFeature.NoDogs), the rock is not climbed, nor the ground at a mouth (Caverns.Covered).
//
// Caves are a function of the seed: nothing of them is sent or saved. MCP: cave_list, cave_go, cave_state.
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;
using NV = System.Numerics.Vector3;
using Noise = Hearthwick.World.Noise;
using System.Linq;

namespace Hearthwick.Caves
{
    [GameFeature("caves", 120)]
    public sealed partial class CavesFeature : Node3D, IGameFeature, IMcpState
    {
        GameWorld world;
        public CaveLayout Layout { get; private set; }
        OmniLight3D lantern;
        float under, lanternOn;
        /// <summary>The cave the player is in (under the ground), and how far in from its mouth.</summary>
        public Cave PlayerCave { get; private set; }
        public float PlayerDepth { get; private set; }
        /// <summary>The cave the camera is in, and how far in (the dark goes by that).</summary>
        public Cave CameraCave { get; private set; }
        /// <summary>A block of rock's mesh is this big (for culling); blocks deep in are drawn within BlockRange.</summary>
        const float BlockSize = 24f, BlockRange = 150f, DecorRange = 90f;

        static Color C(string h) => Palette.Hex(h);
        static readonly Color RockA = C("#8c8f9b"), RockB = C("#6d717f"), RockWarm = C("#958c86"), Gravel = C("#a39d92"), Snow = C("#e4e9ef");
        static readonly Color Ice = C("#b4d6e8"), IceDeep = C("#86b6d2");
        /// <summary>What a cave's rock turns to away from the plain grey, by the cave: rust, slate, violet, moss-green.</summary>
        static readonly Color[] Veins = { C("#9a7a63"), C("#5f7385"), C("#7d6f8f"), C("#6f7f70") };

        public void Init(GameWorld w)
        {
            world = w;
            Layout = w.Terrain.Caves;
            if (Layout == null) { GD.Print("[caves] off"); return; }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Materials();
            // (the dripstone keeps off the rune stones: found before the threads ask for them)
            Runestones.Model.RuneStones.Get(w.HF);
            var made = new Made[Layout.Caves.Count];
            System.Threading.Tasks.Parallel.For(0, made.Length, i => made[i] = Make(Layout.Caves[i]));
            long ms = sw.ElapsedMilliseconds;
            int tris = 0, drip = 0, lights = 0;
            foreach (var m in made)
            {
                Put(m);
                tris += m.Tris; lights += m.Lights.Count;
                foreach (var p in m.Parts) drip += p.B.TriangleCount;
            }
            lantern = new OmniLight3D
            {
                Name = "Lantern", LightColor = C("#ffd59a"), LightEnergy = 0f, OmniRange = 9f, OmniAttenuation = 1.3f,
                ShadowEnabled = false, Position = new Vector3(0.25f, 1.55f, -0.3f), Visible = false,
            };
            w.Player.AddChild(lantern);
            GD.Print($"[caves] {Layout.Caves.Count} caves, {tris} triangles of rock, {drip} of what is in them, {lights} lights, in {sw.ElapsedMilliseconds} ms ({ms} off the main thread)");
        }

        /// <summary>A cave worked out, not yet in the world.</summary>
        sealed class Made
        {
            public Cave Cave;
            public CaveMesh Mesh;
            public int Tris;
            /// <summary>The mountain's own face round the mouth (drawn as the terrain is).</summary>
            public readonly List<NV> Outer = new();
            public readonly List<(string Name, Vector3[] V, Vector3[] N, Color[] C, bool Mouth)> Rock = new();
            public readonly List<(string Name, MeshBuilder B, bool Mouth, float Range)> Parts = new();
            public readonly List<(string Name, Color C, float Energy, float Range, float Fall, Vector3 At)> Lights = new();
            /// <summary>What stands in it, to bump into (the camera passes through: LayerProp).</summary>
            public Vector3[] Solid;
        }

        Made Make(Cave c)
        {
            var m = new Made { Cave = c, Mesh = CaveMesher.Build(c, Layout) };
            // (what of the rock lies outside the cave's air is the mountain's own face round the mouth: drawn as the terrain is,
            // so that the cliff runs on into it)
            var rock = m.Mesh.Rock;
            var inner = new List<int>();
            var outs = new sbyte[m.Mesh.Points];
            bool Out(int i)
            {
                ref var o = ref outs[m.Mesh.RockPoint[i]];
                if (o == 0) o = c.Air(rock[i].X, rock[i].Y, rock[i].Z) > Outside ? (sbyte)1 : (sbyte)-1;
                return o > 0;
            }
            for (int i = 0; i < rock.Count; i += 3)
                if (Out(i) && Out(i + 1) && Out(i + 2)) m.Outer.AddRange(new[] { rock[i], rock[i + 1], rock[i + 2] });
                else inner.Add(i);
            Rock(m, inner);
            Decor(m);
            return m;
        }

        readonly List<(Cave C, Node3D Inner)> inners = new();

        void Put(Made m)
        {
            var node = new Node3D { Name = "Cave_" + m.Cave.Index };
            AddChild(node);
            var inner = new Node3D { Name = "Inner", Visible = false };
            node.AddChild(inner);
            inners.Add((m.Cave, inner));
            foreach (var r in m.Rock)
            {
                var mi = new MeshInstance3D { Name = r.Name, Mesh = Arrays(r.V, r.N, r.C, null, rockMat) };
                // (the blocks at the mouth are seen from the valley, the rest only from inside; only the mouth's cast the sun's
                // shadow: inside, the mountain over it does)
                mi.VisibilityRangeEnd = r.Mouth ? MouthRange : BlockRange;
                mi.VisibilityRangeEndMargin = r.Mouth ? 0f : 20f;
                // (never nearer, whatever the graphics level: the sky would show where a hall's far wall is)
                GraphicsFeature.Keep(mi);
                mi.CastShadow = r.Mouth ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
                (r.Mouth ? node : inner).AddChild(mi);
            }
            Ground(node, m.Mesh.Ground, m.Outer);
            Collision(node, "Collision", m.Mesh.Rock.Concat(m.Mesh.Ground).Select(p => new Vector3(p.X, p.Y, p.Z)).ToArray(), Terrain.LayerWorld);
            if (m.Solid.Length > 0) Collision(node, "Dripstone", m.Solid, Terrain.LayerProp);
            foreach (var p in m.Parts)
            {
                if (p.B.IsEmpty) continue;
                var mi = p.B.ToInstance(p.Name, shadows: p.Mouth);
                mi.VisibilityRangeEnd = p.Range;
                (p.Mouth ? node : inner).AddChild(mi);
            }
            foreach (var l in m.Lights)
                inner.AddChild(new OmniLight3D
                {
                    Name = l.Name, LightColor = l.C, LightEnergy = l.Energy, OmniRange = l.Range, OmniAttenuation = l.Fall, ShadowEnabled = false,
                    DistanceFadeEnabled = true, DistanceFadeBegin = 45f, DistanceFadeLength = 15f, Position = l.At,
                });
        }

        // ------------------------------------------------------------------ the rock

        /// <summary>The rock's colour at a point (alpha: 1 - how icy, for the shader): grey stone in beds, each cave with a vein of its
        /// own, stained where water has run; ice and frost near the mouth, giving out deeper in; gravel on the floors and snow blown
        /// in at the mouth; dark in the crevices.</summary>
        static Color RockColor(Cave c, NV p, NV n, float open)
        {
            float n1 = Cave.Value3(p.X / 6f, p.Y / 4f, p.Z / 6f, c.Seed + 41), n2 = Cave.Value3(p.X / 1.6f, p.Y / 1.6f, p.Z / 1.6f, c.Seed + 42);
            float toMouth = new P2(p.X - c.Foot.X, p.Z - c.Foot.Z).Length, cold = Noise.Smooth(42f, 10f, toMouth);
            var col = RockA.Lerp(RockB, n1).Lerp(Veins[(c.Seed & 0x7fffffff) / 7 % Veins.Length], 0.25f + 0.45f * Noise.Smooth(0.4f, 0.75f, Cave.Value3(p.X / 9f, p.Y / 3f, p.Z / 9f, c.Seed + 43)));
            // beds: the hard ones paler
            float band = 0.5f + 0.5f * MathF.Sin(p.Y * 2.4f + n1 * 4f);
            col = col.Lerp(RockWarm, band * 0.25f).Darkened((1f - band) * 0.12f + 0.12f * n2);
            // lime where water has run: cream down the walls, in patches
            col = col.Lerp(DripstoneMeshes.Of(c).Mid, (1f - cold) * 0.42f * Noise.Smooth(0.58f, 0.8f, Cave.Value3(p.X / 2.2f, p.Y / 7f, p.Z / 2.2f, c.Seed + 45)));
            // ice: in veins, and frosting the ceilings
            float ice = Noise.Smooth(0.6f, 0.72f, Cave.Value3(p.X / 3.4f, p.Y / 2.6f, p.Z / 3.4f, c.Seed + 44)) + Math.Clamp(-n.Y, 0f, 1f) * 0.45f * Noise.Smooth(0.35f, 0.6f, n2);
            ice = Math.Clamp(ice * cold, 0f, 0.9f);
            col = col.Lerp(Ice.Lerp(IceDeep, n2), ice);
            // the floor
            float floor = Noise.Smooth(0.55f, 0.85f, n.Y);
            float snow = Noise.Smooth(13f, 3f, toMouth + n1 * 4f);
            col = col.Lerp(Gravel.Lerp(RockB, 0.15f + n2 * 0.6f).Lerp(Snow, snow), floor * 0.85f);
            ice = Mathf.Lerp(ice, snow * 0.4f, floor);
            // frost on the pillars' tops and along the ledges' edges over a chasm (seen in the dark)
            if (n.Y > 0.55f && c.PitAt(p.X, p.Z, 0.7f) is CaveRoom pit && p.Y > pit.Floor - 1f)
            {
                col = col.Lerp(Snow, 0.6f * floor);
                ice = MathF.Max(ice, 0.6f * floor);
            }
            // the crevices
            col = col.Darkened((1f - open) * 0.62f);
            return new Color(col.R, col.G, col.B, 1f - ice);
        }

        /// <summary>The lime round the root of every piece of dripstone: what drips there has run over the rock too, so the stone
        /// grows out of the ceiling and the floor and does not stand on them.</summary>
        sealed class Limes
        {
            const float Side = 2f, Spread = 1.1f;
            readonly Dictionary<(int, int), List<(NV At, float R)>> cells = new();
            readonly Color lime;

            public Limes(Cave c)
            {
                lime = DripstoneMeshes.Of(c).Root;
                foreach (var d in c.Dripstone.All)
                {
                    if (d.R < 0.09f || d.Kind is not (DripKind.Stalagmite or DripKind.Stalactite or DripKind.Column or DripKind.Curtain or DripKind.Basin)) continue;
                    Add(new NV(d.At.X, d.Y, d.At.Z), d.Kind == DripKind.Curtain ? 0.7f : d.R);
                    if (d.Kind == DripKind.Column) Add(new NV(d.At.X, d.Y + d.H, d.At.Z), d.R * 1.3f);
                }
            }

            void Add(NV at, float r)
            {
                int x0 = (int)MathF.Floor((at.X - r - Spread) / Side), x1 = (int)MathF.Floor((at.X + r + Spread) / Side), z0 = (int)MathF.Floor((at.Z - r - Spread) / Side), z1 = (int)MathF.Floor((at.Z + r + Spread) / Side);
                for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++)
                    {
                        if (!cells.TryGetValue((x, z), out var l)) cells[(x, z)] = l = new();
                        l.Add((at, r));
                    }
            }

            public Color On(Color col, NV p)
            {
                if (!cells.TryGetValue(((int)MathF.Floor(p.X / Side), (int)MathF.Floor(p.Z / Side)), out var l)) return col;
                float bare = 1f;
                foreach (var (at, r) in l) bare *= 1f - Noise.Smooth(Spread, 0.1f, (p - at).Length() - r) * Math.Clamp(r * 4f, 0.3f, 0.85f);
                var c = col.Lerp(lime, 1f - bare);
                return new Color(c.R, c.G, c.B, col.A);
            }
        }

        /// <summary>A triangle of rock this far outside the cave's air (at each corner) is the mountain's face, not the cave's.</summary>
        const float Outside = 0.08f;
        /// <summary>The cliff's grey (Shaders/terrain.gdshader's rock, about): the cave's rock turns to it at the rim of the mouth.</summary>
        static readonly Color Cliff = new(0.5f, 0.49f, 0.485f);
        /// <summary>How far the mouth's pieces (its ground, the face round it, its rock) are drawn: past where the terrain's
        /// near chunk with the hole for it is, wherever in the chunk the mouth is and at every graphics level (over 500 m a
        /// level does not bring it in), or the hole would show from afar.</summary>
        static readonly float MouthRange = Terrain.FarFrom + 100f;

        static void Rock(Made made, List<int> tris)
        {
            var c = made.Cave;
            var m = made.Mesh;
            var limes = new Limes(c);
            var colors = new Color?[m.Points];
            var blocks = new Dictionary<(int, int, int), List<int>>();
            foreach (int i in tris)
            {
                var ctr = (m.Rock[i] + m.Rock[i + 1] + m.Rock[i + 2]) / 3f;
                var key = ((int)MathF.Floor(ctr.X / BlockSize), (int)MathF.Floor(ctr.Y / BlockSize), (int)MathF.Floor(ctr.Z / BlockSize));
                if (!blocks.TryGetValue(key, out var l)) blocks[key] = l = new List<int>();
                l.Add(i);
            }
            foreach (var (key, list) in blocks)
            {
                int n = list.Count * 3;
                var v = new Vector3[n]; var nr = new Vector3[n]; var col = new Color[n];
                int k = 0;
                var lo = new NV(float.MaxValue); var hi = new NV(float.MinValue);
                foreach (int i in list)
                {
                    NV a = m.Rock[i], b = m.Rock[i + 1], cc = m.Rock[i + 2];
                    var fn = NV.Normalize(NV.Cross(b - a, cc - a));
                    if (float.IsNaN(fn.X)) fn = NV.UnitY;
                    // (the model's triangles turn counter-clockwise seen from the air; Godot's front faces clockwise)
                    foreach (int j in new[] { i, i + 2, i + 1 })
                    {
                        var p = m.Rock[j];
                        v[k] = new Vector3(p.X, p.Y, p.Z);
                        // (soft lumps, with a hint of the facets they are cut in)
                        var sn = NV.Dot(fn, m.RockNormal[j]) > 0.2f ? NV.Normalize(fn * 0.3f + m.RockNormal[j] * 0.7f) : fn;
                        nr[k] = new Vector3(sn.X, sn.Y, sn.Z);
                        col[k] = colors[m.RockPoint[j]] ??= limes.On(RockColor(c, p, m.RockNormal[j], m.RockOpen[j]), p).Lerp(Cliff, Noise.Smooth(-0.05f, Outside + 0.1f, c.Air(p.X, p.Y, p.Z)));
                        lo = NV.Min(lo, p); hi = NV.Max(hi, p);
                        k++;
                    }
                }
                var ctr = (lo + hi) * 0.5f;
                made.Rock.Add(($"Rock_{key.Item1}_{key.Item2}_{key.Item3}", v, nr, col, new P2(ctr.X - c.Foot.X, ctr.Z - c.Foot.Z).Length < BlockSize + 8f));
            }
            made.Tris = tris.Count;
        }

        static ArrayMesh Arrays(Vector3[] v, Vector3[] n, Color[] c, Vector2[] uv, Material mat)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = v;
            arrays[(int)Mesh.ArrayType.Normal] = n;
            arrays[(int)Mesh.ArrayType.Color] = c;
            if (uv != null) arrays[(int)Mesh.ArrayType.TexUV] = uv;
            var mesh = new ArrayMesh();
            PlainMeshes.AddSurface(mesh, arrays);
            mesh.SurfaceSetMaterial(0, mat);
            return mesh;
        }

        /// <summary>The ground at the mouth and the mountain's face round it: the ground's own normals, colours and grass /
        /// snow, blended over the heightfield's triangles the way the terrain's mesh blends them (the face's own normal where
        /// it stands off the heights).</summary>
        void Ground(Node3D node, List<NV> ground, List<NV> face)
        {
            var all = new List<NV>(ground);
            all.AddRange(face);
            if (all.Count == 0) return;
            var hf = world.HF;
            var terrain = world.Terrain;
            var looks = new Dictionary<(int, int), (Vector3 N, Color C, Vector2 UV)>();
            (Vector3 N, Color C, Vector2 UV) Look(int ix, int iz)
            {
                if (!looks.TryGetValue((ix, iz), out var l)) looks[(ix, iz)] = l = terrain.SampleLook(ix, iz);
                return l;
            }
            int n = all.Count;
            var v = new Vector3[n]; var nr = new Vector3[n]; var col = new Color[n]; var uv = new Vector2[n];
            for (int i = 0; i < n; i += 3)
            {
                // (counter-clockwise seen from above in the model, clockwise for Godot)
                var cx = (all[i].X + all[i + 1].X + all[i + 2].X) / 3f;
                var cz = (all[i].Z + all[i + 1].Z + all[i + 2].Z) / 3f;
                var fn = NV.Normalize(NV.Cross(all[i + 1] - all[i], all[i + 2] - all[i]));
                if (float.IsNaN(fn.X)) fn = NV.UnitY;
                int cix = (int)MathF.Floor((cx + WorldLayout.HalfSize) / WorldLayout.Cell), ciz = (int)MathF.Floor((cz - WorldLayout.MinZ) / WorldLayout.Cell);
                int o = 0;
                foreach (int j in new[] { i, i + 2, i + 1 })
                {
                    var p = all[j];
                    // the blend over the triangle of the cell the triangle is in (as Heightfield.Height splits it)
                    float tx = Math.Clamp((p.X + WorldLayout.HalfSize) / WorldLayout.Cell - cix, 0f, 1f), tz = Math.Clamp((p.Z - WorldLayout.MinZ) / WorldLayout.Cell - ciz, 0f, 1f);
                    var l00 = Look(cix, ciz);
                    (Vector3 N, Color C, Vector2 UV) b, c2; float wb, wc, w0;
                    if (tx >= tz) { b = Look(cix + 1, ciz); c2 = Look(cix + 1, ciz + 1); w0 = 1f - tx; wb = tx - tz; wc = tz; }
                    else { b = Look(cix + 1, ciz + 1); c2 = Look(cix, ciz + 1); w0 = 1f - tz; wb = tx; wc = tz - tx; }
                    v[i + o] = new Vector3(p.X, p.Y, p.Z);
                    nr[i + o] = i >= ground.Count && MathF.Abs(p.Y - hf.Height(p.X, p.Z)) > 0.25f ? new Vector3(fn.X, fn.Y, fn.Z) : (l00.N * w0 + b.N * wb + c2.N * wc).Normalized();
                    col[i + o] = l00.C * w0 + b.C * wb + c2.C * wc;
                    uv[i + o] = l00.UV * w0 + b.UV * wb + c2.UV * wc;
                    o++;
                }
            }
            var mi = new MeshInstance3D { Name = "Ground", Mesh = Arrays(v, nr, col, uv, terrain.GroundMaterial) };
            mi.VisibilityRangeEnd = MouthRange;
            node.AddChild(mi);
        }

        static void Collision(Node3D node, string name, Vector3[] faces, uint layer)
        {
            var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
            shape.SetFaces(faces);
            var body = new StaticBody3D { Name = name, CollisionLayer = layer, CollisionMask = 0 };
            body.AddChild(new CollisionShape3D { Shape = shape });
            node.AddChild(body);
        }

        // ------------------------------------------------------------------ the dark, the lantern

        public void Tick(double delta)
        {
            if (Layout == null) return;
            float dt = (float)Math.Min(delta, 0.1);
            var cam = world.Cam?.Camera;
            CameraCave = null;
            float camDepth = 0f;
            if (cam != null)
            {
                var cp = cam.GlobalPosition;
                CameraCave = Layout.At(cp.X, cp.Y, cp.Z, 0.6f);
                if (CameraCave != null) camDepth = Depth(CameraCave, cp);
            }
            // (what is deep in a cave is seen from in it, and from before its mouth)
            foreach (var (c, inner) in inners)
            {
                bool seen = CameraCave == c;
                if (!seen && cam != null)
                {
                    var off = new P2(cam.GlobalPosition.X - c.Foot.X, cam.GlobalPosition.Z - c.Foot.Z);
                    seen = off.Length < 55f && off.Dot(c.Dir) < 6f;
                }
                if (inner.Visible != seen) inner.Visible = seen;
            }
            var pp = world.Player.GlobalPosition;
            PlayerCave = Layout.At(pp.X, pp.Y + 0.6f, pp.Z, 0.6f);
            PlayerDepth = PlayerCave != null ? Depth(PlayerCave, pp) : 0f;
            // the dark comes on over the first twenty metres in from the mouth
            float want = CameraCave != null ? Noise.Smooth(3f, 22f, camDepth) : 0f;
            under = Mathf.MoveToward(under, want, dt * 0.8f);
            world.Time.Underground = under;
            float lamp = PlayerCave != null ? Noise.Smooth(2f, 9f, PlayerDepth) : 0f;
            lanternOn = Mathf.MoveToward(lanternOn, lamp, dt * 1.5f);
            lantern.Visible = lanternOn > 0.01f;
            // (a lantern's flicker)
            float t = (float)Time.GetTicksMsec() * 0.001f;
            lantern.LightEnergy = lanternOn * (1.35f + 0.06f * MathF.Sin(t * 7.3f) + 0.04f * MathF.Sin(t * 13.1f));
            ChasmTick(dt);
        }

        /// <summary>How far in from its mouth a point of a cave is (straight, from the foot of the cliff).</summary>
        public static float Depth(Cave c, Vector3 p) => new Vector3(p.X - c.Foot.X, (p.Y - c.MouthFloor) * 0.5f, p.Z - c.Foot.Z).Length();

        // ------------------------------------------------------------------ MCP

        public string StateKey => "cave";

        public JsonNode McpState() => PlayerCave == null ? null : new JsonObject
        {
            ["name"] = PlayerCave.Name, ["index"] = PlayerCave.Index, ["depth"] = Math.Round(PlayerDepth, 1),
            ["room"] = PlayerCave.RoomAt(world.Player.GlobalPosition.X, world.Player.GlobalPosition.Y, world.Player.GlobalPosition.Z),
            ["fall"] = FallPhase == CaveFallPhase.None ? null : FallPhase.ToString(),
        };

        Cave Find(McpArgs a)
        {
            if (Layout == null || Layout.Caves.Count == 0) throw new McpToolException("there are no caves in this world");
            var n = a.Node("cave");
            if (n == null)
            {
                var p = world.Player.GlobalPosition;
                Cave best = null; float bd = float.MaxValue;
                foreach (var c in Layout.Caves) { float d = new Vector2(c.Foot.X - p.X, c.Foot.Z - p.Z).Length(); if (d < bd) { bd = d; best = c; } }
                return best;
            }
            if (n is JsonValue v && v.TryGetValue(out int i))
                return i >= 0 && i < Layout.Caves.Count ? Layout.Caves[i] : throw new McpToolException($"no cave {i} (0..{Layout.Caves.Count - 1})");
            var name = n.ToString();
            return Layout.Caves.Find(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase) || c.Name.Contains(name, StringComparison.OrdinalIgnoreCase))
                ?? throw new McpToolException($"no cave called '{name}'");
        }

        JsonObject CaveJson(Cave c, bool full)
        {
            var p = world.Player.GlobalPosition;
            var o = new JsonObject
            {
                ["index"] = c.Index, ["name"] = c.Name,
                ["mouth"] = McpCtx.V3(new Vector3(c.Foot.X, c.MouthFloor, c.Foot.Z)),
                ["outside"] = McpCtx.V3(world.Terrain.OnGround(c.Outside.X, c.Outside.Z)),
                ["facing_in"] = Math.Round(Mathf.Atan2(-c.Dir.X, -c.Dir.Z), 3),
                ["from_the_valley"] = WorldLayout.Into(c.Outside.X, c.Outside.Z) < 3f,
                ["rooms"] = c.Rooms.Count, ["tunnels_m"] = Math.Round(c.Tunnels.ConvertAll(t => t.Length).Sum()),
                ["den"] = McpCtx.V3(new Vector3(c.Rooms[c.Den].At.X, c.Rooms[c.Den].Floor, c.Rooms[c.Den].At.Z)),
                ["bears"] = c.Bears, ["cubs"] = c.Cubs,
                ["chasm"] = ChasmJson(c),
                ["distance"] = Math.Round(new Vector2(c.Foot.X - p.X, c.Foot.Z - p.Z).Length()),
            };
            if (full)
            {
                var rooms = new JsonArray();
                foreach (var r in c.Rooms)
                    rooms.Add(new JsonObject { ["index"] = r.Index, ["kind"] = r.Kind.ToString(), ["at"] = McpCtx.V3(new Vector3(r.At.X, r.Floor, r.At.Z)), ["radius"] = Math.Round(r.Radius, 1), ["height"] = Math.Round(r.Height, 1), ["from"] = r.Parent });
                o["room_list"] = rooms;
            }
            return o;
        }

        /// <summary>A cave's chasm: its room, how far across and how deep, the room beyond, and the pillars in the order
        /// they are jumped (their tops, and the gap to each from the footing before).</summary>
        static JsonObject ChasmJson(Cave c)
        {
            var r = c.Rooms.Find(q => q.Pit != null);
            if (r == null) return null;
            var pit = r.Pit;
            var pillars = new JsonArray();
            P2? prev = null; float prevR = 0f;
            foreach (var q in pit.Pillars)
            {
                var at = new P2(q.X, q.Z);
                float gap = prev is P2 pp ? (at - pp).Length - prevR - q.R : r.Local(q.X, q.Z).U - q.R + pit.Half;
                pillars.Add(new JsonObject { ["at"] = McpCtx.V3(new Vector3(q.X, q.Top, q.Z)), ["radius"] = Math.Round(q.R, 2), ["gap"] = Math.Round(gap, 2) });
                prev = at; prevR = q.R;
            }
            var last = pit.Pillars[^1];
            return new JsonObject
            {
                ["room"] = r.Index, ["floor"] = Math.Round(r.Floor, 2), ["across_m"] = Math.Round(pit.Half * 2f, 1), ["deep_m"] = Math.Round(r.Floor - pit.Bottom, 1),
                ["beyond"] = c.Rooms.Find(q => q.Parent == r.Index)?.Index, ["pillars"] = pillars,
                ["last_gap"] = Math.Round(pit.Half - r.Local(last.X, last.Z).U - last.R, 2),
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("cave_list", "The caves of the mountains, nearest first: name, mouth (the foot of the cliff it opens in), where to stand outside " +
                "it and the yaw facing in, whether it opens from the valley floor or on a ledge one climbs to, how many rooms, the den, how many polar " +
                "bears (and cubs) live there. full: true lists every room.", S.Object(("full", S.Bool("List the rooms too."))), (c, a) =>
            {
                if (Layout == null) throw new McpToolException("the caves are turned off");
                var p = world.Player.GlobalPosition;
                var list = new List<Cave>(Layout.Caves);
                list.Sort((x, y) => new Vector2(x.Foot.X - p.X, x.Foot.Z - p.Z).Length().CompareTo(new Vector2(y.Foot.X - p.X, y.Foot.Z - p.Z).Length()));
                var arr = new JsonArray();
                foreach (var cv in list) arr.Add(CaveJson(cv, a.Bool("full", false)));
                return McpToolResult.Json(new JsonObject { ["caves"] = arr, ["report"] = CaveLayout.Report, ["in"] = PlayerCave?.Name });
            });
            r.AddSync("cave_go", "Stands the player at a cave (cave: index or name; default the nearest): where: outside (in front of the mouth, " +
                "facing in; the default), mouth (just inside), den (the polar bears' den), room (with room: its index), chasm (on the near " +
                "ledge of its chasm, facing across: input_hold move_forward + jump to cross), pit (over the chasm's pit: one falls in), or " +
                "beyond (the grotto past the chasm).", S.Object(
                ("cave", S.Any("Index or name.")), ("where", S.Str("outside, mouth, den, room, chasm, pit or beyond.", "outside", "mouth", "den", "room", "chasm", "pit", "beyond")),
                ("room", S.Int("A room's index (where: room)."))), (c, a) =>
            {
                var cv = Find(a);
                float face = Mathf.Atan2(-cv.Dir.X, -cv.Dir.Z);
                Vector3 to;
                switch (a.Str("where", "outside"))
                {
                    case "outside": to = world.Terrain.OnGround(cv.Outside.X, cv.Outside.Z) + Vector3.Up * 0.1f; break;
                    case "mouth":
                    {
                        var q = cv.Foot + cv.Dir * 3f;
                        to = new Vector3(q.X, cv.FloorAt(q.X, q.Z, cv.MouthFloor) + 0.1f, q.Z);
                        break;
                    }
                    case "den" or "room":
                    {
                        int ri = a.Str("where") == "den" ? cv.Den : a.Int("room", 0);
                        if (ri < 0 || ri >= cv.Rooms.Count) throw new McpToolException($"no room {ri} (0..{cv.Rooms.Count - 1})");
                        var rm = cv.Rooms[ri];
                        // (beside the middle, so as not to land on a bear)
                        var q = rm.At + new P2(rm.AxisX, rm.AxisZ) * (rm.RU * 0.45f);
                        to = new Vector3(q.X, cv.FloorAt(q.X, q.Z, rm.Floor) + 0.1f, q.Z);
                        var look = rm.At - q;
                        face = Mathf.Atan2(-look.X, -look.Z);
                        break;
                    }
                    case "chasm" or "pit" or "beyond":
                    {
                        var rm = cv.Rooms.Find(q => q.Pit != null) ?? throw new McpToolException($"{cv.Name} has no chasm");
                        if (a.Str("where") == "beyond") rm = cv.Rooms.Find(q => q.Parent == rm.Index);
                        bool pit = a.Str("where") == "pit";
                        var q = rm.Kind == RoomKind.Hoard ? rm.At + new P2(rm.AxisX, rm.AxisZ) * (rm.RU * 0.45f)
                            : rm.World(pit ? -rm.Pit.Half + 0.5f : -rm.Pit.Half - 1.1f, 0f);
                        to = new Vector3(q.X, pit ? rm.Floor + 0.6f : cv.FloorAt(q.X, q.Z, rm.Floor) + 0.1f, q.Z);
                        var look = rm.Kind == RoomKind.Hoard ? rm.At - q : new P2(rm.AxisX, rm.AxisZ);
                        face = Mathf.Atan2(-look.X, -look.Z);
                        break;
                    }
                    default: throw new McpToolException("where is outside, mouth, den, room, chasm, pit or beyond");
                }
                if (float.IsNaN(to.Y)) throw new McpToolException("found no floor there");
                world.Player.Teleport(to, face);
                world.Player.Rest();
                world.Cam.Yaw = face;
                world.Cam.Snap();
                return McpToolResult.Json(new JsonObject { ["cave"] = cv.Name, ["position"] = McpCtx.V3(to), ["facing"] = Math.Round(face, 3) });
            }, mutates: true);
            r.AddSync("cave_state", "Whether the player (and the camera) is in a cave: which, how far in from the mouth, the room or tunnel, how dark it " +
                "is (0 daylight .. 1 the cave's own dim light), the lantern's glow, and the nearest polar bear.", S.Object(), (c, a) =>
            {
                var p = world.Player.GlobalPosition;
                var o = new JsonObject
                {
                    ["in_cave"] = PlayerCave?.Name, ["depth"] = Math.Round(PlayerDepth, 1), ["camera_in_cave"] = CameraCave?.Name,
                    ["dark"] = Math.Round(under, 2), ["lantern"] = Math.Round(lanternOn, 2), ["covered_ground"] = Caverns.Covered(p.X, p.Z),
                    ["fall"] = FallPhase.ToString(), ["falls"] = Falls, ["fainted"] = world.Player.Fainted, ["on_floor"] = world.Player.IsOnFloor(),
                    ["position"] = McpCtx.V3(p),
                };
                if (PlayerCave != null)
                {
                    o["room"] = PlayerCave.RoomAt(p.X, p.Y, p.Z);
                    o["tunnel"] = PlayerCave.TunnelAt(p.X, p.Y, p.Z);
                    if (PlayerCave.PitAt(p.X, p.Z) is CaveRoom pr) o["over_pit"] = Math.Round(p.Y - pr.Floor, 2);
                }
                if (world.Feature<Ambient.AmbientFeature>() is Ambient.AmbientFeature amb)
                {
                    Ambient.Animal best = null; float bd = float.MaxValue;
                    foreach (var an in amb.Animals) if (an is Ambient.PolarBear && an.Position.DistanceTo(p) < bd) { bd = an.Position.DistanceTo(p); best = an; }
                    if (best != null) o["nearest_bear"] = new JsonObject { ["kind"] = best.Kind, ["position"] = McpCtx.V3(best.Position), ["state"] = best.State.ToString(), ["distance"] = Math.Round(bd, 1) };
                }
                return McpToolResult.Json(o);
            });
        }
    }
}
