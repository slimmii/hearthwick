// The map in the dwarves' halls: not the valley with the city a speck in its mountains, but a plan of where one is. Tabs over the sheet
// turn to each of the three streets, the mine and the valley; the map opens on the page one stands on. The plans lie along the hall, the
// way in on the left, and are painted by the features (Dwarves/HallsFeature.Sheet.cs, MineFeature.Tools.cs); the names and signs go on
// here. Out of the halls there are no tabs, and the map is the valley's.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Core;
using Hearthwick.Dwarves;

namespace Hearthwick.UI
{
    public sealed partial class MapScreen
    {
        /// <summary>The valley's page; the others are the halls' (HallsFeature.PageOf).</summary>
        public const int Valley = -1;
        public int Page { get; private set; } = Valley;
        HallsFeature Halls => World.Feature<HallsFeature>();
        /// <summary>The page the player is on.</summary>
        public int HerePage => Halls is { PlayerIn: true } h ? h.PageOf(World.Player.Here) : Valley;

        CenterContainer tabs;
        int tabbed = int.MinValue;

        void MakeTabs()
        {
            tabs = new CenterContainer { Name = "Tabs", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
            tabs.SetAnchorsPreset(LayoutPreset.TopWide);
            tabs.OffsetTop = 6f;
            AddChild(tabs);
        }

        public void TurnTo(int page) => Page = page;

        /// <summary>The tabs, while there are pages to turn; who walks out of the halls with the map open has the valley's.</summary>
        void StepPages()
        {
            bool inside = Halls is { PlayerIn: true };
            if (!inside && Page != Valley) TurnTo(Valley);
            if (tabs.Visible != inside) tabs.Visible = inside;
            if (!inside || tabbed == Page) return;
            tabbed = Page;
            foreach (var c in tabs.GetChildren()) { tabs.RemoveChild(c); c.QueueFree(); }
            (string, bool, Action) Tab(string text, int page) => (text, Page == page, () => TurnTo(page));
            tabs.AddChild(UiTheme.Panel(UiTheme.Choices(17, Tab(Loc.T("Lower street"), 0), Tab(Loc.T("Middle street"), 1), Tab(Loc.T("Upper street"), 2), Tab(Loc.T("The mine"), HallsFeature.MinePage), Tab(Loc.T("The valley"), Valley)), UiTheme.Float(14, 5)));
        }
    }

    public sealed partial class MapCanvas
    {
        // (the plan that is painted, what it shows of the city's frame, where it lies on the screen and how large a metre is on it)
        (Texture2D Sheet, Rect2 Shows)? plan;
        Rect2 shows, board;
        float metre;
        readonly List<HallsFeature.Place> places = new();
        int placed;
        readonly List<(Vector2 At, string Label, Color? Tint, Vector2? Facing)> people = new();
        bool hereToo;
        const float PlanTop = 74f, PlanFoot = 92f;

        HallsFeature Halls => Screen.World.Feature<HallsFeature>();
        Vector2 ToPlan(Vector2 at) => board.Position + new Vector2(at.X - shows.Position.X, shows.End.Y - at.Y) * metre;
        Vector2 Of(Vector3 at) { var (x, z) = Halls.Plan.Local(at.X, at.Z); var q = ToPlan(new Vector2(z, x)); return q.Clamp(board.Position + Vector2.One * 14f, board.End - Vector2.One * 14f); }
        /// <summary>A direction over the ground, on the board.</summary>
        Vector2 Way(float dx, float dz) { var (x0, z0) = Halls.Plan.Local(0f, 0f); var (x, z) = Halls.Plan.Local(dx, dz); return new Vector2(z - z0, x0 - x); }

        void Write(CanvasItem ci, string text, Vector2 mid, int px, Color ink, Font f, Color? edge)
        {
            var sz = f.GetStringSize(text, HorizontalAlignment.Left, -1, px);
            var at = mid + new Vector2(-sz.X * 0.5f, px * 0.36f);
            if (edge is Color e) ci.DrawStringOutline(f, at, text, HorizontalAlignment.Left, -1, px, 6, e);
            ci.DrawString(f, at, text, HorizontalAlignment.Left, -1, px, ink);
        }

