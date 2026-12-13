// The whoosh of becoming someone (Player/BecomeFeature.cs). A swap: both figures whirl round, faster and faster and the
// opposite way to each other, and stretch up tall while a tornado of sparkles rises round each; two streams of streaks,
// each in its owner's colours, swirl across from one to the other in an arc; at the peak the looks change hands inside a
// puff of cloud and a ring of streaks flung out over the ground; then the whirl runs down to where it started and they
// settle with a squash and a bounce. A poof (someone else became someone, seen from here) is the same on one figure,
// shorter, its look already changed.
//
// The whirl and the stretch are the rig's own (CharacterRig.Whirl / Stretch), so they work whoever moves the figure.
// The sparkles and puffs are two pooled MultiMeshes (Ambient.Swarm) simulated here; nothing is textured.
using System;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Characters;

namespace Hearthwick.Player
{
    public sealed class BecomeFx
    {
        /// <summary>A swap: when the looks change hands, and when it is all over (seconds).</summary>
        public const float SwapAt = 0.62f, Length = 1.5f;
        const float PoofPeak = 0.18f, PoofLength = 0.95f;
        const int MaxSparks = 640, MaxPuffs = 96;

        enum Kind : byte { Orbit, Stream, Free }

        struct Spark
        {
            public Kind K;
            public Node3D A, B;
            public Vector3 Pos, Vel, Last;
            public float Age, Life, Size, Phase, Radius, Spin;
            public Color C;
            public bool Fresh;
        }

        struct Puff { public Vector3 From, Drift; public float Age, Life, Size, Spin; public Color C; }

        /// <summary>A figure being whirled: its rig, how far along, how many turns, which way, where it peaks.</summary>
        sealed class Whirl
        {
            public CharacterRig Rig;
            public Node3D Body;
            public float T, Turns, Dir, Peak, Length;
            public Color Main, Accent;
        }

        readonly Spark[] sparks = new Spark[MaxSparks];
        readonly Puff[] puffs = new Puff[MaxPuffs];
        readonly System.Collections.Generic.List<Whirl> whirls = new();
        readonly System.Collections.Generic.List<(Whirl From, Whirl To, float T)> streams = new();
        int nSparks, nPuffs;
        bool drawn;
        readonly Swarm sparkSwarm, puffSwarm;
        readonly Random rnd = new(4711);
        static readonly Color Gold = Palette.Hex("#ffe08a"), Cream = Palette.Hex("#fff8ea"), Cloud = Palette.Hex("#fbf4ff");

        public BecomeFx(Node3D parent)
        {
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/sparkle.gdshader"), RenderPriority = 2 };
            sparkSwarm = new Swarm("BecomeSparks", SparkMesh(), mat, MaxSparks);
            puffSwarm = new Swarm("BecomePuffs", PuffMesh(), Mat.Toon, MaxPuffs);
            parent.AddChild(sparkSwarm.Node);
            parent.AddChild(puffSwarm.Node);
            for (int i = 0; i < MaxSparks; i++) sparkSwarm.Hide(i);
            for (int i = 0; i < MaxPuffs; i++) puffSwarm.Hide(i);
            sparkSwarm.Commit();
            puffSwarm.Commit();
        }

        /// <summary>A long double-pointed diamond along z (stretched further by the speed: a streak).</summary>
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

        /// <summary>A chunky faceted cloud lump.</summary>
        static ArrayMesh PuffMesh()
        {
            var b = new MeshBuilder();
            b.Sphere(Vector3.Zero, 1f, Colors.White, 4, 7);
            return b.ToMesh();
        }

        public bool Busy => whirls.Count > 0 || nSparks > 0 || nPuffs > 0;

        float Rnd() => (float)rnd.NextDouble();
        float Range(float a, float b) => a + (b - a) * Rnd();

        /// <summary>Starts a swap between two figures (a the one who becomes b). The looks are changed by the caller at
        /// SwapAt; Burst then puffs over both.</summary>
        public void Swap(Node3D a, CharacterRig ra, Node3D b, CharacterRig rb)
        {
            var wa = AddWhirl(a, ra, 4f, 1f, SwapAt, Length);
            var wb = AddWhirl(b, rb, 4f, -1f, SwapAt, Length);
            streams.Add((wa, wb, 0f));
            streams.Add((wb, wa, 0f));
        }

