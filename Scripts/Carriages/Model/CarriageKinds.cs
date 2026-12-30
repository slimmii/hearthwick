// The carriages one can buy (engine-free): what they cost, how large they are, where one sits, how fast a horse gets on with
// one. A carriage's own frame: the ground under its rear axle's middle is the origin (a gig has only that one), x to its
// right, z backward: it looks along -z, as everything does. What turns with the horse, the axle in front with the shafts, has
// a frame of its own round the front axle (Towing.cs). The meshes (Carriages/CarriageMeshes*.cs, sketched in
// tools/blender_sketch/carriage.py) are built to these sizes. Seat 0 is the driver's, on the box.
using System.Collections.Generic;
using Hearthwick.Core;

namespace Hearthwick.Carriages.Model
{
    /// <summary>A place to sit: the seat's top where the hips are, the way one looks (yaw), how far it runs on in front of them.</summary>
    public readonly record struct CarriageSeat(float X, float Y, float Z, float Yaw, float Reach);

    public sealed class CarriageKind
    {
        /// <summary>From the front axle to the middle of the horse between the shafts.</summary>
        public const float Reach = 2.35f;

        public string Id;
        /// <summary>Its name, the same with "the" before it, and what it is like (English, Loc.N).</summary>
        public string Name, The, About;
        public int Price;
        /// <summary>From the front axle to the rear one (0: it has two wheels).</summary>
        public float Base;
        /// <summary>The wheels: how high, and how far from the middle, in front and behind.</summary>
        public float WheelF, WheelR, TrackF, TrackR;
        /// <summary>What bumps into things: from z Front to z Back, so far to either side, so high.</summary>
        public float Front, Back, Half, Top;
        /// <summary>How fast the horse goes with it (m/s): at a trot, and as fast as it can.</summary>
        public float Cruise, Fast;
        public CarriageSeat[] Seats;
        /// <summary>The lamps on it.</summary>
        public (float X, float Y, float Z)[] Lamps;

        public bool TwoWheels => Base <= 0f;
        /// <summary>From its origin to where the horse stands before it, going straight.</summary>
        public float ToHorse => Base + Reach;
    }

    public static class CarriageKinds
    {
        const float Pi = 3.14159265f;
        public const string Gig = "gig", Wagon = "wagon", Landau = "landau";

        public static readonly CarriageKind[] All =
        {
            new()
            {
                Id = Gig, Name = Loc.N("Pony gig"), The = Loc.N("the pony gig"), Price = 1500,
                About = Loc.N("Light and quick, on two tall wheels. For two: you, and somebody you like."),
                WheelF = 0.66f, WheelR = 0.66f, TrackF = 0.76f, TrackR = 0.76f, Front = -0.95f, Back = 0.95f, Half = 0.82f, Top = 1.6f, Cruise = 7.5f, Fast = 11.5f,
                Seats = [new(-0.29f, 1.235f, 0.06f, 0f, 0.25f), new(0.29f, 1.235f, 0.06f, 0f, 0.25f)],
                Lamps = [(-0.7f, 1.2f, -0.56f), (0.7f, 1.2f, -0.56f)],
            },
            new()
            {
                Id = Wagon, Name = Loc.N("Hay wagon"), The = Loc.N("the hay wagon"), Price = 4000,
                About = Loc.N("Broad and sturdy, with bales of straw to sit on. Six go along, legs dangling."),
                Base = 2.25f, WheelF = 0.42f, WheelR = 0.58f, TrackF = 0.8f, TrackR = 0.86f, Front = -3.1f, Back = 0.95f, Half = 0.92f, Top = 1.6f, Cruise = 5.8f, Fast = 8.5f,
                Seats =
                [
                    new(-0.34f, 1.46f, -2.21f, 0f, 0.24f), new(0.34f, 1.46f, -2.21f, 0f, 0.24f),
                    new(-0.52f, 1.35f, -1.17f, -Pi / 2f, 0.22f), new(0.52f, 1.35f, -1.17f, Pi / 2f, 0.22f), new(-0.52f, 1.35f, -0.11f, -Pi / 2f, 0.22f), new(0.52f, 1.35f, -0.11f, Pi / 2f, 0.22f),
                ],
                Lamps = [(0.56f, 1.93f, 1.02f)],
            },
            new()
            {
                Id = Landau, Name = Loc.N("Landau"), The = Loc.N("the landau"), Price = 12000,
                About = Loc.N("The finest there is: springs, buttoned seats face to face, gilt scrolls and two brass lamps. For six."),
                Base = 2.15f, WheelF = 0.42f, WheelR = 0.6f, TrackF = 0.76f, TrackR = 0.84f, Front = -3.0f, Back = 1.2f, Half = 0.92f, Top = 1.6f, Cruise = 7f, Fast = 10.5f,
                Seats =
                [
                    new(-0.3f, 1.46f, -2.07f, 0f, 0.24f), new(0.3f, 1.46f, -2.07f, 0f, 0.24f),
                    new(-0.28f, 1.265f, 0.25f, 0f, 0.27f), new(0.28f, 1.265f, 0.25f, 0f, 0.27f), new(-0.28f, 1.265f, -1.35f, Pi, 0.27f), new(0.28f, 1.265f, -1.35f, Pi, 0.27f),
                ],
                Lamps = [(-0.74f, 1.7f, -1.64f), (0.74f, 1.7f, -1.64f)],
            },
        };

        public static CarriageKind Get(string id)
        {
            foreach (var k in All) if (k.Id == id) return k;
            return null;
        }

        /// <summary>The paints: a name (English, Loc.N) and a colour.</summary>
        public static readonly (string Name, string Hex)[] Paints =
        {
            (Loc.N("Sea green"), "#3f8f8a"), (Loc.N("Barn red"), "#b5503c"), (Loc.N("Royal blue"), "#4f6bd8"), (Loc.N("Forest green"), "#4f7d46"),
            (Loc.N("Plum"), "#8a5a94"), (Loc.N("Honey"), "#dd9a3a"), (Loc.N("Rose"), "#d9778c"), (Loc.N("Slate"), "#4c5566"),
        };
    }
}
