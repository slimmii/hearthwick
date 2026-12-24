// Snowmen: in the snowy north N starts a snowball at the player's feet and they push it along in front of them; it grows
// as it rolls over open snow (Model/Snowballs.cs: quick at first, slower as it gets big). N lets go of it, and N by a
// lone ball rolls it on. E picks a ball up (one not too big to lift) and carries it in both arms; E by another ball
// puts it on top, where it snaps into place (no bigger than the one under it, up to three high), E anywhere else sets it
// down. N by a stack of two or three decorates it: eyes, a nose, a smile, buttons, twig arms, a scarf, a hat, picked at
// random each time (SnowmanMeshes.cs, from a seed), the face turned to whoever decorated it. E by a stack takes its top
// ball off again.
//
// Multiplayer: the piles are the living world's (SharedWorld): the authority keeps the list, the others ask it to start a
// ball (snow_roll), push one on (snow_push), take one (snow_take), set one down (snow_put), stack it (snow_stack), switch
// between pushing and carrying (snow_hold) and decorate a stack (snow_decor), and it tells everyone the whole list
// whenever it changes, and a newcomer as soon as they are there (event "snowmen"). A held ball is in the list with its
// holder; every game draws it at the holder's hands or feet and grows a rolled one by how far the holder goes, so
// nothing is sent while one rolls: the holder says how big it got when they let go. The piles are saved with the world.
// A pushed ball presses a track into the snow along the way the player walks it (World/Footprints.cs: Track), which
// fills in again after a couple of minutes, like the footprints; nobody's state, so it is neither sent nor saved.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.Snowmen.Model;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Snowmen
{
    [GameFeature("snowmen", 332)]
    public sealed partial class SnowmenFeature : Node3D, IGameFeature, IMcpState, IActionSource
    {
        public const string Action = "snowball";
        /// <summary>How far from a pile's edge the keys reach it, and how far in front of the player a ball is pushed.</summary>
        public const float Reach = 1.6f, PushGap = 0.3f;
        const float ShowRange = 220f;
        /// <summary>A ball pushed into something stops; one left this far behind where it should be is let go.</summary>
        const float StuckAfter = 0.7f;
        /// <summary>What a ball does not go through: buildings, props, trees and rocks (the world's layer, less the ground).</summary>
        const uint Solid = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden;

        GameWorld world;
        Heightfield hf;
        DogsFeature dogs;
        Footprints prints;
        readonly List<SnowPile> piles = new();
        readonly Dictionary<int, PileNode> nodes = new();
        readonly HashSet<int> known = new();
        readonly Random rnd = new();
        int nextId = 1;
        bool explained, explainedCarry;
        float time, waitT;
        /// <summary>What the local player holds: its id, its radius as it grew here (the list only has it as it was when
        /// it was taken), and when it was taken (a follower waits for the list to say it is theirs).</summary>
        int heldId = -1;
        float heldR;
        /// <summary>How long a held ball's holder has been gone (the authority lets it go after a while).</summary>
        readonly Dictionary<int, float> orphan = new();

        PlayerCharacter Me => world.Player;
        public IReadOnlyList<SnowPile> Piles => piles;
        static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

        public void Init(GameWorld w)
        {
            world = w;
            hf = w.HF;
            dogs = w.Feature<DogsFeature>();
            Name = "Snowmen";
            GameInput.Define(Action, Key.N);
            SharedWorld.On("snow_roll", (who, arg) => { var t = Floats(arg, 2); if (t != null) StartBall(who, t[0], t[1]); });
            SharedWorld.On("snow_push", (who, arg) => { if (int.TryParse(arg, out int id)) Push(who, id); });
            SharedWorld.On("snow_take", (who, arg) => { if (int.TryParse(arg, out int id)) Take(who, id); });
            SharedWorld.On("snow_put", (who, arg) => { var t = Floats(arg, 4); if (t != null) Put(who, (int)t[0], t[1], t[2], t[3]); });
            SharedWorld.On("snow_stack", (who, arg) => { var t = Floats(arg, 3); if (t != null) Stack(who, (int)t[0], (int)t[1], t[2]); });
            SharedWorld.On("snow_hold", (who, arg) => { var t = Floats(arg, 3); if (t != null) Hold(who, (int)t[0], t[1] > 0.5f, t[2]); });
            SharedWorld.On("snow_decor", (who, arg) => { var t = Floats(arg, 2); if (t != null) Decorate(who, (int)t[0], t[1]); });
            SharedWorld.OnEvent("snowmen", data => Apply(Snowballs.Unpack(data)));
            Events.On(Events.GroundChanged, o =>
            {
                if (o is not GroundChange ch) return;
                foreach (var p in piles) if (!p.Held && ch.Contains(p.X, p.Z)) Rebuild(p);
            });
        }

        static float[] Floats(string arg, int n)
        {
            var t = (arg ?? "").Split(' ');
            if (t.Length < n) return null;
            var o = new float[n];
            for (int i = 0; i < n; i++)
                if (!float.TryParse(t[i], NumberStyles.Float, CultureInfo.InvariantCulture, out o[i])) return null;
            return o;
        }

        static string Args(params float[] v) => string.Join(" ", v.Select(x => x.ToString("0.####", CultureInfo.InvariantCulture)));

        // ---- who holds what

        /// <summary>The avatar with this net id (the local player's is SharedWorld.MyId), or null.</summary>
        IAvatar Who(int id)
        {
            if (id == SharedWorld.MyId) return Me;
            foreach (var o in SharedWorld.Others) if (o.NetId == id && o.Present) return o;
            return null;
        }

        /// <summary>The ball the local player holds (pushing or carrying), or null.</summary>
        public SnowPile Held => piles.Find(p => p.Holder == SharedWorld.MyId && p.Held);
        public bool Rolling => Held?.Rolling == true;
        public bool Carrying => Held is SnowPile h && !h.Rolling;
        /// <summary>The radius of the ball the local player holds, as it is now.</summary>
        public float HeldRadius => Held is SnowPile h ? (h.Id == heldId ? Math.Max(heldR, h.Top) : h.Top) : 0f;

        bool PlayerFree(PlayerCharacter p) =>
            world.Mode == GameMode.Play && p.ControlsEnabled && !p.Fainted && p.Riding == null && !p.Swimming && p.OnLadder == null && !p.Climbing
            && !p.OnCliff && !p.Gliding && p.Seated == null && !Caves.Caverns.InHalls(p.GlobalPosition.X, p.GlobalPosition.Y, p.GlobalPosition.Z);

        /// <summary>Whatever the player holds, they let go of to swim, ride, climb, fly, sit, faint or build.</summary>
        bool MustLetGo(PlayerCharacter p) =>
            p.Fainted || p.Riding != null || p.Swimming || p.OnLadder != null || p.Climbing || p.OnCliff || p.Gliding || p.Seated != null
            || world.Mode is GameMode.Build or GameMode.Plot;

        bool OnGround(PlayerCharacter p) => p.IsOnFloor() || Mathf.Abs(p.Velocity.Y) < 0.01f;

        // ---- the ground

        /// <summary>How deep the open snow is here (0 none .. 1): the north's, not its roads, fields or rock.</summary>
        public float OpenSnow(float x, float z)
        {
            if (WorldLayout.Snow(x, z) < 0.5f) return 0f;
            float h = hf.Height(x, z);
            float water = hf.WaterAt(x, z);
            if (!float.IsNaN(water) && water > h - 0.05f) return 0f;
            world.Terrain.GroundColor(x, z, h, hf.Slope(x, z), out _, out float snow);
            return snow;
        }

        bool Wet(float x, float z)
        {
            float water = hf.WaterAt(x, z);
            return (!float.IsNaN(water) && water > hf.Height(x, z) - 0.05f) || Fishing.FishSchool.Depth(hf, x, z) > 0f;
        }

        /// <summary>The ground under a pile (the ground itself: piles stand on the terrain, not on floors).</summary>
        public Vector3 Foot(float x, float z) => new(x, hf.Height(x, z), z);

        /// <summary>The lying pile nearest a point whose edge is within r of it (any size), or null.</summary>
        public SnowPile Near(Vector3 p, float r, Func<SnowPile, bool> which = null)
        {
            SnowPile best = null; float bd = float.MaxValue;
            foreach (var s in piles)
            {
                if (s.Held || (which != null && !which(s))) continue;
                var f = Foot(s.X, s.Z);
                float d = Flat(f - p) - s.Bottom;
                if (d < r && Mathf.Abs(f.Y - p.Y) < 2.5f && d < bd) { bd = d; best = s; }
            }
            return best;
        }

        /// <summary>The pile the player's keys go to: in front of them and in reach.</summary>
        SnowPile Facing(PlayerCharacter p) => Near(p.GlobalPosition + p.FacingDir * 0.5f, Reach - 0.3f) ?? Near(p.GlobalPosition, 0.6f);

        /// <summary>Why a ball of radius r cannot lie at (x, z), or null: it can. `except` is a pile not to count (the one
        /// put down itself).</summary>
        public string PlaceProblem(float x, float z, float r, int except = -1)
        {
            if (!WorldLayout.Inside(x, z, 8f) || WorldLayout.Storm(x, z) > 0.15f) return Loc.N("The wind would blow it away here.");
            if (Wet(x, z)) return Loc.N("Not in the water.");
            if (hf.Slope(x, z) > 0.7f) return Loc.N("It would roll away here.");
            var c = Foot(x, z);
            if (dogs?.NoDogs(c) == true || dogs?.Indoors(c) == true) return Loc.N("It would melt indoors!");
            foreach (var s in piles)
            {
                if (s.Held || s.Id == except) continue;
                if (new Vector2(s.X - x, s.Z - z).Length() < s.Bottom + r + Snowballs.Gap)
                    return Snowballs.StackProblem(s, r) switch
                    {
                        "full" => Loc.N("That one is three high already."),
                        "too_big" => Loc.N("Too big to go on that one: the big balls go at the bottom."),
                        _ => Loc.N("Too close to another snowball."),
                    };
            }
            if (Blocked(c, r)) return Loc.N("Something is in the way.");
            return null;
        }

        /// <summary>Whether a ball of radius r lying on the ground at c would be in something (not the ground itself).</summary>
        bool Blocked(Vector3 c, float r)
        {
            var q = new PhysicsShapeQueryParameters3D
            {
                Shape = new SphereShape3D { Radius = r * 0.8f }, Transform = new Transform3D(Basis.Identity, c + Vector3.Up * (r + 0.08f)), CollisionMask = Solid,
            };
            if (world.Terrain?.Body != null) q.Exclude = new Godot.Collections.Array<Rid> { world.Terrain.Body.GetRid() };
            return GetWorld3D().DirectSpaceState.IntersectShape(q, 1).Count > 0;
        }

        /// <summary>Where the player would start a ball (at their feet, in front), and why not, if not.</summary>
        public string RollProblem(out float x, out float z)
        {
            var p = Me;
            var at = p.GlobalPosition + p.FacingDir * (PushGap + Snowballs.Start);
            x = at.X; z = at.Z;
            if (!PlayerFree(p) || !OnGround(p)) return Loc.N("Stand somewhere first.");
            if (OpenSnow(x, z) < 0.5f) return Loc.N("Only in deep snow.");
            return PlaceProblem(x, z, Snowballs.Start);
        }

        /// <summary>Where the player would set down what they carry (in front of them), and why not, if not.</summary>
        public string PutProblem(out float x, out float z)
        {
            var p = Me;
            float r = HeldRadius;
            var at = p.GlobalPosition + p.FacingDir * (PushGap + r);
            x = at.X; z = at.Z;
            if (!PlayerFree(p) || !OnGround(p)) return Loc.N("Stand somewhere first.");
            return PlaceProblem(x, z, r, Held?.Id ?? -1);
        }

        // ---- the keys

        public void Tick(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.1f);
            time += dt;
            waitT -= dt;
            var p = Me;
            if (!SharedWorld.Follower) Keep(dt);
            var held = Held;
            if (held != null && held.Id != heldId) { heldId = held.Id; heldR = held.Top; }
            if (held == null) heldId = -1;
            p.HandsFull = held != null;
            if (held != null && MustLetGo(p) && waitT <= 0f) LetGo(p, held, quiet: true);
            else if (world.Mode == GameMode.Play && !GameInput.Typing && waitT <= 0f)
            {
                if (GameInput.JustPressed(Action)) PressN(p);
                else if (held != null && GameInput.JustPressed(GameInput.Interact) && world.Focus is not PileNode && !world.InteractUsed)
                {
                    world.InteractUsed = true;
                    PressE(p, held);
                }
            }
            Draw(dt);
        }

        void PressN(PlayerCharacter p)
        {
            if (!PlayerFree(p)) return;
            var held = Held;
            if (held != null)
            {
                if (held.Rolling) LetGo(p, held);
                else if (HeldRadius < Snowballs.MaxR - 0.005f) SetRolling(held, true);
                else world.Toast(Loc.T("It is as big as a snowball gets."));
                return;
            }
            if (Facing(p) is SnowPile near)
            {
                if (near.Count == 1)
                {
                    if (Ask("snow_push", near.Id.ToString(CultureInfo.InvariantCulture))) return;
                    Push(Me, near.Id);
                }
                else DecorateNow(p, near);
                return;
            }
            var why = RollProblem(out float x, out float z);
            if (why != null) { world.Toast(Loc.T(why)); return; }
            if (!Ask("snow_roll", Args(x, z))) StartBall(Me, x, z);
            if (!explained)
            {
                explained = true;
                world.Toast(Loc.T("Push it through the snow and it grows. N lets go, E picks it up. Stack three and decorate them (N) for a snowman!"));
            }
        }

        /// <summary>E with a ball in hand and no pile in focus: pick up the one being pushed, set down the one carried.</summary>
        void PressE(PlayerCharacter p, SnowPile held)
        {
            if (held.Rolling)
            {
                if (HeldRadius > Snowballs.MaxCarry) { world.Toast(Loc.T("Too heavy to lift: roll it, or stack smaller ones on it.")); return; }
                SetRolling(held, false);
                return;
            }
            var why = PutProblem(out float x, out float z);
            if (why != null) { world.Toast(Loc.T(why)); return; }
            if (!Ask("snow_put", Args(held.Id, x, z, HeldRadius))) Put(Me, held.Id, x, z, HeldRadius);
        }

        /// <summary>Lets go of the ball the player pushes (or drops the one carried at their feet).</summary>
        void LetGo(PlayerCharacter p, SnowPile held, bool quiet = false)
        {
            float r = HeldRadius;
            Vector3 at;
            if (held.Rolling && nodes.TryGetValue(held.Id, out var n)) at = n.Root.GlobalPosition;
            else at = p.GlobalPosition + p.FacingDir * (PushGap + r);
            if (!quiet && PlaceProblem(at.X, at.Z, r, held.Id) is string why && !held.Rolling) { world.Toast(Loc.T(why)); return; }
            if (!Ask("snow_put", Args(held.Id, at.X, at.Z, r))) Put(Me, held.Id, at.X, at.Z, r);
        }

        void SetRolling(SnowPile held, bool roll)
        {
            if (!Ask("snow_hold", Args(held.Id, roll ? 1f : 0f, HeldRadius))) Hold(Me, held.Id, roll, HeldRadius);
            if (!roll && !explainedCarry)
            {
                explainedCarry = true;
                world.Toast(Loc.T("Carry it to another snowball and press E to put it on top."));
            }
        }

        void DecorateNow(PlayerCharacter p, SnowPile s)
        {
            var to = p.GlobalPosition - Foot(s.X, s.Z);
            float yaw = Mathf.Atan2(-to.X, -to.Z);
            if (!Ask("snow_decor", Args(s.Id, yaw))) Decorate(Me, s.Id, yaw);
            if (s.Count >= Snowballs.MaxHigh) world.Feature<Journal.JournalFeature>()?.Deed("snowman");
        }

        /// <summary>As a follower, asks the game that keeps the piles (and waits a moment for its answer); false: this game
        /// keeps them, do it here.</summary>
        bool Ask(string verb, string arg)
        {
            if (!SharedWorld.Ask(verb, arg)) return false;
            waitT = 0.35f;
            return true;
        }

        // ---- what the game that keeps the piles does (alone: this one)

        SnowPile Find(int id) => piles.Find(p => p.Id == id);

        /// <summary>A new ball at someone's feet, pushed by them.</summary>
        public SnowPile StartBall(IAvatar who, float x, float z)
        {
            if (SharedWorld.Follower || who == null || piles.Any(p => p.Holder == who.NetId)) return null;
            Prune(1);
            var s = new SnowPile { Id = nextId++, X = x, Z = z, Balls = { Snowballs.Start }, Owner = who.DisplayName ?? "", Holder = who.NetId, Rolling = true };
            piles.Add(s);
            Changed();
            return s;
        }

        /// <summary>Someone pushes a lone ball on.</summary>
        public void Push(IAvatar who, int id)
        {
            if (SharedWorld.Follower || who == null || piles.Any(p => p.Holder == who.NetId)) return;
            var s = Find(id);
            if (s == null || s.Held || s.Count != 1) return;
            s.Holder = who.NetId; s.Rolling = true; s.Decor = 0;
            Changed();
        }

        /// <summary>Someone takes a pile's top ball (a lone ball: picks it up).</summary>
        public void Take(IAvatar who, int id)
        {
            if (SharedWorld.Follower || who == null || piles.Any(p => p.Holder == who.NetId)) return;
            var s = Find(id);
            if (s == null || s.Held || s.Top > Snowballs.MaxCarry + 0.001f) return;
            if (s.Count == 1) { s.Holder = who.NetId; s.Rolling = false; s.Decor = 0; }
            else
            {
                float r = s.Top;
                s.Balls.RemoveAt(s.Count - 1);
                s.Decor = 0;
                piles.Add(new SnowPile { Id = nextId++, X = s.X, Z = s.Z, Balls = { r }, Owner = who.DisplayName ?? "", Holder = who.NetId });
            }
            Changed();
        }

        /// <summary>Someone sets down the ball they hold (radius r: it may have grown in their hands).</summary>
        public void Put(IAvatar who, int id, float x, float z, float r)
        {
            if (SharedWorld.Follower || who == null) return;
            var s = Find(id);
            if (s == null || s.Holder != who.NetId) return;
            Release(s, x, z, r);
            Changed();
        }

        void Release(SnowPile s, float x, float z, float r)
        {
            s.Holder = Snowballs.Nobody; s.Rolling = false;
            s.X = x; s.Z = z;
            s.Balls[0] = Math.Clamp(r, 0.05f, Snowballs.MaxR);
            // (into the water it melts away)
            if (Wet(x, z)) piles.Remove(s);
        }

        /// <summary>Someone puts the ball they hold on top of a pile.</summary>
        public void Stack(IAvatar who, int id, int onto, float r)
        {
            if (SharedWorld.Follower || who == null) return;
            var s = Find(id); var under = Find(onto);
            if (s == null || s.Holder != who.NetId || under == null) return;
            r = Math.Clamp(r, 0.05f, Snowballs.MaxR);
            if (Snowballs.StackProblem(under, r) != null) return;
            under.Balls.Add(r);
            under.Decor = 0;
            piles.Remove(s);
            Changed();
        }

        /// <summary>Someone switches between pushing the ball they hold and carrying it.</summary>
        public void Hold(IAvatar who, int id, bool roll, float r)
        {
            if (SharedWorld.Follower || who == null) return;
            var s = Find(id);
            if (s == null || s.Holder != who.NetId) return;
            r = Math.Clamp(r, 0.05f, Snowballs.MaxR);
            if (!roll && r > Snowballs.MaxCarry + 0.001f) return;
            s.Balls[0] = r;
            s.Rolling = roll;
            Changed();
        }

        /// <summary>Someone decorates a stack of two or three (anew), its face turned to `yaw`.</summary>
        public void Decorate(IAvatar who, int id, float yaw)
        {
            if (SharedWorld.Follower || who == null) return;
            var s = Find(id);
            if (s == null || !s.Decorable) return;
            s.Decor = Snowballs.NewDecor(rnd, s.Decor);
            s.Yaw = yaw;
            Changed();
        }

        /// <summary>Makes room for `n` more piles: the oldest lone balls lying about go first, then the oldest stacks.</summary>
        void Prune(int n)
        {
            while (piles.Count + n > Snowballs.MaxPiles)
            {
                var old = piles.Where(p => !p.Held).OrderBy(p => p.Count).ThenBy(p => p.Id).FirstOrDefault();
                if (old == null) break;
                piles.Remove(old);
            }
        }

        /// <summary>The authority, every frame: a newcomer hears the list, a held ball follows its holder (where it is if
        /// they go), and one whose holder left is let go of where it was.</summary>
        void Keep(float dt)
        {
            foreach (var o in SharedWorld.Others)
                if (known.Add(o.NetId)) SharedWorld.Tell(o, "snowmen", Snowballs.Pack(piles));
            known.RemoveWhere(id => !SharedWorld.Others.Any(o => o.NetId == id));
            bool changed = false;
            foreach (var s in piles)
            {
                if (!s.Held) continue;
                if (nodes.TryGetValue(s.Id, out var n) && n.Shown) { s.X = n.Root.GlobalPosition.X; s.Z = n.Root.GlobalPosition.Z; }
                if (Who(s.Holder) != null) { orphan.Remove(s.Id); continue; }
                orphan[s.Id] = orphan.GetValueOrDefault(s.Id) + dt;
                if (orphan[s.Id] > 3f)
                {
                    orphan.Remove(s.Id);
                    var f = Foot(s.X, s.Z);
                    Release(s, f.X, f.Z, nodes.TryGetValue(s.Id, out var gone) ? gone.R : s.Top);
                    changed = true;
                }
            }
            if (changed) { piles.RemoveAll(s => s.Count == 0); Changed(); }
        }

        void Changed()
        {
            Sync();
            SharedWorld.Tell(null, "snowmen", Snowballs.Pack(piles));
        }

        /// <summary>The list as the game that keeps the piles has it now.</summary>
        void Apply(List<SnowPile> list)
        {
            piles.Clear();
            piles.AddRange(list);
            nextId = Math.Max(nextId, piles.Count > 0 ? piles.Max(p => p.Id) + 1 : 1);
            waitT = 0f;
            Sync();
        }

        // ---- the piles in the world: one node each

        /// <summary>A pile: its balls, what it is decorated with, what one bumps into, and the interact key's use of it.</summary>
        sealed class PileNode : IInteractable
        {
            public SnowmenFeature F;
            public SnowPile Pile;
            public Node3D Root;
            public MeshInstance3D[] Balls;
            public MeshInstance3D Decor;
            public StaticBody3D Body;
            /// <summary>How big the held ball is drawn (a rolled one grows here as it goes), and how it has turned.</summary>
            public float R;
            public Basis Spin = Basis.Identity;
            public Vector3 Last;
            public bool Shown, Placed;
            /// <summary>How long a pushed ball has been held up by something in its way.</summary>
            public float Blocked;
            /// <summary>How far a pushed ball has rolled since it last pressed a stamp of its track into the snow.</summary>
            public float TrackAcc;
            public string Was;

            public Vector3 InteractPoint => Root.GlobalPosition;
            public float InteractRadius => Pile.Bottom + Reach;
            public Vector3 MarkerPoint => Root.GlobalPosition + Vector3.Up * (Pile.Height + 0.35f);
            public bool WhileHandsFull => true;

            public bool CanInteract(PlayerCharacter p)
            {
                if (Pile.Held || !F.PlayerFree(p)) return false;
                var held = F.Held;
                if (held == null) return Pile.Top <= Snowballs.MaxCarry + 0.001f && F.waitT <= 0f;
                return !held.Rolling && Snowballs.StackProblem(Pile, F.HeldRadius) == null;
            }

            public string InteractPrompt => F.Held != null ? Loc.T("Put it on top")
                : Pile.Count == 1 ? Loc.T("Pick up the snowball") : Loc.T("Take the top ball off");
            public string InteractTitle => Pile.Decor != 0 ? Loc.T("Snowman") : Loc.T("Snowball");
            public string InteractVerb => F.Held != null ? Loc.T("Put it on top") : Pile.Count == 1 ? Loc.T("Pick it up") : Loc.T("Take the top ball off");

            public void Interact(PlayerCharacter p) => F.Use(this, p);
        }

        void Use(PileNode n, PlayerCharacter p)
        {
            if (waitT > 0f) return;
            var held = Held;
            if (held == null)
            {
                if (!Ask("snow_take", n.Pile.Id.ToString(CultureInfo.InvariantCulture))) Take(Me, n.Pile.Id);
                if (!explainedCarry)
                {
                    explainedCarry = true;
                    world.Toast(Loc.T("Carry it to another snowball and press E to put it on top."));
                }
                return;
            }
            float r = HeldRadius;
            if (Snowballs.StackProblem(n.Pile, r) != null) return;
            if (!Ask("snow_stack", Args(held.Id, n.Pile.Id, r))) Stack(Me, held.Id, n.Pile.Id, r);
        }

        void Sync()
        {
            var ids = new HashSet<int>(piles.Select(p => p.Id));
            foreach (var id in nodes.Keys.Where(k => !ids.Contains(k)).ToList()) Drop(id);
            foreach (var s in piles)
            {
                string sig = Sig(s);
                if (nodes.TryGetValue(s.Id, out var n))
                {
                    n.Pile = s;
                    if (n.Was == sig) continue;
                    // (a held ball that is set down keeps where it was drawn last until the list says otherwise)
                    float r = n.R; var spin = n.Spin;
                    Drop(s.Id);
                    nodes[s.Id] = Create(s);
                    if (s.Held) { nodes[s.Id].R = Math.Max(s.Top, s.Rolling ? r : 0f); nodes[s.Id].Spin = spin; }
                    else nodes[s.Id].Spin = spin;
                    continue;
                }
                nodes[s.Id] = Create(s);
            }
        }

        /// <summary>What a pile's node is built from (a held ball's place is not: it follows its holder).</summary>
        static string Sig(SnowPile s) => s.Held
            ? FormattableString.Invariant($"held {s.Holder} {s.Rolling}")
            : FormattableString.Invariant($"{s.X:0.###} {s.Z:0.###} {s.Yaw:0.###} {s.Decor} {string.Join(",", s.Balls.Select(r => r.ToString("0.####", CultureInfo.InvariantCulture)))}");

        void Rebuild(SnowPile s)
        {
            Drop(s.Id);
            nodes[s.Id] = Create(s);
        }

        void Drop(int id)
        {
            if (!nodes.Remove(id, out var n)) return;
            world.Interactables.Remove(n);
            n.Root.QueueFree();
        }

        PileNode Create(SnowPile s)
        {
            var n = new PileNode { F = this, Pile = s, R = s.Top, Was = Sig(s) };
            n.Root = new Node3D { Name = "Snow_" + s.Id, Position = Foot(s.X, s.Z), Rotation = new Vector3(0, s.Yaw, 0) };
            AddChild(n.Root);
            n.Last = n.Root.Position;
            n.Balls = new MeshInstance3D[s.Count];
            for (int i = 0; i < s.Count; i++)
            {
                n.Balls[i] = new MeshInstance3D { Name = "Ball" + i, Mesh = SnowmanMeshes.Ball(s.Id + i), VisibilityRangeEnd = ShowRange };
                n.Root.AddChild(n.Balls[i]);
            }
            if (SnowmanMeshes.Decor(s.Balls, s.Decor) is Mesh dm)
            {
                n.Decor = new MeshInstance3D { Name = "Decor", Mesh = dm, VisibilityRangeEnd = ShowRange };
                n.Root.AddChild(n.Decor);
            }
            if (!s.Held)
            {
                Place(n);
                n.Body = new StaticBody3D { Name = "Body", CollisionLayer = Terrain.LayerProp, CollisionMask = 0 };
                n.Root.AddChild(n.Body);
                for (int i = 0; i < s.Count; i++)
                    n.Body.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = s.Balls[i] * 0.95f }, Position = new Vector3(0, Snowballs.CentreY(s.Balls, i), 0) });
                world.Interactables.Add(n);
            }
            return n;
        }

        /// <summary>Lays a lying pile's balls out over its foot.</summary>
        void Place(PileNode n)
        {
            var s = n.Pile;
            for (int i = 0; i < s.Count; i++)
            {
                // each ball turned its own way (a stack is not three of one), the decorated face to the front
                var turn = new Basis(Vector3.Up, Faceted.H(s.Id, 40 + i) * Mathf.Tau) * new Basis(Vector3.Right, (Faceted.H(s.Id, 50 + i) - 0.5f) * 0.6f);
                if (i == 0) turn = n.Spin * turn;
                n.Balls[i].Transform = new Transform3D(turn.Scaled(Vector3.One * s.Balls[i]), new Vector3(0, Snowballs.CentreY(s.Balls, i), 0));
            }
            n.Placed = true;
        }

        // ---- every frame: held balls follow their holders, pushed ones roll and grow

        void Draw(float dt)
        {
            var me = Me;
            var eye = me.GlobalPosition;
            foreach (var n in nodes.Values)
            {
                var s = n.Pile;
                if (!s.Held)
                {
                    bool show = Flat(n.Root.GlobalPosition - eye) < ShowRange;
                    if (n.Root.Visible != show) n.Root.Visible = show;
                    continue;
                }
                var who = Who(s.Holder);
                if (who == null || who.Rig == null || !IsInstanceValid(who.Rig)) { n.Root.Visible = false; n.Shown = false; continue; }
                n.Root.Visible = true;
                if (s.Rolling) Roll(n, who, dt);
                else Carry(n, who);
                n.Shown = true;
            }
            // the holders' arms, and how much the local player's ball slows them
            HoldPose(me, Held);
            foreach (var o in SharedWorld.Others) if (o.Rig != null && IsInstanceValid(o.Rig)) HoldPose(o, piles.Find(p => p.Holder == o.NetId));
            var mine = Held;
            me.Burden = mine == null ? 0f : (mine.Rolling ? 0.25f : 0.35f) + 0.65f * Snowballs.Size(HeldRadius);
            if (mine != null && mine.Id == heldId && nodes.TryGetValue(mine.Id, out var mn)) heldR = Math.Max(heldR, mn.R);
        }

        void HoldPose(IAvatar who, SnowPile held)
        {
            var rig = who.Rig;
            if (held != null)
            {
                rig.Hold = held.Rolling ? RigHold.Push : RigHold.Carry;
                rig.HoldSize = Snowballs.Size(nodes.TryGetValue(held.Id, out var n) ? n.R : held.Top);
            }
            else if (rig.Hold is RigHold.Carry or RigHold.Push) rig.Hold = RigHold.None;
        }

        /// <summary>A pushed ball: in front of the holder's feet, rolling over the ground as they go and growing on open
        /// snow. It stops against what is in the way; left behind, the local player lets go of it.</summary>
        void Roll(PileNode n, IAvatar who, float dt)
        {
            var fwd = who.FacingDir; fwd.Y = 0;
            if (fwd.LengthSquared() < 1e-6f) fwd = Vector3.Forward;
            fwd = fwd.Normalized();
            var g = who.Ground;
            var want = g + fwd * (PushGap + n.R);
            want = Foot(want.X, want.Z);
            var at = n.Placed ? n.Last : want;
            if (!n.Placed) { n.Placed = true; n.Last = want; at = want; }
            var step = want - at; step.Y = 0;
            float d = step.Length();
            if (d > 0.0005f)
            {
                // into something solid, or the water: it stays where it is
                var to = Foot(at.X + step.X, at.Z + step.Z);
                bool blocked = Wet(to.X, to.Z);
                if (!blocked && who == (IAvatar)Me) blocked = Blocked(to, n.R);
                n.Blocked = blocked ? n.Blocked + dt : 0f;
                if (!blocked)
                {
                    float grow = OpenSnow(to.X, to.Z) >= 0.5f ? d : 0f;
                    // the track it leaves in the snow behind it, along the way it is pushed
                    if (grow > 0f)
                    {
                        n.TrackAcc += d;
                        float stepLen = 0.1f + n.R * 0.2f;
                        if (n.TrackAcc >= stepLen)
                        {
                            n.TrackAcc = Mathf.Min(n.TrackAcc - stepLen, stepLen);
                            prints ??= world.Feature<Footprints>();
                            prints?.Track(to.X, to.Z, step / d, n.R * 1.15f, stepLen);
                        }
                    }
                    var axis = Vector3.Up.Cross(step / d);
                    n.Spin = new Basis(axis, d / Mathf.Max(n.R, 0.05f)).Orthonormalized() * n.Spin;
                    n.Spin = n.Spin.Orthonormalized();
                    n.R = Snowballs.Rolled(n.R, grow);
                    at = to;
                }
            }
            n.Last = at;
            n.Root.GlobalPosition = Foot(at.X, at.Z);
            n.Root.Rotation = Vector3.Zero;
            n.Balls[0].Transform = new Transform3D(n.Spin.Scaled(Vector3.One * n.R), new Vector3(0, n.R * 0.88f, 0));
            if (who == (IAvatar)Me && n.Blocked > 0.25f && Flat(want - at) > StuckAfter && Held is SnowPile mine && mine.Id == n.Pile.Id && waitT <= 0f)
            {
                world.Toast(Loc.T("The snowball is stuck."));
                heldR = Math.Max(heldR, n.R);
                LetGo(Me, mine, quiet: true);
            }
            if (who == (IAvatar)Me && n.R >= Snowballs.MaxR - 0.001f) world.Feature<Journal.JournalFeature>()?.Deed("big_snowball");
        }

        /// <summary>A carried ball: in both arms, in front of the chest.</summary>
        void Carry(PileNode n, IAvatar who)
        {
            var rig = who.Rig;
            var fwd = who.FacingDir; fwd.Y = 0;
            fwd = fwd.LengthSquared() > 1e-6f ? fwd.Normalized() : Vector3.Forward;
            var hands = (rig.HandPosition(-1) + rig.HandPosition(1)) * 0.5f;
            var c = hands + fwd * (n.R * 0.6f) + Vector3.Up * (n.R * 0.12f);
            n.Root.GlobalPosition = c - Vector3.Up * (n.R * 0.88f);
            n.Root.Rotation = Vector3.Zero;
            n.Balls[0].Transform = new Transform3D(n.Spin.Scaled(Vector3.One * n.R), new Vector3(0, n.R * 0.88f, 0));
            n.Placed = false;
        }

        // ---- the HUD's lines

        string whyNot;
        float whyNotT = -1f;

        /// <summary>What the snowball keys do here and now (Core/PlayerActions.cs).</summary>
        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            var p = Me;
            var held = Held;
            if (held != null)
            {
                float r = HeldRadius;
                if (held.Rolling)
                {
                    yield return PlayerAction.Key(Action, Loc.T("Let go of the snowball"), ActionSlot.Context, 4);
                    yield return PlayerAction.Key(GameInput.Interact, Loc.T("Pick it up"), ActionSlot.Context, 5,
                        r > Snowballs.MaxCarry ? Loc.T("Too heavy to lift") : null);
                }
                else
                {
                    if (w.Focus is not PileNode)
                    {
                        Cached(() => PutProblem(out _, out _));
                        yield return PlayerAction.Key(GameInput.Interact, Loc.T("Set the snowball down"), ActionSlot.Context, 4, Loc.T(whyNot));
                    }
                    yield return PlayerAction.Key(Action, Loc.T("Roll it along"), ActionSlot.Context, 5, r >= Snowballs.MaxR - 0.005f ? Loc.T("As big as it gets") : null);
                }
                yield break;
            }
            if (!PlayerFree(p)) yield break;
            if (Facing(p) is SnowPile near)
            {
                if (near.Count == 1) yield return PlayerAction.Key(Action, Loc.T("Roll the snowball on"), ActionSlot.Context, 6);
                else yield return PlayerAction.Key(Action, near.Decor != 0 ? Loc.T("Decorate it again") : Loc.T("Decorate the snowman"), ActionSlot.Context, 6);
                yield break;
            }
            // (only in the snowy north: elsewhere the key does nothing worth a line)
            var g = p.GlobalPosition;
            if (WorldLayout.Snow(g.X, g.Z) < 0.5f) yield break;
            Cached(() => RollProblem(out _, out _));
            yield return PlayerAction.Deed(Action, Loc.T("Roll a snowball"), "snowman", 14, Loc.T(whyNot));
        }

        /// <summary>(where a ball would go costs a few physics queries: asked a few times a second)</summary>
        void Cached(Func<string> ask)
        {
            if (time - whyNotT > 0.3f || time < whyNotT) { whyNotT = time; whyNot = ask(); }
        }

        // ---- new game / save / load

        void Clear()
        {
            foreach (var id in nodes.Keys.ToList()) Drop(id);
            piles.Clear();
            orphan.Clear();
            nextId = 1;
            heldId = -1;
        }

        public void NewGame() => Clear();

        public JsonNode Save()
        {
            var arr = new JsonArray();
            foreach (var s in piles)
            {
                // (a ball in someone's hands is saved lying where it is)
                float x = s.X, z = s.Z, r0 = s.Bottom;
                if (s.Held && nodes.TryGetValue(s.Id, out var n)) { var f = n.Root.GlobalPosition; x = f.X; z = f.Z; r0 = n.R; }
                var balls = new JsonArray();
                for (int i = 0; i < s.Count; i++) balls.Add((JsonNode)Math.Round(i == 0 ? r0 : s.Balls[i], 4));
                arr.Add(new JsonObject
                {
                    ["id"] = s.Id, ["x"] = Math.Round(x, 3), ["z"] = Math.Round(z, 3), ["yaw"] = Math.Round(s.Yaw, 3), ["decor"] = s.Decor, ["owner"] = s.Owner, ["balls"] = balls,
                });
            }
            return new JsonObject { ["piles"] = arr, ["next"] = nextId };
        }

        public void Load(JsonNode data)
        {
            Clear();
            if (data?["piles"] is JsonArray arr)
                foreach (var n in arr)
                {
                    if (n == null || n["balls"] is not JsonArray b) continue;
                    var balls = b.Select(v => Math.Clamp((float?)v ?? 0f, 0.05f, Snowballs.MaxR)).Take(Snowballs.MaxHigh).ToList();
                    if (balls.Count == 0) continue;
                    piles.Add(new SnowPile
                    {
                        Id = (int?)n["id"] ?? nextId++, X = (float?)n["x"] ?? 0f, Z = (float?)n["z"] ?? 0f, Yaw = (float?)n["yaw"] ?? 0f,
                        Decor = (int?)n["decor"] ?? 0, Owner = (string)n["owner"] ?? "", Balls = balls,
                    });
                }
            nextId = Math.Max((int?)data?["next"] ?? 1, piles.Count > 0 ? piles.Max(p => p.Id) + 1 : 1);
            Sync();
        }

        // ---- MCP

        public string StateKey => "snowmen";
        public JsonNode McpState()
        {
            var held = Held;
            return new JsonObject
            {
                ["piles"] = piles.Count(p => !p.Held), ["snowmen"] = piles.Count(p => !p.Held && p.Count >= 2),
                ["holding"] = held == null ? null : new JsonObject { ["id"] = held.Id, ["radius"] = Math.Round(HeldRadius, 3), ["rolling"] = held.Rolling },
                ["near"] = Facing(Me)?.Id,
            };
        }

        JsonObject Describe(SnowPile s)
        {
            var f = s.Held && nodes.TryGetValue(s.Id, out var n) ? n.Root.GlobalPosition : Foot(s.X, s.Z);
            var radii = new List<float>(s.Balls);
            if (s.Held && nodes.TryGetValue(s.Id, out var hn)) radii[0] = hn.R;
            var balls = new JsonArray();
            foreach (var r in radii) balls.Add((JsonNode)Math.Round(r, 3));
            return new JsonObject
            {
                ["id"] = s.Id, ["position"] = McpCtx.V3(f), ["balls"] = balls, ["height"] = Math.Round(Snowballs.Height(radii), 2), ["decorated"] = s.Decor != 0, ["decor"] = s.Decor,
                ["yaw"] = Math.Round(s.Yaw, 2), ["owner"] = s.Owner, ["held_by"] = s.Held ? Who(s.Holder)?.DisplayName ?? s.Holder.ToString(CultureInfo.InvariantCulture) : null,
                ["rolling"] = s.Held ? s.Rolling : null, ["distance"] = Math.Round(Flat(f - Me.GlobalPosition), 1),
            };
        }

        JsonObject Overview(int limit)
        {
            var p = Me.GlobalPosition;
            var arr = new JsonArray();
            foreach (var s in piles.OrderBy(s => Flat(Foot(s.X, s.Z) - p)).Take(limit)) arr.Add(Describe(s));
            var why = Held == null ? RollProblem(out _, out _) : null;
            var g = Me.GlobalPosition;
            return new JsonObject
            {
                ["count"] = piles.Count, ["piles"] = arr, ["holding"] = Held is SnowPile h ? Describe(h) : null,
                ["near"] = Facing(Me)?.Id, ["can_roll"] = Held == null && why == null, ["why_not"] = why,
                ["snow_here"] = Math.Round(OpenSnow(g.X, g.Z), 2), ["max_radius"] = Snowballs.MaxR, ["max_carry"] = Snowballs.MaxCarry,
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("snowman_list", "The snowballs and snowmen, nearest first: id, where, the balls' radii (bottom first), how tall, whether " +
                "decorated, who holds it (and whether they push it, rolling, or carry it). Also what the player holds, the pile their keys would " +
                "go to (near), whether they could start a snowball here (can_roll / why_not) and how deep the open snow is where they stand.",
                S.Object(("limit", S.Int("How many to list (default 8).", 1, 120))), (c, a) => McpToolResult.Json(Overview(a.Int("limit", 8))));
            r.Add("snowball_roll", "Rolls a snowball, as N then walking: starts a new one at the player's feet (or pushes on the lone ball in " +
                "front of them, or the one they hold), then walks forward for `seconds` (along the way the camera looks) or until it is `radius` " +
                "big, and lets go unless keep=true. It only grows on open snow (the north). Answers the ball as it lies.",
                S.Object(("seconds", S.Num("How long to push it (default 4).", 0, 60)), ("radius", S.Num("Stop when it is this big (metres; at most 0.55).")),
                    ("keep", S.Bool("Keep pushing it after (N lets go; E picks it up)."))), async (c, a) =>
                {
                    var p = Me;
                    if (Held is SnowPile h0 && !h0.Rolling) SetRolling(h0, true);
                    else if (Held == null)
                    {
                        if (Facing(p) is SnowPile near && near.Count == 1) { if (!Ask("snow_push", near.Id.ToString(CultureInfo.InvariantCulture))) Push(Me, near.Id); }
                        else
                        {
                            var why = RollProblem(out float x, out float z);
                            if (why != null) throw new McpToolException(why);
                            if (!Ask("snow_roll", Args(x, z))) StartBall(Me, x, z);
                        }
                    }
                    await c.WaitUntil(() => Rolling, 5, "the snowball (another game keeps them)");
                    int id = Held.Id;
                    double secs = a.Num("seconds", 4);
                    float want = (float)a.Num("radius", 9);
                    GameInput.Hold(GameInput.Forward, secs);
                    ulong end = Godot.Time.GetTicksMsec() + (ulong)(secs * 1000);
                    while (Godot.Time.GetTicksMsec() < end && Rolling && HeldRadius < want) await c.Frames(1);
                    Input.ActionRelease(Names.Of(GameInput.Forward));
                    GameInput.ReleaseHeld();
                    await c.Frames(3);
                    if (!a.Bool("keep", false) && Held is SnowPile h && h.Rolling) { LetGo(Me, h, quiet: true); await c.WaitUntil(() => Held == null, 5, "letting go"); }
                    await c.Frames(2);
                    var s = Find(id);
                    return McpToolResult.Json(s != null ? Describe(s) : new JsonObject { ["gone"] = true });
                }, mutates: true);
            r.Add("snowball_carry", "Picks up a snowball, as E by it: the lone ball (or a stack's top ball) with this id, or the one in front of " +
                "the player. It must be within reach (walk there) and no bigger than max_carry; a ball being pushed is picked up from the ground.",
                S.Object(("id", S.Int("Which pile (snowman_list)."))), async (c, a) =>
                {
                    if (Held is SnowPile h0)
                    {
                        if (!h0.Rolling) throw new McpToolException("already carrying one");
                        if (HeldRadius > Snowballs.MaxCarry) throw new McpToolException("too heavy to lift: roll it");
                        SetRolling(h0, false);
                    }
                    else
                    {
                        var s = a.OptInt("id") is int id ? Find(id) ?? throw new McpToolException("no such pile (snowman_list)") : Facing(Me) ?? throw new McpToolException("no snowball in reach");
                        if (s.Held) throw new McpToolException("somebody holds it");
                        if (Flat(Foot(s.X, s.Z) - Me.GlobalPosition) - s.Bottom > Reach + 0.4f) throw new McpToolException("not within reach: walk to it");
                        if (s.Top > Snowballs.MaxCarry) throw new McpToolException("too heavy to lift: roll it");
                        if (!Ask("snow_take", s.Id.ToString(CultureInfo.InvariantCulture))) Take(Me, s.Id);
                    }
                    await c.WaitUntil(() => Carrying, 5, "the snowball to be picked up");
                    await c.Frames(2);
                    return McpToolResult.Json(Overview(4));
                }, mutates: true);
            r.Add("snowball_put", "Puts down the snowball the player carries, as E: on top of the pile `on` (it must be within reach, lower " +
                "than three and its top no smaller than this ball), or on the ground in front of the player. Fails with the reason.",
                S.Object(("on", S.Int("The pile to put it on top of (snowman_list)."))), async (c, a) =>
                {
                    var held = Held ?? throw new McpToolException("not holding a snowball");
                    float r0 = HeldRadius;
                    if (a.OptInt("on") is int on)
                    {
                        var under = Find(on) ?? throw new McpToolException("no such pile (snowman_list)");
                        if (held.Rolling) throw new McpToolException("pick it up first (snowball_carry)");
                        if (Flat(Foot(under.X, under.Z) - Me.GlobalPosition) - under.Bottom > Reach + 0.4f) throw new McpToolException("not within reach: walk to it");
                        switch (Snowballs.StackProblem(under, r0))
                        {
                            case "full": throw new McpToolException("that one is three high already");
                            case "too_big": throw new McpToolException("too big to go on that one: the big balls go at the bottom");
                            case string w: throw new McpToolException(w);
                        }
                        if (!Ask("snow_stack", Args(held.Id, under.Id, r0))) Stack(Me, held.Id, under.Id, r0);
                    }
                    else
                    {
                        string why = held.Rolling ? null : PutProblem(out _, out _);
                        if (why != null) throw new McpToolException(why);
                        LetGo(Me, held, quiet: true);
                    }
                    await c.WaitUntil(() => Held == null, 5, "the snowball to be put down");
                    await c.Frames(2);
                    return McpToolResult.Json(Overview(4));
                }, mutates: true);
            r.Add("snowman_decorate", "Decorates a stack of two or three snowballs, as N by it: eyes, a nose, maybe a smile, buttons, twig arms, " +
                "a scarf and a hat, at random (again: other ones), the face turned to the player. The pile with this id or the one in front; within reach.",
                S.Object(("id", S.Int("Which pile (snowman_list)."))), async (c, a) =>
                {
                    var s = a.OptInt("id") is int id ? Find(id) ?? throw new McpToolException("no such pile (snowman_list)") : Facing(Me) ?? throw new McpToolException("no snowman in reach");
                    if (!s.Decorable) throw new McpToolException("only a stack of two or three can be decorated");
                    if (Flat(Foot(s.X, s.Z) - Me.GlobalPosition) - s.Bottom > Reach + 0.4f) throw new McpToolException("not within reach: walk to it");
                    int was = s.Decor;
                    DecorateNow(Me, s);
                    await c.WaitUntil(() => Find(s.Id) is SnowPile g && g.Decor != was, 5, "the decorations");
                    await c.Frames(2);
                    return McpToolResult.Json(Describe(Find(s.Id)));
                }, mutates: true);
        }
    }
}
