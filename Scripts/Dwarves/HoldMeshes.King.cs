// The king of Emberhold: a statue, as high as the crags beside him, sitting with his hands on the arms of his throne. His
// boots stand either side of the gate, his robe hangs over it and his beard down to it, in locks and a plait with rings of
// bronze; the forge's light is in the slits of his eyes. His helmet carries the citadel for a crown, a beacon on its keep.
// (Built of the same courses and blocks as the walls, cracked, the tip of his moustache broken off: stone, not flesh.)
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using R = (float X0, float X1, float Z0, float Z1, float Y);

namespace Hearthwick.Dwarves
{
    public static partial class HoldMeshes
    {
        /// <summary>His hands on the arms of the throne: the hammer's on the right of whoever looks at him (HammerX), the one
        /// under the bowl of fire on the left; how far out they lie.</summary>
        public const float HammerX = -27f, EmberX = 27f, HandZ = -26.6f;
        /// <summary>His head, beard and crown are built this much larger, about this point.</summary>
        const float HeadSize = 1.17f;
        static readonly Vector3 HeadAt = new(0f, 50f, 6f);

        static IDisposable Headed(MeshBuilder b) => b.PushXf(new Transform3D(Basis.Identity.Scaled(Vector3.One * HeadSize), HeadAt - HeadAt * HeadSize));
        /// <summary>A point of his head in the hold's frame.</summary>
        static Vector3 OfHead(Vector3 p) => HeadAt + (p - HeadAt) * HeadSize;

        /// <summary>The fire in the bowl his left hand holds, the beacon on his crown, his eyes, the crown's four towers' tops: where
        /// their light is.</summary>
        public static readonly Vector3 EmberFire = new(EmberX, 35.6f, HandZ);
        public static readonly Vector3 Beacon = OfHead(new Vector3(0f, 127.2f, 9.5f));
        public static readonly Vector3[] Eyes = { OfHead(new Vector3(-6.4f, 66f, -8.5f)), OfHead(new Vector3(6.4f, 66f, -8.5f)) };

        /// <summary>His boots either side of the gate, greaves, knees, the mail over his thighs, his robe over the arch.</summary>
        public static void KingLegs(MeshBuilder b)
        {
            foreach (int s in Sides)
            {
                Plain(b, (8.9f, 19.3f, -14.3f, 3f, -1f), (9f, 19.2f, -14.2f, 3f, 1.2f), AshD, s);                               // the sole
                Frus(b, (9.3f, 18.9f, -13.7f, 3f, 1.2f), (10f, 18.2f, -12f, 3f, 4.6f), Ash, 10 + s, s, 1.7f, 2.4f);              // the foot
                Frus(b, (9.9f, 18.3f, -8.8f, 3f, 4.6f), (10.8f, 17.4f, -4.8f, 3f, 9f), Ash, 14 + s, s, 1.5f, 2.4f);              // the instep
                Plain(b, (9f, 19.2f, -14.1f, -10.6f, 1.2f), (9.8f, 18.4f, -12.4f, -10.6f, 5f), Bronze, s, BronzeL);              // a bronze toe cap
                for (int i = 0; i < 5 && !solid; i++) { float x = s * (10.4f + i * 1.85f); b.Cylinder(V(x, 2f, -13.8f), V(x, 2f, -14.15f), 0.24f, 0.1f, Gold, 6); }
                Gem(b, V(s * 14.1f, 3.4f, -13.05f), 1.6f, 1f, 0.6f, BronzeL);
                Frus(b, (10.2f, 18f, -4.6f, 4f, 8.6f), (9.2f, 19f, -7.2f, 4f, 22.6f), Ash, 20 + s, s, 2.3f, 2.6f);               // the greave
                Hexa(b, new[] { V(s * 12.7f, 9.5f, -4.4f), V(s * 14.1f, 9.5f, -6.2f), V(s * 15.5f, 9.5f, -4.4f), V(s * 14.1f, 9.5f, -3f) },
                    new[] { V(s * 12.3f, 21.2f, -7f), V(s * 14.1f, 22.4f, -9.4f), V(s * 15.9f, 21.2f, -7f), V(s * 14.1f, 21.2f, -5f) }, AshL, 24 + s, 2.3f, 9f);
                Plain(b, (9.9f, 18.3f, -5.3f, 4f, 8.8f), (9.8f, 18.4f, -5.6f, 4f, 10.2f), Bronze, s, BronzeL);
                Plain(b, (9f, 19.2f, -7.6f, 4f, 20f), (8.8f, 19.4f, -8f, 4f, 21.4f), Bronze, s, BronzeL);
                // the knee: a cap in steps, a boss on it
                Frus(b, (8.6f, 19.6f, -9.6f, 1f, 22f), (9.2f, 19f, -12.6f, 1f, 25.4f), AshL, 30 + s, s, 1.8f, 3f);
                Frus(b, (9.2f, 19f, -12.6f, 1f, 25.4f), (10.6f, 17.6f, -10.2f, 3f, 29.8f), AshL, 34 + s, s, 1.8f, 3f);
                b.Cylinder(V(s * 14.1f, 25.6f, -12f), V(s * 14.1f, 25.6f, -13.4f), 2.3f, 1.9f, BronzeD, 8, smooth: false);
                Gem(b, V(s * 14.1f, 25.6f, -13.4f), 1.3f, 1.3f, 1.1f, Gold);
                // the thigh, plates of mail over it
                Frus(b, (9.4f, 18.8f, -8f, 15f, 21.5f), (9.8f, 18.4f, -8f, 15f, 30f), AshD, 38 + s, s);
                for (int k = 0; k < 3; k++)
                    Plain(b, (8.4f - 0.2f * k, 19.8f + 0.2f * k, -5.4f + 4.6f * k, 0.6f + 4.6f * k, 23.4f + 0.9f * k), (9f - 0.2f * k, 19.2f + 0.2f * k, -4.4f + 4.6f * k, 1.6f + 4.6f * k, 31.2f + 1.3f * k), Shade(Ash, -0.06f * k), s, AshL);
            }
            Crack(b, V(-18f, 8.6f, -4.62f), V(-10.2f, 8.6f, -4.62f), V(-9.2f, 22.6f, -7.22f), V(-19f, 22.6f, -7.22f), 0.12f, 0.95f, 0.3f, 0.2f, 21, V(-14f, 15f, 2f), 0.34f);
            // his robe between the knees, over the arch: folds, a hem with chevrons
            Frus(b, (-9.2f, 9.2f, -1.6f, 14f, 24.6f), (-8.8f, 8.8f, -3.6f, 14f, 33f), AshD, 44, course: 2.8f, block: 2.4f, bottom: true);
            Plain(b, (-9.4f, 9.4f, -2.2f, 14f, 23.4f), (-9.4f, 9.4f, -2.2f, 14f, 25f), Bronze, bottom: true);
            for (int i = 0; i < 9 && !solid; i++) { float x = (i - 4) * 2f; Tri(b, V(x - 0.9f, 23.6f, -2.4f), V(x + 0.9f, 23.6f, -2.4f), V(x, 24.8f, -2.4f), Gold, V(x, 24f, 3f)); }
        }