        /// <summary>Someone's look changed in front of us (another player became someone, a resident got a new look): a
        /// short whirl in a puff of cloud.</summary>
        public void Poof(Node3D body, CharacterRig rig)
        {
            if (rig == null || !GodotObject.IsInstanceValid(rig)) return;
            foreach (var w in whirls) if (w.Rig == rig) return;
            AddWhirl(body, rig, 2f, 1f, PoofPeak, PoofLength);
            Burst(body, rig.Appearance, 0.7f);
        }

        /// <summary>A turn (into a mermaid and back, Diving/MermaidFeature.cs): when the figure changes, and when it is over.</summary>
        public const float TurnAt = 0.5f, TurnLength = 1.25f;

        /// <summary>One figure whirls into another shape, in these colours; the caller changes it at TurnAt and has Burst puff
        /// over it.</summary>
        public void Turn(Node3D body, CharacterRig rig, Color main, Color accent)
        {
            var w = AddWhirl(body, rig, 3f, 1f, TurnAt, TurnLength);
            w.Main = main; w.Accent = accent;
        }

        Whirl AddWhirl(Node3D body, CharacterRig rig, float turns, float dir, float peak, float length)
        {
            whirls.RemoveAll(w => w.Rig == rig);
            var look = rig.Appearance ?? new Appearance();
            var w = new Whirl { Rig = rig, Body = body, Turns = turns, Dir = dir, Peak = peak, Length = length, Main = look.OutfitC, Accent = look.Outfit2C };
            whirls.Add(w);
            return w;
        }

        /// <summary>The swap's moment: a puff of cloud round a figure and a ring of streaks flung out over the ground, in
        /// the colours of the look it has now.</summary>
        public void Burst(Node3D body, Appearance look, float strength = 1f)
        {
            look ??= new Appearance();
            Burst(body, look.OutfitC, look.Outfit2C, strength);
        }

        public void Burst(Node3D body, Color main, Color accent, float strength = 1f)
        {
            if (body == null || !GodotObject.IsInstanceValid(body)) return;
            foreach (var w in whirls) if (w.Body == body) { w.Main = main; w.Accent = accent; }
            var at = body.GlobalPosition;
            int nPuff = (int)(22 * strength);
            for (int i = 0; i < nPuff && nPuffs < MaxPuffs; i++)
            {
                float ang = Rnd() * Mathf.Tau;
                float h = Range(0.15f, 1.6f);
                var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                puffs[nPuffs++] = new Puff
                {
                    From = at + dir * Range(0.05f, 0.25f) + Vector3.Up * h,
                    Drift = dir * Range(0.45f, 0.9f) * strength + Vector3.Up * Range(0.1f, 0.5f),
                    Age = -Range(0f, 0.06f), Life = Range(0.6f, 0.9f), Size = Range(0.17f, 0.3f) * (1.15f - 0.35f * Math.Abs(h - 0.9f)),
                    Spin = Range(-3f, 3f), C = Rnd() < 0.2f ? Cloud.Lerp(main, 0.25f) : Cloud,
                };
            }
            // a ring of streaks out over the ground, and sparkles up and away
            int nRing = (int)(28 * strength);
            for (int i = 0; i < nRing; i++)
            {
                float ang = Mathf.Tau * i / nRing + Range(-0.05f, 0.05f);
                var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                AddFree(at + dir * 0.3f + Vector3.Up * 0.12f, dir * Range(5.5f, 7f) * strength + Vector3.Up * Range(0f, 0.4f), Range(0.35f, 0.5f),
                    Range(0.08f, 0.11f), i % 3 == 0 ? Gold : main);
            }
            int nUp = (int)(28 * strength);
            for (int i = 0; i < nUp; i++)
            {
                float ang = Rnd() * Mathf.Tau;
                var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                AddFree(at + Vector3.Up * Range(0.4f, 1.5f), dir * Range(1.5f, 4f) + Vector3.Up * Range(1.5f, 4.5f), Range(0.5f, 0.9f),
                    Range(0.06f, 0.1f), Pick(main, accent));
            }
        }

        Color Pick(Color main, Color accent)
        {
            float x = Rnd();
            return x < 0.4f ? main : x < 0.6f ? accent : x < 0.85f ? Gold : Cream;
        }

        void Add(in Spark s)
        {
            if (nSparks >= MaxSparks) return;
            sparks[nSparks] = s;
            sparks[nSparks].Fresh = true;
            nSparks++;
        }

