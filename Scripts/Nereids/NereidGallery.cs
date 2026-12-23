// A debug view of the carved nereids: run with --nereid-gallery (or --nereid-gallery=lamp,conch,bearer,gate) and they stand in a
// row near (40, 38) as they come from the chisel, with what they hold. --nereid-gallery-view=front|face|back|side|hands,
// --nereid-gallery-version=0..3 (the simpler versions, seen from close by). Best with --disable=vegetation,decor.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Nereids
{
    [GameFeature("nereid_gallery", 902)]
    public sealed partial class NereidGallery : Node3D, IGameFeature
    {
        GameWorld world;
        Vector3 from, to;

        public void Init(GameWorld w)
        {
            if (!Args.Has("nereid-gallery")) return;
            world = w;
            const float size = 1.7f, apart = 2.6f;
            var poses = (Args.Get("nereid-gallery", "") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(p => Enum.Parse<NereidPose>(p, true)).ToList();
            if (poses.Count == 0) poses.AddRange(Enum.GetValues<NereidPose>());
            float y = poses.Select((_, i) => w.Terrain.HeightAt(40f + i * apart, 38f)).Max() + 0.62f * size;
            int version = (int)Args.GetFloat("nereid-gallery-version", 0f);
            for (int i = 0; i < poses.Count; i++)
            {
                var c = NereidCarving.Get(poses[i], 3 + i, poses[i] == NereidPose.Bearer, 0.8f);
                if (version > 0) { var keep = c.Versions[version]; c.Versions.Clear(); c.Versions.Add(keep); }
                GD.Print($"[nereid_gallery] {poses[i]}: {string.Join(", ", c.Versions.Select(v => $"{v.I.Length / 3} ({v.Off:0.0000})"))} triangles, {c.Took} ms");
                // (she looks along -Z: at the camera, that stands north of her)
                var at = new Transform3D(Basis.Identity.Scaled(Vector3.One * size), new Vector3(40f - i * apart, y, 38f));
                AddChild(new MeshInstance3D { Mesh = c.ToMesh(size, c.C, 0), Transform = at });
                var held = new Art.MeshBuilder { Bevel = 0f };
                PalaceMeshes.Held(held, c.Figure, 3 + i);
                AddChild(new MeshInstance3D { Mesh = held.ToMesh(), Transform = at });
            }
            var mid = new Vector3(40f - (poses.Count - 1) * apart * 0.5f, y, 38f);
            float far = Mathf.Max(4.6f, poses.Count * 2.2f);
            (from, to) = Args.Get("nereid-gallery-view", "front") switch
            {
                "face" => (mid + new Vector3(0.45f, 1.05f, -1.35f), mid + new Vector3(0f, 0.98f, 0f)),
                "back" => (mid + new Vector3(-1.8f, 1f, far), mid),
                "side" => (mid + new Vector3(far, 0.6f, -0.6f), mid),
                "hands" => (mid + new Vector3(0.5f, 1f, -1.6f), mid + new Vector3(0f, 0.4f, -0.2f)),
                _ => (mid + new Vector3(poses.Count > 1 ? 0f : 2f, 0.9f, -far), mid),
            };
            w.AfterStart(() => world.Cam?.Shot(from, to));
        }

        public override void _Process(double delta) { if (world is { Mode: GameMode.Play }) world.Cam?.Shot(from, to); }
    }
}