        /// <summary>His belt, breastplate and collar, the pauldrons in three plates, the upper arms.</summary>
        public static void KingBody(MeshBuilder b)
        {
            Frus(b, (-18.4f, 18.4f, 0.6f, 25.9f, 30f), (-19f, 19f, 0.2f, 25.9f, 34.4f), BronzeD, 50, course: 1.6f, block: 3.2f);
            for (int i = -3; i <= 3; i++) if (i != 0) Gem(b, V(i * 4.6f, 32.2f, 0.3f), 1.5f, 1.5f, 0.8f, Bronze);
            Frus(b, (-18.2f, 18.2f, 1.6f, 26f, 34.2f), (-25.5f, 25.5f, -1.6f, 26f, 52f), Ash, 54, course: 2.9f, block: 4.2f);
            Frus(b, (-25.5f, 25.5f, -1.6f, 26f, 52f), (-14f, 14f, 2f, 24f, 59.5f), AshD, 58, course: 2.6f, block: 4f);
            Crack(b, V(-18.2f, 34.2f, 1.6f), V(18.2f, 34.2f, 1.6f), V(25.5f, 52f, -1.6f), V(-25.5f, 52f, -1.6f), 0.86f, 0.06f, 0.78f, 0.9f, 55, V(0f, 43f, 20f), 0.4f);
            (R Lo, R Hi)[] plates =
            {
                ((23.5f, 40f, -7.4f, 20f, 40f), (24.5f, 38.2f, -6.2f, 20f, 47.2f)), ((19f, 37.6f, -7f, 21f, 45.4f), (20f, 34.6f, -4.6f, 21f, 52.6f)), ((14.6f, 33.2f, -5.6f, 22f, 50.6f), (16.4f, 28f, -1.6f, 21f, 58.6f)),
            };
            foreach (int s in Sides)
            {
                // (the plates overlap, the lowest first; a rim of bronze to each)
                for (int k = 0; k < 3; k++)
                {
                    var (lo, hi) = plates[k];
                    Frus(b, lo, hi, k == 2 ? AshL : Ash, 60 + 7 * k + s, s, 2.4f, 3.4f, bottom: true);
                    Plain(b, (lo.X0 - 0.4f, lo.X1 + 0.5f, lo.Z0 - 0.6f, lo.Z1, lo.Y - 0.7f), (lo.X0 - 0.3f, lo.X1 + 0.4f, lo.Z0 - 0.5f, lo.Z1, lo.Y + 0.8f), Bronze, s, BronzeL, bottom: true);
                }
                for (int i = 0; i < 4; i++) Gem(b, V(s * (22.6f + i * 3.6f), 48.6f, -5.9f + 0.05f * i), 0.9f, 0.9f, 0.7f, Gold);
                Frus(b, (25.6f, 37.6f, -3.4f, 12f, 27f), (25.6f, 38f, -4.8f, 14f, 42.05f), AshD, 80 + s, s, 2.8f, 3.4f);
                Plain(b, (25.2f, 38.2f, -4.4f, 12f, 35f), (25.2f, 38.2f, -4.7f, 12f, 37.2f), Bronze, s, BronzeL, bottom: true);
            }
            Crack(b, V(-37.6f, 45.4f, -7f), V(-19f, 45.4f, -7f), V(-20f, 52.6f, -4.6f), V(-34.6f, 52.6f, -4.6f), 0.35f, 1f, 0.2f, 0f, 63, V(-28f, 48f, 10f), 0.34f);
        }

