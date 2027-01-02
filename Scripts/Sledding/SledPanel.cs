// What one sees of a race on the sled run: while it waits by Signe who comes along and how long still; going down a card at the top left with the clock, one's place,
// the flags and a line of the whole run with everybody on it; the count before the start in the middle of the window; and at the end for a while what it came to.
// Made once: what moves is moved, the words are written a few times a second.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Records.Model;
using Hearthwick.Sledding.Model;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Sledding
{
    public sealed partial class SledPanel : Control
    {
        const double ResultFor = 18;
        const float Wide = 268f;
        const int Lines = SledKinds.Most + 2;
        static readonly Color Mine = Color.FromHtml("#2f7f8f"), Hers = Color.FromHtml("#c8473a"), Friends = Color.FromHtml("#d99a1e");
        public SleddingFeature Feature;
        public GameWorld World;
        PanelContainer card, keysCard;
        Label title, clock, place, flags, say, more, coins, count;
        HBoxContainer top, pay;
        Control way;
        readonly List<MinimapPiece> dots = new();
        readonly List<(HBoxContainer Row, Label Name, Label Time)> lines = new();
        enum Shows { None, Waits, Rides, Result }
        Shows shown;
        int shownTime = -1, shownPlace = -1, shownFlags = -1, shownCount = -2, shownResult = -1, shownLeft = -1;
        double tellT, goT;
        bool took;
        int shownRace;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            var col = UiTheme.VBox(4);
            col.AddChild(title = UiTheme.Label("", 14, UiTheme.Brown));
            top = UiTheme.HBox(8);
            top.AddChild(UiTheme.Icon("sled", 30, Mine));
            clock = UiTheme.Title("0:00.00", 32);
            clock.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            top.AddChild(clock);
            place = UiTheme.Title("", 22);
            place.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            top.AddChild(place);
            col.AddChild(top);
            // the run, the start on the left; oneself over the line, the others under it
            way = new Control { CustomMinimumSize = new Vector2(Wide, 34), MouseFilter = MouseFilterEnum.Ignore };
            way.AddChild(new MinimapPiece
            {
                Paint = p =>
                {
                    p.DrawLine(new Vector2(4, 17), new Vector2(Wide - 4, 17), UiTheme.Line, 5f, true);
                    for (int i = 0; i < 2; i++) for (int j = 0; j < 4; j++) p.DrawRect(new Rect2(Wide - 8 + 4 * i, 9 + 4 * j, 4, 4), ((i + j) & 1) == 0 ? UiTheme.Ink : UiTheme.Cream);
                }
            });
            for (int i = 0; i < Lines; i++)
            {
                int k = i;
                var dot = new MinimapPiece { Paint = p => Rider(p, k < 2 ? Hers : k == Lines - 1 ? Mine : Friends, k == Lines - 1 ? -1f : 1f), Visible = false };
                dots.Add(dot);
                way.AddChild(dot);
            }
            col.AddChild(way);
            col.AddChild(flags = UiTheme.Label("", 16, UiTheme.Brown));
            say = UiTheme.Title("", 20);
            col.AddChild(say);
            for (int i = 0; i < Lines; i++)
            {
                var row = UiTheme.HBox(8);
                var n = UiTheme.Label("", 16, UiTheme.Ink);
                n.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                row.AddChild(n);
                var t = UiTheme.Label("", 16, UiTheme.Brown);
                row.AddChild(t);
                col.AddChild(row);
                lines.Add((row, n, t));
            }
            col.AddChild(more = UiTheme.Wrapped("", Wide, 15, UiTheme.Brown));
            pay = UiTheme.HBox(6);
            pay.AddChild(new CoinIcon { CustomMinimumSize = new Vector2(26, 26), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
            pay.AddChild(coins = UiTheme.Title("", 22));
            col.AddChild(pay);
            card = UiTheme.Panel(col, UiTheme.Float(16, 12));
            card.MouseFilter = MouseFilterEnum.Ignore;
            card.CustomMinimumSize = new Vector2(Wide + 32, 0);
            card.Position = new Vector2(Hud.Margin, Hud.Margin);
            AddChild(card);
            count = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
            count.AddThemeFontOverride("font", UiTheme.Bold);
            count.AddThemeFontSizeOverride("font_size", 150);
            count.AddThemeColorOverride("font_color", UiTheme.HoneyLight);
            count.AddThemeColorOverride("font_outline_color", UiTheme.Ink);
            count.AddThemeConstantOverride("outline_size", 28);
            count.SetAnchorsPreset(LayoutPreset.FullRect);
            count.OffsetBottom = -260f;
            AddChild(count);
            var keys = UiTheme.HBox(18);
            keys.AddChild(UiTheme.KeyHint(Loc.T("steer"), 16, UiTheme.Ink, GameInput.Left, GameInput.Right));
            keys.AddChild(UiTheme.KeyHint(Loc.T("push off, lie flat"), 16, UiTheme.Ink, GameInput.Forward));
            keys.AddChild(UiTheme.KeyHint(Loc.T("brake"), 16, UiTheme.Ink, GameInput.Back));
            keys.AddChild(UiTheme.KeyHint(Loc.T("get off"), 16, UiTheme.Ink, GameInput.Interact));
            keysCard = UiTheme.Panel(keys, UiTheme.Float(16, 9));
            keysCard.MouseFilter = MouseFilterEnum.Ignore;
            keysCard.Visible = false;
            AddChild(UiTheme.CenterStrip(keysCard, false, Hud.Margin));
            Visible = false;
        }

        /// <summary>Somebody on the line: a sled seen from its side, a stalk to where they are.</summary>
        static void Rider(MinimapPiece p, Color c, float up)
        {
            p.DrawLine(new Vector2(0, 17), new Vector2(0, 17 + up * 7), c, 2f);
            float y = 17 + up * 10;
            p.DrawLine(new Vector2(-6, y + 2.5f), new Vector2(5, y + 2.5f), c, 2f);
            p.DrawLine(new Vector2(5, y + 2.5f), new Vector2(7.5f, y - 1f), c, 2f);
            p.DrawCircle(new Vector2(-1, y - 1.5f), 3.2f, c);
        }

        public override void _Process(double delta)
        {
            var hud = UiRoot.Instance?.Hud;
            var ride = Feature.Ride;
            bool result = Feature.Result != null && (ride == null || ride.Down) && Time.GetTicksMsec() / 1000.0 - Feature.ResultAt < ResultFor;
            var want = result ? Shows.Result : ride != null ? Shows.Rides : Feature.InWaiting ? Shows.Waits : Shows.None;
            bool on = want != Shows.None && hud != null && World.Mode == GameMode.Play && hud.ShowHud && !hud.PageOpen();
            if (Visible != on) Visible = on;
            // (what is said meanwhile is over the keys)
            if (on && want == Shows.Rides) { took = true; hud.Taken = Hud.Margin + keysCard.Size.Y; } else if (took && hud != null) { took = false; hud.Taken = 0f; }
            if (!on) return;
            if (want != shown || want == Shows.Rides && ride.Race.Meet.Id != shownRace) { shownRace = ride?.Race.Meet.Id ?? 0; Turn(want); }
            if (want == Shows.Result) { if (count.Visible) count.Visible = false; if (shownResult != Feature.ResultRevision) Result(); return; }
            if (want == Shows.Waits) { if (count.Visible) count.Visible = false; Waits(); return; }
            Counting((float)delta);
            int now = Math.Max(0, SleddingFeature.Hundredths(ride.Race.Off ? ride.Race.T : 0f));
            if (now != shownTime) { shownTime = now; clock.Text = RecordBook.Clock(now); }
            Move(ride);
            if ((tellT -= delta) > 0) return;
            tellT = 0.15;
            Tell(ride);
        }

        void Turn(Shows to)
        {
            shown = to;
            shownTime = shownPlace = shownFlags = shownResult = shownLeft = -1; shownCount = -2; tellT = 0;
            bool rides = to == Shows.Rides;
            keysCard.Visible = rides;
            top.Visible = to != Shows.Waits; way.Visible = flags.Visible = rides;
            say.Visible = to is Shows.Waits or Shows.Result;
            more.Visible = pay.Visible = false;
            place.Text = "";
            foreach (var l in lines) l.Row.Visible = false;
            if (rides)
            {
                title.Text = Loc.T(Feature.Ride.Kind.Name);
                foreach (var d in dots) d.Visible = false;
            }
            card.ResetSize();
        }

        // ---- by Signe, till they go

        void Waits()
        {
            var w = Feature.Waiting;
            int left = Math.Max(0, Mathf.CeilToInt(w.Until - Time.GetTicksMsec() / 1000.0)), key = left * 1000 + Feature.Revision % 1000;
            if (key == shownLeft) return;
            shownLeft = key;
            title.Text = Loc.T(w.Kind.Name);
            say.Text = left > 0 ? Loc.F("Off in {0}", left) : Loc.T("Off as soon as the run is clear");
            int i = 0;
            foreach (var r in w.Meet.Riders) if (!r.Gone && i < Lines) Line(i++, r.Name, r.Net == Feature.MyNet ? Loc.T("you") : "", r.Net == Feature.MyNet);
            foreach (var n in SledKinds.Riders) if (i < Lines) Line(i++, n, "", false);
            for (; i < Lines; i++) lines[i].Row.Visible = false;
            card.ResetSize();
        }

        void Line(int i, string name, string time, bool mine)
        {
            var (row, n, t) = lines[i];
            row.Visible = true;
            n.Text = name; t.Text = time;
            n.AddThemeColorOverride("font_color", mine ? Mine : UiTheme.Ink);
        }

        // ---- going down

        void Counting(float dt)
        {
            int n = Feature.Count;
            if (n != shownCount)
            {
                if (n == 0 && shownCount > 0) goT = 1.0;
                shownCount = n;
                count.Text = n > 0 ? n.ToString() : Loc.T("Down!");
            }
            if (n == 0) goT -= dt;
            bool on = n > 0 || n == 0 && goT > 0;
            if (count.Visible != on) count.Visible = on;
            if (on) count.Modulate = new Color(1, 1, 1, n > 0 ? 1f : Mathf.Clamp((float)goT * 2f, 0f, 1f));
        }

        float from, before;
        void At(int i, float s)
        {
            var d = dots[i];
            if (!d.Visible) d.Visible = true;
            d.Position = new Vector2(4f + (Wide - 12f) * Mathf.Clamp((s - from) / Mathf.Max(1f, Feature.Run.Length - from), 0f, 1f), 0f);
        }

        /// <summary>Everybody along the line; how many are before the player.</summary>
        void Move(SledRace ride)
        {
            var race = ride.Race;
            from = SledKinds.StartOf(race.Kind, Feature.Run);
            float me = ride.Sled.S;
            int ahead = 0, i = 2;
            At(Lines - 1, me);
            if (race.Rides is { IsCompletedSuccessfully: true } r)
                for (int k = 0; k < r.Result.Length && k < 2; k++) { float s = r.Result[k].At(Mathf.Max(0f, race.T)).S; At(k, s); if (s > me) ahead++; }
            foreach (var x in race.Meet.Riders)
            {
                if (x.Gone || x.Net == Feature.MyNet || i >= Lines - 1) continue;
                float s = x.Time > 0 ? Feature.Run.Length + 30f : SharedWorld.ById(World.Player, x.Net) is { } a && Feature.Run.Find(new P2(a.Ground.X, a.Ground.Z), out float q, out _) ? q : from;
                At(i++, s);
                if (s > me) ahead++;
            }
            for (; i < Lines - 1; i++) if (dots[i].Visible) dots[i].Visible = false;
            before = ahead;
        }

        void Tell(SledRace ride)
        {
            int at = 1 + (int)before, of = 1 + SledKinds.Riders.Length + ride.Race.Meet.Riders.Count(x => !x.Gone && x.Net != Feature.MyNet);
            if (!(ride.Race.T > 0.5f)) at = 0;
            if (at != shownPlace) { shownPlace = at; place.Text = at == 0 ? "" : Loc.F("{0} of {1}", at, of); }
            if (ride.Flags != shownFlags) { shownFlags = ride.Flags; flags.Text = Loc.F("Flags: {0} of {1}", ride.Flags, ride.Race.Flags.Count); }
        }

        // ---- what it came to

        void Result()
        {
            shownResult = Feature.ResultRevision;
            var r = Feature.Result;
            title.Text = Loc.T(r.Kind.Name);
            clock.Text = RecordBook.Clock(r.Time);
            // everybody by their time: who is still on the run last
            var all = new List<(string Name, int Time, bool Me)> { (Loc.T("You"), r.Time, true) };
            for (int i = 0; i < SledKinds.Riders.Length; i++) all.Add((SledKinds.Riders[i], r.Race.Rides is { IsCompletedSuccessfully: true } t ? SleddingFeature.Hundredths(t.Result[i].Time) : 0, false));
            foreach (var x in r.Race.Meet.Riders) if (!x.Gone && x.Net != Feature.MyNet) all.Add((x.Name, x.Time, false));
            all = all.OrderBy(x => x.Time == 0 ? int.MaxValue : x.Time).ToList();
            for (int i = 0; i < Lines; i++)
                if (i < all.Count) Line(i, $"{i + 1}.  {all[i].Name}", all[i].Time == 0 ? Loc.T("on the way") : RecordBook.Clock(all[i].Time), all[i].Me);
                else lines[i].Row.Visible = false;
            say.Text = r.Place == 1 ? Loc.T("First down!") : r.Place == 2 ? Loc.T("Second!") : r.Place > 0 ? Loc.F("Down as number {0}", r.Place) : Loc.T("You are down!");
            string m = Loc.F("Flags: {0} of {1}", r.Flags, r.All);
            if (r.Book is { } b) m += "\n" + (b.Record ? Loc.T("Nobody was ever faster!") : b.Better ? b.Before > 0 ? Loc.F("Your fastest yet! It was {0}", RecordBook.Clock(b.Before)) : Loc.T("Your first time in the book") : Loc.F("Your fastest stays {0}", RecordBook.Clock(b.Before)));
            if (r.Half) m += "\n" + Loc.T("Half pay: you raced this one often today");
            more.Text = m;
            more.Visible = true;
            pay.Visible = r.Coins > 0;
            coins.Text = "+" + r.Coins;
            card.ResetSize();
        }
    }
}
