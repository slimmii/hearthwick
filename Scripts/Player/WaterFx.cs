// Ripples and splashes around the player in the water: rings spreading on the surface (a wake behind a swimmer, a slow
// pulse while treading water or standing in it, little rings round the legs while wading), droplets thrown up by the
// strokes and the kicks and by running through the shallows, and a big splash when the player lands in the water
// (Events.Splash). Two pooled MultiMeshes (Ambient.Swarm) simulated here; nothing is textured.
using System;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Mcp;

namespace Hearthwick.Player
{
    [GameFeature("water_fx", 330)]
    public sealed partial class WaterFx : Node3D, IGameFeature, IMcpState
    {
        const int MaxRings = 64, MaxDrops = 192;
        const float DropGravity = 13f;
        // rings float just over the water, riding its swell (World/Waves.cs), so the water never covers them
        const float RingLift = 0.07f;

        struct Ring { public Vector3 At; public float Age, Life, R0, R1, Alpha; }
        struct Drop { public Vector3 At, V; public float Age, Size, Surface; }

        // the live ones are packed at the front
        readonly Ring[] rings = new Ring[MaxRings];
        readonly Drop[] drops = new Drop[MaxDrops];
        int nRings, nDrops, splashes, lastBeat, kickSide = 1;
        float ringIn, dropIn, kickIn;
        bool drawn;
        Swarm ringSwarm, dropSwarm;
        GameWorld world;
        readonly Random rnd = new(77);

        static readonly Color Foam = new(0.95f, 0.99f, 1f), SprayC = Palette.Hex("#dcf4ff");

        public void Init(GameWorld w)
        {
            world = w;
            Name = "WaterFx";
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/ripple.gdshader"), RenderPriority = 1 };
            ringSwarm = new Swarm("Ripples", RingMesh(mat), mat, MaxRings);
            dropSwarm = new Swarm("Droplets", DropMesh(), Mat.Toon, MaxDrops);
            AddChild(ringSwarm.Node);
            AddChild(dropSwarm.Node);
            Draw();
            Events.On(Events.Splash, o => { if (o is WaterSplash s) Splash(s.At, s.Strength); });
        }

        /// <summary>A flat ring of radius 1 on the xz plane, its edges faded out (vertex alpha).</summary>
        static ArrayMesh RingMesh(Material mat)
        {
            var b = new MeshBuilder(mat);
            const int seg = 40;
            float[] r = { 0.74f, 0.9f, 1f }, a = { 0f, 1f, 0f };
            for (int i = 0; i < seg; i++)
            {
                float t0 = Mathf.Tau * i / seg, t1 = Mathf.Tau * (i + 1) / seg;
                for (int j = 0; j < 2; j++)
                {
                    Vector3 P(float t, int k) => new(Mathf.Cos(t) * r[k], 0, Mathf.Sin(t) * r[k]);
                    int v0 = b.Vert(P(t0, j), Vector3.Up, new Color(1, 1, 1, a[j]), Vector2.Zero);
                    int v1 = b.Vert(P(t1, j), Vector3.Up, new Color(1, 1, 1, a[j]), Vector2.Zero);
                    int v2 = b.Vert(P(t1, j + 1), Vector3.Up, new Color(1, 1, 1, a[j + 1]), Vector2.Zero);
                    int v3 = b.Vert(P(t0, j + 1), Vector3.Up, new Color(1, 1, 1, a[j + 1]), Vector2.Zero);
                    b.Tri(v0, v1, v2); b.Tri(v0, v2, v3);
                }
            }
            return b.ToMesh();
        }

        static ArrayMesh DropMesh()
        {
            var b = new MeshBuilder();
            b.Sphere(Vector3.Zero, 1f, Colors.White, 4, 8);
            return b.ToMesh();
        }

        float Rnd() => (float)rnd.NextDouble();

        void AddRing(Vector3 at, float r0, float r1, float life, float alpha, float delay = 0f)
        {
            if (nRings < MaxRings) rings[nRings++] = new Ring { At = at, Age = -delay, Life = life, R0 = r0, R1 = r1, Alpha = alpha };
        }

        void AddDrop(Vector3 at, Vector3 v, float size, float surface)
        {
            if (nDrops < MaxDrops) drops[nDrops++] = new Drop { At = at, V = v, Size = size, Surface = surface };
        }