        /// <summary>His forearms along the arms of the throne; the right hand round the hammer's haft, the left open under a
        /// bowl.</summary>
        public static void KingArms(MeshBuilder b)
        {
            const float x1 = 31.4f, x2 = EmberX;
            foreach (int s in Sides)
            {
                Sec[] secs =
                {
                    new(V(s * x1, 31f, 4f), 5.6f, 5.2f), new(V(s * (x1 - 0.2f), 31f, 0.6f), 5.8f, 5.4f), new(V(s * (x1 - 0.8f), 30.9f, -3f), 5.5f, 5.1f), new(V(s * (x1 - 1.6f), 30.7f, -6.4f), 5.1f, 4.8f),
                    new(V(s * (x1 - 2.3f), 30.6f, -9.8f), 4.8f, 4.5f), new(V(s * (x1 - 3.1f), 30.5f, -13.2f), 4.4f, 4.2f), new(V(s * (x1 - 3.8f), 30.4f, -16.6f), 4f, 3.9f), new(V(s * (x2 + 0.1f), 30.4f, -20.4f), 3.7f, 3.6f),
                };
                Tube(b, secs, Ash, 90 + s);
                // the vambrace: bronze at both its ends, a keel along it, the elbow's cop
                foreach (int i in new[] { 2, 6 })
                    Tube(b, new[] { new Sec(secs[i].At, secs[i].W + 0.55f, secs[i].H + 0.55f), new Sec(secs[i].At.Lerp(secs[i + 1].At, 0.55f), secs[i].W + 0.45f, secs[i].H + 0.45f) }, Bronze, 94);
                Hexa(b, new[] { V(s * (x1 - 2.6f), 34.9f, -5.6f), V(s * x1, 34.9f, -5.6f), V(s * (x2 + 1.4f), 33.4f, -17.6f), V(s * (x2 - 0.6f), 33.4f, -17.6f) },
                    new[] { V(s * (x1 - 1.6f), 36.9f, -5f), V(s * (x1 - 1f), 36.9f, -5f), V(s * (x2 + 0.7f), 34.8f, -17.8f), V(s * (x2 + 0.1f), 34.8f, -17.8f) }, AshL, 97, 9f, 3f);
                Frus(b, (24.6f, 38.8f, -4.6f, 6f, 26f), (27f, 36.6f, -6.2f, 5f, 30.6f), AshL, 100 + s, s, 2.3f, 3f);
            }
            // the right fist: its back, four fingers one over the other round the haft, the thumb over them
            float x = HammerX;
            Frus(b, (x - 4f, x + 4f, -26.4f, -19.8f, 26.2f), (x - 4f, x + 4f, -26.4f, -19.8f, 35.55f), Ash, 110, course: 2.4f, block: 3f);
            for (int k = 0; k < 4; k++)
            {
                float y = 26f + 2.45f * k, w = 0.25f * (k % 2);
                Frus(b, (x - 4.7f + w, x + 4.3f - w, -31f + w, -26f, y), (x - 4.6f + w, x + 4.2f - w, -30.7f + w, -26f, y + 2.25f), Shade(Ash, k % 2 == 1 ? 0.05f : -0.03f), 114 + k, course: 3f, block: 3.1f, bottom: true);
                Plain(b, (x + 3.9f - w, x + 5f - w, -30.4f + w, -24.4f, y + 0.1f), (x + 3.9f - w, x + 4.8f - w, -30.2f + w, -24.6f, y + 2.1f), AshD, bottom: true);
            }
            Hexa(b, new[] { V(x - 5.4f, 33f, -27f), V(x - 3.2f, 33f, -30.9f), V(x + 1f, 35.3f, -31.6f), V(x + 1f, 35.3f, -27.4f) },
                new[] { V(x - 5f, 35.8f, -26.6f), V(x - 3f, 35.9f, -30.6f), V(x + 1f, 37.6f, -31f), V(x + 1f, 37.6f, -27.4f) }, AshL, 119, 4f, 2.4f);
            // the left hand: the palm open under the bowl, its fingers up round it
            x = EmberX;
            Frus(b, (x - 4.4f, x + 4.4f, -31.2f, -19.6f, 26.2f), (x - 5f, x + 5f, -32.6f, -19.6f, 30.4f), Ash, 122, course: 2.2f, block: 3f);
            foreach (int deg in new[] { -158, -124, -90, -56, 14 })
            {
                float c = Mathf.Cos(Mathf.DegToRad(deg)), d = Mathf.Sin(Mathf.DegToRad(deg));
                var t = V(-d, 0f, c) * 1.25f;
                Vector3 P(float r, float y) => V(EmberX + c * r, y, HandZ + d * r);
                foreach (var (r0, y0, r1, y1) in new[] { (4f, 28.6f, 6.9f, 31.6f), (6.9f, 31.6f, 7.4f, 35.2f) })
                    Hexa(b, new[] { P(r0 - 1f, y0) - t, P(r0 - 1f, y0) + t, P(r0 + 1f, y0 - 1f) + t, P(r0 + 1f, y0 - 1f) - t },
                        new[] { P(r1 - 1f, y1) - t * 0.9f, P(r1 - 1f, y1) + t * 0.9f, P(r1 + 0.9f, y1 - 0.3f) + t * 0.9f, P(r1 + 0.9f, y1 - 0.3f) - t * 0.9f }, y0 > 30f ? AshL : Ash, 124 + deg, 4f, 4f);
            }
        }

