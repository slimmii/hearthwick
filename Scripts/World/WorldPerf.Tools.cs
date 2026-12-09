// The switches and counts that go with world_perf, for finding out what costs what (docs/perf-plan.md):
//   perf_set     turns render settings and nodes' processing off and on (nothing of it is saved);
//   perf_census  counts the scene's nodes by class, which of them process, and per child of the world;
//   perf_tris    counts the triangles of the visible geometry per child of the world, with the biggest meshes.
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.World
{
    public sealed partial class WorldPerf
    {
        /// <summary>Every node under root, depth first.</summary>
        static IEnumerable<Node> Walk(Node root)
        {
            var stack = new Stack<Node>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var n = stack.Pop();
                yield return n;
                for (int i = n.GetChildCount() - 1; i >= 0; i--) stack.Push(n.GetChild(i));
            }
        }

        static JsonObject Top(Dictionary<string, int> counts, int k)
        {
            var o = new JsonObject();
            foreach (var kv in counts.OrderByDescending(x => x.Value).Take(k)) o[kv.Key] = kv.Value;
            return o;
        }

        /// <summary>A mesh's triangles (indexed or not).</summary>
        static long Triangles(Mesh m)
        {
            if (m == null) return 0;
            long t = 0;
            for (int i = 0; i < m.GetSurfaceCount(); i++)
            {
                if (m is ArrayMesh am) { int il = am.SurfaceGetArrayIndexLen(i); t += (il > 0 ? il : am.SurfaceGetArrayLen(i)) / 3; continue; }
                var arr = m.SurfaceGetArrays(i);
                var idx = arr[(int)Mesh.ArrayType.Index];
                t += idx.VariantType != Variant.Type.Nil ? idx.AsInt32Array().Length / 3 : arr[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length / 3;
            }
            return t;
        }

        /// <summary>Each geometry's shadow casting before perf_set no_shadow turned it off.</summary>
        readonly Dictionary<ulong, GeometryInstance3D.ShadowCastingSetting> shadowWas = new();

        /// <summary>Whether a node of the world on n's path (n itself included) has a name starting with prefix.</summary>
        bool OnPath(Node n, string prefix)
        {
            for (; n != null && n != world; n = n.GetParent())
                if (n.Name.ToString().StartsWith(prefix)) return true;
            return false;
        }

        /// <summary>A node's path below the world with its numbers left out (a kind of thing rather than one of them).</summary>
        string Kind(Node n) => System.Text.RegularExpressions.Regex.Replace(n.GetPath().ToString().Replace(world.GetPath().ToString() + "/", ""), "-?[0-9]+", "#");

        void RegisterTools(McpRegistry r)
        {
            r.Add("perf_set", "Turns render settings off and on to see what each costs (for tuning; nothing is saved, and a new game " +
                "does not put them back): ssao, glow, fog, debanding, msaa (0 to 3), the sun's shadows, their distance and splits " +
                "(1, 2 or 4), the shadow atlas size, the 3D resolution scale, the camera's far plane, the mesh LOD threshold and " +
                "occlusion culling. noprocess=\"Class\" stops _Process on every node of that C# or engine class, process=\"Class\" " +
                "starts it again (the count is in 'touched'). no_shadow=\"prefix\" stops every geometry instance with a node of that name " +
                "prefix on its path below the world (\"rail_sleeper\", \"OpenMesh\", \"Ropes\") from casting shadows, shadow=\"prefix\" " +
                "gives them their own setting back (for seeing whether a shadow shows; the count is in 'touched').",
                S.Object(("ssao", S.Bool("SSAO on or off.")), ("glow", S.Bool("Glow on or off.")), ("fog", S.Bool("Fog on or off.")),
                    ("deband", S.Bool("Debanding on or off.")), ("msaa", S.Int("3D MSAA: 0 off, 1 2x, 2 4x, 3 8x.", 0, 3)),
                    ("shadows", S.Bool("The sun's shadows on or off.")), ("shadow_distance", S.Num("The sun's shadow distance (m).", 1)),
                    ("shadow_splits", S.Int("The sun's shadow cascades: 1, 2 or 4.", 1, 4)), ("shadow_size", S.Int("The directional shadow atlas size (px).", 256, 16384)),
                    ("scale", S.Num("The 3D resolution scale.", 0.1, 2)), ("far", S.Num("The camera's far plane (m).", 10)),
                    ("lod_threshold", S.Num("The viewport's mesh LOD threshold (px).", 0)), ("occlusion", S.Bool("Occlusion culling on or off.")),
                    ("noprocess", S.Str("Stop _Process on every node of this class.")), ("process", S.Str("Start it again.")),
                    ("no_shadow", S.Str("Stop every geometry under a node of the world whose name starts with this from casting shadows.")),
                    ("shadow", S.Str("Give those their own shadow casting back."))),
                async (c, a) =>
                {
                    var env = world.Time.Env.Environment;
                    var vp = world.GetViewport();
                    var sun = world.Time.Sun;
                    if (a.Has("ssao")) env.SsaoEnabled = a.Bool("ssao", true);
                    if (a.Has("glow")) env.GlowEnabled = a.Bool("glow", true);
                    if (a.Has("fog")) env.FogEnabled = a.Bool("fog", true);
                    if (a.Has("deband")) vp.UseDebanding = a.Bool("deband", true);
                    if (a.Has("msaa")) vp.Msaa3D = (Viewport.Msaa)a.Int("msaa", 1);
                    if (a.Has("shadows")) sun.ShadowEnabled = a.Bool("shadows", true);
                    if (a.Has("shadow_distance")) sun.DirectionalShadowMaxDistance = (float)a.Num("shadow_distance", 110);
                    if (a.Has("shadow_splits"))
                        sun.DirectionalShadowMode = a.Int("shadow_splits", 4) switch
                        {
                            1 => DirectionalLight3D.ShadowMode.Orthogonal,
                            2 => DirectionalLight3D.ShadowMode.Parallel2Splits,
                            _ => DirectionalLight3D.ShadowMode.Parallel4Splits,
                        };
                    if (a.Has("shadow_size")) RenderingServer.DirectionalShadowAtlasSetSize(a.Int("shadow_size", 4096), true);
                    if (a.Has("scale")) vp.Scaling3DScale = (float)a.Num("scale", 1);
                    if (a.Has("far")) world.Cam.Camera.Far = (float)a.Num("far", 3200);
                    if (a.Has("lod_threshold")) vp.MeshLodThreshold = (float)a.Num("lod_threshold", 1);
                    if (a.Has("occlusion")) vp.UseOcclusionCulling = a.Bool("occlusion", false);
                    int touched = 0;
                    foreach (var (cls, on) in new[] { (a.Str("noprocess"), false), (a.Str("process"), true) })
                    {
                        if (string.IsNullOrEmpty(cls)) continue;
                        foreach (var n in Walk(GetTree().Root).ToList())
                            if (n.GetType().Name == cls || n.GetClass() == cls) { n.SetProcess(on); touched++; }
                    }
                    foreach (var (prefix, cast) in new[] { (a.Str("no_shadow"), false), (a.Str("shadow"), true) })
                    {
                        if (string.IsNullOrEmpty(prefix)) continue;
                        foreach (var n in Walk(world))
                            if (n is GeometryInstance3D g && OnPath(g, prefix))
                            {
                                ulong id = g.GetInstanceId();
                                if (!cast)
                                {
                                    if (!shadowWas.ContainsKey(id)) shadowWas[id] = g.CastShadow;
                                    g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                                    touched++;
                                }
                                else if (shadowWas.Remove(id, out var was)) { g.CastShadow = was; touched++; }
                            }
                    }
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    return McpToolResult.Json(new JsonObject
                    {
                        ["touched"] = touched,
                        ["ssao"] = env.SsaoEnabled, ["glow"] = env.GlowEnabled, ["fog"] = env.FogEnabled, ["deband"] = vp.UseDebanding,
                        ["msaa"] = (int)vp.Msaa3D, ["shadows"] = sun.ShadowEnabled, ["shadow_distance"] = sun.DirectionalShadowMaxDistance,
                        ["shadow_mode"] = sun.DirectionalShadowMode.ToString(), ["scale"] = vp.Scaling3DScale, ["far"] = world.Cam.Camera.Far,
                        ["lod_threshold"] = vp.MeshLodThreshold, ["occlusion"] = vp.UseOcclusionCulling,
                    });
                });

            r.Add("perf_census", "Counts the scene's nodes: by class (C# or engine), which classes run _Process and _PhysicsProcess, " +
                "the visible geometry, per child of the world (the terrain, each feature: nodes, visible geometry, the commonest " +
                "classes), the sub-viewports and the lights.",
                S.Object(("top", S.Int("How many classes to list (default 40).", 1, 500))),
                async (c, a) =>
                {
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    int k = a.Int("top", 40);
                    var classes = new Dictionary<string, int>();
                    var processing = new Dictionary<string, int>();
                    var physics = new Dictionary<string, int>();
                    foreach (var n in Walk(GetTree().Root))
                    {
                        string cls = n.GetType().Name;
                        classes[cls] = classes.GetValueOrDefault(cls) + 1;
                        if (n.IsProcessing()) processing[cls] = processing.GetValueOrDefault(cls) + 1;
                        if (n.IsPhysicsProcessing()) physics[cls] = physics.GetValueOrDefault(cls) + 1;
                    }
                    var per = new JsonObject();
                    foreach (var top in world.GetChildren())
                    {
                        var counts = new Dictionary<string, int>();
                        int total = 0, geometry = 0;
                        foreach (var n in Walk(top))
                        {
                            total++;
                            counts[n.GetType().Name] = counts.GetValueOrDefault(n.GetType().Name) + 1;
                            if (n is GeometryInstance3D g && g.IsVisibleInTree()) geometry++;
                        }
                        if (total > 20) per[top.Name.ToString()] = new JsonObject { ["nodes"] = total, ["geometry_visible"] = geometry, ["top"] = Top(counts, 6) };
                    }
                    var viewports = new JsonArray();
                    foreach (var n in Walk(GetTree().Root))
                        if (n is SubViewport sv)
                            viewports.Add(new JsonObject { ["path"] = sv.GetPath().ToString(), ["size"] = sv.Size.ToString(), ["update"] = sv.RenderTargetUpdateMode.ToString(), ["msaa"] = sv.Msaa3D.ToString() });
                    CountScene(out int geo, out int lights, out int shadowLights);
                    return McpToolResult.Json(new JsonObject
                    {
                        ["classes"] = Top(classes, k), ["processing"] = Top(processing, k), ["physics_processing"] = Top(physics, k),
                        ["geometry_visible"] = geo, ["lights"] = lights, ["lights_shadowed"] = shadowLights,
                        ["world"] = per, ["subviewports"] = viewports,
                    });
                });

            r.Add("perf_tris", "Counts the triangles of the visible geometry per child of the world (multimeshes times their " +
                "instances): instances, surfaces, triangles, those that cast shadows, how many have no visibility range, and the " +
                "biggest meshes by path. within=m only counts geometry that near the camera.",
                S.Object(("within", S.Num("Only geometry within this distance of the camera (m).", 0)), ("top", S.Int("How many of the biggest to list per child (default 4).", 0, 100)),
                    ("casters", S.Bool("Instead: the visible geometry that casts shadows by kind (its path with the numbers left out), with " +
                        "instances and triangles, the biggest first; within then goes by the geometry's bounds."))),
                async (c, a) =>
                {
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    var cam = world.Cam.Camera.GlobalPosition;
                    float within = (float)a.Num("within", 1e9);
                    int k = a.Int("top", 4);
                    if (a.Bool("casters", false))
                    {
                        var kinds = new Dictionary<string, (int Instances, long Tris)>();
                        foreach (var n in Walk(world))
                        {
                            if (n is not GeometryInstance3D g || !g.IsVisibleInTree() || g.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off) continue;
                            var box = g.GlobalTransform * g.GetAabb();
                            var near = cam.Clamp(box.Position, box.End);
                            if (near.DistanceTo(cam) > within) continue;
                            long t = 0;
                            if (g is MeshInstance3D mi && mi.Mesh != null) t = Triangles(mi.Mesh);
                            else if (g is MultiMeshInstance3D mm && mm.Multimesh?.Mesh != null)
                                t = Triangles(mm.Multimesh.Mesh) * (mm.Multimesh.VisibleInstanceCount >= 0 ? mm.Multimesh.VisibleInstanceCount : mm.Multimesh.InstanceCount);
                            string kind = Kind(n);
                            var was = kinds.GetValueOrDefault(kind);
                            kinds[kind] = (was.Instances + 1, was.Tris + t);
                        }
                        var list = new JsonArray();
                        foreach (var kv in kinds.OrderByDescending(x => x.Value.Tris).Take(k))
                            list.Add((JsonNode)$"{kv.Value.Tris} {kv.Key} ({kv.Value.Instances})");
                        return McpToolResult.Json(new JsonObject { ["kinds"] = kinds.Count, ["casters"] = list });
                    }
                    string worldPath = world.GetPath().ToString() + "/";
                    var per = new JsonObject();
                    foreach (var top in world.GetChildren())
                    {
                        long tris = 0, shadowTris = 0, surfaces = 0;
                        int instances = 0, noRange = 0;
                        var biggest = new List<(long Tris, string What)>();
                        foreach (var n in Walk(top))
                        {
                            if (n is not GeometryInstance3D g || !g.IsVisibleInTree() || g.GlobalPosition.DistanceTo(cam) > within) continue;
                            long t = 0; int sc = 0;
                            if (g is MeshInstance3D mi && mi.Mesh != null) { t = Triangles(mi.Mesh); sc = mi.Mesh.GetSurfaceCount(); }
                            else if (g is MultiMeshInstance3D mm && mm.Multimesh?.Mesh != null)
                            {
                                int count = mm.Multimesh.VisibleInstanceCount >= 0 ? mm.Multimesh.VisibleInstanceCount : mm.Multimesh.InstanceCount;
                                t = Triangles(mm.Multimesh.Mesh) * count; sc = mm.Multimesh.Mesh.GetSurfaceCount();
                            }
                            tris += t; surfaces += sc; instances++;
                            if (g.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off) shadowTris += t;
                            if (g.VisibilityRangeEnd <= 0) noRange++;
                            if (k > 0) biggest.Add((t, n.GetPath().ToString().Replace(worldPath, "") + (g.VisibilityRangeEnd > 0 ? $" [to {g.VisibilityRangeEnd:0} m]" : "") + $" ({sc} surfaces)"));
                        }
                        if (instances == 0) continue;
                        var list = new JsonArray();
                        foreach (var (t, what) in biggest.OrderByDescending(x => x.Tris).Take(k)) list.Add((JsonNode)$"{t} {what}");
                        per[top.Name.ToString()] = new JsonObject
                        {
                            ["instances"] = instances, ["surfaces"] = surfaces, ["triangles"] = tris, ["shadow_triangles"] = shadowTris,
                            ["no_range"] = noRange, ["biggest"] = list,
                        };
                    }
                    return McpToolResult.Json(per);
                });
        }
    }
}
