// The arrows at the range: one flies as Model/ArrowFlight.cs says from the moment it leaves the string (its whole way is worked out then: which
// target's face it comes through, or what it meets before), and stays where it struck till its archer begins anew. Every game flies the
// others' arrows itself, from what it is told they were shot with.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Archery.Model;
using Hearthwick.SeaLife;
using Hearthwick.World;
using V3 = System.Numerics.Vector3;

namespace Hearthwick.Archery
{
    /// <summary>Where an arrow ended.</summary>
    /// <param name="Lane">The target's lane, or -1: none was hit.</param>
    /// <param name="Of">Which of its targets (0 the nearest).</param>
    /// <param name="X">How far to the archers' right of its middle, and how far above it (metres).</param>
    public readonly record struct ArrowEnd(int Lane, int Of, float X, float Y, Vector3 At)
    {
        public bool Hit => Lane >= 0;
        public float Off => MathF.Sqrt(X * X + Y * Y);
    }

    public sealed partial class ArcheryArrows : Node3D
    {
        /// <summary>So many are seen at once, for so long (s).</summary>
        const int Most = 90;
        const double Stays = 150;
        const float Longest = 3f;
        const uint Meets = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp;

        sealed class One
        {
            public MeshInstance3D Node;
            public V3 From, V, Pull;
            public float T, End;
            public ArrowEnd What;
            public Vector3 Way;
            public string Owner;
            public Action<ArrowEnd> Done;
            public bool Stuck, Seen;
            public double Since;
        }

        public ArcheryFeature Feature;
        readonly List<One> all = new();
        readonly Stack<MeshInstance3D> spare = new();
        static Task<AudioStreamWav> thud, ground;
        readonly AudioStreamPlayer3D[] voices = new AudioStreamPlayer3D[4];
        int next;

        static V3 N(Vector3 v) => new(v.X, v.Y, v.Z);
        static Vector3 G(V3 v) => new(v.X, v.Y, v.Z);
        public int Count => all.Count;
        public int Flying { get { int n = 0; foreach (var a in all) if (!a.Stuck) n++; return n; } }

        public static void Warm() { _ = SeaSound.Get(ref thud, ArcherySounds.RenderThud); _ = SeaSound.Get(ref ground, ArcherySounds.RenderGround); }

        /// <summary>What an arrow shot so will come to, and when (s).</summary>
        ArrowEnd Trace(V3 from, V3 v, V3 pull, out float end)
        {
            var spot = Feature.Spot;
            var n = Feature.Back;     // (out of the faces, to the archers)
            var right = Feature.Across;
            var best = new ArrowEnd(-1, 0, 0f, 0f, default);
            end = Longest;
            for (int l = 0; l < ArcherySpot.Lanes; l++) for (int i = 0; i < ArcherySpot.Distances.Length; i++)
            {
                var face = Feature.FaceAt(l, i);
                float t = ArrowFlight.Through(from, v, pull, N(face), N(n));
                if (t < 0f || t >= end) continue;
                var at = G(ArrowFlight.At(from, v, pull, t));
                float x = (at - face).Dot(right), y = at.Y - face.Y;
                if (x * x + y * y > (Target.R + 0.03f) * (Target.R + 0.03f)) continue;
                best = new ArrowEnd(l, i, x, y, at); end = t;
            }
            // what stands or lies in its way before that
            var space = GetWorld3D().DirectSpaceState;
            float upTo = best.Hit ? end - 0.008f : end;
            for (float t = 0f; t < upTo;)
            {
                float u = MathF.Min(upTo, t + 0.05f);
                Vector3 a = G(ArrowFlight.At(from, v, pull, t)), b = G(ArrowFlight.At(from, v, pull, u));
                if (Rays.Hit(space, a, b, Meets, out var hit)) { end = t + (u - t) * hit.DistanceTo(a) / MathF.Max(1e-4f, b.DistanceTo(a)); return new ArrowEnd(-1, 0, 0f, 0f, hit); }
                t = u;
            }
            if (!best.Hit) best = new ArrowEnd(-1, 0, 0f, 0f, G(ArrowFlight.At(from, v, pull, end)));
            return best;
        }

