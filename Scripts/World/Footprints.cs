// Footprints in the snow: wherever someone walks or runs over open snow (the north's, not its roads, fields or rock:
// Terrain.GroundColor's snow), each heel strike (CharacterRig.Stepped) leaves the print of a shoe's sole, lying on the
// ground along the way they went, mirrored for the left foot. A print fills in again: it fades over a couple of minutes,
// faster while it snows (Snowfall.Falling). Everyone leaves them (the player, other players' copies, villagers), but
// only near the camera; they are nobody's state, so nothing is sent or saved. One pooled MultiMesh, drawn by
// Shaders/footprint.gdshader (it darkens the snow under it). Sketched in tools/blender_sketch/footprints.py.
using System;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.World
{
    [GameFeature("footprints", 330)]
    public sealed partial class Footprints : Node3D, IGameFeature, IMcpState
    {
        const int Max = 600;
        /// <summary>Seconds a print lasts while it does not snow (it fades over the last 40% of that).</summary>
        const float Life = 150f;
        /// <summary>How far from the camera a step still leaves a print.</summary>
        const float Reach = 55f;
        /// <summary>How far over the ground a print lies (the ground is drawn first, the print on top, no depth write).</summary>
        const float Lift = 0.012f;

        struct Print { public Transform3D T; public float Age, Depth; }

        readonly Print[] prints = new Print[Max];
        int next, alive, made;
        bool drawn;
        Swarm swarm;
        GameWorld world;
        Snowfall snowfall;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Footprints";
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/footprint.gdshader") };
            swarm = new Swarm("Footprints", SoleMesh(mat), mat, Max);
            AddChild(swarm.Node);
            for (int i = 0; i < Max; i++) swarm.Hide(i);
            swarm.Commit();
            drawn = true;
            CharacterRig.Stepped += OnStep;
            // (the ground under a plot is stamped: the prints there would hang in the air or sink)
            Events.On(Events.GroundChanged, o =>
            {
                if (o is not GroundChange ch) return;
                for (int i = 0; i < Max; i++)
                    if (prints[i].Depth > 0f && ch.Contains(prints[i].T.Origin.X, prints[i].T.Origin.Z)) prints[i].Depth = 0f;
                drawn = false;
            });
        }

        public override void _ExitTree() => CharacterRig.Stepped -= OnStep;

        // ---- the sole (tools/blender_sketch/footprints.py): rows from the toe to the heel, five points across each; the
        // vertex alpha is how deep it is pressed

        const float Heel = 0.08f, Toe = -0.165f;
        static readonly (float T, float V)[] WidthKeys = { (0f, 0.050f), (0.12f, 0.070f), (0.3f, 0.076f), (0.5f, 0.066f), (0.64f, 0.056f), (0.8f, 0.060f), (0.92f, 0.055f), (1f, 0.040f) };
        static readonly (float T, float V)[] DepthKeys = { (0f, 0.5f), (0.15f, 0.85f), (0.32f, 0.95f), (0.55f, 0.5f), (0.68f, 0.45f), (0.85f, 1f), (1f, 0.8f) };
        /// <summary>The arch: the inner side of the waist (negative x; the left foot's print is mirrored) is narrower.</summary>
        static readonly (float T, float V)[] ArchKeys = { (0f, 0f), (0.4f, 0f), (0.62f, 0.38f), (0.8f, 0f), (1f, 0f) };
        static readonly float[] Rows = { 0f, 0.03f, 0.08f, 0.15f, 0.24f, 0.34f, 0.45f, 0.56f, 0.66f, 0.76f, 0.85f, 0.92f, 0.97f, 1f };
        static readonly (float F, float K)[] Across = { (-1f, 0f), (-0.62f, 1f), (0f, 1f), (0.62f, 1f), (1f, 0f) };

        static float Keyed((float T, float V)[] keys, float t)
        {
            for (int i = 0; i < keys.Length - 1; i++)
                if (t <= keys[i + 1].T)
                {
                    float u = (t - keys[i].T) / (keys[i + 1].T - keys[i].T);
                    u = u * u * (3f - 2f * u);
                    return keys[i].V + (keys[i + 1].V - keys[i].V) * u;
                }
            return keys[^1].V;
        }

        /// <summary>The ends round off: the width falls to nothing at the toe and the heel.</summary>
        static float Cap(float t)
        {
            float e = MathF.Min(t, 1f - t) / 0.12f;
            return e >= 1f ? 1f : MathF.Sqrt(MathF.Max(0f, 1f - (1f - e) * (1f - e)));
        }

        static ArrayMesh SoleMesh(Material mat)
        {
            var b = new MeshBuilder(mat);
            int n = Across.Length;
            var idx = new int[Rows.Length * n];
            for (int r = 0; r < Rows.Length; r++)
            {
                float t = Rows[r], z = Toe + (Heel - Toe) * t;
                float hw = Keyed(WidthKeys, t) * Cap(t);
                float d = r == 0 || r == Rows.Length - 1 ? 0f : Keyed(DepthKeys, t);
                float arch = Keyed(ArchKeys, t);
                for (int i = 0; i < n; i++)
                {
                    var (f, k) = Across[i];
                    float x = f * hw * (f < 0f ? 1f - arch : 1f);
                    idx[r * n + i] = b.Vert(new Vector3(x, 0f, z), Vector3.Up, new Color(1f, 1f, 1f, d * k), Vector2.Zero);
                }
            }
            for (int r = 0; r < Rows.Length - 1; r++)
                for (int i = 0; i < n - 1; i++)
                {
                    int a = idx[r * n + i], c = idx[r * n + i + 1], e = idx[(r + 1) * n + i + 1], g = idx[(r + 1) * n + i];
                    b.Tri(a, c, e); b.Tri(a, e, g);
                }
            return b.ToMesh();
        }

        // ---- leaving prints

        void OnStep(CharacterRig rig, int side)
        {
            if (world?.Terrain == null || !rig.IsVisibleInTree()) return;
            var cam = world.Cam?.Camera;
            var foot = rig.FootPosition(side);
            if (cam == null || cam.GlobalPosition.DistanceSquaredTo(foot) > Reach * Reach) return;
            var hf = world.Terrain.HF;
            float x = foot.X, z = foot.Z, h = hf.Height(x, z);
            // on the ground itself (not a floor, a bridge, a deck), and not in the water
            if (MathF.Abs(rig.GlobalPosition.Y - h) > 0.3f) return;
            float water = hf.WaterAt(x, z);
            if (!float.IsNaN(water) && water > h - 0.05f) return;
            if (WorldLayout.Snow(x, z) < 0.5f) return;
            world.Terrain.GroundColor(x, z, h, hf.Slope(x, z), out _, out float snow);
            if (snow < 0.5f) return;
            // lying on the ground's own triangle (its slope from a small step either way), along the way the rig faces
            const float e = 0.05f;
            var up = new Vector3(-(hf.Height(x + e, z) - hf.Height(x - e, z)) / (2f * e), 1f, -(hf.Height(x, z + e) - hf.Height(x, z - e)) / (2f * e)).Normalized();
            var back = rig.GlobalTransform.Basis.Z; back.Y = 0f;
            if (back.LengthSquared() < 1e-6f) return;
            back = (back - up * back.Dot(up)).Normalized();
            var right = up.Cross(back).Normalized();
            float size = rig.GlobalTransform.Basis.Scale.Y;
            // (the left foot's print is the right's mirrored: its arch on the inside)
            var basis = new Basis(right * size * side, up * size, back * size);
            prints[next] = new Print { T = new Transform3D(basis, new Vector3(x, h + Lift, z)), Age = 0f, Depth = Mathf.Clamp((snow - 0.5f) / 0.35f, 0.3f, 1f) };
            next = (next + 1) % Max;
            made++;
            drawn = false;
        }

        public void Tick(double delta)
        {
            snowfall ??= world.Feature<Snowfall>();
            float dt = (float)Math.Min(delta, 0.1);
            // falling snow fills them in
            float fill = 1f + 4f * (snowfall?.Falling ?? 0f);
            alive = 0;
            for (int i = 0; i < Max; i++)
            {
                ref var p = ref prints[i];
                if (p.Depth <= 0f) continue;
                p.Age += dt * fill;
                if (p.Age >= Life) { p.Depth = 0f; drawn = false; continue; }
                alive++;
            }
            if (alive == 0 && drawn) return;
            for (int i = 0; i < Max; i++)
            {
                var p = prints[i];
                if (p.Depth <= 0f) { swarm.Hide(i); continue; }
                float a = p.Depth * (1f - Smooth((p.Age / Life - 0.6f) / 0.4f)) * Mathf.Clamp(p.Age * 10f + 0.3f, 0f, 1f);
                swarm.Set(i, p.T, new Color(1f, 1f, 1f, a), default);
            }
            swarm.Commit();
            drawn = alive == 0;
        }

        static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        // ---- MCP

        public string StateKey => "footprints";
        public JsonNode McpState() => new JsonObject { ["alive"] = alive, ["made"] = made };

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("footprints", "The footprints in the snow: how many lie on the ground now (alive), how many have been left since the " +
                "start (made), and whether the player stands on open snow where they would leave some (snow_here, 0..1). clear: true " +
                "takes them all away.", S.Object(("clear", S.Bool("Take every print away."))), (c, a) =>
                {
                    if (a.Bool("clear", false))
                    {
                        for (int i = 0; i < Max; i++) prints[i].Depth = 0f;
                        alive = 0; drawn = false;
                    }
                    var p = world.Player.GlobalPosition;
                    var hf = world.Terrain.HF;
                    world.Terrain.GroundColor(p.X, p.Z, hf.Height(p.X, p.Z), hf.Slope(p.X, p.Z), out _, out float snow);
                    return McpToolResult.Json(new JsonObject { ["alive"] = alive, ["made"] = made, ["snow_here"] = Math.Round(snow, 2) });
                }, mutates: true);
        }
    }
}
