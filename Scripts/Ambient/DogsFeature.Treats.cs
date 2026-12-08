// A treat for a tame dog: X in front of one (anyone's, as petting is) crouches the player down, a treat held out low in
// the hand (RigPose.Offer). The dog comes up to it, sits, snaps it up and chews it with its nose up, wagging hard, and a
// burst of hearts rises from it. The game that thinks for the dogs does it (a follower asks "dog_treat": index), so the
// dog sits and munches in every game (Dog.FlagMunch); the treat in the hand, the snap and the hearts are played in every
// game from the event "dog_treat" (index|giver). The treat is a little bone-shaped biscuit (sketched in
// tools/blender_sketch/treat.py). The giver's journal gets the deed "dog_treat". Treats are never used up.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Ambient
{
    public sealed partial class DogsFeature
    {
        public const string TreatAction = "treat";
        /// <summary>How long a treated dog stays sat by the giver (from the treat), when it has the treat (the snap), and
        /// how long the giver stays crouched.</summary>
        const float TreatTime = 3.2f, SnapAt = 0.7f, OfferTime = 1.3f;

        sealed class Feed
        {
            public Dog On;
            public IAvatar By;
            public MeshInstance3D Node;
            public float T;
            public bool Darted, Taken;
        }

        readonly List<Feed> feeds = new();
        static Mesh treatMesh;

        void InitTreats()
        {
            GameInput.Define(TreatAction, Godot.Key.X);
            SharedWorld.On("dog_treat", (who, arg) => Treat(DogAt(arg), who));
            SharedWorld.OnEvent("dog_treat", arg =>
            {
                var parts = arg.Split('|');
                if (parts.Length < 2 || DogAt(parts[0]) is not Dog d || !int.TryParse(parts[1], out int id)) return;
                Fed(d, SharedWorld.ById(world.Player, id));
            });
        }

        /// <summary>Whether the player can crouch down to give a treat now (on their feet, not busy with anything).</summary>
        public bool CanOffer(PlayerCharacter p) =>
            world.Mode == GameMode.Play && p.ControlsEnabled && p.Riding == null && !p.Swimming && p.Seated == null && p.OnLadder == null
            && !p.Climbing && !p.OnCliff && p.IsOnFloor();

        /// <summary>The tame dog X would give a treat to now (null: none).</summary>
        public Dog TreatFocus => world?.Focus is Dog d && d.Tamed && d.Visible && CanOffer(world.Player) ? d : null;

        /// <summary>The local player pressed X on a dog.</summary>
        public void Offer(Dog d)
        {
            if (d == null || !d.Tamed) return;
            if (!SharedWorld.Ask("dog_treat", d.Index.ToString())) Treat(d, Me);
        }

        /// <summary>A treat for a tame dog (the game that thinks for the dogs does this).</summary>
        public void Treat(Dog d, IAvatar who)
        {
            if (d == null || who == null || SharedWorld.Follower || !d.Tamed) return;
            if (Flat(d.GlobalPosition - who.Ground) > Dog.PetReach + 3f) return;
            if (d.treatT > TreatTime - SnapAt - 0.4f) return;   // (still on the last one)
            d.treatT = TreatTime;
            d.treatBy = who;
            d.petT = 0f; d.restT = 0f; d.gladT = 6f;
            Fed(d, who);
            SharedWorld.Tell(null, "dog_treat", $"{d.Index}|{who.NetId}");
        }

        /// <summary>A treated dog (ThinkTame, the game that thinks for it): it comes up to the hand, sits and munches.</summary>
        bool ThinkTreat(Dog d, float dt, Vector3 pos)
        {
            var by = d.treatBy;
            if (d.treatT <= 0f || by == null || !by.Present || Flat(by.Ground - pos) > 4f)
            {
                d.treatT = 0f; d.treatBy = null; d.Munching = false;
                return false;
            }
            d.treatT -= dt;
            var at = by.Ground;
            // (its mouth just under the hand held out)
            var spot = at + by.FacingDir * (0.72f + 0.38f * d.Size);
            float sd = Flat(spot - pos);
            d.Push = Vector3.Zero;
            bool taken = d.treatT < TreatTime - SnapAt;
            // (already in front of them, not too near nor too far: it stays where it is)
            var off = pos - at; off.Y = 0f;
            float gd = off.Length();
            bool fine = d.Goal == null && gd > 0.6f + 0.2f * d.Size && gd < 1.2f + 0.3f * d.Size && by.FacingDir.Dot(off) > 0.7f * gd;
            if (!taken && !fine && sd > (d.Goal != null ? 0.12f : 0.3f)) Go(d, pos, spot, Mathf.Clamp(sd * 3f, Dog.WalkSpeed, Dog.TrotSpeed), 0f, dt);
            else
            {
                d.Goal = null; d.Way.Clear();
                d.Pose = DogPose.Sit;
                d.Face = YawTo(pos, at);
            }
            d.Watch = taken ? null : at + by.FacingDir * 0.5f;
            d.Happy = true;
            d.Munching = taken && d.treatT > 0.5f;
            return true;
        }

        /// <summary>A dog is given a treat, as every game shows it: the treat in the giver's hand, snapped up, hearts.</summary>
        void Fed(Dog d, IAvatar who)
        {
            if (d == null) return;
            var node = new MeshInstance3D { Mesh = TreatMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(node);
            feeds.Add(new Feed { On = d, By = who, Node = node });
            if (who != null && ReferenceEquals(who, world.Player))
            {
                world.Player.Rig.Pose = RigPose.Offer;
                world.Feature<Journal.JournalFeature>()?.Deed("dog_treat");
            }
        }

        void Feeds(float dt)
        {
            var p = world.Player;
            if (Input.IsActionJustPressed(TreatAction) && TreatFocus is Dog fd) Offer(fd);
            for (int i = feeds.Count - 1; i >= 0; i--)
            {
                var f = feeds[i];
                f.T += dt;
                bool mine = f.By != null && ReferenceEquals(f.By, p);
                // the giver gets up again when it is done, or at once when they walk off
                if (mine && p.Rig.Pose == RigPose.Offer && (f.T > OfferTime || new Vector2(p.Velocity.X, p.Velocity.Z).Length() > 0.8f || !CanOffer(p)))
                    p.Rig.Pose = RigPose.Normal;
                if (!IsInstanceValid(f.On) || f.T > OfferTime + 0.2f)
                {
                    f.Node.QueueFree(); feeds.RemoveAt(i);
                    continue;
                }
                var d = f.On;
                // the dog darts at it a moment before it has it
                if (!f.Darted && f.T >= SnapAt - Dog.SnapTime * 0.5f) { f.Darted = true; d.Snap(); }
                if (!f.Taken && f.T >= SnapAt)
                {
                    f.Taken = true;
                    f.Node.Visible = false;
                    Love(d, 6);
                }
                if (f.Taken) continue;
                // held out in the hand, and at the end on its way into the mouth
                var facing = f.By?.FacingDir ?? d.Forward;
                Vector3 hand = f.By?.Rig is CharacterRig rig && IsInstanceValid(rig) ? rig.HandPosition(1) + facing * 0.03f
                    : (f.By?.Ground ?? d.GlobalPosition) + Vector3.Up * 0.55f + facing * 0.45f;
                float k = Mathf.Clamp((f.T - (SnapAt - 0.18f)) / 0.18f, 0f, 1f);
                var at = hand.Lerp(d.Mouth, k * k) + Vector3.Up * (Mathf.Sin(k * Mathf.Pi) * 0.04f);
                float yaw = Mathf.Atan2(-facing.X, -facing.Z);
                f.Node.GlobalTransform = new Transform3D(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * (1f - k * 0.5f)), at);
                f.Node.Visible = d.Visible;
            }
        }

        void ResetTreats()
        {
            foreach (var f in feeds) f.Node.QueueFree();
            feeds.Clear();
            foreach (var d in Dogs) { d.treatT = 0f; d.treatBy = null; d.Munching = false; }
        }

        /// <summary>A little bone-shaped biscuit, about 12 cm long along x, centred (tools/blender_sketch/treat.py).</summary>
        static Mesh TreatMesh()
        {
            if (treatMesh != null) return treatMesh;
            var b = new MeshBuilder();
            Color biscuit = Palette.Hex("#d99a52"), crust = Palette.Hex("#b8743a"), fleck = Palette.Hex("#8a5228");
            const float Len = 0.12f, ShaftR = 0.014f, KnobR = 0.022f, KnobSpread = 0.016f, Y = -0.018f;
            float half = Len / 2f - KnobR * 0.6f;
            // the shaft, and two knobs at each end
            b.Limb(new[] { new Vector3(-half, 0.016f + Y, 0), new Vector3(half, 0.016f + Y, 0) }, new[] { ShaftR, ShaftR }, biscuit, 6, 0.45f, 3, crust, crust, null, 0f);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    b.Lump(new Vector3(sx * half, 0.018f + Y, sz * KnobSpread), new Vector3(KnobR, KnobR * 0.8f, KnobR), sz > 0 ? biscuit.Lightened(0.04f) : biscuit.Darkened(0.04f),
                        10 + sx * 3 + sz, 1, 0.08f, 0.38f, 0.1f);
            // baked flecks on top
            for (int i = 0; i < 5; i++)
            {
                float x = (Faceted.H(20, i) - 0.5f) * Len * 0.6f, z = (Faceted.H(21, i) - 0.5f) * 0.012f;
                b.Lump(new Vector3(x, 0.028f + Y, z), 0.0035f, fleck, 30 + i, 0, 0.2f);
            }
            return treatMesh = b.ToMesh();
        }

        void RegisterTreatTools(McpRegistry r)
        {
            r.Add("dog_treat", "Gives a tame dog a treat (as pressing X facing it): the nearest tame one within reach, or the one with this index. " +
                "The player crouches with the treat held out, the dog comes up, sits, snaps it up and munches it, and hearts rise from it. " +
                "Treats are never used up; a dog takes another once it has nearly eaten the last.",
                S.Object(("index", S.Int("Which dog (dog_list). Default: the nearest tame one."))), async (c, a) =>
                {
                    var p = Me.Ground;
                    Dog pick = a.OptInt("index") is int i
                        ? (i >= 0 && i < Dogs.Count ? Dogs[i] : throw new McpToolException("no such dog (dog_list)"))
                        : Dogs.Where(x => x.Tamed).OrderBy(x => Flat(x.GlobalPosition - p)).FirstOrDefault() ?? throw new McpToolException("no tame dogs");
                    if (!pick.Tamed) throw new McpToolException($"the {pick.Kind} is wild: tame it first (dog_tame)");
                    float dist = Flat(pick.GlobalPosition - p);
                    if (dist > Dog.PetReach + 1.5f) throw new McpToolException($"{pick.DogName} is {dist:0.0} m away: walk up to it");
                    if (!CanOffer(world.Player)) throw new McpToolException("the player must be on their feet (not riding, sitting, swimming or climbing)");
                    if (!SharedWorld.Follower && pick.treatT > TreatTime - SnapAt - 0.4f) throw new McpToolException($"{pick.DogName} is still eating the last one");
                    int before = feeds.Count(f => f.On == pick);
                    Offer(pick);
                    await c.WaitUntil(() => feeds.Count(f => f.On == pick) > before, 5, "the dog to take the treat");
                    await c.Seconds(SnapAt + 0.3f);
                    var o = Describe(pick);
                    o["munching"] = pick.Munching;
                    return McpToolResult.Json(o);
                }, mutates: true);
        }
    }
}
