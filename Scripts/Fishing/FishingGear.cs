// What one sees of someone fishing: the rod in their hand, the line, the float on the water, the fish coming out of the
// water into their hands and going back in. Driven by an AnglerState, which is all there is to know about it: the local
// player's comes from FishingFeature's state machine, another player's from their PlayerState (Net/Shared/Protocol.cs), so
// every game draws the same from the same few numbers. The gear is not parented to the rig (a rig rebuilds its limbs when
// the look changes): it is placed from the hand every frame.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Player;

namespace Hearthwick.Fishing
{
    /// <summary>How far along a catch is. Cast: the float flies out. Wait: it floats. Nibble: a fish is at it (do not
    /// pull yet). Bite: it went under (pull!). Hooked: hauling the fish in. Show: holding it up. Release: back it goes.</summary>
    public enum FishPhase : byte { None, Cast, Wait, Nibble, Bite, Hooked, Show, Release }

    public struct AnglerState
    {
        public FishPhase Phase;
        /// <summary>Where the float is (the water's surface is looked up).</summary>
        public float FloatX, FloatZ;
        /// <summary>The fish at the float or on the line (FishKey.Code; 0 none), its kind and length.</summary>
        public int FishCode;
        public FishSpecies Species;
        public float Cm;
    }

    public sealed partial class FishingGear : Node3D
    {
        /// <summary>How long the float flies, the fish fights (then flies into the hands), and flies back.</summary>
        public const float CastTime = 0.8f, WindUp = 0.3f, HookThrash = 0.95f, HookedTime = 1.55f, ReleaseTime = 0.75f;
        /// <summary>The float rides this high on the water (its middle).</summary>
        const float FloatLift = 0.05f;

        MeshInstance3D rod, bobber, fish, lineNode;
        ImmediateMesh line;
        Label3D bang;
        int rodLevel = -1;
        FishSpecies fishKind;

        public AnglerState State;
        /// <summary>Seconds in the current phase.</summary>
        public float T { get; private set; }
        float clock, dip, dipTo, dipT, bend, thrashIn, bangT;
        /// <summary>A kept fish on its way into the bag (0..1), and how long it is drawn.</summary>
        const float StowTime = 0.6f;
        float stow = 1f, stowLen = 0.4f;
        bool splashed;
        readonly Random rnd = new();
        static StandardMaterial3D lineMat;

        public FishingGear()
        {
            Name = "FishingGear";
            rod = new MeshInstance3D { Name = "Rod", Visible = false };
            bobber = new MeshInstance3D { Name = "Float", Mesh = FishMeshes.Bobber(), Visible = false };
            fish = new MeshInstance3D { Name = "Fish", Visible = false };
            line = new ImmediateMesh();
            lineMat ??= new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Palette.Hex("#f6f1df"), CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };
            lineNode = new MeshInstance3D { Name = "Line", Mesh = line, MaterialOverride = lineMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            // (the float going under is the moment: an exclamation mark over it)
            bang = new Label3D
            {
                Name = "Bang", Text = "!", FontSize = 96, PixelSize = 0.006f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true,
                Modulate = Palette.Hex("#ffe14d"), OutlineModulate = Palette.Hex("#4a2f20"), OutlineSize = 22, Visible = false,
            };
            AddChild(rod); AddChild(bobber); AddChild(fish); AddChild(lineNode); AddChild(bang);
        }

        /// <summary>The float dips: a nibble (shallow, and up again) or the bite (under, and it stays there).</summary>
        public void Dip(bool bite)
        {
            dipTo = bite ? 0.15f : 0.045f;
            dipT = bite ? 99f : 0.22f;
        }

        public Vector3 FloatPoint(GameWorld w)
        {
            float y = FishSchool.Surface(w.HF, State.FloatX, State.FloatZ);
            return new Vector3(State.FloatX, float.IsNaN(y) ? 0f : y, State.FloatZ);
        }