        void AddFree(Vector3 at, Vector3 v, float life, float size, Color c) =>
            Add(new Spark { K = Kind.Free, Pos = at, Last = at, Vel = v, Life = life, Size = size, C = c });

        static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }
        static float Smoother(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * x * (x * (x * 6f - 15f) + 10f); }

        static Vector3 Chest(Node3D n, CharacterRig r) => n.GlobalPosition + Vector3.Up * (0.95f * (r != null && GodotObject.IsInstanceValid(r) ? r.Scale.Y : 1f));

        public void Tick(float dt)
        {
            if (!Busy) { if (drawn) Draw(); return; }
            dt = Math.Min(dt, 0.05f);

            // ---- the whirls: the angle runs on smoothly (slow, fast, slow) to a whole number of turns; the figure
            // stretches up to the peak, then springs back through a squash
            for (int i = whirls.Count - 1; i >= 0; i--)
            {
                var w = whirls[i];
                bool gone = !GodotObject.IsInstanceValid(w.Rig) || !GodotObject.IsInstanceValid(w.Body);
                w.T += dt;
                if (gone || w.T >= w.Length)
                {
                    if (!gone) { w.Rig.Whirl = 0f; w.Rig.Stretch = 1f; }
                    whirls.RemoveAt(i);
                    continue;
                }
                float u = w.T / w.Length;
                w.Rig.Whirl = w.Dir * Mathf.Tau * w.Turns * Smoother(u);
                w.Rig.Stretch = w.T < w.Peak
                    ? 1f + 0.34f * Smooth(w.T / w.Peak) - 0.08f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(w.T / (w.Peak * 0.35f), 0f, 1f))
                    : 1f + 0.34f * Mathf.Exp(-4.5f * (w.T - w.Peak)) * Mathf.Cos(10f * (w.T - w.Peak));
                // the tornado: sparkles rise round the figure while it winds up (and a few after)
                float rate = w.T < w.Peak ? 95f : 95f * Mathf.Max(0f, 1f - (w.T - w.Peak) / 0.25f);
                int n = Count(rate * dt);
                float scale = w.Rig.Scale.Y;
                for (int k = 0; k < n; k++)
                    Add(new Spark
                    {
                        K = Kind.Orbit, A = w.Body, Phase = Rnd() * Mathf.Tau, Radius = Range(0.55f, 0.85f) * scale, Spin = w.Dir,
                        Life = Range(0.6f, 0.95f), Size = Range(0.06f, 0.095f), C = Pick(w.Main, w.Accent),
                    });
            }

            // ---- the streams: streaks swirl across from one figure to the other, in the colours of the one they leave
            for (int i = streams.Count - 1; i >= 0; i--)
            {
                var (from, to, t) = streams[i];
                t += dt;
                bool gone = !GodotObject.IsInstanceValid(from.Body) || !GodotObject.IsInstanceValid(to.Body);
                const float start = SwapAt - 0.5f, stop = SwapAt + 0.04f;
                if (gone || t > stop) { streams.RemoveAt(i); continue; }
                streams[i] = (from, to, t);
                if (t < start) continue;
                int n = Count(110f * dt);
                for (int k = 0; k < n; k++)
                    Add(new Spark
                    {
                        K = Kind.Stream, A = from.Body, B = to.Body, Phase = Rnd() * Mathf.Tau, Radius = Range(0.12f, 0.42f),
                        Spin = from.Dir, Life = Range(0.38f, 0.52f), Size = Range(0.065f, 0.1f), C = Pick(from.Main, from.Accent),
                    });
            }

