// What one sees while taking a record: a card at the top left with the clock, the time to beat, and a line for everything there is to do (done:
// with the time it was done at; to do: how far, and an arrow that points there), the count before the start in the middle of the window,
// and at the end for a while what it came to.
using System.Collections.Generic;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Records.Model;
using Hearthwick.UI;

namespace Hearthwick.Records
{
    public sealed partial class RecordPanel : Control
    {
        const double ResultFor = 14;
        public RecordsFeature Feature;
        public GameWorld World;
        PanelContainer card;
        Label clock, beat, done, count;
        VBoxContainer rows;
        readonly List<(Vector3 At, Label Far, Node2D Arrow)> todo = new();
        RecordRun shown;
        int shownStep = -1, shownBook = -1, shownTime = -1, shownCount = -2;
        double farT, goT, shownResult = -1;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            var col = UiTheme.VBox(4);
            var top = UiTheme.HBox(8);
            top.AddChild(UiTheme.Icon("clock", 28, UiTheme.Brown));
            clock = UiTheme.Title("0:00.00", 30);
            clock.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            top.AddChild(clock);
            done = UiTheme.Title("", 20);
            done.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            top.AddChild(done);
            col.AddChild(top);
            col.AddChild(beat = UiTheme.Label("", 14, UiTheme.Brown));
            col.AddChild(rows = UiTheme.VBox(3));
            card = UiTheme.Panel(col, UiTheme.Float(16, 12));
            card.MouseFilter = MouseFilterEnum.Ignore;
            card.CustomMinimumSize = new Vector2(286, 0);
            card.Position = new Vector2(Hud.Margin, Hud.Margin);
            AddChild(card);
            count = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
            count.AddThemeFontOverride("font", UiTheme.Bold);
            count.AddThemeFontSizeOverride("font_size", 150);
            count.AddThemeColorOverride("font_color", UiTheme.HoneyLight);
            count.AddThemeColorOverride("font_outline_color", UiTheme.Ink);
            count.AddThemeConstantOverride("outline_size", 28);
            count.SetAnchorsPreset(LayoutPreset.FullRect);
            count.OffsetBottom = -220f;
            AddChild(count);
            Visible = false;
        }

        public override void _Process(double delta)
        {
            var run = Feature.Run is { Phase: not RunPhase.Over, Fresh: false } r ? r : null;
            double since = Time.GetTicksMsec() / 1000.0 - Feature.ResultAt;
            bool result = Feature.Result != null && since < ResultFor;
            var hud = UiRoot.Instance?.Hud;
            bool on = (run != null || result) && hud != null && World.Mode == GameMode.Play && hud.ShowHud && !hud.PageOpen();
            if (Visible != on) Visible = on;
            if (!on) return;
            if (result && (run == null || run.Phase is RunPhase.Done or RunPhase.Back)) { ShowResult(); count.Visible = false; return; }
            if (run == null) return;
            if (run != shown || run.Revision != shownStep || Feature.Revision != shownBook) { Make(run); }
            int now = run.Phase == RunPhase.Counting ? 0 : run.Hundredths;
            if (now != shownTime) { shownTime = now; clock.Text = RecordBook.Clock(now); }
            Counting(run, (float)delta);
            Point(delta);
        }

        void Counting(RecordRun run, float dt)
        {
            int n = run.Phase == RunPhase.Counting ? Mathf.CeilToInt(run.Count) : 0;
            if (n != shownCount) { if (n == 0 && shownCount > 0) goT = 0.9; shownCount = n; count.Text = n > 0 ? n.ToString() : Loc.T("Ride!"); }
            if (n == 0) goT -= dt;
            count.Visible = n > 0 || goT > 0;
            count.Modulate = new Color(1, 1, 1, n > 0 ? 1f : Mathf.Clamp((float)goT * 2f, 0f, 1f));
        }

        void Make(RecordRun run)
        {
            if (run != shown) shownCount = -2;
            shown = run; shownStep = run.Revision; shownBook = Feature.Revision; shownResult = -1;
            int ready = 0;
            foreach (var s in run.Steps) if (s.Done) ready++;
            done.Text = run.Steps.Count > 1 ? $"{ready} / {run.Steps.Count}" : "";
            var best = Feature.Book.Best(run.Kind.Id);
            var mine = Feature.Book.Of(run.Kind.Id, Feature.Me, out _);
            string text = run.Kind.Title + "\n" + (best == null ? Loc.T("No time to beat yet") : Loc.F("Record: {0}, {1}", RecordBook.Clock(best.Best), best.Key == Feature.Me ? Loc.T("yours") : best.Name));
            if (mine != null && mine != best) text += "\n" + Loc.F("Your best: {0}", RecordBook.Clock(mine.Best));
            beat.Text = text;
            UiTheme.Clear(rows);
            todo.Clear();
            foreach (var s in run.Steps) Line(s.Done, s.Name, s.Done ? RecordBook.Clock((int)(s.At * 100f)) : null, s.Where);
            if (run.Homeward) Line(false, Loc.F("Back to {0}", run.Kind.Keeper), null, run.Finish);
            farT = 0;
            Shrink();
        }

