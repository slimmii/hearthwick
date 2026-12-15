// What hopping into an animal looks like (Hopping/HopFeature.cs). The player's spirit leaves the body as a wisp, a bright
// knot of sparkles trailing streaks in the colours of their clothes, that flies over to the animal in an arc (the camera
// flies with it) and bursts into a puff of sparkles there; coming back, it flies the other way. The body left behind
// stands in a trance with motes of light drifting up round it, in every game (a remote player's too: Net/RemotePlayer.cs
// asks for it). What an animal calls out (E) rises from its head as a word ("Moo!") that pops up and fades.
//
// The sparkles are one pooled MultiMesh (Ambient.Swarm, Shaders/sparkle.gdshader) simulated here, as Player/BecomeFx.cs
// does; nothing is textured.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;

namespace Hearthwick.Hopping
{
    public sealed class HopFx
    {
        const int MaxSparks = 520;
        static readonly Color Gold = Palette.Hex("#ffe08a"), Cream = Palette.Hex("#fff8ea"), Lilac = Palette.Hex("#d8c8ff"), Mint = Palette.Hex("#c8f4e0");

        enum Kind : byte { Free, Mote, Orbit }

        struct Spark
        {
            public Kind K;
            public Node3D A;
            public Vector3 Pos, Vel, Last, Off;
            public float Age, Life, Size, Phase, Radius;
            public Color C;
            public bool Fresh;
        }

        /// <summary>A spirit flying from one body to another: where it starts and ends (a node and the height over it), how
        /// long it takes, its colours.</summary>
        sealed class Wisp
        {
            public Node3D From, To;
            public float FromUp, ToUp, T, Length;
            public Color Main, Accent;
            public Action Arrived;
            public Vector3 Pos;
        }

        readonly Spark[] sparks = new Spark[MaxSparks];
        int nSparks;
        bool drawn;
        readonly Swarm swarm;
        readonly Random rnd = new(2112);
        readonly List<Wisp> wisps = new();
        /// <summary>Bodies standing in a trance this frame (asked again every frame: Aura).</summary>
        readonly Dictionary<Node3D, float> auras = new();
        readonly Node3D parent;
        readonly List<(Label3D L, float T, float Life, Vector3 From, float Tilt)> words = new();

        public HopFx(Node3D parent)
        {
            this.parent = parent;
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/sparkle.gdshader"), RenderPriority = 2 };
            swarm = new Swarm("HopSparks", SparkMesh(), mat, MaxSparks);
            parent.AddChild(swarm.Node);
            for (int i = 0; i < MaxSparks; i++) swarm.Hide(i);
            swarm.Commit();
        }

        static ArrayMesh SparkMesh()
        {
            var b = new MeshBuilder();
            var tip = new Vector3(0, 0, 1f);
            var tail = new Vector3(0, 0, -1f);
            Vector3[] ring = { new(0.4f, 0, 0), new(0, 0.4f, 0), new(-0.4f, 0, 0), new(0, -0.4f, 0) };
            for (int i = 0; i < 4; i++)
            {
                var a = ring[i];
                var c = ring[(i + 1) % 4];
                b.Triangle(tip, a, c, Colors.White);
                b.Triangle(tail, c, a, Colors.White);
            }
            return b.ToMesh();
        }

        float Rnd() => (float)rnd.NextDouble();
        float Range(float a, float b) => a + (b - a) * Rnd();
        static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        /// <summary>The spirit's way from a to b at u (0..1): an arc over both, higher the farther apart.</summary>
        public static Vector3 Arc(Vector3 a, Vector3 b, float u)
        {
            var d = b - a;
            float len = d.Length();
            var mid = a + d * 0.5f + Vector3.Up * (0.8f + 0.25f * Mathf.Min(len, 30f));
            float e = Smooth(u);
            return a.Lerp(mid, e).Lerp(mid.Lerp(b, e), e);
        }

        /// <summary>A spirit flies from one body to another (seconds); arrived runs when it gets there.</summary>
        public void Fly(Node3D from, float fromUp, Node3D to, float toUp, float seconds, Color main, Color accent, Action arrived = null)
        {
            if (from == null || to == null) { arrived?.Invoke(); return; }
            wisps.Add(new Wisp { From = from, To = to, FromUp = fromUp, ToUp = toUp, Length = seconds, Main = main, Accent = accent, Arrived = arrived, Pos = from.GlobalPosition + Vector3.Up * fromUp });
            Puff(from.GlobalPosition + Vector3.Up * fromUp, main, accent, 0.6f);
        }

