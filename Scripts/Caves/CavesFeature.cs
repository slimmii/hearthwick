// The caves of the mountains in the game (Model/CaveLayout.cs lays them out, Model/CaveMesher.cs makes their surface):
// faceted rock, frosted and veined with ice, lumpy walls over flat floors; the piece of ground each mouth brings where
// the terrain has a hole for it (drawn with the ground's own material and colours, so the seam does not show); and
// what is in them: glowing crystals (each with its light), icicles from the ceilings, ice spikes and boulders along the
// walls, a frozen pool, and the polar bears' den (the bears themselves are ambient animals: Ambient/PolarBear.cs).
// The chasms, jumped across pillar to pillar, and what happens to whoever falls in: CavesFeature.Chasm.cs.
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

        static ShaderMaterial rockMat, iceMat;
        static readonly Dictionary<int, ShaderMaterial> glowMats = new();

        static Color C(string h) => Palette.Hex(h);
        static readonly Color RockA = C("#8c8f9b"), RockB = C("#6d717f"), RockWarm = C("#958c86"), Gravel = C("#a39d92"), Snow = C("#e4e9ef");
        static readonly Color Ice = C("#b4d6e8"), IceDeep = C("#86b6d2"), IceSpike = C("#cfe6f2"), Boulder = C("#7d808b");
        static readonly Color[] Glows = { C("#86dcff"), C("#7cf2d6"), C("#c0a4ff") };

        System.Threading.Tasks.Task<Made[]> making;

        public void Prepare(GameWorld w)
        {
            world = w;
            Layout = w.Terrain.Caves;
            if (Layout == null) return;
            var caves = Layout.Caves;
            making = System.Threading.Tasks.Task.Run(() =>
            {
                var made = new Made[caves.Count];
                System.Threading.Tasks.Parallel.For(0, caves.Count, i => made[i] = Make(caves[i]));
                return made;
            });
        }

        public void Init(GameWorld w)
        {
            world = w;
            Layout = w.Terrain.Caves;
            if (Layout == null) { GD.Print("[caves] off"); return; }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            rockMat ??= Toon(0f);
            iceMat ??= Toon(0.45f);
            int tris = 0, lights = 0;
            // what the caves are made of (meshes, colours, collision) is worked out for all of them at once on worker
            // threads from Prepare on; the nodes are made here, cave after cave, as before
            var caves = Layout.Caves;
            if (making == null) Prepare(w);
            var made = making.Result;
            making = null;
            long waited = sw.ElapsedMilliseconds;
            for (int i = 0; i < caves.Count; i++)
            {
                var c = caves[i];
                var node = new Node3D { Name = "Cave_" + c.Index };
                AddChild(node);
                tris += Rock(node, c, made[i].Blocks, made[i].RockTris);
                if (made[i].Ground is { } g)
                {
                    var mi = new MeshInstance3D { Name = "Ground", Mesh = Arrays(g.V, g.N, g.C, g.UV, world.Terrain.GroundMaterial) };
                    mi.VisibilityRangeEnd = Terrain.FarFrom; mi.VisibilityRangeEndMargin = 24f;
                    node.AddChild(mi);
                }
                Collision(node, made[i].Faces);
                lights += Decor(node, c);
            }
            lantern = new OmniLight3D
            {
                Name = "Lantern", LightColor = C("#ffd59a"), LightEnergy = 0f, OmniRange = 9f, OmniAttenuation = 1.3f,
                ShadowEnabled = false, Position = new Vector3(0.25f, 1.55f, -0.3f), Visible = false,
            };
            w.Player.AddChild(lantern);
            GD.Print($"[caves] {Layout.Caves.Count} caves, {tris} triangles of rock, {lights} lights, in {sw.ElapsedMilliseconds} ms ({waited} ms of it waiting for the meshes)");
        }

        /// <summary>A cave's meshes' data (any thread): the rock's blocks, the ground at the mouth and the collision's faces.</summary>
        sealed record Made(List<RockBlock> Blocks, int RockTris, MeshArrays Ground, Vector3[] Faces);
        sealed record RockBlock((int, int, int) Key, Vector3[] V, Vector3[] N, Color[] C, NV Lo, NV Hi);
        sealed record MeshArrays(Vector3[] V, Vector3[] N, Color[] C, Vector2[] UV);

        Made Make(Cave c)
        {
            var mesh = CaveMesher.Build(c, Layout);
            // (what of the rock lies outside the cave's air is the mountain's own face round the mouth: drawn as
            // the terrain is, so that the cliff runs on into it)
            var outer = new List<NV>();
            var inner = new List<int>();
            for (int i = 0; i < mesh.Rock.Count; i += 3)
            {
                if (c.Air(mesh.Rock[i].X, mesh.Rock[i].Y, mesh.Rock[i].Z) > Outside && c.Air(mesh.Rock[i + 1].X, mesh.Rock[i + 1].Y, mesh.Rock[i + 1].Z) > Outside
                    && c.Air(mesh.Rock[i + 2].X, mesh.Rock[i + 2].Y, mesh.Rock[i + 2].Z) > Outside)
                    outer.AddRange(new[] { mesh.Rock[i], mesh.Rock[i + 1], mesh.Rock[i + 2] });
                else inner.Add(i);
            }
            return new Made(RockBlocks(c, mesh, inner), inner.Count, Ground(mesh.Ground, outer), Faces(mesh));
        }

        static ShaderMaterial Toon(float rim)
        {
            var m = new ShaderMaterial { Shader = Mat.ToonShader };
            m.SetShaderParameter("rim", rim);
            return m;
        }

        static ShaderMaterial Glow(int k)
        {
            if (glowMats.TryGetValue(k, out var m)) return m;
            m = Toon(0.3f);
            m.SetShaderParameter("emission", Glows[k] * 0.85f);
            return glowMats[k] = m;
        }

        // ------------------------------------------------------------------ the rock

        /// <summary>The rock's colour at a point: grey-blue stone in bands, veins and frost of ice (thicker overhead), gravel
        /// on the floors and snow blown in at the mouth; dark in the crevices.</summary>
        static Color RockColor(Cave c, NV p, NV n, float open)
        {
            float n1 = Cave.Value3(p.X / 6f, p.Y / 4f, p.Z / 6f, c.Seed + 41), n2 = Cave.Value3(p.X / 1.6f, p.Y / 1.6f, p.Z / 1.6f, c.Seed + 42);
            var col = RockA.Lerp(RockB, n1);
            col = col.Lerp(RockWarm, Noise.Smooth(0.55f, 0.8f, Cave.Value3(p.X / 9f, p.Y / 9f, p.Z / 9f, c.Seed + 43)) * 0.5f);
            // strata
            float band = 0.5f + 0.5f * MathF.Sin(p.Y * 2.4f + n1 * 4f);
            col = col.Lightened(band * 0.06f).Darkened((1f - band) * 0.04f) .Lerp(RockB, (n2 - 0.5f) * 0.3f + 0.15f);
            // ice: in veins, and frosting the ceilings
            float ice = Noise.Smooth(0.6f, 0.72f, Cave.Value3(p.X / 3.4f, p.Y / 2.6f, p.Z / 3.4f, c.Seed + 44)) + Math.Clamp(-n.Y, 0f, 1f) * 0.45f * Noise.Smooth(0.35f, 0.6f, n2);
            col = col.Lerp(Ice.Lerp(IceDeep, n2), Math.Clamp(ice, 0f, 0.9f));
            // the floor
            float floor = Noise.Smooth(0.55f, 0.85f, n.Y);
            float toMouth = new P2(p.X - c.Foot.X, p.Z - c.Foot.Z).Length;
            var fcol = Gravel.Lerp(RockB, n2 * 0.5f).Lerp(Snow, Noise.Smooth(13f, 3f, toMouth + n1 * 4f));
            col = col.Lerp(fcol, floor * 0.85f);
            // frost on the pillars' tops and along the ledges' edges over a chasm (seen in the dark)
            if (n.Y > 0.55f && c.PitAt(p.X, p.Z, 0.7f) is CaveRoom pit && p.Y > pit.Floor - 1f)
                col = col.Lerp(Snow, 0.6f * Noise.Smooth(0.55f, 0.85f, n.Y));
            // the crevices
            return col.Darkened((1f - open) * 0.62f);
        }

        /// <summary>A triangle of rock this far outside the cave's air (at each corner) is the mountain's face, not the cave's.</summary>
        const float Outside = 0.08f;
        /// <summary>The cliff's grey (Shaders/terrain.gdshader's rock, about): the cave's rock turns to it at the rim of the mouth.</summary>
        static readonly Color Cliff = new(0.5f, 0.49f, 0.485f);

        List<RockBlock> RockBlocks(Cave c, CaveMesh m, List<int> tris)
        {
            var blocks = new Dictionary<(int, int, int), List<int>>();
            foreach (int i in tris)
            {
                var ctr = (m.Rock[i] + m.Rock[i + 1] + m.Rock[i + 2]) / 3f;
                var key = ((int)MathF.Floor(ctr.X / BlockSize), (int)MathF.Floor(ctr.Y / BlockSize), (int)MathF.Floor(ctr.Z / BlockSize));
                if (!blocks.TryGetValue(key, out var l)) blocks[key] = l = new List<int>();
                l.Add(i);
            }
            var r = new List<RockBlock>(blocks.Count);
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
                        nr[k] = new Vector3(fn.X, fn.Y, fn.Z);
                        col[k] = RockColor(c, p, m.RockNormal[j], m.RockOpen[j]).Lerp(Cliff, Noise.Smooth(-0.05f, Outside + 0.1f, c.Air(p.X, p.Y, p.Z)));
                        lo = NV.Min(lo, p); hi = NV.Max(hi, p);
                        k++;
                    }
                }
                r.Add(new RockBlock(key, v, nr, col, lo, hi));
            }
            return r;
        }

        int Rock(Node3D node, Cave c, List<RockBlock> blocks, int tris)
        {
            foreach (var (key, v, nr, col, lo, hi) in blocks)
            {
                var mi = new MeshInstance3D { Name = $"Rock_{key.Item1}_{key.Item2}_{key.Item3}", Mesh = Arrays(v, nr, col, null, rockMat) };
                // (the blocks at the mouth are seen from the valley, the rest only from inside; only the mouth's cast
                // the sun's shadow: inside, the mountain over it does)
                var ctr = (lo + hi) * 0.5f;
                bool mouth = new P2(ctr.X - c.Foot.X, ctr.Z - c.Foot.Z).Length < BlockSize + 8f;
                mi.VisibilityRangeEnd = mouth ? Terrain.FarFrom + 30f : BlockRange;
                mi.VisibilityRangeEndMargin = 20f;
                mi.CastShadow = mouth ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
                node.AddChild(mi);
            }
            return tris;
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
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            mesh.SurfaceSetMaterial(0, mat);
            return mesh;
        }

        /// <summary>The ground at the mouth and the mountain's face round it: the ground's own normals, colours and grass /
        /// snow, blended over the heightfield's triangles the way the terrain's mesh blends them (the face's own normal where
        /// it stands off the heights).</summary>
        MeshArrays Ground(List<NV> ground, List<NV> face)
        {
            var all = new List<NV>(ground);
            all.AddRange(face);
            if (all.Count == 0) return null;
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
            return new MeshArrays(v, nr, col, uv);
        }

        static Vector3[] Faces(CaveMesh m)
        {
            var faces = new Vector3[m.Rock.Count + m.Ground.Count];
            int k = 0;
            foreach (var p in m.Rock) faces[k++] = new Vector3(p.X, p.Y, p.Z);
            foreach (var p in m.Ground) faces[k++] = new Vector3(p.X, p.Y, p.Z);
            return faces;
        }

        void Collision(Node3D node, Vector3[] faces)
        {
            var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
            shape.SetFaces(faces);
            var body = new StaticBody3D { Name = "Collision", CollisionLayer = Terrain.LayerWorld, CollisionMask = 0 };
            body.AddChild(new CollisionShape3D { Shape = shape });
            node.AddChild(body);
        }

        // ------------------------------------------------------------------ what is in them

        /// <summary>The ceiling over (x, z) from a floor (the first rock going up), or NaN.</summary>
        static float CeilingAt(Cave c, float x, float z, float floor)
        {
            for (float y = floor + 1f; y < floor + 14f; y += 0.2f)
                if (c.Air(x, y, z) > 0f) return y;
            return float.NaN;
        }

        /// <summary>Where the wall begins going out from a room's middle along a direction, at a height over the floor.</summary>
        static P2 WallToward(Cave c, CaveRoom r, P2 d, float up)
        {
            float max = MathF.Max(r.RU, r.RV) + 4f;
            for (float t = 1f; t < max; t += 0.25f)
            {
                var q = r.At + d * t;
                if (c.Air(q.X, r.Floor + up, q.Z) > -0.15f) return r.At + d * MathF.Max(0f, t - 0.25f);
            }
            return r.At + d * max;
        }

        int Decor(Node3D node, Cave c)
        {
            var rnd = new Random(c.Seed + 77);
            var rock = new MeshBuilder(rockMat);
            var ice = new MeshBuilder(iceMat);
            var glow = new MeshBuilder[Glows.Length];
            int lights = 0;
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Vector3 V(P2 p, float y) => new(p.X, y, p.Z);

            foreach (var r in c.Rooms)
            {
                float area = MathF.PI * r.RU * r.RV;
                // icicles from the ceiling, and ice spikes under some of them
                int icicles = Math.Min(28, (int)(area / 7f));
                for (int i = 0; i < icicles; i++)
                {
                    float a = R(0f, MathF.Tau), f = MathF.Sqrt(R(0.05f, 0.95f));
                    var q = r.At + new P2(MathF.Cos(a) * r.RU * f * 0.9f, MathF.Sin(a) * r.RV * f * 0.9f);
                    float floor = c.FloorAt(q.X, q.Z, r.Floor);
                    if (float.IsNaN(floor)) continue;
                    float ceil = CeilingAt(c, q.X, q.Z, floor);
                    if (float.IsNaN(ceil) || ceil - floor < 3f) continue;
                    float len = R(0.35f, 1.5f) * MathF.Min(1f, (ceil - floor - 2.4f) / 1.6f);
                    if (len < 0.25f) continue;
                    var top = V(q, ceil + 0.25f);
                    ice.Cylinder(top, top + new Vector3(R(-0.05f, 0.05f), -len - 0.25f, R(-0.05f, 0.05f)), R(0.07f, 0.16f), 0f, IceSpike, 5, false, false, smooth: false);
                    // (under some, where they drip, a few spikes of ice grow up from the floor)
                    if (rnd.NextDouble() < 0.12 && r.Kind != RoomKind.Chasm)
                        for (int s = 1 + rnd.Next(3), j = 0; j < s; j++)
                        {
                            var foot = V(q + new P2(R(-0.35f, 0.35f), R(-0.35f, 0.35f)), floor - 0.05f);
                            float hgt = R(0.25f, 0.7f) / (1 + j * 0.6f);
                            ice.Cylinder(foot, foot + new Vector3(R(-0.06f, 0.06f), hgt, R(-0.06f, 0.06f)), hgt * 0.28f, 0f, IceSpike.Darkened(0.06f), 5, false, false, smooth: false);
                        }
                }
                // boulders and spikes along the walls
                int boulders = 2 + rnd.Next(4);
                for (int i = 0; i < boulders; i++)
                {
                    var d = new P2(MathF.Cos(R(0f, MathF.Tau)), 0f);
                    d = new P2(d.X, MathF.Sin(MathF.Acos(Math.Clamp(d.X, -1f, 1f))) * (rnd.NextDouble() < 0.5 ? -1f : 1f));
                    var at = WallToward(c, r, d, 0.6f) - d * R(0.3f, 0.9f);
                    if (r.Kind == RoomKind.Den && (at - r.At).Length < 3.5f) continue;
                    float floor = c.FloorAt(at.X, at.Z, r.Floor);
                    if (float.IsNaN(floor)) continue;
                    float s = R(0.35f, 0.9f);
                    rock.Lump(V(at, floor + s * 0.45f), new Vector3(s, s * R(0.55f, 0.85f), s * R(0.75f, 1.1f)), Boulder.Lerp(RockB, R(0f, 0.5f)), rnd.Next(), 1, 0.2f);
                }
                // crystals: in the grottoes, now and then elsewhere; each cluster lights its corner
                int clusters = r.Kind switch
                {
                    RoomKind.Grotto => 2 + rnd.Next(2), RoomKind.Hoard => 2, RoomKind.Den => 1, RoomKind.Chasm => 0,
                    _ => rnd.NextDouble() < 0.35 ? 1 : 0,
                };
                for (int i = 0; i < clusters; i++)
                {
                    float a = R(0f, MathF.Tau);
                    var d = new P2(MathF.Cos(a), MathF.Sin(a));
                    var at = WallToward(c, r, d, 0.5f) - d * 0.35f;
                    float floor = c.FloorAt(at.X, at.Z, r.Floor);
                    if (float.IsNaN(floor)) continue;
                    int k = rnd.Next(Glows.Length);
                    var g = glow[k] ??= new MeshBuilder(Glow(k));
                    Crystals(g, V(at, floor - 0.1f), d * -1f, rnd, Glows[k]);
                    var l = new OmniLight3D
                    {
                        Name = "CrystalLight", LightColor = Glows[k], LightEnergy = 1.7f, OmniRange = 7.5f, OmniAttenuation = 1.4f, ShadowEnabled = false,
                        DistanceFadeEnabled = true, DistanceFadeBegin = 45f, DistanceFadeLength = 15f,
                        Position = V(at - d * 0.9f, floor + 1.1f),
                    };
                    node.AddChild(l);
                    lights++;
                }
                if (r.Pit != null) lights += ChasmDecor(node, c, r, rnd, glow, rock);
                // beyond a chasm: a great cluster of crystals in the middle, the prize for getting across
                if (r.Kind == RoomKind.Hoard)
                {
                    float floor = c.FloorAt(r.At.X, r.At.Z, r.Floor);
                    if (!float.IsNaN(floor))
                    {
                        int k = rnd.Next(Glows.Length);
                        var g = glow[k] ??= new MeshBuilder(Glow(k));
                        for (int i = 0; i < 3; i++)
                        {
                            float a = i * MathF.Tau / 3f + R(-0.3f, 0.3f);
                            var d = new P2(MathF.Cos(a), MathF.Sin(a));
                            Crystals(g, V(r.At + d * 0.35f, floor - 0.1f), d, rnd, Glows[k], 1.6f);
                        }
                        node.AddChild(new OmniLight3D
                        {
                            Name = "HoardLight", LightColor = Glows[k], LightEnergy = 2.2f, OmniRange = 9f, OmniAttenuation = 1.3f, ShadowEnabled = false,
                            DistanceFadeEnabled = true, DistanceFadeBegin = 45f, DistanceFadeLength = 15f, Position = V(r.At, floor + 2.6f),
                        });
                        lights++;
                    }
                }
                // a frozen pool
                if (r.Kind == RoomKind.Pool)
                {
                    float floor = c.FloorAt(r.At.X, r.At.Z, r.Floor);
                    if (!float.IsNaN(floor)) Pool(ice, V(r.At, floor + 0.04f), r, rnd);
                }
                // the den: a hollow of packed snow, and what is left of their suppers
                if (r.Kind == RoomKind.Den)
                {
                    float floor = c.FloorAt(r.At.X, r.At.Z, r.Floor);
                    if (!float.IsNaN(floor))
                    {
                        var snow = new MeshBuilder(rockMat);
                        // (a low rim, lumps of it round the hollow they sleep in)
                        for (int i = 0; i < 16; i++)
                        {
                            float a = i * MathF.Tau / 16f + R(-0.1f, 0.1f), rr = R(2.2f, 2.5f);
                            var q = r.At + new P2(MathF.Cos(a) * rr, MathF.Sin(a) * rr);
                            float fy = c.FloorAt(q.X, q.Z, floor);
                            if (float.IsNaN(fy)) continue;
                            float along = R(0.5f, 0.65f);
                            var lump = new Vector3(along * MathF.Abs(MathF.Sin(a)) + 0.3f * MathF.Abs(MathF.Cos(a)), R(0.14f, 0.22f), along * MathF.Abs(MathF.Cos(a)) + 0.3f * MathF.Abs(MathF.Sin(a)));
                            snow.Lump(V(q, fy - 0.02f), lump, Snow.Darkened(R(0f, 0.08f)), rnd.Next(), 1, 0.15f);
                        }
                        for (int i = 0; i < 3; i++)
                        {
                            float a = R(0f, MathF.Tau), rr = R(3.2f, 4.2f);
                            var q = r.At + new P2(MathF.Cos(a) * rr, MathF.Sin(a) * rr);
                            float fy = c.FloorAt(q.X, q.Z, floor);
                            if (!float.IsNaN(fy)) FishBones(snow, V(q, fy + 0.03f), R(0f, MathF.Tau));
                        }
                        AddMesh(node, snow, "Den", true);
                    }
                }
            }
            // the mouth: icicles along its arch, drifts blown in on its floor
            for (int i = 0; i < 14; i++)
            {
                var q = c.Foot + c.Dir * R(0.4f, 3.2f) + c.Dir.Right * R(-2f, 2f);
                float ceil = CeilingAt(c, q.X, q.Z, c.MouthFloor);
                if (float.IsNaN(ceil) || !c.Holds(q.X, ceil - 0.3f, q.Z, 0.5f)) continue;
                var top = V(q, ceil + 0.2f);
                ice.Cylinder(top, top + Vector3.Down * R(0.4f, 1.3f), R(0.06f, 0.13f), 0f, IceSpike, 5, false, false, smooth: false);
            }
            var drifts = new MeshBuilder(rockMat);
            for (int i = 0; i < 6; i++)
            {
                var q = c.Foot + c.Dir * R(0.5f, 7f) + c.Dir.Right * ((i % 2 == 0 ? -1f : 1f) * R(1.1f, 1.9f));
                float fy = c.FloorAt(q.X, q.Z, c.MouthFloor);
                if (float.IsNaN(fy)) continue;
                drifts.Lump(V(q, fy - 0.05f), new Vector3(R(0.5f, 0.9f), R(0.2f, 0.35f), R(0.5f, 0.9f)), Snow, rnd.Next(), 1, 0.12f);
            }
            AddMesh(node, drifts, "Drifts", true);
            AddMesh(node, rock, "Boulders", false);
            AddMesh(node, ice, "Ice", false);
            for (int k = 0; k < glow.Length; k++) if (glow[k] != null) AddMesh(node, glow[k], "Crystals" + k, false);
            return lights;
        }

        void AddMesh(Node3D node, MeshBuilder b, string name, bool mouth)
        {
            if (b.IsEmpty) return;
            var mi = b.ToInstance(name, shadows: mouth);
            mi.VisibilityRangeEnd = mouth ? Terrain.FarFrom : DecorRange;
            node.AddChild(mi);
        }

        /// <summary>A cluster of crystals at a wall's foot, leaning out from it: hexagonal prisms with pointed tips (`size`
        /// scales them).</summary>
        static void Crystals(MeshBuilder b, Vector3 at, P2 outward, Random rnd, Color col, float size = 1f)
        {
            int n = 4 + rnd.Next(4);
            for (int i = 0; i < n; i++)
            {
                float lean = 0.25f + (float)rnd.NextDouble() * 0.6f, spin = ((float)rnd.NextDouble() - 0.5f) * 1.6f;
                var d = new Vector3(outward.X, 0, outward.Z).Rotated(Vector3.Up, spin) * MathF.Sin(lean) + Vector3.Up * MathF.Cos(lean);
                float len = (0.45f + (float)rnd.NextDouble() * (i == 0 ? 1.2f : 0.7f)) * size, r = 0.07f * size + len * 0.09f;
                var foot = at + new Vector3(((float)rnd.NextDouble() - 0.5f) * 0.6f, 0, ((float)rnd.NextDouble() - 0.5f) * 0.6f) * size;
                var shoulder = foot + d * len;
                var c2 = col.Lightened(0.1f * (float)rnd.NextDouble());
                b.Cylinder(foot, shoulder, r, r * 0.92f, c2, 6, false, false, smooth: false);
                b.Cylinder(shoulder, shoulder + d * r * 2.2f, r * 0.92f, 0f, c2.Lightened(0.15f), 6, false, false, smooth: false);
            }
        }

        /// <summary>A chasm's own: a little cluster of crystals glowing on the side of every pillar just under its top (so
        /// the next footing is seen in the dark), and down at the bottom of the pit, far below, crystals and their cold
        /// light (so it is seen how deep it goes) among fallen rocks.</summary>
        int ChasmDecor(Node3D node, Cave c, CaveRoom r, Random rnd, MeshBuilder[] glow, MeshBuilder rock)
        {
            var pit = r.Pit;
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            int k = rnd.Next(Glows.Length);
            var g = glow[k] ??= new MeshBuilder(Glow(k));
            var axis = new P2(r.AxisX, r.AxisZ);
            foreach (var q in pit.Pillars)
            {
                // (on the side away from the way across, so it does not stand in the way of the eye)
                var (_, v) = r.Local(q.X, q.Z);
                var out1 = (axis.Right * (v >= 0f ? 1f : -1f) + axis * R(-0.5f, 0.5f)).Normalized;
                // (its foot sunk in the rock)
                var foot = new P2(q.X, q.Z) + out1 * (q.R - 0.3f);
                Crystals(g, new Vector3(foot.X, q.Top - 0.6f, foot.Z), out1, rnd, Glows[k], 0.45f);
            }
            float bottom = pit.Bottom + 0.1f;
            for (int i = 0; i < 3; i++)
            {
                var at = r.World(R(-pit.Half, pit.Half) * 0.7f, R(-0.4f, 0.4f) * r.RV);
                float fy = c.FloorAt(at.X, at.Z, bottom + 1f);
                if (float.IsNaN(fy)) continue;
                float a = R(0f, MathF.Tau);
                Crystals(g, new Vector3(at.X, fy - 0.1f, at.Z), new P2(MathF.Cos(a), MathF.Sin(a)), rnd, Glows[k], 1.2f);
            }
            for (int i = 0; i < 6; i++)
            {
                var at = r.World(R(-pit.Half, pit.Half), R(-0.6f, 0.6f) * r.RV);
                float fy = c.FloorAt(at.X, at.Z, bottom + 1f), sz = R(0.5f, 1.2f);
                if (!float.IsNaN(fy)) rock.Lump(new Vector3(at.X, fy + sz * 0.3f, at.Z), new Vector3(sz, sz * 0.6f, sz * 0.9f), Boulder.Darkened(0.2f), rnd.Next(), 1, 0.2f);
            }
            // a cold light high over the middle, so the pillars' frosted tops stand out of the dark
            node.AddChild(new OmniLight3D
            {
                Name = "ChasmLight", LightColor = Glows[k].Lerp(Colors.White, 0.5f), LightEnergy = 1.3f, OmniRange = 14f, OmniAttenuation = 0.9f, ShadowEnabled = false,
                DistanceFadeEnabled = true, DistanceFadeBegin = 45f, DistanceFadeLength = 15f, Position = new Vector3(r.At.X, r.Floor + 4.2f, r.At.Z),
            });
            node.AddChild(new OmniLight3D
            {
                Name = "PitLight", LightColor = Glows[k], LightEnergy = 1.6f, OmniRange = 9f, OmniAttenuation = 1.2f, ShadowEnabled = false,
                DistanceFadeEnabled = true, DistanceFadeBegin = 45f, DistanceFadeLength = 15f, Position = new Vector3(r.At.X, bottom + 2.5f, r.At.Z),
            });
            return 1;
        }

        /// <summary>A frozen pool: a flat sheet of ice with a ragged shore, in the middle of a room.</summary>
        static void Pool(MeshBuilder b, Vector3 c, CaveRoom r, Random rnd)
        {
            const int n = 18;
            float ru = r.RU * 0.5f, rv = r.RV * 0.5f;
            var rim = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = i * MathF.Tau / n, k = 0.75f + 0.25f * (float)rnd.NextDouble();
                float u = MathF.Cos(a) * ru * k, v = MathF.Sin(a) * rv * k;
                rim[i] = c + new Vector3(u * r.AxisX - v * r.AxisZ, 0, u * r.AxisZ + v * r.AxisX);
            }
            for (int i = 0; i < n; i++)
            {
                var a = rim[i]; var bb = rim[(i + 1) % n];
                b.Triangle(c, bb, a, (i % 3 == 0 ? Ice : IceSpike).Lerp(IceDeep, 0.25f), Vector3.Up);
            }
        }

        /// <summary>A fish's bones: a spine, ribs, a head.</summary>
        static void FishBones(MeshBuilder b, Vector3 at, float yaw)
        {
            var bone = C("#e8e2d2");
            var f = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)); var s = new Vector3(f.Z, 0, -f.X);
            b.Cylinder(at - f * 0.2f, at + f * 0.2f, 0.012f, 0.012f, bone, 4, false, false);
            for (int i = -2; i <= 2; i++)
            {
                var p = at + f * (i * 0.06f);
                b.Cylinder(p, p + s * 0.07f + f * 0.02f, 0.008f, 0.004f, bone, 3, false, false);
                b.Cylinder(p, p - s * 0.07f + f * 0.02f, 0.008f, 0.004f, bone, 3, false, false);
            }
            b.Ellipsoid(at + f * 0.24f, new Vector3(0.04f, 0.03f, 0.05f), bone, 4, 6);
            b.Triangle(at - f * 0.2f, at - f * 0.29f + s * 0.06f, at - f * 0.29f - s * 0.06f, bone, Vector3.Up);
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
