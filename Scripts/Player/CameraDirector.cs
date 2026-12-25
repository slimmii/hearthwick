// The one camera of the world and its modes:
//   Follow  - third person behind a target (the player or a ridden horse): right-drag / mouse-look orbits, the wheel
//             zooms, Q / Z turn; it pulls in front of walls and drifts back behind the target while it moves;
//   Orbit   - around a point (build mode, the title screen's slow turn);
//   Creator - a close framing of the player for the character creator;
//   Fixed   - wherever a script / MCP put it.
// Yaw is the camera's angle around the target: 0 puts the camera south (+z) of the target looking north (-z).
using System;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;

namespace Hearthwick.Player
{
    public enum CamMode { Follow, Orbit, Creator, Fixed }

    public sealed partial class CameraDirector : Node3D
    {
        public Camera3D Camera { get; private set; }
        public CamMode Mode = CamMode.Follow;
        public Node3D Target;
        public float TargetHeight = 1.25f;
        public float Yaw, Pitch = 0.32f, Distance = 6.5f;
        public float MinDistance = 2.2f, MaxDistance = 16f;
        /// <summary>Metres the follow camera stands further back than Distance (eased in and out by whoever sets it: the
        /// paraglider, to get its wing in the picture).</summary>
        public float Pull;
        /// <summary>How far right of the window's middle the orbit camera has what it looks at (interface units): build and plot
        /// mode have a page down the left, and the lot stands in the middle of what it leaves free (UI/ModeFrame.cs).</summary>
        public float Aside;
        public Vector3 OrbitCenter;
        public float OrbitSpin;          // rad/s for the title screen
        public bool MouseLook;           // captured-pointer mouse look (else right-drag)
        public float Sensitivity = 0.005f;
        public bool AutoAlign = true;
        public Vector2 OrbitPanLimit = new(1e6f, 1e6f);
        public float OrbitMinPitch = 0.25f, OrbitMaxPitch = 1.45f;
        /// <summary>How far below the target the follow camera may swing (negative pitch: looking up at it). A diver's
        /// camera goes further down, to look up at the surface (Diving/DivingFeature.cs).</summary>
        public float LowPitch = -0.35f;

        Vector3 smoothPivot;
        float smoothDist;
        double lastManual = -10;
        bool dragging;
        bool snap = true;

        public override void _Ready()
        {
            Camera = new Camera3D { Name = "Camera", Fov = 60f, Far = 3200f, Near = 0.08f, Current = true };   // (far: the mountains show from the valley)
            AddChild(Camera);
            var cfg = new ConfigFile();
            if (DisplayServer.GetName() != "headless" && cfg.Load(SettingsFile) == Error.Ok) MouseLook = (bool)cfg.GetValue("game", "mouse_look", false);
        }

        const string SettingsFile = "user://settings.cfg";

        /// <summary>The player's choice of how the mouse turns the view, kept (the pause menu's Settings).</summary>
        public void ChooseMouseLook(bool on)
        {
            MouseLook = on;
            var cfg = new ConfigFile();
            cfg.Load(SettingsFile);
            cfg.SetValue("game", "mouse_look", on);
            cfg.Save(SettingsFile);
        }

        public void Snap() => snap = true;

        public Vector3 Forward => new(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
        public Vector3 Right => new(Mathf.Cos(Yaw), 0, -Mathf.Sin(Yaw));

        static Vector3 Offset(float yaw, float pitch) => new(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(yaw) * Mathf.Cos(pitch));

        public override void _UnhandledInput(InputEvent e)
        {
            if (Mode == CamMode.Fixed || Mode == CamMode.Creator) return;
            if (e is InputEventMouseButton mb)
            {
                if (mb.ButtonIndex == MouseButton.Right || (Mode == CamMode.Orbit && mb.ButtonIndex == MouseButton.Middle))
                {
                    dragging = mb.Pressed;
                    if (!MouseLook) GameInput.SetPointerLock(false);
                }
                if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelUp) Zoom(-1f * Math.Max(mb.Factor, 0.2f));
                if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelDown) Zoom(1f * Math.Max(mb.Factor, 0.2f));
            }
            else if (e is InputEventMouseMotion mm && (dragging || (MouseLook && Mode == CamMode.Follow)))
            {
                Yaw -= mm.Relative.X * Sensitivity;
                Pitch = Mathf.Clamp(Pitch + mm.Relative.Y * Sensitivity, Mode == CamMode.Orbit ? OrbitMinPitch : LowPitch, Mode == CamMode.Orbit ? OrbitMaxPitch : 1.2f);
                lastManual = Time.GetTicksMsec() / 1000.0;
            }
        }