        /// <summary>One frame: takes the state, moves the gear and tells the rig what its hands hold.</summary>
        public void Drive(GameWorld w, CharacterRig rig, in AnglerState s, float dt)
        {
            var was = State.Phase;
            State = s;
            if (s.Phase != was)
            {
                T = 0f; splashed = false; thrashIn = 0f;
                if (s.Phase == FishPhase.Bite) { Dip(true); bangT = 0f; }
                else if (s.Phase is FishPhase.Wait or FishPhase.Nibble && was == FishPhase.Bite) { dipTo = 0f; dipT = 0f; }
                else if (s.Phase is not (FishPhase.Wait or FishPhase.Nibble or FishPhase.Bite)) { dipTo = 0f; dipT = 0f; }
            }
            T += dt; clock += dt;
            var fx = w.Feature<WaterFx>();
            var phase = s.Phase;
            if (phase == FishPhase.None || rig == null || !IsInstanceValid(rig))
            {
                rod.Visible = bobber.Visible = lineNode.Visible = bang.Visible = false;
                if (phase == FishPhase.None && was == FishPhase.Show) stow = 0f;
                fish.Visible = (stow += dt / StowTime) < 1f && fishKind != null && rig != null && IsInstanceValid(rig);
                if (fish.Visible)
                {
                    // kept: up out of the hands and down behind a shoulder, into the bag
                    float u = Smooth(stow), ry = rig.GlobalRotation.Y, size = rig.Scale.Y;
                    var ahead = new Vector3(-Mathf.Sin(ry), 0, -Mathf.Cos(ry));
                    var from = rig.GlobalPosition + (Vector3.Up * 0.8f + ahead * 0.35f) * size;
                    var into = rig.GlobalPosition + (Vector3.Up * 0.6f - ahead * 0.2f) * size;
                    fish.GlobalTransform = new Transform3D(new Basis(Vector3.Up, ry + Mathf.Pi * 0.5f + u * 2f).Scaled(Vector3.One * stowLen * Mathf.Lerp(1f, 0.25f, u)),
                        from.Lerp(into, u) + Vector3.Up * Mathf.Sin(u * Mathf.Pi) * 0.75f * size);
                }
                // (only the rod's holds: a snowball in the arms is Snowmen's)
                if (rig != null && IsInstanceValid(rig) && rig.Hold is RigHold.Rod or RigHold.RodBack or RigHold.RodPull or RigHold.Show) rig.Hold = RigHold.None;
                return;
            }
            // ---- the hands
            rig.Hold = phase switch
            {
                FishPhase.Cast => T < WindUp ? RigHold.RodBack : RigHold.Rod,
                FishPhase.Hooked => T < HookedTime - 0.25f ? RigHold.RodPull : RigHold.Show,
                FishPhase.Show => RigHold.Show,
                FishPhase.Release => T < 0.3f ? RigHold.Show : RigHold.None,
                _ => RigHold.Rod,
            };
            float yaw = rig.GlobalRotation.Y;
            var fwd = new Vector3(-Mathf.Sin(yaw), 0, -Mathf.Cos(yaw));
            var right = fwd.Cross(Vector3.Up);
            var water = FloatPoint(w);
            // a dip eases down and (a nibble) comes up again
            if (dipT > 0f) { dipT -= dt; if (dipT <= 0f) dipTo = 0f; }
            dip = Mathf.Lerp(dip, dipTo, 1f - Mathf.Exp(-dt * (dipTo > dip ? 22f : 9f)));

            // ---- the rod: in the right hand, out over the water; swung back to cast; hauled up with a fish on
            bool rodOut = phase is FishPhase.Cast or FishPhase.Wait or FishPhase.Nibble or FishPhase.Bite || (phase == FishPhase.Hooked && T < HookedTime - 0.25f);
            float pitch = 0.85f + Mathf.Sin(clock * 1.3f) * 0.02f, bendTo = 0f;
            if (phase == FishPhase.Cast)
            {
                // back over the shoulder, then forward with a snap
                float u = T / WindUp;
                pitch = u < 1f ? Mathf.Lerp(0.85f, 2.3f, Smooth(u)) : Mathf.Lerp(2.3f, 0.85f, Smooth((T - WindUp) / 0.22f)) - 0.25f * Mathf.Sin(Mathf.Clamp((T - WindUp) / 0.4f, 0f, 1f) * Mathf.Pi);
            }
            else if (phase == FishPhase.Bite) { pitch = 0.8f; bendTo = 0.25f; }
            else if (phase == FishPhase.Hooked) { pitch = 1.3f + Mathf.Sin(clock * 15f) * 0.05f; bendTo = 0.85f + Mathf.Sin(clock * 11f) * 0.08f; }
            bend = Mathf.Lerp(bend, bendTo, 1f - Mathf.Exp(-dt * 12f));
            var hand = rig.HandPosition(1);
            var dir = fwd * Mathf.Cos(pitch) + Vector3.Up * Mathf.Sin(pitch);
            var rodXf = new Transform3D(new Basis(right, dir, right.Cross(dir)), hand);
            int level = Math.Clamp(Mathf.RoundToInt(bend / FishMeshes.BendStep), 0, FishMeshes.BendLevels - 1);
            if (level != rodLevel) { rodLevel = level; rod.Mesh = FishMeshes.Rod(level); }
            rod.Visible = rodOut;
            rod.GlobalTransform = rodXf;
            var tip = rodXf * FishMeshes.RodTip(level * FishMeshes.BendStep);

            // ---- the float
            var floatAt = water + Vector3.Up * (FloatLift - dip + Mathf.Sin(clock * 2.1f) * 0.012f);
            bool floating = phase is FishPhase.Wait or FishPhase.Nibble or FishPhase.Bite || (phase == FishPhase.Hooked && T < HookThrash);
            if (phase == FishPhase.Cast)
            {
                // it flies out in an arc once the rod snaps forward
                float u = Mathf.Clamp((T - WindUp) / (CastTime - WindUp), 0f, 1f);
                floatAt = u <= 0f ? tip : tip.Lerp(water + Vector3.Up * FloatLift, u) + Vector3.Up * Mathf.Sin(u * Mathf.Pi) * (0.9f + tip.DistanceTo(water) * 0.12f);
                floating = true;
                if (u >= 1f && !splashed) { splashed = true; fx?.Ripple(water, 0.08f, 0.7f, 1.1f, 0.6f); fx?.Flick(water, 3, 0.5f); }
            }
            else if (phase == FishPhase.Hooked && T < HookThrash)
            {
                // the fish fights: the float is dragged about, the water flies
                floatAt += new Vector3(Mathf.Sin(clock * 9f), 0, Mathf.Cos(clock * 7.3f)) * 0.22f - Vector3.Up * 0.06f;
                thrashIn -= dt;
                if (thrashIn <= 0f) { thrashIn = 0.16f; fx?.Flick(new Vector3(floatAt.X, water.Y, floatAt.Z), 2, 0.7f); fx?.Ripple(new Vector3(floatAt.X, water.Y, floatAt.Z), 0.1f, 0.8f, 0.9f, 0.5f); }
            }
            bobber.Visible = floating && !float.IsNaN(FishSchool.Surface(w.HF, s.FloatX, s.FloatZ));
            if (bobber.Visible) bobber.GlobalTransform = new Transform3D(new Basis(Vector3.Right, Mathf.Sin(clock * 1.7f) * 0.1f + dip * 1.5f), floatAt);
            bang.Visible = phase == FishPhase.Bite;
            if (bang.Visible)
            {
                bangT += dt;
                float pop = 1f + 0.5f * Mathf.Exp(-bangT * 9f) + 0.06f * Mathf.Sin(bangT * 14f);
                bang.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * pop), water + Vector3.Up * (0.75f + 0.05f * Mathf.Sin(bangT * 9f)));
            }

