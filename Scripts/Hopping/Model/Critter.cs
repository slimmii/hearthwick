// What playing an animal is like (Hopping/HopFeature.cs): for every kind one can hop into, how fast it walks, runs and
// sprints, how high it jumps (and whether it flutters down), how steep a slope it takes, how it does in the water, where
// the camera looks from, what it says (E), what its head-down act is called (G) and whether it lies down or sits (T).
// Engine-free numbers, for a grown animal of the kind: a young one (a lamb, a piglet, a kid, a cub) is the same at its
// own scale (Scaled).
using System;
using System.Collections.Generic;

namespace Hearthwick.Hopping.Model
{
    public sealed class Critter
    {
        public string Id = "";
        /// <summary>Speeds on land (m/s): Ctrl, plain, Shift.</summary>
        public float Walk, Run, Sprint;
        /// <summary>How fast it turns toward where it is steered (rad/s).</summary>
        public float Turn = 8f;
        /// <summary>Take-off speed of a jump (m/s; it rises Jump² / 2g).</summary>
        public float Jump;
        /// <summary>A bird: holding the jump key in the air, it flaps and falls no faster than this (m/s). 0: it drops.</summary>
        public float Flutter;
        /// <summary>Its collision: a capsule this wide (radius) and tall.</summary>
        public float Radius, Height;
        /// <summary>The steepest ground it walks on (degrees). The goat's is far over a person's.</summary>
        public float Slope = 42f;
        /// <summary>In the water: water deeper than SwimDepth over the ground floats it, its origin FloatDepth under the
        /// surface (0: on it, a duck); it swims at SwimSpeed (Shift: SwimSprint).</summary>
        public float SwimDepth, FloatDepth, SwimSpeed, SwimSprint;
        /// <summary>At home on the water (ducks): it sits on the surface and swims as fast as it walks.</summary>
        public bool Waterfowl;
        /// <summary>Where the camera looks at (over its feet) and how far back it stands.</summary>
        public float Eye, Camera;
        /// <summary>T: it lies down (and gets up again).</summary>
        public bool Rests;
        /// <summary>T: it sits first, and lies down after a while (a dog).</summary>
        public bool Sits;
        /// <summary>E: it rears up on its hind legs (a bear) instead of only lifting its head.</summary>
        public bool Rears;
        /// <summary>How the farm animals take it: their flee radius times this (0: they do not mind it; a dog sends the
        /// sheep running, a bear everything).</summary>
        public float Fright;
        /// <summary>What it says (E), one picked each time. English, through Loc where shown.</summary>
        public string[] Calls = Array.Empty<string>();
        /// <summary>What the head-down act (G) is called: grazing, pecking, dabbling, rooting, sniffing.</summary>
        public string Graze = "Graze";
        /// <summary>Its name in the prompts ("Become the {0}").</summary>
        public string Name = "";

        /// <summary>The take-off speed that reaches this height (m) under this gravity.</summary>
        public static float JumpFor(float height, float gravity) => MathF.Sqrt(2f * gravity * height);

        /// <summary>How high its jump goes under this gravity.</summary>
        public float JumpHeight(float gravity) => Jump * Jump / (2f * gravity);

        /// <summary>This kind at another size (a young one): its body, its eye and its camera scale; its speeds and its
        /// jump a little (a lamb trots nearly as fast as a sheep).</summary>
        public Critter Scaled(float s)
        {
            if (MathF.Abs(s - 1f) < 1e-3f) return this;
            float k = 0.6f + 0.4f * s;
            var c = (Critter)MemberwiseClone();
            c.Radius *= s; c.Height *= s; c.Eye *= s; c.Camera = MathF.Max(2.2f, Camera * (0.45f + 0.55f * s));
            c.SwimDepth *= s; c.FloatDepth *= s;
            c.Walk *= k; c.Run *= k; c.Sprint *= k; c.Jump *= MathF.Sqrt(k);
            c.Turn /= MathF.Sqrt(k);
            c.Fright *= s;
            return c;
        }

        public const float Gravity = 18f;

        public static readonly IReadOnlyDictionary<string, Critter> All = Build();

        /// <summary>The kind (by its id: chicken, duck, sheep, cow, pig, goat, bear, dog, horse), or null.</summary>
        public static Critter Of(string id) => id != null && All.TryGetValue(id, out var c) ? c : null;

