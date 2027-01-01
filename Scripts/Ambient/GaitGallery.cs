// A debug view of how everybody walks and runs: run with --gait-gallery=<who@speed[,who@speed...]> and each goes on a
// treadmill of its own (planks a metre apart run by under its feet as fast as it goes, so a foot that slides over the
// ground shows), side on to the camera, the first on the left.
//   who: horse, ridden (a horse with a rider), person, cow, sheep, pig, piglet, goat, kid, dog, pup, chicken, bear, cub
//   speed: metres a second, or several with > between them ("horse@0>2.2>5.2>9.5>14>0"), each held for
//          --gait-gallery-hold=S seconds (3), for the changes from one gait to the next
//   what else it does, after a colon: dog:sit, cow:rest, sheep:graze, bear:call, dog:swim, dog:air; it does it every other
//          --gait-gallery-hold seconds. Which look, after a #: cow#2 (or --gait-gallery-look=N for all); horse#99: the noble steed, #98: the prize horse
//   --gait-gallery-view=side|34|front|back|top  (default side), -zoom=k, -focus=y
//   --gait-gallery-turn=deg                     (going round a bend: so many degrees a second)
//   --gait-gallery-quit=S                       (ends the game after S seconds)
// Films it frame by frame with Godot's movie writer: tools/gait_film.sh. Best with --disable=vegetation,decor,ambient,dogs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Hopping;
using Hearthwick.Horses;
using Hearthwick.World;

namespace Hearthwick.Ambient
{
    [GameFeature("gait_gallery", 903)]
    public sealed partial class GaitGallery : Node3D, IGameFeature
    {
        sealed class Lane
        {
            public string Who, Act = "";
            public int Look;
            public float[] Speeds;
            public float Length, At, V;
            public Vector3 Place;
            public Action<Lane, float> Step;
            public MultiMeshInstance3D Planks;
        }

        GameWorld world;
        readonly List<Lane> lanes = new();
        Vector3 camFrom, camTo;
        float hold, time, quit, yaw, turn;
        const float Plank = 1f, Accel = 7f;
        /// <summary>Heading right across the picture.</summary>
        const float Across = -Mathf.Pi / 2f;

        public void Init(GameWorld world)
        {
            string arg = Args.Get("gait-gallery");
            if (arg == null) return;
            this.world = world;
            if (arg == "") arg = "horse@2.2,horse@5.2,horse@9.5,horse@14";
            hold = Args.GetFloat("gait-gallery-hold", 3f);
            quit = Args.GetFloat("gait-gallery-quit", 0f);
            turn = Mathf.DegToRad(Args.GetFloat("gait-gallery-turn", 0f));
            var plan = WorldPlan.Get(world.HF);
            var origin = new Vector3(40f, world.Terrain.HeightAt(40f, 38f) + 3f, 38f);
            float x = 0f;
            foreach (var part in arg.Split(','))
            {
                var bits = part.Split('@');
                string who = bits[0], act = ""; int look = (int)Args.GetFloat("gait-gallery-look", 0f);
                if (who.Split('#') is { Length: 2 } n) { who = n[0]; look = int.Parse(n[1]); }
                if (who.Split(':') is { Length: 2 } o) { who = o[0]; act = o[1]; }
                var lane = new Lane { Who = who, Act = act, Look = look, Speeds = (bits.Length > 1 ? bits[1] : "1").Split('>').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray() };
                lane.Length = lane.Who switch { "horse" or "ridden" => 4.2f, "cow" or "bear" => 2.8f, "chicken" => 0.8f, "person" or "piglet" or "kid" or "pup" => 1.3f, _ => 1.8f };
                lane.V = lane.Speeds[0];
                lane.Place = origin + new Vector3(x + lane.Length * 0.5f, 0, 0);
                x += lane.Length + 0.15f;
                lanes.Add(lane);
            }
            float wide = x - 0.15f;
            foreach (var l in lanes)
            {
                l.Place -= new Vector3(wide * 0.5f, 0, 0);
                Tread(l);
                l.Step = Make(l, plan);
            }
            string view = Args.Get("gait-gallery-view", "side");
            float zoom = Mathf.Max(0.2f, Args.GetFloat("gait-gallery-zoom", 1f)), d = Mathf.Max(wide * 0.5f / (Mathf.Tan(Mathf.DegToRad(30f)) * 16f / 9f), lanes.Exists(l => l.Length > 4f) ? 2.6f : 1f) * 1.12f / zoom;
            camTo = origin + new Vector3(Args.GetFloat("gait-gallery-pan", 0f), Args.GetFloat("gait-gallery-focus", lanes.Exists(l => l.Length > 4f) ? 1.0f : 0.5f), 0);
            var dir = view switch { "34" => new Vector3(0.75f, 0.35f, 0.85f), "front" => new Vector3(1f, 0.12f, 0.02f), "back" => new Vector3(-1f, 0.25f, 0.02f), "top" => new Vector3(0, 1f, 0.02f), _ => new Vector3(0, 0.1f, 1f) };
            camFrom = camTo + dir.Normalized() * d;
        }

