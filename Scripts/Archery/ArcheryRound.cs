// A round being shot by this player: they stand on their lane, the camera looks over their right shoulder, the mouse (or the keys one walks
// with) aims, the left button (or E, Space) held draws the bow and let go looses it. The bow sways in the hand: it comes up wild, steadies, and
// shakes once one has held it too long; the wind pushes the arrow aside. An arrow drawn all the way comes down where the cross points,
// but for the wind; one hardly drawn falls short. After every arrow of theirs the two others shoot one (Archer.cs).
using System;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Archery.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.UI;
using Hearthwick.Player;
using Hearthwick.World;

namespace Hearthwick.Archery
{
    public enum ArcheryPhase { Coming, Ready, Drawing, Flying, Ending, Over }

    public sealed partial class ArcheryRound : Node
    {
        public ArcheryFeature Feature;
        public GameWorld World;
        public ArcheryKind Kind;
        public ArcheryMatch Match;
        /// <summary>The lane the player stands on.</summary>
        public int Lane;
        public ArcheryPhase Phase { get; private set; }
        /// <summary>Goes up with every arrow that is there.</summary>
        public int Revision { get; private set; }
        /// <summary>The player's last arrow: what it was worth, where it is, when that was (s).</summary>
        public (int Worth, Vector3 At, double When)? Last { get; private set; }
        public ArrowEnd LastEnd { get; private set; }
        /// <summary>How far the bow is drawn (0..1), and how long it has been held (s).</summary>
        public float Draw => Phase == ArcheryPhase.Drawing ? ArrowFlight.Draw(held) : 0f;
        public float Held => Phase == ArcheryPhase.Drawing ? held : 0f;
        /// <summary>They pressed Esc: once more and the round is given up.</summary>
        public bool Leaving => leaveT > 0f;

        // where they aim, off straight down the lane (radians, to the left and up)
        float aimX, aimY, held, t, leaveT, fov = 60f, near;
        bool mouse, key, was, pointerWas, first = true;
        (float X, float Y) sway;
        AudioStreamPlayer3D creak;
        Vector3 camFrom;
        Basis camWas;
        static double Clock => Time.GetTicksMsec() / 1000.0;
        /// <summary>Nobody else hears a key meanwhile (GameInput.Only).</summary>
        static readonly System.Collections.Generic.HashSet<string> keys = new();

        // (an agent's game has no eye: where it aims and how long it draws is told, AimBy)
        (float X, float Y, float Hold)? told;

        PlayerCharacter P => World.Player;
        CameraDirector Cam => World.Cam;
        float LaneYaw => Feature.Spot.Yaw;
        Vector3 Way(float x, float y)
        {
            float yaw = LaneYaw + x;
            return new Vector3(-Mathf.Sin(yaw) * Mathf.Cos(y), Mathf.Sin(y), -Mathf.Cos(yaw) * Mathf.Cos(y));
        }
        int Of => Match.MyTarget;
        Vector3 Gold => Feature.FaceAt(Lane, Of);

        public override void _Ready()
        {
            var p = P;
            was = p.ControlsEnabled;
            p.ControlsEnabled = false;
            p.Velocity = Vector3.Zero;
            p.GlobalPosition = Feature.LineAt(Lane) + Vector3.Up * 0.05f;
            p.Facing = LaneYaw;
            GameInput.Only = keys;
            pointerWas = GameInput.WantsPointerLock;
            GameInput.SetPointerLock(true);
            camFrom = Cam.Camera.GlobalPosition; camWas = Cam.Camera.GlobalBasis; fov = Cam.Camera.Fov;
            Cam.Mode = CamMode.Fixed;
            Aim();
        }

        /// <summary>Straight at the gold of the target that is on.</summary>
        void Aim()
        {
            var d = Gold - Eye(0f, 0f);
            aimX = Mathf.AngleDifference(LaneYaw, Mathf.Atan2(-d.X, -d.Z));
            aimY = Mathf.Atan2(d.Y, new Vector2(d.X, d.Z).Length());
        }