        /// <summary>A few droplets flicked up from a point on the surface (power scales how high and far), carrying some of
        /// the mover's speed.</summary>
        void Spray(Vector3 at, int n, float power, Vector3 carry = default)
        {
            for (int i = 0; i < n; i++)
            {
                float ang = Rnd() * Mathf.Tau;
                var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                var v = dir * (0.3f + 0.9f * Rnd()) * power + Vector3.Up * (1.4f + 1.8f * Rnd()) * power + carry;
                AddDrop(at + Vector3.Up * 0.04f, v, 0.018f + 0.022f * Rnd(), at.Y);
            }
        }

        /// <summary>A ring spreading from a point on the water's surface (a float dipping, a fish turning away).</summary>
        public void Ripple(Vector3 at, float r0, float r1, float life, float alpha, float delay = 0f) =>
            AddRing(at + Vector3.Up * RingLift, r0, r1, life, alpha, delay);

        /// <summary>A few droplets flicked up from a point on the surface (a fish thrashing on the line).</summary>
        public void Flick(Vector3 at, int n, float power) => Spray(at, n, power);

        /// <summary>Something landing in the water: a crown of droplets and rings spreading one after another.</summary>
        public void Splash(Vector3 at, float strength)
        {
            float s = Mathf.Clamp(strength, 0.1f, 1.5f);
            splashes++;
            int n = 8 + (int)(34 * s);
            for (int i = 0; i < n; i++)
            {
                float ang = Rnd() * Mathf.Tau;
                var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                var v = dir * (0.6f + 1.6f * Rnd()) * (0.6f + s) + Vector3.Up * (2.2f + 3.2f * Rnd()) * (0.55f + 0.6f * s);
                AddDrop(at + dir * (0.15f + 0.25f * Rnd()) + Vector3.Up * 0.05f, v, 0.025f + 0.04f * Rnd() * (0.6f + s), at.Y);
            }
            var c = at + Vector3.Up * RingLift;
            AddRing(c, 0.3f, 1.4f + 1.2f * s, 1.3f + 0.5f * s, 0.75f);
            AddRing(c, 0.2f, 1.0f + 0.8f * s, 1.5f + 0.5f * s, 0.55f, 0.18f);
            if (s > 0.5f) AddRing(c, 0.2f, 0.8f + 0.6f * s, 1.6f, 0.45f, 0.4f);
        }

        public void Tick(double delta)
        {
            if (world?.Player == null) return;
            float dt = (float)Math.Min(delta, 0.05);
            var p = world.Player;
            if (p.Riding == null && !p.Climbing) Emit(p, dt);
            Simulate(dt);
            Draw();
        }

        void Emit(PlayerCharacter p, float dt)
        {
            var rig = p.Rig;
            // (a diver breaks no surface: Diving/DivingFeature.cs gives them bubbles)
            if (!p.Swimming || p.Diving) { lastBeat = rig.Beat; if (p.Diving) return; }
            var pos = p.GlobalPosition;
            float water = world.Terrain.WaterAt(pos.X, pos.Z);
            if (float.IsNaN(water)) return;
            var at = new Vector3(pos.X, water + RingLift, pos.Z);
            float speed = p.MoveSpeed;
            ringIn -= dt; dropIn -= dt; kickIn -= dt;
            Vector3 OnSurface(Vector3 v) => new(v.X, water, v.Z);
            if (p.Swimming)
            {
                if (ringIn <= 0f)
                {
                    // a wake behind, or the slow pulse of treading water
                    if (speed > 0.5f) { AddRing(at - p.FacingDir * 0.25f, 0.3f, 1.3f, 1.4f, 0.5f); ringIn = Mathf.Lerp(0.45f, 0.16f, Mathf.Clamp(speed / 3.8f, 0f, 1f)); }
                    else { AddRing(at, 0.45f, 1.5f, 2.2f, 0.4f); ringIn = 1.3f; }
                }
                // the strokes breaking the surface: the crawl's hands going in, the breaststroke's hands shooting forward
                if (rig.Beat != lastBeat)
                {
                    lastBeat = rig.Beat;
                    if (rig.SwimStyle == 2)
                    {
                        var h = OnSurface(rig.HandPosition(rig.BeatSide));
                        Spray(h, 5, 1.0f, p.Velocity * 0.3f);
                        AddRing(h + Vector3.Up * RingLift, 0.1f, 0.6f, 0.9f, 0.55f);
                    }
                    else if (rig.SwimStyle == 1)
                    {
                        foreach (int side in new[] { -1, 1 }) Spray(OnSurface(rig.HandPosition(side)), 2, 0.7f, p.Velocity * 0.3f);
                        AddRing(at + p.FacingDir * 0.45f, 0.2f, 0.9f, 1.1f, 0.45f);
                    }
                }
                // the crawl's flutter kick
                if (rig.SwimStyle == 2 && kickIn <= 0f)
                {
                    kickIn = 0.12f; kickSide = -kickSide;
                    Spray(OnSurface(rig.FootPosition(kickSide)), 1 + rnd.Next(2), 0.7f, p.Velocity * 0.2f);
                }
            }
            else if (p.Immersion > 0.06f && p.IsOnFloor())
            {
                // standing or wading: rings round the legs
                if (ringIn <= 0f)
                {
                    if (speed > 0.4f) { AddRing(at, 0.2f, 0.75f + 0.1f * speed, 1.0f, 0.5f); ringIn = Mathf.Lerp(0.4f, 0.16f, Mathf.Clamp(speed / 6f, 0f, 1f)); }
                    else { AddRing(at, 0.25f, 0.9f, 1.8f, 0.35f); ringIn = 1.7f; }
                }
                // running through the shallows kicks up spray
                if (speed > 2.5f && p.Immersion < 0.75f && dropIn <= 0f)
                {
                    dropIn = 0.06f;
                    Spray(OnSurface(rig.FootPosition(rnd.Next(2) * 2 - 1)), 2, 0.55f + speed * 0.07f, p.Velocity * 0.35f);
                }
            }
        }