        void Zoom(float steps)
        {
            Distance = Mathf.Clamp(Distance * (1f + 0.12f * steps), MinDistance, MaxDistance);
            lastManual = Time.GetTicksMsec() / 1000.0;
        }

        public override void _Process(double delta)
        {
            float dt = (float)Math.Min(delta, 0.05);
            if (Mode == CamMode.Fixed) { if (unseen != null && IsInstanceValid(unseen)) unseen.Visible = true; unseen = null; return; }
            // keys typed into a text field are not for the camera
            bool typing = GameInput.Typing;
            if ((Mode == CamMode.Follow || Mode == CamMode.Orbit) && !typing)
            {
                float turn = (Input.IsActionPressed(Names.Of(GameInput.CamRight)) ? 1 : 0) - (Input.IsActionPressed(Names.Of(GameInput.CamLeft)) ? 1 : 0);
                if (turn != 0) { Yaw -= turn * dt * 2.0f; lastManual = Time.GetTicksMsec() / 1000.0; }
            }
            switch (Mode)
            {
                case CamMode.Follow: Follow(dt); break;
                case CamMode.Orbit: Orbit(dt); break;
                case CamMode.Creator: CreatorView(dt); break;
            }
            Camera.HOffset = Mode == CamMode.Orbit && Aside != 0f
                ? -Aside * 2f * smoothDist * Mathf.Tan(Mathf.DegToRad(Camera.Fov) * 0.5f) / Mathf.Max(1f, GetViewport().GetVisibleRect().Size.Y) : 0f;
            snap = false;
            // in a tight spot (a drowned tower, a narrow cave) it comes so close that it would be inside the player's head:
            // then one looks out of their eyes, and they are not drawn
            var close = Mode == CamMode.Follow && Target is PlayerCharacter me && IsInstanceValid(me) && smoothDist < (unseen != null ? 1.35f : 1.1f) ? me.Rig : null;
            if (close == unseen) return;
            if (unseen != null && IsInstanceValid(unseen)) unseen.Visible = true;
            unseen = close;
            if (unseen != null) unseen.Visible = false;
        }

        CharacterRig unseen;

        void Follow(float dt)
        {
            if (Target == null || !IsInstanceValid(Target)) return;
            var pivot = Target.GlobalPosition + Vector3.Up * TargetHeight;
            // drift behind the target's heading while it moves and nobody touched the camera lately
            if (AutoAlign && Target is IHeading h && h.MoveSpeed > 1.0f && Time.GetTicksMsec() / 1000.0 - lastManual > 2.5)
            {
                float want = h.Heading;   // yaw that puts the camera behind
                Yaw = Mathf.LerpAngle(Yaw, want, 1f - Mathf.Exp(-dt * 0.9f * Mathf.Clamp(h.MoveSpeed / 6f, 0.3f, 1.5f)));
            }
            float k = snap ? 1f : 1f - Mathf.Exp(-dt * 12f);
            smoothPivot = smoothPivot.Lerp(pivot, k);
            float far = Distance + Pull;
            if (snap) smoothDist = far;
            var dir = Offset(Yaw, Pitch);
            float dist = far;
            // pull in front of walls and hills
            if (World.Rays.Hit(GetWorld3D().DirectSpaceState, smoothPivot, smoothPivot + dir * (far + 0.3f), World.Terrain.LayerWorld | World.Terrain.LayerBuilding | World.Terrain.LayerCurtain, out var wall))
            {
                // (with their back right against it, still on this side of it: in the rock of the mine there is nothing to see)
                float to = wall.DistanceTo(smoothPivot);
                dist = Mathf.Clamp(to - 0.35f, Mathf.Clamp(to * 0.5f, 0.05f, 0.6f), far);
            }
            smoothDist = dist < smoothDist ? dist : Mathf.Lerp(smoothDist, dist, 1f - Mathf.Exp(-dt * 4f));
            var pos = smoothPivot + dir * smoothDist;
            // never below the ground (but in a cave, or riding the mine's lift), and on the same side of the water's surface as the one it follows:
            // over it looking at a swimmer, under it with a diver
            if (Target is not PlayerCharacter { Carried: not null } && GameWorld.Current?.Terrain is World.Terrain terrain && Caves.Caverns.At(pos.X, pos.Y, pos.Z, 0.5f) == null)
            {
                float g = terrain.HeightAt(pos) + 0.4f;
                float water = terrain.WaterAt(pos.X, pos.Z);
                float atPivot = terrain.WaterAt(smoothPivot.X, smoothPivot.Z);
                bool under = !float.IsNaN(atPivot) && smoothPivot.Y < atPivot - 0.2f;
                if (under)
                {
                    float top = (float.IsNaN(water) ? atPivot : water) - 0.3f;
                    if (pos.Y > top) pos.Y = top;
                    if (pos.Y < g) pos.Y = Math.Min(g, top);
                }
                else
                {
                    if (!float.IsNaN(water)) g = Math.Max(g, water + 0.35f);
                    if (pos.Y < g) pos.Y = g;
                }
            }
            Camera.GlobalPosition = pos;
            Camera.LookAt(smoothPivot, Vector3.Up);
        }