        /// <summary>A body standing in a trance this frame (call every frame it does).</summary>
        public void Aura(Node3D body, float height) { if (body != null) auras[body] = height; }

        /// <summary>A burst of sparkles at a point: the spirit arriving or leaving.</summary>
        public void Puff(Vector3 at, Color main, Color accent, float strength = 1f)
        {
            int n = (int)(46 * strength);
            for (int i = 0; i < n; i++)
            {
                var dir = new Vector3(Range(-1f, 1f), Range(-0.3f, 1f), Range(-1f, 1f)).Normalized();
                Add(new Spark
                {
                    K = Kind.Free, Pos = at, Last = at, Vel = dir * Range(1.8f, 4.2f) * strength + Vector3.Up * Range(0.2f, 1.2f),
                    Life = Range(0.35f, 0.7f), Size = Range(0.05f, 0.09f), C = Pick(main, accent),
                });
            }
        }

        /// <summary>A word an animal calls out, rising from over its head (size: smaller for a small animal, seen from close by).</summary>
        public void Word(Vector3 at, string text, Color tint, float size = 1f)
        {
            var l = new Label3D
            {
                Text = text, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.005f * size, FontSize = 58, OutlineSize = 16,
                Modulate = tint, OutlineModulate = Palette.Hex("#fff8ea"), NoDepthTest = true, RenderPriority = 6, Name = "HopWord",
            };
            parent.AddChild(l);
            l.GlobalPosition = at;
            words.Add((l, 0f, 1.5f, at, Range(-0.15f, 0.15f)));
        }

        Color Pick(Color main, Color accent)
        {
            float x = Rnd();
            return x < 0.35f ? main : x < 0.55f ? accent : x < 0.8f ? Gold : Cream;
        }

        void Add(in Spark s)
        {
            if (nSparks >= MaxSparks) return;
            sparks[nSparks] = s;
            sparks[nSparks].Fresh = true;
            nSparks++;
        }

        int Count(float x)
        {
            int n = (int)x;
            if (Rnd() < x - n) n++;
            return n;
        }