        /// <summary>An arrow round its own middle, pointing up. (A piece, as it is turned all the time: a Control that is turned is drawn anew.)</summary>
        static void PaintArrow(MinimapPiece ci)
        {
            var p = new[] { new Vector2(0, -9), new Vector2(7, 8), new Vector2(0, 4), new Vector2(-7, 8) };
            ci.DrawColoredPolygon(new[] { p[0], p[1], p[2] }, UiTheme.Accent);
            ci.DrawColoredPolygon(new[] { p[0], p[2], p[3] }, UiTheme.Accent);
        }

        void Line(bool ok, string name, string at, Vector3 where)
        {
            var row = UiTheme.HBox(7);
            // (a container would turn the arrow back: it lies in a holder of its own)
            var holder = new Control { CustomMinimumSize = new Vector2(20, 20), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            MinimapPiece arrow = null;
            if (ok) holder.AddChild(UiTheme.Icon("check", 20, UiTheme.Leaf)); else holder.AddChild(arrow = new MinimapPiece { Position = new Vector2(10, 10), Paint = PaintArrow });
            row.AddChild(holder);
            var l = UiTheme.Label(name, 16, ok ? UiTheme.Mute : UiTheme.Ink);
            l.AddThemeFontOverride("font", UiTheme.Bold);
            l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(l);
            var far = UiTheme.Label(at ?? "", 16, ok ? UiTheme.Mute : UiTheme.Brown);
            row.AddChild(far);
            rows.AddChild(row);
            if (!ok) todo.Add((where, far, arrow));
        }

        /// <summary>How far, and which way as the camera looks.</summary>
        void Point(double dt)
        {
            var me = World.Player.Here;
            float yaw = World.Cam?.Camera is { } cam ? cam.GlobalRotation.Y : 0f;
            bool say = (farT -= dt) <= 0;
            if (say) farT = 0.25;
            foreach (var (at, far, arrow) in todo)
            {
                float dx = at.X - me.X, dz = at.Z - me.Z;
                arrow.Rotation = yaw - Mathf.Atan2(-dx, -dz);
                if (say) far.Text = Loc.F("{0:0} m", Mathf.Sqrt(dx * dx + dz * dz));
            }
        }

        void ShowResult()
        {
            if (shownResult == Feature.ResultAt) return;
            shownResult = Feature.ResultAt; shown = null; shownTime = -1;
            var (kind, time, what) = Feature.Result.Value;
            clock.Text = RecordBook.Clock(time);
            done.Text = "";
            beat.Text = kind.Title;
            UiTheme.Clear(rows);
            todo.Clear();
            string say = what.Record ? Loc.T("A new record!") : what.Better && what.Before > 0 ? Loc.F("Your best time! It was {0}", RecordBook.Clock(what.Before)) : what.Better ? Loc.T("Your first time in the book") : Loc.F("Your best stays {0}", RecordBook.Clock(what.Before));
            var l = UiTheme.Title(say, 18);
            if (what.Record) l.AddThemeColorOverride("font_color", UiTheme.Accent);
            rows.AddChild(l);
            rows.AddChild(UiTheme.Label(what.Record && what.Old > 0 ? Loc.F("It was {0}, by {1}", RecordBook.Clock(what.Old), what.OldName) : Loc.F("Place {0} of {1}", what.Place, Feature.Book.Of(kind.Id).Count), 16, UiTheme.Brown));
            var coins = UiTheme.HBox(6);
            coins.AddChild(new CoinIcon { CustomMinimumSize = new Vector2(26, 26), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
            coins.AddChild(UiTheme.Title("+" + kind.Coins(what), 22));
            rows.AddChild(coins);
            string prize = Feature.PrizeNews();
            if (prize != null) rows.AddChild(UiTheme.Wrapped(prize, 262, 15, UiTheme.Brown));
            Shrink();
        }

        /// <summary>As large as what is in it.</summary>
        void Shrink() => card.ResetSize();
    }
}