        /// <summary>Over the right shoulder; farther to the side once the bow is drawn, or the head is in the way of the long look.</summary>
        Vector3 Eye(float x, float close)
        {
            var b = new Basis(Vector3.Up, LaneYaw + x);
            return P.GlobalPosition + b * new Vector3(Mathf.Lerp(0.85f, 1f, close), Mathf.Lerp(1.32f, 1.3f, close), Mathf.Lerp(1.9f, 1.75f, close));
        }

        public void End()
        {
            if (Phase == ArcheryPhase.Over) return;
            Phase = ArcheryPhase.Over;
            creak?.Stop();
            GameInput.Only = null;
            Feature.Mark(-1, 0);
            var p = P;
            p.ControlsEnabled = was;
            if (p.Rig.Pose is RigPose.Bow or RigPose.BowDraw) p.Rig.Pose = RigPose.Normal;
            p.Rig.BowTilt = 0f; p.Rig.BowEmpty = 0f;
            Cam.Camera.Fov = 60f;
            if (Cam.Mode == CamMode.Fixed)
            {
                // (from the side of the targets: right behind them is the roof of the booth)
                Cam.Mode = CamMode.Follow;
                Cam.Yaw = LaneYaw + Mathf.Pi * 0.94f;
                Cam.Pitch = 0.16f;
                Cam.Snap();
            }
            if (!pointerWas) GameInput.SetPointerLock(false);
            QueueFree();
        }

        // ---------------------------------------------------------------- the player's hands

