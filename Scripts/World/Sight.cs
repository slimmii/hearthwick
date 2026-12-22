// What the player sees of whoever stands somewhere: working out how a person or an animal stands is most of what one costs a
// frame, and one behind the camera or off to the side of the picture needs none of it, nor does any in a game without a
// window (a dedicated host, an agent's body). Seen is what stands in the camera's view, widened by an angle (the camera may
// turn before the next picture is taken), and what throws its shadow into it. It is the main window's camera that is asked:
// what stands in a viewport of its own (the creator's dressing room, a portrait) should not ask here.
using System;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.World
{
    public static class Sight
    {
        /// <summary>A game without a window: nobody sees anything.</summary>
        public static readonly bool Blind = DisplayServer.GetName() == "headless";
        /// <summary>How far past the picture's edges one is still seen (radians), and how far a shadow is followed over the ground (metres).</summary>
        const float Margin = 0.35f, LongShadow = 30f;

        static bool looked;                // (this frame)
        static bool everything;            // (no camera to go by)
        static Transform3D into;           // from the world to the camera's frame: -z ahead
        static Vector3 eye, shade;         // the camera's place; where the shadow of a metre's height falls
        static float shadowFar, sinH, cosH, sinV, cosV, perMetre;

        /// <summary>The world's frame begins: whoever asks first looks where the camera is now.</summary>
        public static void NewFrame() => looked = false;

        /// <summary>Is any of what stands at `at` (its feet), `radius` round and `height` tall, seen this frame, or its shadow?</summary>
        public static bool Sees(Vector3 at, float radius, float height)
        {
            if (Blind) return false;
            Look();
            if (everything) return true;
            var middle = at + new Vector3(0, height * 0.5f, 0);
            if (Within(middle, radius)) return true;
            if (shade == Vector3.Zero || middle.DistanceSquaredTo(eye) > shadowFar * shadowFar) return false;
            var tip = shade * height;
            float len = tip.Length();
            if (len > LongShadow) { tip *= LongShadow / len; len = LongShadow; }
            // (along the shadow, a step at a time)
            for (float d = radius; d < len + radius; d += radius * 1.5f)
                if (Within(at + tip * Mathf.Min(1f, d / Mathf.Max(len, 0.01f)), radius)) return true;
            return false;
        }

        /// <summary>Is any of a ball seen this frame? (For what throws no shadow.)</summary>
        public static bool Sees(Vector3 middle, float radius)
        {
            if (Blind) return false;
            Look();
            return everything || Within(middle, radius);
        }

        /// <summary>Is what flies there so near that its shadow may cross the picture, though it is out of it itself?</summary>
        public static bool Shades(Vector3 at)
        {
            if (Blind) return false;
            Look();
            return everything || shade != Vector3.Zero && at.DistanceSquaredTo(eye) < shadowFar * shadowFar;
        }

        /// <summary>How many pixels high a metre is in the window, at `at`.</summary>
        public static float Pixels(Vector3 at)
        {
            if (Blind) return 0f;
            Look();
            return perMetre / Mathf.Max(at.DistanceTo(eye), 0.1f);
        }

        /// <summary>How long what stands there may stay as it is (seconds) before anybody could tell: until something of it has moved
        /// on by a pixel, going at `speed` (its legs faster, its head and its tail even when it stands), and out of sight a
        /// tenth of a second. Then it goes on by all of the time it waited.</summary>
        public static float Patience(Vector3 at, float radius, float height, float speed) =>
            Sees(at, radius, height) ? Mathf.Min(0.1f, 1f / ((1f + 2.5f * speed) * Pixels(at))) : 0.1f;

        /// <summary>Where the camera looks this frame, worked out once.</summary>
        static void Look()
        {
            if (looked) return;
            looked = true;
            everything = true;
            perMetre = 1e6f;
            var w = GameWorld.Current;
            var cam = w?.Cam?.Camera;
            if (cam == null || !GodotObject.IsInstanceValid(cam) || !cam.IsInsideTree() || !cam.IsCurrent()) return;
            var t = cam.GlobalTransform;
            eye = t.Origin;
            if (cam.Projection != Camera3D.ProjectionType.Perspective) return;
            var size = cam.GetViewport().GetVisibleRect().Size;
            if (size.X < 1f || size.Y < 1f) return;
            float half = Mathf.DegToRad(cam.Fov) * 0.5f, aspect = size.X / size.Y, h, v;
            if (cam.KeepAspect == Camera3D.KeepAspectEnum.Height) { v = half; h = Mathf.Atan(Mathf.Tan(half) * aspect); }
            else { h = half; v = Mathf.Atan(Mathf.Tan(half) / aspect); }
            perMetre = DisplayServer.WindowGetSize().Y * 0.5f / Mathf.Tan(v);
            (sinH, cosH) = Mathf.SinCos(Mathf.Min(h + Margin, 1.55f));
            (sinV, cosV) = Mathf.SinCos(Mathf.Min(v + Margin, 1.55f));
            into = t.AffineInverse();
            shade = Vector3.Zero;
            if (w.Time?.Sun is DirectionalLight3D sun && sun.ShadowEnabled && sun.IsVisibleInTree())
            {
                shadowFar = sun.DirectionalShadowMaxDistance + LongShadow;
                var ray = -sun.GlobalTransform.Basis.Z;     // (its light goes along its -z)
                var flat = new Vector3(ray.X, 0, ray.Z);
                if (flat.LengthSquared() > 1e-8f) shade = ray.Y < -1e-3f ? flat / -ray.Y : flat.Normalized() * LongShadow;
            }
            everything = false;
        }

        /// <summary>Is a ball in the widened view?</summary>
        static bool Within(Vector3 p, float r)
        {
            var q = into * p;
            return q.Z <= r && Math.Abs(q.X) * cosH + q.Z * sinH <= r && Math.Abs(q.Y) * cosV + q.Z * sinV <= r;
        }
    }
}
