// Fishing. Fish are dark shapes under the surface wherever there is water (Model/FishSchool.cs: which fish swims where
// is a function of the seed and the clock, so every game sees the same ones without networking). Facing water, the
// interact key casts a line; the nearest fish comes for a look, nibbles at the float (wait...), then takes it under
// (pull!). The window is long and missing it costs nothing: the fish swims off and another comes. A catch is held up,
// written in the journal (Journal/JournalFeature.cs) and let go again, or kept (R): into the bag, to sell to a trader
// (Trade/). One key does all the rest. A kept fish is gone from the water till the next part of the day.
// Others see it too: the phase, the float and the fish travel in the player's state (AnglerState), and FishingGear draws
// the same for everyone. A fish that was held up and never went back was kept: that is how the other games know.
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Fishing
{
    [GameFeature("fishing", 345)]
    public sealed partial class FishingFeature : Node3D, IGameFeature, IInteractable, IMcpState, IActionSource
    {
        /// <summary>Fish are drawn this near the player; a fish this near the float may come for it.</summary>
        const float ViewRange = 46f, AttractRange = 7.5f, RiseRange = 32f;
        /// <summary>The shapes float just over the highest wave, like the ripples (Player/WaterFx.cs).</summary>
        const float ShadowLift = 0.07f;
        /// <summary>How far out the float lands, and how near the water one has to stand.</summary>
        const float CastMin = 1.2f, CastMax = 6.5f, BankMax = 4.5f;

        public static FishingFeature Current { get; private set; }

        sealed class View
        {
            public FishKey Key; public SwimFish Fish; public MeshInstance3D Node;
            public Vector2 Pos; public float Yaw, Fade, Pull, WagPhase, Length, RiseIn;
            public bool Gone, Placed;
        }

        sealed class Angler { public FishingGear Gear; public CharacterRig Rig; public AnglerState State; public float Seen, DipIn; }

        GameWorld world;
        ShaderMaterial shadowMat;
        readonly Dictionary<FishKey, View> views = new();
        readonly Dictionary<FishKey, SwimFish> stock = new();   // this part of the day's fish by slot (null: none there)
        readonly List<FishKey> dead = new();
        int stockPeriod = int.MinValue;
        /// <summary>The fish that were kept in this part of the day (FishKey.Code), by anyone.</summary>
        readonly HashSet<int> kept = new();
        float refreshIn;
        double frozenT, now;

        // ---- the player's own line
        FishingGear gear;
        FishPhase phase;
        float phaseT, interestIn, nextIn, biteLeft, spotIn;
        Vector2 floatAt;
        FishKey? target;
        int nibbles;
        FishSpecies caught; float caughtCm;
        Vector3? spot;
        bool auto, quick, keep, toldTooSoon;
        int casts, catches;
        string lastEvent = "";
        readonly Dictionary<FishKey, double> shy = new();        // fish that keep away for a while (until `now`)
        readonly Dictionary<int, Angler> others = new();
        readonly Random rnd = new();

        public FishPhase Phase => phase;

        public void Init(GameWorld w)
        {
            world = w;
            Current = this;
            Name = "Fishing";
            shadowMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/fish_shadow.gdshader"), RenderPriority = 1 };
            gear = new FishingGear();
            AddChild(gear);
            w.Interactables.Add(this);
        }

        public void NewGame() => Reset();
        public void Load(JsonNode data) => Reset();

        void Reset()
        {
            phase = FishPhase.None; target = null; caught = null; shy.Clear(); spot = null;
            foreach (var v in views.Values) v.Node.QueueFree();
            views.Clear(); stock.Clear(); kept.Clear(); stockPeriod = int.MinValue; refreshIn = 0f;
        }

        float Rnd(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        // ---------------------------------------------------------------- the fish one sees

        /// <summary>The seconds of the shared clock the fish swim by (it keeps running when the clock is frozen).</summary>
        double SwimClock => (world.Time.Day * 24.0 + world.Time.Hour) * 60.0 * world.Time.MinutesPerHour + frozenT;

        SwimFish StockAt(FishKey key)
        {
            if (kept.Contains(key.Code)) return null;
            if (!stock.TryGetValue(key, out var f)) stock[key] = f = FishSchool.Make(world.HF, WorldLayout.Seed, key, world.Time.Day, world.Time.Hour);
            return f;
        }

        /// <summary>How many fish UpdateViews works out in a frame at most (each reads the ground round its home).</summary>
        const int MakesPerFrame = 16;

        /// <summary>StockAt, making at most budget new ones: false, it is left for a later frame.</summary>
        bool Stocked(FishKey key, ref int budget, out SwimFish f)
        {
            f = null;
            if (kept.Contains(key.Code) || stock.TryGetValue(key, out f)) return true;
            if (budget <= 0) return false;
            budget--;
            f = StockAt(key);
            return true;
        }

        View NewView(FishKey key, SwimFish f)
        {
            // (bigger than the fish itself: it has to be seen from the bank, and a big one should look it)
            float len = 0.75f + f.Cm * 0.013f;
            var node = new MeshInstance3D
            {
                Name = "Fish", Mesh = FishMeshes.ShadowQuad(), MaterialOverride = shadowMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Scale = new Vector3(len * 0.6f * Mathf.Lerp(0.8f, 1.25f, Mathf.Clamp((f.Species.Wide - 0.1f) / 0.06f, 0f, 1f)), 1f, len),
            };
            AddChild(node);
            node.SetInstanceShaderParameter(Names.Of("fade"), 0f);
            node.SetInstanceShaderParameter(Names.Of("glow"), f.Species.Glows ? 1f : 0f);       // (the shader lights it by night)
            return new View { Key = key, Fish = f, Node = node, Length = len, WagPhase = Rnd(0f, 6f), RiseIn = Rnd(1f, 12f) };
        }

        /// <summary>Who has this fish at their float or on their line.</summary>
        Angler LuredBy(FishKey key, Angler me)
        {
            int code = key.Code;
            if (me.State.Phase != FishPhase.None && me.State.FishCode == code) return me;
            foreach (var o in others.Values) if (o.State.Phase != FishPhase.None && o.State.FishCode == code) return o;
            return null;
        }

        void UpdateViews(float dt, Angler me)
        {
            var t = world.Time;
            if (t.Frozen) frozenT += dt;
            int period = FishSchool.Period(t.Day, t.Hour);
            if (period != stockPeriod) { stockPeriod = period; stock.Clear(); kept.Clear(); refreshIn = 0f; }
            var eye = world.Player.GlobalPosition;
            refreshIn -= dt;
            if (refreshIn <= 0f)
            {
                refreshIn = 0.5f;
                // (a new period, or new water, asks for a good many fish at once: a few a frame, the rest in the next ones)
                int budget = MakesPerFrame; bool more = false;
                foreach (var v in views.Values)
                {
                    if (new Vector2(v.Fish.HomeX - eye.X, v.Fish.HomeZ - eye.Z).Length() > ViewRange + 8f) { v.Gone = true; continue; }
                    if (!Stocked(v.Key, ref budget, out var f)) more = true;
                    else if (f != v.Fish) v.Gone = true;
                }
                foreach (var key in FishSchool.Near(eye.X, eye.Z, ViewRange))
                {
                    if (views.ContainsKey(key)) continue;
                    if (!Stocked(key, ref budget, out var f)) { more = true; continue; }
                    if (f == null || new Vector2(f.HomeX - eye.X, f.HomeZ - eye.Z).Length() > ViewRange) continue;
                    views[key] = NewView(key, f);
                }
                if (more) refreshIn = 0f;
            }
            double clock = SwimClock;
            var rings = world.Feature<WaterFx>();
            foreach (var v in views.Values)
            {
                var (hx, hz, hyaw) = v.Fish.At(clock);
                var home = new Vector2(hx, hz);
                var by = v.Gone ? null : LuredBy(v.Key, me);
                float pullTo = 0f; bool hidden = false, thrash = false, nosing = false;
                var lure = home;
                if (by != null)
                {
                    var fl = new Vector2(by.State.FloatX, by.State.FloatZ);
                    var from = home - fl;
                    // (its nose at the float, coming from where it was)
                    lure = fl + (from.LengthSquared() > 1e-4f ? from.Normalized() : Vector2.Right) * (v.Length * 0.5f + 0.06f);
                    pullTo = 1f;
                    switch (by.State.Phase)
                    {
                        case FishPhase.Nibble: case FishPhase.Bite: nosing = true; break;
                        case FishPhase.Hooked: if (by.Gear.T < FishingGear.HookThrash) { thrash = true; lure = fl; } else hidden = true; break;
                        case FishPhase.Show: hidden = true; lure = fl; break;
                        case FishPhase.Release: hidden = by.Gear.T < FishingGear.ReleaseTime; lure = fl; break;
                    }
                }
                v.Pull = Mathf.MoveToward(v.Pull, pullTo, dt * (pullTo > v.Pull ? 0.5f * (target == v.Key ? 1f + 1.5f * Luck : 1f) : 0.7f));
                float k = v.Pull * v.Pull * (3f - 2f * v.Pull);
                var want = home.Lerp(lure, k);
                if (thrash) want += new Vector2(Mathf.Sin((float)now * 9f), Mathf.Cos((float)now * 7.3f)) * 0.25f;
                if (nosing && v.Pull >= 0.999f) want += (new Vector2(by.State.FloatX, by.State.FloatZ) - want).Normalized() * (0.04f * Mathf.Sin((float)now * 9f));
                var step = v.Placed ? want - v.Pos : Vector2.Zero;
                float speed = step.Length() / Mathf.Max(dt, 1e-4f);
                float yawTo = !v.Placed || speed < 0.05f ? (v.Placed ? v.Yaw : hyaw) : Mathf.Atan2(-step.X, -step.Y);
                if (by != null && v.Pull >= 0.999f && !thrash) { var d = new Vector2(by.State.FloatX, by.State.FloatZ) - want; yawTo = Mathf.Atan2(-d.X, -d.Y); }
                v.Yaw = v.Placed ? Mathf.LerpAngle(v.Yaw, yawTo, 1f - Mathf.Exp(-dt * (thrash ? 20f : 7f))) : yawTo;
                v.Pos = want; v.Placed = true;
                float surface = FishSchool.Surface(world.HF, want.X, want.Y);
                bool wet = !float.IsNaN(surface);
                v.Fade = Mathf.MoveToward(v.Fade, v.Gone || hidden || !wet ? 0f : 1f, dt * (hidden ? 8f : 1.6f));
                if (v.Gone && v.Fade <= 0f) { dead.Add(v.Key); continue; }
                v.WagPhase += dt * (3.5f + Mathf.Min(speed, 3f) * 5f + (thrash ? 18f : 0f));
                v.Node.Visible = v.Fade > 0.01f;
                if (!v.Node.Visible) continue;
                if (wet) v.Node.Position = new Vector3(want.X, surface + ShadowLift, want.Y);
                // now and then one comes up for a fly: a ring on the water, which is how one finds them from afar
                if (wet && by == null && v.Fade > 0.9f && (v.RiseIn -= dt) <= 0f)
                {
                    v.RiseIn = Rnd(7f, 18f);
                    if (new Vector2(want.X - eye.X, want.Y - eye.Z).Length() < RiseRange)
                        rings?.Ripple(new Vector3(want.X, surface, want.Y), 0.05f, 0.4f + v.Length * 0.3f, 1.5f, 0.45f);
                }
                v.Node.Rotation = new Vector3(0, v.Yaw, 0);
                v.Node.SetInstanceShaderParameter(Names.Of("fade"), v.Fade);
                v.Node.SetInstanceShaderParameter(Names.Of("wag_phase"), v.WagPhase);
                v.Node.SetInstanceShaderParameter(Names.Of("wag"), Mathf.Clamp(0.35f + speed * 0.6f, 0f, 1.6f));
            }
            if (dead.Count > 0)
            {
                foreach (var key in dead) { views[key].Node.QueueFree(); views.Remove(key); }
                dead.Clear();
            }
        }

        // ---------------------------------------------------------------- the others (Net/RemotePlayer.cs tells us)

        /// <summary>Another player's line, as their state has it. Called every frame while they are in the game.</summary>
        public void Remote(int id, CharacterRig rig, in AnglerState s)
        {
            if (!others.TryGetValue(id, out var a))
            {
                if (s.Phase == FishPhase.None) return;
                others[id] = a = new Angler { Gear = new FishingGear() };
                AddChild(a.Gear);
            }
            if (a.State.Phase == FishPhase.Show && s.Phase == FishPhase.None) { kept.Add(a.State.FishCode); refreshIn = 0f; }
            a.Rig = rig; a.State = s; a.Seen = 0f;
        }

        void DriveOthers(float dt)
        {
            List<int> gone = null;
            foreach (var (id, a) in others)
            {
                a.Seen += dt;
                bool left = a.Seen > 1f || a.Rig == null || !IsInstanceValid(a.Rig);
                if (left) a.State = default;
                if (a.State.Phase == FishPhase.Nibble)
                {
                    // (their nibbles are not sent one by one: the float dips now and then)
                    a.DipIn -= dt;
                    if (a.DipIn <= 0f) { a.DipIn = Rnd(0.7f, 1.4f); a.Gear.Dip(false); world.Feature<WaterFx>()?.Ripple(a.Gear.FloatPoint(world), 0.05f, 0.4f, 0.8f, 0.5f); }
                }
                a.Gear.Drive(world, left ? null : a.Rig, a.State, dt);
                if (left || (a.State.Phase == FishPhase.None && a.Seen > 0.5f)) (gone ??= new List<int>()).Add(id);
            }
            if (gone != null) foreach (int id in gone) { others[id].Gear.QueueFree(); others.Remove(id); }
        }

        // ---------------------------------------------------------------- the player's own line

        /// <summary>What the others are told (the player's state carries it).</summary>
        public AnglerState NetState => phase == FishPhase.None ? default : new AnglerState
        {
            Phase = phase, FloatX = floatAt.X, FloatZ = floatAt.Y, FishCode = target?.Code ?? 0,
            Species = caught ?? (target is FishKey k && views.TryGetValue(k, out var v) ? v.Fish.Species : null),
            Cm = caught != null ? caughtCm : target is FishKey k2 && views.TryGetValue(k2, out var v2) ? v2.Fish.Cm : 0f,
        };

        /// <summary>Can this player fish as they are now (reading: with the journal open, which holds the player still)?</summary>
        static bool Able(GameWorld w, PlayerCharacter p, bool reading = false) =>
            w.Mode == GameMode.Play && (p.Riding == null || p.Riding is Boats.Boat) && !p.Swimming && p.OnLadder == null && !p.Climbing && !p.OnCliff && (p.ControlsEnabled || reading) && (p.IsOnFloor() || p.Sitting || p.Riding is Boats.Boat);

        /// <summary>How fast the player goes: on foot, or in a rowboat (fishing from one that lies still or drifts).</summary>
        static float Going(PlayerCharacter p) => p.Riding is Boats.Boat b ? Mathf.Abs(b.Speed) * 1.5f : p.MoveSpeed;

        /// <summary>Where a cast from here would land: out over the first water ahead (null: no water to fish in ahead).</summary>
        Vector3? FindSpot(PlayerCharacter p) => SpotFrom(p.GlobalPosition, p.FacingDir);

        /// <summary>... from a point, the way f.</summary>
        public Vector3? SpotFrom(Vector3 o, Vector3 f)
        {
            float first = -1f, last = -1f;
            for (float d = CastMin; d <= CastMax + 0.01f; d += 0.25f)
            {
                bool wet = FishSchool.Depth(world.HF, o.X + f.X * d, o.Z + f.Z * d) >= 0.2f;
                if (first < 0f) { if (!wet) { if (d > BankMax) break; continue; } first = d; }
                if (!wet || d > first + 2.5f) break;
                last = d;
            }
            if (first < 0f) return null;
            float x = o.X + f.X * last, z = o.Z + f.Z * last;
            float y = FishSchool.Surface(world.HF, x, z);
            return float.IsNaN(y) || Mathf.Abs(y - o.Y) > 2.5f ? null : new Vector3(x, y, z);
        }

        void Go(FishPhase to) { phase = to; phaseT = 0f; }

        void Say(string what) { lastEvent = what; }

        /// <summary>Winds the line in.</summary>
        void Stop(string why)
        {
            if (phase == FishPhase.None) return;
            Say(why);
            Go(FishPhase.None);
            target = null; caught = null; auto = false; quick = false; keep = false;
            world.Feature<JournalFeature>()?.HideCard();
        }

        void Cast(Vector3 at)
        {
            floatAt = new Vector2(at.X, at.Z);
            target = null; caught = null;
            casts++;
            Say("cast");
            Go(FishPhase.Cast);
        }

        /// <summary>The fish that comes for the float: the nearest about that is not shy of it and that nobody else has.</summary>
        FishKey? PickFish()
        {
            View best = null; float bd = AttractRange * (1f + Luck);
            foreach (var v in views.Values)
            {
                if (v.Gone || v.Fade < 0.5f || (shy.TryGetValue(v.Key, out double until) && until > now)) continue;
                bool taken = false;
                foreach (var o in others.Values) if (o.State.Phase != FishPhase.None && o.State.FishCode == v.Key.Code) { taken = true; break; }
                if (taken) continue;
                float d = (v.Pos - floatAt).Length();
                if (d < bd) { bd = d; best = v; }
            }
            return best?.Key;
        }

        void Shy(float seconds) { if (target is FishKey k) shy[k] = now + seconds * (1f - Luck); }

        /// <summary>What a meal with heron's dill does for the angler (Cooking/Model/Meals.cs): the fish come from farther off and
        /// sooner, make less fuss about the bait and hold on to it longer. 0: nothing.</summary>
        float Luck => world.Player.Fed(Cooking.Model.Boost.Fish);

        void TickLine(float dt)
        {
            var p = world.Player;
            // (a line that is out stays out while one looks something up in the journal)
            bool able = Able(world, p, phase != FishPhase.None && world.Feature<JournalFeature>()?.IsOpen == true);
            if (phase == FishPhase.None)
            {
                spotIn -= dt;
                if (spotIn <= 0f) { spotIn = 0.1f; spot = able && Going(p) < 1.5f ? FindSpot(p) : null; }
                return;
            }
            phaseT += dt;
            var fl = new Vector3(floatAt.X, p.GlobalPosition.Y, floatAt.Y);
            if (!able || fl.DistanceTo(p.GlobalPosition) > CastMax + 4f) { Stop("stopped"); return; }
            // walking off winds the line in; with a fish in hand it goes back in the water first
            if (Going(p) > 0.5f)
            {
                if (phase == FishPhase.Show || (phase == FishPhase.Hooked && phaseT >= FishingGear.HookThrash)) Release();
                else if (phase != FishPhase.Release) { Stop("walked off"); return; }
            }
            View tv = target is FishKey tk && views.TryGetValue(tk, out var found) && !found.Gone ? found : null;
            var fx = world.Feature<WaterFx>();
            var water = gear.FloatPoint(world);
            switch (phase)
            {
                case FishPhase.Cast:
                    if (phaseT >= FishingGear.CastTime) { Go(FishPhase.Wait); interestIn = quick ? 0.2f : Rnd(1.0f, 3.0f) * (1f - Luck); }
                    break;
                case FishPhase.Wait:
                    if (target != null && tv == null) target = null;                      // (it went with the change of the hour)
                    if (target == null)
                    {
                        interestIn -= dt;
                        if (interestIn <= 0f) { target = PickFish(); interestIn = 1.5f; if (target != null) Say("a fish is coming"); }
                    }
                    else if (tv.Pull >= 0.999f)
                    {
                        Go(FishPhase.Nibble);
                        nibbles = quick ? 1 : 1 + rnd.Next(Luck > 0.4f ? 1 : Luck > 0f ? 2 : 3);
                        nextIn = 0.5f;
                    }
                    break;
                case FishPhase.Nibble:
                    if (tv == null) { target = null; Go(FishPhase.Wait); interestIn = 2f; break; }
                    nextIn -= dt;
                    if (nextIn > 0f) break;
                    if (nibbles > 0)
                    {
                        nibbles--;
                        nextIn = Rnd(0.75f, 1.5f) * (1f - 0.5f * Luck);
                        gear.Dip(false);
                        fx?.Ripple(water, 0.05f, 0.45f, 0.8f, 0.55f);
                        Say("nibble");
                    }
                    else
                    {
                        // it takes the float under: now. The big ones are a little quicker to let go again
                        float big = (tv.Fish.Cm - tv.Fish.Species.MinCm) / Mathf.Max(1f, tv.Fish.Species.MaxCm - tv.Fish.Species.MinCm);
                        biteLeft = (1.9f - 0.5f * big) * (1f + 1.5f * Luck);
                        Go(FishPhase.Bite);
                        fx?.Ripple(water, 0.1f, 0.9f, 1.0f, 0.7f);
                        fx?.Flick(water, 4, 0.6f);
                        Say("bite");
                    }
                    break;
                case FishPhase.Bite:
                    if (tv == null) { target = null; Go(FishPhase.Wait); interestIn = 2f; break; }
                    if (auto && phaseT > 0.35f) { Hook(tv); break; }
                    biteLeft -= dt;
                    if (biteLeft <= 0f)
                    {
                        // too late: it has the bait and is off. Nothing lost: the float comes up and another fish will come
                        Shy(25f);
                        target = null;
                        Go(FishPhase.Wait); interestIn = Rnd(2f, 4f) * (1f - Luck);
                        fx?.Ripple(water, 0.1f, 0.7f, 0.9f, 0.5f);
                        Events.Emit(Events.Toast, Loc.T("It got away. Wait for the next one..."));
                        Say("got away");
                    }
                    break;
                case FishPhase.Hooked:
                    if (phaseT >= FishingGear.HookedTime)
                    {
                        Go(FishPhase.Show);
                        catches++;
                        Say("caught");
                        bool snowy = FishSchool.Snowy(floatAt.X, floatAt.Y);
                        world.Feature<JournalFeature>()?.NoteFish(caught, caughtCm, FishSchool.NameAt(world.HF, floatAt.X, floatAt.Y), snowy);
                        if (p.Riding is Boats.Boat) world.Feature<JournalFeature>()?.Deed("boat_fish");
                    }
                    break;
                case FishPhase.Show:
                    // round to whoever is looking, to show it off (from a seat one stays as one sits)
                    if (!p.Sitting && p.Riding == null && GetViewport()?.GetCamera3D() is Camera3D cam) Turn(p, cam.GlobalPosition, dt * 6f);
                    if (auto && phaseT > 2.5f && !(keep && Keep() == null)) Release();
                    break;
                case FishPhase.Release:
                    if (!p.Sitting && p.Riding == null) Turn(p, fl, dt * 16f);              // and back to the water, to put it in again
                    if (phaseT >= FishingGear.ReleaseTime + 0.15f)
                    {
                        Shy(45f);
                        Stop("let go");
                    }
                    break;
            }
        }

        /// <summary>Turns the player toward a point, a little at a time.</summary>
        static void Turn(PlayerCharacter p, Vector3 to, float by)
        {
            var d = to - p.GlobalPosition;
            if (d.X * d.X + d.Z * d.Z < 0.04f) return;
            p.Facing = Mathf.LerpAngle(p.Facing, Mathf.Atan2(-d.X, -d.Z), 1f - Mathf.Exp(-by));
        }

        void Hook(View tv)
        {
            caught = tv.Fish.Species; caughtCm = tv.Fish.Cm;
            Go(FishPhase.Hooked);
            Say("hooked");
        }

        void Release()
        {
            if (phase == FishPhase.Release) return;
            world.Feature<JournalFeature>()?.HideCard();
            Go(FishPhase.Release);
            Say("letting go");
        }

        /// <summary>The fish held up goes into the bag instead of back into the water. Null, or why not (English).</summary>
        public string Keep()
        {
            if (phase != FishPhase.Show || caught == null) return Loc.N("You have no fish in your hands.");
            if (world.Feature<BagFeature>() is not BagFeature bag) return Loc.N("You have no bag.");
            if (bag.Put(BagItems.FishId(caught.Id)) <= 0) return Loc.N("No more room in your bag for this: {0}");
            if (target is FishKey k) { kept.Add(k.Code); refreshIn = 0f; }
            Kept++;
            Stop("kept");
            return null;
        }

        // ---- for who fishes by themselves for a while (Agents/AgentJobs.Fish.cs)

        /// <summary>A fish one can see: which it is (FishKey.Code), its kind, how long, where, and whether it keeps off just now.</summary>
        public readonly record struct Seen(int Code, FishSpecies Species, float Cm, Vector2 At, bool Shy);

        /// <summary>The fish in sight now.</summary>
        public List<Seen> InSight()
        {
            var l = new List<Seen>();
            foreach (var v in views.Values) if (!v.Gone && v.Fade >= 0.5f) l.Add(new Seen(v.Key.Code, v.Fish.Species, v.Fish.Cm, v.Pos, shy.TryGetValue(v.Key, out double until) && until > now));
            return l;
        }

        /// <summary>The fish on the line or in the hands, the number held up so far and of those kept; whether one is coming for the float.</summary>
        public (FishSpecies Species, float Cm)? Holding => caught != null ? (caught, caughtCm) : null;
        public int Catches => catches;
        public int Kept { get; private set; }
        public bool Tempted => target != null;
        /// <summary>With a line that pulls by itself: is what it brings up kept (else it goes back)?</summary>
        public void KeepIt(bool on) => keep = on;

        /// <summary>Casts where the player faces, and pulls at the bite. Null, or why not (English).</summary>
        public string CastOut()
        {
            var p = world.Player;
            if (phase != FishPhase.None) return "a line is out already";
            if (!Able(world, p)) return "you cannot fish as you are now (riding, swimming, climbing or in the air)";
            if (FindSpot(p) is not Vector3 at) return "no water to fish in ahead";
            Cast(at);
            auto = true; quick = false; keep = false;
            return null;
        }

        /// <summary>Winds in a line nothing has taken yet.</summary>
        public void WindIn() { if (phase is FishPhase.Cast or FishPhase.Wait or FishPhase.Nibble) Stop("wound in"); }

        /// <summary>The interact key: cast, pull, let go, or wind in.</summary>
        void Press()
        {
            var p = world.Player;
            switch (phase)
            {
                case FishPhase.None:
                    spot = Able(world, p) ? FindSpot(p) : null;
                    if (spot is Vector3 at) Cast(at);
                    break;
                case FishPhase.Wait:
                    Stop("wound in");
                    break;
                case FishPhase.Nibble:
                    // too soon: it darts off, and comes back (or another does)
                    Shy(5f);
                    target = null;
                    Go(FishPhase.Wait); interestIn = 2f;
                    world.Feature<WaterFx>()?.Ripple(gear.FloatPoint(world), 0.1f, 0.8f, 0.9f, 0.55f);
                    if (!toldTooSoon) { toldTooSoon = true; Events.Emit(Events.Toast, Loc.T("Too soon! Wait until the float goes under.")); }
                    Say("too soon");
                    break;
                case FishPhase.Bite:
                    if (target is FishKey k && views.TryGetValue(k, out var tv)) Hook(tv);
                    break;
                case FishPhase.Show:
                    Release();
                    break;
            }
        }

        public void Tick(double delta)
        {
            if (world?.Player == null) return;
            float dt = (float)Math.Min(delta, 0.1);
            now += dt;
            if (phase == FishPhase.Show && caught != null && GameInput.JustPressed(KeepKey) && world.Mode == GameMode.Play)
            {
                string name = caught.Name;
                if (Keep() is string why) world.Toast(Loc.F(why, Loc.T(name)));
            }
            TickLine(dt);
            var me = new Angler { Gear = gear, State = NetState };
            DriveOthers(dt);
            UpdateViews(dt, me);
            gear.Drive(world, world.Player.Rig, me.State, dt);
        }

        // ---------------------------------------------------------------- the interact key

        public Vector3 InteractPoint
        {
            get
            {
                var p = world.Player;
                // with a line out the key is ours whatever else is near: right under the player's nose
                if (phase != FishPhase.None) return p.GlobalPosition + p.FacingDir * 0.01f;
                return spot ?? new Vector3(0, -1000f, 0);
            }
        }
        public float InteractRadius => phase == FishPhase.None ? CastMax + 1f : 1f;
        /// <summary>From a rowboat too (Boats/BoatsFeature.cs).</summary>
        public bool WhileRiding => world.Player.Riding is Boats.Boat;
        const string KeepKey = GameInput.Rotate;

        /// <summary>The HUD (Core/PlayerActions.cs): with a line out, how it is wound in (the key itself is the prompt); with a
        /// fish in hand, that one may keep it.</summary>
        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (phase == FishPhase.Show && caught != null)
                yield return PlayerAction.Key(KeepKey, Loc.T("Keep it"), ActionSlot.Focus, -90, w.Feature<BagFeature>()?.Bag.Room(BagItems.FishId(caught.Id)) > 0 ? null : Loc.T("your bag is full of them"));
            if (phase is FishPhase.Wait or FishPhase.Nibble or FishPhase.Bite or FishPhase.Hooked)
                yield return PlayerAction.Note(w.Player.Riding is Boats.Boat ? Loc.T("Row off to wind in") : Loc.T("Walk off to wind in"));
        }

        public string InteractPrompt => phase switch
        {
            FishPhase.None => Loc.T("Cast a line"),
            FishPhase.Wait => target != null ? Loc.T("Wind in   (a fish is coming...)") : Loc.T("Wind in"),
            FishPhase.Nibble => Loc.T("Wait for it..."),
            FishPhase.Bite => Loc.T("PULL!"),
            FishPhase.Show => Loc.T("Let it go"),
            _ => "...",
        };
        public bool CanInteract(PlayerCharacter p) => phase switch
        {
            FishPhase.None => spot != null && Able(world, p),
            FishPhase.Wait or FishPhase.Nibble or FishPhase.Bite or FishPhase.Show => true,
            _ => false,
        };
        public void Interact(PlayerCharacter p) => Press();

        // ---------------------------------------------------------------- MCP

        public string StateKey => "fishing";
        public JsonNode McpState()
        {
            var o = new JsonObject
            {
                ["phase"] = phase.ToString().ToLowerInvariant(), ["phase_seconds"] = Math.Round(phaseT, 2), ["last"] = lastEvent,
                ["can_cast"] = phase == FishPhase.None && spot != null, ["spot"] = spot is Vector3 s ? McpCtx.V3(s) : null,
                ["casts"] = casts, ["catches"] = catches, ["fish_in_sight"] = views.Count,
            };
            if (phase != FishPhase.None)
            {
                float fy = FishSchool.Surface(world.HF, floatAt.X, floatAt.Y);
                o["float"] = McpCtx.V3(new Vector3(floatAt.X, float.IsNaN(fy) ? 0f : fy, floatAt.Y));
                o["prompt"] = InteractPrompt;
                if (target is FishKey k && views.TryGetValue(k, out var v)) o["fish"] = new JsonObject { ["species"] = v.Fish.Species.Id, ["cm"] = v.Fish.Cm, ["at_float"] = v.Pull >= 0.999f };
                if (caught != null) o["caught"] = new JsonObject { ["species"] = caught.Id, ["name"] = caught.Name, ["cm"] = caughtCm };
            }
            return o;
        }

        public void RegisterMcp(McpRegistry reg)
        {
            reg.AddSync("fish_list", "The fish near the player (the dark shapes in the water): species, length in cm, where each is now, the kind " +
                "of water (pond, lake, river, sea) and how far away. Which fish swim where depends on the world's seed, the water, the " +
                "time of day (dawn 5-8, day 8-18, dusk 18-21, night) and whether it is the snowy north. 'species' lists every kind there is.",
                S.Object(("radius", S.Num("how far from the player to look (default 40, at most 46)", 1, 46)), ("species", S.Bool("also list every species (default false)"))), (c, a) =>
            {
                var p = c.W.Player.GlobalPosition;
                float r = (float)a.Num("radius", 40);
                var list = new List<View>();
                foreach (var v in views.Values) if (!v.Gone && new Vector2(v.Pos.X - p.X, v.Pos.Y - p.Z).Length() <= r) list.Add(v);
                list.Sort((x, y) => (x.Pos - new Vector2(p.X, p.Z)).LengthSquared().CompareTo((y.Pos - new Vector2(p.X, p.Z)).LengthSquared()));
                var arr = new JsonArray();
                foreach (var v in list)
                    arr.Add(new JsonObject
                    {
                        ["species"] = v.Fish.Species.Id, ["cm"] = v.Fish.Cm, ["x"] = Math.Round(v.Pos.X, 2), ["z"] = Math.Round(v.Pos.Y, 2),
                        ["water"] = v.Fish.Water.ToString().ToLowerInvariant(), ["distance"] = Math.Round((v.Pos - new Vector2(p.X, p.Z)).Length(), 1),
                        ["whopper"] = v.Fish.Species.Whopper(v.Fish.Cm), ["shy"] = shy.TryGetValue(v.Key, out double until) && until > now,
                    });
                var o = new JsonObject { ["time"] = FishKinds.TimeOf(c.W.Time.Hour).ToString().ToLowerInvariant(), ["near"] = arr };
                if (a.Bool("species", false))
                {
                    var all = new JsonArray();
                    foreach (var s in FishKinds.All.All)
                        all.Add(new JsonObject { ["id"] = s.Id, ["name"] = s.Name, ["where"] = s.Where, ["min_cm"] = s.MinCm, ["max_cm"] = s.MaxCm });
                    o["species"] = all;
                }
                return McpToolResult.Json(o);
            });
            reg.AddSync("fish_cast", "Casts the player's line into the water they face (as the interact key does when the prompt says 'Cast a " +
                "line'). With x, z the player is first stood on the bank by that point of the water, facing it (take a fish's x, z from " +
                "fish_list). 'auto' pulls when the float goes under and lets the fish go again after a moment ('keep': puts it in the bag instead, to sell); 'quick' makes the fish come " +
                "at once. Then watch game_state's 'fishing' (phase: cast, wait, nibble, bite, hooked, show, release) or use fish_pull and fish_keep.",
                S.Object(("x", S.Num("fish near this x (optional)")), ("z", S.Num("fish near this z (optional)")),
                    ("auto", S.Bool("pull at the bite and let go by itself (default false)")), ("keep", S.Bool("with auto: keep the fish for the bag (default false)")),
                    ("quick", S.Bool("the fish comes at once, one nibble (default false)"))), (c, a) =>
            {
                var p = c.W.Player;
                if (phase != FishPhase.None) Stop("stopped");
                if (a.Has("x") && a.Has("z"))
                {
                    float x = (float)a.Num("x", 0), z = (float)a.Num("z", 0);
                    if (FishSchool.Depth(world.HF, x, z) <= 0f) throw new McpToolException($"there is no water at ({x:0.#}, {z:0.#})");
                    // the nearest dry (or ankle deep) ground round the point, a cast away
                    Vector3? stand = null;
                    foreach (float r in new[] { 3f, 3.75f, 4.5f, 2.25f, 5.25f, 6f })
                    {
                        for (int i = 0; i < 24 && stand == null; i++)
                        {
                            float ang = Mathf.Tau * i / 24f, sx = x + Mathf.Cos(ang) * r, sz = z + Mathf.Sin(ang) * r;
                            if (FishSchool.Depth(world.HF, sx, sz) > 0.05f) continue;
                            float gy = world.HF.Height(sx, sz);
                            if (Mathf.Abs(gy - FishSchool.Surface(world.HF, x, z)) < 1.5f) stand = new Vector3(sx, gy + 0.05f, sz);
                        }
                        if (stand != null) break;
                    }
                    if (stand is not Vector3 at) throw new McpToolException("no bank within a cast of that point: pick a point nearer the shore");
                    if (p.Seated != null) p.StandUp(now: true);
                    p.Teleport(at, Mathf.Atan2(-(x - at.X), -(z - at.Z)));
                }
                spot = FindSpot(p);
                if (spot is not Vector3 land) throw new McpToolException("no water to fish in ahead of the player (stand on a bank, facing the water, or pass x and z)");
                if (!Able(world, p) && !(a.Has("x") && a.Has("z"))) throw new McpToolException("the player cannot fish now (riding, swimming, climbing or in the air)");
                auto = a.Bool("auto", false); quick = a.Bool("quick", false);
                bool au = auto, qu = quick;
                Cast(land);
                auto = au; quick = qu; keep = a.Bool("keep", false);
                return McpToolResult.Json(McpState());
            });
            reg.AddSync("fish_pull", "Presses the fishing key: pulls when the float is under (phase bite), lets the fish go while it is held up " +
                "(phase show), winds the line in while waiting; during a nibble it is too soon and scares the fish off.", S.Object(), (c, a) =>
            {
                if (phase == FishPhase.None) throw new McpToolException("no line out: fish_cast first");
                var was = phase;
                Press();
                var o = (JsonObject)McpState();
                o["was"] = was.ToString().ToLowerInvariant();
                return McpToolResult.Json(o);
            });
            reg.AddSync("fish_keep", "Keeps the fish the player is holding up (phase show): it goes into the bag, to sell to a trader (trader_list). " +
                "A bag holds a few of each kind.", S.Object(), (c, a) =>
            {
                string id = caught?.Id, name = caught?.Name;
                if (Keep() is string why) throw new McpToolException(string.Format(System.Globalization.CultureInfo.InvariantCulture, why, name));
                var o = (JsonObject)McpState();
                o["kept"] = BagItems.FishId(id); o["in_bag"] = world.Feature<BagFeature>().Bag.Count(BagItems.FishId(id));
                return McpToolResult.Json(o);
            });
        }
    }
}
