// A debug view of every prop mesh: run with --prop-gallery (or --prop-gallery=<ids or prefixes, comma separated> for a close-up of a few)
// and the props are laid out in a labelled grid near (40, 45) with the camera fixed over them. --prop-gallery-lights
// also adds each prop's night light (try it with --hour=21).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;

namespace Hearthwick.Building
{
    [GameFeature("prop_gallery", 900)]
    public sealed partial class PropGallery : Node3D, IGameFeature
    {
        GameWorld world;
        bool active, few;
        Vector3 camFrom, camTo;

        public void Init(GameWorld world)
        {
            if (!Args.Has("prop-gallery")) return;
            this.world = world;
            string filter = Args.Get("prop-gallery", "") ?? "";
            var parts = filter.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var props = Model.PropInfos.All.All
                .Where(p => parts.Length == 0 || parts.Any(f => p.Id.StartsWith(f, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            if (props.Count == 0) { GD.PrintErr($"[prop_gallery] no prop matches '{filter}'"); return; }

            const float T = BuildingDims.Tile;
            few = props.Count <= 20;
            float spacing = few ? 1.4f : 4.5f, gap = few ? 0.55f : 1.5f;
            int cols = Mathf.Max(1, few ? (props.Count + (props.Count > 6 ? 1 : 0)) / (props.Count > 6 ? 2 : 1) : Mathf.CeilToInt(Mathf.Sqrt(props.Count * 0.9f)));
            int color = Args.Has("prop-gallery-color") && int.TryParse(Args.Get("prop-gallery-color", "-1"), out int cc) ? cc : -1;
            var rows = new List<List<Model.PropInfo>>();
            for (int i = 0; i < props.Count; i += cols) rows.Add(props.Skip(i).Take(cols).ToList());

            // footprint-aware cells: a row is as deep as its deepest prop, a cell as wide as its prop
            float CellW(Model.PropInfo p) => Mathf.Max(spacing, p.W * T + gap);
            float RowD(List<Model.PropInfo> r) => r.Max(p => Mathf.Max(spacing, p.D * T + gap));
            float totalD = rows.Sum(RowD);
            float maxW = rows.Max(r => r.Sum(CellW));
            // (a close-up of a few stands south of the wheat field that has grown over the full grid's spot)
            var origin = new Vector2(40f, props.Count > 20 ? 45f : 38f);
            bool lights = Args.Has("prop-gallery-lights");

            float z = origin.Y + totalD * 0.5f;  // first row at the back (+Z), the camera looks from -Z
            int vtx = 0;
            foreach (var row in rows)
            {
                float rd = RowD(row);
                z -= rd * 0.5f;
                float rowW = row.Sum(CellW);
                float x = origin.X + rowW * 0.5f;   // the camera looks along +Z, so +X is screen left: lay rows out right to left in x
                foreach (var p in row)
                {
                    float cw = CellW(p);
                    float cx = x - cw * 0.5f;
                    var b = new MeshBuilder();
                    PropMeshes.InSnow = Args.Has("prop-gallery-snow");
                    PropMeshes.Build(b, p.Id, color, 1);
                    PropMeshes.InSnow = false;
                    vtx += b.VertexCount;
                    if (few) GD.Print($"[prop_gallery] {p.Id}: {b.TriangleCount} triangles");
                    var mi = b.ToInstance(p.Id);
                    AddChild(mi);
                    float y = world.Terrain.HeightAt(cx, z);
                    mi.GlobalPosition = new Vector3(cx, y, z);
                    var label = new Label3D
                    {
                        Text = p.Id,
                        Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                        FontSize = few ? 24 : 48,
                        PixelSize = 0.006f,
                        OutlineSize = 12,
                        Modulate = Colors.White,
                        OutlineModulate = new Color(0, 0, 0, 0.85f),
                        NoDepthTest = true,
                    };
                    AddChild(label);
                    label.GlobalPosition = new Vector3(cx, y + (few ? 0.03f : 0.2f), z - p.D * T * 0.5f - (few ? 0.15f : 0.35f));
                    var l = PropMeshes.Light(p.Id);
                    if (lights && l != null)
                    {
                        var omni = new OmniLight3D { LightColor = l.Color, LightEnergy = l.Energy, OmniRange = l.Range, ShadowEnabled = false };
                        mi.AddChild(omni);
                        omni.Position = l.Offset;
                    }
                    x -= cw;
                }
                z -= rd * 0.5f;
            }
            GD.Print($"[prop_gallery] {props.Count} props, {vtx} vertices");

            // a 45 degree view from the front (-Z), far enough to frame the grid (16:9, ~75 degree fov)
            float extent = Mathf.Max(maxW / 1.7f, totalD) * 0.5f;
            float dist = props.Count == 1 ? 5.5f : extent * (props.Count > 20 ? 1.5f : 1.05f) + 2f;
            var centre = new Vector3(origin.X, world.Terrain.HeightAt(origin.X, origin.Y) + 0.6f, origin.Y - extent * (props.Count > 20 ? 0.22f : 0.12f));
            if (few) { dist = Mathf.Max(maxW * 0.42f, totalD * 0.75f) + 1.1f; centre.Y += 0.2f; centre.Z = origin.Y; }
            camTo = centre;
            camFrom = centre + (props.Count > 20 ? new Vector3(0, dist * 0.8f, -dist * 0.6f) : new Vector3(0, dist * 0.5f, -dist * 0.87f));
            active = true;
            var timer = new Timer { WaitTime = 0.5, OneShot = true, Autostart = true };
            timer.Timeout += Apply;
            AddChild(timer);
            GameWorld.Current.AfterStart(Apply);
        }

        void Apply()
        {
            if (world?.Cam == null) return;
            world.Cam.Shot(camFrom, camTo);
            if (few) foreach (var h in GetTree().Root.FindChildren("*", "Control", true, false)) if (h is UI.Hud hud) hud.ShowHud = false;
        }

        public override void _Process(double delta)
        {
            if (active && world != null && world.Mode == GameMode.Play) Apply();
        }
    }
}