        /// <summary>The bowl of embers in his left hand (its fire is the feature's).</summary>
        public static void EmberBowl(MeshBuilder b)
        {
            var at = V(EmberX, 0f, HandZ);
            Color[] rows = { BronzeD, Bronze, Bronze, BronzeL, Gold, BronzeD };
            b.Turned(at, new Vector2[] { new(2.2f, 29.8f), new(4.6f, 31.6f), new(6f, 34.2f), new(6.6f, 36.4f), new(6.2f, 37.2f), new(5.6f, 36.8f) }, Bronze, 12, 0.3f, 130, i => rows[i], inside: V(0f, 34.5f, 0f));
            if (solid) { b.Turned(at, new Vector2[] { new(5.6f, 36.8f), new(0f, 35.6f) }, Bronze, 8, inside: V(0f, 30f, 0f)); return; }
            On(b, Mat.Emissive, () =>
            {
                b.Turned(at, new Vector2[] { new(5.7f, 36.2f), new(4f, 35.7f), new(0f, 35.3f) }, Coal, 12, 0f, 131, i => i == 0 ? Ember : Coal, inside: V(0f, 30f, 0f));
                for (int i = 0; i < 11; i++)
                {
                    float a = Mathf.Tau * i / 11f + H(132, i), r = i == 0 ? 0f : 1.6f + 2.6f * H(133, i);
                    b.Lump(at + V(Mathf.Cos(a) * r, 35.9f, Mathf.Sin(a) * r), V(1.1f, 0.6f, 1f), H(134, i) < 0.5f ? Ember : Coal, 135 + i, -1, 0.2f);
                }
            });
        }

        /// <summary>The hammer he has set down on the arm of the throne: a haft bound with bronze, a head of stone, a rune in its
        /// face.</summary>
        public static void KingHammer(MeshBuilder b)
        {
            const float x = HammerX, z = -27.4f;
            b.Turned(V(x, 0f, z), new Vector2[] { new(2.6f, 23.6f), new(2.6f, 25.4f), new(1.9f, 26.2f), new(1.8f, 49f) }, AshD, 8, 0.3f, 140);
            foreach (float y in new[] { 37.6f, 42.4f })
                b.Turned(V(x, 0f, z), new Vector2[] { new(1.9f, y), new(2.35f, y + 0.3f), new(2.35f, y + 1.3f), new(1.9f, y + 1.6f) }, Bronze, 8, 0.3f, 141);
            Frus(b, (x - 5f, x + 5f, z - 3.9f, z + 3.9f, 47.2f), (x - 5f, x + 5f, z - 3.9f, z + 3.9f, 56.4f), Ash, 142, course: 2.4f, block: 3.4f, bottom: true);
            foreach (int s in Sides)
            {
                Frus(b, Span(x, s, 4.8f, 9.8f, z - 5f, z + 5f, 46.2f), Span(x, s, 4.8f, 9.8f, z - 5f, z + 5f, 57.4f), AshL, 146 + s, course: 2.4f, block: 2.8f, bottom: true);
                Plain(b, Span(x, s, 4.2f, 5.8f, z - 5.4f, z + 5.4f, 45.8f), Span(x, s, 4.2f, 5.8f, z - 5.4f, z + 5.4f, 57.8f), Bronze, top: BronzeL, bottom: true);
                Plain(b, Span(x, s, 9.5f, 10.9f, z - 4.3f, z + 4.3f, 46.9f), Span(x, s, 9.5f, 10.9f, z - 4.3f, z + 4.3f, 56.7f), AshD, bottom: true);
            }
            Plain(b, (x - 1.8f, x + 1.8f, z - 1.8f, z + 1.8f, 56.4f), (x - 1.1f, x + 1.1f, z - 1.1f, z + 1.1f, 59.2f), Bronze, top: Gold);
            RuneAt(b, V(x, 51.8f, z - 3.92f), 3f, "hearth");
            Crack(b, V(x - 9.8f, 46.2f, z - 5f), V(x - 4.8f, 46.2f, z - 5f), V(x - 4.8f, 57.4f, z - 5f), V(x - 9.8f, 57.4f, z - 5f), 0.1f, 1f, 0.6f, 0.2f, 147, V(x - 7f, 52f, z), 0.3f);
        }

