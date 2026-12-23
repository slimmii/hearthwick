// The carved nereids as meshes (their fields: NereidSculpt.cs): every pose is sculpted once, off the main thread, a piece on
// every core, and shared by the statues that stand so. The skins of the fields are all of small even triangles; Art/Quadrics.cs
// leaves a few tens of thousands of them, where she is carved, and makes the simpler versions for afar inside the mesh, each
// drawn back onto the field and lit by its slope, so none of it shows. Then the marble is painted: veins, the shade of the
// creases (the field again), dirt in the lines of the face and under the scales' edges, gilt on the cord, and the sea's moss,
// a crust on what faces up, in patches, thicker the more it faces up; her face is left free. What she holds, of gold and nacre,
// is built of parts (Held). What the depth does to her colours depends on where she stands: PalaceMeshes.Weathered.
// Sculpting all of them takes a few seconds of every core, so what comes out is kept (user://carved) and read again at the next
// start; another build of the game sculpts them anew.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Nereids
{
    /// <summary>A nereid of marble in rig units: every version of her in one list of points, the finest first.</summary>
    public sealed class NereidCarving
    {
        public NereidSculpt Figure;
        public Vector3[] P, N;
        public Color[] C;
        /// <summary>Her triangles, from the finest version to the simplest, and about how far off each is (rig units).</summary>
        public readonly List<(int[] I, float Off)> Versions = new();
        /// <summary>How long sculpting her took (ms).</summary>
        public int Took;

        /// <summary>How many triangles the versions have, and which of them one bumps into (the same on every graphics level).</summary>
        static readonly int[] Targets = { 46000, 15000, 5000, 1500 };
        const int Solid = 1;

        static readonly Color Marble = Palette.Hex("#e9e1d3"), MarbleL = Palette.Hex("#f8f4ec"), MarbleD = Palette.Hex("#cbbdab"), Gold = Palette.Hex("#dcb553");
        static readonly Color MossL = Palette.Hex("#9fbf55"), Moss = Palette.Hex("#6f9a42"), MossD = Palette.Hex("#4b7234");

        /// <summary>She as she was kept, or sculpted now and kept (any thread).</summary>
        public static NereidCarving Get(NereidPose pose, int seed, bool queen, float moss)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            string dir = Path.Combine(OS.GetUserDataDir(), "carved"), file = Path.Combine(dir, $"{pose}{seed}.bin".ToLowerInvariant());
            // (what it was made by, and of: anything else is made anew)
            string key = $"{typeof(NereidCarving).Module.ModuleVersionId} {queen} {moss}";
            try { if (File.Exists(file) && Read(file, key) is NereidCarving kept) { kept.Figure = new NereidSculpt(pose, seed, queen); kept.Took = (int)watch.ElapsedMilliseconds; return kept; } }
            catch (Exception e) { GD.Print($"[nereids] {file} is no good, she is sculpted again: {e.Message}"); }
            var made = Make(pose, seed, queen, moss);
            try
            {
                Directory.CreateDirectory(dir);
                // (another game may be reading it, or writing its own)
                string part = $"{file}.{System.Environment.ProcessId}";
                made.Write(part, key);
                File.Move(part, file, true);
            }
            catch (Exception e) { GD.Print($"[nereids] {file} could not be kept: {e.Message}"); }
            return made;
        }

        void Write(string file, string key)
        {
            using var w = new BinaryWriter(File.Create(file));
            w.Write(key); w.Write(P.Length); w.Write(Versions.Count);
            w.Write(MemoryMarshal.AsBytes<Vector3>(P)); w.Write(MemoryMarshal.AsBytes<Vector3>(N)); w.Write(MemoryMarshal.AsBytes<Color>(C));
            foreach (var (i, off) in Versions) { w.Write(off); w.Write(i.Length); w.Write(MemoryMarshal.AsBytes<int>(i)); }
        }

        static NereidCarving Read(string file, string key)
        {
            using var r = new BinaryReader(File.OpenRead(file));
            if (r.ReadString() != key) return null;
            int n = r.ReadInt32(), versions = r.ReadInt32();
            if (n is < 1 or > 1_000_000 || versions != Targets.Length) return null;
            var c = new NereidCarving { P = new Vector3[n], N = new Vector3[n], C = new Color[n] };
            void Fill<T>(T[] into) where T : struct => r.BaseStream.ReadExactly(MemoryMarshal.AsBytes<T>(into));
            Fill(c.P); Fill(c.N); Fill(c.C);
            for (int v = 0; v < versions; v++)
            {
                float off = r.ReadSingle();
                var i = new int[Math.Clamp(r.ReadInt32(), 0, 3_000_000)];
                Fill(i);
                foreach (int k in i) if ((uint)k >= n) return null;
                c.Versions.Add((i, off));
            }
            return c;
        }

        static NereidCarving Make(NereidPose pose, int seed, bool queen, float moss)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var fig = new NereidSculpt(pose, seed, queen);
            var pieces = fig.Pieces().ToArray();
            var skins = new SurfaceNets.Skin[pieces.Length];
            Parallel.For(0, pieces.Length, i => skins[i] = SurfaceNets.Make(pieces[i].Field, pieces[i].Lo, pieces[i].Hi, pieces[i].Cell, 0.0015f, rough: true));
            var P = new List<Vector3>(); var I = new List<int>(); var of = new List<int>();
            for (int i = 0; i < pieces.Length; i++)
            {
                int first = P.Count;
                P.AddRange(skins[i].P);
                foreach (int k in skins[i].I) I.Add(first + k);
                for (int k = 0; k < skins[i].P.Length; k++) of.Add(i);
            }
            var c = new NereidCarving { Figure = fig };
            // (what one looks at most keeps the most: the face, the hands)
            float Weight(Vector3 p) => fig.OnFace(p) > 0f ? 5f : p.DistanceSquaredTo(fig.Hands[0].Wrist) < 0.012f || p.DistanceSquaredTo(fig.Hands[1].Wrist) < 0.012f ? 2f : 1f;
            Vector3[] at = P.ToArray(); int[] tri = I.ToArray(), piece = of.ToArray();
            var allP = new List<Vector3>(); var allN = new List<Vector3>(); var allC = new List<Color>();
            for (int v = 0; v < Targets.Length; v++)
            {
                int[] from;
                (at, tri, from) = Quadrics.Reduce(at, tri, Targets[v], v < 2 ? Weight : null);
                piece = from.Select(k => piece[k]).ToArray();
                float area = 0f;
                for (int k = 0; k < tri.Length; k += 3) area += (at[tri[k + 1]] - at[tri[k]]).Cross(at[tri[k + 2]] - at[tri[k]]).Length() * 0.5f;
                float edge = MathF.Sqrt(area / (tri.Length / 3) * 2.3f);
                var p = (Vector3[])at.Clone(); var n = new Vector3[p.Length]; var col = new Color[p.Length];
                int me = v;
                Parallel.For(0, p.Length, k =>
                {
                    var pc = pieces[piece[k]];
                    var q = p[k];
                    n[k] = SurfaceNets.Settle(pc.Field, ref q, me < 2 ? 0.0015f : edge * 0.2f, me < 2 ? edge * 0.15f : 0f);
                    float ao = Open(pc.Field, q, n[k], pc.Cell * 1.5f);
                    col[k] = Paint(fig, pc.Name, q, n[k], ao);
                    if (moss > 0f) Grow(fig, ref q, n[k], ref col[k], seed, moss);
                    p[k] = q;
                });
                int first = allP.Count;
                allP.AddRange(p); allN.AddRange(n); allC.AddRange(col);
                c.Versions.Add((tri.Select(k => first + k).ToArray(), edge * 0.2f));
            }
            (c.P, c.N, c.C, c.Took) = (allP.ToArray(), allN.ToArray(), allC.ToArray(), (int)watch.ElapsedMilliseconds);
            return c;
        }

        /// <summary>How open a point is (1) or shut in (0): the field along the way out.</summary>
        static float Open(Func<Vector3, float> field, Vector3 p, Vector3 n, float step)
        {
            float o = 0f, w = 0.5f;
            for (int i = 1; i < 6; i++, w *= 0.5f) { float h = step * i; o += (h - field(p + n * h)) / h * w; }
            return Math.Clamp(1f - 1.2f * o, 0f, 1f);
        }

        static Color Times(Color c, float k) => new(Mathf.Min(1f, c.R * k), Mathf.Min(1f, c.G * k), Mathf.Min(1f, c.B * k), c.A);

        static Color Paint(NereidSculpt fig, string piece, Vector3 p, Vector3 n, float ao)
        {
            var (stone, seed) = piece switch { "head" => (MarbleL, 12), "hand" => (MarbleL, 13), "fluke" => (MarbleL, 15), "rock" => (MarbleD, 14), _ => (Marble, 11) };
            if (piece == "body" && fig.OnCord(p)) return Finished(Times(Gold, 0.6f + 0.4f * ao), Finish.Metal);
            float v = NereidSculpt.Noise(new Vector3(p.X, p.Y * 2.6f, p.Z), 9f, seed) * 0.7f + NereidSculpt.Noise(p, 23f, seed + 1) * 0.3f, vein = Math.Clamp(1f - MathF.Abs(v - 0.5f) / 0.035f, 0f, 1f);
            float k = (1f + 0.05f * (NereidSculpt.Noise(p, 4f, seed + 2) - 0.5f)) * (1f - 0.055f * vein * vein) * (0.58f + 0.42f * ao);
            if (piece == "body") k *= 1f - 0.32f * fig.UnderScale(p);
            else if (piece == "head") k *= 1f - 0.5f * fig.Lines(p);
            return Finished(Times(stone, k), Finish.Stone);
        }

        static Color Finished(Color c, Finish f) => new(c.R, c.G, c.B, Finishes.Alpha(f));

        /// <summary>The sea's moss at a point: a crust on what faces up, tufted.</summary>
        static void Grow(NereidSculpt fig, ref Vector3 p, Vector3 n, ref Color c, int seed, float much)
        {
            float up = Math.Clamp((n.Y - 0.2f) / 0.45f, 0f, 1f);
            if (up <= 0f) return;
            float patch = NereidSculpt.Noise(p, 7f, seed + 40) * 0.65f + NereidSculpt.Noise(p, 19f, seed + 41) * 0.35f;
            float coat = up * Math.Clamp((patch - 0.36f) / 0.2f, 0f, 1f) * much * (1f - fig.OnFace(p));
            if (coat <= 0f) return;
            float tuft = NereidSculpt.Noise(p, 80f, seed + 42), hue = NereidSculpt.Noise(p, 11f, seed + 43);
            var m = Moss.Lerp(MossL, hue).Lerp(MossD, 0.45f * (1f - tuft));
            p += n * (coat * (0.003f + 0.007f * tuft));
            float a = coat > 0.4f ? Finishes.Alpha(Finish.Fur) : c.A;
            c = c.Lerp(m, 0.92f * coat);
            c.A = a;
        }

        // ---------------------------------------------------------------- the meshes

        /// <summary>Her mesh, painted by where she stands (a point and a way in rig units, her colour there), size metres a unit (the
        /// grain goes by it), without the finest `skip` of her versions. Main thread.</summary>
        public Mesh ToMesh(float size, Color[] painted, int skip)
        {
            int from = 0;
            if (skip > 0) from = Versions[skip].I.Min();
            int n = P.Length - from;
            var uv = new Vector2[n];
            float grain = size / 7f;
            for (int i = 0; i < n; i++) { var p = P[from + i]; uv[i] = new Vector2(p.X + 0.7f * p.Z, p.Y + 0.3f * p.Z) * grain; }
            int[] Shift(int[] of) => from == 0 ? of : of.Select(k => k - from).ToArray();
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Godot.Mesh.ArrayType.Max);
            arrays[(int)Godot.Mesh.ArrayType.Vertex] = P[from..]; arrays[(int)Godot.Mesh.ArrayType.Normal] = N[from..]; arrays[(int)Godot.Mesh.ArrayType.Color] = painted[from..];
            arrays[(int)Godot.Mesh.ArrayType.TexUV] = uv; arrays[(int)Godot.Mesh.ArrayType.Index] = Shift(Versions[skip].I);
            var lods = new Godot.Collections.Dictionary();
            // (the finest is for right in front of one: the next takes over sooner than its error asks for)
            for (int v = skip + 1; v < Versions.Count; v++) lods[Versions[v].Off * (v == skip + 1 ? 0.45f : 1f)] = Shift(Versions[v].I);
            var mesh = new ArrayMesh();
            PlainMeshes.AddSurface(mesh, arrays, lods);
            mesh.SurfaceSetMaterial(0, Mat.Toon);
            return mesh;
        }

        public int Triangles(int skip) => Versions[skip].I.Length / 3;

        /// <summary>What one bumps into, put where she stands.</summary>
        public Vector3[] Faces(Transform3D at)
        {
            var i = Versions[Solid].I; var f = new Vector3[i.Length];
            for (int k = 0; k < f.Length; k++) f[k] = at * P[i[k]];
            return f;
        }
    }
}
