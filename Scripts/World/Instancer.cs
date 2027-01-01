// Shared plumbing for things placed by the thousand (plants, crops, fences, clutter): transforms collected per chunk and
// kind and drawn as one MultiMesh each (visibility ranges are measured to a chunk's centre, so small things use small
// chunks), plus static collision shapes added straight to the physics server (no nodes). Both follow the ground when it
// changes (a player's plot: Adjust lifts or lowers what stands there and hides what is on the plot). Also the foliage
// materials.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.World
{
    /// <summary>One kind of instanced thing: its mesh and how it is drawn.</summary>
    public sealed class InstKind
    {
        public string Id;
        public Mesh Mesh;
        public float VisibleTo = 900f;
        /// <summary>Hidden closer than this (the far, low-detail stand-in of something).</summary>
        public float VisibleFrom;
        /// <summary>How far past VisibleFrom / VisibleTo the switch waits, to and fro (below 0: a tenth of the distance).
        /// Two kinds that hand over to each other at one distance take 0: each would wait its own way, and both would be
        /// hidden in between.</summary>
        public float BeginMargin = -1f, EndMargin = -1f;
        /// <summary>When set, the box (in the mesh's space) that visibility ranges and culling measure instead of the mesh's
        /// own: kinds that hand over at one distance give the same, so both measure a chunk from the same centre.</summary>
        public Aabb? Bounds;
        public bool Shadow = true;
        /// <summary>Chunk size in metres: visibility ranges are measured to a chunk's centre, so small things need small chunks.</summary>
        public float Chunk = 128f;
        public Material Override;
        /// <summary>Instances carry a colour (MultiMesh custom data) that the foliage shader tints the mesh's marked parts
        /// with (vertex colours with alpha below 0.75): one mesh, many colours, one draw call.</summary>
        public bool Tinted;
    }

    public sealed class Instancer
    {
        readonly Dictionary<(int, int, InstKind), List<(Transform3D T, Color C)>> placed = new();
        /// <summary>The MultiMeshes Build made, the square their instances stand in (min x, min z, size) and their kind's
        /// Bounds; and their buffer as it is on the card (to read it back from there, the processor waits till the card has done all it
        /// was asked: for a plot that was sixty to three hundred times over).</summary>
        readonly List<(MultiMesh Mm, float[] Buf, float X, float Z, float Size, Aabb? Bounds)> built = new();
        /// <summary>The instances hidden by Adjust (a zero basis) and the basis they had, per MultiMesh.</summary>
        readonly Dictionary<MultiMesh, Dictionary<int, Basis>> hidden = new();
        public int Count { get; private set; }

        public void Add(InstKind k, Transform3D t, Color tint = default)
        {
            var key = ((int)Mathf.Floor((t.Origin.X + WorldLayout.HalfSize) / k.Chunk), (int)Mathf.Floor((t.Origin.Z + WorldLayout.HalfSize) / k.Chunk), k);
            if (!placed.TryGetValue(key, out var list)) placed[key] = list = new List<(Transform3D, Color)>();
            list.Add((t, tint));
            Count++;
        }

        /// <summary>A transform standing on the ground at (x, y, z) turned by yaw (radians), scaled, optionally tilted to a normal.</summary>
        public static Transform3D Stand(float x, float y, float z, float yaw, float scale = 1f, Vector3? normal = null)
        {
            var basis = new Basis(Vector3.Up, yaw);
            if (normal is Vector3 n && n.Y < 0.9999f) basis = new Basis(new Quaternion(Vector3.Up, n.Normalized())) * basis;
            return new Transform3D(basis.Scaled(Vector3.One * scale), new Vector3(x, y, z));
        }

        /// <summary>Creates the MultiMesh nodes under parent (and forgets the transforms).</summary>
        public int Build(Node parent, string prefix = "")
        {
            int nodes = 0;
            // (a game nobody looks at: what stands here and there is only looked at, and would be a hundred megabytes of places)
            if (Art.PlainMeshes.Unseen) { placed.Clear(); return 0; }
            foreach (var ((cx, cz, k), list) in placed)
            {
                int stride = k.Tinted ? 16 : 12;
                var buf = new float[list.Count * stride];
                for (int i = 0; i < list.Count; i++)
                {
                    var (t, c) = list[i]; var b = t.Basis; int o = i * stride;
                    buf[o + 0] = b.Row0.X; buf[o + 1] = b.Row0.Y; buf[o + 2] = b.Row0.Z; buf[o + 3] = t.Origin.X;
                    buf[o + 4] = b.Row1.X; buf[o + 5] = b.Row1.Y; buf[o + 6] = b.Row1.Z; buf[o + 7] = t.Origin.Y;
                    buf[o + 8] = b.Row2.X; buf[o + 9] = b.Row2.Y; buf[o + 10] = b.Row2.Z; buf[o + 11] = t.Origin.Z;
                    if (k.Tinted) { buf[o + 12] = c.R; buf[o + 13] = c.G; buf[o + 14] = c.B; buf[o + 15] = c.A; }
                }
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = k.Tinted, Mesh = k.Mesh, InstanceCount = list.Count };
                mm.Buffer = buf;
                if (k.Bounds is Aabb bounds) mm.CustomAabb = BoundsOf(buf, stride, list.Count, bounds);
                var mi = new MultiMeshInstance3D
                {
                    Multimesh = mm, Name = $"{prefix}{k.Id}_{cx}_{cz}",
                    CastShadow = k.Shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
                    VisibilityRangeEnd = k.VisibleTo, VisibilityRangeEndMargin = k.EndMargin >= 0f ? k.EndMargin : k.VisibleTo * 0.1f,
                    VisibilityRangeBegin = k.VisibleFrom, VisibilityRangeBeginMargin = k.BeginMargin >= 0f ? k.BeginMargin : k.VisibleFrom * 0.1f,
                    VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Disabled,
                };
                if (k.Override != null) mi.MaterialOverride = k.Override;
                parent.AddChild(mi);
                built.Add((mm, buf, cx * k.Chunk - WorldLayout.HalfSize, cz * k.Chunk - WorldLayout.HalfSize, k.Chunk, k.Bounds));
                nodes++;
            }
            placed.Clear();
            return nodes;
        }

        /// <summary>The box round the instances in a MultiMesh buffer (stride floats each) of a mesh within bounds. (Hidden
        /// instances, a zero basis, count where they stand.)</summary>
        static Aabb BoundsOf(float[] buf, int stride, int count, Aabb bounds)
        {
            Aabb? box = null;
            for (int i = 0; i < count; i++)
            {
                int o = i * stride;
                var t = new Transform3D(new Basis(new Vector3(buf[o], buf[o + 4], buf[o + 8]), new Vector3(buf[o + 1], buf[o + 5], buf[o + 9]), new Vector3(buf[o + 2], buf[o + 6], buf[o + 10])),
                    new Vector3(buf[o + 3], buf[o + 7], buf[o + 11]));
                var a = t * bounds;
                box = box is Aabb b ? b.Merge(a) : a;
            }
            return box ?? bounds;
        }

        /// <summary>The ground changed: moves the instances standing in the changed area up or down with it, hides the ones
        /// within clearMargin of a plot and brings back the ones a plot no longer covers. A MultiMesh at a time (GroundWork).</summary>
        public IEnumerable<bool> Adjust(GroundChange ch, float clearMargin)
        {
            int given = 0;
            foreach (var (mm, buf, x0, z0, size, bounds) in built)
            {
                if (!ch.Overlaps(x0, z0, x0 + size, z0 + size)) continue;
                int stride = 12 + (mm.UseColors ? 4 : 0) + (mm.UseCustomData ? 4 : 0);
                hidden.TryGetValue(mm, out var hid);
                bool changed = false;
                for (int i = 0, n = mm.InstanceCount; i < n; i++)
                {
                    int o = i * stride;
                    float x = buf[o + 3], z = buf[o + 11];
                    if (!ch.Contains(x, z)) continue;
                    float d = ch.Delta(x, z);
                    if (MathF.Abs(d) > 1e-4f) { buf[o + 7] += d; changed = true; }
                    bool clear = ch.Cleared(x, z, clearMargin);
                    bool was = hid != null && hid.ContainsKey(i);
                    if (clear == was) continue;
                    changed = true;
                    if (clear)
                    {
                        if (hid == null) hidden[mm] = hid = new Dictionary<int, Basis>();
                        hid[i] = new Basis(new Vector3(buf[o], buf[o + 4], buf[o + 8]), new Vector3(buf[o + 1], buf[o + 5], buf[o + 9]), new Vector3(buf[o + 2], buf[o + 6], buf[o + 10]));
                        buf[o] = buf[o + 1] = buf[o + 2] = buf[o + 4] = buf[o + 5] = buf[o + 6] = buf[o + 8] = buf[o + 9] = buf[o + 10] = 0f;
                    }
                    else
                    {
                        var b = hid[i];
                        hid.Remove(i);
                        buf[o] = b.Row0.X; buf[o + 1] = b.Row0.Y; buf[o + 2] = b.Row0.Z;
                        buf[o + 4] = b.Row1.X; buf[o + 5] = b.Row1.Y; buf[o + 6] = b.Row1.Z;
                        buf[o + 8] = b.Row2.X; buf[o + 9] = b.Row2.Y; buf[o + 10] = b.Row2.Z;
                    }
                }
                if (!changed) { yield return true; continue; }
                mm.Buffer = buf;
                // (a hidden instance keeps its place in the box, so the kinds that hand over to each other keep one box)
                if (bounds is Aabb bb) mm.CustomAabb = BoundsOf(buf, stride, mm.InstanceCount, bb);
                // (few to the card in one frame)
                yield return ++given % 8 != 0;
            }
        }
    }

    /// <summary>Static collision shapes on physics-server bodies (thousands of shapes without nodes). Shapes go to one body
    /// per 64 m cell: adding a shape to a body redoes work over all its shapes, so one huge body gets slow to build.</summary>
    public sealed class StaticShapes
    {
        const float Cell = 64f;
        readonly Dictionary<(int, int), Rid> bodies = new();
        readonly List<Rid> shapes = new();
        readonly HashSet<(Rid, int)> disabled = new();
        readonly Rid space;
        public int Count => shapes.Count;

        public StaticShapes(World3D world) { space = world.Space; }

        Rid BodyAt(Vector3 p)
        {
            var key = ((int)Mathf.Floor(p.X / Cell), (int)Mathf.Floor(p.Z / Cell));
            if (bodies.TryGetValue(key, out var body)) return body;
            body = PhysicsServer3D.BodyCreate();
            PhysicsServer3D.BodySetMode(body, PhysicsServer3D.BodyMode.Static);
            PhysicsServer3D.BodySetSpace(body, space);
            PhysicsServer3D.BodySetCollisionLayer(body, Terrain.LayerWorld);
            PhysicsServer3D.BodySetCollisionMask(body, 0);
            bodies[key] = body;
            return body;
        }

        /// <summary>A box of size centred at xf.</summary>
        public void Box(Transform3D xf, Vector3 size)
        {
            var s = PhysicsServer3D.BoxShapeCreate();
            PhysicsServer3D.ShapeSetData(s, size * 0.5f);
            shapes.Add(s);
            PhysicsServer3D.BodyAddShape(BodyAt(xf.Origin), s, xf);
        }

        /// <summary>An upright cylinder standing on the ground at (x, y, z).</summary>
        public void Cylinder(float x, float y, float z, float radius, float height)
        {
            var s = PhysicsServer3D.CylinderShapeCreate();
            // (held until it has been read, as PlainMeshes.AddSurface does)
            var data = new Godot.Collections.Dictionary { ["radius"] = radius, ["height"] = height };
            PhysicsServer3D.ShapeSetData(s, data);
            GC.KeepAlive(data);
            shapes.Add(s);
            var c = new Vector3(x, y + height * 0.5f, z);
            PhysicsServer3D.BodyAddShape(BodyAt(c), s, new Transform3D(Basis.Identity, c));
        }

        /// <summary>The ground changed: moves the shapes whose centre is in the changed area with it, turns off the ones within
        /// clearMargin of a plot and back on the ones a plot no longer covers. A body at a time (GroundWork).</summary>
        public IEnumerable<bool> Adjust(GroundChange ch, float clearMargin)
        {
            const float slack = 4f;
            foreach (var ((cx, cz), body) in bodies)
            {
                if (!ch.Overlaps(cx * Cell - slack, cz * Cell - slack, (cx + 1) * Cell + slack, (cz + 1) * Cell + slack)) continue;
                for (int i = 0, n = PhysicsServer3D.BodyGetShapeCount(body); i < n; i++)
                {
                    var t = PhysicsServer3D.BodyGetShapeTransform(body, i);
                    if (!ch.Contains(t.Origin.X, t.Origin.Z)) continue;
                    float d = ch.Delta(t.Origin.X, t.Origin.Z);
                    if (MathF.Abs(d) > 1e-3f) { t.Origin += Vector3.Up * d; PhysicsServer3D.BodySetShapeTransform(body, i, t); }
                    bool clear = ch.Cleared(t.Origin.X, t.Origin.Z, clearMargin);
                    if (clear == disabled.Contains((body, i))) continue;
                    PhysicsServer3D.BodySetShapeDisabled(body, i, clear);
                    if (clear) disabled.Add((body, i)); else disabled.Remove((body, i));
                }
                yield return true;
            }
        }

        public void Free()
        {
            foreach (var b in bodies.Values) PhysicsServer3D.FreeRid(b);
            foreach (var s in shapes) PhysicsServer3D.FreeRid(s);
            shapes.Clear();
            bodies.Clear();
        }
    }

    /// <summary>The materials plants use: the toon look with wind sway (Shaders/foliage.gdshader).</summary>
    public static class Foliage
    {
        static Shader shader;
        static readonly Dictionary<string, ShaderMaterial> cache = new();

        /// <summary>A swaying toon material: a vertex `height` metres above `start` moves about `amount` metres.</summary>
        /// <summary>push: how far (metres) the plant moves aside for a body walking through it (FoliagePush), 0 = not at
        /// all; pushHeight: its height (the base stays rooted).</summary>
        public static ShaderMaterial Sway(float amount, float start = 0f, float height = 1f, float speed = 1.6f, float push = 0f, float pushHeight = 0.8f, bool clumps = false)
        {
            string key = $"{amount}:{start}:{height}:{speed}:{push}:{pushHeight}:{clumps}";
            if (cache.TryGetValue(key, out var m)) return m;
            shader ??= GD.Load<Shader>("res://Shaders/foliage.gdshader");
            m = new ShaderMaterial { Shader = shader };
            m.SetShaderParameter(Names.Of("sway"), amount);
            m.SetShaderParameter(Names.Of("sway_start"), start);
            m.SetShaderParameter(Names.Of("sway_height"), height);
            m.SetShaderParameter(Names.Of("sway_speed"), speed);
            m.SetShaderParameter(Names.Of("push"), push);
            m.SetShaderParameter(Names.Of("push_height"), pushHeight);
            m.SetShaderParameter(Names.Of("push_clumps"), clumps);
            cache[key] = m;
            return m;
        }

        // grasses and flowers bend from the ground; tree crowns sway a little above the trunk
        public static ShaderMaterial Grass => Sway(0.07f, 0f, 0.5f, 1.9f, 0.16f, 0.4f);
        public static ShaderMaterial Tall => Sway(0.12f, 0f, 1.0f, 1.5f, 0.26f, 0.8f);
        public static ShaderMaterial Shrub => Sway(0.035f, 0.2f, 1.0f, 1.2f);
        /// <summary>Bushes you can walk through: the leaves part round you.</summary>
        public static ShaderMaterial Bush => Sway(0.035f, 0.2f, 1.0f, 1.2f, 0.34f, 0.7f, true);
        public static ShaderMaterial Tree => Sway(0.09f, 1.8f, 3.5f, 0.9f);
        public static ShaderMaterial Pine => Sway(0.06f, 2.0f, 4.5f, 0.8f);
        /// <summary>The foliage look without the sway (far trees: still tinted per instance).</summary>
        public static ShaderMaterial Still => Sway(0f, 0f, 1f, 0f);

        /// <summary>A vertex colour marked for the per-instance tint (alpha 0.5): build tinted parts white or light.</summary>
        public static Color Tint(Color c) => new(c.R, c.G, c.B, 0.5f);
    }
}