        // (light letters with a dark edge on a picture, dark ones on a drawing)
        static Color Paper(bool picture) => picture ? new Color("#1d1416") : new Color("#fbf3e0");
        static Color Letters(bool picture) => picture ? new Color("#fff4dc") : UiTheme.Ink;

        /// <summary>A frame with one of the halls' pages open (Step).</summary>
        void StepPlan()
        {
            var halls = Halls;
            int page = Screen.Page;
            train.Modulate = Colors.Transparent; ringing = false;
            bool due = since >= PlanEvery;
            // (asked for every frame till there is one: asking is what gets it painted, a picture takes some frames)
            if (due || plan == null || laid.Page != page) plan = halls?.MapPlan(page);
            if (Relaid(plan?.Sheet))
            {
                shows = plan?.Shows ?? HallsFeature.CityPage;
                var vp = GetViewportRect().Size;
                metre = Mathf.Min((vp.X - 120f) / shows.Size.X, (vp.Y - PlanTop - PlanFoot) / shows.Size.Y);
                var size = shows.Size * metre;
                board = new Rect2((vp.X - size.X) * 0.5f, PlanTop + (vp.Y - PlanTop - PlanFoot - size.Y) * 0.5f, size.X, size.Y);
                places.Clear(); people.Clear();
                placed = 0; due = true;
                Again(marksLayer);
            }
            if (plan == null) { you.Modulate = Colors.Transparent; Legend(Array.Empty<string>(), 0f); return; }

            var pl = Screen.World.Player;
            var pm = Of(pl.Here);
            hereToo = halls.OnPage(page, pl.Here);
            you.Modulate = hereToo ? Colors.White : Colors.Transparent;
            if (hereToo) you.Transform = MinimapPiece.Toward(Way(-Mathf.Sin(pl.Facing), -Mathf.Cos(pl.Facing)).Normalized(), pm);
            if (!due) { foreach (var x in places) Ringed(x); return; }
            since = 0;

            places.Clear();
            places.AddRange(halls.Places(page));
            var there = new HashCode();
            foreach (var x in places) { there.Add(x); Ringed(x); }
            there.Add(halls.Pictured);
            int now = there.ToHashCode();
            if (now != placed) { placed = now; Again(sheetLayer); }

            // the other players who are on this page, and you
            people.Clear();
            foreach (var f in Screen.World.Features)
                if (f is IMapMarks mm)
                    foreach (var mk in mm.MapMarks(Screen.World))
                        if (mk.Sign == MapSign.Player && halls.OnPage(page, mk.At))
                            people.Add((Of(mk.At), mk.Label, mk.Tint, float.IsNaN(mk.Yaw) ? null : Way(-Mathf.Sin(mk.Yaw), -Mathf.Cos(mk.Yaw)).Normalized()));
            var hash = new HashCode();
            hash.Add(now); hash.Add(hereToo);
            foreach (var (at, label, tint, facing) in people) { Near(ref hash, at, 2f); hash.Add(label); hash.Add(tint); if (facing is Vector2 f) Near(ref hash, f, 20f); }
            // (the names keep off you: laid out again once you have gone some way)
            if (hereToo) Near(ref hash, pm, 0.125f);
            if (Another(hash.ToHashCode())) youAt = pm;

            // the legend
            bool mine = page == HallsFeature.MinePage, picture = halls.Pictured, here = hereToo, others = people.Count > 0;
            bool own = places.Exists(x => x.Own);
            var parts = new List<string> { Loc.T("M / Esc close") };
            if (here) parts.Add(Loc.T("You: arrow"));
            if (others) parts.Add(Loc.T("Other players: figures"));
            if (mine)
            {
                if (here) parts.Add(Loc.F("You are {0:0} m under the city", Screen.World.Feature<MineFeature>().Depth));
                if (!picture) parts.Add(Loc.T("Light: the floor at this depth"));
                parts.Add(picture ? Loc.T("Paler rock: hollow, higher up or deeper down") : Loc.T("Grey: hollow, higher up or deeper down"));
                parts.Add(Loc.T("Dashed: as far as you can dig"));
            }
            else
            {
                parts.Add(Loc.T("Stairs: triangles, up or down"));
                if (!picture) parts.Add(Loc.T("Brown: the dwarves' homes"));
                if (own) parts.Add(Loc.T("Gold: homes players carved out"));
                parts.Add(picture ? Loc.T("Dashed: rock to carve a home in") : Loc.T("Light grey: rock to carve a home in"));
            }
            Legend(parts, board.End.Y + 34f + 16 * 0.36f);

            void Ringed(HallsFeature.Place x)
            {
                if (x.Id == null || x.Id != Screen.Highlight || x.Sign == null || x.Up != 0 || x.Room.X > 0f) return;
                ringing = true; ringAt = ToPlan(x.At);
            }
        }

