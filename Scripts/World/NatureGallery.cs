// A debug view of the wild plants: run with --nature-gallery (or --nature-gallery=<ids or prefixes, comma separated>
// for a close-up of a few) and every vegetation kind (far versions of the trees included) stands in a labelled grid
// near (40, 38), in its first tint, with the camera fixed over it. Best with --disable=vegetation,decor so nothing
// else grows there.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.World
{
    [GameFeature("nature_gallery", 901)]
    public sealed partial class NatureGallery : Node3D, IGameFeature
    {
        GameWorld world;
        bool active;
        Vector3 camFrom, camTo;

        public void Init(GameWorld world)
        {
            if (!Args.Has("nature-gallery")) return;
            this.world = world;
            string filter = Args.Get("nature-gallery", "") ?? "";
            var parts = filter.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var kinds = Vegetation.GalleryKinds().Where(k => parts.Length == 0 || parts.Any(f => k.Id.StartsWith(f, StringComparison.OrdinalIgnoreCase))).ToList();
            if (kinds.Count == 0) { GD.PrintErr($"[nature_gallery] no kind matches '{filter}'"); return; }

            float Size(Mesh m) { var a = m.GetAabb(); return Mathf.Max(a.Size.X, a.Size.Z); }
            // big things at the back, small ones in front
            kinds = kinds.OrderByDescending(k => k.Mesh.GetAabb().Size.Y > 2.5f).ThenByDescending(k => Size(k.Mesh) > 1.2f).ToList();
            var rows = new List<List<(string Id, Mesh Mesh, Color? Tint)>>();
            foreach (var g in kinds.GroupBy(k => k.Mesh.GetAabb().Size.Y > 2.5f ? 0 : Size(k.Mesh) > 1.2f ? 1 : 2)) rows.Add(g.ToList());
            var origin = new Vector2(40f, 38f);
            float z = origin.Y + rows.Count * 2.5f, maxW = 0, depth = 0;
            int tris = 0;
            foreach (var row in rows)
            {
                float cell = row.Max(k => Size(k.Mesh)) + 0.9f;
                float w = cell * row.Count;
                maxW = Mathf.Max(maxW, w);
                z -= cell * 0.5f;
                float x = origin.X + w * 0.5f - cell * 0.5f;   // the camera looks along +Z, so +X is screen left
                foreach (var (id, mesh, tint) in row)
                {
                    float y = world.Terrain.HeightAt(x, z);
                    var t = tint ?? Colors.White;
                    var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = 1 };
                    mm.SetInstanceTransform(0, new Transform3D(Basis.Identity, new Vector3(x, y, z)));
                    mm.SetInstanceCustomData(0, new Color(t.R, t.G, t.B, tint != null ? 1f : 0f));
                    AddChild(new MultiMeshInstance3D { Multimesh = mm, Name = id });
                    for (int s = 0; s < mesh.GetSurfaceCount(); s++) tris += ((int[])mesh.SurfaceGetArrays(s)[(int)Mesh.ArrayType.Index]).Length / 3;
                    var label = new Label3D
                    {
                        Text = id, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 40, PixelSize = 0.006f, OutlineSize = 12,
                        Modulate = Colors.White, OutlineModulate = new Color(0, 0, 0, 0.85f), NoDepthTest = true,
                    };
                    AddChild(label);
                    label.GlobalPosition = new Vector3(x, y + 0.15f, z - cell * 0.5f);
                    GD.Print($"[nature_gallery] {id}: {((int[])mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Index]).Length / 3} triangles");
                    x -= cell;
                }
                z -= cell * 0.5f + 0.6f;
                depth += cell + 0.6f;
            }
            GD.Print($"[nature_gallery] {kinds.Count} kinds, {tris} triangles");

            float extent = Mathf.Max(maxW / 1.7f, depth) * 0.5f;
            float dist = extent * 1.15f + 3f;
            var centre = new Vector3(origin.X, world.Terrain.HeightAt(origin.X, origin.Y) + (rows.Count > 1 ? 1.2f : 0.5f), origin.Y + rows.Count * 2.5f - depth * 0.5f);
            camTo = centre;
            camFrom = centre + new Vector3(0, dist * Args.GetFloat("nature-gallery-pitch", 0.55f), -dist * 0.8f);
            active = true;
            GameWorld.Current.AfterStart(Apply);
        }

        void Apply()
        {
            if (world?.Cam == null) return;
            world.Cam.Shot(camFrom, camTo);
        }

        public override void _Process(double delta)
        {
            if (active && world != null && world.Mode == GameMode.Play) Apply();
        }
    }
}
