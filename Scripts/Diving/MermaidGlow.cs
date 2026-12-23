// A mermaid glows, and the sea answers her. Every mermaid in sight (the player and the others alike: all of it follows
// from their rigs, so nothing is sent or saved) has
//   - a soft light in her tail's colours, stronger the darker it is round her (the deep, the night), a glow round her that
//     carries further than the light does, and a tail that shines of itself (Mat.Fishy's sea_glow)
//   - a trail of plankton that sparkles where she swam
//   - a wake: hw_wake, a map of the floor (a metre a texel, going round every Span metres, so it follows nobody) of where
//     mermaids were just now. What grows there lights up and fades behind her (Shaders/sealife.gdshader), and so do the
//     jellyfish (Stir, SeaLife/SeaCreaturesFeature.cs).
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Diving
{
    [GameFeature("mermaid_glow", 338)]
    public sealed partial class MermaidGlowFeature : Node3D, IGameFeature, Mcp.IMcpState
    {
        /// <summary>So many mermaids at once have a light of their own (the nearest), and so far off.</summary>
        const int MaxLights = 6;
        const float LightSight = 90f, TrailSight = 55f;
        /// <summary>The wake's map: its width (metres and texels), how near a mermaid must come to light something up
        /// (wholly, at all), and how long it takes to fade.</summary>
        const int Span = 128;
        const float WakeFull = 2f, WakeReach = 7f, WakeRise = 3.5f, WakeFade = 7f;
        const int MaxSpecks = 900;

        sealed class Glower
        {
            public CharacterRig Rig;
            public Vector3 At, Fluke;
            public float On, Dark, Due;
            public Color Light, Pale;
            public bool Seen, Under, Fresh = true;
        }

        struct Speck { public Vector3 At, Vel; public float Age, Life, Size, Phase, Bright; public Color C; }

        GameWorld world;
        readonly List<Glower> all = new();
        readonly OmniLight3D[] lights = new OmniLight3D[MaxLights];
        Swarm halos, specks;
        readonly Speck[] live = new Speck[MaxSpecks];
        int nLive;
        bool drawn;
        readonly Random rnd = new(2024);
        readonly float[] wake = new float[Span * Span];
        readonly byte[] bytes = new byte[Span * Span];
        Image wakeImage;
        ImageTexture wakeMap;
        float wakeMost;
        Vector3 wakeEye;

        static readonly Color Teal = Palette.Hex("#8ff5e6"), Blue = Palette.Hex("#8fc8ff"), White = Palette.Hex("#f4fffb");

        public void Init(GameWorld w)
        {
            world = w;
            for (int i = 0; i < MaxLights; i++)
                AddChild(lights[i] = new OmniLight3D { Name = "Glow" + i, Visible = false, ShadowEnabled = false, OmniAttenuation = 1.1f, TopLevel = true });
            halos = new Swarm("MermaidHalos", new QuadMesh { Size = Vector2.One * 2f }, Shine(0.9f, 0.02f, 0f), MaxLights);
            specks = new Swarm("Plankton", new QuadMesh { Size = Vector2.One * 2f }, Shine(0f, 0.035f, 1f), MaxSpecks);
            AddChild(halos.Node); AddChild(specks.Node);
            halos.Node.Visible = specks.Node.Visible = false;
            wakeImage = Image.CreateEmpty(Span, Span, false, Image.Format.R8);
            wakeMap = ImageTexture.CreateFromImage(wakeImage);
            RenderingServer.GlobalShaderParameterSet(Names.Of("hw_wake"), wakeMap);
        }

        static ShaderMaterial Shine(float back, float fade, float core)
        {
            // (over the water's surface seen from below, as the jellyfish)
            var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/plankton.gdshader"), RenderPriority = 3 };
            m.SetShaderParameter(Names.Of("back"), back); m.SetShaderParameter(Names.Of("fade"), fade); m.SetShaderParameter(Names.Of("core"), core);
            return m;
        }

        /// <summary>How close the nearest mermaid is to a point in the water: 1 right there .. 0 at reach metres.</summary>
        public float Stir(Vector3 p, float reach)
        {
            float best = 0f;
            foreach (var g in all)
                if (g.Under && g.On > 0f) best = Mathf.Max(best, g.On * (1f - g.At.DistanceTo(p) / reach));
            return Mathf.SmoothStep(0f, 0.6f, best);
        }

        public void Tick(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.1f);
            var cam = world.Cam?.Camera;
            if (cam == null) return;
            var eye = cam.GlobalPosition;
            Gather(dt, eye);
            Shine(eye);
            Trail(dt, eye);
            Wake(dt, eye);
        }

        // ---------------------------------------------------------------- who glows (the plankton of a trail the brighter, the less moon there is)

        void Gather(float dt, Vector3 eye)
        {
            foreach (var g in all) g.Seen = false;
            See(world.Player?.Rig, dt);
            foreach (var o in SharedWorld.Others) if (o.Present) See(o.Rig, dt);
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var g = all[i];
                if (!g.Seen) g.On = IsInstanceValid(g.Rig) ? Mathf.MoveToward(g.On, 0f, dt * 2f) : 0f;
                if (g.On <= 0f && !g.Seen) all.RemoveAt(i);
            }
            if (all.Count > 1) all.Sort((a, b) => a.At.DistanceSquaredTo(eye).CompareTo(b.At.DistanceSquaredTo(eye)));
        }

        void See(CharacterRig rig, float dt)
        {
            if (rig == null || !IsInstanceValid(rig) || !rig.Mermaid || !rig.IsVisibleInTree()) return;
            Glower g = null;
            foreach (var x in all) if (x.Rig == rig) { g = x; break; }
            if (g == null) all.Add(g = new Glower { Rig = rig });
            g.Seen = true;
            g.On = Mathf.MoveToward(g.On, 1f, dt * 1.2f);
            var mouth = rig.MouthPosition;
            var fluke = rig.FootPosition(0);
            g.At = mouth.Lerp(fluke, 0.4f);
            if (g.Fresh || g.Fluke.DistanceSquaredTo(fluke) > 16f) g.Fluke = fluke;   // (a teleport leaves no trail)
            g.Fresh = false;
            float water = world.Terrain.WaterAt(g.At.X, g.At.Z), depth = float.IsNaN(water) ? -1f : water - g.At.Y;
            g.Under = depth > 0.1f;
            g.Dark = Mathf.Max(world.Time.Night, Mathf.SmoothStep(4f, 42f, depth));
            var look = rig.Appearance;
            g.Light = look.TailC.Lerp(look.Tail2C, 0.3f).Lerp(Teal, 0.25f).Lightened(0.3f);
            g.Pale = look.FinC.Lerp(White, 0.45f);
        }

        // ---------------------------------------------------------------- her light

        void Shine(Vector3 eye)
        {
            int n = 0;
            for (; n < all.Count && n < MaxLights; n++)
            {
                var g = all[n];
                float d = g.At.DistanceTo(eye);
                if (d > LightSight) break;
                float beat = 0.94f + 0.06f * Mathf.Sin(Time.GetTicksMsec() / 1000f * 1.3f + n), far = 1f - Mathf.SmoothStep(LightSight * 0.7f, LightSight, d);
                var l = lights[n];
                l.Visible = true;
                // (over her, so it falls on her too)
                l.GlobalPosition = g.At + Vector3.Up * 1.7f;
                l.LightColor = g.Light;
                l.LightEnergy = Mathf.Lerp(0.15f, 1.7f, g.Dark) * g.On * beat * far;
                l.OmniRange = Mathf.Lerp(7f, 13f, g.Dark);
                // the glow: faint close by, what one sees of a friend from afar
                float a = g.Under && world.Time.Submerged > 0f ? Mathf.Lerp(0.1f, 0.55f, Mathf.SmoothStep(7f, 32f, d)) * Mathf.Lerp(0.15f, 1f, g.Dark) * g.On * beat * far : 0f;
                halos.Set(n, new Transform3D(Basis.FromScale(Vector3.One * Mathf.Lerp(1.9f, 2.8f, Mathf.SmoothStep(7f, 40f, d))), g.At), new Color(g.Light.R, g.Light.G, g.Light.B, a), default);
            }
            halos.Node.Visible = n > 0;
            for (int i = n; i < MaxLights; i++) { lights[i].Visible = false; halos.Hide(i); }
            if (n > 0) halos.Commit();
        }

        // ---------------------------------------------------------------- the plankton

        float Rnd() => (float)rnd.NextDouble();
        Vector3 Any(float r) => new((Rnd() - 0.5f) * 2f * r, (Rnd() - 0.5f) * 2f * r, (Rnd() - 0.5f) * 2f * r);

        void Trail(float dt, Vector3 eye)
        {
            foreach (var g in all)
            {
                if (!g.Seen) continue;
                var was = g.Fluke;
                var now = g.Rig.FootPosition(0);
                g.Fluke = now;
                if (!g.Under || g.At.DistanceSquaredTo(eye) > TrailSight * TrailSight) { g.Due = 0f; continue; }
                // so many for every metre she swims, and a few round her when she hangs still
                float went = was.DistanceTo(now), speed = went / Mathf.Max(dt, 0.001f);
                g.Due = Mathf.Min(g.Due + went * 15f + dt * 7f, 40f);
                for (; g.Due >= 1f; g.Due -= 1f)
                {
                    bool behind = Rnd() < speed / (speed + 0.8f);
                    var at = behind ? was.Lerp(now, Rnd()) + Any(0.2f) : g.At + Any(0.9f);
                    float pick = Rnd();
                    var c = pick < 0.4f ? g.Pale : pick < 0.75f ? Teal : pick < 0.92f ? Blue : White;
                    Add(new Speck
                    {
                        At = at, Vel = Any(0.16f) + (behind ? (now - was) / Mathf.Max(dt, 0.001f) * 0.05f : default), Life = Mathf.Lerp(1.8f, 5f, Rnd()),
                        Size = Mathf.Lerp(0.022f, 0.06f, Rnd() * Rnd()), Phase = Rnd(), Bright = Mathf.Lerp(0.3f, 1.5f, g.Dark) * Mathf.Lerp(1.4f, 0.85f, world.Time.MoonLit), C = c,
                    });
                }
            }
            if (nLive == 0 && !drawn) return;
            float t = Time.GetTicksMsec() / 1000f;
            for (int i = 0; i < nLive; i++)
            {
                ref var s = ref live[i];
                s.Age += dt;
                if (s.Age >= s.Life) { live[i--] = live[--nLive]; continue; }
                s.Vel *= Mathf.Exp(-dt * 0.9f);
                float ph = s.Phase * Mathf.Tau;
                s.At += (s.Vel + new Vector3(Mathf.Sin(t * 0.9f + ph), 0.5f + 0.6f * Mathf.Sin(t * 0.7f + ph * 3f), Mathf.Cos(t * 0.8f + ph * 2f)) * 0.06f) * dt;
                float k = s.Age / s.Life, a = Mathf.Min(s.Age * 5f, 1f) * (1f - k * k);
                specks.Set(i, new Transform3D(Basis.FromScale(Vector3.One * s.Size), s.At), new Color(s.C.R, s.C.G, s.C.B, a * s.Bright), new Color(s.Phase, 0.8f, 0f, 0f));
            }
            for (int i = nLive; i < MaxSpecks; i++) specks.Hide(i);
            specks.Node.Visible = drawn = nLive > 0;
            specks.Commit();
        }

        void Add(Speck s)
        {
            if (nLive < MaxSpecks) live[nLive++] = s;
            else live[rnd.Next(MaxSpecks)] = s;
        }

        // ---------------------------------------------------------------- the wake

        void Wake(float dt, Vector3 eye)
        {
            // (somewhere else altogether: the map goes round, and would light up the wrong floor)
            if (eye.DistanceSquaredTo(wakeEye) > 40f * 40f && wakeMost > 0f) { Array.Clear(wake); wakeMost = 0.001f; }
            wakeEye = eye;
            bool any = false;
            foreach (var g in all) any |= g.Under && g.Seen;
            if (!any && wakeMost <= 0f) return;
            float fade = dt / WakeFade, most = 0f;
            for (int i = 0; i < wake.Length; i++)
                if (wake[i] > 0f) { wake[i] = Mathf.Max(wake[i] - fade, 0f); most = Mathf.Max(most, wake[i]); }
            var hf = world.HF;
            int reach = (int)MathF.Ceiling(WakeReach);
            foreach (var g in all)
            {
                if (!g.Under || !g.Seen || new Vector2(g.At.X - eye.X, g.At.Z - eye.Z).Length() > Span * 0.5f - WakeReach - 2f) continue;
                int cx = Mathf.FloorToInt(g.At.X), cz = Mathf.FloorToInt(g.At.Z);
                for (int dz = -reach; dz <= reach; dz++)
                    for (int dx = -reach; dx <= reach; dx++)
                    {
                        float x = cx + dx + 0.5f, z = cz + dz + 0.5f, ox = x - g.At.X, oz = z - g.At.Z, flat = ox * ox + oz * oz;
                        if (flat > WakeReach * WakeReach || !WorldLayout.Inside(x, z, 2f)) continue;
                        // (how far over what grows there, a metre or so high, she swims)
                        float up = Mathf.Max(0f, g.At.Y - hf.Height(x, z) - 1f), d = MathF.Sqrt(flat + up * up);
                        float want = 1f - Mathf.SmoothStep(WakeFull, WakeReach, d);
                        ref float v = ref wake[Mathf.PosMod(cz + dz, Span) * Span + Mathf.PosMod(cx + dx, Span)];
                        if (want > v) v = Mathf.MoveToward(v, want, dt * WakeRise);
                        most = Mathf.Max(most, v);
                    }
            }
            wakeMost = most;
            for (int i = 0; i < wake.Length; i++) bytes[i] = (byte)(Mathf.SmoothStep(0f, 1f, wake[i]) * 255f);
            wakeImage.SetData(Span, Span, false, Image.Format.R8, bytes);
            wakeMap.Update(wakeImage);
        }

        public string StateKey => "mermaid_glow";
        public JsonNode McpState() => all.Count == 0 ? null : new JsonObject
        {
            ["mermaids"] = all.Count, ["dark"] = Math.Round(all[0].Dark, 2), ["plankton"] = nLive, ["wake"] = Math.Round(wakeMost, 2), ["eyes"] = Math.Round(world.Time.SeaEyes, 2),
        };
    }
}