        /// <summary>A plan with all on it that stays where it is: the homes' names, the stairs, the signs, the way out, north.</summary>
        void PaintPlan(CanvasItem ci)
        {
            ci.DrawRect(board.Grow(10f), UiTheme.Cream);
            ci.DrawRect(board.Grow(10f), UiTheme.Brown, false, 3f);
            // (being painted: an empty sheet for a moment)
            if (plan is not { } p) return;
            ci.DrawTextureRect(p.Sheet, board, false);
            float k = metre;
            bool picture = Halls.Pictured, mine = Screen.Page == HallsFeature.MinePage;
            Color paper = Paper(picture), ink = Letters(picture);
            // (letters no smaller than nine of the window's pixels; what is written on the floor goes with the sheet's size)
            int least = Math.Clamp(Mathf.CeilToInt(9f / UiScale.Unit), 6, 11), title = Math.Clamp((int)(k * 3.1f), 10, 16);
            foreach (var x in places)
            {
                var m = ToPlan(x.At);
                if (x.Room.X > 0f)
                {
                    // a home: its name within its walls, a line a word if it must be
                    var f = x.Own ? UiTheme.Bold : font;
                    float wide = x.Room.X * k - (k < 4f ? 5f : 7f), high = x.Room.Y * k - (k < 4f ? 5f : 12f);
                    int px = 13;
                    var lines = Wrap(x.Label, f, px, wide);
                    bool Fits() => lines.Count * px * 1.15f <= high && !lines.Exists(l => f.GetStringSize(l, HorizontalAlignment.Left, -1, px).X > wide);
                    while (px > least && !Fits()) lines = Wrap(x.Label, f, --px, wide);
                    // (no room for it, on a small sheet with large letters: a player's own goes behind the home, a dwarf's is left out)
                    if (!Fits())
                    {
                        if (x.Own) Write(ci, x.Label, m + new Vector2(0f, -Mathf.Sign(x.At.Y) * (x.Room.Y * k * 0.5f + 10f)), 12, ink, f, paper);
                        continue;
                    }
                    for (int i = 0; i < lines.Count; i++) Write(ci, lines[i], m + new Vector2(0f, (i - (lines.Count - 1) * 0.5f) * px * 1.15f), px, picture && x.Own ? new Color("#ffd27a") : ink, f, picture ? paper : null);
                }
                else if (x.Up != 0)
                {
                    ci.DrawCircle(m, 9f, UiTheme.Cream);
                    ci.DrawArc(m, 9f, 0f, Mathf.Tau, 28, UiTheme.Brown, 1.6f, true);
                    float s = x.Up;
                    ci.DrawColoredPolygon(new[] { m + new Vector2(0f, -5f * s), m + new Vector2(5f, 3.5f * s), m + new Vector2(-5f, 3.5f * s) }, UiTheme.Brown);
                }
                else if (x.Sign is MapSign sign) DrawSign(ci, m, sign, 1.1f);
                else Write(ci, x.Label, m, title, ink, UiTheme.Bold, paper);
            }
            if (!mine)
            {
                // the way out, where the tunnel leaves the sheet
                var m = ToPlan(new Vector2(shows.Position.X + 7f, 0f));
                ci.DrawColoredPolygon(new[] { m + new Vector2(-22f, 0f), m + new Vector2(-8f, -8f), m + new Vector2(-8f, 8f) }, UiTheme.Brown);
                ci.DrawLine(m + new Vector2(-9f, 0f), m + new Vector2(12f, 0f), UiTheme.Brown, 4f, true);
                Write(ci, Loc.T("To the gate"), m + new Vector2(24f, -6.6f * k - (k < 4f ? 6f : 0f)), Math.Min(14, title), ink, UiTheme.Bold, paper);
            }

            // north
            {
                var c = new Vector2(board.End.X - 46f, board.Position.Y + 46f);
                var n = Way(0f, -1f).Normalized();
                var s = new Vector2(-n.Y, n.X);
                ci.DrawColoredPolygon(new[] { c + n * 34f, c + n * 12f + s * 17f, c + n * 12f - s * 17f }, UiTheme.Honey);
                ci.DrawPolyline(new[] { c + n * 12f + s * 17f, c + n * 34f, c + n * 12f - s * 17f }, UiTheme.Brown, 2f, true);
                ci.DrawCircle(c, 21f, UiTheme.Cream);
                ci.DrawArc(c, 21f, 0f, Mathf.Tau, 40, UiTheme.Brown, 2f, true);
                Write(ci, "N", c, 17, UiTheme.Ink, UiTheme.Bold, null);
            }
        }

