// Whether anyone sees a rig: posing the joints is most of what a rig costs a frame, and a rig behind the camera, off to
// the side of the picture, hidden, or in a game with no window (a dedicated host, an agent's body) needs none of it.
// The test is the camera's frustum widened by an angle (the camera may turn before the next frame) and a radius (the
// figure itself), for the figure and for its shadow on the ground (the sun's, as far as shadows are drawn). Only the
// main window's camera is asked: a rig in a viewport of its own (the creator's dressing room) is always posed.
using System;
using Godot;

namespace Hearthwick.Characters
{
    public sealed partial class CharacterRig
    {
        /// <summary>No window: nobody sees any rig.</summary>
        public static readonly bool Headless = DisplayServer.GetName() == "headless";
        /// <summary>How far round the picture's edge a rig still counts as seen (radians), and how big a figure is for it
        /// (metres, at Scale 1).</summary>
        const float SeenMargin = 0.35f, SeenRadius = 1.6f;
        /// <summary>The longest shadow looked at (metres), and how far from the camera shadows are drawn at all.</summary>
        const float ShadowCap = 30f, ShadowFar = 140f;

        /// <summary>True while the joints were left as they were (unseen): the next pose goes straight to its place.</summary>
        bool unposed = true;
        int eyesShown;

        static ulong viewFrame = ulong.MaxValue;
        static Viewport viewOf;
        static bool viewAll;
        static Transform3D viewInv;
        static Vector3 viewAt, shadowPerM;
        static float cosH, sinH, cosV, sinV;

        /// <summary>Does anyone see this rig (standing at `at`) this frame?</summary>
        bool Seen(Vector3 at)
        {
            float sc = Scale.Y;
            return InSight(this, at, SeenRadius * sc, 1.35f * sc);
        }

        /// <summary>Does anyone see a figure standing at `at` (its feet), about `radius` round and `height` tall, or its
        /// shadow, this frame? False in a game with no window and for a node that is hidden; true for one in a viewport
        /// of its own. (Horses ask too.)</summary>
        public static bool InSight(Node3D n, Vector3 at, float radius, float height)
        {
            if (Headless) return false;
            if (!n.IsVisibleInTree()) return false;
            var vp = n.GetViewport();
            ulong f = Engine.GetProcessFrames();
            if (f != viewFrame || vp != viewOf) LookThrough(vp, f);
            if (viewAll) return true;
            var c = at + new Vector3(0, height * 0.5f, 0);
            if (InView(c, radius)) return true;
            // the shadow: from the feet to where the top falls on the ground
            if (shadowPerM == Vector3.Zero || c.DistanceSquaredTo(viewAt) > ShadowFar * ShadowFar) return false;
            var tip = shadowPerM * height;
            if (tip.LengthSquared() > ShadowCap * ShadowCap) tip = tip.Normalized() * ShadowCap;
            return InView(at + tip * 0.5f, radius) || InView(at + tip, radius);
        }

        /// <summary>The camera of this frame, once per frame: its inverse and the planes of its widened frustum.</summary>
        static void LookThrough(Viewport vp, ulong frame)
        {
            viewFrame = frame;
            viewOf = vp;
            viewAll = true;
            if (vp == null || vp != vp.GetTree()?.Root) return;
            var cam = vp.GetCamera3D();
            if (cam == null || cam.Projection != Camera3D.ProjectionType.Perspective) return;
            var size = vp.GetVisibleRect().Size;
            if (size.X < 1f || size.Y < 1f) return;
            float aspect = size.X / size.Y, half = Mathf.DegToRad(cam.Fov) * 0.5f;
            float h, v;
            if (cam.KeepAspect == Camera3D.KeepAspectEnum.Height) { v = half; h = Mathf.Atan(Mathf.Tan(half) * aspect); }
            else { h = half; v = Mathf.Atan(Mathf.Tan(half) / aspect); }
            h = Math.Min(h + SeenMargin, 1.55f); v = Math.Min(v + SeenMargin, 1.55f);
            (sinH, cosH) = Mathf.SinCos(h);
            (sinV, cosV) = Mathf.SinCos(v);
            var t = cam.GlobalTransform;
            viewInv = t.AffineInverse();
            viewAt = t.Origin;
            // which way the sun's shadows fall, per metre of height
            shadowPerM = Vector3.Zero;
            var sun = Hearthwick.Core.GameWorld.Current?.Time?.Sun;
            if (sun != null && sun.ShadowEnabled && sun.IsVisibleInTree())
            {
                var down = -sun.GlobalTransform.Basis.Z;   // the light travels along -Z
                var flat = new Vector3(down.X, 0, down.Z);
                if (flat.LengthSquared() > 1e-8f)
                    shadowPerM = down.Y < -1e-3f ? flat / -down.Y : flat.Normalized() * ShadowCap;
                if (shadowPerM.LengthSquared() > ShadowCap * ShadowCap) shadowPerM = shadowPerM.Normalized() * ShadowCap;
            }
            viewAll = false;
        }

        /// <summary>Is a ball of radius r at p inside the widened frustum (in front, within the sides)?</summary>
        static bool InView(Vector3 p, float r)
        {
            var q = viewInv * p;   // camera space: -z ahead
            if (q.Z > r) return false;
            if (Math.Abs(q.X) * cosH + q.Z * sinH > r) return false;
            if (Math.Abs(q.Y) * cosV + q.Z * sinV > r) return false;
            return true;
        }
    }
}
