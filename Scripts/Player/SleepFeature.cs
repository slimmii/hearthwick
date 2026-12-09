// Sleeping: lying in a bed (World/Seats.cs, Seat.Bed: the player lies down with the interact key, PlayerCharacter.Sit.cs)
// or sitting on a log by a burning campfire (Campfire/CampfireFeature.cs), T goes to sleep: the screen fades to night
// and the clock moves on (until half past six at night, a couple of hours by day: CampfireFeature.RestHours), then it
// fades back. A fire one rests by is tended meanwhile, so it still burns when the light comes back.
//
// The clock is everyone's, so in a multiplayer game nobody sleeps the night away alone: all the players must agree,
// and they agree by going to sleep. Whoever presses T falls asleep where they lie or sit (the screen dims, and they are
// told who is still awake), and the others hear that they did. When the last one is asleep too, the game that keeps
// the living world (SharedWorld's authority) moves the clock on for everyone, as alone. Getting up, or T again, wakes
// one up and takes their agreement back. Alone it is the same thing with one sleeper, so it goes at once.
//
// Requests to the authority: "sleep" (bed, fire <id>, off). Its events: "sleepers" (who sleeps, who is still awake),
// "sleep_dark" (everyone sleeps: fade to black), "sleep_cancel" (someone woke during it), "slept" (the clock has moved:
// fade back), "sleep_no" (why one may not sleep now). Nothing is saved: who sleeps lasts as long as the night does.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Campfire;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Player
{
    [GameFeature("sleep", 331)]
    public sealed partial class SleepFeature : Node, IGameFeature, IMcpState, IActionSource
    {
        GameWorld world;
        CampfireFeature fires;

        // ---- this game's player

        enum Phase { None, Dozing, Dark, Waking }
        Phase phase;
        float phaseT;
        CanvasLayer fadeLayer;
        ColorRect fadeRect;
        float alpha;
        const float FadeOut = 0.8f, FadeHold = 0.5f, FadeIn = 1.1f, Doze = 0.5f, LostAfter = 6f;

        // what the authority last said: how many sleep of how many, who is still awake
        int asleepN, neededN;
        string[] awake = Array.Empty<string>(), sleeping = Array.Empty<string>();

        /// <summary>The local player has gone to sleep (waiting for the others, or the night passing).</summary>
        public bool Asleep => phase is Phase.Dozing or Phase.Dark;

        // ---- the authority's side: who sleeps (by player id), by which fire (-1: in a bed)

        sealed class Sleeper { public IAvatar Who; public int Fire = -1; }
        readonly Dictionary<int, Sleeper> sleepers = new();
        float pendT = -1f, statusT;
        string lastStatus = "";
        /// <summary>How long the authority waits once everyone sleeps, so every screen is black when the clock jumps.</summary>
        const float DarkDelay = 1.1f;

        public void Init(GameWorld w)
        {
            world = w;
            fires = w.Feature<CampfireFeature>();
            Name = "Sleep";
            fadeLayer = new CanvasLayer { Name = "SleepFade", Layer = 50 };
            fadeRect = new ColorRect { Color = new Color(0.04f, 0.03f, 0.05f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
            fadeRect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            fadeLayer.AddChild(fadeRect);
            AddChild(fadeLayer);

            SharedWorld.On("sleep", Want);
            SharedWorld.OnEvent("sleepers", Status);
            SharedWorld.OnEvent("sleep_dark", _ => { if (phase == Phase.Dozing) To(Phase.Dark); });
            SharedWorld.OnEvent("sleep_cancel", _ => { if (phase == Phase.Dark) To(Phase.Dozing); });
            SharedWorld.OnEvent("slept", _ => { if (phase is Phase.Dozing or Phase.Dark) To(Phase.Waking); });
            SharedWorld.OnEvent("sleep_no", why =>
            {
                if (phase is Phase.Dozing or Phase.Dark) To(Phase.None);
                if (!string.IsNullOrEmpty(why)) world.Toast(Loc.T(why));   // (the authority sends it in English)
            });
        }

        void To(Phase p) { phase = p; phaseT = 0f; }

        bool Alone => neededN <= 1 && !SharedWorld.Follower && SharedWorld.PlayerCount <= 1;

        /// <summary>What the player would sleep in or by: "bed", "fire <id>", or null (nowhere).</summary>
        string Where(PlayerCharacter p)
        {
            if (world.Mode != GameMode.Play || p.Fainted) return null;
            if (p.InBed) return "bed";
            if (fires?.SeatFire(p) is Campfire.Model.Fire f && f.Lit(fires.Now)) return "fire " + f.Id.ToString(CultureInfo.InvariantCulture);
            return null;
        }

        /// <summary>Why the player cannot go to sleep now (null: they can). In English (MCP reads it): Loc.T where shown.</summary>
        public string Problem()
        {
            var p = world.Player;
            if (Where(p) == null) return p.Seated != null && !p.Seated.Bed && fires?.SeatFire(p) != null ? Loc.N("The fire is out.") : Loc.N("Lie down in a bed, or sit by a campfire, to sleep.");
            if (world.Time.Frozen) return Loc.N("The clock is stopped: no time passes.");
            if (Asleep) return Loc.N("Already asleep.");
            if (phase == Phase.Waking) return Loc.N("Just woke up.");
            return null;
        }

        /// <summary>Goes to sleep where the player lies or sits (false: they cannot, and the reason is toasted).</summary>
        public bool GoToSleep()
        {
            var why = Problem();
            if (why != null) { world.Toast(Loc.T(why)); return false; }
            To(Phase.Dozing);
            fadeRect.Visible = true;
            string arg = Where(world.Player);
            if (!SharedWorld.Ask("sleep", arg)) Want(world.Player, arg);
            return true;
        }

        /// <summary>Wakes up again (takes back the agreement to sleep the night away).</summary>
        public void WakeUp(bool toast = false)
        {
            if (!Asleep) return;
            To(Phase.None);
            if (!SharedWorld.Ask("sleep", "off")) Want(world.Player, "off");
            if (toast && !Alone) world.Toast(Loc.T("You are awake again."));
        }

        public void Tick(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.1f);
            var p = world.Player;
            if (world.Mode == GameMode.Play && !GameInput.Typing && GameInput.JustPressed(GameInput.Skip))
            {
                if (Asleep) WakeUp(true);
                else if (phase == Phase.None && Where(p) != null) GoToSleep();
            }
            // got up (or the fire went out): awake again
            if (Asleep && Where(p) == null) WakeUp();
            Fade(dt);
            if (!SharedWorld.Follower) Keep(dt);
        }

        void Fade(float dt)
        {
            phaseT += dt;
            float want = phase switch
            {
                Phase.Dozing => Alone ? 1f : Doze,
                Phase.Dark => 1f,
                Phase.Waking => phaseT < FadeHold ? 1f : 0f,
                _ => 0f,
            };
            float rate = phase switch { Phase.Waking => 1f / FadeIn, Phase.None => 1f / 0.4f, _ => 1f / FadeOut };
            alpha = Mathf.MoveToward(alpha, want, dt * rate);
            if (phase == Phase.Waking && phaseT >= FadeHold && alpha <= 0f) To(Phase.None);
            // (nobody answered: the authority went away)
            if (phase == Phase.Dark && phaseT > LostAfter) To(Phase.Dozing);
            fadeRect.Color = new Color(fadeRect.Color, alpha);
            fadeRect.Visible = alpha > 0f;
        }

        // ---- the authority

        /// <summary>Someone goes to sleep ("bed", "fire <id>") or wakes ("off").</summary>
        void Want(IAvatar who, string arg)
        {
            if (SharedWorld.Follower || who == null) return;
            int id = who.NetId;
            arg = (arg ?? "").Trim();
            if (arg == "off") { sleepers.Remove(id); return; }
            if (world.Time.Frozen) { SharedWorld.Tell(who, "sleep_no", Loc.N("The clock is stopped: no time passes.")); return; }
            int fire = -1;
            if (arg.StartsWith("fire ", StringComparison.Ordinal))
            {
                if (!int.TryParse(arg.AsSpan(5), NumberStyles.Integer, CultureInfo.InvariantCulture, out fire)
                    || fires?.Fires.FirstOrDefault(f => f.Id == fire) is not Campfire.Model.Fire f || !f.Lit(fires.Now))
                {
                    SharedWorld.Tell(who, "sleep_no", Loc.N("The fire is out."));
                    return;
                }
            }
            sleepers[id] = new Sleeper { Who = who, Fire = fire };
            Keep(0f);
        }

        /// <summary>The players who have to sleep: everyone in the game (not a dedicated host's hidden player).</summary>
        // (kept from frame to frame: Keep runs every frame and should make no garbage while nothing changes)
        readonly List<IAvatar> players = new(), still = new();
        readonly List<int> goneIds = new();
        readonly List<string> names = new(), lastNames = new();

        void Keep(float dt)
        {
            players.Clear();
            foreach (var a in SharedWorld.Everyone(world.Player)) if (a != null && a.Present) players.Add(a);
            goneIds.Clear();
            foreach (var k in sleepers.Keys)
            {
                bool here = false;
                foreach (var a in players) if (a.NetId == k) { here = true; break; }
                if (!here) goneIds.Add(k);
            }
            foreach (var k in goneIds) sleepers.Remove(k);
            still.Clear();
            foreach (var a in players) if (!sleepers.ContainsKey(a.NetId)) still.Add(a);
            bool all = sleepers.Count > 0 && still.Count == 0;

            // who sleeps, who is awake: to everyone, when it changes (and now and then while anyone sleeps: a newcomer)
            names.Clear();
            foreach (var a in still) names.Add(a.DisplayName ?? "someone");
            names.Add(null);
            foreach (var z in sleepers.Values) names.Add(z.Who.DisplayName ?? "someone");
            string status = lastStatus;
            if (!SameNames(names, lastNames) || lastCounts != (sleepers.Count, players.Count))
            {
                lastNames.Clear(); lastNames.AddRange(names); lastCounts = (sleepers.Count, players.Count);
                var wake = new List<string>(); var asleep = new List<string>();
                foreach (var a in still) wake.Add(a.DisplayName ?? "someone");
                foreach (var z in sleepers.Values) asleep.Add(z.Who.DisplayName ?? "someone");
                status = string.Join("\n", sleepers.Count.ToString(CultureInfo.InvariantCulture), players.Count.ToString(CultureInfo.InvariantCulture),
                    string.Join("\t", wake), string.Join("\t", asleep));
            }
            statusT -= dt;
            if (status != lastStatus || (sleepers.Count > 0 && statusT <= 0f))
            {
                lastStatus = status; statusT = 4f;
                Everyone("sleepers", status);
            }

            if (pendT < 0f)
            {
                if (all) { pendT = DarkDelay; Everyone("sleep_dark", ""); }
                return;
            }
            if (!all) { pendT = -1f; Everyone("sleep_cancel", ""); return; }
            pendT -= dt;
            if (pendT <= 0f) Pass();
        }

        /// <summary>Everyone sleeps: the clock moves on (the fires slept by tended first), and everyone wakes.</summary>
        (int, int) lastCounts = (-1, -1);

        static bool SameNames(List<string> a, List<string> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        void Pass()
        {
            pendT = -1f;
            var t = world.Time;
            float hours = CampfireFeature.RestHours(t.Hour);
            // (the fires stoked for the new hour first, and the others told: a clock that jumped before the fire did would
            // show it burnt out for a moment)
            foreach (var s in sleepers.Values)
                if (s.Fire >= 0) fires?.Stoke(s.Fire, hours);
            sleepers.Clear();
            float h = t.Hour + hours;
            while (h >= 24f) { h -= 24f; t.Day++; }
            t.SetHour(h);
            Everyone("slept", hours.ToString("0.##", CultureInfo.InvariantCulture));
            Keep(0f);
        }

        /// <summary>Tells every player, this game's own one too.</summary>
        static void Everyone(string verb, string data)
        {
            SharedWorld.Tell(null, verb, data);
            if (!SharedWorld.LocalAbsent) SharedWorld.HandleEvent(verb, data);
        }

        /// <summary>The authority says who sleeps: the others hear when someone goes to sleep.</summary>
        void Status(string data)
        {
            var l = (data ?? "").Split('\n');
            if (l.Length < 4) return;
            int.TryParse(l[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n);
            int.TryParse(l[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int need);
            var nowAsleep = l[3].Length > 0 ? l[3].Split('\t') : Array.Empty<string>();
            string me = ((IAvatar)world.Player).DisplayName;
            if (need > 1)
                foreach (var name in nowAsleep.Except(sleeping))
                {
                    if (name == me && Asleep) continue;
                    world.Toast(Asleep
                        ? Loc.F("{0} has gone to sleep too.", name)
                        : Loc.F("{0} has gone to sleep. When everyone sleeps a new day begins: lie down in a bed, or sit by a campfire, and press {1}.", name, GameInput.KeyName(GameInput.Skip)));
                }
            asleepN = n; neededN = need;
            awake = l[2].Length > 0 ? l[2].Split('\t') : Array.Empty<string>();
            sleeping = nowAsleep;
        }

        // ---- the HUD

        /// <summary>What T does here now, and who is still awake (Core/PlayerActions.cs).</summary>
        public void Actions(GameWorld w, List<PlayerAction> into)
        {
            var p = world.Player;
            if (Asleep)
            {
                if (phase == Phase.Dozing && !Alone)
                {
                    into.Add(PlayerAction.Note(awake.Length > 0 ? Loc.F("Asleep: waiting for {0}", Names(awake)) : Loc.T("Asleep")));
                    into.Add(PlayerAction.Key(GameInput.Skip, Loc.T("Wake up"), ActionSlot.Context, 0));
                }
                return;
            }
            if (phase != Phase.None) return;
            string where = Where(p);
            if (where == null) return;
            bool night = CampfireFeature.RestNight(world.Time.Hour);
            string what = where == "bed" ? (night ? Loc.T("Sleep until morning") : Loc.T("Take a nap")) : (night ? Loc.T("Rest until morning") : Loc.T("Rest a couple of hours"));
            if (SharedWorld.PlayerCount > 1) what = Loc.F("{0} (when everyone sleeps)", what);
            into.Add(PlayerAction.Key(GameInput.Skip, what, ActionSlot.Context, 0));
        }

        static string Names(string[] n) => n.Length switch
        {
            0 => "",
            1 => n[0],
            2 => Loc.F("{0} and {1}", n[0], n[1]),
            _ => Loc.F("{0} and {1}", string.Join(", ", n.Take(n.Length - 1)), n[^1]),
        };

        // ---- MCP

        public string StateKey => "sleep";
        public JsonNode McpState() => new JsonObject
        {
            ["phase"] = phase.ToString(), ["asleep"] = Asleep, ["where"] = Where(world.Player), ["in_bed"] = world.Player.InBed,
            ["sleeping"] = asleepN, ["players"] = Math.Max(neededN, 1), ["awake"] = new JsonArray(awake.Select(a => (JsonNode)a).ToArray()),
        };

        JsonObject Report() => new()
        {
            ["phase"] = phase.ToString(), ["asleep"] = Asleep, ["where"] = Where(world.Player), ["in_bed"] = world.Player.InBed,
            ["can_sleep"] = Problem() == null, ["why_not"] = Problem(),
            ["sleeping"] = asleepN, ["players"] = Math.Max(neededN, SharedWorld.PlayerCount),
            ["awake"] = new JsonArray(awake.Select(a => (JsonNode)a).ToArray()), ["asleep_names"] = new JsonArray(sleeping.Select(a => (JsonNode)a).ToArray()),
            ["hour"] = Math.Round(world.Time.Hour, 2), ["day"] = world.Time.Day,
        };

        /// <summary>Goes to sleep where the player is and, alone, waits for the night to pass. In company it comes back as
        /// soon as they sleep, with who is still awake.</summary>
        public async System.Threading.Tasks.Task<JsonObject> SleepHere(McpCtx c)
        {
            var why = Problem();
            if (why != null) throw new McpToolException(why);
            float from = world.Time.Hour;
            int day = world.Time.Day;
            GoToSleep();
            await c.Frames(3);
            if (SharedWorld.PlayerCount <= 1 && !SharedWorld.Follower)
            {
                await c.WaitUntil(() => phase == Phase.None, 10, "the night to pass");
                var r = Report();
                r["from_hour"] = Math.Round(from, 2); r["from_day"] = day;
                return r;
            }
            // (others: a moment for the authority to answer, then who is still awake; it goes on by itself when they sleep)
            await c.WaitUntil(() => asleepN > 0 || phase != Phase.Dozing, 3, "the others to hear of it");
            return Report();
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("sleep_state", "Sleeping: whether the player sleeps (phase None, Dozing: asleep, waiting for the others; Dark: the night " +
                "is passing; Waking), where (bed, or fire <id>), whether they could go to sleep now and why not, and in a multiplayer game how " +
                "many of the players sleep and who is still awake (a new day begins when all of them sleep).", S.Object(), (c, a) => McpToolResult.Json(Report()));
            r.Add("sleep", "Goes to sleep, as T lying in a bed or sitting on a log by a burning campfire: alone the clock moves on (until 06:30 " +
                "at night, two hours by day) and the tool returns when it has; with others the player sleeps until everyone does (the answer " +
                "says who is still awake). on=false wakes up again. bed=true first lies the player down in the nearest free bed (teleporting).",
                S.Object(("on", S.Bool("false: wake up (default true)")), ("bed", S.Bool("first lie down in the nearest free bed within 40 m"))), async (c, a) =>
                {
                    var p = world.Player;
                    if (!a.Bool("on", true))
                    {
                        if (!Asleep) throw new McpToolException("not asleep");
                        WakeUp();
                        await c.Frames(2);
                        return McpToolResult.Json(Report());
                    }
                    if (a.Bool("bed", false) && !p.InBed)
                    {
                        var bed = Seats.Near(p.GlobalPosition, 40f).Where(s => s.Bed && s.IsUsable && s.FreeFor(p))
                            .OrderBy(s => s.At.DistanceSquaredTo(p.GlobalPosition)).FirstOrDefault() ?? throw new McpToolException("no free bed within 40 m");
                        if (p.Seated != null) p.StandUp(now: true);
                        p.Teleport(bed.Stand, bed.Yaw);
                        p.SitOn(bed);
                        await c.WaitUntil(() => p.InBed, 6, "the player to lie down");
                    }
                    return McpToolResult.Json(await SleepHere(c));
                }, mutates: true);
        }
    }
}
