// Cooking (what comes of what: Model/Recipes.cs). At any fire that burns (World/Hearths.cs) Y opens the cooking page
// (CookingScreen.cs): one herb from the town shops and up to three things to eat out of the bag. The cook then stands at the fire
// with a pan (RigPose.Cook) for a few seconds; what went in is only used up when it is done, so walking off costs nothing. The
// A bottle of water from a spring (Springs/) in it as well makes it stronger; the empty bottle comes back. The
// dishes go into the bag and are eaten there (or with Y while they are still warm): Meals (Model/Meals.cs) has what they do and for
// how long, BoostChips.cs shows it on the screen.
// The pan and the dish follow from a rig's pose, so the other players see somebody cook and eat and nothing of it is sent; what one
// ate is in the bag's file and nobody else's business.
// MCP: cook_state, cook, meal_eat, game_state.cooking.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Characters;
using Hearthwick.Cooking.Model;
using Hearthwick.Core;
using Hearthwick.Fishing;
using Hearthwick.Friends;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.SeaLife;
using Hearthwick.UI;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Cooking
{
    [GameFeature("cooking", 353)]
    public sealed partial class CookingFeature : Node3D, IGameFeature, IActionSource, IMcpState
    {
        const string Action = Recipes.Action;
        /// <summary>How long a pan takes, a dish to eat, and how long a dish just made is offered warm (seconds).</summary>
        public const float CookTime = 4.5f, EatTime = 2.4f, WarmTime = 20f;
        /// <summary>How far from the fire the cook stands (metres), so the pan hangs over its edge.</summary>
        const float StandOff = 1.3f;
        const int Puffs = 48;

        GameWorld world;
        CookingScreen screen;
        BoostChips chips;
        bool controlsWere = true, pointerWas;
        Hearth near;
        float lookT, keepT;

        // what the player is at
        enum Doing { Nothing, Up, Cook, Eat }
        Doing doing;
        float t;
        string herb, water, eaten;
        string[] with = Array.Empty<string>();
        Hearth fire;
        string warm;
        float warmT;

        public Bag Bag => world.Feature<BagFeature>()?.Bag;
        public bool IsOpen => screen != null && screen.Visible;
        public bool Busy => doing != Doing.Nothing;
        /// <summary>The fire one could cook at from here (null: none).</summary>
        public Hearth Near => near;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Cooking";
            GameInput.Define(Action, Key.Y);
            if (DisplayServer.GetName() == "headless") return;
            var b = new MeshBuilder();
            b.Lump(Vector3.Zero, 1f, Colors.White, 5, 1, 0.12f);
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/sparkle.gdshader"), RenderPriority = 1 };
            mat.SetShaderParameter(Names.Of("glow"), 1f);
            steam = new Swarm("Steam", b.ToMesh(), mat, Puffs);
            AddChild(steam.Node);
            steam.Node.Visible = false;
            for (int i = 0; i < puffs.Length; i++) puffs[i] = new Puff();
            for (int i = 0; i < voices.Length; i++) AddChild(voices[i] = new AudioStreamPlayer3D { UnitSize = 4f, MaxDistance = 30f });
            world.AfterStart(() => { _ = CookingMeshes.Pan(null); _ = CookingMeshes.Spoon; SeaSound.Get(ref sizzleSound, CookSounds.RenderSizzle); SeaSound.Get(ref doneSound, CookSounds.RenderDone); SeaSound.Get(ref eatSound, CookSounds.RenderEat); });
        }

        public void NewGame() { Close(); Stop(); warm = null; near = null; }
        public void Load(JsonNode data) => NewGame();

        // ---------------------------------------------------------------- may one?

        /// <summary>Why nobody can cook or sit down to eat like this (English, Loc.N), or null.</summary>
        string Hindered()
        {
            var p = world.Player;
            if (world.Mode != GameMode.Play || p.Fainted || p.Spirit != null) return Loc.N("Not now");
            if (p.Riding != null) return Loc.N("Get down first");
            if (p.Swimming || p.Diving) return Loc.N("Not in the water");
            if (p.OnLadder != null || p.Climbing || p.OnCliff || p.Gliding) return Loc.N("Not now");
            if (p.InBed) return Loc.N("Not now");
            if (p.HandsFull) return Loc.N("Your hands are full");
            if (FishingFeature.Current?.NetState is { Phase: not FishPhase.None }) return Loc.N("Wind in your line first");
            return null;
        }

        /// <summary>Why one cannot cook here and now (English, Loc.N), or null.</summary>
        public string Problem()
        {
            if (Hindered() is string why) return why;
            return Hearths.Near(world.Player.GlobalPosition) == null ? Loc.N("There is no fire here to cook at") : null;
        }

        /// <summary>Why this cannot be cooked from what is in the bag (English, Loc.N), or null.</summary>
        public string Lacking(string herb, IReadOnlyList<string> with, string water = null)
        {
            var (meal, count, why) = Recipes.Cook(herb, with, water);
            if (why != null) return why;
            if (Bag == null || !Bag.Has(herb) || water != null && !Bag.Has(water) || with.GroupBy(x => x).Any(g => Bag.Count(g.Key) < g.Count())) return Loc.N("You haven't got all of that any more");
            if (Bag.Room(meal) < count) return Loc.N("There's no room in your bag for so much of it. Eat some first");
            return null;
        }

        // ---------------------------------------------------------------- cooking

        /// <summary>Puts the pan on the fire (water: a bottle that goes in as well): null, or why not (English, Loc.N).</summary>
        public string Cook(string herb, IReadOnlyList<string> with, string water = null)
        {
            if (Busy) return Loc.N("Not now");
            if (Problem() is string why) return why;
            if (Lacking(herb, with, water) is string lack) return lack;
            fire = Hearths.Near(world.Player.GlobalPosition);
            this.herb = herb; this.with = with.ToArray(); this.water = water;
            warm = null;
            t = 0f;
            if (world.Player.Seated != null) { world.Player.StandUp(); doing = Doing.Up; }
            else Begin();
            return null;
        }

        void Begin()
        {
            doing = Doing.Cook; t = 0f;
            world.Player.Rig.Pose = RigPose.Cook;
            Hold(world.Player).Pan = CookingMeshes.Pan(herb);
        }

        /// <summary>It is done: what went in is taken, what came out is in the bag.</summary>
        void Done()
        {
            var (meal, count, _) = Recipes.Cook(herb, with, water);
            Stop();
            if (Lacking(herb, with, water) is string why) { world.Toast(Loc.T(why)); return; }
            Bag.Take(herb);
            foreach (var x in with) Bag.Take(x);
            // (the bottle is empty again, and good for the next climb)
            if (water != null) { Bag.Take(water); world.Feature<BagFeature>().Put(BagItems.GlassBottle, quiet: true); }
            world.Feature<BagFeature>().Put(meal, count);
            Bag.Meals.Cooked.Add(meal);
            Bag.Touch();
            warm = meal; warmT = WarmTime;
            Sound(ref doneSound, CookSounds.RenderDone, world.Player.GlobalPosition + Vector3.Up, 1f, 0.6f);
            var j = world.Feature<Journal.JournalFeature>();
            j?.Deed("cook");
            if (Recipes.Of(meal).Dish.Of == Food.All) j?.Deed("feast");
            if (Recipes.Herbs.All.All(h => Bag.Meals.Cooked.Any(c => Recipes.Of(c).Herb == h))) j?.Deed("every_herb");
        }

        /// <summary>Puts the pan (or the dish) down.</summary>
        void Stop()
        {
            if (world?.Player?.Rig is CharacterRig rig && rig.Pose is RigPose.Cook or RigPose.Eat) world.Player.Rig.Pose = RigPose.Normal;
            doing = Doing.Nothing; fire = null; t = 0f;
        }

        // ---------------------------------------------------------------- eating

        /// <summary>Why one cannot eat this now (English, Loc.N), or null.</summary>
        public string EatProblem(string id)
        {
            var h = Recipes.Of(id).Herb;
            if (h == null || Bag == null || !Bag.Has(id)) return Loc.N("You have none of that");
            var p = world.Player;
            if (p.Fainted || p.Spirit != null || p.Gliding || p.OnCliff || Busy) return Loc.N("Not now");
            if (p.Diving) return Loc.N("Not under water");
            if (!Bag.Meals.CanEat(h.Boost, Recipes.StarsOf(id))) return Loc.N("You're full of that. Let it wear off a little first");
            return null;
        }

        /// <summary>Eats a helping: null, or why not (English, Loc.N).</summary>
        public string Eat(string id)
        {
            if (EatProblem(id) is string why) return why;
            var h = Recipes.Of(id).Herb;
            var p = world.Player;
            bool cosy = Hearths.Near(p.GlobalPosition) != null || world.Feature<Household.HouseholdFeature>()?.AtTable == true;
            Bag.Take(id);
            Bag.Meals.Eat(h.Boost, Recipes.StarsOf(id), cosy);
            Bag.Touch();
            p.Meals = Bag.Meals;
            if (!Bag.Has(id) && warm == id) warm = null;
            var r = Bag.Meals.Get(h.Boost);
            world.Toast(Loc.F("{0}: {1} ({2})", Loc.T(Meals.Called(h.Boost)), Meals.Does(h.Boost, r.Stars), Clock(r.Left)));
            Sound(ref eatSound, CookSounds.RenderEat, p.GlobalPosition + Vector3.Up * 1.2f, 1f, 0.5f);
            world.Feature<Journal.JournalFeature>()?.Deed("meal");
            // (on one's feet one stops to eat it; sitting, riding or swimming it goes in as it is)
            if (Hindered() == null && p.Seated == null && p.IsOnFloor() && p.Rig.Pose == RigPose.Normal)
            {
                doing = Doing.Eat; t = 0f; eaten = id;
                p.Rig.Pose = RigPose.Eat;
                Hold(p).Dish = CookingMeshes.Of(eaten);
            }
            return null;
        }

        public static string Clock(double left) { int s = (int)Math.Ceiling(left); return $"{s / 60}:{s % 60:00}"; }

        // ---------------------------------------------------------------- every frame

        public void Tick(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.25f);
            var p = world.Player;
            if (p == null || Bag == null) return;
            MakeUi();

            // what was eaten wears off while one plays (not on the title, nor while the game stands still)
            p.Meals = Bag.Meals;
            if (world.Mode != GameMode.Title && Bag.Meals.All.Count > 0)
            {
                if (Bag.Meals.Step(delta) is { } over)
                {
                    foreach (var b in over) world.Toast(Loc.F("{0}: worn off", Loc.T(Meals.Called(b))));
                    Bag.Touch();
                }
                else if ((keepT -= dt) <= 0f) { keepT = 30f; Bag.Touch(); }
            }

            lookT -= dt;
            if (lookT <= 0f) { lookT = 0.15f; near = world.Mode == GameMode.Play && !p.Fainted ? Hearths.Near(p.GlobalPosition) : null; }
            if (warm != null && ((warmT -= dt) <= 0f || !Bag.Has(warm))) warm = null;

            if (GameInput.JustPressed(Action) && !GameInput.Typing)
            {
                if (IsOpen) Close();
                else if (doing == Doing.Cook || doing == Doing.Up) Stop();
                else if (Warm is string id) Say(Eat(id));
                else if (near != null && world.Mode == GameMode.Play && Free) Open();
            }
            if (IsOpen)
            {
                if (world.Mode != GameMode.Play || p.Fainted || near == null) Close();
                else world.InteractUsed = true;
            }
            Step(p, dt);
            Tend(p, dt);
            foreach (var o in SharedWorld.Others) Tend(o, dt);
            Clean();
            StepSteam(dt);
        }

        bool Free => world.Player.ControlsEnabled && UiRoot.Instance?.Hud?.PageOpen() != true;
        /// <summary>The dish just made, still warm by the fire.</summary>
        string Warm => warm != null && near != null && !Busy && EatProblem(warm) == null && Free ? warm : null;

        void Say(string why) { if (why != null) world.Toast(Loc.T(why)); }

        void Step(PlayerCharacter p, float dt)
        {
            if (doing == Doing.Nothing) return;
            t += dt;
            if (doing == Doing.Up)
            {
                if (p.Seated == null) Begin();
                else if (t > 2f) Stop();
                return;
            }
            var pose = doing == Doing.Cook ? RigPose.Cook : RigPose.Eat;
            // (walked off, jumped, swept away: nothing is lost by it)
            if (Hindered() != null || p.Rig.Pose != pose || !p.IsOnFloor() && t > 0.3f || new Vector2(p.Velocity.X, p.Velocity.Z).Length() > 0.8f) { Stop(); return; }
            if (doing == Doing.Eat) { if (t > EatTime) Stop(); return; }
            if (!fire.Lit) { world.Toast(Loc.T("The fire has gone out")); Stop(); return; }
            // turned to the fire, as far from it as the pan is long
            var to = fire.At - p.GlobalPosition; to.Y = 0f;
            float d = to.Length();
            if (d > 0.05f)
            {
                p.Facing = Mathf.LerpAngle(p.Facing, Mathf.Atan2(-to.X, -to.Z), 1f - Mathf.Exp(-dt * 10f));
                float off = d - StandOff;
                if (Mathf.Abs(off) > 0.03f && t < 1.2f) p.MoveAndCollide(to / d * Mathf.Clamp(off, -1.6f * dt, 1.6f * dt));
            }
            if (t > CookTime) Done();
        }

        // ---------------------------------------------------------------- the pan and the dish, for whoever is in the pose

        sealed class Held
        {
            public MeshInstance3D Thing, Spoon;
            public AudioStreamPlayer3D Sizzle;
            /// <summary>What the player's own hold (the others': any pan, any bowl).</summary>
            public Mesh Pan, Dish;
            public float Puff;
        }
        readonly Dictionary<IAvatar, Held> held = new();
        static Mesh Bowl => CookingMeshes.Of(Recipes.MealId(Recipes.HaresMint, "soup"));

        Held Hold(IAvatar who)
        {
            if (held.TryGetValue(who, out var h)) return h;
            h = new Held { Thing = new MeshInstance3D { Name = "Held", Visible = false }, Spoon = new MeshInstance3D { Name = "Spoon", Visible = false } };
            AddChild(h.Thing); AddChild(h.Spoon);
            return held[who] = h;
        }

        void Tend(IAvatar who, float dt)
        {
            if (steam == null) return;
            var rig = who.Present ? who.Rig : null;
            bool valid = rig != null && IsInstanceValid(rig) && rig.IsInsideTree();
            var pose = valid ? rig.Pose : RigPose.Normal;
            bool cook = pose == RigPose.Cook, eat = pose == RigPose.Eat;
            if (!cook && !eat)
            {
                if (!held.TryGetValue(who, out var had)) return;
                had.Thing.Visible = had.Spoon.Visible = false;
                if (had.Sizzle?.Playing == true) had.Sizzle.Stop();
                return;
            }
            var h = Hold(who);
            var mesh = cook ? h.Pan ?? CookingMeshes.Pan(null) : h.Dish ?? Bowl;
            if (h.Thing.Mesh != mesh) h.Thing.Mesh = mesh;
            h.Spoon.Mesh ??= CookingMeshes.Spoon;
            var at = cook ? rig.PanNow() : rig.DishNow();
            h.Thing.GlobalTransform = at;
            h.Thing.Visible = h.Spoon.Visible = true;
            // the spoon: from the other hand into the pan, or from the dish to the mouth
            var hand = rig.HandPosition(cook ? -1 : 1);
            float size = at.Basis.Scale.X;
            var full = at * (cook ? CookingMeshes.PanAt + new Vector3(0f, 0.05f, 0.04f) : new Vector3(0f, 0.1f, 0f));
            var into = cook ? full : hand.DistanceTo(full) < hand.DistanceTo(rig.MouthPosition) ? full : rig.MouthPosition;
            var down = into - hand;
            down = down.LengthSquared() > 1e-4f ? down.Normalized() : Vector3.Down;
            var side = down.Cross(Vector3.Up); side = side.LengthSquared() > 1e-3f ? side.Normalized() : at.Basis.X.Normalized();
            h.Spoon.GlobalTransform = new Transform3D(new Basis(side, -down, side.Cross(-down)) * Basis.FromScale(Vector3.One * size), hand);
            // steam and the sizzle
            h.Puff += dt * (cook ? 9f : 3f);
            for (; h.Puff >= 1f; h.Puff -= 1f) Steam(full, cook ? 0.12f : 0.06f, size);
            if (!cook) { if (h.Sizzle?.Playing == true) h.Sizzle.Stop(); return; }
            if (h.Sizzle == null) h.Thing.AddChild(h.Sizzle = new AudioStreamPlayer3D { UnitSize = 3.5f, MaxDistance = 25f, VolumeDb = Mathf.LinearToDb(0.5f) });
            if (!h.Sizzle.Playing && SeaSound.Get(ref sizzleSound, CookSounds.RenderSizzle) is { } made) { h.Sizzle.Stream ??= SeaSound.Looped(made); h.Sizzle.Play(); }
        }

        void Clean()
        {
            List<IAvatar> gone = null;
            foreach (var who in held.Keys) if (!ReferenceEquals(who, world.Player) && !SharedWorld.Others.Contains(who)) (gone ??= new()).Add(who);
            if (gone == null) return;
            foreach (var who in gone) { held[who].Thing.QueueFree(); held[who].Spoon.QueueFree(); held.Remove(who); }
        }

        sealed class Puff { public Vector3 P, V; public float T, Life, Size; public bool Alive; }
        readonly Puff[] puffs = new Puff[Puffs];
        Swarm steam;
        readonly AudioStreamPlayer3D[] voices = new AudioStreamPlayer3D[3];
        int voiceAt;
        static Task<AudioStreamWav> sizzleSound, doneSound, eatSound;

        void Steam(Vector3 at, float wide, float size)
        {
            foreach (var m in puffs)
            {
                if (m.Alive) continue;
                m.Alive = true; m.T = 0f; m.Life = 0.9f + 0.7f * GD.Randf(); m.Size = size * (0.03f + 0.03f * GD.Randf());
                m.P = at + new Vector3((GD.Randf() - 0.5f) * 2f * wide, 0f, (GD.Randf() - 0.5f) * 2f * wide) * size;
                m.V = new Vector3((GD.Randf() - 0.5f) * 0.12f, 0.35f + 0.25f * GD.Randf(), (GD.Randf() - 0.5f) * 0.12f);
                return;
            }
        }

        void StepSteam(float dt)
        {
            if (steam == null) return;
            bool any = false;
            for (int i = 0; i < puffs.Length; i++)
            {
                var m = puffs[i];
                if (!m.Alive) { steam.Hide(i); continue; }
                m.T += dt;
                if (m.T >= m.Life) { m.Alive = false; steam.Hide(i); continue; }
                any = true;
                float k = m.T / m.Life;
                m.P += m.V * dt;
                var c = new Color(1f, 0.99f, 0.96f).Darkened(world.Time.Night * 0.45f);
                c.A = 0.24f * Mathf.Min(1f, k * 6f) * (1f - k);
                steam.Set(i, new Transform3D(new Basis(Vector3.Up, i * 1.3f + m.T).Scaled(Vector3.One * (m.Size * (0.6f + 1.8f * k))), m.P), c, default);
            }
            if (steam.Node.Visible != any) steam.Node.Visible = any;
            steam.Commit();
        }

        void Sound(ref Task<AudioStreamWav> what, Func<float[]> render, Vector3 at, float pitch, float loud)
        {
            if (steam == null || SeaSound.Get(ref what, render) is not { } made) return;
            var v = voices[voiceAt++ % voices.Length];
            v.Stream = made; v.GlobalPosition = at; v.PitchScale = pitch; v.VolumeDb = Mathf.LinearToDb(loud);
            v.Play();
        }

        // ---------------------------------------------------------------- the page

        void MakeUi()
        {
            if (screen != null || UiRoot.Instance == null) return;
            UiRoot.Instance.AddScreen(chips = new BoostChips { Name = "Boosts", World = world });
            chips.Place();
            UiRoot.Instance.AddScreen(screen = new CookingScreen { Name = "Cooking", Feature = this });
        }

        public void Open()
        {
            if (AgentMode.Active) { world.Toast("The page is for the eye: cook_state says what you have, cook puts it in a pan."); return; }
            if (screen == null || IsOpen) return;
            if (Problem() is string why) { Say(why); return; }
            controlsWere = world.Player.ControlsEnabled;
            world.Player.ControlsEnabled = false;
            pointerWas = GameInput.WantsPointerLock;
            GameInput.SetPointerLock(false);
            screen.Open();
        }

        public void Close()
        {
            if (!IsOpen) return;
            screen.Close();
            world.Player.ControlsEnabled = controlsWere;
            if (pointerWas && world.Mode == GameMode.Play) GameInput.SetPointerLock(true);
        }

        /// <summary>The nearest town whose shop sells a herb, or null.</summary>
        public ShopKeeper Seller(string herb) => world.Feature<ShopsFeature>()?.Keepers.Where(k => k.Spot.Wares.Contains(herb))
            .OrderBy(k => k.GlobalPosition.DistanceSquaredTo(world.Player.GlobalPosition)).FirstOrDefault();

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (doing is Doing.Cook or Doing.Up)
            {
                yield return PlayerAction.Note(Loc.F("Cooking: {0}", Loc.T(BagItems.All.Get(Recipes.Cook(herb, with, water).Meal).Name)));
                yield return PlayerAction.Key(Action, Loc.T("Take the pan off"), ActionSlot.Context, 40);
            }
            else if (Warm is string id) yield return PlayerAction.Key(Action, Loc.F("Eat it warm: {0}", Loc.T(BagItems.All.Get(id).Name)), ActionSlot.Context, 5);
            else if (near != null && !Busy && Hindered() == null) yield return PlayerAction.Key(Action, Loc.T("Cook"), ActionSlot.Context, 40) with { Icon = "pot" };
        }

        // ---------------------------------------------------------------- MCP

        public string StateKey => "cooking";
        public JsonNode McpState() => new JsonObject
        {
            ["fire_in_reach"] = near?.Kind, ["doing"] = doing.ToString().ToLowerInvariant(), ["page_open"] = IsOpen, ["boosts"] = Boosts(),
        };

        JsonArray Boosts() => new((Bag?.Meals.All ?? Array.Empty<Running>()).Select(r => (JsonNode)new JsonObject
        {
            ["boost"] = r.Boost.ToString().ToLowerInvariant(), ["stars"] = r.Stars, ["seconds_left"] = Math.Round(r.Left), ["does"] = Meals.Does(r.Boost, r.Stars),
        }).ToArray());

        JsonObject Listed()
        {
            var p = world.Player.GlobalPosition;
            var o = (JsonObject)McpState();
            o["why_not"] = Problem();
            o["herbs"] = new JsonArray(Recipes.Herbs.All.Select(h => (JsonNode)new JsonObject
            {
                ["id"] = h.Id, ["name"] = h.Name, ["in_bag"] = Bag.Count(h.Id), ["cost"] = h.Cost, ["dishes_give"] = Meals.Called(h.Boost), ["three_stars"] = Meals.Does(h.Boost, 3), ["sold_nearest_in"] = Seller(h.Id)?.Spot.Town.Name,
            }).ToArray());
            o["food"] = new JsonArray(Bag.Known.Where(e => Recipes.FoodOf(e.Id) != Food.None).Select(e => (JsonNode)new JsonObject { ["id"] = e.Id, ["sort"] = Recipes.FoodOf(e.Id).ToString().ToLowerInvariant(), ["in_bag"] = e.Count }).ToArray());
            o["water"] = new JsonArray(Recipes.AllWater.Select(w => (JsonNode)new JsonObject { ["id"] = w, ["adds_stars"] = Recipes.Adds(w), ["in_bag"] = Bag.Count(w) }).ToArray());
            o["meals"] = new JsonArray(Bag.Known.Where(e => Recipes.IsMeal(e.Id)).Select(e => (JsonNode)new JsonObject
            {
                ["id"] = e.Id, ["name"] = BagItems.All.Get(e.Id).Name, ["in_bag"] = e.Count, ["stars"] = Recipes.StarsOf(e.Id), ["does"] = Meals.Does(Recipes.Of(e.Id).Herb.Boost, Recipes.StarsOf(e.Id)),
            }).ToArray());
            o["fires"] = new JsonArray(Hearths.Within(p, 60f).Take(6).Select(h => (JsonNode)new JsonObject { ["kind"] = h.Kind, ["x"] = Math.Round(h.At.X, 1), ["z"] = Math.Round(h.At.Z, 1), ["distance"] = Math.Round(h.At.DistanceTo(p), 1) }).ToArray());
            o["dishes_ever_cooked"] = $"{Bag.Meals.Cooked.Count} of {Recipes.Herbs.Count * Recipes.Dishes.Count * (1 + Recipes.AllWater.Count())}";
            return o;
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("cook_state", "Cooking: whether a fire that burns is in reach (campfires, stoves, fireplaces, ovens, forges, braziers), what of the bag can be cooked, the dishes in the bag, and what the player's meals still do. " +
                "A dish is one herb (from the town shops: it says what the dish does) and one to three things to eat (each makes a helping). Of the three sorts, garden, sweet and catch, the more go in the stronger it is (1 to 3 stars), and a bottle of water with it makes it stronger still: spring_water a star, star_water two (spring_list says where to fill one). Cook with cook, eat with meal_eat.",
                S.Object(), (c, a) => McpToolResult.Json(Listed()));

            r.Add("cook", "Cooks at the fire in reach (as the Y key's page does): one herb and one to three things to eat out of the bag (cook_state), and a bottle of spring_water or star_water for a stronger dish (the empty bottle comes back). It takes a few seconds, standing still; the helpings go into the bag. " +
                "go: puts the player at the nearest fire first (for tests); page: opens the page instead (herb and with picked), false shuts it.", S.Object(
                ("herb", S.Str("The herb's id.")), ("with", S.Arr("The things to eat, by id; the same one twice is fine.", S.Str("An id."))), ("water", S.Str("A bottle of water to go in: spring_water or star_water.")), ("go", S.Bool("Go to the nearest fire first.")), ("page", S.Bool("Open (or shut) the page."))), async (c, a) =>
            {
                if (a.Bool("go", false))
                {
                    var h = Hearths.Within(world.Player.GlobalPosition, 4000f).FirstOrDefault() ?? throw new McpToolException("no fire burns anywhere: light one first (fire_make)");
                    // (from its open side; where that is no place to stand, over an edge or in a wall, from the next one round)
                    var dir = h.Front ?? new Vector3(0.6f, 0f, 0.8f);
                    for (int i = 0; i < 8; i++)
                    {
                        var from = dir.Rotated(Vector3.Up, (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * Mathf.Pi / 4f);
                        var at = h.At + from * 1.45f;
                        float yaw = Mathf.Atan2(from.X, from.Z);
                        world.Player.Teleport(new Vector3(at.X, h.Floor + 0.1f, at.Z), yaw);
                        world.Cam.Yaw = yaw; world.Cam.Snap();
                        await c.Seconds(0.5f);
                        if (Problem() == null) break;
                    }
                }
                var with = (a.Node("with") as JsonArray)?.Select(x => (string)x).ToArray() ?? Array.Empty<string>();
                if (a.Has("page"))
                {
                    if (a.Bool("page", true)) { lookT = 0f; await c.Frames(3); Open(); screen?.Fill(a.Str("herb"), with, a.Str("water")); } else Close();
                    await c.Frames(2);
                    return McpToolResult.Json(Listed());
                }
                if (!a.Has("herb")) return McpToolResult.Json(Listed());
                string herb = a.ReqStr("herb"), water = a.Str("water") is { Length: > 0 } wet ? wet : null;
                if (Cook(herb, with, water) is string why) throw new McpToolException(why);
                string meal = Recipes.Cook(herb, with, water).Meal;
                int before = Bag.Count(meal);
                await c.WaitUntil(() => !Busy, CookTime + 20f, "the pan");
                await c.Frames(2);
                var o = Listed();
                o["cooked"] = Bag.Count(meal) > before ? meal : null;
                o["helpings"] = Bag.Count(meal) - before;
                return McpToolResult.Json(o);
            }, mutates: true);

            r.Add("meal_eat", "Eats a helping of a dish in the bag (cook_state lists them). What it does lasts eight minutes, half as long again when eaten by a fire that burns; eating more of the same adds to it. left: for tests, sets how many seconds what is at work has left.", S.Object(
                ("item", S.Str("The dish's id.")), ("left", S.Num("Seconds left (tests).", 0, 960))), async (c, a) =>
            {
                if (a.Str("item") is string id && Eat(id) is string why) throw new McpToolException(why);
                if (a.Has("left")) foreach (var x in Bag.Meals.All) x.Left = a.Num("left", 1);
                await c.Frames(2);
                return McpToolResult.Json(McpState());
            }, mutates: true);
        }
    }
}