            // ---- sparkles
            for (int i = 0; i < nSparks;)
            {
                ref var s = ref sparks[i];
                s.Age += dt;
                bool dead = s.Age >= s.Life;
                float u = Mathf.Clamp(s.Age / s.Life, 0f, 1f);
                if (!dead && !s.Fresh) s.Last = s.Pos;
                switch (s.K)
                {
                    case Kind.Orbit:
                        if (!GodotObject.IsInstanceValid(s.A)) { dead = true; break; }
                        {
                            float th = s.Phase + s.Spin * s.Age * (7f + 9f * u);
                            float r = s.Radius * (1f - 0.55f * u);
                            s.Pos = s.A.GlobalPosition + new Vector3(Mathf.Cos(th) * r, 0.05f + 2.2f * u, Mathf.Sin(th) * r);
                        }
                        break;
                    case Kind.Stream:
                        if (!GodotObject.IsInstanceValid(s.A) || !GodotObject.IsInstanceValid(s.B)) { dead = true; break; }
                        {
                            var a = Chest(s.A, null);
                            var b = Chest(s.B, null);
                            var d = b - a;
                            float len = Math.Max(d.Length(), 0.01f);
                            var dn = d / len;
                            float e = Smooth(u);
                            var mid = a + d * 0.5f + Vector3.Up * (0.7f + 0.3f * len);
                            var basePos = a.Lerp(mid, e).Lerp(mid.Lerp(b, e), e);
                            var side = dn.Cross(Vector3.Up);
                            side = side.LengthSquared() < 1e-4f ? Vector3.Right : side.Normalized();
                            var up = side.Cross(dn).Normalized();
                            float th = s.Phase + s.Spin * u * Mathf.Tau * 2.5f;
                            s.Pos = basePos + (side * Mathf.Cos(th) + up * Mathf.Sin(th)) * s.Radius * Mathf.Sin(Mathf.Pi * u);
                        }
                        break;
                    default:
                        s.Pos += s.Vel * dt;
                        s.Vel *= Mathf.Exp(-3.2f * dt);
                        s.Vel += Vector3.Down * 2.5f * dt;
                        break;
                }
                if (s.Fresh) { s.Last = s.Pos; s.Fresh = false; }
                if (dead) { sparks[i] = sparks[--nSparks]; continue; }
                i++;
            }

            // ---- puffs: pop out, drift, shrink away
            for (int i = 0; i < nPuffs;)
            {
                ref var p = ref puffs[i];
                p.Age += dt;
                if (p.Age >= p.Life) { puffs[i] = puffs[--nPuffs]; continue; }
                i++;
            }
            Draw(dt);
        }

        /// <summary>How many to emit this frame for a rate (the fraction by chance).</summary>
        int Count(float x)
        {
            int n = (int)x;
            if (Rnd() < x - n) n++;
            return n;
        }

        void Draw(float dt = 1f / 60f)
        {
            for (int i = 0; i < nSparks; i++)
            {
                ref var s = ref sparks[i];
                float u = Mathf.Clamp(s.Age / s.Life, 0f, 1f);
                var v = (s.Pos - s.Last) / Math.Max(dt, 1e-3f);
                float speed = v.Length();
                var look = speed > 0.05f ? Basis.LookingAt(v / speed, Mathf.Abs(v.Y / speed) > 0.97f ? Vector3.Right : Vector3.Up) : Basis.Identity;
                float stretch = Mathf.Clamp(1f + speed * 0.16f, 1f, 3.5f);
                float size = s.Size * (s.K == Kind.Free ? 1f - 0.6f * u : 0.6f + 0.6f * Mathf.Sin(Mathf.Pi * u));
                // (long along its flight: a streak)
                var b = look * Basis.FromScale(new Vector3(size, size, size * stretch));
                float alpha = s.K switch
                {
                    Kind.Free => 1f - u * u,
                    Kind.Stream => Mathf.Min(1f, Mathf.Sin(Mathf.Pi * u) * 2.2f),
                    _ => Mathf.Min(1f, Mathf.Sin(Mathf.Pi * u) * 1.8f),
                };
                var c = s.C; c.A = alpha;
                sparkSwarm.Set(i, new Transform3D(b, s.Pos), c, default);
            }
            for (int i = nSparks; i < MaxSparks; i++) sparkSwarm.Hide(i);
            for (int i = 0; i < nPuffs; i++)
            {
                ref var p = ref puffs[i];
                float age = Math.Max(p.Age, 0f);
                float u = age / p.Life;
                float grow = u < 0.22f ? Smooth(u / 0.22f) * 1.15f : 1.15f * (1f - Smooth((u - 0.22f) / 0.78f));
                var pos = p.From + p.Drift * (1f - Mathf.Exp(-3.5f * age));
                var b = new Basis(Vector3.Up, p.Spin * age).Scaled(Vector3.One * Math.Max(p.Size * grow, 0.0001f));
                puffSwarm.Set(i, new Transform3D(b, pos), p.C, default);
            }
            for (int i = nPuffs; i < MaxPuffs; i++) puffSwarm.Hide(i);
            sparkSwarm.Commit();
            puffSwarm.Commit();
            drawn = nSparks > 0 || nPuffs > 0;
        }
    }
}