        public override void _UnhandledInput(InputEvent e)
        {
            if (Phase == ArcheryPhase.Over) return;
            if (e is InputEventMouseMotion m)
            {
                // (the pointer being caught may count as a leap of it)
                if (Phase == ArcheryPhase.Coming) return;
                float k = Cam.Sensitivity * 0.5f * fov / 60f;
                Turn(-m.Relative.X * k, -m.Relative.Y * k);
            }
            else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } b) mouse = b.Pressed;
            else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } && Phase == ArcheryPhase.Drawing) LetDown();
        }

        /// <summary>Esc is the round's: it asks once, then gives it up (before the menu, which would open over it).</summary>
        public override void _Input(InputEvent e)
        {
            if (Phase == ArcheryPhase.Over || GameInput.Typing || e.IsEcho() || !e.IsActionPressed(Names.Of(GameInput.Cancel)) || UiRoot.Instance is { Pause.Visible: true }) return;
            GetViewport().SetInputAsHandled();
            if (leaveT > 0f || Kind == ArcheryKinds.Practice || Phase == ArcheryPhase.Ending) Feature.GiveUp();
            else leaveT = 3f;
        }

        void Turn(float x, float y) { aimX = Mathf.Clamp(aimX + x, -0.5f, 0.5f); aimY = Mathf.Clamp(aimY + y, -0.3f, 0.35f); }

        /// <summary>Aims so far off the gold (metres at the target, to the right and up) and shoots, held so long (s): an agent's arrow.</summary>
        public string AimBy(float right, float up, float hold)
        {
            if (Phase != ArcheryPhase.Ready) return "the bow is not ready yet";
            if (!Kindly()) return "the round is over";
            told = (right, up, Mathf.Clamp(hold, ArrowFlight.Least + 0.05f, ArrowFlight.Longest - 0.2f));
            Begin();
            return null;
        }
        bool Kindly() => !Match.Me.Done;

        void Begin()
        {
            Phase = ArcheryPhase.Drawing;
            held = 0f;
            creak = Feature.Creak(P.GlobalPosition + Vector3.Up * 0.8f);
        }

        /// <summary>Not now after all: the arrow stays on the string.</summary>
        void LetDown() { Phase = ArcheryPhase.Ready; held = 0f; mouse = key = false; creak?.Stop(); }

        // ---------------------------------------------------------------- every frame

        public override void _Process(double delta)
        {
            if (Phase == ArcheryPhase.Over) return;
            float dt = (float)Math.Min(delta, 0.05);
            var p = P;
            if (World.Mode != GameMode.Play || p.Fainted || p.Riding != null || p.GlobalPosition.DistanceTo(Feature.LineAt(Lane)) > 3f) { Feature.GiveUp(); return; }
            t += dt;
            leaveT = Mathf.Max(0f, leaveT - dt);
            bool typing = GameInput.Typing;
            if (!typing)
            {
                float k = 0.42f * fov / 60f * dt;
                Turn((Input.GetActionStrength(Names.Of(GameInput.Left)) - Input.GetActionStrength(Names.Of(GameInput.Right))) * k, (Input.GetActionStrength(Names.Of(GameInput.Forward)) - Input.GetActionStrength(Names.Of(GameInput.Back))) * k);
                if (GameInput.JustPressedAnyway(GameInput.Jump) || GameInput.JustPressedAnyway(GameInput.Interact)) key = true;
            }
            if (!Input.IsActionPressed(Names.Of(GameInput.Jump)) && !Input.IsActionPressed(Names.Of(GameInput.Interact)) || typing) key = false;
            bool hold = told != null ? held < told.Value.Hold : mouse || key;

            switch (Phase)
            {
                case ArcheryPhase.Coming:
                    // (what opened the page does not draw the bow)
                    if (t > 0.9f) { Phase = ArcheryPhase.Ready; first = hold; }
                    break;
                case ArcheryPhase.Ready:
                    if (!hold) first = false;
                    if (hold && !first) Begin();
                    break;
                case ArcheryPhase.Drawing:
                    held += dt;
                    if (hold && held < ArrowFlight.Longest) break;
                    if (ArrowFlight.Draw(held) < ArrowFlight.Least) LetDown(); else Loose();
                    break;
                case ArcheryPhase.Flying:
                    // (one sees it strike, and what it was worth, before the next is on the string)
                    if (Last is { } l && Clock - l.When > 0.85f && Match.Me.Arrows.Count > shot)
                    {
                        shot = Match.Me.Arrows.Count;
                        if (Match.Me.Done) { Phase = ArcheryPhase.Ending; t = 0f; }
                        else { Phase = ArcheryPhase.Ready; first = false; }
                    }
                    break;
                case ArcheryPhase.Ending:
                    if (Match.Done && t > 0.6f) { Feature.Finish(this); return; }
                    break;
            }
            TickOthers(dt);
            sway = Phase == ArcheryPhase.Drawing ? ArrowFlight.Sway(Clock % 10000.0, held, Kind.Sway) : (Mathf.Lerp(sway.X, 0f, dt * 6f), Mathf.Lerp(sway.Y, 0f, dt * 6f));

            // the archer
            p.Velocity = Vector3.Zero;
            p.Facing = LaneYaw + aimX;
            p.Rig.Pose = Phase == ArcheryPhase.Drawing ? RigPose.BowDraw : RigPose.Bow;
            p.Rig.BowTilt = aimY + sway.Y;
            if (Phase == ArcheryPhase.Flying && p.Rig.BowEmpty < 0.1f && Match.Me.Arrows.Count < ArcheryKinds.Sheaf) p.Rig.BowEmpty = 0.1f;
            Feature.Mark(Phase is ArcheryPhase.Coming or ArcheryPhase.Ready or ArcheryPhase.Drawing ? Lane : -1, Of);
            Look(dt);
        }
        int shot;
        float reach;

        /// <summary>The eye: a long look down the lane once the bow is up, and after the arrow till it is there.</summary>
        void Look(float dt)
        {
            bool close = Phase is ArcheryPhase.Drawing or ArcheryPhase.Flying;
            near = Mathf.Lerp(near, close ? 1f : 0f, 1f - Mathf.Exp(-dt * (close ? 7f : 4f)));
            int of = Phase == ArcheryPhase.Flying ? ArcheryMatch.TargetOf(Math.Max(0, shot)) : Of;
            float far = ArcherySpot.Distances[of], want = close ? 2f * Mathf.RadToDeg(Mathf.Atan((1.5f + far * 0.045f) / far)) * 1.6f : Mathf.Lerp(50f, 38f, (far - 12f) / 18f);
            fov = Mathf.Lerp(fov, want, 1f - Mathf.Exp(-dt * 6f));
            var at = Eye(aimX, near);
            // (stepping aside must not move what one aims at)
            reach = reach < 1f ? far : Mathf.Lerp(reach, far, 1f - Mathf.Exp(-dt * 5f));
            var way = Eye(aimX, 0f) + Way(aimX - sway.X, aimY + sway.Y) * (reach + 1.9f) - at;
            var b = Basis.LookingAt(way, Vector3.Up);
            float come = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(t / 0.9f, 0f, 1f));
            if (Phase == ArcheryPhase.Coming && come < 1f) { at = camFrom.Lerp(at, come); b = new Basis(camWas.GetRotationQuaternion().Slerp(b.GetRotationQuaternion(), come)); }
            Cam.Camera.GlobalTransform = new Transform3D(b, at);
            Cam.Camera.Fov = fov;
        }

        /// <summary>Where the cross points: on the face of the target that is on.</summary>
        Vector3 Point()
        {
            if (told is { } x)
            {
                // (told, not seen: the sway of the hand is the same)
                float far = ArcherySpot.Distances[Of];
                return Gold + Feature.Across * (x.X + sway.X * far) + Vector3.Up * (x.Y + sway.Y * far);
            }
            Vector3 from = Cam.Camera.GlobalPosition, way = -Cam.Camera.GlobalBasis.Z;
            float d = way.Dot(Feature.Back);
            return from + way * (d < -0.05f ? Mathf.Clamp((Gold - from).Dot(Feature.Back) / d, 1f, 90f) : 60f);
        }

        void Loose()
        {
            creak?.Stop();
            var to = Point();
            var chest = P.GlobalPosition + Vector3.Up * 0.8f;
            var from = Feature.TipOf(P.Rig, (to - chest).Normalized());
            var v = ArrowFlight.Toward(new(from.X, from.Y, from.Z), new(to.X, to.Y, to.Z)) * (ArrowFlight.Speed(ArrowFlight.Draw(held)) / ArrowFlight.Fast);
            int of = Of;
            shot = Match.Me.Arrows.Count;
            Phase = ArcheryPhase.Flying;
            held = 0f; told = null; mouse = key = false;
            P.Rig.BowEmpty = 0.9f;
            Feature.Loosed(from, new Vector3(v.X, v.Y, v.Z), Feature.Wind, end =>
            {
                if (Feature.Round != this || Phase == ArcheryPhase.Over) return;
                // (somebody else's target, or another one than was on, is no hit)
                int worth = Match.Me.Add(end.Lane == Lane && end.Of == of ? end.Off : 9f);
                LastEnd = end;
                Last = (worth, end.At, Clock);
                Revision++;
                Feature.Landed(worth);
            });
        }

        // ---------------------------------------------------------------- the others

        float otherT;
        void TickOthers(float dt)
        {
            otherT -= dt;
            for (int i = 0; i < Match.Rivals.Length; i++)
            {
                int k = i;
                var a = Feature.ArcherOf(i);
                var s = Match.Rivals[i];
                // (one after the other, after the player)
                if (a.Busy || waits[i] || otherT > 0f || s.Arrows.Count >= Match.Me.Arrows.Count) continue;
                var (x, y) = Match.Shot(i);
                waits[i] = true;
                otherT = 0.5f;
                a.Shoot(ArcheryMatch.TargetOf(s.Arrows.Count), x, y, _ =>
                {
                    waits[k] = false;
                    if (Feature.Round != this || Phase == ArcheryPhase.Over) return;
                    s.Add(MathF.Sqrt(x * x + y * y));
                    Revision++;
                });
            }
        }
        readonly bool[] waits = new bool[ArcheryKinds.Rivals.Length];
    }
}