        static Dictionary<string, Critter> Build()
        {
            var d = new Dictionary<string, Critter>();
            void Add(Critter c) => d[c.Id] = c;
            Add(new Critter
            {
                Id = "chicken", Name = Loc.N("chicken"), Walk = 0.9f, Run = 2.6f, Sprint = 3.8f, Turn = 11f, Jump = JumpFor(0.5f, Gravity), Flutter = 1.3f,
                Radius = 0.13f, Height = 0.42f, Slope = 40f, SwimDepth = 0.22f, FloatDepth = 0.06f, SwimSpeed = 0.8f, SwimSprint = 1.1f,
                Eye = 0.32f, Camera = 2.6f, Fright = 0f, Graze = Loc.N("Peck"),
                Calls = new[] { Loc.N("Cluck!"), Loc.N("Bok bok!"), Loc.N("Ba-gawk!") },
            });
            Add(new Critter
            {
                Id = "duck", Name = Loc.N("duck"), Walk = 0.8f, Run = 2.0f, Sprint = 2.8f, Turn = 7f, Jump = JumpFor(0.4f, Gravity), Flutter = 1.1f,
                Radius = 0.15f, Height = 0.4f, Slope = 36f, SwimDepth = 0.14f, FloatDepth = 0f, SwimSpeed = 1.8f, SwimSprint = 3.0f, Waterfowl = true,
                Eye = 0.32f, Camera = 2.8f, Fright = 0f, Graze = Loc.N("Dabble"),
                Calls = new[] { Loc.N("Quack!"), Loc.N("Quack quack!"), Loc.N("Wak wak!") },
            });
            Add(new Critter
            {
                Id = "sheep", Name = Loc.N("sheep"), Walk = 1.2f, Run = 3.6f, Sprint = 5.0f, Turn = 7f, Jump = JumpFor(0.6f, Gravity),
                Radius = 0.32f, Height = 0.95f, Slope = 40f, SwimDepth = 0.5f, FloatDepth = 0.42f, SwimSpeed = 0.9f, SwimSprint = 1.3f,
                Eye = 0.75f, Camera = 4.0f, Rests = true, Fright = 0f, Graze = Loc.N("Graze"),
                Calls = new[] { Loc.N("Baa!"), Loc.N("Baa-aa-aa!"), Loc.N("Meh!") },
            });
            Add(new Critter
            {
                Id = "cow", Name = Loc.N("cow"), Walk = 1.1f, Run = 3.0f, Sprint = 4.4f, Turn = 4.5f, Jump = JumpFor(0.4f, Gravity),
                Radius = 0.45f, Height = 1.4f, Slope = 38f, SwimDepth = 0.9f, FloatDepth = 0.8f, SwimSpeed = 0.9f, SwimSprint = 1.2f,
                Eye = 1.25f, Camera = 5.5f, Rests = true, Fright = 0.6f, Graze = Loc.N("Graze"),
                Calls = new[] { Loc.N("Moo!"), Loc.N("Mooo!"), Loc.N("Mrrooo!") },
            });
            Add(new Critter
            {
                Id = "pig", Name = Loc.N("pig"), Walk = 1.2f, Run = 3.4f, Sprint = 4.6f, Turn = 7f, Jump = JumpFor(0.45f, Gravity),
                Radius = 0.3f, Height = 0.72f, Slope = 38f, SwimDepth = 0.45f, FloatDepth = 0.38f, SwimSpeed = 1.0f, SwimSprint = 1.4f,
                Eye = 0.6f, Camera = 3.6f, Rests = true, Fright = 0.3f, Graze = Loc.N("Root about"),
                Calls = new[] { Loc.N("Oink!"), Loc.N("Oink oink!"), Loc.N("Snort!") },
            });
            Add(new Critter
            {
                Id = "goat", Name = Loc.N("goat"), Walk = 1.4f, Run = 4.2f, Sprint = 6.0f, Turn = 9f, Jump = JumpFor(1.5f, Gravity),
                Radius = 0.28f, Height = 0.9f, Slope = 56f, SwimDepth = 0.5f, FloatDepth = 0.42f, SwimSpeed = 0.9f, SwimSprint = 1.3f,
                Eye = 0.8f, Camera = 4.2f, Rests = true, Fright = 0.3f, Graze = Loc.N("Nibble"),
                Calls = new[] { Loc.N("Meh-eh-eh!"), Loc.N("Maa!"), Loc.N("Mehh!") },
            });
            Add(new Critter
            {
                Id = "bear", Name = Loc.N("polar bear"), Walk = 1.4f, Run = 3.8f, Sprint = 5.6f, Turn = 4f, Jump = JumpFor(0.55f, Gravity),
                Radius = 0.55f, Height = 1.3f, Slope = 42f, SwimDepth = 0.8f, FloatDepth = 0.7f, SwimSpeed = 1.8f, SwimSprint = 2.8f,
                Eye = 1.1f, Camera = 5.5f, Rests = true, Rears = true, Fright = 3f, Graze = Loc.N("Sniff"),
                Calls = new[] { Loc.N("Roar!"), Loc.N("Grrrr!"), Loc.N("Huff huff!") },
            });
            Add(new Critter
            {
                Id = "dog", Name = Loc.N("dog"), Walk = 1.6f, Run = 6.5f, Sprint = 10f, Turn = 9f, Jump = JumpFor(1.05f, Gravity),
                Radius = 0.24f, Height = 0.6f, Slope = 50f, SwimDepth = 0.55f, FloatDepth = 0.4f, SwimSpeed = 2.4f, SwimSprint = 3.6f,
                Eye = 0.55f, Camera = 3.8f, Sits = true, Fright = 2.5f, Graze = Loc.N("Sniff"),
                Calls = new[] { Loc.N("Woof!"), Loc.N("Woof woof!"), Loc.N("Arf!"), Loc.N("Awoo!") },
            });
            Add(new Critter
            {
                Id = "horse", Name = Loc.N("horse"), Walk = 2.2f, Run = 9.5f, Sprint = 14f, Turn = 4f, Jump = JumpFor(1.3f, Gravity),
                Radius = 0.42f, Height = 1.6f, Slope = 46f, SwimDepth = 1.3f, FloatDepth = 1.2f, SwimSpeed = 1.6f, SwimSprint = 2.2f,
                Eye = 1.9f, Camera = 7.5f, Fright = 0.6f, Graze = Loc.N("Graze"),
                Calls = new[] { Loc.N("Neigh!"), Loc.N("Whinny!"), Loc.N("Pfrrr!") },
            });
            return d;
        }
    }
}