        /// <summary>The lane's ground: a slab, and planks that run by over it.</summary>
        void Tread(Lane l)
        {
            var mat = new StandardMaterial3D { AlbedoColor = new Color(0.45f, 0.62f, 0.35f), Roughness = 1f };
            var slab = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(l.Length, 0.1f, 1.6f) }, MaterialOverride = mat };
            AddChild(slab);
            slab.GlobalPosition = l.Place + new Vector3(0, -0.055f, 0);
            int n = Mathf.CeilToInt(l.Length / Plank) * 5;
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new BoxMesh { Size = new Vector3(0.05f, 0.01f, 1.6f) }, InstanceCount = n };
            l.Planks = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1f } };
            AddChild(l.Planks);
            l.Planks.GlobalPosition = l.Place;
        }

        void Run(Lane l)
        {
            var mm = l.Planks.Multimesh;
            float half = l.Length * 0.5f, span = mm.InstanceCount * Plank / 5f;
            for (int i = 0; i < mm.InstanceCount; i++)
            {
                float x = Mathf.PosMod(i * Plank / 5f - l.At, span) - half;
                bool major = i % 5 == 0;
                var b = Basis.Identity.Scaled(x > half ? Vector3.Zero : major ? Vector3.One : new Vector3(0.35f, 1f, 1f));
                mm.SetInstanceTransform(i, new Transform3D(b, new Vector3(Mathf.Min(x, half), 0, 0)));
                mm.SetInstanceColor(i, major ? new Color(0.95f, 0.93f, 0.85f) : new Color(0.3f, 0.45f, 0.25f));
            }
        }

        Action<Lane, float> Make(Lane l, WorldPlan plan)
        {
            int look = l.Look;
            var at = l.Place;
            switch (l.Who)
            {
                case "horse" or "ridden":
                {
                    var h = new Horse { Puppet = true, Name = "GaitHorse", Position = at, Yaw = Across };
                    h.SetLook(new HorseLook { Coat = look, Mane = look % 6, Pattern = look == 99 ? HorseLook.NoblePattern : look == 98 ? HorseLook.PrizePattern : HorseLook.Patterns[(look + 1) % 5], Saddle = 4, Tack = l.Who == "ridden" });
                    AddChild(h);
                    CharacterRig rig = null;
                    if (l.Who == "ridden") h.PuppetRider = rig = Person(at, 0);
                    return (q, dt) =>
                    {
                        h.PuppetTo(at, Across + yaw, q.V);
                        if (rig == null) return;
                        rig.Pose = RigPose.Ride; rig.Speed = q.V; rig.RideBounce = Mathf.Clamp(q.V / Horse.GallopSpeed, 0f, 1f);
                        rig.Rotation = new Vector3(0, Across + yaw, 0);
                        rig.GlobalPosition = at + Vector3.Up * (Horse.SeatHeight - rig.SeatHeight) + new Vector3(-Mathf.Sin(Across + yaw), 0, -Mathf.Cos(Across + yaw)) * 0.08f;
                    };
                }
                case "person":
                {
                    var rig = Person(at, look);
                    return (q, dt) => { rig.Speed = q.V; rig.Rotation = new Vector3(0, Across + yaw, 0); };
                }
                case "dog" or "pup":
                {
                    var d = new Dog();
                    AddChild(d);
                    d.Setup(0, look, l.Who == "pup", "Rex", l.Who == "pup" ? 0.62f : 1f);
                    return (q, dt) => d.HopTo(Move(q, at), dt);
                }
                default:
                {
                    Animal a = l.Who switch
                    {
                        "cow" => new Cow(), "sheep" => new Sheep { Look = look }, "pig" => new Pig { Look = look }, "piglet" => new Pig { Look = look, Piglet = true },
                        "goat" => new Goat(), "kid" => new Goat { Kid = true }, "bear" => new PolarBear(), "cub" => new PolarBear { Cub = true }, _ => new Chicken(),
                    };
                    AddChild(a);
                    a.Setup(world, plan, new P2(at.X, at.Z), 0.01f, 11 + look * 7);
                    a.Visible = true;
                    return (q, dt) => a.HopTo(Move(q, at), dt);
                }
            }
        }

        /// <summary>What it does now, for the ones a player may hop into.</summary>
        HopMove Move(Lane l, Vector3 at)
        {
            bool on = (int)(time / hold) % 2 == 1;
            return new HopMove
            {
                At = at, Yaw = Across + yaw, Speed = l.V, Grounded = !(on && l.Act is "swim" or "air"), Swimming = on && l.Act == "swim", Calling = on && l.Act == "call" ? time % hold : -1f,
                Act = !on ? HopAct.None : l.Act switch { "sit" => HopAct.Sit, "rest" => HopAct.Rest, "graze" => HopAct.Graze, _ => HopAct.None },
            };
        }

        CharacterRig Person(Vector3 at, int look)
        {
            var rig = new CharacterRig { Still = true };
            AddChild(rig);
            rig.Build(look == 1 ? new Appearance { Skin = 3, Hair = "ponytail", HairColor = 3, Outfit = "dress", OutfitColor = 0, OutfitColor2 = 11, ShoeColor = 12, Extra = "cape" }
                : new Appearance { Skin = 1, Hair = "bob", HairColor = 2, Outfit = "tunic", OutfitColor = 6, OutfitColor2 = 10, PantsColor = 13, ShoeColor = 12 });
            rig.GlobalPosition = at;
            rig.Rotation = new Vector3(0, Across, 0);
            return rig;
        }

        public override void _Process(double delta)
        {
            if (lanes.Count == 0 || world?.Cam == null || world.Mode != GameMode.Play) return;
            float dt = (float)delta;
            time += dt;
            yaw = turn == 0f ? 0f : yaw + turn * dt;
            world.Cam.Shot(camFrom, camTo);
            foreach (var c in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) ((CanvasLayer)c).Visible = false;
            foreach (var l in lanes)
            {
                l.V = Mathf.MoveToward(l.V, l.Speeds[Mathf.Min((int)(time / hold), l.Speeds.Length - 1)], Accel * dt);
                l.At += l.V * dt;
                l.Step(l, dt);
                Run(l);
            }
            if (quit > 0f && time > quit) GetTree().Quit();
        }
    }
}
