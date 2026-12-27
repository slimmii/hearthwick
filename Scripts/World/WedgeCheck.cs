// Where one gets wedged: gaps and gullies too steep to stand in, that hold somebody who falls into them (Player/
// PlayerCharacter.Wedge.cs gets them out again). A few hundred bodies as large as a player are let go over a piece of the
// world, all at once, and slide down as a player does who touches no key; the ones that hang still without a floor under
// them are wedged, and for each the player is asked for the way out. The MCP tool wedge_check runs it: after touching a
// castle's walls, the mountains, or anything else with steep sides.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.World
{
    public static class WedgeCheck
    {
        public sealed record Spot(Vector3 At, Vector3? Out);
        public sealed record Result(int Dropped, List<Spot> Wedged);

        /// <summary>Lets `count` bodies go within `radius` of a point, `up` metres over the ground there at most.</summary>
        public static async Task<Result> Run(GameWorld w, Vector3 middle, float radius, int count, float up, int seed)
        {
            var rnd = new Random(seed);
            var bodies = new List<(CharacterBody3D Body, Vector3 Was)>();
            var shape = new CapsuleShape3D { Radius = 0.3f, Height = 1.35f };
            int dropped = 0;
            for (int i = 0; i < count * 6 && dropped < count; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.Tau, r = radius * MathF.Sqrt((float)rnd.NextDouble());
                float x = middle.X + MathF.Cos(a) * r, z = middle.Z + MathF.Sin(a) * r;
                if (!WorldLayout.Inside(x, z, WorldLayout.EdgeMargin)) continue;
                // (level ground holds nobody: only where it is steep somewhere about)
                if (Cliffs.Angle(w.Terrain.HF, x, z, 1.5f) < 40f) continue;
                var b = new CharacterBody3D
                {
                    CollisionLayer = 0, CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden,
                    FloorMaxAngle = Mathf.DegToRad(48f), FloorSnapLength = 0.4f, SafeMargin = 0.02f,
                };
                b.AddChild(new CollisionShape3D { Shape = shape, Position = new Vector3(0, 0.675f, 0) });
                w.AddChild(b);
                b.GlobalPosition = new Vector3(x, w.Terrain.HeightAt(new Vector3(x, 0, z)) + 0.5f + (float)rnd.NextDouble() * up, z);
                bodies.Add((b, b.GlobalPosition));
                dropped++;
            }
            var wedged = new List<Spot>();
            try
            {
                float dt = 1f / Engine.PhysicsTicksPerSecond;
                for (int t = 0; t < 300; t++)
                {
                    await w.ToSignal(w.GetTree(), SceneTree.SignalName.PhysicsFrame);
                    for (int i = 0; i < bodies.Count; i++)
                    {
                        var (b, was) = bodies[i];
                        b.Velocity += Vector3.Down * (w.Player.Gravity * dt);
                        b.MoveAndSlide();
                        if (t % 30 != 29) continue;
                        var at = b.GlobalPosition;
                        if (b.IsOnFloor() || at.Y < w.Terrain.HeightAt(at) - 2f) { b.QueueFree(); bodies.RemoveAt(i--); continue; }
                        if (at.DistanceTo(was) < 0.06f)
                        {
                            wedged.Add(new Spot(at, w.Player.WayOut(at)));
                            b.QueueFree(); bodies.RemoveAt(i--);
                            continue;
                        }
                        bodies[i] = (b, at);
                    }
                }
            }
            finally { foreach (var (b, _) in bodies) b.QueueFree(); }
            return new Result(dropped, wedged);
        }
    }
}