        /// <summary>The other players on a plan, and the names of all that has a sign on it, where there is room for them.</summary>
        void PaintPeople(CanvasItem ci)
        {
            if (plan == null) return;
            bool picture = Halls.Pictured;
            Color paper = Paper(picture), ink = Letters(picture);
            var taken = new List<Rect2>();
            var named = new List<(Vector2 At, string Label)>();
            void Sign(Vector2 m, string label) { taken.Add(new Rect2(m - Vector2.One * 13f, Vector2.One * 26f)); named.Add((m, label)); }
            foreach (var x in places) if (x.Sign != null) Sign(ToPlan(x.At), x.Label);
            foreach (var (m, label, tint, facing) in people)
            {
                DrawSign(ci, m, MapSign.Player, 1.1f, tint, facing);
                Sign(m, label);
            }
            if (hereToo) taken.Add(new Rect2(youAt - Vector2.One * 13f, Vector2.One * 26f));
            foreach (var (m, label) in named)
            {
                float half = font.GetStringSize(label, HorizontalAlignment.Left, -1, 14).X * 0.5f;
                var best = new Rect2(); float leastOver = float.MaxValue;
                foreach (var mid in new[] { m + new Vector2(0f, 23f), m - new Vector2(0f, 23f), m + new Vector2(half + 17f, 0f), m - new Vector2(half + 17f, 0f) })
                {
                    var r = new Rect2(mid - new Vector2(half, 9f), new Vector2(2f * half, 18f));
                    float over = board.Encloses(r) ? 0f : 400f;
                    foreach (var t in taken) { var x = t.Intersection(r); over += x.Size.X * x.Size.Y; }
                    if (over < leastOver) { leastOver = over; best = r; }
                    if (over <= 0f) break;
                }
                taken.Add(best);
                Write(ci, label, best.GetCenter(), 14, ink, font, paper);
            }
        }

        /// <summary>A name in lines no wider than so many pixels, where its words allow.</summary>
        static List<string> Wrap(string text, Font f, int px, float wide)
        {
            var lines = new List<string>();
            foreach (var word in (text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string longer = lines.Count == 0 ? word : lines[^1] + " " + word;
                if (lines.Count > 0 && f.GetStringSize(longer, HorizontalAlignment.Left, -1, px).X <= wide) lines[^1] = longer; else lines.Add(word);
            }
            return lines;
        }
    }
}