        /// <summary>A lock of the beard: a keeled strand of blocks from its root to a cut point.</summary>
        static void Strand(MeshBuilder b, Vector3 from, Vector3 to, float w0, float w1, float deep, Color col, int seed)
        {
            int n = solid ? 1 : Math.Max(2, Mathf.RoundToInt((from.Y - to.Y) / (3.4f * Lay * (w0 < 0.6f ? 0.3f : 1f))));
            (Vector3 L, Vector3 K, Vector3 R) Ring(int i)
            {
                float t = i / (float)n, w = Mathf.Lerp(w0, w1, t);
                var c = from.Lerp(to, t);
                return (c - V(w, 0f, 0f), c - V(0f, 0f, deep), c + V(w, 0f, 0f));
            }
            var was = Ring(0);
            for (int i = 0; i < n; i++)
            {
                var next = Ring(i + 1);
                var (l, k, r) = was;
                var m = (was.L + was.R) * 0.5f + V(0f, 0f, 2f);
                if (i > 0)
                {
                    (l, k, r) = (l.Lerp(next.L, 0.05f), k.Lerp(next.K, 0.05f), r.Lerp(next.R, 0.05f));
                    Quad(b, was.L, was.K, k, l, Joint, m); Quad(b, was.K, was.R, r, k, Joint, m);
                }
                var c = Shade(col, (H(seed, i) - 0.5f) * 0.16f);
                m = (l + next.R) * 0.5f + V(0f, 0f, 2f);
                Quad(b, l, k, next.K, next.L, c.Lightened(0.05f), m); Quad(b, k, r, next.R, next.K, c.Darkened(0.07f), m);
                was = next;
            }
            var tip = to + V(0f, -1.5f * w1, 0.2f);
            var mid = (was.L + was.R) * 0.5f + V(0f, 0f, 2f);
            Tri(b, was.L, was.K, tip, col, mid); Tri(b, was.K, was.R, tip, col.Darkened(0.1f), mid);
        }

        /// <summary>A bronze ring round a plait.</summary>
        static void PlaitRing(MeshBuilder b, Vector3 at, float r, float h, int seed)
        {
            Color[] rows = { BronzeD, BronzeL, Bronze, BronzeD };
            b.Turned(at, new Vector2[] { new(r * 0.9f, -h / 2f), new(r * 1.08f, -h * 0.3f), new(r * 1.08f, h * 0.3f), new(r * 0.9f, h / 2f) }, Bronze, 8, 0.3f, seed, i => rows[i]);
        }

        /// <summary>A plait: wedges of stone laid over each other from either side.</summary>
        static void Plait(MeshBuilder b, Vector3 from, Vector3 to, float w, int seed, float step = 2.5f)
        {
            int n = Math.Max(2, Mathf.RoundToInt((from.Y - to.Y) / step));
            float h = (from.Y - to.Y) / n;
            float[] tone = { 0.08f, 0f, -0.12f, -0.2f, 0.02f };
            for (int i = 0; i <= n; i++)
            {
                float t = i / (n + 0.6f), W = w * (1f - 0.3f * t);
                int s = i % 2 == 1 ? 1 : -1;
                var p = from.Lerp(to, t);
                // (a lobe: out at the side, down and across under the next one)
                Vector3[] q = { p + V(s * W * 0.25f, 0.75f * h, 0.1f * W), p + V(s * W, 0.3f * h, 0.35f * W), p + V(s * W * 0.95f, -0.35f * h, 0.35f * W), p + V(-s * W * 0.3f, -1.05f * h, 0f), p + V(-s * W * 0.5f, -0.35f * h, -0.2f * W) };
                var m = p + V(s * W * 0.25f, -0.1f * h, -0.75f * W);
                var col = Shade(AshL, (H(seed, i) - 0.5f) * 0.16f);
                for (int k = 0; k < 5; k++) Tri(b, q[k], q[(k + 1) % 5], m, Shade(col, tone[k]), p + V(0f, 0f, 4f));
            }
        }

