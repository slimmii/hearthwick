// What one sees of a flight: a card at the top left with how far one is, a line of the whole way with both flyers on it, how far Falka is and how much rising air one
// has had; the count before the leap in the middle of the window; and at the end for a while what it came to. Made once: what moves is moved,
// the numbers are written a few times a second.
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Soaring.Model;
using Hearthwick.UI;

namespace Hearthwick.Soaring
{
    public sealed partial class SoarPanel : Control
    {
        const double ResultFor = 16;
        const float Wide = 268f;
        static readonly Color Mine = Color.FromHtml("#2f7f8f"), Hers = Color.FromHtml("#c8473a");
        public SoaringFeature Feature;
        public GameWorld World;
        PanelContainer card;
        Label far, title, her, air, count, say, more, coins;
        Control way;
        HBoxContainer pay;
        MinimapPiece me, she, mark;
        SoarRun shown;
        int shownMe = -1, shownHer = -1, shownAir = -1, shownCount = -2, shownResult = -1;
        double tellT, goT, resultAt = -1;
        float whole = 2400f;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            var col = UiTheme.VBox(4);
            col.AddChild(title = UiTheme.Label("", 14, UiTheme.Brown));
            var top = UiTheme.HBox(8);
            top.AddChild(UiTheme.Icon("wing", 30, Mine));
            far = UiTheme.Title("0 m", 32);
            far.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            top.AddChild(far);
            col.AddChild(top);
            // the way, from the platform on the left: a mark where the farthest flight came down
            way = new Control { CustomMinimumSize = new Vector2(Wide, 40), MouseFilter = MouseFilterEnum.Ignore };
            way.AddChild(new MinimapPiece { Paint = p => { p.DrawLine(new Vector2(4, 20), new Vector2(Wide - 4, 20), UiTheme.Line, 5f, true); for (int i = 1; i < 6; i++) p.DrawLine(new Vector2(4 + (Wide - 8) * i / 6f, 17), new Vector2(4 + (Wide - 8) * i / 6f, 23), UiTheme.Brown, 1.5f); } });
            way.AddChild(mark = new MinimapPiece { Paint = p => { p.DrawLine(new Vector2(0, 20), new Vector2(0, 4), UiTheme.Brown, 2f); p.DrawColoredPolygon(new[] { new Vector2(0, 3), new Vector2(11, 7), new Vector2(0, 11) }, UiTheme.Accent); } });
            static void Flyer(MinimapPiece p, Color c, float up)
            {
                // (a wing seen from the side it comes from, a stalk to the line)
                p.DrawLine(new Vector2(0, 20), new Vector2(0, 20 + up * 8), c, 2f);
                float y = 20 + up * 12;
                p.DrawColoredPolygon(new[] { new Vector2(8, y), new Vector2(-7, y - 6), new Vector2(-3, y) }, c);
                p.DrawColoredPolygon(new[] { new Vector2(8, y), new Vector2(-3, y), new Vector2(-7, y + 6) }, c.Darkened(0.2f));
            }
            way.AddChild(she = new MinimapPiece { Paint = p => Flyer(p, Hers, 1f) });
            way.AddChild(me = new MinimapPiece { Paint = p => Flyer(p, Mine, -1f) });
            col.AddChild(way);
            col.AddChild(her = UiTheme.Label("", 16, Hers));
            her.AddThemeFontOverride("font", UiTheme.Bold);
            col.AddChild(air = UiTheme.Label("", 16, UiTheme.Brown));
            say = UiTheme.Title("", 19);
            col.AddChild(say);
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
            Visible = false;
        }