            // ---- the fish out of the water: flying into the hands, held up, flying back
            Vector3 hands = (rig.HandPosition(-1) + rig.HandPosition(1)) * 0.5f + Vector3.Up * 0.07f + fwd * 0.05f;
            bool showFish = false; Vector3 fishAt = hands; float spin = 0f, wriggle = Mathf.Sin(clock * 13f);
            if (phase == FishPhase.Hooked && T >= HookThrash)
            {
                float u = Smooth((T - HookThrash) / (HookedTime - HookThrash));
                fishAt = water.Lerp(hands, u) + Vector3.Up * Mathf.Sin(u * Mathf.Pi) * 1.1f;
                spin = (1f - u) * 5f; showFish = true;
                if (!splashed) { splashed = true; fx?.Splash(water, 0.45f); }
            }
            else if (phase == FishPhase.Show) showFish = true;
            else if (phase == FishPhase.Release)
            {
                float u = Mathf.Clamp(T / ReleaseTime, 0f, 1f);
                fishAt = hands.Lerp(water, u) + Vector3.Up * Mathf.Sin(u * Mathf.Pi) * 1.0f;
                spin = u * 4f; showFish = u < 1f;
                if (u >= 1f && !splashed) { splashed = true; fx?.Splash(water, 0.4f); }
            }
            fish.Visible = showFish && s.Species != null;
            if (fish.Visible)
            {
                if (fishKind != s.Species) { fishKind = s.Species; fish.Mesh = FishMeshes.Fish(s.Species); }
                float len = stowLen = FishMeshes.ShowLen(s.Cm);
                // side on to whoever holds it (its nose to their left, so the camera behind them sees its flank), wriggling
                var held = new Basis(Vector3.Up, yaw + Mathf.Pi * 0.5f + wriggle * 0.14f + spin) * new Basis(Vector3.Forward, wriggle * 0.1f + spin * 0.7f);
                fish.GlobalTransform = new Transform3D(held.Scaled(Vector3.One * len), fishAt);
            }

