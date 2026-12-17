// Hearts that rise from an animal that was petted, tamed or given a treat (the dogs, the dolphins): plump little hearts
// that pop up over it, rise with a little sway and shrink away, always facing the camera. Whoever shows them adds one of
// these as a child and steps it every frame.
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Ambient
{
    public sealed partial class Hearts : Node3D
    {
        sealed class Heart
        {
            public MeshInstance3D Node;
            public Node3D On;
            public float T, Side, Height;
        }

        readonly List<Heart> hearts = new();
        static readonly System.Collections.Generic.Dictionary<Color, Mesh> heartMeshes = new();
        public static readonly Color Pink = Palette.Hex("#f25f84");

        /// <summary>n hearts rise from on, starting height metres over its origin: three for a pat, a burst (more) for a
        /// treat.</summary>
        public void Rise(Node3D on, float height, int n = 3)
        {
            if (on == null) return;
            float gap = n > 3 ? 0.13f : 0.17f, every = n > 3 ? 0.11f : 0.24f;
            for (int i = 0; i < n; i++)
            {
                var node = new MeshInstance3D { Mesh = HeartMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
                AddChild(node);
                // (a burst comes out of the middle first, then the sides, by turns)
                int o = n > 3 ? (i % 2 == 0 ? i / 2 : -(i + 1) / 2) : i - 1;
                hearts.Add(new Heart { Node = node, On = on, T = -i * every, Side = o * gap, Height = height });
            }
        }

        public void Step(float dt)
        {
            if (hearts.Count == 0) return;
            var cam = GetViewport()?.GetCamera3D();
            var basis = cam != null ? cam.GlobalBasis.Orthonormalized() : Basis.Identity;
            for (int i = hearts.Count - 1; i >= 0; i--)
            {
                var h = hearts[i];
                h.T += dt;
                float k = h.T / 1.4f;
                if (k >= 1f || !IsInstanceValid(h.On)) { h.Node.QueueFree(); hearts.RemoveAt(i); continue; }
                if (h.T < 0f) continue;
                // it pops up, rises with a little sway and shrinks away (always facing the camera)
                float size = Mathf.Sin(Mathf.Min(k * 5f, 1f) * Mathf.Pi * 0.5f) * (1f - Mathf.SmoothStep(0.65f, 1f, k));
                var at = h.On.GlobalPosition + Vector3.Up * (h.Height + k * 0.75f) + basis.X * (h.Side + Mathf.Sin(h.T * 5f + h.Side * 9f) * 0.04f);
                h.Node.GlobalTransform = new Transform3D(basis.Scaled(Vector3.One * Mathf.Max(size, 0.01f)), at);
                h.Node.Visible = true;
            }
        }

        public void Clear()
        {
            foreach (var h in hearts) h.Node.QueueFree();
            hearts.Clear();
        }

        /// <summary>How many are rising now.</summary>
        public int Count => hearts.Count;

        /// <summary>A plump little heart, flat towards the camera (+Z), about a quarter of a metre across (pink, or the colour
        /// given: Friends/FriendsFeature.cs draws the empty ones of a friendship pale).</summary>
        public static Mesh HeartMesh(Color? colour = null)
        {
            var c = colour ?? Pink;
            if (heartMeshes.TryGetValue(c, out var made)) return made;
            var b = new MeshBuilder();
            const int n = 30;
            const float s = 0.0068f, th = 0.035f;
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n * Mathf.Tau;
                float x = 16f * Mathf.Pow(Mathf.Sin(t), 3);
                float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                pts[i] = new Vector2(x, y + 2.5f) * s;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var face = new Vector3(0, 0, side);
                int mid = b.Vert(new Vector3(0, 0, side * th), face, c, default);   // (puffed: the middle stands out)
                int first = -1, prev = -1;
                for (int i = 0; i < n; i++)
                {
                    var rim = new Vector3(pts[i].X, pts[i].Y, 0);
                    int v = b.Vert(rim + face * (th * 0.4f), (rim.Normalized() * 0.7f + face).Normalized(), c, default);
                    if (first < 0) first = v; else b.Tri(mid, prev, v);
                    prev = v;
                }
                b.Tri(mid, prev, first);
            }
            var dark = c.Darkened(0.12f);
            for (int i = 0; i < n; i++)
            {
                var p0 = pts[i]; var p1 = pts[(i + 1) % n];
                var e = p1 - p0;
                // (the outline runs clockwise seen from the front: outwards is to the left of it)
                b.Quad(new Vector3(p0.X, p0.Y, th * 0.4f), new Vector3(p1.X, p1.Y, th * 0.4f), new Vector3(p1.X, p1.Y, -th * 0.4f), new Vector3(p0.X, p0.Y, -th * 0.4f),
                    dark, new Vector3(-e.Y, e.X, 0).Normalized());
            }
            return heartMeshes[c] = b.ToMesh();
        }
    }
}