        /// <summary>One is on its way: from its tip, so fast, in such a wind (m/s across the range). What came of it is told when it is there.</summary>
        public void Fly(string owner, int feathers, Vector3 from, Vector3 v, float wind, Action<ArrowEnd> done = null)
        {
            while (all.Count >= Most) Drop(0);
            var one = new One { Owner = owner, From = N(from), V = N(v), Pull = ArrowFlight.Pull(wind, N(Feature.Across)), Done = done };
            one.What = Trace(one.From, one.V, one.Pull, out one.End);
            one.Node = spare.Count > 0 ? spare.Pop() : new MeshInstance3D { TopLevel = true, VisibilityRangeEnd = 160f };
            if (one.Node.GetParent() == null) AddChild(one.Node);
            one.Node.Mesh = ArcherGear.ArrowMesh(feathers);
            one.Node.Visible = true;
            all.Add(one);
            Put(one, 0f);
        }

        static Basis Along(Vector3 way) => Basis.LookingAt(way, MathF.Abs(way.Y) > 0.97f ? Vector3.Right : Vector3.Up);

        static void Put(One a, float t)
        {
            var way = a.Way = G(ArrowFlight.Way(a.V, a.Pull, t)).Normalized();
            a.Node.GlobalTransform = new Transform3D(Along(way), G(ArrowFlight.At(a.From, a.V, a.Pull, t)) - way * ArcheryMeshes.ArrowLong);
        }

        void Drop(int i)
        {
            all[i].Node.Visible = false;
            spare.Push(all[i].Node);
            all.RemoveAt(i);
        }

        /// <summary>Somebody's arrows are gathered in (null: everybody's).</summary>
        public void Gather(string owner) { for (int i = all.Count - 1; i >= 0; i--) if ((owner == null || all[i].Owner == owner) && (all[i].Stuck || owner == null)) Drop(i); }

        public override void _Process(double delta)
        {
            double now = FilmFeature.Seconds;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var a = all[i];
                if (!a.Stuck)
                {
                    a.T += (float)delta;
                    if (a.T < a.End) { Put(a, a.T); continue; }
                    a.Stuck = true; a.Since = now;
                    Strike(a);
                    a.Done?.Invoke(a.What);
                    a.Done = null;
                    continue;
                }
                float since = (float)(now - a.Since);
                // (its shaft quivers for a moment)
                if (since < 0.6f) a.Node.GlobalBasis = Along(a.Way) * new Basis(Vector3.Right, 0.075f * MathF.Sin(since * 95f) * MathF.Exp(-since * 8f));
                if (now - a.Since > Stays) Drop(i);
            }
        }

        void Strike(One a)
        {
            Put(a, a.End);
            float deep = a.What.Hit ? 0.13f : 0.11f;
            a.Node.GlobalPosition += a.Way * deep;
            if (!a.What.Hit && a.End >= Longest) { a.Node.Visible = false; return; }
            var made = a.What.Hit ? SeaSound.Get(ref thud, ArcherySounds.RenderThud) : SeaSound.Get(ref ground, ArcherySounds.RenderGround);
            if (made == null) return;
            var v = voices[next] ??= Voice();
            next = (next + 1) % voices.Length;
            v.GlobalPosition = a.What.At;
            v.Stream = made; v.PitchScale = 0.94f + 0.12f * (float)Random.Shared.NextDouble();
            v.Play();
        }

        AudioStreamPlayer3D Voice()
        {
            var v = new AudioStreamPlayer3D { UnitSize = 12f, MaxDistance = 90f, VolumeDb = -2f };
            AddChild(v);
            return v;
        }
    }
}