        /// <summary>His face under the helmet: a heavy brow, slits of eyes with the forge's light in them, nose, moustache, the
        /// helmet's cheek plates.</summary>
        public static void KingHead(MeshBuilder b)
        {
            using var large = Headed(b);
            Frus(b, (-11.4f, 11.4f, -3.4f, 21.9f, 54f), (-12.6f, 12.6f, -4.4f, 21.9f, 74f), Ash, 150, course: 2.6f, block: 3.6f);
            // the nose
            Plain(b, (-3.9f, 3.9f, -10.6f, -4f, 57.4f), (-3.5f, 3.5f, -12.6f, -4f, 59f), AshD, bottom: true);
            Frus(b, (-3.5f, 3.5f, -12.6f, -4f, 59f), (-1.7f, 1.7f, -8.4f, -4f, 68.6f), AshL, 154, course: 2.4f, block: 9f);
            foreach (int s in Sides)
            {
                // the sockets, dark, and the eyes in them; the cheeks
                var inside = V(s * 6f, 66f, 5f);
                Quad(b, V(s * 2.4f, 63.6f, -5f), V(s * 11f, 64.4f, -4.9f), V(s * 11.6f, 69.6f, -5f), V(s * 1.6f, 67.6f, -5f), Deep, inside);
                On(b, Mat.Emissive, () =>
                {
                    Quad(b, V(s * 3.4f, 64.7f, -5.35f), V(s * 9.4f, 65.9f, -5.35f), V(s * 9f, 67.2f, -5.35f), V(s * 3.8f, 66.5f, -5.35f), Coal, inside);
                    Quad(b, V(s * 4.6f, 65.25f, -5.45f), V(s * 8.4f, 65.95f, -5.45f), V(s * 8.2f, 66.6f, -5.45f), V(s * 4.8f, 66.1f, -5.45f), Fire, inside);
                });
                Hexa(b, new[] { V(s * 3.4f, 56f, -8.6f), V(s * 11.6f, 55.4f, -5.8f), V(s * 11.6f, 55.4f, 0f), V(s * 3.4f, 56f, 0f) },
                    new[] { V(s * 2.6f, 63.4f, -7f), V(s * 11.2f, 64.6f, -7f), V(s * 11.2f, 64.6f, 0f), V(s * 2.6f, 63.4f, 0f) }, Ash, 158 + s, 2.4f, 3.2f);
                // the brow: a ledge of stone, low at the nose
                Hexa(b, new[] { V(0f, 66.6f, -11.2f), V(s * 12.4f, 69f, -9f), V(s * 12.4f, 69.6f, -3f), V(0f, 67.6f, -3f) },
                    new[] { V(0f, 70.2f, -10.8f), V(s * 13.2f, 73.2f, -8.8f), V(s * 13.2f, 73.2f, -3f), V(0f, 71f, -3f) }, AshL, 162 + s, 1.9f, 3.2f, bottom: true);
                // the moustache: two strands a side sweeping out from under the nose, their ends turned up, in bronze
                for (int k = 0; k < 2; k++)
                {
                    float dy = -1.7f * k, dz = 0.7f * k, r = k == 0 ? 2.3f : 1.9f;
                    var pts = new List<Vector3> { V(s * 0.9f, 57f + dy, -11.6f + dz), V(s * 4.4f, 55.7f + dy, -13.2f + dz), V(s * 8.4f, 53f + dy, -13.2f + dz), V(s * 12.4f, 50.6f + dy, -11.4f + dz), V(s * 15.8f, 50.4f + dy, -9.4f + dz), V(s * 18f, 52.4f + dy, -8.4f + dz) };
                    var rr = new List<float> { r * 0.8f, r, r * 0.95f, r * 0.8f, r * 0.55f, r * 0.22f };
                    // (the tip of the one on the right broke off long ago)
                    bool broken = s < 0 && k == 0;
                    if (broken) { pts.RemoveAt(5); rr.RemoveAt(5); rr[4] = r * 0.62f; }
                    b.Limb(pts, rr, k == 0 ? AshL : Ash, 6, 0f, 166 + 3 * k + s, Ash, AshD, twist: 0f);
                    if (broken) continue;
                    Vector3 p = pts[4], q = pts[5];
                    float e = rr[4] * 1.15f;
                    b.Limb(new[] { p.Lerp(q, 0.1f), p.Lerp(q, 0.75f), q + (q - p) * 0.35f }, new[] { e, e * 0.75f, 0.05f }, Bronze, 6, 0f, 7, BronzeD, twist: 0f);
                }
                // the helmet's cheek plates, an edge of bronze
                Hexa(b, new[] { V(s * 11.4f, 52f, -5f), V(s * 14.6f, 53.6f, -3f), V(s * 14.6f, 53.6f, 10f), V(s * 11.4f, 52f, 10f) },
                    new[] { V(s * 11.8f, 73f, -8f), V(s * 15.2f, 73f, -6.4f), V(s * 15.2f, 73f, 12f), V(s * 11.8f, 73f, 12f) }, AshD, 172 + s, 2.9f, 4f, bottom: true);
                Hexa(b, new[] { V(s * 10.6f, 51.4f, -5.6f), V(s * 11.8f, 52f, -5.8f), V(s * 11.8f, 52f, -4f), V(s * 10.6f, 51.4f, -4f) },
                    new[] { V(s * 11f, 72.6f, -8.9f), V(s * 12.4f, 72.6f, -8.9f), V(s * 12.4f, 72.6f, -6f), V(s * 11f, 72.6f, -6f) }, Bronze, 176, 30f, 9f);
            }
            // a crack down from the brow over his right cheek
            Crack(b, V(-12.4f, 69f, -9f), V(0f, 66.6f, -11.2f), V(0f, 70.2f, -10.8f), V(-13.2f, 73.2f, -8.8f), 0.42f, 1f, 0.52f, 0f, 163, V(-6f, 70f, 0f), 0.3f);
            Crack(b, V(-11.6f, 55.4f, -5.8f), V(-3.4f, 56f, -8.6f), V(-2.6f, 63.4f, -7f), V(-11.2f, 64.6f, -7f), 0.5f, 1f, 0.3f, 0.12f, 164, V(-7f, 60f, 0f), 0.34f);
            Plain(b, (-3.2f, 3.2f, -10.6f, -5f, 51.6f), (-2.6f, 2.6f, -11.2f, -5f, 53.6f), Ash, bottom: true);
        }

