// The pickaxe in the mine: which block it would hit (under the pointer when the mouse was used last, else right ahead: over the head, at
// the chest; one digs along, never up or down, so pointing at the floor is as good as pointing ahead), marked by its corners; the swing (E or the left mouse button held:
// RigPose.Mine, which is all the others get), so many blows a block (MinePlan.Blows), cracks after the first; and what happens as one
// goes: chips, dust, and a gem into the bag of whoever broke it. A gem there is no room for stays where it is.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Dwarves.Model;
using Hearthwick.Player;
using Hearthwick.SeaLife;
using Hearthwick.World;
using MP = Hearthwick.Dwarves.Model.MinePlan;

namespace Hearthwick.Dwarves
{
    public sealed partial class MineFeature
    {
        /// <summary>From the chest to the rock (metres).</summary>
        const float Reach = 2.5f, Chest = 0.85f;

        int target = -1;
        (int X, int Y, int Z) targetFace;
        readonly Dictionary<int, int> hits = new();
        /// <summary>Asked for and not heard of yet: since when.</summary>
        readonly Dictionary<int, double> asked = new();
        bool keyHeld, mouseHeld, swinging;
        /// <summary>Swung by a tool (mine_dig): at this block.</summary>
        int told = -1;
        /// <summary>... or whatever is ahead.</summary>
        bool driven;
        float swing, saidT;
        double mouseAt = -99.0;
        static double Clock => Time.GetTicksMsec() / 1000.0;

        /// <summary>May the player swing a pickaxe here?</summary>
        bool CanDig => PlayerIn && Solid && HasPick && world.Mode == GameMode.Play && !world.Player.Fainted && world.Player.ControlsEnabled && world.Player.Carried == null && world.Player.Spirit == null && !world.Player.HandsFull;