        void Simulate(float dt)
        {
            for (int i = 0; i < nRings;)
            {
                rings[i].Age += dt;
                if (rings[i].Age >= rings[i].Life) { rings[i] = rings[--nRings]; continue; }
                i++;
            }
            for (int i = 0; i < nDrops;)
            {
                ref var d = ref drops[i];
                d.Age += dt;
                d.V.Y -= DropGravity * dt;
                d.At += d.V * dt;
                if (d.Age > 3f || (d.V.Y < 0f && d.At.Y < d.Surface))
                {
                    // a big drop leaves a little ring where it lands
                    if (d.Size > 0.04f && d.Age <= 3f) AddRing(new Vector3(d.At.X, d.Surface + RingLift, d.At.Z), 0.05f, 0.35f, 0.7f, 0.45f);
                    drops[i] = drops[--nDrops];
                    continue;
                }
                i++;
            }
        }

        void Draw()
        {
            // nothing alive and already cleared: leave the buffers alone
            if (nRings == 0 && nDrops == 0 && drawn) return;
            double clock = Hearthwick.World.Terrain.WaveClock;
            for (int i = 0; i < MaxRings; i++)
            {
                if (i >= nRings || rings[i].Age < 0f) { ringSwarm.Hide(i); continue; }
                var r = rings[i];
                float t = r.Age / r.Life, e = 1f - (1f - t) * (1f - t);   // spreads fast, then slows
                float rad = Mathf.Lerp(r.R0, r.R1, e);
                float a = r.Alpha * (1f - t) * Mathf.Min(1f, r.Age * 10f);
                // (on the swell: World/Waves.cs)
                var on = r.At + Vector3.Up * Hearthwick.World.Waves.Height(r.At.X, r.At.Z, clock);
                ringSwarm.Set(i, new Transform3D(Basis.Identity.Scaled(new Vector3(rad, 1f, rad)), on), new Color(Foam, a), default);
            }
            for (int i = 0; i < MaxDrops; i++)
            {
                if (i >= nDrops) { dropSwarm.Hide(i); continue; }
                var d = drops[i];
                float size = d.Size * (1f - 0.4f * Mathf.Clamp(d.Age / 1.2f, 0f, 1f));
                dropSwarm.Set(i, new Transform3D(Basis.Identity.Scaled(Vector3.One * size), d.At), SprayC, default);
            }
            ringSwarm.Commit();
            dropSwarm.Commit();
            drawn = nRings == 0 && nDrops == 0;
        }

        // ---- MCP

        public string StateKey => "water";
        public JsonNode McpState()
        {
            var p = world.Player;
            return new JsonObject
            {
                ["swimming"] = p.Swimming, ["immersion"] = Math.Round(p.Immersion, 2), ["climbing"] = p.Climbing,
                ["stroke"] = p.Rig.SwimStyle switch { 0 => "tread", 1 => "breaststroke", 2 => "crawl", _ => null },
                ["ledge"] = p.Ledge is Vector3 l ? McpCtx.V3(l) : null,
                ["ripples"] = nRings, ["droplets"] = nDrops, ["splashes"] = splashes,
            };
        }
    }
}
