// What stands deep in a cave (its dripstone, crystals, pools, the den, and their lights) takes some 15 MB of the graphics card's
// memory a cave and is seen from nowhere but in it and before its mouth. So it is made when somebody comes near (FillFrom), off the
// main thread, a cave at a time, the nearest first, and put away once they are well past (EmptyFrom); on foot, on horseback or in
// the air it stands long before one looks in. Who is suddenly there (a teleport) sees the bare rock for a moment; a game that is
// put into the world by a cave has it filled behind the loading screen. What one bumps into is always there, and nobody
// but the picture needs the rest: a game without a window makes none of it (--build-unseen does, to check its meshes).
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.World;

namespace Hearthwick.Caves
{
    public sealed partial class CavesFeature
    {
        /// <summary>From how near its mouth a cave is filled, and how far off it is emptied (metres, level).</summary>
        const float FillFrom = 220f, EmptyFrom = 300f;
        /// <summary>So many of its meshes are put into the world a frame (all of them for who is in it already).</summary>
        const int PutMost = 4;

        /// <summary>The inside of a cave, and how much of it is there.</summary>
        sealed class Inside
        {
            public Cave Cave;
            public Node3D Node;
            /// <summary>What is being made, or put in (Next: from which on).</summary>
            public Task<Filling> Making;
            public int Next;
            public readonly List<MeshInstance3D> Parts = new();
            public readonly List<Node> Lights = new();
            public bool Full, Spoilt;
        }

        /// <summary>What a cave is filled with, made off the main thread.</summary>
        sealed class Filling
        {
            public readonly List<(string Name, ArrayMesh Mesh, float Range)> Parts = new();
            public List<(string Name, Color C, float Energy, float Range, float Fall, Vector3 At)> Lights;
            public int Triangles;
            public long Ms;
        }

        static readonly bool noScreen = DisplayServer.GetName() == "headless";
        static readonly bool fillUnseen = Core.Args.Has("build-unseen");
        Inside filling;

        static Filling Fill(Cave c)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var m = new Made { Cave = c };
            Decor(m, true);
            var f = new Filling { Lights = m.Lights };
            foreach (var p in m.Parts)
            {
                if (!p.B.IsEmpty)
                {
                    f.Triangles += p.B.TriangleCount;
                    f.Parts.Add((p.Name, p.B.PrepareAll().ToMesh(), p.Range));
                }
                p.B.Release();
            }
            f.Ms = sw.ElapsedMilliseconds;
            return f;
        }

        /// <summary>How far off a cave is, from the camera or the player, whoever is nearer (just after loading the camera is still elsewhere).</summary>
        float Off(Inside i, Vector3 eye)
        {
            if (i.Cave == CameraCave || i.Cave == PlayerCave) return 0f;
            var (foot, p) = (i.Cave.Foot, world.Player.GlobalPosition);
            return Mathf.Min(new Vector2(eye.X - foot.X, eye.Z - foot.Z).Length(), new Vector2(p.X - foot.X, p.Z - foot.Z).Length());
        }

        void StepFill(Vector3 eye)
        {
            if (noScreen && !fillUnseen) return;
            Inside next = null;
            float nearest = FillFrom;
            foreach (var i in insides)
            {
                float off = Off(i, eye);
                if (i.Making == null && off > EmptyFrom) { if (i.Full) Empty(i); }
                else if (!i.Full && !i.Spoilt && i.Making == null && off < nearest) { nearest = off; next = i; }
            }
            if (filling != null) PutIn(filling, filling.Cave == CameraCave ? int.MaxValue : PutMost);
            else if (next != null) Start(next);
        }

        void Start(Inside i)
        {
            filling = i;
            i.Next = 0;
            var c = i.Cave;
            // (without a screen Godot's stand-in for the card takes meshes from the main thread only)
            if (noScreen) i.Making = Task.FromResult(Fill(c));
            else i.Making = Task.Run(() => Fill(c));
        }

        /// <summary>Puts so many of its parts into the world, if they are made.</summary>
        void PutIn(Inside i, int most)
        {
            if (!i.Making.IsCompleted) return;
            if (i.Making.IsFaulted)
            {
                GD.PushError($"the inside of {i.Cave.Name} was not made: {i.Making.Exception?.InnerException}");
                i.Spoilt = true;
                i.Making = null; filling = null;
                return;
            }
            var f = i.Making.Result;
            for (; most > 0 && i.Next < f.Parts.Count; most--, i.Next++)
            {
                var p = f.Parts[i.Next];
                var mi = new MeshInstance3D { Name = p.Name, Mesh = p.Mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = p.Range };
                i.Node.AddChild(mi);
                GraphicsFeature.BringIn(mi);
                i.Parts.Add(mi);
            }
            if (i.Next < f.Parts.Count) return;
            foreach (var l in f.Lights)
            {
                var o = new OmniLight3D
                {
                    Name = l.Name, LightColor = l.C, LightEnergy = l.Energy, OmniRange = l.Range, OmniAttenuation = l.Fall, ShadowEnabled = false,
                    DistanceFadeEnabled = true, DistanceFadeBegin = 45f, DistanceFadeLength = 15f, Position = l.At,
                };
                i.Node.AddChild(o);
                i.Lights.Add(o);
            }
            i.Full = true;
            i.Making = null; filling = null;
            GD.Print($"[caves] filled {i.Cave.Name}: {f.Triangles} triangles, {f.Parts.Count} meshes, {f.Lights.Count} lights, in {f.Ms} ms off the main thread");
        }

        static void Empty(Inside i)
        {
            foreach (var mi in i.Parts)
            {
                // (at once: left to the collector it stays on the card till that comes round)
                var mesh = mi.Mesh;
                mi.Mesh = null;
                mesh.Dispose();
                mi.QueueFree();
            }
            foreach (var l in i.Lights) l.QueueFree();
            i.Parts.Clear(); i.Lights.Clear();
            i.Full = false;
        }

        // ---- a game is put into the world: if that is in or before a cave, its inside is there when the loading screen goes

        public void NewGame() => FillHere();
        public void Load(JsonNode data) => FillHere();

        void FillHere()
        {
            if (Layout == null || noScreen) return;
            world.AfterLoad(() =>
            {
                var p = world.Player.GlobalPosition;
                var at = Layout.At(p.X, p.Y + 0.6f, p.Z, 0.6f);
                var here = insides.Find(i => at != null ? i.Cave == at : Off(i, p) < 60f);
                if (here == null || here.Full || here.Spoilt || filling != null && filling != here) return;
                if (filling == null) Start(here);
                if (Task.WaitAny(new Task[] { here.Making }, 4000) == 0) PutIn(here, int.MaxValue);
            });
        }
    }
}