        public override void _UnhandledInput(InputEvent e)
        {
            if (plan == null) return;
            if (e is InputEventMouseMotion m && m.Relative.LengthSquared() > 1f) mouseAt = Clock;
            if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left } mb) return;
            mouseHeld = mb.Pressed && CanDig;
            if (mb.Pressed) mouseAt = Clock;
        }

        // ---------------------------------------------------------------- what it would hit

        /// <summary>How near a block comes to a point.</summary>
        static float Off(int at, Vector3 p)
        {
            var (i, j, k) = MP.Cell(at);
            var lo = new Vector3(MP.X0 + i * MP.B, MP.Y0 + j * MP.B, MP.Z0 + k * MP.B);
            return p.DistanceTo(p.Clamp(lo, lo + Vector3.One * MP.B));
        }

        bool Cast(Vector3 o, Vector3 d, float far, out int at, out (int, int, int) face, out Vector3 hit)
        {
            bool any = plan.Cast(o.X, o.Y, o.Z, d.X, d.Y, d.Z, far, out at, out face, out float dist);
            hit = o + d * dist;
            return any && dist <= far;
        }

        void Aim(Vector3 here)
        {
            target = -1;
            var chest = here + Vector3.Up * Chest;
            if (told >= 0) { if (plan.Breakable(told) && Off(told, chest) < Reach + 0.4f) { target = told; targetFace = Facing(told, chest); } return; }
            int stays = -1;
            (int, int, int) stayFace = default;
            bool locked = GameInput.WantsPointerLock && !GameInput.RemoteViewing;
            if (!unseen && !driven && (locked || mouseHeld || Clock - mouseAt < 4.0))
            {
                var (o, d) = world.Cam.Ray(locked ? GetViewport().GetVisibleRect().Size * 0.5f : GameInput.Pointer);
                if (Cast(toCity * o, toCity.Basis * d, 40f, out int at, out var face, out var hit))
                {
                    if (Off(at, chest) < Reach || Cast(chest, (hit - chest).Normalized(), Reach, out at, out face, out _))
                    {
                        if (!plan.Fixed(at)) { target = at; targetFace = face; return; }
                        (stays, stayFace) = (at, face);
                    }
                }
            }
            var f = toCity.Basis * world.Player.FacingDir;
            float best = float.MaxValue;
            foreach (float y in new[] { 1.9f, Chest, 0.4f })
            {
                var from = here + Vector3.Up * y;
                var (ci, cj, ck) = MP.CellAt(from.X, from.Y, from.Z);
                if (MP.Inside(ci, cj, ck) && !plan.Air(ci, cj, ck)) continue;   // (over the head is rock)
                // (the nearest; of two as near the upper one first, so a tunnel is as high as the galleries before one can walk into it)
                if (Cast(from, f, 1.9f, out int at, out var face, out var hit) && !plan.Fixed(at) && from.DistanceTo(hit) < best - 0.05f) { best = from.DistanceTo(hit); target = at; targetFace = face; }
            }
            if (target < 0 && stays >= 0) { target = stays; targetFace = stayFace; }
        }

        /// <summary>The open face of a block that looks at a point.</summary>
        (int X, int Y, int Z) Facing(int at, Vector3 p)
        {
            var (i, j, k) = MP.Cell(at);
            var mid = new Vector3(MP.X0 + (i + 0.5f) * MP.B, MP.Y0 + (j + 0.5f) * MP.B, MP.Z0 + (k + 0.5f) * MP.B);
            (int X, int Y, int Z) best = (0, 0, -1);
            float most = float.MinValue;
            foreach (var n in new[] { (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1) })
            {
                float d = new Vector3(n.Item1, n.Item2, n.Item3).Dot((p - mid).Normalized()) + (plan.Air(i + n.Item1, j + n.Item2, k + n.Item3) ? 0f : -5f);
                if (d > most) { most = d; best = n; }
            }
            return best;
        }

        static Vector3 FaceAt(int at, (int X, int Y, int Z) n)
        {
            var (i, j, k) = MP.Cell(at);
            return new Vector3(MP.X0 + (i + 0.5f + n.X * 0.5f) * MP.B, MP.Y0 + (j + 0.5f + n.Y * 0.5f) * MP.B, MP.Z0 + (k + 0.5f + n.Z * 0.5f) * MP.B);
        }

        // ---------------------------------------------------------------- swinging it

        void StepDigging(float dt, Vector3 here)
        {
            saidT -= dt;
            var p = world.Player;
            bool may = CanDig;
            if (!may) { mouseHeld = keyHeld = false; target = -1; }
            else
            {
                if (world.Focus == null && GameInput.JustPressed(GameInput.Interact)) keyHeld = true;
                if (!Input.IsActionPressed(Names.Of(GameInput.Interact)) || GameInput.Typing) keyHeld = false;
                if (mouseHeld && !unseen && !Input.IsMouseButtonPressed(MouseButton.Left)) mouseHeld = false;
                Aim(here);
            }
            bool want = may && (keyHeld || mouseHeld || told >= 0 || driven) && target >= 0 && p.IsOnFloor() || may && swinging && swing < CharacterRig.SwingHit;
            if (want && !swinging) { swinging = true; swing = 0f; }
            if (swinging)
            {
                float was = swing;
                swing += dt / CharacterRig.SwingTime * (1f + p.Fed(Cooking.Model.Boost.Arms));
                p.Rig.Pose = RigPose.Mine;
                if (target >= 0)
                {
                    var to = city.Basis * (FaceAt(target, targetFace) - here - Vector3.Up * Chest);
                    p.Rig.SwingTilt = Mathf.Lerp(p.Rig.SwingTilt, Mathf.Clamp(to.Y / 1.3f, -1f, 1f), 1f - Mathf.Exp(-dt * 12f));
                    if (p.MoveSpeed < 0.6f && new Vector2(to.X, to.Z).Length() > 0.3f) p.Facing = Mathf.LerpAngle(p.Facing, Mathf.Atan2(-to.X, -to.Z), 1f - Mathf.Exp(-dt * 10f));
                }
                if (was < CharacterRig.SwingHit && swing >= CharacterRig.SwingHit && target >= 0 && may) Blow(target);
                if (swing >= 1f) { swing -= 1f; if (!want) swinging = false; }
                p.Rig.Swing = Mathf.Clamp(swing, 0f, 1f);
            }
            if (!swinging && p.Rig.Swing >= 0f) { p.Rig.Swing = -1f; p.Rig.SwingTilt = 0f; if (p.Rig.Pose == RigPose.Mine) p.Rig.Pose = RigPose.Normal; }
        }

        void Blow(int at)
        {
            var stone = plan.StoneAt(at);
            Strike(city * FaceAt(at, targetFace), city.Basis * new Vector3(targetFace.X, targetFace.Y, targetFace.Z), stone);
            if (plan.Fixed(at)) { Tell(targetFace.Y != 0 ? Loc.T("Dwarves dig along, never up or down. Floors and ceilings stay.") : plan.Shored(at) ? Loc.T("That one holds the gallery up. Better leave it.") : Loc.T("The mountain itself. The pickaxe only rings on it.")); return; }
            int n = hits[at] = hits.GetValueOrDefault(at) + 1;
            if (n < MP.Blows(stone)) return;
            if (Break(at) is string why) { hits[at] = MP.Blows(stone) - 1; Tell(why); }
        }

        /// <summary>Says why something does not go, not at every blow.</summary>
        void Tell(string shown) { if (saidT > 0f) return; saidT = 3f; world.Toast(shown); }

        /// <summary>The player has broken a block. Null, or why it stays (in their language).</summary>
        string Break(int at)
        {
            if (!plan.Breakable(at)) return null;
            if (asked.TryGetValue(at, out double since) && Clock - since < 2.0) return null;
            if (plan.GemAt(at) is >= 0 and int g && Bag?.Bag is { } bag && bag.Room(MP.Gems[g].Item) - asked.Keys.Count(a => a != at && plan.GemAt(a) == g) <= 0)
                return Loc.F("No more room in your bag for this: {0}", Loc.T(BagItems.All.Get(MP.Gems[g].Item).Name));
            if (SharedWorld.Follower) asked[at] = Clock;
            if (!SharedWorld.Ask("mine_break", FormattableString.Invariant($"{plan.Epoch} {at}"))) Grant(world.Player, plan.Epoch, at);
            return null;
        }

        /// <summary>The game that keeps the shared world: whoever is at it first has broken it.</summary>
        void Grant(IAvatar who, int day, int at)
        {
            if (SharedWorld.Follower || who == null) return;
            if (day != plan.Epoch || !plan.Breakable(at) || who is not PlayerCharacter && Off(at, Local(who.Ground) + Vector3.Up * Chest) > Reach + 3f)
            {
                if (who is not PlayerCharacter) SharedWorld.Tell(who, "mine_gone", at.ToString(System.Globalization.CultureInfo.InvariantCulture));
                return;
            }
            SharedWorld.Tell(null, "mine_broke", FormattableString.Invariant($"{plan.Epoch} {at} {who.NetId}"));
            Broke(at, who);
        }

        void Broke(int at, IAvatar who)
        {
            asked.Remove(at); hits.Remove(at);
            if (at < 0 || at >= MP.Count) return;
            int gem = plan.GemAt(at);
            var stone = plan.StoneAt(at);
            if (!plan.Take(at)) return;
            var (i, j, k) = MP.Cell(at);
            var mid = At(MP.X0 + (i + 0.5f) * MP.B, MP.Y0 + (j + 0.5f) * MP.B, MP.Z0 + (k + 0.5f) * MP.B);
            if (chunks != null)
            {
                foreach (int c in MineRock.Touched(at)) chunks[c].Dirty = true;
                foreach (var (a, b, c) in new[] { (0, 0, 0), (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1) })
                    if (MP.Inside(i + a, j + b, k + c)) chunks[MineRock.ChunkOf(i + a, j + b, k + c)].Loose = true;
                if (PlayerIn) for (int c = 0; c < chunks.Length; c++) if (chunks[c].Loose) Fasten(c);
                Crumble(mid, stone, gem >= 0);
            }
            if (who is PlayerCharacter)
            {
                Dug++;
                if (stone == MineStone.Emberstone) Journal?.Deed("deep_mine");
                if (gem >= 0) { Bag?.Put(MP.Gems[gem].Item); GemsFound++; }
            }
            if (gem >= 0 && who != null && below is { Visible: true }) FlyTo(MP.Gems[gem].Item, mid, who);
        }
        /// <summary>This session's.</summary>
        public int Dug { get; private set; }
        public int GemsFound { get; private set; }

        // ---------------------------------------------------------------- what one sees and hears of it

        MeshInstance3D marker, cracks;
        ShaderMaterial markMat, crackMat;
        Mesh[] cracked;
        readonly CpuParticles3D[] chips = new CpuParticles3D[5];
        readonly AudioStreamPlayer3D[] voices = new AudioStreamPlayer3D[5];
        int chipAt, voiceAt;
        static Task<AudioStreamWav> pickSound, crumbleSound, gemSound;

        IEnumerator<bool> fx;
        /// <summary>Its nodes, one a frame; the marker comes last, and says that they are there.</summary>
        IEnumerable<bool> MakeFx()
        {
            ShaderMaterial Flat(Color c) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/mine_mark.gdshader"), RenderPriority = 1 }; m.SetShaderParameter(Names.Of("tint"), c); return m; }
            markMat = Flat(new Color(1f, 0.86f, 0.5f, 0.75f)); crackMat = Flat(new Color(0.05f, 0.04f, 0.05f, 0.85f));
            MeshInstance3D Node(string name, Mesh m, Material mat) => new() { Name = name, Mesh = m, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            cracked = new[] { MineRock.Cracks(0.25f), MineRock.Cracks(0.55f), MineRock.Cracks(0.9f) };
            below.AddChild(cracks = Node("Cracks", cracked[0], crackMat));
            yield return true;
            for (int i = 0; i < chips.Length; i++)
            {
                below.AddChild(chips[i] = new CpuParticles3D
                {
                    Emitting = false, OneShot = true, Amount = 12, Lifetime = 0.8f, Explosiveness = 0.95f, Randomness = 0.6f, LocalCoords = false, Mesh = HallsFeature.Chip, Spread = 50f, InitialVelocityMin = 1.4f, InitialVelocityMax = 4f,
                    Gravity = new Vector3(0f, -9.8f, 0f), ScaleAmountMin = 0.35f, ScaleAmountMax = 1.1f, AngularVelocityMin = -400f, AngularVelocityMax = 400f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
                yield return true;
            }
            for (int i = 0; i < voices.Length; i++) below.AddChild(voices[i] = new AudioStreamPlayer3D { Name = "Voice" + i, UnitSize = 5f, MaxDistance = 60f });
            below.AddChild(marker = Node("Marker", MineRock.Marker(), markMat));
        }

        void Sound(ref Task<AudioStreamWav> what, Func<float[]> render, Vector3 at, float pitch, float loud)
        {
            if (SeaSound.Get(ref what, render) is not { } made) return;
            var v = voices[voiceAt++ % voices.Length];
            v.Stream = made; v.GlobalPosition = at; v.PitchScale = pitch; v.VolumeDb = Mathf.LinearToDb(loud);
            v.Play();
        }

        /// <summary>A pick comes down on a stone (the world): chips off it, its ring.</summary>
        void Strike(Vector3 at, Vector3 off, MineStone stone)
        {
            if (unseen || marker == null || !below.Visible) return;
            var c = chips[chipAt++ % chips.Length];
            c.GlobalPosition = at + off * 0.12f;
            c.Direction = c.GlobalBasis.Inverse() * (off + Vector3.Up * 0.35f);
            c.Color = MineRock.Tone(stone);
            c.Restart();
            float h = GD.Randf();
            Sound(ref pickSound, MineSounds.RenderPick, at, 1.12f - 0.09f * (int)stone + 0.09f * (h - 0.5f), 0.55f);
        }

        void Crumble(Vector3 at, MineStone stone, bool gem)
        {
            if (unseen || marker == null || !below.Visible || at.DistanceTo(world.Cam.Camera.GlobalPosition) > 60f) return;
            for (int n = 0; n < 2; n++)
            {
                var c = chips[chipAt++ % chips.Length];
                c.GlobalPosition = at + Vector3.Up * (0.3f - 0.5f * n);
                c.Direction = Vector3.Up; c.Color = MineRock.Tone(stone);
                c.Restart();
            }
            var puff = HallsFeature.Dust(Vector3.Zero, Vector3.One * 0.5f, 9, true);
            AddChild(puff);
            puff.GlobalPosition = at;
            puff.Emitting = true;
            puff.Finished += puff.QueueFree;
            Sound(ref crumbleSound, MineSounds.RenderCrumble, at, 1.1f - 0.07f * (int)stone + 0.1f * GD.Randf(), 0.7f);
            if (gem) Sound(ref gemSound, MineSounds.RenderGem, at, 1f, 0.6f);
        }

        /// <summary>A thing flies from the rock (or a hand) to whoever got it.</summary>
        void FlyTo(string item, Vector3 from, IAvatar who)
        {
            if (unseen) return;
            var fly = new Pickup { Name = "Flying", Item = item, Here = false, Model = BagArt.Make(item) };
            fly.AddChild(fly.Model);
            AddChild(fly);
            fly.GlobalPosition = from;
            fly.Fly(who);
            GetTree().CreateTimer(1.3).Timeout += () => { if (IsInstanceValid(fly)) fly.QueueFree(); };
        }

        // ---- in everybody's hands

        sealed class Gear { public MeshInstance3D Pick; public OmniLight3D Lamp; public CharacterRig Rig; public float Was, On; public bool Seen; }
        readonly Dictionary<IAvatar, Gear> gears = new();
        Mesh pickMesh;

        void StepGear(float dt)
        {
            if (unseen) return;
            if (marker == null) { if (Built) (fx ??= MakeFx().GetEnumerator()).MoveNext(); return; }
            // the block it would hit
            bool mark = target >= 0 && PlayerIn;
            if (marker.Visible != mark) marker.Visible = mark;
            int struck = mark ? hits.GetValueOrDefault(target) : 0;
            if (cracks.Visible != struck > 0) cracks.Visible = struck > 0;
            if (mark)
            {
                var n = new Vector3(targetFace.X, targetFace.Y, targetFace.Z);
                var up = Mathf.Abs(n.Y) > 0.5f ? Vector3.Back : Vector3.Up;
                var at = new Transform3D(new Basis(up.Cross(n), up, n), FaceAt(target, targetFace) + n * 0.17f);
                marker.Transform = at;
                bool stays = plan.Fixed(target);
                markMat.SetShaderParameter(Names.Of("tint"), stays ? new Color(0.75f, 0.5f, 0.45f, 0.4f) : plan.GemAt(target) >= 0 ? new Color(0.75f, 1f, 0.95f, 0.9f) : new Color(1f, 0.86f, 0.5f, 0.6f));
                if (struck > 0)
                {
                    cracks.Transform = at;
                    var mesh = cracked[Math.Clamp((int)(3f * struck / MP.Blows(plan.StoneAt(target))), 0, 2)];
                    if (cracks.Mesh != mesh) cracks.Mesh = mesh;
                }
            }
            // the pickaxes, the lanterns
            foreach (var g in gears.Values) g.Seen = false;
            if (halls.PlayerIn)
                foreach (var who in SharedWorld.Everyone(world.Player))
                {
                    var p = Local(who.Ground);
                    if (who.Rig == null || p.Y > -1.2f && !(Running && InCage(p)) || !MP.Holds(p.X, p.Y, p.Z, 1f)) continue;
                    if (!gears.TryGetValue(who, out var g))
                    {
                        if (pickMesh == null) continue;   // (made with the rest of the mine: a frame or two)
                        gears[who] = g = new Gear { Rig = who.Rig, Pick = new MeshInstance3D { Name = "Pick", Mesh = pickMesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off } };
                        g.Lamp = new OmniLight3D { Name = "Lantern", LightColor = Palette.Hex("#ffd59a"), OmniRange = 9.5f, OmniAttenuation = 1.2f, ShadowEnabled = false, LightSpecular = 0.5f, DistanceFadeEnabled = true, DistanceFadeBegin = 30f, DistanceFadeLength = 8f };
                        AddChild(g.Pick); AddChild(g.Lamp);
                    }
                    g.Seen = true;
                    var rig = g.Rig;
                    bool local = who is PlayerCharacter;
                    bool holds = (!local || HasPick) && rig.Pose is RigPose.Normal or RigPose.Mine && rig.Hold is RigHold.None or RigHold.Pick;
                    if (holds && rig.Hold == RigHold.None && rig.Pose == RigPose.Normal) rig.Hold = RigHold.Pick;
                    if (rig.Hold == RigHold.Pick && (!holds || rig.Pose != RigPose.Normal)) rig.Hold = RigHold.None;
                    g.Pick.Visible = holds && rig.IsVisibleInTree();
                    if (g.Pick.Visible) g.Pick.GlobalTransform = rig.PickNow();
                    g.On = Mathf.MoveToward(g.On, 1f, dt);
                    g.Lamp.GlobalPosition = who.Ground + Vector3.Up * 1.45f + who.FacingDir * 0.35f;
                    float t = (float)Clock;
                    g.Lamp.LightEnergy = g.On * (1.45f + 0.06f * MathF.Sin(t * 7.3f) + 0.04f * MathF.Sin(t * 13.1f));
                    // (another player's blows: from the swing of their copy here)
                    float now = rig.Pose == RigPose.Mine ? rig.SwingNow : 0f;
                    if (!local && g.Was < CharacterRig.SwingHit && now >= CharacterRig.SwingHit) { var (ci, cj, ck) = MP.CellAt(p.X, p.Y + 0.5f, p.Z); Strike(who.Ground + Vector3.Up * 0.8f + who.FacingDir * 0.95f, -who.FacingDir, MP.Inside(ci, cj, ck) ? plan.StoneAt(MP.At(ci, cj, ck)) : MineStone.Greystone); }
                    g.Was = now;
                }
            List<IAvatar> gone = null;
            foreach (var (who, g) in gears)
            {
                if (g.Seen) continue;
                if (IsInstanceValid(g.Rig) && g.Rig.Hold == RigHold.Pick) g.Rig.Hold = RigHold.None;
                g.Pick.QueueFree(); g.Lamp.QueueFree();
                (gone ??= new()).Add(who);
            }
            if (gone != null) foreach (var w in gone) gears.Remove(w);
        }

        // ---------------------------------------------------------------- the HUD

        static string StoneName(MineStone s) => s switch { MineStone.Greystone => Loc.T("Greystone"), MineStone.Slate => Loc.T("Slate"), MineStone.Granite => Loc.T("Granite"), _ => Loc.T("Emberstone") };

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (!PlayerIn || plan == null) yield break;
            foreach (var a in CartActions(w)) yield return a;
            if (HasPick && w.Player.Carried == null)
            {
                bool gem = target >= 0 && plan.GemAt(target) >= 0;
                string what = target < 0 ? Loc.T("Swing your pickaxe") : gem ? Loc.F("Dig out the gem: {0}", Loc.T(BagItems.All.Get(MP.Gems[plan.GemAt(target)].Item).Name)) : Loc.F("Break the block: {0}", StoneName(plan.StoneAt(target)));
                if (w.Focus == null) yield return PlayerAction.Key(GameInput.Interact, what, ActionSlot.Context, 5, target < 0 ? Loc.T("no rock within reach") : plan.Fixed(target) ? Loc.T("this one stays") : null) with { Short = gem ? Loc.T("Dig out the gem") : Loc.T("Dig (hold)") };
            }
        }
    }
}