            // ---- the line: from the rod's tip to the float, slack while waiting and taut with a fish on
            bool lined = rodOut && (bobber.Visible || phase == FishPhase.Hooked);
            lineNode.Visible = lined;
            if (lined)
            {
                var end = phase == FishPhase.Hooked && T >= HookThrash ? fishAt : floatAt + Vector3.Up * 0.02f;
                float sag = phase switch { FishPhase.Hooked => 0f, FishPhase.Bite => 0.03f, FishPhase.Cast => 0.05f, _ => 0.16f } * tip.DistanceTo(end);
                DrawLine(w, tip, end, sag);
            }
        }

        static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        /// <summary>A thin ribbon turned toward the camera, hanging between two points.</summary>
        void DrawLine(GameWorld w, Vector3 a, Vector3 b, float sag)
        {
            lineNode.GlobalTransform = Transform3D.Identity;
            line.ClearSurfaces();
            var cam = GetViewport()?.GetCamera3D();
            var eye = cam != null ? cam.GlobalPosition : a + Vector3.Back * 5f;
            const int n = 10;
            line.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                var p = a.Lerp(b, u) - Vector3.Up * sag * 4f * u * (1f - u);
                var along = (b - a).Normalized();
                var side = along.Cross(eye - p);
                side = side.LengthSquared() > 1e-8f ? side.Normalized() : Vector3.Right;
                // (a little wider far from the eye, so it does not vanish to less than a pixel)
                float hw = Mathf.Max(0.006f, p.DistanceTo(eye) * 0.0011f);
                line.SurfaceSetNormal(Vector3.Up); line.SurfaceAddVertex(p - side * hw);
                line.SurfaceSetNormal(Vector3.Up); line.SurfaceAddVertex(p + side * hw);
            }
            line.SurfaceEnd();
        }
    }
}
