// The ring beside somebody who climbs or dives: how much breath they have left. It is drawn once; from then on it is moved, and the shader
// (Shaders/breath.gdshader) is told how much of it to show.
using Godot;
using Hearthwick.Core;
using Hearthwick.Player;

namespace Hearthwick.UI
{
    public abstract partial class BreathRing : Control
    {
        const float Half = 26f;
        public GameWorld World;
        protected static readonly Color Low = new(0.96f, 0.67f, 0.22f), Out = new(0.92f, 0.33f, 0.24f);
        float shown, level = 1f, toldLevel = -1f;
        Color toldTint;
        MinimapPiece ring;
        ShaderMaterial look;

        protected abstract bool Wanted(PlayerCharacter p);
        /// <summary>What is left, 0..1.</summary>
        protected abstract float Left(PlayerCharacter p);
        /// <summary>The colour of what is left, and whether it throbs.</summary>
        protected abstract (Color Tint, bool Throbs) Shade(PlayerCharacter p, float level);
        protected abstract (Color Back, Color Rim, bool Bubble) Frame { get; }

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            look = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/breath.gdshader") };
            var (back, rim, bubble) = Frame;
            look.SetShaderParameter("back", back); look.SetShaderParameter("rim", rim); look.SetShaderParameter("bubble", bubble); look.SetShaderParameter("half_size", Half);
            AddChild(ring = new MinimapPiece
            {
                Material = look,
                Paint = ci => ci.DrawColoredPolygon(new[] { new Vector2(-Half, -Half), new Vector2(Half, -Half), new Vector2(Half, Half), new Vector2(-Half, Half) }, Colors.White,
                    new[] { Vector2.Zero, Vector2.Right, Vector2.One, Vector2.Down }),
            });
            Visible = false;
        }

        public override void _Process(double delta)
        {
            var p = World?.Player;
            bool want = p != null && World.Mode == GameMode.Play && Wanted(p);
            shown = Mathf.MoveToward(shown, want ? 1f : 0f, (float)delta * (want ? 8f : 2.5f));
            if (p != null) level = Mathf.Lerp(level, Left(p), 1f - Mathf.Exp(-(float)delta * 18f));
            bool on = shown > 0.01f;
            if (Visible != on) Visible = on;
            if (on) Place(p);
        }

        void Place(PlayerCharacter p)
        {
            var cam = World?.Cam?.Camera;
            var head = p != null ? p.GlobalPosition + Vector3.Up * (1.2f * p.Rig.Scale.Y) : default;
            bool seen = p != null && cam != null && !cam.IsPositionBehind(head);
            if (ring.Visible != seen) ring.Visible = seen;
            if (!seen) return;
            // beside them, nearer when they are far from the camera
            float dist = cam.GlobalPosition.DistanceTo(head);
            ring.Position = cam.UnprojectPosition(head) + new Vector2(Mathf.Clamp(420f / Mathf.Max(dist, 1f), 34f, 96f), -4f);
            ring.Modulate = new Color(1f, 1f, 1f, shown);
            var (tint, throbs) = Shade(p, level);
            float show = level;
            if (throbs)
            {
                tint.A *= 0.6f + 0.4f * Mathf.Sin(Time.GetTicksMsec() / 1000f * 9f);
                // (nothing left at all: the whole ring throbs, faintly)
                if (level <= 0.004f) { show = 1f; tint.A *= 0.5f; }
            }
            if (show != toldLevel) look.SetShaderParameter(Names.Of("level"), toldLevel = show);
            if (tint != toldTint) look.SetShaderParameter(Names.Of("tint"), toldTint = tint);
        }
    }
}