        /// <summary>The beard: long locks down over his chest and between his knees, shorter ones over them, a plait with three
        /// bronze rings down the middle to a clasp over the gate, two plaits at the sides.</summary>
        public static void KingBeard(MeshBuilder b)
        {
            using var large = Headed(b);
            for (int i = -5; i <= 5; i++)
            {
                int a = Math.Abs(i);
                Strand(b, V(i * 2.25f, 55f + 1.2f * Math.Max(0, a - 2), -7.8f + 0.45f * a), V(i * 1.5f, 27.6f + 2.6f * a, -13f + 0.7f * a), 1.6f, 1.25f, 1.7f, i % 2 != 0 ? Ash : AshD, 180 + i);
            }
            for (int i = -4; i <= 4; i++)
            {
                int a = Math.Abs(i);
                if (a > 0) Strand(b, V(i * 2.5f, 54f, -9.4f + 0.45f * a), V(i * 2.05f, 40f + 1.6f * a, -12.6f + 0.6f * a), 1.5f, 1.2f, 1.6f, i % 2 != 0 ? AshL : Ash, 200 + i);
            }
            Plait(b, V(0f, 52.6f, -11.6f), V(0f, 27.6f, -15f), 2.5f, 220);
            foreach (var (y, z) in new[] { (45.4f, -12.9f), (36.6f, -14f), (28.4f, -15f) }) PlaitRing(b, V(0f, y, z), 2.5f, 1.5f, 221);
            Strand(b, V(0f, 28f, -14.4f), V(0f, 25.4f, -14f), 1.9f, 1.3f, 1.4f, AshL, 224);
            On(b, Mat.Emissive, () => { Gem(b, V(0f, 45.4f, -15.7f), 1f, 1f, 0.6f, Coal); Gem(b, V(0f, 36.6f, -16.8f), 1f, 1f, 0.6f, Coal); });
            foreach (int s in Sides)
            {
                Plait(b, V(s * 11.4f, 55f, -7.6f), V(s * 10f, 33.4f, -10.4f), 1.7f, 226 + s, 2.2f);
                PlaitRing(b, V(s * 10.1f, 34f, -10.4f), 1.7f, 1.3f, 228);
                Strand(b, V(s * 10f, 33.6f, -10.2f), V(s * 9.8f, 31.4f, -10f), 1.3f, 0.9f, 1f, AshL, 229);
            }
        }

        static readonly string[] RimRunes = { "rock", "peak", "ridge", "hollow", "rime", "pine", "hearth", "path" };

