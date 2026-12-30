// The chasms of the caves (Model/Cave.cs: Chasm, laid out by CaveLayout.AddChasm): a pit across a long room, pillars of
// rock standing up out of it, and a grotto beyond. One jumps from the ledge to the first pillar, pillar to pillar, and on
// to the far ledge; the pillars' tops are frosted and a little cluster of crystals glows on the side of each, so they are
// seen in the dark (CavesFeature.Decor).
//
// Whoever falls in (down past Chasm.FallLine under the ledges) blacks out before they hit the bottom, and comes to lying
// outside the cave's mouth: the screen goes dark (a StormVeil tinted black), they are carried out (CaveFallPhase.Out),
// and get up again. Like the storm's, the fall is each player's own: the others see them lie at the mouth. Getting to
// the grotto beyond is the deed `leap`, falling in `tumble`.
using System.Linq;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Journal;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Caves
{
    public enum CaveFallPhase { None, Falling, Out, Waking }

    public sealed partial class CavesFeature
    {
        /// <summary>The dark comes down over this long while they fall, stays, then lifts while they get up.</summary>
        const float DarkTime = 0.85f, OutTime = 1.1f, WakeTime = 3.2f;

        StormVeil dark;
        float fallT;
        Cave fellIn;
        Horse fellWith;

        public CaveFallPhase FallPhase { get; private set; }
        /// <summary>How many times the player fell into a chasm (this session).</summary>
        public int Falls { get; private set; }

        /// <summary>A step of the chasms: has the player fallen in, the dark, the waking up; got across.</summary>
        void ChasmTick(float dt)
        {
            if (dark == null && UiRoot.Instance != null)
            {
                dark = new StormVeil { Name = "CaveVeil", Tint = new Color(0.01f, 0.012f, 0.02f) };
                UiRoot.Instance.AddScreen(dark);
            }
            var p = world.Player;
            var at = (p.Riding ?? (Node3D)p).GlobalPosition;
            switch (FallPhase)
            {
                case CaveFallPhase.None:
                    if (world.Mode == GameMode.Play && !p.Fainted && FallenInto(at) is Cave c) StartFall(c);
                    // over the chasm: in the grotto beyond it
                    else if (PlayerCave is Cave pc && pc.RoomAt(at.X, at.Y, at.Z) is int ri && ri >= 0 && pc.Rooms[ri].Kind == RoomKind.Hoard)
                        world.Feature<JournalFeature>()?.Deed("leap");
                    break;
                case CaveFallPhase.Falling:
                    fallT += dt;
                    if (fallT >= DarkTime) CarryOut();
                    break;
                case CaveFallPhase.Out:
                    fallT += dt;
                    if (fallT >= OutTime) { FallPhase = CaveFallPhase.Waking; fallT = 0f; }
                    break;
                case CaveFallPhase.Waking:
                    fallT += dt;
                    if (fallT >= WakeTime * 0.4f && p.Fainted) WakeOutside();
                    if (fallT >= WakeTime) { FallPhase = CaveFallPhase.None; fallT = 0f; }
                    break;
            }
            float black = FallPhase switch
            {
                CaveFallPhase.Falling => Mathf.SmoothStep(0.05f, 1f, fallT / DarkTime),
                CaveFallPhase.Out => 1f,
                CaveFallPhase.Waking => 1f - Mathf.SmoothStep(0.05f, 0.75f, fallT / WakeTime),
                _ => 0f,
            };
            if (dark != null) dark.White = black;
        }

        /// <summary>The cave whose chasm (x, y, z) has fallen into (down past its fall line), or null.</summary>
        public static Cave FallenInto(Vector3 at)
        {
            if (Caverns.Around(at.X, at.Y, at.Z) is not Cave c) return null;
            var r = c.PitAt(at.X, at.Z, 0.5f);
            return r != null && at.Y < r.Floor - Chasm.FallLine ? c : null;
        }

        /// <summary>Into the pit: the dark comes down (off the horse; whatever they lead runs off).</summary>
        void StartFall(Cave c)
        {
            var p = world.Player;
            fellWith = p.Riding as Horse;
            if (fellWith != null) world.Feature<HorsesFeature>()?.Dismount();
            if (p.Riding is Carriages.Carriage) world.Feature<Carriages.CarriagesFeature>()?.GetOut();
            if (world.Feature<HerdingFeature>() is HerdingFeature herding)
                foreach (var a in herding.Led.ToList()) herding.Release(a, slipped: true, quiet: true);
            fellIn = c;
            Falls++;
            FallPhase = CaveFallPhase.Falling; fallT = 0f;
        }

        /// <summary>In the dark: they lie outside the mouth, the cave behind them.</summary>
        void CarryOut()
        {
            var p = world.Player;
            var c = fellIn;
            var spot = world.Terrain.OnGround(c.Outside.X, c.Outside.Z);
            // (facing out of the cave: yaw y faces (-sin y, -cos y); lying, the head is toward the mouth)
            float face = Mathf.Atan2(c.Dir.X, c.Dir.Z);
            p.Teleport(spot + Vector3.Up * 0.1f, face);
            p.Faint();
            p.Rest();
            // (out of the dark at once, the lantern put out)
            under = 0f; world.Time.Underground = 0f;
            lanternOn = 0f; lantern.Visible = false;
            world.Cam.Yaw = face + Mathf.Pi * 0.8f;
            world.Cam.Pitch = 0.45f;
            world.Cam.Snap();
            FallPhase = CaveFallPhase.Out; fallT = 0f;
        }

        void WakeOutside()
        {
            var p = world.Player;
            p.WakeUp();
            world.Toast(Loc.F("You come to outside {0}, stiff and sore. Something big and furry must have carried you out of the chasm...", fellIn?.Name ?? Loc.T("the cave")));
            if (fellWith != null) world.Feature<HorsesFeature>()?.Bring(fellWith);
            fellWith = null;
            world.Feature<JournalFeature>()?.Deed("tumble");
        }
    }
}
