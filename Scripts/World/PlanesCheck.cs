// Do two faces lie in one plane, one over the other? Then the renderer cannot tell which is in front, and the spot flickers as the
// camera moves (z-fighting). MCP `planes_check`: every mesh that stands round a place (the near versions; what is hidden is left out)
// is taken apart into its triangles, and those that overlap in one plane, look the same way and differ in colour or material are
// listed with where they are, how large the spot is and whose they are. What nobody can see (inside a wall, under a floor) is
// left out: rays from the spot must get away. It needs no screen. A test: nothing of it runs in play.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Mcp;

namespace Hearthwick.World
{
    public static class PlanesCheck
    {
        /// <summary>No more triangles than this at a time (some 150 bytes each).</summary>
        const int Most = 6_000_000;

        struct Face
        {
            public Vector3 A, B, C, N;
            public Color Ca, Cb, Cc;
            public float D;
            public int Of, Line;
            public bool Both;
        }

        /// <summary>A surface of a node: whose it is, what it is made of.</summary>
        sealed class Source { public string Name; public Material Mat; public bool Both, Clear; public Transform3D Inv; }

        sealed class Spot { public double Area; public Vector3 At, N; public float Gap, Best; public int Pairs; public Source A, B; public Color Ca, Cb; public float Open; public int La, Lb; }

        /// <summary>What a material does with the back of a face, and whether it is seen through.</summary>
        static (bool Both, bool Clear, bool Skip) Kind(Material m, Dictionary<Material, (bool, bool, bool)> known)
        {
            if (m == null) return (false, false, false);
            if (known.TryGetValue(m, out var k)) return k;
            if (m is ShaderMaterial sm)
            {
                var code = sm.Shader?.Code ?? "";
                int at = code.IndexOf("render_mode", StringComparison.Ordinal);
                var mode = at < 0 ? "" : code.Substring(at, Math.Max(0, code.IndexOf(';', at) - at));
                k = (mode.Contains("cull_disabled"), mode.Contains("depth_draw_never") || mode.Contains("blend_"), mode.Contains("depth_test_disabled"));
            }
            else if (m is BaseMaterial3D bm) k = (bm.CullMode == BaseMaterial3D.CullModeEnum.Disabled, bm.Transparency != BaseMaterial3D.TransparencyEnum.Disabled, bm.NoDepthTest);
            return known[m] = k;
        }