        /// <summary>The helmet's rim with its runes, a crest over the brow, the dome with its ribs, and on it the citadel: a
        /// curtain with battlements, a keep in the middle with the beacon, four towers about it.</summary>
        public static void KingCrown(MeshBuilder b)
        {
            using var large = Headed(b);
            Frus(b, (-14.6f, 14.6f, -8.8f, 22f, 72.6f), (-15f, 15f, -9.4f, 22f, 77.4f), Bronze, 240, course: 5f, block: 3.6f);
            Plain(b, (-15.2f, 15.2f, -9.8f, 22f, 72.2f), (-15.2f, 15.2f, -9.8f, 22f, 73.2f), BronzeL, bottom: true);
            Plain(b, (-15.6f, 15.6f, -10f, 22f, 76.8f), (-15.6f, 15.6f, -10f, 22f, 77.8f), BronzeL, bottom: true);
            for (int i = 0; i < 8; i++) { int k = i < 4 ? i - 4 : i - 3; RuneAt(b, V(k * 3f + 0.6f * Math.Sign(k), 75f, -9.32f), 1.15f, RimRunes[i]); }
            // the crest: a shield of bronze, a flame of gold on it
            Vector3 l = V(-3.4f, 80.4f, -12f), r = V(3.4f, 80.4f, -12f), bl = V(-3.4f, 80.4f, -8f), br = V(3.4f, 80.4f, -8f), tip = V(0f, 84.4f, -11.6f), heart = V(0f, 80f, -10f);
            Hexa(b, new[] { V(-2.4f, 70.6f, -11.4f), V(2.4f, 70.6f, -11.4f), V(2.4f, 70.6f, -8f), V(-2.4f, 70.6f, -8f) }, new[] { l, r, br, bl }, BronzeD, 244, 30f, 30f, bottom: true);
            foreach (var (p, q) in new[] { (l, r), (bl, br), (l, bl), (r, br) }) Tri(b, p, q, tip, BronzeD, heart);
            foreach (var (dx, h, w) in new[] { (0f, 6.6f, 1.5f), (-1.7f, 4f, 0.9f), (1.7f, 4f, 0.9f) })
            {
                Vector3 f = V(dx * 0.6f, 73.4f, -12f), a = V(dx - w, 75.4f, -11.9f), c = V(dx + w, 75.4f, -11.9f), t = V(dx * 1.2f, 73.4f + h, -12.1f), m = V(dx, 75.4f, -13f);
                foreach (var (p, q) in new[] { (f, a), (a, t), (t, c), (c, f) }) Tri(b, p, q, m, Gold, m + V(0f, 0f, 5f));
            }
            // the dome
            Frus(b, (-14.8f, 14.8f, -8.6f, 23f, 77.6f), (-13f, 13f, -6.2f, 23f, 84f), AshD, 250, course: 2.2f, block: 3.4f);
            foreach (float x in new[] { -9.5f, -5.2f, 5.2f, 9.5f })
                Hexa(b, new[] { V(x - 0.7f, 77.6f, -9.3f), V(x + 0.7f, 77.6f, -9.3f), V(x + 0.7f, 77.6f, -8f), V(x - 0.7f, 77.6f, -8f) },
                    new[] { V(x * 0.9f - 0.6f, 84.05f, -6.9f), V(x * 0.9f + 0.6f, 84.05f, -6.9f), V(x * 0.9f + 0.6f, 84.05f, -5.5f), V(x * 0.9f - 0.6f, 84.05f, -5.5f) }, Bronze, 254, 20f, 9f);
            // the citadel's curtain
            Corbels(b, -15.6f, 15.6f, 85.6f, -6.6f, 256, 1.1f, 1.8f, 1.7f);
            foreach (int s in Sides)
                using (b.PushXf(Vector3.Zero, -s * 90f)) Corbels(b, s < 0 ? -23f : -8f, s < 0 ? 8f : 23f, 85.6f, -13.4f, 257, 1.1f, 1.8f, 1.7f);
            Plain(b, (-13.2f, 13.2f, -6.4f, 23f, 83.6f), (-13.2f, 13.2f, -6.4f, 23f, 85.6f), RockD);
            Frus(b, (-15.8f, 15.8f, -8.6f, 25f, 85.6f), (-15.6f, 15.6f, -8.4f, 25f, 90.2f), Rock, 260, course: 2.3f, block: 3.2f, bottom: true);
            for (int i = -4; i <= 4; i += 2) Slit(b, i * 3f, 87.7f, -8.5f, 0.8f, 1.9f);
            Merlons(b, -15f, -7.9f, 15f, -7.9f, 90.2f, 262, 1.5f, 2f, 1f); Merlons(b, 15f, -7.9f, 15f, 24f, 90.2f, 263, 1.5f, 2f, 1f); Merlons(b, -15f, 24f, -15f, -7.9f, 90.2f, 264, 1.5f, 2f, 1f);
            float top = Keep(b, 0f, 9.5f, 7.2f, 90f, 121f, 270, 3);
            foreach (int s in Sides)
            {
                Keep(b, s * 11.6f, -2.6f, 3.9f, 86f, s > 0 ? 104.5f : 107.5f, 280 + s * 3, 2);
                Keep(b, s * 11.4f, 17f, 4.3f, 88f, s < 0 ? 112f : 109f, 290 + s * 3, 2);
            }
            // the beacon's bowl
            Color[] rows = { RockL, RockL, BronzeD, Bronze, BronzeL, BronzeD };
            b.Turned(V(0f, top, 9.5f), new Vector2[] { new(2.4f, -0.2f), new(2f, 1f), new(3.2f, 2.2f), new(4.6f, 3.8f), new(4.8f, 4.8f), new(4.2f, 4.8f) }, Bronze, 10, 0.3f, 300, i => rows[i], inside: V(0f, 4f, 0f));
            if (solid) b.Turned(V(0f, top, 9.5f), new Vector2[] { new(4.2f, 4.8f), new(0f, 4.4f) }, Bronze, 10, 0f, 301, inside: V(0f, 0f, 0f));
            On(b, Mat.Emissive, () => b.Turned(V(0f, top, 9.5f), new Vector2[] { new(4.2f, 4.6f), new(0f, 4.2f) }, Coal, 10, 0f, 301, inside: V(0f, 0f, 0f)));
        }
    }
}
