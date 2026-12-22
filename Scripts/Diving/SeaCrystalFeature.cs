// The Crystal of the Sea, lying in a giant clam on the shelf off the coast (where: Model/CrystalSpot.cs, from the seed).
// One swims out, dives, and takes it with E: it goes into the bag (Bag/), for good. Every player finds their own: it
// lies there for whoever does not have it in their bag, so nothing about it is sent, and nothing but the bag saved.
//
// To be found, it glints: motes of light drift up from it through the water, and over it the surface twinkles, seen
// from a boat or a swim away, the more so at night, when the crystal glows. With the crystal gone (into the bag of this
// game's player) the clam shuts.
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Diving.Model;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Diving
{
    [GameFeature("sea_crystal", 336)]
    public sealed partial class SeaCrystalFeature : Node3D, IGameFeature
    {
        /// <summary>Motes rising from the crystal, and twinkles on the surface over it (within Over metres).</summary>
        const int Rising = 26, Twinkles = 18, Burst = 24;
        const float Over = 2.2f;
        /// <summary>Nothing of it is drawn further off than this.</summary>
        const float Sight = 130f;
        /// <summary>The crystal's light: out in front of it and over it, so the shell behind it does not outshine it.</summary>
        static readonly Vector3 LightAt = SeaCrystalMeshes.CrystalAt + new Vector3(0f, 0.75f, -0.75f);

        GameWorld world;
        Node3D clam, upper;
        Pickup pickup;
        OmniLight3D light;
        Swarm motes;
        float clock, gape = SeaCrystalMeshes.Open, burst = -1f;
        bool motesShown;

        public CrystalSpot Spot { get; private set; }

        public void Init(GameWorld w)
        {
            world = w;
            Spot = CrystalSpot.Get(w.HF);
            if (Spot == null) { GD.PrintErr("[sea_crystal] no place for the crystal in this sea"); return; }

            clam = new Node3D { Name = "Clam" };
            AddChild(clam);
            // (lying on the seabed as it slopes, sunk in a little)
            const float e = 0.8f;
            float dx = w.HF.Height(Spot.At.X + e, Spot.At.Z) - w.HF.Height(Spot.At.X - e, Spot.At.Z), dz = w.HF.Height(Spot.At.X, Spot.At.Z + e) - w.HF.Height(Spot.At.X, Spot.At.Z - e);
            var up = new Vector3(-dx, 2f * e, -dz).Normalized();
            var fwd = new Vector3(-Mathf.Sin(Spot.Yaw), 0f, -Mathf.Cos(Spot.Yaw));
            fwd = (fwd - up * fwd.Dot(up)).Normalized();
            clam.Transform = new Transform3D(new Basis(fwd.Cross(up), up, -fwd), new Vector3(Spot.At.X, Spot.Ground - 0.04f, Spot.At.Z));
            clam.AddChild(SeaCrystalMeshes.NewLower());
            upper = new Node3D { Name = "Hinge", Position = SeaCrystalMeshes.Hinge };
            upper.AddChild(SeaCrystalMeshes.NewUpper());
            clam.AddChild(upper);
            var body = new StaticBody3D { CollisionLayer = Terrain.LayerProp, CollisionMask = 0 };
            body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.55f, Height = 0.34f }, Position = new Vector3(0f, 0.17f, -0.05f) });
            clam.AddChild(body);

            pickup = new Pickup { Name = "Crystal", Item = BagItems.SeaCrystal, Prompt = Loc.N("Take the crystal"), Position = SeaCrystalMeshes.CrystalAt, Taken = Found, Reach = 3.2f };   // (a diver does not stop on a coin)
            pickup.Model = SeaCrystalMeshes.NewCrystal();
            pickup.AddChild(pickup.Model);
            clam.AddChild(pickup);
            w.Interactables.Add(pickup);

            light = new OmniLight3D { LightColor = Palette.Hex("#6ff0ee"), OmniRange = 5.5f, ShadowEnabled = false, Position = LightAt, DistanceFadeEnabled = true, DistanceFadeBegin = 50f, DistanceFadeLength = 15f };
            clam.AddChild(light);

            var b = new MeshBuilder();
            Vector3 tip = new(0, 1f, 0), tail = new(0, -1f, 0);
            Vector3[] ring = { new(0.45f, 0, 0), new(0, 0, 0.45f), new(-0.45f, 0, 0), new(0, 0, -0.45f) };
            for (int i = 0; i < 4; i++) { b.Triangle(tip, ring[i], ring[(i + 1) % 4], Colors.White); b.Triangle(tail, ring[(i + 1) % 4], ring[i], Colors.White); }
            motes = new Swarm("CrystalMotes", b.ToMesh(), new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/sparkle.gdshader"), RenderPriority = 2 }, Rising + Twinkles + Burst);
            AddChild(motes.Node);
            motes.Node.Visible = false;
        }

        bool Mine => world.Feature<BagFeature>()?.Has(BagItems.SeaCrystal) ?? false;

        void Found()
        {
            burst = 0f;
            world.Feature<JournalFeature>()?.Deed("sea_crystal");
        }

        public void Tick(double delta)
        {
            if (Spot == null) return;
            float dt = (float)delta;
            clock += dt;
            pickup.Here = !Mine;
            var cam = world.Cam?.Camera;
            bool near = cam != null && new Vector2(cam.GlobalPosition.X - Spot.At.X, cam.GlobalPosition.Z - Spot.At.Z).LengthSquared() < Sight * Sight;
            clam.Visible = near;
            bool lit = near && (pickup.Here || pickup.Flying || burst >= 0f);
            motes.Node.Visible = lit;
            light.Visible = near && (pickup.Here || pickup.Flying);
            if (!near) return;

            // the clam: gaping and breathing a little, shut once the crystal is out of it
            float want = pickup.Here || pickup.Flying ? SeaCrystalMeshes.Open + 0.05f * Mathf.Sin(clock * 0.9f) : 0.14f + 0.03f * Mathf.Sin(clock * 0.7f);
            gape = Mathf.Lerp(gape, want, 1f - Mathf.Exp(-dt * 1.6f));
            upper.Rotation = new Vector3(gape, 0f, 0f);

            if (!pickup.Flying)
            {
                pickup.Model.Position = Vector3.Up * (0.05f + 0.03f * Mathf.Sin(clock * 1.3f));
                pickup.Model.Rotation = new Vector3(0f, clock * 0.5f, 0f);
            }
            else light.GlobalPosition = pickup.Model.GlobalPosition + Vector3.Up * 0.2f;
            if (pickup.Here) light.Position = LightAt;
            light.LightEnergy = Mathf.Lerp(0.12f, 0.75f, world.Time.Night) * (0.85f + 0.15f * Mathf.Sin(clock * 1.7f));
            float shine = (0.8f + 0.2f * Mathf.Sin(clock * 1.7f)) * Mathf.Lerp(1f, 1.5f, world.Time.Night);
            SeaCrystalMeshes.Glow.SetShaderParameter(Names.Of("emission"), new Color(0.05f, 0.3f, 0.36f) * shine);
            if (burst >= 0f) { burst += dt / 1.6f; if (burst > 1f) burst = -1f; }
            if (lit) Motes(cam.GlobalPosition);
        }

        /// <summary>A mote's fixed chance k of its n-th life.</summary>
        static float H(int i, int n, int k) => Faceted.H(i * 131 + n * 7, 6000 + k);

        /// <summary>The motes, each a function of the clock: the ones that rise from the crystal, the twinkles on the
        /// surface, and the burst when it is taken.</summary>
        void Motes(Vector3 eye)
        {
            float night = world.Time.Night;
            Color cool = Palette.Hex("#8ff5f0"), warm = Palette.Hex("#f2fff6");
            var from = clam.ToGlobal(SeaCrystalMeshes.CrystalAt) + Vector3.Up * 0.25f;
            bool here = pickup.Here;
            // (drawn larger from far off, so a glint stays a glint)
            float Far(Vector3 p) => Mathf.Clamp(p.DistanceTo(eye) / 11f, 1f, 8f);
            for (int i = 0; i < Rising; i++)
            {
                if (!here) { motes.Hide(i); continue; }
                float life = 4.5f + 4f * Faceted.H(i, 6100), t = clock / life + Faceted.H(i, 6101);
                int n = (int)t;
                float f = t - n, a = H(i, n, 0) * Mathf.Tau + f * 3.5f * (i % 2 == 0 ? 1f : -1f), r = 0.12f + (0.15f + 0.5f * H(i, n, 1)) * f;
                var p = from + new Vector3(Mathf.Cos(a) * r, f * (2.5f + 4.5f * H(i, n, 2)), Mathf.Sin(a) * r);
                float alpha = Mathf.Sin(Mathf.Pi * f) * (0.75f + 0.25f * Mathf.Sin(clock * 9f + i * 1.7f));
                Put(i, p, (0.012f + 0.016f * H(i, n, 3)) * Far(p), cool.Lerp(warm, H(i, n, 4)), p.Y < Spot.Surface - 0.1f ? alpha : 0f);
            }
            for (int k = 0; k < Twinkles; k++)
            {
                int i = Rising + k;
                if (!here) { motes.Hide(i); continue; }
                float t = clock / (1.1f + 1.3f * Faceted.H(k, 6110)) + Faceted.H(k, 6111);
                int n = (int)t;
                float f = t - n, a = H(i, n, 0) * Mathf.Tau, r = Over * Mathf.Sqrt(H(i, n, 1));
                var p = new Vector3(Spot.At.X + Mathf.Cos(a) * r, Spot.Surface + 0.12f + 0.9f * H(i, n, 3) * f, Spot.At.Z + Mathf.Sin(a) * r);
                float flash = Mathf.Pow(Mathf.Sin(Mathf.Pi * f), 3f);
                Put(i, p, (0.03f + 0.03f * H(i, n, 2)) * flash * Far(p) * Mathf.Lerp(1f, 1.3f, night), warm.Lerp(cool, 0.4f + 0.6f * night), flash);
            }
            for (int k = 0; k < Burst; k++)
            {
                int i = Rising + Twinkles + k;
                if (burst < 0f) { motes.Hide(i); continue; }
                float a = k * 2.39996f, y = Mathf.Lerp(-0.2f, 1f, Faceted.H(k, 6120)), q = 1f - Mathf.Pow(1f - burst, 3f);
                var dir = new Vector3(Mathf.Cos(a), y, Mathf.Sin(a)).Normalized();
                Put(i, from + dir * q * (0.6f + 0.9f * Faceted.H(k, 6121)) + Vector3.Up * 0.5f * burst, 0.03f * (1f - 0.6f * burst), cool.Lerp(warm, Faceted.H(k, 6122)), 1f - burst * burst);
            }
            motes.Commit();
        }

        void Put(int i, Vector3 at, float size, Color c, float alpha)
        {
            if (alpha < 0.01f || size < 0.0005f) { motes.Hide(i); return; }
            motes.Set(i, new Transform3D(new Basis(Vector3.Up, clock * 2f + i).Scaled(new Vector3(size, size * 1.6f, size)), at), new Color(c, alpha), default);
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("crystal_state", "The Crystal of the Sea (for tests): where it lies in this world, how deep, on what seabed, the beach nearest to it, " +
                "and whether the player has it. go: 'above' floats the player on the surface over it, 'beside' puts them under water next to it, " +
                "facing it, with a full breath, 'beach' stands them on the beach nearest to it, facing the water.", S.Object(
                    ("go", S.Str("where to put the player", "above", "beside", "beach"))), async (c, a) =>
                {
                    if (Spot == null) return McpToolResult.Json(new JsonObject { ["found"] = false });
                    var w = c.W;
                    var p = w.Player;
                    string go = a.Str("go", "");
                    var fwd = new Vector3(-Mathf.Sin(Spot.Yaw), 0f, -Mathf.Cos(Spot.Yaw));
                    if (go != "")
                    {
                        float yaw = Spot.Yaw + Mathf.Pi;   // (facing into the open clam)
                        var at = new Vector3(Spot.At.X, Spot.Surface - PlayerCharacter.FloatDepth, Spot.At.Z) + fwd * 1.9f;
                        if (go == "beside") at.Y = Spot.Ground + 0.9f;
                        if (go == "beach") { at = w.Terrain.OnGround(Spot.Beach.X, Spot.Beach.Z) + Vector3.Up * 0.1f; yaw = Beach.FacingWater(w.HF, Spot.Beach); }
                        p.Teleport(at, yaw);
                        p.Rest();
                        w.Cam.Yaw = yaw;
                        w.Cam.Pitch = 0.3f;
                        w.Cam.Snap();
                        await c.Frames(4);
                        if (go == "beside")
                        {
                            GameInput.Hold(GameInput.Walk, 0.1);
                            await c.Frames(3);
                        }
                    }
                    var g = p.GlobalPosition;
                    return McpToolResult.Json(new JsonObject
                    {
                        ["found"] = true, ["at"] = McpCtx.V3(new Vector3(Spot.At.X, Spot.Ground, Spot.At.Z)), ["depth"] = Math.Round(Spot.Depth, 1), ["sea_floor"] = Spot.Floor.ToString(),
                        ["beach"] = new JsonArray(Math.Round(Spot.Beach.X, 1), Math.Round(Spot.Beach.Z, 1)), ["in_bag"] = Mine, ["there"] = pickup.Here, ["gape_deg"] = Math.Round(Mathf.RadToDeg(gape)),
                        ["distance"] = Math.Round(g.DistanceTo(pickup.GlobalPosition), 1), ["position"] = McpCtx.V3(g), ["diving"] = p.Diving, ["air"] = Math.Round(p.Air, 2),
                    });
                }, mutates: true);
        }
    }
}
