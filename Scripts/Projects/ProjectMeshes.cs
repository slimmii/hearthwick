// What the towns' projects look like, piece by piece (which piece comes when: Model/Projects.cs; sketched in
// tools/blender_sketch/projectlook.py), in the frame of a project's ground: the middle of it, the front at -z. A piece is what is
// drawn (Work.B), what is bumped into (boxes, and faces where a box would not do), and what one can do on it: ladders, seats,
// lamps, and the parts that move (a clock's hands, the bell, the fireworks' wheels). They are built off the main thread
// (ProjectNode.cs). This file: what all of them share, what lies about while they are built, and the board one gives at.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Projects.Model;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Projects
{
    /// <summary>A piece as it is made.</summary>
    public sealed class Work
    {
        public readonly MeshBuilder B;
        /// <summary>lent: its builders' lists are borrowed and go back with Release (what is made in play again and again).</summary>
        public Work(bool lent = false) { B = lent ? MeshBuilder.Lent() : new(); Fresh = lent ? MeshBuilder.Lent() : new(); }
        public void Release() { B.Release(); Fresh.Release(); }
        /// <summary>What one bumps into where a box would not do: only its faces count, always as fine.</summary>
        public readonly MeshBuilder Solid = new() { Coarse = 1, Bevel = 0f };
        public readonly List<(Transform3D At, Vector3 Size)> Boxes = new();
        public readonly List<(Vector3 Foot, Vector3 Top, Vector3 Exit, string Name)> Ladders = new();
        /// <summary>Seats: under the hips, where one stands to sit down, the way one looks; Water: in the pool.</summary>
        public readonly List<(Vector3 At, Vector3 Stand, float Yaw, bool Water)> Seats = new();
        public readonly List<Vector3> Lamps = new();
        /// <summary>Parts that move: what each is, the point it turns about, the way its face looks.</summary>
        public readonly List<(string Id, Vector3 At, float Yaw, MeshBuilder Shape)> Moving = new();
        public bool Snow;

        // ---- a town wall's (ProjectMeshes.Wall*.cs)
        /// <summary>The stage of a part this is, and what came with it, by itself (so it can be let down onto its place) when Apart.</summary>
        public int Stage;
        public bool Apart;
        public readonly MeshBuilder Fresh;
        public MeshBuilder At(int stage) => Apart && stage == Stage ? Fresh : B;
        /// <summary>Convex bodies by their corners; Soft: the camera looks through them (rails, battlements, scaffolding).</summary>
        public readonly List<(Vector3[] Points, bool Soft)> Hulls = new();
        /// <summary>Ladders that each look their own way, and fires one can cook at.</summary>
        public readonly List<(Vector3 Foot, Vector3 Top, Vector3 Exit, float Yaw)> Climbs = new();
        public readonly List<Vector3> Fires = new();
        public void Hull(bool soft, params Vector3[] p) => Hulls.Add((p, soft));
        /// <summary>An upright one: its outline seen from above (convex), from y0 to y1.</summary>
        public void Upright(bool soft, float y0, float y1, params Vector3[] outline)
        {
            var p = new Vector3[outline.Length * 2];
            for (int i = 0; i < outline.Length; i++) { p[i * 2] = new Vector3(outline[i].X, y0, outline[i].Z); p[i * 2 + 1] = new Vector3(outline[i].X, y1, outline[i].Z); }
            Hulls.Add((p, soft));
        }

        public void Box(Vector3 c, Vector3 size, float yaw = 0f) => Boxes.Add((new Transform3D(new Basis(Vector3.Up, yaw), c), size));
        public void Box(float x, float y, float z, float w, float h, float d) => Box(new Vector3(x, y, z), new Vector3(w, h, d));
        /// <summary>What one walks up (steps are too high for a capsule): from the top's middle down to the foot's, so wide.</summary>
        public void Ramp(Vector3 top, Vector3 foot, float wide)
        {
            var along = (foot - top).Normalized();
            var x = Vector3.Up.Cross(along).Normalized();
            var up = along.Cross(x);
            if (up.Y < 0f) up = -up;
            Boxes.Add((new Transform3D(new Basis(x, up, x.Cross(up)), (top + foot) * 0.5f - up * 0.1f), new Vector3(wide, 0.2f, top.DistanceTo(foot))));
        }
        /// <summary>A pole's or a beam's.</summary>
        public void Bar(Vector3 a, Vector3 c, float w)
        {
            var z = (c - a).Normalized();
            var x = (Mathf.Abs(z.Y) > 0.95f ? Vector3.Forward : Vector3.Up).Cross(z).Normalized();
            Boxes.Add((new Transform3D(new Basis(x, z.Cross(x), z), (a + c) * 0.5f), new Vector3(w, w, a.DistanceTo(c))));
        }
    }

    public static partial class ProjectMeshes
    {
        static readonly Vector3 Z = Vector3.Back;
        static readonly Color PoleC = Palette.Hex("#b98a58"), Plank = Palette.Hex("#d3a56c"), Hemp = Palette.Hex("#cdb07a"), Lime = Palette.Hex("#e9e2d2"), Blue = Palette.Hex("#2f5d7c"), Slate = Palette.Hex("#4f6f93"),
            Dial = Palette.Hex("#fbf3dc"), White = Palette.Hex("#f6efe0"), Red = Palette.Hex("#d9553f"), Gold = Palette.Hex("#e3b54e"), StoneC = Palette.Hex("#b3aa9a"), Dark = Palette.WoodDark, Light = Palette.WoodLight;
        static readonly Color[] Greys = { Palette.Hex("#a49c90"), Palette.Hex("#8f8a84"), Palette.Hex("#b5aa98"), Palette.Hex("#99907f") };
        /// <summary>The four faces of what is square (along it, out of it), the front first; who looks at one has -U on their right.</summary>
        static readonly (Vector3 U, Vector3 N)[] Faces = { (Vector3.Right, Vector3.Forward), (Vector3.Forward, Vector3.Left), (Vector3.Left, Vector3.Back), (Vector3.Back, Vector3.Right) };

        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Vector3 Abs(Vector3 v) => v.Abs();
        static Color Mix(Color a, Color b, float t) => a.Lerp(b, t);

        /// <summary>Makes a piece of a project (any thread).</summary>
        public static Work Build(string kind, string piece, bool snow)
        {
            var w = new Work { Snow = snow };
            bool was = InSnow;
            InSnow = snow;
            try
            {
                int k = piece.Length > 0 && char.IsDigit(piece[^1]) ? piece[^1] - '0' : 0;
                string id = piece.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
                if (id == "staked") Staked(w);
                else if (kind == ProjectKinds.Tower) Tower(w, id, k);
                else if (kind == ProjectKinds.Springs) Springs(w, id, k);
                else Fireworks(w, id, k);
            }
            finally { InSnow = was; }
            w.B.Prepare();
            foreach (var m in w.Moving) m.Shape.Prepare();
            return w;
        }

        // ------------------------------------------------------------------ poles, planks, ropes

        static void Pole(Work w, Vector3 a, Vector3 c, float r = 0.06f, bool solid = true)
        {
            Loft(w.B, PoleC, 7, new[] { a, (a + c) * 0.5f + V(0.015f, 0, 0.012f), c }, new[] { r * 1.08f, r, r * 0.9f });
            if (solid) w.Bar(a, c, r * 2f);
        }

        /// <summary>A lashing of rope round a pole.</summary>
        static void Lash(MeshBuilder b, Vector3 p, float r = 0.075f)
        {
            if (!Rich) return;
            using (b.Of(Finish.Straw)) Turn(b, p - Y * 0.05f, Hemp, 7, r, 0, r + 0.022f, 0.025f, r + 0.022f, 0.075f, r, 0.1f);
        }

        static void Line(MeshBuilder b, float r, params Vector3[] p) => b.Rope(p, r, Hemp, N(5, 3));

        /// <summary>A strip along a face: u along it, n out of it, its middle out from the axis and y high.</summary>
        static void Strip(MeshBuilder b, Vector3 u, Vector3 n, float at, float y, float len, float h, float deep, Color col, float r = 0.03f, int seg = 1) =>
            b.RoundBox(n * at + Y * y, Abs(u) * len + Abs(n) * deep + Y * h, r, col, seg);

        /// <summary>A band round something square, half its outer width, `deep` thick: the front's and the back's run through, the sides' fit between them.</summary>
        static void Band4(MeshBuilder b, float half, float y, float h, float deep, Color col, float r = 0.03f, int seg = 1)
        {
            for (int i = 0; i < 4; i++) { var (u, n) = Faces[i]; Strip(b, u, n, half - deep * 0.5f, y, 2f * ((i & 1) == 0 ? half : half - deep + r), h, deep, col, r, seg); }
        }

        /// <summary>A three-cornered flag hanging from the line p to q, seen from both sides.</summary>
        static void Pennant(MeshBuilder b, Vector3 p, Vector3 q, float drop, Color col)
        {
            var t = (p + q) * 0.5f - Y * drop;
            var n = (q - p).Cross(Y).Normalized();
            using var _ = b.Of(Finish.Cloth);
            b.Fan(col, n, [p, q, t]); b.Fan(col.Darkened(0.12f), -n, [p, q, t]);
        }

        /// <summary>A rope hung with pennants from a to c.</summary>
        static void Bunting(MeshBuilder b, Vector3 a, Vector3 c, float sag, int m, Color[] cols, float drop = 0.42f)
        {
            var p = new Vector3[m + 1];
            for (int k = 0; k <= m; k++) p[k] = a.Lerp(c, k / (float)m) - Y * (sag * Mathf.Sin(Mathf.Pi * k / m));
            Line(b, 0.014f, p);
            for (int k = 0; k < m; k++) Pennant(b, p[k].Lerp(p[k + 1], 0.15f), p[k].Lerp(p[k + 1], 0.85f), drop, cols[k % cols.Length]);
        }

        /// <summary>The building site's fence: stakes, a rope between them hung with pennants, open at the front.</summary>
        static void Staked(Work w)
        {
            const float R = 5.6f;
            var b = w.B;
            void Stake(Vector3 p) { b.Cylinder(p - Y * 0.1f, p + Y * 0.8f, 0.05f, 0.04f, PoleC, N(7, 5)); b.Sphere(p + Y * 0.81f, 0.05f, Red, 4, 7); }
            foreach (int sx in Sides) foreach (int sz in Sides) Stake(V(sx * R, 0, sz * R));
            for (int i = 0; i < 4; i++)
            {
                var (u, n) = Faces[i];
                var c = n * R;
                var runs = i == 0 ? new[] { (-R, -1.4f), (1.4f, R) } : new[] { (-R, 0f), (0f, R) };
                foreach (var (a, e) in runs)
                {
                    if (i == 0) Stake(c + u * (Mathf.Abs(a) < 2f ? a : e));
                    else if (a < 0f) Stake(c);
                    Bunting(b, c + u * a + Y * 0.72f, c + u * e + Y * 0.72f, 0.2f, 8, new[] { Red, White }, 0.24f);
                    w.Box(c + u * ((a + e) * 0.5f) + Y * 0.4f, Abs(u) * (e - a) + Abs(n) * 0.1f + Y * 0.8f);
                }
            }
        }

        static void Blooms(MeshBuilder b, Vector3 p, Vector3 way, float r, Color col, int seed) => BuildingMesher.Blossom(b, p, way.Normalized(), r, col, seed);

        // ------------------------------------------------------------------ the board

        /// <summary>How long the gauge on the board is, its left end (as one sees it) and how high.</summary>
        public const float GaugeLong = 1.34f;
        public static readonly Vector3 GaugeAt = new(0.67f, 1.02f, -0.075f);

        /// <summary>The board one gives at, its foot at the origin, looking to -z: the thing itself carved on it under a little roof, a gauge that fills (its
        /// honey-coloured inlay is a mesh of its own: Gauge), a strongbox with a slot.</summary>
        public static Work Board(string kind, bool snow)
        {
            var w = new Work { Snow = snow };
            var b = w.B;
            bool was = InSnow; InSnow = snow;
            try
            {
                foreach (int s in Sides) { b.TurnedPost(V(s * 0.92f, 0, 0), 2.1f, 0.085f, Dark); b.Box(V(s * 0.92f, 0.02f, 0), V(0.3f, 0.12f, 0.3f), StoneC); }
                Palings(b, V(0, 1.42f, 0), X, Fwd, 1.72f, 1.12f, 0.08f, 6, Light, 5);
                b.Border(V(0, 1.42f, -0.04f), X, Fwd, 1.74f, 1.14f, 0.07f, 0.05f, Dark);
                BuildingMesher.UseToon(b);
                using (b.PushXf(new Transform3D(new Basis(Y, Mathf.Pi * 0.5f), V(0, 2.06f, 0)))) BuildingMesher.SweptGable(b, 0.42f, 0f, 0.34f, -1.16f, 1.16f, "shingles", kind == ProjectKinds.Tower ? Slate : kind == ProjectKinds.Springs ? Palette.Hex("#5fa38f") : Red, Dark, 5, 0.3f, 0.04f, snow, 0.07f, 0.55f);
                // the gauge's trough
                b.Slab(V(0, GaugeAt.Y, -0.05f), X, Fwd, V(GaugeLong + 0.1f, 0.17f, 0.03f), Dark.Darkened(0.35f), true);
                b.Border(V(0, GaugeAt.Y, -0.055f), X, Fwd, GaugeLong + 0.16f, 0.23f, 0.035f, 0.05f, Gold);
                Emblem(b, kind, V(0, 1.55f, -0.045f));
                // the strongbox
                b.RoundBox(V(0, 0.42f, -0.12f), V(0.74f, 0.44f, 0.42f), 0.04f, Palette.Wood, 2);
                b.RoundBox(V(0, 0.68f, -0.12f), V(0.8f, 0.1f, 0.48f), 0.04f, Palette.Wood.Darkened(0.12f), 2);
                using (b.Of(Finish.Metal))
                {
                    foreach (int s in Sides) b.Slab(V(s * 0.27f, 0.44f, -0.335f), X, Fwd, V(0.07f, 0.5f, 0.02f), Iron);
                    b.Slab(V(0, 0.735f, -0.12f), X, Y, V(0.3f, 0.09f, 0.012f), Gold, true);
                }
                b.Slab(V(0, 0.744f, -0.12f), X, Y, V(0.2f, 0.028f, 0.006f), Palette.Hex("#1d1713"), true);
                Rosette(b, V(0, 0.44f, -0.335f), X, Fwd, 0.09f, Gold, Red, 8);
                foreach (int s in Sides) b.Box(V(s * 0.28f, 0.1f, -0.12f), V(0.1f, 0.2f, 0.34f), Dark);
                w.Box(0, 1.2f, 0, 2.05f, 2.4f, 0.24f);
                w.Box(0, 0.38f, -0.12f, 0.8f, 0.76f, 0.48f);
            }
            finally { InSnow = was; }
            b.Prepare();
            return w;
        }

        /// <summary>The gauge's inlay, a metre long along -x from the origin (as one sees it: from the left), to be made as long as there is money.</summary>
        public static MeshBuilder Gauge()
        {
            var b = new MeshBuilder { Bevel = 0f };
            using (b.Of(Finish.Gloss)) b.Box(V(-0.5f, 0, 0), V(1f, 0.11f, 0.035f), Palette.Hex("#f2b233"));
            return b;
        }

        /// <summary>What it is going to be, carved and painted, about 0.6 high.</summary>
        static void Emblem(MeshBuilder b, string kind, Vector3 c)
        {
            void F(Color col, float o, params float[] xy) { var p = new Vector3[xy.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = c + V(-xy[i * 2], xy[i * 2 + 1], -o); b.Fan(col, Fwd, p); }
            void Round(Color col, float o, float x, float y, float r, int n = 20) { var p = new Vector3[n]; for (int i = 0; i < n; i++) p[i] = c + V(-x + Mathf.Cos(Mathf.Tau * i / n) * r, y + Mathf.Sin(Mathf.Tau * i / n) * r, -o); b.Fan(col, Fwd, p); }
            if (kind == ProjectKinds.Tower)
            {
                F(StoneC, 0.004f, -0.13f, -0.36f, 0.13f, -0.36f, 0.12f, -0.12f, -0.12f, -0.12f); F(White, 0.006f, -0.115f, -0.12f, 0.115f, -0.12f, 0.115f, 0.0f, -0.115f, 0.0f); F(Dark, 0.008f, -0.16f, -0.01f, 0.16f, -0.01f, 0.16f, 0.02f, -0.16f, 0.02f);
                F(Blue, 0.006f, -0.11f, 0.02f, 0.11f, 0.02f, 0.11f, 0.21f, -0.11f, 0.21f); Round(Gold, 0.009f, 0, 0.115f, 0.085f); Round(Dial, 0.012f, 0, 0.115f, 0.068f); F(Palette.Ink, 0.015f, -0.008f, 0.115f, 0.008f, 0.115f, 0.004f, 0.17f, -0.004f, 0.17f); F(Palette.Ink, 0.0155f, 0f, 0.108f, 0.045f, 0.128f, 0.042f, 0.135f, 0f, 0.122f);
                F(Slate, 0.01f, -0.15f, 0.2f, 0.15f, 0.2f, 0.05f, 0.33f, 0f, 0.5f, -0.05f, 0.33f);
            }
            else if (kind == ProjectKinds.Wall)
            {
                // (the gate: two drums under their hats, the arch between them open)
                F(Honey[1], 0.004f, -0.56f, -0.34f, 0.56f, -0.34f, 0.56f, -0.06f, -0.56f, -0.06f);
                for (int i = -1; i <= 1; i += 2) for (int j = 0; j < 2; j++) F(RoofC, 0.0045f, i * (0.36f + 0.14f * j) - 0.045f, -0.06f, i * (0.36f + 0.14f * j) + 0.045f, -0.06f, i * (0.36f + 0.14f * j) + 0.045f, 0.0f, i * (0.36f + 0.14f * j) - 0.045f, 0.0f);
                F(White, 0.006f, -0.15f, -0.02f, 0.15f, -0.02f, 0.15f, 0.12f, -0.15f, 0.12f); F(RoofC, 0.007f, -0.2f, 0.11f, 0.2f, 0.11f, 0.13f, 0.26f, -0.13f, 0.26f);
                foreach (int s in Sides) { F(Honey[0], 0.009f, s * 0.21f - 0.085f, -0.36f, s * 0.21f + 0.085f, -0.36f, s * 0.21f + 0.085f, 0.18f, s * 0.21f - 0.085f, 0.18f); F(RoofC, 0.011f, s * 0.21f - 0.115f, 0.17f, s * 0.21f + 0.115f, 0.17f, s * 0.21f, 0.46f); F(SlitC, 0.012f, s * 0.21f - 0.012f, -0.1f, s * 0.21f + 0.012f, -0.1f, s * 0.21f + 0.012f, 0.03f, s * 0.21f - 0.012f, 0.03f); }
                F(SlitC, 0.008f, -0.105f, -0.36f, 0.105f, -0.36f, 0.105f, -0.17f, 0.075f, -0.1f, 0f, -0.07f, -0.075f, -0.1f, -0.105f, -0.17f);
            }
            else if (kind == ProjectKinds.Springs)
            {
                Round(Greys[1], 0.004f, 0.22f, -0.02f, 0.2f, 7); Round(Greys[0], 0.005f, -0.2f, -0.06f, 0.18f, 6); F(Palette.Hex("#8fd6dc"), 0.007f, 0.16f, 0.12f, 0.28f, 0.12f, 0.3f, -0.2f, 0.14f, -0.2f);
                var p = new Vector3[20]; for (int i = 0; i < 20; i++) p[i] = c + V(Mathf.Cos(Mathf.Tau * i / 20) * 0.42f, -0.22f + Mathf.Sin(Mathf.Tau * i / 20) * 0.12f, -0.009f); b.Fan(Palette.Hex("#6fd0cf"), Fwd, p);
                for (int s = -1; s <= 1; s++) b.Tube(new[] { c + V(s * 0.17f, -0.1f, -0.014f), c + V(s * 0.17f + 0.05f, 0.04f, -0.014f), c + V(s * 0.17f - 0.04f, 0.18f, -0.014f), c + V(s * 0.17f + 0.02f, 0.32f, -0.014f) }, 0.014f, White, 5);
            }
            else
            {
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, -0.45f), c + V(0.12f, -0.16f, 0)))) { var o = c; c = Vector3.Zero; F(Red, 0.006f, -0.055f, -0.1f, 0.055f, -0.1f, 0.055f, 0.14f, -0.055f, 0.14f); F(Gold, 0.008f, -0.055f, 0f, 0.055f, 0f, 0.055f, 0.05f, -0.055f, 0.05f); F(Gold, 0.007f, -0.085f, 0.14f, 0.085f, 0.14f, 0f, 0.27f); F(Dark, 0.005f, -0.01f, -0.34f, 0.01f, -0.34f, 0.01f, -0.1f, -0.01f, -0.1f); c = o; }
                for (int k = 0; k < 10; k++) { float a = Mathf.Tau * k / 10; Vector3 d = V(Mathf.Cos(a), Mathf.Sin(a), 0), q = c + V(-0.24f, 0.16f, -0.008f), t = V(-d.Y, d.X, 0) * 0.018f; b.Fan(new[] { Gold, Palette.Hex("#5678a8"), Palette.Hex("#a77be0") }[k % 3], Fwd, [q + d * 0.05f - t * 0.4f, q + d * 0.05f + t * 0.4f, q + d * 0.19f + t, q + d * 0.19f - t]); }
            }
        }
    }
}
