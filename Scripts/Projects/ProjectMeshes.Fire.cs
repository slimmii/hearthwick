// The fireworks' stand: a stage of planks with mortars in three sizes, racks of rockets before a frame of poles, bunting, and
// wheels on top. What is there says how full the pot is; what goes up in the evening is FireworksNode's.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Projects
{
    public static partial class ProjectMeshes
    {
        static readonly Color[] Crackers = { Palette.Hex("#d9553f"), Palette.Hex("#f2c14e"), Palette.Hex("#5678a8"), Palette.Hex("#6fae5a"), Palette.Hex("#a77be0"), Palette.Hex("#f7f1e6") };
        /// <summary>Where the wheels turn, and how big they are: two small ones, then the great one.</summary>
        internal static readonly (Vector3 At, float R)[] WheelsAt = { (new(-2.8f, 5.3f, 1.3f), 0.62f), (new(2.8f, 5.3f, 1.3f), 0.62f), (new(0, 5.9f, 1.3f), 0.95f) };

        /// <summary>The mouth of the mortar a shell leaves by (Shell.Slot, 0 to 9).</summary>
        internal static Vector3 Mouth(int slot) => slot < 4 ? V(-1.9f + 1.27f * slot, 1.75f, 0.62f) : V(-2.1f + 0.84f * (slot - 4), 1.42f, -0.2f);

        static void Fireworks(Work w, string id, int k)
        {
            var b = w.B;
            switch (id)
            {
                case "stage":
                    for (int i = 0; i < 12; i++) b.Slab(V(-2.75f + 0.5f * i, 0.5f, 0.2f), Z, X, V(3.2f, 0.09f, 0.48f), Vary(Plank, 1, i, 0.16f));
                    foreach (float x in new[] { -2.8f, -0.95f, 0.95f, 2.8f }) { foreach (float z in new[] { -1.2f, 1.6f }) b.RoundBox(V(x, 0.2f, z), V(0.18f, 0.5f, 0.18f), 0.03f, Palette.Wood, 1); b.Beam(V(x, 0.39f, -1.36f), V(x, 0.39f, 1.76f), 0.12f, 0.13f, Palette.Wood); }
                    w.Box(0, 0.28f, 0.2f, 6f, 0.55f, 3.2f);
                    break;
                case "frame":
                    foreach (float x in new[] { -2.8f, 0f, 2.8f }) { Pole(w, V(x, 0.5f, 1.5f), V(x, 5.2f, 1.5f), 0.08f); Pole(w, V(x, 0f, 3.1f), V(x, 3.6f, 1.58f), 0.06f); foreach (float y in new[] { 1.85f, 3.25f, 4.65f }) Lash(b, V(x, y, 1.5f), 0.09f); }
                    foreach (float y in new[] { 1.9f, 3.3f, 4.7f }) Pole(w, V(-3.2f, y, 1.38f), V(3.2f, y + 0.04f, 1.38f), 0.06f, false);
                    foreach (int s in Sides) Pole(w, V(s * 2.8f, 0.7f, 1.62f), V(0, 3.2f, 1.62f), 0.045f, false);
                    break;
                case "rack":
                {
                    float y = new[] { 0.55f, 1.9f, 3.3f }[k];
                    for (int i = 0; i < 14; i++) if (Mathf.Abs(-2.5f + 0.38f * i) > 0.2f) Rocket(b, V(-2.5f + 0.38f * i, y - 0.1f, 1.26f), 0.72f, i + k);
                    if (k > 0) b.Beam(V(-2.7f, y - 0.1f, 1.26f), V(2.7f, y - 0.1f, 1.26f), 0.1f, 0.05f, Light);
                    break;
                }
                case "small": for (int i = 0; i < 10; i++) Mortar(b, -2.3f + 0.52f * i, -0.85f, 0.13f, 0.55f, i); break;
                case "mid": for (int i = 0; i < 6; i++) Mortar(b, -2.1f + 0.84f * i, -0.2f, 0.2f, 0.8f, i + 2); w.Box(0, 0.95f, -0.2f, 4.8f, 0.85f, 0.5f); break;
                case "big": for (int i = 0; i < 4; i++) { Mortar(b, -1.9f + 1.27f * i, 0.62f, 0.34f, 1.15f, i + 1); w.Box(-1.9f + 1.27f * i, 1.1f, 0.62f, 0.7f, 1.2f, 0.7f); } break;
                case "dress":
                    foreach (int s in Sides) { Pole(w, V(s * 3.4f, 0, -1.3f), V(s * 3.4f, 4.6f, -1.3f), 0.06f); b.Sphere(V(s * 3.4f, 4.68f, -1.3f), 0.11f, Gold, N(6, 4), N(9, 6)); }
                    Bunting(b, V(-3.4f, 4.4f, -1.3f), V(3.4f, 4.4f, -1.3f), 0.9f, 14, Crackers);
                    using (b.PushXf(V(-3.7f, 0, 0.6f))) PropMeshes.Build(b, "barrel", -1, 8);
                    using (b.PushXf(V(3.75f, 0, 0.5f))) OpenCrate(b, 0.8f, 0.6f, 0.55f, Light);
                    Plain(b);
                    for (int i = 0; i < 4; i++) Rocket(b, V(3.55f + 0.13f * i, 0.1f, 0.45f + 0.1f * (i % 2)), 0.6f, i);
                    w.Box(-3.7f, 0.45f, 0.6f, 0.62f, 0.9f, 0.62f); w.Box(3.75f, 0.3f, 0.5f, 0.8f, 0.6f, 0.6f);
                    break;
                case "wheels": Wheel(w, 0); Wheel(w, 1); break;
                case "wheel": Wheel(w, 2); break;
            }
        }

        static void Rocket(MeshBuilder b, Vector3 p, float s, int k)
        {
            Color c = Crackers[k % 6], c2 = Crackers[(k + 5) % 6];
            b.Cylinder(p, p + Y * (1.5f * s), 0.014f * s, 0.014f * s, Light, 5);
            using (b.Of(Finish.Gloss))
            {
                Turn(b, p + Y * (0.95f * s), c, N(9, 6), 0, 0, 0.06f * s, 0, 0.085f * s, 0.02f * s, 0.085f * s, 0.5f * s, 0.12f * s, 0.52f * s, 0.06f * s, 0.68f * s, 0, 0.82f * s);
                if (Rich) foreach (float q in new[] { 0.1f, 0.26f, 0.4f }) Turn(b, p + Y * ((0.95f + q) * s), c2, 9, 0.083f * s, -0.034f * s, 0.093f * s, -0.03f * s, 0.093f * s, 0.03f * s, 0.083f * s, 0.034f * s);
            }
        }

        static void Mortar(MeshBuilder b, float x, float z, float r, float h, int k)
        {
            var p = V(x, 0.545f, z);
            using (b.Of(Finish.Gloss)) b.Lathe(p, new Vector2[] { new(r * 1.15f, 0), new(r * 1.15f, 0.06f), new(r, 0.08f), new(r, h), new(r * 1.12f, h + 0.02f), new(r * 1.12f, h + 0.08f), new(r * 0.82f, h + 0.08f) }, Crackers[k % 6], N(14, 8));
            // (looked into from above: dark)
            Dish(b, p, Palette.Hex("#2a211c"), N(14, 8), r * 0.82f, h + 0.08f, r * 0.8f, h * 0.6f, 0, h * 0.6f);
            if (Rich) using (b.Of(Finish.Metal)) foreach (float q in new[] { 0.25f, 0.7f }) Turn(b, p, Iron, 14, r - 0.002f, h * q - 0.04f, r + 0.02f, h * q - 0.034f, r + 0.02f, h * q + 0.034f, r - 0.002f, h * q + 0.04f);
        }

        static void Wheel(Work w, int i)
        {
            var (c, r) = WheelsAt[i];
            Pole(w, V(c.X, 4.6f, 1.5f), V(c.X, c.Y + 0.1f, 1.5f), 0.06f, false);
            w.B.Cylinder(V(c.X, c.Y, 1.55f), V(c.X, c.Y, 1.3f), 0.03f, 0.03f, Iron, 8);
            var b = new MeshBuilder();
            b.TurnedZ(Vector3.Zero, new Vector2[] { new(r - 0.06f, -0.03f), new(r, -0.03f), new(r, 0.03f), new(r - 0.06f, 0.03f), new(r - 0.06f, -0.03f) }, Gold, N(24, 12));
            b.TurnedZ(Vector3.Zero, new Vector2[] { new(0, -0.07f), new(0.12f, -0.055f), new(0.12f, 0.055f), new(0, 0.07f) }, Red, 10);
            for (int k = 0; k < 8; k++)
            {
                float a = Mathf.Tau * k / 8f;
                Vector3 d = V(Mathf.Cos(a), Mathf.Sin(a), 0), t = V(-d.Y, d.X, 0), q = d * r;
                b.Beam(d * 0.1f, d * (r - 0.04f), 0.035f, 0.035f, Light);
                using (b.Of(Finish.Gloss)) b.Cylinder(q - t * 0.17f, q + t * 0.17f, 0.055f, 0.055f, Crackers[k % 6], N(8, 5));
            }
            w.Moving.Add(("wheel" + i, c, 0f, b));
        }
    }
}