        /// <summary>Goes through what stands within r of a place. tol: how far apart two planes may be to count (metres); least: the
        /// smallest spot told of (square metres); differ: how different the colours must be (0..1).</summary>
        public static async Task<JsonObject> Run(McpCtx c, Node root, Vector3 at, float r, float tol, float least, float differ, string only, bool hidden, int most, bool plants = false, bool far = false)
        {
            var clock = Stopwatch.StartNew();
            var faces = new List<Face>();
            var from = new List<Source>();
            var kinds = new Dictionary<Material, (bool, bool, bool)>();
            var arrays = new Dictionary<(Mesh, int), (Vector3[] V, Color[] C, int[] I)>();
            int nodes = 0;
            bool full = false, blind = DisplayServer.GetName() == "headless";
            var kindsSeen = new HashSet<Mesh>();
            void Take(Mesh mesh, Transform3D xf, GeometryInstance3D node, Material over, bool all = false)
            {
                for (int s = 0; s < mesh.GetSurfaceCount(); s++)
                {
                    var mat = over ?? (node is MeshInstance3D mi ? mi.GetSurfaceOverrideMaterial(s) : null) ?? mesh.SurfaceGetMaterial(s);
                    var (both, clear, skip) = Kind(mat, kinds);
                    if (skip || full) continue;
                    // (what grows by the ten thousand sways: leaves and blades are not looked at)
                    if (mat is ShaderMaterial { Shader: { } sh } && System.IO.Path.GetFileNameWithoutExtension(sh.ResourcePath ?? "") is "foliage" or "lawn" or "lily" or "critter" or "sealife" && plants == false) continue;
                    if (!arrays.TryGetValue((mesh, s), out var a))
                    {
                        using var g = mesh.SurfaceGetArrays(s);
                        var v = g.Count > 0 ? g[(int)Mesh.ArrayType.Vertex].AsVector3Array() : Array.Empty<Vector3>();
                        var col = g.Count > 0 && g[(int)Mesh.ArrayType.Color].VariantType != Variant.Type.Nil ? g[(int)Mesh.ArrayType.Color].AsColorArray() : null;
                        var idx = g.Count > 0 && g[(int)Mesh.ArrayType.Index].VariantType != Variant.Type.Nil ? g[(int)Mesh.ArrayType.Index].AsInt32Array() : null;
                        if (idx == null || idx.Length == 0) idx = Enumerable.Range(0, v.Length).ToArray();
                        arrays[(mesh, s)] = a = (v, col is { Length: > 0 } ? col : null, idx);
                    }
                    if (faces.Count > Most) { full = true; return; }
                    int src = from.Count;
                    from.Add(new Source { Name = Path(node), Mat = mat, Both = both, Clear = clear, Inv = xf.AffineInverse() });
                    var w = new Vector3[a.V.Length];
                    for (int i = 0; i < w.Length; i++) w[i] = xf * a.V[i] - at;
                    float rr = r * r;
                    for (int i = 0; i + 2 < a.I.Length; i += 3)
                    {
                        int i0 = a.I[i], i1 = a.I[i + 1], i2 = a.I[i + 2];
                        Vector3 p = w[i0], q = w[i1], t = w[i2];
                        // (large ones reach in from far: the box round it must come within r)
                        var lo = p.Min(q).Min(t); var hi = p.Max(q).Max(t);
                        if (!all && Vector3.Zero.Clamp(lo, hi).LengthSquared() > rr) continue;
                        var n = (t - p).Cross(q - p);
                        float l = n.Length();
                        if (l < 2e-5f) continue;
                        n /= l;
                        faces.Add(new Face { A = p, B = q, C = t, N = n, D = n.Dot(p), Of = src, Both = both, Line = FaceTrace.On ? FaceTrace.Of(mesh, s, i / 3) : 0, Ca = a.C?[i0] ?? Colors.White, Cb = a.C?[i1] ?? Colors.White, Cc = a.C?[i2] ?? Colors.White });
                    }
                }
            }
            void Walk(Node n)
            {
                if (n is Node3D n3 && !n3.Visible) return;
                if (n is SubViewport) return;
                if (n is GeometryInstance3D gi && gi.VisibilityRangeBegin > 0f == far && (only == null || Path(gi).Contains(only, StringComparison.OrdinalIgnoreCase)))
                {
                    if (gi is MeshInstance3D { Mesh: not null } mi)
                    {
                        var box = mi.GlobalTransform * mi.GetAabb();
                        if (at.Clamp(box.Position, box.End).DistanceTo(at) < r) { nodes++; Take(mi.Mesh, mi.GlobalTransform, mi, mi.MaterialOverride); }
                    }
                    else if (gi is MultiMeshInstance3D { Multimesh: { Mesh: not null } mm } mmi)
                    {
                        // (without a screen nobody knows where they stand: one of each kind by itself, in a row far off)
                        if (blind)
                        {
                            if (kindsSeen.Add(mm.Mesh)) { nodes++; Take(mm.Mesh, new Transform3D(Basis.Identity, at + new Vector3((kindsSeen.Count % 40 - 20) * 20f, 300f + kindsSeen.Count / 40 * 20f, 0f)), mmi, mmi.MaterialOverride, true); }
                            return;
                        }
                        var box = mm.Mesh.GetAabb();
                        int count = mm.VisibleInstanceCount < 0 ? mm.InstanceCount : mm.VisibleInstanceCount;
                        for (int i = 0; i < count; i++)
                        {
                            var xf = mmi.GlobalTransform * mm.GetInstanceTransform(i);
                            if (xf.Basis.Determinant() == 0f) continue;
                            var b = xf * box;
                            if (!full && at.Clamp(b.Position, b.End).DistanceTo(at) < r) { nodes++; Take(mm.Mesh, xf, mmi, mmi.MaterialOverride); }
                        }
                    }
                }
                for (int i = 0, k = n.GetChildCount(); i < k; i++) Walk(n.GetChild(i));
            }
            Walk(root);
            long gathered = clock.ElapsedMilliseconds;
            GD.Print($"[planes] {nodes} nodes, {faces.Count} faces, {gathered} ms");

            // ---- pairs in one plane: by the plane, whichever way it is looked at from
            var spots = new Dictionary<(int, int, Vector3I, int, int), Spot>();
            await Task.Run(() =>
            {
                var planes = new Dictionary<(int, int, int, int), List<int>>();
                const float nq = 1f / 256f;
                float dq = MathF.Max(0.02f, tol * 4f);
                Span<int> ks = stackalloc int[8];
                for (int i = 0; i < faces.Count; i++)
                {
                    var f = faces[i];
                    // (one sign for both sides of a plane)
                    float sg = f.N.X > 0.01f || MathF.Abs(f.N.X) <= 0.01f && (f.N.Y > 0.01f || MathF.Abs(f.N.Y) <= 0.01f && f.N.Z > 0f) ? 1f : -1f;
                    var n = f.N * sg; float d = f.D * sg;
                    int lo(float v, float q, float e) => (int)MathF.Floor((v - e) / q);
                    const float en = 0.0006f; float ed = tol + 0.002f;
                    for (int x = lo(n.X, nq, en); x <= lo(n.X, nq, -en); x++)
                        for (int y = lo(n.Y, nq, en); y <= lo(n.Y, nq, -en); y++)
                            for (int z = lo(n.Z, nq, en); z <= lo(n.Z, nq, -en); z++)
                                for (int k = lo(d, dq, ed); k <= lo(d, dq, -ed); k++)
                                {
                                    if (!planes.TryGetValue((x, y, z, k), out var list)) planes[(x, y, z, k)] = list = new();
                                    list.Add(i);
                                }
                }
                GD.Print($"[planes] {planes.Count} planes, the fullest {(planes.Count == 0 ? 0 : planes.Values.Max(l => l.Count))}, {clock.ElapsedMilliseconds} ms");
                var seen = new HashSet<(int, int)>();
                var gate = new object();
                Parallel.ForEach(planes.Values.Where(l => l.Count > 1), list =>
                {
                    var n = faces[list[0]].N;
                    var u = (MathF.Abs(n.Y) < 0.9f ? Vector3.Up : Vector3.Right).Cross(n).Normalized();
                    var v = n.Cross(u);
                    var it = list.Select(i =>
                    {
                        var f = faces[i];
                        Vector2 a = new(f.A.Dot(u), f.A.Dot(v)), b = new(f.B.Dot(u), f.B.Dot(v)), e = new(f.C.Dot(u), f.C.Dot(v));
                        return (I: i, A: a, B: b, C: e, Lo: a.Min(b).Min(e), Hi: a.Max(b).Max(e));
                    }).OrderBy(t => t.Lo.X).ToArray();
                    // (a sweep along u; the longest one so far says how far back to look, so go forward from each instead)
                    var poly = new List<Vector2>(12); var next = new List<Vector2>(12);
                    for (int i = 0; i < it.Length; i++)
                        for (int j = i + 1; j < it.Length && it[j].Lo.X < it[i].Hi.X - 1e-4f; j++)
                        {
                            if (it[j].Lo.Y >= it[i].Hi.Y - 1e-4f || it[j].Hi.Y <= it[i].Lo.Y + 1e-4f) continue;
                            Face f = faces[it[i].I], g = faces[it[j].I];
                            float dot = f.N.Dot(g.N);
                            if (MathF.Abs(dot) < 0.99998f) continue;
                            Source sf = from[f.Of], sg = from[g.Of];
                            // (back to back: only seen together where both sides of one are drawn)
                            if (dot < 0f && !sf.Both && !sg.Both) continue;
                            Clip(it[i].A, it[i].B, it[i].C, it[j].A, it[j].B, it[j].C, poly, next);
                            if (poly.Count < 3) continue;
                            float area = 0f; var mid = Vector2.Zero;
                            for (int k = 1; k + 1 < poly.Count; k++)
                            {
                                float a = MathF.Abs((poly[k] - poly[0]).Cross(poly[k + 1] - poly[0])) * 0.5f;
                                area += a; mid += (poly[0] + poly[k] + poly[k + 1]) / 3f * a;
                            }
                            if (area < 1e-5f) continue;
                            mid /= area;
                            // the point of either over the middle of the spot, and what colour it has there
                            var on = u * mid.X + v * mid.Y;
                            Vector3 On(Face t) => on + n * ((t.D - on.Dot(t.N)) / n.Dot(t.N));
                            Vector3 pf = On(f), pg = On(g);
                            float gap = (pf - pg).Length();
                            if (gap > tol) continue;
                            Color cf = At(f, pf), cg = At(g, pg);
                            float diff = MathF.Max(MathF.Abs(cf.R - cg.R), MathF.Max(MathF.Abs(cf.G - cg.G), MathF.Abs(cf.B - cg.B)));
                            if (sf.Mat == sg.Mat && diff < differ) continue;
                            int fi = Math.Min(it[i].I, it[j].I), gi = Math.Max(it[i].I, it[j].I);
                            var p = pf + at;
                            var key = (Math.Min(f.Of, g.Of), Math.Max(f.Of, g.Of), new Vector3I(Mathf.FloorToInt(p.X / 1.5f), Mathf.FloorToInt(p.Y / 1.5f), Mathf.FloorToInt(p.Z / 1.5f)), Math.Min(f.Line, g.Line), Math.Max(f.Line, g.Line));
                            lock (gate)
                            {
                                if (!seen.Add((fi, gi))) continue;
                                if (!spots.TryGetValue(key, out var s)) spots[key] = s = new Spot { A = sf, B = sg };
                                s.Area += area; s.Pairs++;
                                if (area > s.Best) { s.Best = area; s.At = p; s.N = f.N; s.Gap = gap; s.Ca = cf; s.Cb = cg; s.A = sf; s.B = sg; s.La = f.Line; s.Lb = g.Line; }
                            }
                        }
                });
            });
            long paired = clock.ElapsedMilliseconds;

            // ---- which of them can be seen: rays from the spot out into the open, against everything drawn
            var found = spots.Values.Where(s => s.Area >= least).ToList();
            int buried = 0;
            if (!hidden && found.Count > 0)
            {
                await Task.Run(() =>
                {
                    var tree = new Tree(faces, i => !from[faces[i].Of].Clear);
                    Parallel.For(0, found.Count, k0 =>
                    {
                        var s = found[k0];
                        var rng = new Random(k0 + 5);
                        const int tries = 48;
                        float G() => (float)(Math.Sqrt(-2.0 * Math.Log(1.0 - rng.NextDouble())) * Math.Cos(Math.Tau * rng.NextDouble()));
                        // (the far side as well where both faces show there)
                        for (int side = 0; side < (s.A.Both && s.B.Both ? 2 : 1); side++)
                        {
                            var n = side == 0 ? s.N : -s.N;
                            if (tree.Inside(s.At - at + n * 0.003f, n)) continue;
                            int got = 0;
                            for (int k = 0; k < tries; k++)
                            {
                                var way = new Vector3(G(), G(), G()).Normalized();
                                if (way.Dot(n) < 0f) way = -way;
                                way = (way + n * 0.25f).Normalized();
                                // (somebody's eye may be there if the way there is free for a bit and does not end on the back of something:
                                // then the spot is inside it)
                                var (d, back) = tree.Cast(s.At - at + n * 0.003f, way, 120f);
                                if (d > 0.35f && !back) got++;
                            }
                            s.Open = MathF.Max(s.Open, got / (float)tries);
                        }
                    });
                });
                buried = found.Count(s => s.Open <= 0f);
                found.RemoveAll(s => s.Open <= 0f);
            }
            string Mat(Source s) => s.Mat switch { ShaderMaterial { Shader: { } sh } => System.IO.Path.GetFileNameWithoutExtension(sh.ResourcePath ?? "") is { Length: > 0 } nm ? nm : "shader", null => "none", _ => s.Mat.GetType().Name };
            var by = found.GroupBy(s => string.CompareOrdinal(s.A.Name, s.B.Name) < 0 ? s.A.Name + " / " + s.B.Name : s.B.Name + " / " + s.A.Name)
                .Select(g => (g.Key, N: g.Count(), Area: g.Sum(s => s.Area))).OrderByDescending(g => g.Area).ToList();
            return new JsonObject
            {
                ["nodes"] = nodes, ["full"] = full, ["faces"] = faces.Count, ["gather_ms"] = gathered, ["pairs_ms"] = paired - gathered, ["all_ms"] = clock.ElapsedMilliseconds,
                ["spots"] = found.Count, ["buried"] = buried, ["area"] = Math.Round(found.Sum(s => s.Area), 3),
                ["by"] = new JsonArray(by.Take(most).Select(g => (JsonNode)new JsonObject { ["what"] = g.Key, ["spots"] = g.N, ["area"] = Math.Round(g.Area, 3) }).ToArray()),
                ["worst"] = new JsonArray(found.OrderByDescending(s => s.Area * (0.2f + s.Open)).Take(most).Select(s => (JsonNode)new JsonObject
                {
                    ["at"] = McpCtx.V3(s.At), ["local"] = $"{s.A.Inv * s.At:0.000}", ["n"] = $"{s.N:0.00}", ["area"] = Math.Round(s.Area, 4), ["pairs"] = s.Pairs, ["gap_mm"] = Math.Round(s.Gap * 1000f, 2), ["open"] = Math.Round(s.Open, 2),
                    ["a"] = s.A.Name, ["b"] = s.B.Name, ["mats"] = Mat(s.A) + "," + Mat(s.B), ["la"] = FaceTrace.Name(s.La), ["lb"] = FaceTrace.Name(s.Lb), ["colors"] = s.Ca.ToHtml(false) + "," + s.Cb.ToHtml(false),
                }).ToArray()),
            };
        }