        public override void _Process(double delta)
        {
            var run = Feature.Run is { Phase: not SoarPhase.Over } r ? r : null;
            bool result = run == null && Feature.Result != null && Time.GetTicksMsec() / 1000.0 - Feature.ResultAt < ResultFor;
            var hud = UiRoot.Instance?.Hud;
            bool on = (run != null || result) && hud != null && World.Mode == GameMode.Play && hud.ShowHud && !hud.PageOpen();
            if (Visible != on) Visible = on;
            if (!on) return;
            if (run == null) { ShowResult(); if (count.Visible) count.Visible = false; return; }
            if (run != shown) Begin(run);
            Counting(run, (float)delta);
            Move(me, run.Metres); Move(she, run.HerMetres);
            if ((tellT -= delta) > 0) return;
            tellT = 0.15;
            Tell((int)run.Metres, (int)run.HerMetres, run.Caught, run.SheIsDown, run.Phase == SoarPhase.Down);
        }

        void Move(MinimapPiece p, float metres) => p.Position = new Vector2(4f + (Wide - 8f) * Mathf.Clamp(metres / whole, 0f, 1f), 0f);

        void Begin(SoarRun run)
        {
            shown = run; shownMe = shownHer = shownAir = -1; shownCount = -2; tellT = 0; resultAt = -1;
            title.Text = Loc.T(run.Kind.Name);
            int best = Feature.Book.Of(run.Kind.Id) is { Count: > 0 } l ? l[0].Best : 0;
            whole = Mathf.Max(2600f, best * 1.15f);
            mark.Visible = best > 0;
            Move(mark, best);
            say.Visible = more.Visible = pay.Visible = false;
            way.Visible = her.Visible = air.Visible = true;
            card.ResetSize();
        }

        void Counting(SoarRun run, float dt)
        {
            int n = run.Settling ? -1 : run.Count;
            if (n != shownCount)
            {
                if (n == 0 && shownCount > 0) goT = 1.0;
                shownCount = n;
                count.Text = n > 0 ? n.ToString() : Loc.T("Fly!");
            }
            if (n == 0) goT -= dt;
            bool on = n > 0 || n == 0 && goT > 0;
            if (count.Visible != on) count.Visible = on;
            if (on) count.Modulate = new Color(1, 1, 1, n > 0 ? 1f : Mathf.Clamp((float)goT * 2f, 0f, 1f));
        }

        void Tell(int mine, int hers, int caught, bool sheIsDown, bool down)
        {
            if (mine != shownMe) { shownMe = mine; far.Text = mine + " m"; }
            int h = hers * 4 + (sheIsDown ? 1 : 0) + (down ? 2 : 0);
            if (h != shownHer) { shownHer = h; her.Text = sheIsDown ? Loc.F("{0} came down at {1} m", SoarKinds.Keeper, hers) : down ? Loc.F("{0} is still flying: {1} m", SoarKinds.Keeper, hers) : $"{SoarKinds.Keeper}: {hers} m"; }
            if (caught != shownAir) { shownAir = caught; air.Text = Loc.F("Rising air: {0}", caught); }
        }

        void ShowResult()
        {
            if (resultAt == Feature.ResultAt && shownResult == Feature.ResultRevision) return;
            resultAt = Feature.ResultAt; shownResult = Feature.ResultRevision; shown = null;
            var r = Feature.Result;
            title.Text = Loc.T(r.Kind.Name);
            shownMe = shownHer = shownAir = -1;
            Tell(r.Metres, r.Hers, r.Caught, true, true);
            Move(me, r.Metres); Move(she, r.Hers);
            say.Visible = more.Visible = true;
            int off = Mathf.Abs(r.Metres - r.Hers);
            say.Text = r.Won ? Loc.F("You won by {0} m!", off) : r.Metres == r.Hers ? Loc.T("Exactly as far!") : Loc.F("{0} m short of her", off);
            string m = r.Book == null ? "" : r.Book.Record ? Loc.T("Nobody ever flew farther!") : r.Book.Better ? r.Before > 0 ? Loc.F("Your farthest yet! It was {0} m", r.Before) : Loc.T("Your first flight in the book") : Loc.F("Your farthest stays {0} m", r.Before);
            more.Text = r.Half ? m + (m.Length > 0 ? "\n" : "") + Loc.T("Half pay: you flew this one often today") : m;
            more.Visible = more.Text.Length > 0;
            pay.Visible = r.Coins > 0;
            coins.Text = "+" + r.Coins;
            card.ResetSize();
        }
    }
}
