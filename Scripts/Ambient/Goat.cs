// The mountain goat: white and shaggy, at home on the ledges of the mountains (Cliffs.Herds puts the herds down, the
// world plan makes yards of them, AmbientFeature spawns them). Surefooted: it stands and walks on ground far steeper
// than a farm animal would (Cliffs.GoatAngle), along the slope with its nose up the hill or down it, but keeps off the
// faces of the cliffs, also on the way to where it is going. It grazes, stands on the lookout with its head up, lies
// down at night, and trots off when someone comes close; a kid keeps near its nanny and bounces along. Wild: no rope
// goes on it. Sketched in tools/blender_sketch/animals.py (scene "Goat"), meshes in AnimalMeshes.Goat.
using Godot;
using Hearthwick.World;

namespace Hearthwick.Ambient
{
    public sealed partial class Goat : Animal
    {
        /// <summary>A kid: small, buds for horns, follows its nanny (Leader).</summary>
        public bool Kid;
        public override string Kind => Kid ? "kid" : "goat";
        public override float ShowRange => 150f;
        public const float KidSize = 0.58f;
        static (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail) grown, young;
        static bool builtGrown, builtYoung;
        protected override float WalkSpeed => Kid ? 0.9f : 0.7f;
        protected override float RunSpeed => Kid ? 3.3f : 2.9f;
        protected override float FleeRadius => 3.2f;
        protected override float StrideRate => Kid ? 12f : 8f;
        protected override float LegSwing => 0.5f;
        protected override float TurnRate => 5f;
        protected override Vector3 NeckLocal => new(0, 0.12f, -0.1f);
        float graze, rest, watch, pitch;

        protected override void Build()
        {
            if (Kid) { if (!builtYoung) { young = AnimalMeshes.Goat(true); builtYoung = true; } }
            else if (!builtGrown) { grown = AnimalMeshes.Goat(false); builtGrown = true; }
            var m = Kid ? young : grown;
            Scale = Vector3.One * (Kid ? KidSize : 0.92f + (float)rnd.NextDouble() * 0.18f);
            body = new Node3D { Name = "Body", Position = new Vector3(0, AnimalMeshes.GoatBodyY, 0) };
            AddChild(body);
            body.AddChild(Part(m.Body, "BodyMesh"));
            head = new Node3D { Name = "Head", Position = new Vector3(0, 0.1f, -0.33f) };
            body.AddChild(head);
            head.AddChild(Part(m.Head, "HeadMesh"));
            tail = new Node3D { Name = "Tail", Position = new Vector3(0, 0.13f, 0.42f) };
            body.AddChild(tail);
            tail.AddChild(Part(m.Tail, "TailMesh"));
            foreach (var h in AnimalMeshes.GoatHips)
            {
                var leg = new Node3D { Name = "Leg", Position = h };
                body.AddChild(leg);
                leg.AddChild(Part(m.Leg, "LegMesh"));
                legs.Add(leg);
            }
        }

        bool Stands(float x, float z) => Cliffs.Angle(world.HF, x, z, 1f) <= Cliffs.GoatAngle;

        // surefooted: steep ground too, but not a cliff's face, and the way there has to be as good (a walk, that is: not
        // where it is first put down)
        protected override bool OkAt(P2 p)
        {
            if (!WorldLayout.Inside(p.X, p.Z, WorldLayout.EdgeMargin + 4f) || !float.IsNaN(world.HF.WaterAt(p.X, p.Z)) || !Stands(p.X, p.Z) || Caves.Caverns.Covered(p.X, p.Z)) return false;
            var from = new P2(Position.X, Position.Z);
            var d = p - from;
            float len = d.Length;
            if (len > 40f) return true;
            for (float t = 0.75f; t < len; t += 0.75f)
                if (!Stands(from.X + d.X * t / len, from.Z + d.Z * t / len)) return false;
            return true;
        }

        protected override void NextState()
        {
            pace = 1f;
            var here = new P2(Position.X, Position.Z);
            // lying down: at night, now and then by day; only where the ground is level enough to lie on
            if (rnd.NextDouble() < (Night ? 0.6 : 0.06) && Cliffs.Angle(world.HF, here.X, here.Z, 1.5f) < 22f) { LieDown(10f, Night ? 40f : 20f); return; }
            // a kid keeps near its nanny
            if (Leader != null)
            {
                var nanny = new P2(Leader.Position.X, Leader.Position.Z);
                if ((nanny - here).Length > 3f && rnd.NextDouble() < 0.8)
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (float)rnd.NextDouble() * Mathf.Tau, r = 0.8f + (float)rnd.NextDouble() * 1.2f;
                        var q = nanny + new P2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                        if (!Ok(q)) continue;
                        target = new Vector3(q.X, 0, q.Z); State = AnimalState.Walk; stateT = 0; pace = 1.8f;
                        return;
                    }
            }
            double roll = rnd.NextDouble();
            if (roll < 0.4 && PickTarget(Home, Radius) is P2 p)
            {
                target = new Vector3(p.X, 0, p.Z); State = AnimalState.Walk; stateT = 0;
                pace = Kid && rnd.NextDouble() < 0.4 ? 2.4f : 1f;   // (a kid's dash)
                return;
            }
            // nibbling at what grows between the rocks, or on the lookout with its head up
            State = roll < 0.72 ? AnimalState.Graze : AnimalState.Idle;
            stateT = 2f + (float)rnd.NextDouble() * 5f;
        }

        protected override void Animate(float dt)
        {
            base.Animate(dt);
            graze = Mathf.MoveToward(graze, State == AnimalState.Graze ? 1f : 0f, dt * 2f);
            rest = Mathf.MoveToward(rest, State == AnimalState.Rest ? 1f : 0f, dt * 1.2f);
            watch = Mathf.MoveToward(watch, State == AnimalState.Idle ? 1f : 0f, dt * 1.5f);
            Sheep.FoldLegs(legs, rest);
            float nibble = State == AnimalState.Graze ? Mathf.Sin(time * 5.5f) * 0.05f : 0f;
            head.Position = new Vector3(0, 0.1f - graze * 0.3f - rest * 0.07f + watch * 0.03f, -0.33f - graze * 0.05f);
            head.Rotation = new Vector3(-graze * 0.7f + nibble + watch * 0.12f, (watch + rest * 0.6f) * Mathf.Sin(time * 0.7f) * 0.5f, 0);
            // a walk bobs, a kid bounces
            float hop = Mathf.Abs(Mathf.Sin(phase)) * (Kid ? 0.075f : 0.028f) * Mathf.Min(speed, 1.5f);
            body.Position = new Vector3(0, Mathf.Lerp(AnimalMeshes.GoatBodyY + hop, 0.37f, rest), 0);
            tail.Rotation = new Vector3(0.25f + watch * 0.3f, 0, Mathf.Sin(time * (speed > 0.1f ? 11f : 2.5f)) * 0.35f * (1f - rest));
            // along the slope: nose up the hill or down it (from the ground under the fore and the hind feet)
            var f = Forward();
            float s = 0.27f * Scale.X;
            float fore = world.HF.Height(Position.X + f.X * s, Position.Z + f.Z * s), hind = world.HF.Height(Position.X - f.X * s, Position.Z - f.Z * s);
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(Mathf.Atan2(fore - hind, 2f * s), -0.95f, 0.95f) * (1f - rest * 0.5f), 1f - Mathf.Exp(-dt * 8f));
            Rotation = new Vector3(pitch, Yaw, 0);
        }
    }
}