        public void Tick(float dt)
        {
            dt = Math.Min(dt, 0.05f);
            // ---- the wisps: a knot of light along the arc, shedding streaks
            for (int i = wisps.Count - 1; i >= 0; i--)
            {
                var w = wisps[i];
                bool gone = !GodotObject.IsInstanceValid(w.From) || !GodotObject.IsInstanceValid(w.To);
                w.T += dt;
                float u = Mathf.Clamp(w.T / w.Length, 0f, 1f);
                if (!gone)
                {
                    var a = w.From.GlobalPosition + Vector3.Up * w.FromUp;
                    var b = w.To.GlobalPosition + Vector3.Up * w.ToUp;
                    w.Pos = Arc(a, b, u);
                }
                if (gone || w.T >= w.Length)
                {
                    wisps.RemoveAt(i);
                    if (!gone) Puff(w.Pos, w.Main, w.Accent, 1f);
                    w.Arrived?.Invoke();
                    continue;
                }
                // the trail: streaks left hanging behind it, drifting and fading
                int n = Count(150f * dt);
                for (int k = 0; k < n; k++)
                    Add(new Spark
                    {
                        K = Kind.Free, Pos = w.Pos + new Vector3(Range(-0.08f, 0.08f), Range(-0.08f, 0.08f), Range(-0.08f, 0.08f)),
                        Vel = new Vector3(Range(-0.6f, 0.6f), Range(-0.2f, 0.7f), Range(-0.6f, 0.6f)), Life = Range(0.25f, 0.55f),
                        Size = Range(0.045f, 0.08f), C = Pick(w.Main, w.Accent),
                    });
                // the knot itself: sparkles whirling round its heart
                int m = Count(60f * dt);
                for (int k = 0; k < m; k++)
                    Add(new Spark { K = Kind.Orbit, Off = w.Pos, Phase = Rnd() * Mathf.Tau, Radius = Range(0.1f, 0.24f), Life = Range(0.18f, 0.3f), Size = Range(0.06f, 0.1f), C = Rnd() < 0.5f ? Cream : Gold });
            }

            // ---- the trance: motes of light drifting up round the body
            foreach (var (body, h) in auras)
            {
                if (!GodotObject.IsInstanceValid(body)) continue;
                int n = Count(14f * dt);
                for (int k = 0; k < n; k++)
                    Add(new Spark
                    {
                        K = Kind.Mote, A = body, Phase = Rnd() * Mathf.Tau, Radius = Range(0.35f, 0.6f), Off = new Vector3(0, Range(0f, h * 0.6f), 0),
                        Life = Range(1.4f, 2.2f), Size = Range(0.035f, 0.06f), C = Rnd() < 0.4f ? Lilac : Rnd() < 0.5f ? Gold : Mint,
                    });
            }
            auras.Clear();

            // ---- the sparkles
            for (int i = 0; i < nSparks;)
            {
                ref var s = ref sparks[i];
                s.Age += dt;
                bool dead = s.Age >= s.Life;
                float u = Mathf.Clamp(s.Age / s.Life, 0f, 1f);
                if (!dead && !s.Fresh) s.Last = s.Pos;
                switch (s.K)
                {
                    case Kind.Mote:
                        if (!GodotObject.IsInstanceValid(s.A)) { dead = true; break; }
                        {
                            float th = s.Phase + s.Age * 1.3f;
                            float r = s.Radius * (1f - 0.35f * u);
                            s.Pos = s.A.GlobalPosition + s.Off + new Vector3(Mathf.Cos(th) * r, 0.7f * s.Age, Mathf.Sin(th) * r);
                        }
                        break;
                    case Kind.Orbit:
                        {
                            float th = s.Phase + s.Age * 16f;
                            float r = s.Radius * (1f - 0.5f * u);
                            s.Pos = s.Off + new Vector3(Mathf.Cos(th) * r, Mathf.Sin(th * 0.7f) * r * 0.6f, Mathf.Sin(th) * r);
                        }
                        break;
                    default:
                        s.Pos += s.Vel * dt;
                        s.Vel *= Mathf.Exp(-3f * dt);
                        s.Vel += Vector3.Down * 1.2f * dt;
                        break;
                }
                if (s.Fresh) { s.Last = s.Pos; s.Fresh = false; }
                if (dead) { sparks[i] = sparks[--nSparks]; continue; }
                i++;
            }
            if (nSparks > 0 || drawn) Draw(dt);

            // ---- the words: pop up, rise, fade
            for (int i = words.Count - 1; i >= 0; i--)
            {
                var (l, t, life, from, tilt) = words[i];
                t += dt;
                if (t >= life || !GodotObject.IsInstanceValid(l)) { if (GodotObject.IsInstanceValid(l)) l.QueueFree(); words.RemoveAt(i); continue; }
                words[i] = (l, t, life, from, tilt);
                float pop = t < 0.18f ? Mathf.Lerp(0.3f, 1.25f, t / 0.18f) : Mathf.Lerp(1.25f, 1f, Mathf.Min(1f, (t - 0.18f) / 0.15f));
                l.Scale = Vector3.One * pop;
                l.GlobalPosition = from + Vector3.Up * (0.55f * Smooth(t / life) + 0.1f * t);
                l.RotationDegrees = new Vector3(0, 0, Mathf.RadToDeg(tilt));
                var c = l.Modulate; c.A = 1f - Smooth((t - life * 0.6f) / (life * 0.4f)); l.Modulate = c;
                var o = l.OutlineModulate; o.A = c.A; l.OutlineModulate = o;
            }
        }

        void Draw(float dt)
        {
            for (int i = 0; i < nSparks; i++)
            {
                ref var s = ref sparks[i];
                float u = Mathf.Clamp(s.Age / s.Life, 0f, 1f);
                var v = (s.Pos - s.Last) / Math.Max(dt, 1e-3f);
                float speed = v.Length();
                var look = speed > 0.05f ? Basis.LookingAt(v / speed, Mathf.Abs(v.Y / speed) > 0.97f ? Vector3.Right : Vector3.Up) : Basis.Identity;
                float stretch = Mathf.Clamp(1f + speed * 0.14f, 1f, 3f);
                float size = s.Size * (s.K == Kind.Free ? 1f - 0.6f * u : 0.6f + 0.6f * Mathf.Sin(Mathf.Pi * u));
                var b = look * Basis.FromScale(new Vector3(size, size, size * stretch));
                float alpha = s.K == Kind.Free ? 1f - u * u : Mathf.Min(1f, Mathf.Sin(Mathf.Pi * u) * 1.8f);
                var c = s.C; c.A = alpha;
                swarm.Set(i, new Transform3D(b, s.Pos), c, default);
            }
            for (int i = nSparks; i < MaxSparks; i++) swarm.Hide(i);
            swarm.Commit();
            drawn = nSparks > 0;
        }

        /// <summary>Everything gone at once (a new game).</summary>
        public void Clear()
        {
            wisps.Clear();
            nSparks = 0;
            foreach (var w in words) if (GodotObject.IsInstanceValid(w.L)) w.L.QueueFree();
            words.Clear();
        }
    }
}
