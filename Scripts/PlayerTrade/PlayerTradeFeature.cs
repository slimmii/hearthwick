// Trading with another player, as in an MMO: E on a player standing by you opens a trade window for you both
// (TradeWindow.cs). Each puts in things from the bag and coins, and sees what the other puts in; Agree agrees to the trade
// as it stands. Any change to either side takes both agreements back, and once both agree to the same, both games swap at
// once: what one put in leaves that bag, what the other put in comes in, and a parcel flies each way.
// The server keeps the trade (Net/Shared/GameServer.Trades.cs), so both games see the same and the swap happens in both or
// in neither. What goes in is checked by the game whose bag it is: it is there, and the other side's fits once ours has
// left (Model/TradeOffer.cs); the bags stay each player's own files (Bag/BagFeature.cs). The Crystal of the Sea stays with
// whoever found it. Only in a multiplayer game; nothing of a trade is saved but what it did to the bags.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Net;
using Hearthwick.Player;
using Hearthwick.PlayerTrade.Model;
using Hearthwick.UI;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.PlayerTrade
{
    [GameFeature("player_trade", 353)]
    public sealed partial class PlayerTradeFeature : Node3D, IGameFeature, IMcpState
    {
        /// <summary>How near another player must be for E to open a trade (the server allows a little more, NetInfo.TradeReach).</summary>
        public const float Reach = 2.6f;
        const float FlyTime = 0.9f;

        GameWorld world;
        TradeWindow window;
        readonly Dictionary<int, TradeTarget> targets = new();
        bool controlsWere = true, pointerWas;

        // ---- the trade, as the server last told it
        /// <summary>The open trade's number (0: none).</summary>
        public int Trade { get; private set; }
        /// <summary>Whom with (their id in the game).</summary>
        public int With { get; private set; }
        public string WithName { get; private set; }
        public int Version { get; private set; }
        /// <summary>Ours as we have it (what the server has heard may be a moment behind: Pending), and theirs.</summary>
        public TradeOffer Ours { get; private set; } = new();
        public TradeOffer Theirs { get; private set; } = new();
        public bool WeAgree { get; private set; }
        public bool TheyAgree { get; private set; }
        /// <summary>Goes up whenever anything of the trade changes (the window redraws).</summary>
        public int Revision { get; private set; }
        /// <summary>When theirs last changed (the window lights it up).</summary>
        public double TheirsChanged { get; private set; } = -10;
        /// <summary>Ours as we last sent it, and as the server last told it back.</summary>
        string sent = "", heard = "";
        /// <summary>The trade we closed ourselves: what is still on its way about it is not a new trade.</summary>
        int closedTrade;
        /// <summary>We asked a player to trade and wait for the window (their id, how long we still wait).</summary>
        int asking;
        float askT;
        /// <summary>An agent hears what the other changed once they have been still for a moment (0: nothing to tell).</summary>
        float tellT;
        /// <summary>The last trade's end, for MCP (done, or why it closed).</summary>
        JsonObject last;

        public bool IsOpen => Trade != 0;
        /// <summary>Ours is on its way to the server and not yet told back: agreeing waits for it.</summary>
        public bool Pending => sent != heard;
        static NetFeature Net => NetFeature.Instance;
        public Bag Bag => world.Feature<BagFeature>()?.Bag;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "PlayerTrade";
        }

        public void NewGame() => Reset();
        public void Load(JsonNode data) => Reset();

        void Reset()
        {
            if (IsOpen) Close("closed");
            asking = 0;
        }

        // ---------------------------------------------------------------- whom one can trade with

        /// <summary>Is the local player free to trade (on foot, nothing else open)?</summary>
        public string BusyWith()
        {
            var p = world.Player;
            if (Net is not { Online: true }) return Loc.N("Trading is for playing with others");
            if (world.Mode != GameMode.Play || p.Fainted || p.Spirit != null) return Loc.N("Not now");
            if (p.Riding != null) return Loc.N("Get down first");
            if (p.Swimming || p.Diving) return Loc.N("Not in the water");
            if (p.OnLadder != null || p.Climbing || p.OnCliff || p.Gliding) return Loc.N("Not now");
            if (p.InBed || p.HandsFull || p.Strumming) return Loc.N("Your hands are full");
            if (Fishing.FishingFeature.Current?.NetState is { Phase: not Fishing.FishPhase.None }) return Loc.N("Wind in your line first");
            if (!IsOpen && !AgentMode.Active && (!p.ControlsEnabled || UiRoot.Instance?.Hud?.PageOpen() == true)) return Loc.N("Not now");
            return null;
        }

        /// <summary>Is another player free to be asked (from what their state says)?</summary>
        static bool Free(RemotePlayer rp) => rp.HasState && rp.Present && rp.Visible
            && (rp.Latest.Flags & (StateFlags.Building | StateFlags.OnTrain | StateFlags.OnHorse | StateFlags.Hopping | StateFlags.Leaning | StateFlags.Swimming | StateFlags.Fishing)) == 0;

        /// <summary>Why one cannot ask them now (English, Loc.N, with {0} their name), or null.</summary>
        public string Problem(RemotePlayer rp)
        {
            if (rp == null || !rp.Present) return Loc.N("{0} is not here");
            if (BusyWith() is string busy) return busy;
            if (IsOpen) return Loc.N("You are trading already");
            if (asking != 0) return Loc.N("Waiting for an answer");
            if (!Free(rp)) return Loc.N("{0} is busy just now");
            if (rp.GlobalPosition.DistanceTo(world.Player.GlobalPosition) > NetInfo.TradeReach - 0.5f) return Loc.N("Go up to {0} first");
            return null;
        }

        /// <summary>Asks them to trade: the window opens for both when the server says so.</summary>
        public bool Ask(RemotePlayer rp)
        {
            if (Problem(rp) is string why) { world.Toast(Loc.F(why, rp?.PlayerName ?? "")); return false; }
            asking = rp.Id;
            askT = 4f;
            Net.TradeOpen(rp.Id);
            return true;
        }

        /// <summary>Another player, as something E is used on: "Trade with ...".</summary>
        sealed class TradeTarget : IInteractable
        {
            public readonly RemotePlayer P;
            readonly PlayerTradeFeature f;
            public TradeTarget(PlayerTradeFeature f, RemotePlayer p) { this.f = f; P = p; }
            public Vector3 InteractPoint => P.GlobalPosition;
            public float InteractRadius => Reach;
            public string InteractPrompt => Loc.F("Trade with {0}", P.PlayerName);
            public string InteractTitle => P.PlayerName;
            public string InteractVerb => Loc.T("Trade things");
            public bool CanInteract(PlayerCharacter p) => Free(P) && !f.IsOpen && f.asking == 0 && f.BusyWith() == null;
            public void Interact(PlayerCharacter p) => f.Ask(P);
            public Vector3 MarkerPoint => P.GlobalPosition + Vector3.Up * (2.35f * P.Rig.Scale.Y);
        }

        /// <summary>Every other player is something E can be used on (and nobody who left).</summary>
        void SyncTargets()
        {
            var net = Net;
            var here = new HashSet<int>();
            if (net is { Online: true })
                foreach (var rp in net.Others)
                {
                    if (!rp.Present) continue;
                    here.Add(rp.Id);
                    if (targets.TryGetValue(rp.Id, out var had) && had.P == rp) continue;
                    if (had != null) world.Interactables.Remove(had);
                    var t = new TradeTarget(this, rp);
                    targets[rp.Id] = t;
                    world.Interactables.Add(t);
                }
            foreach (var id in targets.Keys.Where(id => !here.Contains(id)).ToList())
            {
                world.Interactables.Remove(targets[id]);
                targets.Remove(id);
            }
        }

        // ---------------------------------------------------------------- what the server says

        /// <summary>How the trade stands (the first of a new one opens the window).</summary>
        public void Heard(int trade, int with, int version, string ours, string theirs, bool we, bool they)
        {
            if (trade == closedTrade) return;
            if (trade != Trade)
            {
                bool wanted = asking == with;
                asking = 0;
                if (IsOpen) CloseQuietly();
                string name = Net?.Remote(with)?.PlayerName ?? Loc.T("Someone");
                if (BusyWith() != null)
                {
                    closedTrade = trade;
                    Net?.TradeClose(trade, wanted ? "closed" : "busy");
                    if (!wanted) Tell(name, Loc.F("{0} would like to trade with you", name));
                    return;
                }
                Open(trade, with, name);
                if (AgentMode.Active) AgentOpened(name, wanted);
                // (what we had put in of an older word about it, now theirs to see)
                Ours = TradeOffer.Unpack(ours);
                sent = heard = ours;
            }
            Version = version;
            heard = ours;
            if (!Pending) Ours = TradeOffer.Unpack(ours);
            var t = TradeOffer.Unpack(theirs);
            if (!t.SameAs(Theirs)) { Theirs = t; TheirsChanged = Time.GetTicksMsec() / 1000.0; tellT = 1.5f; }
            if (they && !TheyAgree) tellT = 0.01f;
            WeAgree = we;
            TheyAgree = they;
            Revision++;
        }

        /// <summary>Both agreed: ours leaves the bag, theirs comes in. (Also for a trade whose window we just shut: the
        /// other side has already swapped.)</summary>
        public void Done(int trade, int with, string ours, string theirs)
        {
            var o = TradeOffer.Unpack(ours);
            var t = TradeOffer.Unpack(theirs);
            var rp = Net?.Remote(with);
            string name = rp?.PlayerName ?? (with == With ? WithName : null) ?? Loc.T("Someone");
            if (trade == Trade) CloseQuietly();
            if (Bag is Bag bag)
            {
                var p = world.Player.GlobalPosition;
                TradeOffer.Swap(bag, o, t, world.Time.Day, WorldLayout.RegionAt(new P2(p.X, p.Z)));
            }
            var got = Said(t);
            Tell(name, got.Length > 0 ? Loc.F("Traded with {0}: you got {1}", name, got) : Loc.F("Traded with {0}", name));
            world.Feature<Journal.JournalFeature>()?.Deed("swap");
            if (rp != null)
            {
                if (!o.Empty) Fly(() => world.Player.GlobalPosition, () => rp.GlobalPosition);
                if (!t.Empty) Fly(() => rp.GlobalPosition, () => world.Player.GlobalPosition);
            }
            last = new JsonObject { ["trade"] = trade, ["with"] = name, ["done"] = true, ["gave"] = Json(o), ["got"] = Json(t) };
        }

        /// <summary>It ended without a trade (or never opened: our ask was turned away).</summary>
        public void Ended(int trade, int with, string why)
        {
            bool ours = trade != 0 && trade == Trade, ask = trade == 0 && asking == with;
            if (!ours && !ask) return;
            string name = Net?.Remote(with)?.PlayerName ?? (ours ? WithName : null) ?? Loc.T("Someone");
            if (ours) CloseQuietly();
            if (ask) asking = 0;
            string said = why switch
            {
                "busy" => Loc.N("{0} is busy just now"),
                "far" => ours ? Loc.N("You and {0} are too far apart to trade") : Loc.N("Go up to {0} first"),
                "left" => Loc.N("{0} left the game"),
                "gone" => Loc.N("{0} is not here"),
                _ => Loc.N("{0} closed the trade"),
            };
            if (ours) Tell(name, Loc.F(said, name));
            else world.Toast(Loc.F(said, name));
            last = new JsonObject { ["trade"] = trade, ["with"] = name, ["done"] = false, ["why"] = why };
        }

        // ---------------------------------------------------------------- an agent's side of it

        /// <summary>Tells the player: a toast, or for an agent a line it hears at once (it ends a wait, and wakes one between turns).</summary>
        void Tell(string with, string text)
        {
            if (AgentMode.Active && AgentFeature.Instance is AgentFeature f) f.HearTrade(with, text);
            else world.Toast(text);
        }

        /// <summary>A trade opened: an agent stops where it is and turns to them (a person's keys are let go by the window).</summary>
        void AgentOpened(string name, bool asked)
        {
            if (AgentFeature.Instance is not AgentFeature f) return;
            f.Nav.Stop("trading");
            if (Net?.Remote(With) is RemotePlayer rp && world.Player.Seated == null)
            {
                var d = rp.GlobalPosition - world.Player.GlobalPosition;
                if (d.X * d.X + d.Z * d.Z > 0.01f) f.Nav.Face(Mathf.Atan2(-d.X, -d.Z));
            }
            if (!asked) Tell(name, Loc.F("{0} opened a trade with you", name) + " (player_trade_offer, player_trade_agree, player_trade_close)");
        }

        /// <summary>What an agent hears when the other changed their side or agreed.</summary>
        string Stands()
        {
            string theirs = Said(Theirs), ours = Said(Ours);
            return $"{WithName} gives {(theirs.Length > 0 ? $"{theirs} (worth about {Theirs.Worth()} coins)" : "nothing yet")}; " +
                $"you give {(ours.Length > 0 ? $"{ours} (worth about {Ours.Worth()} coins)" : "nothing yet")}. " +
                (TheyAgree ? $"{WithName} agreed: agree too (player_trade_agree) and the things change hands." : $"{WithName} has not agreed yet.");
        }

        // ---------------------------------------------------------------- the window

        void Open(int trade, int with, string name)
        {
            Trade = trade; With = with; WithName = name;
            Ours = new TradeOffer(); Theirs = new TradeOffer();
            WeAgree = TheyAgree = false;
            TheirsChanged = -10;
            tellT = 0f;
            Revision++;
            if (!AgentMode.Active)
            {
                controlsWere = world.Player.ControlsEnabled;
                world.Player.ControlsEnabled = false;
                pointerWas = GameInput.WantsPointerLock;
                GameInput.SetPointerLock(false);
            }
            window?.Open();
        }

        /// <summary>Shuts the window and tells the server (why: closed, busy).</summary>
        public void Close(string why = "closed")
        {
            if (!IsOpen) return;
            closedTrade = Trade;
            Net?.TradeClose(Trade, why);
            last = new JsonObject { ["trade"] = Trade, ["with"] = WithName, ["done"] = false, ["why"] = "you closed it" };
            CloseQuietly();
        }

        /// <summary>Shuts the window (the server knows).</summary>
        void CloseQuietly()
        {
            if (!IsOpen) return;
            Trade = With = 0;
            Revision++;
            window?.Close();
            if (!AgentMode.Active)
            {
                world.Player.ControlsEnabled = controlsWere;
                if (pointerWas && world.Mode == GameMode.Play) GameInput.SetPointerLock(true);
            }
        }

        // ---------------------------------------------------------------- putting things in

        /// <summary>Puts in (count > 0) or takes back (count < 0) some of a thing. Why not (English, Loc.N), or null.</summary>
        public string Put(string id, int count)
        {
            if (!IsOpen || Bag is not Bag bag) return Loc.N("Not trading");
            if (BagItems.All.Get(id) is not BagItem item) return Loc.N("No such thing");
            if (!TradeOffer.Tradeable(item)) return Loc.N("That stays with whoever found it");
            int now = Ours.Count(id), want = Math.Clamp(now + count, 0, bag.Count(id));
            if (want == now) return count > 0 ? Loc.N("That is all you have of it") : null;
            var next = Ours.Clone();
            if (!next.Set(id, want)) return Loc.N("Six kinds of things at most");
            Ours = next;
            Send();
            return null;
        }

        /// <summary>Sets the coins put in (at most what is in the purse).</summary>
        public void SetCoins(int coins)
        {
            if (!IsOpen || Bag is not Bag bag) return;
            coins = Math.Clamp(coins, 0, bag.Coins);
            if (coins == Ours.Coins) return;
            var next = Ours.Clone();
            next.SetCoins(coins);
            Ours = next;
            Send();
        }

        void Send()
        {
            string text = Ours.Pack();
            Revision++;
            if (text == sent) return;
            sent = text;
            // (a change takes both agreements back: the server says so too)
            WeAgree = TheyAgree = false;
            Net?.TradeOffer(Trade, text);
        }

        /// <summary>Why one cannot agree now (English, Loc.N; {0} the other's name, {1} a thing), or null.</summary>
        public string AgreeProblem(out string thing)
        {
            thing = null;
            if (!IsOpen || Bag is not Bag bag) return Loc.N("Not trading");
            if (Ours.Empty && Theirs.Empty) return Loc.N("Nothing to trade yet");
            if (Ours.Lacks(bag) is string lack) { thing = Named(lack); return Loc.N("You no longer have {1}"); }
            if (TradeOffer.NoRoom(bag, Ours, Theirs) is string full)
            {
                if (!BagItems.All.Has(full)) return Loc.N("{0} offers something your game does not know");
                thing = Named(full);
                return Loc.N("No room in your bag for {1}");
            }
            if (Pending) return Loc.N("One moment...");
            return null;
        }

        /// <summary>Agrees (or no longer) to the trade as it stands.</summary>
        public bool Agree(bool yes)
        {
            if (!IsOpen || yes == WeAgree || (yes && AgreeProblem(out _) != null)) return false;
            WeAgree = yes;
            Revision++;
            Net?.TradeAgree(Trade, Version, yes);
            return true;
        }

        static string Named(string id) => id == "coins" ? Loc.T("the coins") : BagItems.All.Get(id) is BagItem i ? Loc.T(i.Name) : id;

        /// <summary>"Apple x3, Pearl, 20 coins" as the player reads it.</summary>
        public static string Said(TradeOffer o)
        {
            var parts = o.Items.Select(e => e.Count > 1 ? $"{Named(e.Id)} x{e.Count}" : Named(e.Id)).ToList();
            if (o.Coins > 0) parts.Add(Loc.F("{0} coins", o.Coins));
            return string.Join(", ", parts);
        }

        // ---------------------------------------------------------------- every frame

        public void Tick(double delta)
        {
            float dt = (float)delta;
            if (window == null && UiRoot.Instance != null)
            {
                window = new TradeWindow { Name = "TradeWindow", Feature = this };
                UiRoot.Instance.AddScreen(window);
            }
            SyncTargets();
            StepFlights(dt);
            if (asking != 0 && (askT -= dt) <= 0f) asking = 0;
            if (!IsOpen) return;
            if (Net is not { Online: true }) { CloseQuietly(); return; }
            if (world.Mode != GameMode.Play || world.Player.Fainted || world.Player.Spirit != null) { Close(); return; }
            if (!AgentMode.Active) world.InteractUsed = true;
            else if (tellT > 0f && (tellT -= dt) <= 0f) { tellT = 0f; Tell(WithName, Stands()); }
            if (Bag is Bag bag)
            {
                // (it left the bag meanwhile: out of the trade as well)
                if (Ours.Lacks(bag) != null) { var next = Ours.Clone(); next.Trim(bag); Ours = next; Send(); }
                // (no longer room for theirs: no longer agreed)
                if (WeAgree && !Pending && TradeOffer.NoRoom(bag, Ours, Theirs) != null) Agree(false);
            }
        }

        // ---------------------------------------------------------------- the parcels that fly when it is done

        sealed class Flight
        {
            public MeshInstance3D Node;
            public Func<Vector3> From, To;
            public float T;
        }
        readonly List<Flight> flights = new();

        void Fly(Func<Vector3> from, Func<Vector3> to)
        {
            var node = new MeshInstance3D { Mesh = Friends.GiftMeshes.ParcelMesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(node);
            flights.Add(new Flight { Node = node, From = from, To = to });
        }

        void StepFlights(float dt)
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                var f = flights[i];
                f.T += dt / FlyTime;
                Vector3 a, b;
                try { a = f.From() + Vector3.Up * 1.05f; b = f.To() + Vector3.Up * 1.05f; }
                catch (ObjectDisposedException) { f.T = 1f; a = b = Vector3.Zero; }
                if (f.T >= 1f) { f.Node.QueueFree(); flights.RemoveAt(i); continue; }
                float k = Mathf.SmoothStep(0f, 1f, f.T);
                var at = a.Lerp(b, k) + Vector3.Up * 0.5f * Mathf.Sin(Mathf.Pi * f.T);
                float s = Mathf.Lerp(0.9f, 0.6f, f.T) * Mathf.Min(1f, f.T * 6f);
                f.Node.GlobalTransform = new Transform3D(new Basis(Vector3.Up, f.T * 5f).Scaled(Vector3.One * Mathf.Max(s, 0.01f)), at + Vector3.Down * 0.08f);
                f.Node.Visible = true;
            }
        }

        // ---------------------------------------------------------------- MCP

        static JsonObject Json(TradeOffer o) => new()
        {
            ["coins"] = o.Coins,
            ["items"] = new JsonObject(o.Items.Select(e => KeyValuePair.Create(e.Id, (JsonNode)e.Count))),
            ["worth"] = o.Worth(),
        };

        public string StateKey => "player_trade";
        public JsonNode McpState()
        {
            var o = new JsonObject { ["open"] = IsOpen, ["asking"] = asking != 0 ? Net?.Remote(asking)?.PlayerName : null, ["last"] = last?.DeepClone() };
            if (!IsOpen) return o;
            string why = AgreeProblem(out string thing);
            o["trade"] = Trade; o["with"] = WithName; o["version"] = Version;
            o["ours"] = Json(Ours); o["theirs"] = Json(Theirs);
            o["we_agree"] = WeAgree; o["they_agree"] = TheyAgree;
            o["cannot_agree"] = why == null ? null : string.Format(why, WithName, thing);
            return o;
        }

        RemotePlayer Other(McpArgs a)
        {
            var net = Net ?? throw new McpToolException("no multiplayer in this game");
            if (!net.Online) throw new McpToolException("not in a multiplayer game (net_join)");
            var others = net.Others.Where(r => r.HasState && r.Present).ToList();
            if (a.Str("with") is string q)
                return others.FirstOrDefault(r => string.Equals(r.PlayerName, q, StringComparison.OrdinalIgnoreCase))
                    ?? throw new McpToolException($"no player called '{q}' here: {string.Join(", ", others.Select(r => r.PlayerName))}");
            return others.OrderBy(r => r.GlobalPosition.DistanceTo(world.Player.GlobalPosition)).FirstOrDefault() ?? throw new McpToolException("nobody else is playing");
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("player_trade", "Opens a trade window with another player standing by (as E on them does): with = their name (net_state; default the nearest). " +
                "It opens for both; each side puts in things from the bag and coins (player_trade_offer) and agrees (player_trade_agree). Any change takes both agreements back; " +
                "once both agree to the same, both bags swap at once. Waits until the window is open (or says why not). go: stands the player beside them first (for tests).", S.Object(
                ("with", S.Str("The other player's name.")), ("go", S.Bool("Stand beside them first."))), async (c, a) =>
            {
                var rp = Other(a);
                if (IsOpen && With == rp.Id) return McpToolResult.Json(McpState());
                if (IsOpen) Close();
                if (a.Bool("go", false))
                {
                    var at = rp.GlobalPosition;
                    var from = world.Player.GlobalPosition - at;
                    from.Y = 0f;
                    var dir = from.LengthSquared() > 0.01f ? from.Normalized() : Vector3.Back;
                    world.Player.Teleport(world.Terrain.OnGround(at.X + dir.X * 1.6f, at.Z + dir.Z * 1.6f) + Vector3.Up * 0.1f, Mathf.Atan2(dir.X, dir.Z));
                    await c.Frames(12);
                }
                if (Problem(rp) is string why) throw new McpToolException(Loc.F(why, rp.PlayerName) + (why.Contains("Go up") ? $" ({rp.GlobalPosition.DistanceTo(world.Player.GlobalPosition):0} m away: walk_to them)" : ""));
                Ask(rp);
                await c.WaitUntil(() => IsOpen || asking == 0, 8, "the trade window");
                if (!IsOpen) throw new McpToolException(last?["why"] is JsonNode w ? $"no trade: {w}" : "no trade: no answer");
                return McpToolResult.Json(McpState());
            }, mutates: true, timeout: 15);

            r.Add("player_trade_offer", "Changes what the player puts in the open trade: item (a thing's id, bag_list) with count (how many more; with take=true how many fewer; " +
                "default 1), and/or coins (how many coins in all). Six kinds of things at most; the Crystal of the Sea cannot be traded. Any change takes both agreements back.", S.Object(
                ("item", S.Str("A thing's id.")), ("count", S.Num("How many (default 1).", 1, 999)), ("take", S.Bool("Take them back out instead.")),
                ("coins", S.Num("The coins put in, in all.", 0, TradeOffer.MaxCoins))), async (c, a) =>
            {
                if (!IsOpen) throw new McpToolException("no trade window is open (player_trade)");
                if (a.Str("item") is string id)
                {
                    int n = (int)a.Num("count", 1);
                    if (Put(id, a.Bool("take", false) ? -n : n) is string why) throw new McpToolException(why);
                }
                if (a.Has("coins")) SetCoins((int)a.Num("coins", 0));
                await c.WaitUntil(() => !IsOpen || !Pending, 5, "the server");
                return McpToolResult.Json(McpState());
            }, mutates: true, timeout: 10);

            r.Add("player_trade_agree", "Agrees to the open trade as it stands (the Agree button; yes=false takes it back). Once both players agree to the same, the swap happens " +
                "in both bags. wait: seconds to wait for the other to agree too (default 0; it ends early when they change something); the answer's last says what was given and got.", S.Object(
                ("yes", S.Bool("Agree (default) or no longer.")), ("wait", S.Num("Seconds to wait for the trade to be done or closed.", 0, 120))), async (c, a) =>
            {
                if (!IsOpen) throw new McpToolException("no trade window is open (player_trade)");
                bool yes = a.Bool("yes", true);
                await c.WaitUntil(() => !IsOpen || !Pending, 5, "the server");
                if (!IsOpen) throw new McpToolException("the trade window closed");
                if (yes && AgreeProblem(out string thing) is string why) throw new McpToolException(string.Format(why, WithName, thing));
                int trade = Trade;
                var heard = AgentMode.Active ? AgentFeature.Instance : null;
                long since = heard?.Seq ?? 0;
                Agree(yes);
                double wait = a.Num("wait", 0);
                if (wait > 0) { try { await c.WaitUntil(() => Trade != trade || (yes && !WeAgree) || heard?.SpokenTo(since) == true, wait, "the other player"); } catch (McpToolException) { } }
                else await c.Frames(3);
                return McpToolResult.Json(McpState());
            }, mutates: true, timeout: 130);

            r.AddSync("player_trade_close", "Closes the open trade window without a trade (as Esc does); the other player is told.", S.Object(), (c, a) =>
            {
                Close();
                return McpToolResult.Json(McpState());
            }, mutates: true);
        }
    }
}
