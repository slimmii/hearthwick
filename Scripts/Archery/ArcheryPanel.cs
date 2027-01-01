// What one sees while shooting a round (ArcheryRound.cs): at the top left the score card (everybody's arrows as dots in the colour of the ring
// they hit, and the coins they come to), at the top the wind, in the middle the cross that closes as the bow is drawn, what an arrow was
// worth where it struck, and the keys at the bottom; at the end for a while what the round came to. Everything is painted once and then
// moved or tinted.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Archery.Model;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Archery
{
    public sealed partial class ArcheryPanel : Control
    {
        const double ResultFor = 16;
        const float PopFor = 1.5f;
        public ArcheryFeature Feature;
        public GameWorld World;

        PanelContainer card, windCard, keysCard;
        Label title, sub, windSpeed, pop, leave;
        VBoxContainer rows, more;
        Node2D cross, needle;
        readonly MinimapPiece[] ticks = new MinimapPiece[4];
        MinimapPiece dot;
        ArcheryRound shown;
        bool took;
        int shownRev = -1, shownWind = int.MinValue, shownResultRev;
        double shownResult = -1;
        static double Clock => Time.GetTicksMsec() / 1000.0;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsPreset(LayoutPreset.FullRect);

            var col = UiTheme.VBox(6);
            title = UiTheme.Title("", 24);
            col.AddChild(title);
            col.AddChild(sub = UiTheme.Label("", 15, UiTheme.Brown));
            col.AddChild(rows = UiTheme.VBox(5));
            col.AddChild(more = UiTheme.VBox(4));
            card = UiTheme.Panel(col, UiTheme.Float(16, 12));
            card.MouseFilter = MouseFilterEnum.Ignore;
            card.CustomMinimumSize = new Vector2(372, 0);
            card.Position = new Vector2(Hud.Margin, Hud.Margin);
            AddChild(card);

            // the wind: an arrow that grows with it, and how hard it is
            var wind = UiTheme.HBox(12);
            var word = UiTheme.Title(Loc.T("Wind"), 18);
            word.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            wind.AddChild(word);
            var holder = new Control { CustomMinimumSize = new Vector2(120, 30), MouseFilter = MouseFilterEnum.Ignore };
            holder.AddChild(needle = new MinimapPiece { Position = new Vector2(60, 15), Paint = PaintWind });
            wind.AddChild(holder);
            windSpeed = UiTheme.Title("", 18);
            windSpeed.CustomMinimumSize = new Vector2(66, 0);
            windSpeed.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            windSpeed.HorizontalAlignment = HorizontalAlignment.Right;
            wind.AddChild(windSpeed);
            windCard = UiTheme.Panel(wind, UiTheme.Float(16, 8));
            windCard.MouseFilter = MouseFilterEnum.Ignore;
            AddChild(UiTheme.CenterStrip(windCard, true, Hud.Margin));

            AddChild(cross = new Node2D());
            cross.AddChild(dot = new MinimapPiece { Paint = ci => { ci.DrawCircle(Vector2.Zero, 4.2f, UiTheme.Ink); ci.DrawCircle(Vector2.Zero, 2.6f, Colors.White); } });
            for (int i = 0; i < 4; i++)
                cross.AddChild(ticks[i] = new MinimapPiece { Rotation = Mathf.Pi * 0.5f * i, Paint = ci => { ci.DrawLine(new Vector2(0, -8), new Vector2(0, 8), UiTheme.Ink, 6f); ci.DrawLine(new Vector2(0, -6.4f), new Vector2(0, 6.4f), Colors.White, 3f); } });

            pop = Outlined(40);
            pop.Size = new Vector2(360, 60);
            AddChild(pop);
            leave = Outlined(24);
            leave.SetAnchorsPreset(LayoutPreset.FullRect);
            leave.OffsetTop = 260f;
            AddChild(leave);

            var keys = UiTheme.HBox(18);
            keys.AddChild(UiTheme.KeyHint(Loc.T("aim"), 16, UiTheme.Ink, "=" + Loc.T("Mouse")));
            keys.AddChild(UiTheme.KeyHint(Loc.T("hold to draw, let go to shoot"), 16, UiTheme.Ink, "=" + Loc.T("Left button"), GameInput.Interact));
            keys.AddChild(UiTheme.KeyHint(Loc.T("stop"), 16, UiTheme.Ink, GameInput.Cancel));
            keysCard = UiTheme.Panel(keys, UiTheme.Float(16, 9));
            keysCard.MouseFilter = MouseFilterEnum.Ignore;
            AddChild(UiTheme.CenterStrip(keysCard, false, Hud.Margin));
            Visible = false;
        }

        static Label Outlined(int size)
        {
            var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore, Visible = false };
            l.AddThemeFontOverride("font", UiTheme.Bold);
            l.AddThemeFontSizeOverride("font_size", size);
            l.AddThemeColorOverride("font_color", Colors.White);
            l.AddThemeColorOverride("font_outline_color", UiTheme.Ink);
            l.AddThemeConstantOverride("outline_size", 12);
            return l;
        }

        /// <summary>An arrow to the right, as long as it gets; the panel squeezes it.</summary>
        static void PaintWind(MinimapPiece ci)
        {
            ci.DrawLine(new Vector2(-50, 0), new Vector2(34, 0), UiTheme.Brown, 7f);
            ci.DrawColoredPolygon(new[] { new Vector2(28, -13), new Vector2(54, 0), new Vector2(28, 13) }, UiTheme.Brown);
        }

        public override void _Process(double delta)
        {
            var r = Feature.Round;
            bool result = r == null && Feature.Result != null && Clock - Feature.ResultAt < ResultFor;
            var hud = UiRoot.Instance?.Hud;
            bool on = (r != null || result) && hud != null && World.Mode == GameMode.Play && (r != null || hud.ShowHud && !hud.PageOpen());
            if (Visible != on) Visible = on;
            if (r == null && took && hud != null) { took = false; hud.Taken = 0f; }
            if (!on) { if (r == null) shown = null; return; }
            bool shooting = r != null;
            if (windCard.Visible != shooting) { windCard.Visible = keysCard.Visible = shooting; }
            // (what just happened is said over the keys)
            if (shooting) { took = true; hud.Taken = Hud.Margin + keysCard.Size.Y; }
            if (!shooting) { cross.Visible = pop.Visible = leave.Visible = false; ShowResult(); return; }
            if (r != shown || r.Revision != shownRev) Make(r);
            Breeze();
            Cross(r);
            Popped(r);
            if (leave.Visible != r.Leaving) { leave.Visible = r.Leaving; if (r.Leaving) leave.Text = Loc.F("{0} once more, and the round is given up", PlayerAction.CapText(GameInput.Cancel)); }
        }

        void Breeze()
        {
            float w = Feature.Wind;
            needle.Scale = new Vector2(Mathf.Sign(w) * Mathf.Clamp(0.22f + 0.78f * Mathf.Abs(w) / 3.2f, 0.22f, 1f), 1f);
            int n = Mathf.RoundToInt(Mathf.Abs(w) * 10f);
            if (n == shownWind) return;
            shownWind = n;
            windSpeed.Text = Loc.F("{0:0.0} m/s", n / 10f);
        }

        /// <summary>Far apart while the bow hangs, closer as it is drawn, green while it is steady, red once the arms tire.</summary>
        void Cross(ArcheryRound r)
        {
            bool aims = r.Phase is ArcheryPhase.Ready or ArcheryPhase.Drawing;
            if (cross.Visible != aims) cross.Visible = aims;
            if (!aims) return;
            cross.Position = Size * 0.5f;
            bool drawn = r.Phase == ArcheryPhase.Drawing;
            float off = Mathf.Lerp(46f, 17f, r.Draw);
            for (int i = 0; i < 4; i++) ticks[i].Position = new Vector2(0f, -off).Rotated(ticks[i].Rotation);
            var c = !drawn ? new Color(1f, 1f, 1f, 0.75f) : r.Held > ArrowFlight.Steady ? new Color("#ff9a86") : r.Draw > 0.985f ? new Color("#b9f09a") : Colors.White;
            if (cross.Modulate != c) cross.Modulate = c;
        }

        double popped = -1;
        void Popped(ArcheryRound r)
        {
            float since = r.Last is { } l ? (float)(Clock - l.When) : PopFor;
            bool on = since < PopFor && World.Cam.Camera is { } cam && !cam.IsPositionBehind(r.Last.Value.At);
            if (pop.Visible != on) pop.Visible = on;
            if (!on) return;
            var last = r.Last.Value;
            if (popped != last.When)
            {
                popped = last.When;
                pop.Text = last.Worth == 0 ? Loc.T(Target.Called[0]) : Loc.T(Target.Called[last.Worth]) + (r.Kind.Purse > 0 ? "  +" + last.Worth : "");
                pop.AddThemeColorOverride("font_color", last.Worth is 0 or 2 ? Colors.White : ArcheryMeshes.Rings[last.Worth - 1].Lightened(last.Worth == 5 ? 0.1f : 0.3f));
            }
            float k = GetViewportRect().Size.Y / Mathf.Max(1f, World.Cam.Camera.GetViewport().GetVisibleRect().Size.Y);
            var at = World.Cam.Camera.UnprojectPosition(last.At) * k;
            // (a game without a window has hardly any size)
            var least = new Vector2(200f, 160f);
            at = at.Clamp(least, (Size - least).Max(least));
            pop.Position = at + new Vector2(-180f, -96f - 26f * Mathf.Min(1f, since * 2.5f));
            pop.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp((PopFor - since) * 2.5f, 0f, 1f));
        }

        // ---------------------------------------------------------------- the score card

        /// <summary>Somebody's line on the card: made once a round, then told what changed. Its dots are pictures (ArcheryDots), three and three and three.</summary>
        sealed class Line
        {
            const int Dot = 15;
            public readonly ArcherScore Of;
            public readonly Control Box;
            readonly Label coins;
            readonly MinimapPiece dots;
            readonly bool mine;
            int told;

            public Line(ArcherScore s, bool mine, bool pays)
            {
                Of = s; this.mine = mine; told = s.Arrows.Count;
                var row = UiTheme.HBox(8);
                var n = UiTheme.Title(s.Name, 17);
                n.CustomMinimumSize = new Vector2(104, 0);
                n.ClipText = true;
                n.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                n.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                row.AddChild(n);
                var hold = new Control { CustomMinimumSize = new Vector2(168, 22), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
                hold.AddChild(dots = new MinimapPiece { Paint = Paint });
                row.AddChild(hold);
                // (practice pays nothing, so it counts no coins)
                if (pays)
                {
                    coins = UiTheme.Title(s.Coins.ToString(), 20);
                    coins.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                    coins.HorizontalAlignment = HorizontalAlignment.Right;
                    row.AddChild(coins);
                    row.AddChild(new CoinIcon { CustomMinimumSize = new Vector2(20, 20), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
                }
                bool honey = mine || !pays;
                Box = UiTheme.Panel(row, UiTheme.Box(honey ? UiTheme.HoneyLight : Color.FromHtml("#fffaf0"), honey ? UiTheme.Accent : UiTheme.Line, 2, 10, 5, 0));
            }

            void Paint(MinimapPiece ci)
            {
                for (int i = 0; i < ArcheryKinds.Sheaf; i++)
                {
                    int look = i < Of.Arrows.Count ? Of.Arrows[i] : mine && i == Of.Arrows.Count ? ArcheryDots.Next : ArcheryDots.None;
                    if (ArcheryDots.Of(look, Dot) is { } t) ci.DrawTextureRect(t, new Rect2(8f + i * 17f + i / 3 * 6f - Dot * 0.5f, 11f - Dot * 0.5f, Dot, Dot), false);
                }
            }

            public void Tell()
            {
                if (Of.Arrows.Count == told) return;
                told = Of.Arrows.Count;
                dots.QueueRedraw();
                if (coins != null) coins.Text = Of.Coins.ToString();
            }
        }

        readonly List<Line> lines = new();
        ArcheryMatch tabled;

        /// <summary>Everybody's line: the ones there are, told what changed; made only for another match, put in order at its end.</summary>
        void Table(ArcheryMatch m, bool byPlace, bool pays)
        {
            if (tabled != m)
            {
                tabled = m;
                UiTheme.Clear(rows);
                lines.Clear();
                lines.Add(new Line(m.Me, true, pays));
                foreach (var s in m.Rivals) lines.Add(new Line(s, false, pays));
                foreach (var l in lines) rows.AddChild(l.Box);
            }
            foreach (var l in lines) l.Tell();
            if (!byPlace) return;
            lines.Sort((a, b) => m.Place(a.Of).CompareTo(m.Place(b.Of)));
            for (int i = 0; i < lines.Count; i++) if (lines[i].Box.GetIndex() != i) rows.MoveChild(lines[i].Box, i);
        }

        void Make(ArcheryRound r)
        {
            shown = r; shownRev = r.Revision; shownResult = -1;
            title.Text = Loc.T(r.Kind.Name);
            int n = Math.Min(ArcheryKinds.Sheaf, r.Match.Me.Arrows.Count + 1);
            sub.Text = r.Match.Me.Done ? Loc.T("The last arrows are in the air") : Loc.F("Arrow {0} of {1}, at {2:0} metres", n, ArcheryKinds.Sheaf, ArcherySpot.Distances[r.Match.MyTarget]);
            Table(r.Match, false, r.Kind.Purse > 0);
            if (more.GetChildCount() > 0) { UiTheme.Clear(more); card.ResetSize(); }
        }

        void ShowResult()
        {
            if (shownResult == Feature.ResultAt && shownResultRev == Feature.ResultRevision) return;
            shownResult = Feature.ResultAt; shownResultRev = Feature.ResultRevision; shown = null;
            var e = Feature.Result;
            title.Text = e.Won ? Loc.T("You won!") : e.Kind.Purse <= 0 ? Loc.T("Nine arrows shot") : Loc.F("Place {0} of {1}", e.Place, e.Match.Rivals.Length + 1);
            sub.Text = Loc.T(e.Kind.Name);
            Table(e.Match, true, e.Kind.Purse > 0);
            UiTheme.Clear(more);
            void Say(string text, Color c, int size = 16) { var l = UiTheme.Wrapped(text, 340, size, c); l.AddThemeFontOverride("font", UiTheme.Bold); more.AddChild(l); }
            if (e.Kind.Purse <= 0) Say(Loc.T("Practice pays nothing but a steadier hand."), UiTheme.Brown);
            else
            {
                if (e.Won) Say(Loc.F("{0} for your hits, {1} for winning", e.Hit, e.Kind.Purse), UiTheme.Brown);
                if (e.Half) Say(Loc.F("After {0} of these a day they pay half.", ArcheryKinds.FullADay), UiTheme.Brown, 14);
                var coins = UiTheme.HBox(6);
                coins.AddChild(new CoinIcon { CustomMinimumSize = new Vector2(28, 28), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
                coins.AddChild(UiTheme.Title("+" + e.Coins, 26));
                more.AddChild(coins);
                if (e.Book is { } b) Say(b.Record ? Loc.T("Nobody ever hit more: your name is at the top!") : b.Better ? Loc.F("Your best so far: place {0} on the board", b.Place) : Loc.F("You are in place {0} on the board", b.Place), b.Record ? UiTheme.Accent : UiTheme.Ink);
            }
            card.ResetSize();
        }
    }
}
