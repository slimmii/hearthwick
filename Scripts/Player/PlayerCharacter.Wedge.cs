// Wedged: held up in the air between things too steep to stand on (a gully in the rock, the gap between a cliff and the
// back of a wall). The physics sees no floor there, so without this nothing one does on one's feet would work: no jump, no
// breath back, and where the rock is not climbed (a castle stands over it) no way out at all. So who gets nowhere in the
// air for a moment has a footing (Footing): they jump as from the ground. Who keeps pushing and still does not get out
// scrambles to the nearest place with room to stand (Scramble), down rather than up: a wedge is no way up a mountain. Who is
// shut in inside a castle's hollow wall (World/Hollow.cs) gets out the same way, though they stand on the ground there.
using System;
using Godot;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Player
{
    public sealed partial class PlayerCharacter
    {
        /// <summary>Held up in the air by what is too steep to stand on.</summary>
        public bool Wedged { get; private set; }
        /// <summary>Something under the feet to jump off: the ground, or what one is wedged in.</summary>
        bool Footing => IsOnFloor() || Wedged;

        // hanging still, or (pushing, one trembles and slips to and fro) about the same place for longer: at the top of a jump
        // one is within WedgeStill for less than WedgeAfter, within WedgeLoose for less than WedgeLong
        const float WedgeStill = 0.06f, WedgeAfter = 0.35f, WedgeLoose = 0.5f, WedgeLong = 1f;
        const float WedgePush = 2.5f, WedgeKeep = 3f, ScrambleReach = 40f;
        Vector3 wedgeAt, wedgeNear, wedgeFirst;  // where one hangs now, by either measure; where the pushing began
        float wedgeFor, wedgeNearFor; // how long one has hung there
        float wedgePushed;            // how long one has pushed to get out, over several tries
        Vector3 scrambleFrom, scrambleTo;
        float scrambleT = -1f, scrambleTime;
        bool shutIn;                  // inside a wall; looked at now and then
        float shutInT;

        void Unwedge() { Wedged = false; wedgeFor = wedgeNearFor = 0f; wedgePushed = 0f; scrambleT = -1f; shutIn = false; shutInT = 0f; }

        /// <summary>After a step on land: does one hang in the air without getting anywhere?</summary>
        void WedgeStep(float dt, bool pushing)
        {
            var p = GlobalPosition;
            if ((shutInT -= dt) <= 0f) { shutInT = 0.5f; shutIn = Hollow.Holds(GameWorld.Current, p); }
            if ((IsOnFloor() || Swimming) && !shutIn) { Wedged = false; wedgeFor = wedgeNearFor = 0f; wedgePushed = 0f; return; }
            if (p.DistanceSquaredTo(wedgeAt) > WedgeStill * WedgeStill) { wedgeAt = p; wedgeFor = 0f; } else wedgeFor += dt;
            if (p.DistanceSquaredTo(wedgeNear) > WedgeLoose * WedgeLoose) { wedgeNear = p; wedgeNearFor = 0f; } else wedgeNearFor += dt;
            Wedged = shutIn || wedgeFor >= WedgeAfter || wedgeNearFor >= WedgeLong;
            // (the jumps one tries in between count too, as long as they lead nowhere)
            if (p.DistanceSquaredTo(wedgeFirst) > WedgeKeep * WedgeKeep)
            {
                wedgePushed = 0f;
                if (!Wedged) return;
                wedgeFirst = p;
            }
            else if (!Wedged && wedgePushed <= 0f) return;
            if (!pushing) return;
            wedgePushed += dt;
            if (wedgePushed < WedgePush) return;
            wedgePushed = 0f;
            if (WayOut(p) is not Vector3 to) return;
            scrambleFrom = p; scrambleTo = to; scrambleT = 0f;
            scrambleTime = Mathf.Clamp(0.45f + p.DistanceTo(to) * 0.1f, 0.5f, 2.5f);
            Velocity = Vector3.Zero;
        }

        /// <summary>On the way out of a wedge, over whatever ground lies between.</summary>
        void ScrambleStep(float dt)
        {
            scrambleT += dt / scrambleTime;
            float t = Math.Min(scrambleT, 1f), k = Mathf.SmoothStep(0f, 1f, t);
            var p = scrambleFrom.Lerp(scrambleTo, k) + Vector3.Up * (Mathf.Sin(t * Mathf.Pi) * 0.3f);
            if (t < 1f && !UnderGround(p) && GameWorld.Current?.Terrain is { } ground) p.Y = Math.Max(p.Y, ground.HeightAt(p) + 0.05f);
            var d = p - GlobalPosition;
            GlobalPosition = p;
            Velocity = Vector3.Zero;
            if (d.X * d.X + d.Z * d.Z > 1e-6f) Facing = Mathf.LerpAngle(Facing, Mathf.Atan2(-d.X, -d.Z), 1f - Mathf.Exp(-dt * 14f));
            moveSpeed = Math.Min(new Vector2(d.X, d.Z).Length() / Math.Max(dt, 1e-4f), RunSpeed);
            Immersion = 0f; Swimming = false; GliderReady = false; airJumped = false; CliffLean = 0f;
            Rig.Swimming = false; Rig.WaterLine = float.NaN; Rig.VerticalSpeed = 0f; Rig.Grounded = true; Rig.Speed = moveSpeed;
            Rig.Rotation = new Vector3(0, Facing, 0);
            rigDrop = 0f; Rig.Position = Vector3.Zero;
            if (t >= 1f) Unwedge();
        }

        static bool UnderGround(Vector3 p) => Caves.Caverns.Around(p.X, p.Y, p.Z) != null || Caves.Caverns.InHalls(p.X, p.Y, p.Z);

        /// <summary>The nearest place to stand, with room to walk on from: on the ground or on a wall's top, under the open
        /// sky (in a cave: in sight), hardly higher than here, apart metres off at least and not on the railway's track where
        /// offTrack says so. Null where there is none in reach.</summary>
        public Vector3? WayOut(Vector3 p, float apart = 0.6f, bool offTrack = false)
        {
            var w = GameWorld.Current;
            if (w?.Terrain == null) return null;
            var space = GetWorld3D().DirectSpaceState;
            bool under = UnderGround(p);
            float top = p.Y + (under ? 1f : 3f);

            // what one would stand on at (x, z): not too steep, and nothing over it
            Vector3? Floor(float x, float z)
            {
                if (!WorldLayout.Inside(x, z, WorldLayout.EdgeMargin)) return null;
                var from = new Vector3(x, top, z);
                if (under)
                {
                    if (Rays.Hit(space, p + Vector3.Up * 0.9f, from, FloorMask, out _)) return null;
                }
                else if (w.Terrain.HeightAt(from) > p.Y + 1.2f || Rays.Hit(space, from, from + Vector3.Up * 60f, FloorMask, out _)) return null;
                if (!Rays.Hit(space, from, from + Vector3.Down * 45f, FloorMask, out var hit, out var normal) || normal.Y < 0.72f || hit.Y > p.Y + 1.2f) return null;
                float water = w.Terrain.WaterAt(x, z);
                return !under && !float.IsNaN(water) && water - hit.Y > 0.5f ? null : hit;
            }

            Vector3? best = null;
            float cost = float.MaxValue;
            for (float r = apart; r <= ScrambleReach && r < cost; r += r < 6f ? 0.5f : 1f)
            {
                int n = Math.Max(8, (int)(Mathf.Tau * r / 1.2f));
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Tau * i / n;
                    if (Floor(p.X + Mathf.Cos(a) * r, p.Z + Mathf.Sin(a) * r) is not Vector3 at) continue;
                    // (a long way down costs less than the same way across, a step up more)
                    float c = r + (at.Y < p.Y ? (p.Y - at.Y) * 0.25f : (at.Y - p.Y) * 3f);
                    if (c >= cost) continue;
                    if (!under && (WorldLayout.Lost(at.X, at.Z) || offTrack && OnTrack(at))) continue;
                    var stand = at + Vector3.Up * 0.06f;
                    var q = new PhysicsShapeQueryParameters3D
                    {
                        Shape = capsule, Transform = new Transform3D(Basis.Identity, stand + Vector3.Up * 0.675f), CollisionMask = CollisionMask, Margin = 0.02f,
                        Exclude = new Godot.Collections.Array<Rid> { GetRid() },
                    };
                    if (space.IntersectShape(q, 1).Count > 0) continue;
                    // room to walk on: not another hole
                    int free = 0;
                    for (int k = 0; k < 8; k++)
                        if (Floor(at.X + Mathf.Cos(k * Mathf.Pi / 4f) * 1.1f, at.Z + Mathf.Sin(k * Mathf.Pi / 4f) * 1.1f) is Vector3 side && Math.Abs(side.Y - at.Y) < 0.9f) free++;
                    if (free < 3) continue;
                    best = stand; cost = c;
                }
            }
            return best;
        }
    }
}
