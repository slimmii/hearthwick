// Is what one sees what one bumps into? For the great buildings whose collision is made apart from their meshes (Emberhold,
// Pearlspire; `check` of the MCP tools `hold` and `nereids`): thousands of rays from the open air (or water) round a building, each
// against its meshes and against the collision. What a ray sees that nothing solid is near is a hole one walks through, what it
// bumps into that nothing drawn is near an invisible wall. A test: nothing of it runs in play.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Mcp;

namespace Hearthwick.World
{
    public static class WallsCheck
    {
        /// <summary>A layer nothing else is on, for what is drawn while the check runs.</summary>
        const uint Drawn = 1u << 30;
        /// <summary>How far apart the two may be (a hole, a wall); how far the rays go; how large a spot the findings are gathered
        /// in.</summary>
        const float Gap = 0.45f, Bump = 0.6f, Far = 28f, Spot = 5f;

        /// <summary>Shoots `rays` rays at the parts of a building. The places in the answer are in its own frame; within: only
        /// where a point of it is of interest. under: it lies under the mountain, where within alone says what is its air; leave: what is
        /// found there is somebody else's.</summary>
        public static async Task<JsonObject> Run(McpCtx c, Node3D building, IEnumerable<MeshInstance3D> parts, int rays, int seed = 1, Func<Vector3, bool> within = null, bool under = false, Func<Vector3, bool> leave = null)
        {
            if (Art.PlainMeshes.Unseen) throw new McpToolException("a game without a window makes no real meshes: start it with --build-unseen to check them");
            var body = new StaticBody3D { Name = "WallsCheck", CollisionLayer = Drawn, CollisionMask = 0 };
            var names = new List<string>();
            var P = new List<Vector3>(); var N = new List<Vector3>(); var sum = new List<float>();
            float area = 0f;
            foreach (var mi in parts)
            {
                var xf = building.GlobalTransform.AffineInverse() * mi.GlobalTransform;
                var f = mi.Mesh.GetFaces();
                for (int i = 0; i < f.Length; i++) f[i] = xf * f[i];
                body.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = f, BackfaceCollision = true } });
                names.Add(mi.Name);
                for (int i = 0; i + 2 < f.Length; i += 3)
                {
                    // (Godot's front faces go round clockwise)
                    var o = (f[i + 2] - f[i]).Cross(f[i + 1] - f[i]);
                    float a = o.Length() * 0.5f;
                    if (a < 0.02f) continue;
                    area += a; sum.Add(area); N.Add(o / (2f * a)); P.Add(f[i]); P.Add(f[i + 1]); P.Add(f[i + 2]);
                }
            }
            building.AddChild(body);
            await c.Frames(4);
            var space = building.GetWorld3D().DirectSpaceState;
            var to = building.GlobalTransform;
            var hf = c.W.HF;
            var rng = new RandomNumberGenerator { Seed = (ulong)seed };
            const uint solid = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp;
            (float At, Vector3 P, int Shape, bool Ground) Hit(Vector3 from, Vector3 way, float far, uint mask)
            {
                var q = PhysicsRayQueryParameters3D.Create(to * from, to * (from + way * far), mask);
                q.HitBackFaces = true;
                var h = space.IntersectRay(q);
                if (h.Count == 0) return (float.MaxValue, default, -1, false);
                var p = (Vector3)h["position"];
                return ((p - to * from).Length(), p, (int)h["shape"], h["collider"].As<GodotObject>() == c.W.Terrain.Body);
            }
            var ball = new SphereShape3D();
            bool Near(Vector3 p, float r, uint mask)
            {
                ball.Radius = r;
                return space.IntersectShape(new PhysicsShapeQueryParameters3D { Shape = ball, Transform = new Transform3D(Basis.Identity, to * p), CollisionMask = mask }, 1).Count > 0;
            }
            Vector3 Any() { float y = rng.RandfRange(-1f, 1f), a = rng.RandfRange(0f, Mathf.Tau), r = Mathf.Sqrt(1f - y * y); return new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a)); }
            // (in the open: some way out of there leads far off)
            bool Open(Vector3 p)
            {
                if (under) return true;
                var g = to * p;
                if (g.Y < hf.Height(g.X, g.Z) + 0.3f) return false;
                for (int k = 0; k < 14; k++)
                {
                    var way = Any(); way.Y = Mathf.Abs(way.Y);
                    if (Hit(p, way, 160f, Drawn).At == float.MaxValue && Hit(p, way, 160f, solid).At == float.MaxValue) return true;
                }
                return false;
            }
            int shot = 0, from = 0;
            var holes = new Dictionary<Vector3I, (int N, Vector3 At, string Part, float Worst)>();
            var walls = new Dictionary<Vector3I, (int N, Vector3 At, string Part, float Worst)>();
            for (int i = 0; i < rays && sum.Count > 0; i++)
            {
                if (i % 400 == 399) { await c.Frames(1); space = building.GetWorld3D().DirectSpaceState; }
                int t = sum.BinarySearch(rng.RandfRange(0f, area));
                if (t < 0) t = Math.Min(~t, sum.Count - 1);
                float u = rng.Randf(), v = rng.Randf();
                if (u + v > 1f) { u = 1f - u; v = 1f - v; }
                var on = P[t * 3] + (P[t * 3 + 1] - P[t * 3]) * u + (P[t * 3 + 2] - P[t * 3]) * v;
                var eye = on + N[t] * rng.RandfRange(0.5f, 3f);
                if (within != null && !within(eye) || !Open(eye)) continue;
                from++;
                for (int k = 0; k < 3; k++)
                {
                    var way = k == 0 ? -N[t] : (Any() - N[t] * 0.6f).Normalized();
                    var seen = Hit(eye, way, Far, Drawn);
                    var felt = Hit(eye, way, Far + 6f, solid);
                    shot++;
                    void Note(Dictionary<Vector3I, (int N, Vector3 At, string Part, float Worst)> into, Vector3 at, string part, float off)
                    {
                        var cell = new Vector3I(Mathf.FloorToInt(at.X / Spot), Mathf.FloorToInt(at.Y / Spot), Mathf.FloorToInt(at.Z / Spot));
                        into.TryGetValue(cell, out var was);
                        into[cell] = was.N == 0 ? (1, at, part, off) : (was.N + 1, was.At, was.Part, Mathf.Max(was.Worst, off));
                    }
                    if (seen.At < Far && felt.At > seen.At + Gap)
                    {
                        // (what is drawn in the ground is no hole: the ray began over it)
                        var p = eye + way * seen.At;
                        if ((under || seen.P.Y > hf.Height(seen.P.X, seen.P.Z) + 0.2f) && leave?.Invoke(p) != true && !Near(p, Gap, solid)) Note(holes, p, names[seen.Shape], Mathf.Min(felt.At, Far + 6f) - seen.At);
                    }
                    else if (felt.At < Far && felt.At < seen.At - Bump && !felt.Ground)
                    {
                        var p = eye + way * felt.At;
                        if (leave?.Invoke(p) != true && !Near(p, Bump, Drawn)) Note(walls, p, null, Mathf.Min(seen.At, Far) - felt.At);
                    }
                }
            }
            body.QueueFree();
            JsonArray List(Dictionary<Vector3I, (int N, Vector3 At, string Part, float Worst)> d) => new(d.Values.OrderByDescending(h => h.N).Take(24).Select(h => (JsonNode)new JsonObject
            {
                ["at"] = McpCtx.V3(h.At), ["part"] = h.Part, ["rays"] = h.N, ["metres"] = Math.Round(h.Worst, 1),
            }).ToArray());
            return new JsonObject
            {
                ["places"] = from, ["rays"] = shot, ["holes"] = holes.Values.Sum(h => h.N), ["hole_spots"] = holes.Count, ["walls"] = walls.Values.Sum(h => h.N), ["wall_spots"] = walls.Count,
                ["worst_holes"] = List(holes), ["worst_walls"] = List(walls),
            };
        }
    }
}