        /// <summary>The faces in a tree of boxes, for rays.</summary>
        sealed class Tree
        {
            readonly List<Face> f;
            readonly int[] order;
            readonly List<(Vector3 Lo, Vector3 Hi, int From, int N, int Right)> nodes = new();
            public Tree(List<Face> faces, Func<int, bool> take)
            {
                f = faces;
                order = Enumerable.Range(0, faces.Count).Where(take).ToArray();
                if (order.Length > 0) Make(0, order.Length);
            }
            int Make(int from, int n)
            {
                Vector3 lo = Vector3.Inf, hi = -Vector3.Inf, clo = Vector3.Inf, chi = -Vector3.Inf;
                for (int i = from; i < from + n; i++)
                {
                    var t = f[order[i]];
                    lo = lo.Min(t.A).Min(t.B).Min(t.C); hi = hi.Max(t.A).Max(t.B).Max(t.C);
                    var c = (t.A + t.B + t.C) / 3f; clo = clo.Min(c); chi = chi.Max(c);
                }
                int me = nodes.Count;
                nodes.Add((lo, hi, from, n, -1));
                if (n <= 6) return me;
                var e = chi - clo;
                int ax = e.X >= e.Y && e.X >= e.Z ? 0 : e.Y >= e.Z ? 1 : 2;
                float mid = (clo[ax] + chi[ax]) * 0.5f;
                int a = from, b = from + n - 1;
                while (a <= b)
                {
                    var t = f[order[a]];
                    if ((t.A[ax] + t.B[ax] + t.C[ax]) / 3f < mid) a++;
                    else { (order[a], order[b]) = (order[b], order[a]); b--; }
                }
                int left = a - from;
                if (left == 0 || left == n) left = n / 2;
                Make(from, left);
                int right = Make(from + left, n - left);
                nodes[me] = (lo, hi, from, 0, right);
                return me;
            }
            /// <summary>Whether a point lies inside something solid (a beam's back in the wall it hangs on): most ways out of it leave
            /// more solids than they enter.</summary>
            public bool Inside(Vector3 o, Vector3 n)
            {
                if (nodes.Count == 0) return false;
                var a = n.Cross(MathF.Abs(n.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized(); var b = n.Cross(a);
                int yes = 0;
                foreach (var w in new[] { n, n + a * 0.31f + b * 0.17f, n - a * 0.43f + b * 0.29f, n + a * 0.13f - b * 0.37f, n - a * 0.23f - b * 0.61f })
                {
                    int net = 0;
                    Walk(o, w.Normalized(), 40f, (d, back, both) => { if (!both) net += back ? 1 : -1; return 40f; });
                    if (net > 0) yes++;
                }
                return yes >= 3;
            }
            /// <summary>How far a ray gets, and whether it ends on the back of a face.</summary>
            public (float D, bool Back) Cast(Vector3 o, Vector3 w, float far)
            {
                bool end = false; float at = far;
                Walk(o, w, far, (d, back, both) => { at = d; end = back && !both; return d; });
                return (at, end);
            }
            /// <summary>Every face a ray goes through; what `hit` answers is how far it is looked on from there.</summary>
            void Walk(Vector3 o, Vector3 w, float far, Func<float, bool, bool, float> hit)
            {
                if (nodes.Count == 0) return;
                var inv = new Vector3(1f / w.X, 1f / w.Y, 1f / w.Z);
                Span<int> stack = stackalloc int[96];
                int top = 0; stack[top++] = 0;
                while (top > 0)
                {
                    int i = stack[--top];
                    var n = nodes[i];
                    Vector3 t0 = (n.Lo - o) * inv, t1 = (n.Hi - o) * inv, a = t0.Min(t1), b = t0.Max(t1);
                    if (MathF.Max(MathF.Max(a.X, a.Y), MathF.Max(a.Z, 0f)) > MathF.Min(MathF.Min(b.X, b.Y), MathF.Min(b.Z, far)) + 1e-4f) continue;
                    if (n.Right >= 0) { if (top < 94) { stack[top++] = n.Right; stack[top++] = i + 1; } continue; }
                    for (int k = n.From; k < n.From + n.N; k++)
                    {
                        var t = f[order[k]];
                        Vector3 e1 = t.B - t.A, e2 = t.C - t.A, p = w.Cross(e2);
                        float det = e1.Dot(p);
                        if (MathF.Abs(det) < 1e-12f) continue;
                        var s = o - t.A; float u = s.Dot(p) / det;
                        if (u < 0f || u > 1f) continue;
                        var q = s.Cross(e1); float v = w.Dot(q) / det;
                        if (v < 0f || u + v > 1f) continue;
                        float d = e2.Dot(q) / det;
                        if (d > 0f && d < far) far = hit(d, t.N.Dot(w) > 0f, t.Both);
                    }
                }
            }
        }

        /// <summary>The last few names on the way to a node.</summary>
        static string Path(Node n)
        {
            var parts = new List<string>();
            for (var p = n; p != null && parts.Count < 4; p = p.GetParent()) parts.Add(p.Name.ToString().StartsWith('@') ? p.GetType().Name : p.Name.ToString());
            parts.Reverse();
            return string.Join("/", parts);
        }

        static Color At(Face f, Vector3 p)
        {
            Vector3 v0 = f.B - f.A, v1 = f.C - f.A, v2 = p - f.A;
            float a = v0.Dot(v0), b = v0.Dot(v1), d = v1.Dot(v1), e = v2.Dot(v0), g = v2.Dot(v1), den = a * d - b * b;
            if (MathF.Abs(den) < 1e-12f) return f.Ca;
            float v = (d * e - b * g) / den, w = (a * g - b * e) / den, u = 1f - v - w;
            return new Color(f.Ca.R * u + f.Cb.R * v + f.Cc.R * w, f.Ca.G * u + f.Cb.G * v + f.Cc.G * w, f.Ca.B * u + f.Cb.B * v + f.Cc.B * w);
        }

        /// <summary>What two triangles share (Sutherland and Hodgman), into poly.</summary>
        static void Clip(Vector2 a, Vector2 b, Vector2 c, Vector2 p, Vector2 q, Vector2 r, List<Vector2> poly, List<Vector2> next)
        {
            poly.Clear(); poly.Add(a); poly.Add(b); poly.Add(c);
            if ((q - p).Cross(r - p) < 0f) (q, r) = (r, q);
            for (int k = 0; k < 3; k++)
            {
                Vector2 e0 = k == 0 ? p : k == 1 ? q : r, e1 = k == 0 ? q : k == 1 ? r : p, way = e1 - e0;
                next.Clear();
                for (int i = 0; i < poly.Count; i++)
                {
                    Vector2 s = poly[i], t = poly[(i + 1) % poly.Count];
                    float ds = way.Cross(s - e0), dt = way.Cross(t - e0);
                    if (ds >= 0f) next.Add(s);
                    if (ds > 0f && dt < 0f || ds < 0f && dt > 0f) next.Add(s + (t - s) * (ds / (ds - dt)));
                }
                poly.Clear(); poly.AddRange(next);
                if (poly.Count < 3) return;
            }
        }
    }
}