        void Orbit(float dt)
        {
            Yaw += OrbitSpin * dt;
            if (Mode == CamMode.Orbit && OrbitPanLimit.X < 1e5f && !GameInput.Typing)
            {
                var move = Vector2.Zero;
                if (Input.IsActionPressed(Names.Of(GameInput.Forward))) move.Y -= 1;
                if (Input.IsActionPressed(Names.Of(GameInput.Back))) move.Y += 1;
                if (Input.IsActionPressed(Names.Of(GameInput.Left))) move.X -= 1;
                if (Input.IsActionPressed(Names.Of(GameInput.Right))) move.X += 1;
                if (move != Vector2.Zero)
                {
                    var m = (Forward * -move.Y + Right * move.X) * dt * Distance * 0.8f;
                    OrbitPan += new Vector2(m.X, m.Z);
                    OrbitPan = new Vector2(Mathf.Clamp(OrbitPan.X, -OrbitPanLimit.X, OrbitPanLimit.X), Mathf.Clamp(OrbitPan.Y, -OrbitPanLimit.Y, OrbitPanLimit.Y));
                }
            }
            var c = OrbitCenter + new Vector3(OrbitPan.X, 0, OrbitPan.Y);
            float k = snap ? 1f : 1f - Mathf.Exp(-dt * 10f);
            smoothPivot = smoothPivot.Lerp(c, k);
            if (snap) smoothDist = Distance;
            smoothDist = Mathf.Lerp(smoothDist, Distance, k);
            Camera.GlobalPosition = smoothPivot + Offset(Yaw, Pitch) * smoothDist;
            Camera.LookAt(smoothPivot, Vector3.Up);
        }

        public Vector2 OrbitPan;

        void CreatorView(float dt)
        {
            if (Target == null) return;
            var t = Target.GlobalTransform;
            // in front of the character, a little to its left so the UI fits on the other side
            var fwd = -t.Basis.Z.Normalized();
            var right = t.Basis.X.Normalized();
            var look = t.Origin + Vector3.Up * 0.78f + right * 0.42f;
            var pos = t.Origin + fwd * 3.0f + Vector3.Up * 1.05f + right * 0.45f;
            float k = snap ? 1f : 1f - Mathf.Exp(-dt * 6f);
            Camera.GlobalPosition = Camera.GlobalPosition.Lerp(pos, k);
            smoothPivot = smoothPivot.Lerp(look, k);
            Camera.LookAt(smoothPivot, Vector3.Up);
        }

        /// <summary>Puts the camera at a position looking at a point (Fixed mode).</summary>
        public void Shot(Vector3 from, Vector3 to)
        {
            Mode = CamMode.Fixed;
            Camera.GlobalPosition = from;
            Camera.LookAt(to, Vector3.Up);
        }

        /// <summary>A ray from the camera through a viewport pixel.</summary>
        public (Vector3 Origin, Vector3 Dir) Ray(Vector2 pixel) => (Camera.ProjectRayOrigin(pixel), Camera.ProjectRayNormal(pixel));
    }

    /// <summary>Something the follow camera can drift behind.</summary>
    public interface IHeading
    {
        /// <summary>The camera yaw that sits behind it.</summary>
        float Heading { get; }
        float MoveSpeed { get; }
    }
}
