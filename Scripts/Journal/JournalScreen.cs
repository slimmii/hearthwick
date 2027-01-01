// The journal as one sees it: an open book, written and drawn in pencil (Scribble.cs, Doodles.cs). Five chapters with a
// tab each: the fish (every kind there is: the ones not caught yet are faint outlines with a hint where to look), the
// animals and the dogs, the sea (what lives there and what lies there), the trade (what there is to find and sell, and who buys it), and the deeds. Whatever is new since the book was last open scribbles itself in, one entry after
// the other, while one watches: the outline, the details, the colour, then the words.
// JournalCard is the slip of paper in the corner of the screen that does the same for one entry, the moment it is
// written down (a fish just caught, a new friend, a deed).
// The book is drawn in "design pixels": 1200 x 800, two pages of 600, scaled to the window.
// Nothing of it is drawn every frame: the book, what is written on its pages and the entry that is being written are layers of their own,
// each made once; what is being written comes out by the shader (Inked), the pencil and the slip are moved (why: Scribble.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Fishing;
using Hearthwick.Runestones.Model;
using Hearthwick.Trade.Model;

namespace Hearthwick.Journal
{
    public sealed partial class JournalScreen : Control, UI.IPage
    {
        public JournalFeature Feature;
        public static readonly string[] Sections = { "fish", "animals", "sea", "trade", "runes", "deeds" };
        static readonly string[] TabNames = { Loc.N("Fish"), Loc.N("Animals"), Loc.N("Sea"), Loc.N("Trade"), Loc.N("Runes"), Loc.N("Deeds") };
        /// <summary>Where a chapter's tab sticks out of the book.</summary>
        static float TabX(int i) => 604f + i * 99f;
        const float TabW = 93f;
        public string Section { get; private set; } = "fish";
        public int Spread { get; private set; }

        const float BookW = 1200f, BookH = 800f, PageW = 600f, Margin = 56f;
        /// <summary>How fast the pencil goes (design pixels of line a second).</summary>
        const float WriteSpeed = 3000f;
        static readonly Color Paper = Palette.Hex("#fbf3e0"), PaperEdge = Palette.Hex("#e6d7b6"), Cover = Palette.Hex("#7a4a2e"), CoverDark = Palette.Hex("#5a3420");
        static readonly Color Lead = Doodles.Lead, Soft = new(Palette.Hex("#6b5a4a"), 0.8f), Blue = new(Palette.Hex("#3d4f7a"), 0.9f), Red = new(Palette.Hex("#c8452f"), 0.95f);
        static readonly Color Faint = new(Palette.Hex("#8a7a66"), 0.5f);

        float u = 1f;            // window pixels per design pixel
        Vector2 origin;          // the book's top left corner in the window
        float shownT, writeT;    // seconds this spread has been open; seconds the entry being written has been at it
        bool skip;
        JournalEntry writing;
        readonly HashSet<JournalEntry> fresh = new();     // new on this visit: they keep their "new!"
        readonly Rect2[] tabRects = new Rect2[Sections.Length];
        Rect2 prevRect, nextRect;
        /// <summary>What writes now: the pages' pen, or the one of the entry being written.</summary>
        Pencil pen;
        Pencil pagePen, inkPen;
        UI.MinimapPiece pages, pencil;
        Inked ink;
        Action write;            // draws the entry being written

        JournalBook Book => Feature.Book;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            AddChild(pages = new UI.MinimapPiece { Name = "Pages", Paint = PaintPages });
            AddChild(ink = new Inked { Name = "Ink", Paint = PaintInk });
            AddChild(pencil = new UI.MinimapPiece { Name = "Pencil", Paint = PaintPencil, Visible = false });
            pen = pagePen = new Pencil(pages);
            inkPen = new Pencil(ink);
        }

        // ---------------------------------------------------------------- turning pages

        int Spreads(string section) => section switch
        {
            "fish" => Math.Max(1, (FishKinds.All.Count + 11) / 12),
            "animals" => 1 + Math.Max(0, (Book.Count(JournalBook.Dog) - 6 + 11) / 12),
            "sea" => 1,
            "trade" => 1 + (JournalBook.Finds.Length + 15) / 16,
            "runes" => Math.Max(1, (Runes.All.Count + 15) / 16),
            _ => Math.Max(1, (Deeds.All.Count + 9) / 10),
        };

        void Shown() { shownT = 0f; writeT = -0.35f; skip = false; writing = null; fresh.Clear(); pages.Modulate = ink.Modulate = Colors.Transparent; QueueRedraw(); }

        /// <summary>Opens the book: at a chapter, or where something new was written, or where it was left.</summary>
        public void Open(string section = null)
        {
            Visible = true;
            if (section == null)
            {
                foreach (var s in Sections)
                    if (Unseen(s) > 0) { section = s; break; }
            }
            if (section != null && Sections.Contains(section) && section != Section) { Section = section; Spread = 0; }
            Spread = Math.Clamp(Spread, 0, Spreads(Section) - 1);
            // (turn to the spread that has the news)
            if (Unseen(Section) > 0)
                for (int i = 0; i < Spreads(Section); i++)
                    if (OnSpread(Section, i).Any(e => e != null && !e.Seen)) { Spread = i; break; }
            Shown();
        }

        public void Go(string section)
        {
            if (!Sections.Contains(section) || section == Section) return;
            Section = section; Spread = 0;
            Shown();
        }

        public void Turn(int by, bool absolute = false)
        {
            int to = Math.Clamp(absolute ? by : Spread + by, 0, Spreads(Section) - 1);
            if (to == Spread) return;
            Spread = to;
            Shown();
        }

        public void Refresh() { if (Visible) { Spread = Math.Clamp(Spread, 0, Spreads(Section) - 1); QueueRedraw(); } }

        int Unseen(string section) => section switch
        {
            "fish" => Book.Of(JournalBook.Fish).Count(e => !e.Seen),
            "animals" => Book.Entries.Count(e => !e.Seen && (e.Kind == JournalBook.Animal || e.Kind == JournalBook.Dog)),
            "sea" => Book.Entries.Count(e => !e.Seen && JournalBook.OfTheSea(e)),
            "trade" => Book.Entries.Count(e => !e.Seen && e.Kind is JournalBook.Goods or JournalBook.Trader),
            "runes" => Book.Of(JournalBook.Rune).Count(e => !e.Seen),
            _ => Book.Of(JournalBook.Deed).Count(e => !e.Seen),
        };

        /// <summary>The entries a spread shows (null where the thing is not found yet).</summary>
        IEnumerable<JournalEntry> OnSpread(string section, int spread)
        {
            switch (section)
            {
                case "fish":
                    foreach (var s in FishKinds.All.All.Skip(spread * 12).Take(12)) yield return Book.Find(JournalBook.Fish, s.Id);
                    break;
                case "animals":
                    if (spread == 0) foreach (var a in JournalBook.Animals) yield return Book.Find(JournalBook.Animal, a);
                    foreach (var d in Dogs(spread)) yield return d;
                    break;
                case "sea":
                    foreach (var a in JournalBook.SeaLife) yield return Book.Find(JournalBook.Sea, a);
                    foreach (var p in Feature.SunkenPlaces) yield return Book.Find(JournalFeature.Place, p.JournalId);
                    break;
                case "trade":
                    if (spread < Spreads("trade") - 1) foreach (var i in JournalBook.Finds.Skip(spread * 16).Take(16)) yield return Book.Find(JournalBook.Goods, i.Id);
                    else foreach (var t in Market.Traders.All) yield return Book.Find(JournalBook.Trader, t.Id);
                    break;
                case "runes":
                    foreach (var r in Runes.All.All.Skip(spread * 16).Take(16)) yield return Book.Find(JournalBook.Rune, r.Id);
                    break;
                default:
                    foreach (var d in Deeds.All.All.Skip(spread * 10).Take(10)) yield return Book.Find(JournalBook.Deed, d.Id);
                    break;
            }
        }

        IEnumerable<JournalEntry> Dogs(int spread) =>
            spread == 0 ? Book.Of(JournalBook.Dog).Take(6) : Book.Of(JournalBook.Dog).Skip(6 + (spread - 1) * 12).Take(12);

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || e.IsEcho()) return;
            bool used = true;
            if (e.IsActionPressed(Names.Of(GameInput.Cancel))) Feature.Toggle(false);
            else if (e.IsActionPressed(Names.Of(GameInput.Left))) Turn(-1);
            else if (e.IsActionPressed(Names.Of(GameInput.Right))) Turn(1);
            else if (e.IsActionPressed(Names.Of(GameInput.Forward))) Go(Sections[Math.Max(0, Array.IndexOf(Sections, Section) - 1)]);
            else if (e.IsActionPressed(Names.Of(GameInput.Back))) Go(Sections[Math.Min(Sections.Length - 1, Array.IndexOf(Sections, Section) + 1)]);
            else if (e.IsActionPressed(Names.Of(GameInput.Jump)) || e.IsActionPressed(Names.Of(GameInput.Accept))) { skip = true; QueueRedraw(); }   // (hurries the pencil)
            else used = false;
            if (used) GetViewport().SetInputAsHandled();
        }

        public override void _Input(InputEvent e)
        {
            if (!Visible || e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mb) return;
            for (int i = 0; i < Sections.Length; i++)
                if (tabRects[i].HasPoint(mb.Position)) { Go(Sections[i]); GetViewport().SetInputAsHandled(); return; }
            if (prevRect.HasPoint(mb.Position)) { Turn(-1); GetViewport().SetInputAsHandled(); }
            else if (nextRect.HasPoint(mb.Position)) { Turn(1); GetViewport().SetInputAsHandled(); }
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            shownT += (float)delta;
            pages.Modulate = ink.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(shownT / 0.18f, 0f, 1f));
            if (writing == null) { pencil.Visible = false; return; }
            writeT += (float)delta;
            float lead = LeadNow();
            ink.Lead = lead;
            // (not before its first line)
            pencil.Visible = lead > 0f && lead < inkPen.Used;
            if (pencil.Visible) pencil.Position = inkPen.PointAt(lead);
            if (!ink.Painted || lead < inkPen.Used) return;
            // the entry is written: it is part of the page now, and the pencil rests a moment before the next
            Book.MarkSeen(writing);
            writeT = -0.3f;
            pages.QueueRedraw();
        }

        /// <summary>How much line the entry being written has come to.</summary>
        float LeadNow() => Math.Max(0f, writeT) * WriteSpeed * u;

        // ---------------------------------------------------------------- drawing

        Vector2 D(float x, float y) => origin + new Vector2(x, y) * u;
        Rect2 R(float x, float y, float w, float h) => new(D(x, y), new Vector2(w, h) * u);

        void Box(Rect2 r, Color c, float radius, Color? border = null, float bw = 0f)
        {
            var sb = new StyleBoxFlat { BgColor = c, AntiAliasing = true };
            sb.SetCornerRadiusAll((int)(radius * u));
            if (border is Color bc) { sb.BorderColor = bc; sb.SetBorderWidthAll(Math.Max(1, (int)(bw * u))); }
            DrawStyleBox(sb, r);
        }

        public override void _Draw()
        {
            var size = Size;
            DrawRect(new Rect2(Vector2.Zero, size), new Color(0.08f, 0.06f, 0.04f, 0.6f));
            u = Mathf.Min(size.X * 0.92f / (BookW + 52f), size.Y * 0.93f / (BookH + 140f));
            origin = new Vector2((size.X - BookW * u) * 0.5f, (size.Y - BookH * u) * 0.5f + 16f * u);
            pages.QueueRedraw(); pencil.QueueRedraw();
            int sec = Array.IndexOf(Sections, Section);

            // the tabs stick out over the top of the right page (the open chapter's is part of the page)
            for (int i = 0; i < Sections.Length; i++)
            {
                var r = R(TabX(i), i == sec ? -64f : -56f, TabW, 90f);
                tabRects[i] = r;
                Box(r, i == sec ? Paper : PaperEdge.Darkened(0.06f), 12f, CoverDark, 2f);
            }
            // the cover, the block of pages, the two pages, the fold
            Box(R(-26f, -20f, BookW + 52f, BookH + 44f), CoverDark, 22f);
            Box(R(-22f, -18f, BookW + 44f, BookH + 36f), Cover, 20f);
            Box(R(-7f, -5f, BookW + 14f, BookH + 13f), PaperEdge.Darkened(0.12f), 9f);
            Box(R(-3f, -2f, BookW + 6f, BookH + 7f), PaperEdge, 8f);
            Box(R(0f, 0f, BookW, BookH), Paper, 7f);
            for (int i = 0; i < Sections.Length; i++)
                if (i == sec) DrawRect(R(TabX(i) + 2f, -4f, TabW - 4f, 12f), Paper);   // the open tab runs into the page
            for (int i = 0; i < 16; i++)
            {
                float a = 0.11f * Mathf.Pow(1f - i / 16f, 2f);
                DrawRect(R(PageW - (i + 1) * 3f, 0f, 3f, BookH), new Color(0.35f, 0.24f, 0.14f, a));
                DrawRect(R(PageW + i * 3f, 0f, 3f, BookH), new Color(0.35f, 0.24f, 0.14f, a));
            }
            // ruled lines, printed faintly
            for (float y = 150f; y < BookH - 40f; y += 30f)
            {
                DrawLine(D(Margin - 14f, y), D(PageW - 40f, y), new Color(0.45f, 0.58f, 0.72f, 0.13f), Math.Max(1f, u));
                DrawLine(D(PageW + 40f, y), D(BookW - Margin + 14f, y), new Color(0.45f, 0.58f, 0.72f, 0.13f), Math.Max(1f, u));
            }
            // a ribbon to keep the place
            DrawColoredPolygon(new[] { D(548f, -18f), D(574f, -18f), D(574f, 64f), D(561f, 50f), D(548f, 64f) }, Palette.Hex("#c8452f"));

            string keys = Loc.F("{0} / {1} turn the page     {2} / {3} chapter     {4} close", GameInput.KeyName(GameInput.Left), GameInput.KeyName(GameInput.Right),
                GameInput.KeyName(GameInput.Forward), GameInput.KeyName(GameInput.Back), GameInput.KeyName(JournalFeature.Action));
            var font = ThemeDB.FallbackFont;
            int fs = Math.Max(11, (int)(15f * u));
            var ts = font.GetStringSize(keys, HorizontalAlignment.Left, -1, fs);
            DrawString(font, new Vector2((size.X - ts.X) * 0.5f, origin.Y + (BookH + 58f) * u), keys, HorizontalAlignment.Left, -1, fs, new Color(Paper, 0.85f));
        }

        /// <summary>All that is written in pencil, but for the entry that is being written.</summary>
        void PaintPages(UI.MinimapPiece on)
        {
            pen = pagePen;
            pen.Scale = inkPen.Scale = u;
            int sec = Array.IndexOf(Sections, Section);
            pen.Begin();
            for (int i = 0; i < Sections.Length; i++)
            {
                var r = tabRects[i];
                float sz = 19f;
                while (sz > 11f && Pencil.Measure(Loc.T(TabNames[i]), sz) > TabW - 22f) sz -= 0.5f;
                sz *= u;
                pen.TextCentred(Loc.T(TabNames[i]), r.Position + new Vector2(r.Size.X * 0.5f, 31f * u), sz, i == sec ? Lead : Soft, 1.7f, 40 + i);
                int nu = Unseen(Sections[i]);
                if (nu > 0 && i != sec) pen.Stroke(Pencil.Ellipse(r.Position + new Vector2(r.Size.X - 18f * u, 14f * u), 7f * u, 7f * u), Red, 2.2f, 1f, 90 + i);
            }
            writing = null; write = null;
            switch (Section)
            {
                case "fish": FishPages(); break;
                case "animals": AnimalPages(); break;
                case "sea": SeaPages(); break;
                case "trade": TradePages(); break;
                case "runes": RunePages(); break;
                default: DeedPages(); break;
            }
            pen.Begin();
            // page numbers and how to get about
            int spreads = Spreads(Section);
            prevRect = Spread > 0 ? R(20f, BookH - 60f, 90f, 50f) : default;
            nextRect = Spread < spreads - 1 ? R(BookW - 110f, BookH - 60f, 90f, 50f) : default;
            if (Spread > 0) { pen.Text("<", D(34f, BookH - 26f), 18f * u, Soft, 1.6f, 7); pen.Stroke(new[] { D(36f, BookH - 34f), D(52f, BookH - 44f) }, Soft, 1.6f); pen.Stroke(new[] { D(36f, BookH - 34f), D(52f, BookH - 24f) }, Soft, 1.6f); }
            if (Spread < spreads - 1) { pen.Stroke(new[] { D(BookW - 36f, BookH - 34f), D(BookW - 52f, BookH - 44f) }, Soft, 1.6f); pen.Stroke(new[] { D(BookW - 36f, BookH - 34f), D(BookW - 52f, BookH - 24f) }, Soft, 1.6f); }
            pen.TextCentred((Spread * 2 + 1).ToString(), D(PageW * 0.5f, BookH - 24f), 12f * u, Faint, 1.3f, 11);
            pen.TextCentred((Spread * 2 + 2).ToString(), D(PageW * 1.5f, BookH - 24f), 12f * u, Faint, 1.3f, 12);
            pen.Flush();
            ink.Painted = false;
            ink.Lead = LeadNow();
            ink.QueueRedraw();
        }

        void PaintInk(UI.MinimapPiece on)
        {
            inkPen.Begin();
            if (write != null) { pen = inkPen; write(); pen = pagePen; inkPen.Flush(); }
            ink.Painted = true;
        }

        /// <summary>One entry of the page: drawn at once if it was seen before, scribbled in as far as the pencil has come if
        /// it is the next new one, and left out if it is still to come.</summary>
        void Entry(JournalEntry e, Action draw)
        {
            if (e == null || e.Seen || skip)
            {
                if (e != null && !e.Seen) { fresh.Add(e); Book.MarkSeen(e); }
                pen.Begin();
                draw();
                return;
            }
            fresh.Add(e);
            if (writing != null) return;                       // one at a time: this one waits its turn
            writing = e; write = draw;                         // (PaintInk)
        }

        /// <summary>The pencil itself, its point where it stands.</summary>
        void PaintPencil(UI.MinimapPiece on)
        {
            var tip = Vector2.Zero;
            var dir = new Vector2(0.62f, -0.78f); var n = new Vector2(-dir.Y, dir.X);
            float w = 6.5f * u;
            Vector2 P(float along, float side) => tip + dir * along * u + n * side * w;
            on.DrawColoredPolygon(new[] { tip, P(16f, -1f), P(16f, 1f) }, Palette.Hex("#e9c9a0"));
            on.DrawColoredPolygon(new[] { tip, P(5f, -0.31f), P(5f, 0.31f) }, Palette.Hex("#3a3230"));
            on.DrawColoredPolygon(new[] { P(16f, -1f), P(86f, -1f), P(86f, 1f), P(16f, 1f) }, Palette.Hex("#f2c14e"));
            on.DrawColoredPolygon(new[] { P(86f, -1f), P(96f, -1f), P(96f, 1f), P(86f, 1f) }, Palette.Hex("#a7a59f"));
            on.DrawColoredPolygon(new[] { P(96f, -1f), P(108f, -1f), P(108f, 1f), P(96f, 1f) }, Palette.Hex("#f09aa0"));
            on.DrawLine(P(16f, 0f), P(86f, 0f), new Color(0.75f, 0.55f, 0.1f, 0.6f), Math.Max(1f, u));
        }

        /// <summary>A page's heading: the chapter in big letters, underlined twice in a hurry, and a few words beside it.</summary>
        void Heading(int page, string title, string sub, int seed)
        {
            pen.Begin();
            float x = page * PageW + Margin;
            float w = pen.Text(title, D(x, 100f), 40f * u, Lead, 2.4f, seed);
            pen.Stroke(Pencil.Curve(new[] { D(x - 6f, 114f), D(x + w / u * 0.5f, 110f), D(x + w / u + 14f, 115f) }), Lead, 2f, 1.2f, seed + 1);
            pen.Stroke(Pencil.Curve(new[] { D(x + w / u + 6f, 121f), D(x + w / u * 0.4f, 119f), D(x + 4f, 123f) }), Lead, 1.6f, 1.2f, seed + 2);
            if (!string.IsNullOrEmpty(sub))
                pen.Text(sub, D(page * PageW + PageW - Margin - Pencil.Measure(sub, 15f), 100f), 15f * u, Soft, 1.5f, seed + 3);
        }

        void NewMark(Vector2 at, int seed)
        {
            float w = pen.Text(Loc.T("new!"), at, 13f * u, Red, 1.8f, seed);
            pen.Stroke(Pencil.Ellipse(at + new Vector2(w * 0.5f, -5f * u), w * 0.72f, 12f * u, -0.4f, Mathf.Tau + 0.5f), Red, 1.7f, 1.3f, seed + 1);
        }

        static string Cm(float cm) => Loc.F("{0} cm", (int)MathF.Round(cm));

        /// <summary>An entry's name as the page writes it: a dog's is its own, a fish's, an animal's or a deed's is
        /// written down in English (the file keeps it so) and translated here.</summary>
        internal static string NameOf(JournalEntry e) => e.Kind is JournalBook.Dog or JournalBook.Rune ? e.Name : Loc.T(e.Name);

        // ---- fish: two columns of three to a page

        void FishPages()
        {
            var all = FishKinds.All.All;
            int have = Book.Count(JournalBook.Fish);
            Heading(0, Loc.T(Spread == 0 ? "Fish" : "More fish"), Loc.F("{0} of {1} kinds", have, all.Count), 100);
            pen.Begin();
            string aside = Loc.T("and most of them are back in the water");
            pen.Text(aside, D(PageW + PageW - Margin - Pencil.Measure(aside, 13f), 100f), 13f * u, Soft, 1.4f, 108);
            int first = Spread * 12;
            for (int i = 0; i < 12 && first + i < all.Count; i++)
            {
                var sp = all[first + i];
                int page = i / 6, col = (i % 6) % 2, row = (i % 6) / 2;
                float cx = page * PageW + Margin + col * 248f, cy = 138f + row * 204f;
                var e = Book.Find(JournalBook.Fish, sp.Id);
                int seed = 1000 + (first + i) * 31;
                if (e == null)
                {
                    pen.Begin();
                    Doodles.Fish(pen, sp, R(cx + 14f, cy + 8f, 200f, 100f), seed, false);
                    pen.Text("?", D(cx + 104f, cy + 72f), 26f * u, Faint, 2f, seed + 1);
                    float y = cy + 134f;
                    foreach (var line in Pencil.Wrap(Loc.F("look {0}", sp.WhereIn(Loc.T)), 12.5f, 220f)) { pen.Text(line, D(cx + 12f, y), 12.5f * u, Faint, 1.3f, seed + 2); y += 18f; }
                    continue;
                }
                Entry(e, () =>
                {
                    Doodles.Fish(pen, sp, R(cx + 10f, cy + 2f, 210f, 105f), seed);
                    float w = pen.Text(NameOf(e), D(cx + 12f, cy + 128f), 19f * u, Lead, 1.9f, seed + 1);
                    float y = cy + 147f;
                    foreach (var line in Pencil.Wrap(Loc.T(sp.Note), 12.5f, 224f).Take(2)) { pen.Text(line, D(cx + 12f, y), 12.5f * u, Blue, 1.35f, seed + 2); y += 16f; }
                    string stats = Loc.F("biggest {0}", Cm(e.Best));
                    float sw = pen.Text(stats, D(cx + 12f, y + 3f), 12.5f * u, Soft, 1.35f, seed + 3);
                    Tally(D(cx + 12f, y + 3f) + new Vector2(sw + 12f * u, 0f), e.Count, seed + 4);
                    if (sp.Whopper(e.Best)) Star(D(cx + 12f, cy + 128f) + new Vector2(w + 12f * u, -8f * u), 8f, seed + 5);
                    Doodles.Price(pen, D(cx + 214f, cy + 98f), 13f * u, BagItems.All.Get(BagItems.FishId(sp.Id))?.Price ?? 0, seed + 8);
                    if (fresh.Contains(e)) NewMark(D(cx + 190f, cy + 4f), seed + 6);
                });
            }
        }

        /// <summary>How many, the way one counts on paper: strokes in fives, the fifth across.</summary>
        void Tally(Vector2 at, int n, int seed)
        {
            n = Math.Min(n, 20);
            float x = 0f;
            for (int i = 0; i < n; i++)
            {
                if (i % 5 == 4) { pen.Stroke(new[] { at + new Vector2(x - 25f * u, -2f * u), at + new Vector2(x - 2f * u, -11f * u) }, Soft, 1.4f, 1f, seed + i); x += 7f * u; continue; }
                pen.Stroke(new[] { at + new Vector2(x, 0f), at + new Vector2(x + 1.5f * u, -12f * u) }, Soft, 1.4f, 1f, seed + i);
                x += 5.5f * u;
            }
        }

        void Star(Vector2 c, float r, int seed)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.DegToRad(-90f + 36f * i), rr = (i % 2 == 0 ? r : r * 0.45f) * u;
                pts.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr);
            }
            pen.Stroke(pts, new Color(Palette.Hex("#d99a1f"), 0.95f), 1.6f, 0.6f, seed);
        }

        // ---- animals on the left, dogs on the right (and on every page after)

        void AnimalPages()
        {
            var dogs = Dogs(Spread).ToList();
            int dogCount = Book.Count(JournalBook.Dog);
            if (Spread == 0)
            {
                Heading(0, Loc.T("Animals"), Loc.F("{0} of {1}", Book.Count(JournalBook.Animal), JournalBook.Animals.Length), 200);
                // (two to a row; more than three rows are drawn smaller, so they fit on the page)
                int rows = (JournalBook.Animals.Length + 1) / 2;
                float k = rows > 3 ? 0.74f : 1f;
                for (int i = 0; i < JournalBook.Animals.Length; i++)
                {
                    string kind = JournalBook.Animals[i];
                    // (an odd one out stands in the middle of its row)
                    bool alone = i == JournalBook.Animals.Length - 1 && i % 2 == 0;
                    float cx = Margin + (alone ? 124f : (i % 2) * 248f), cy = 138f + (i / 2) * 204f * k;
                    var e = Book.Find(JournalBook.Animal, kind);
                    int seed = 2000 + i * 31;
                    if (e == null)
                    {
                        pen.Begin();
                        Doodles.Animal(pen, kind, R(cx + 117f - 65f * k, cy, 130f * k, 130f * k), seed, false);
                        pen.TextCentred("?", D(cx + 117f, cy + 160f * k), 22f * k * u, Faint, 1.9f, seed + 1);
                        continue;
                    }
                    Entry(e, () =>
                    {
                        Doodles.Animal(pen, kind, R(cx + 117f - 71f * k, cy - 6f * k, 142f * k, 142f * k), seed);
                        float below = cy + (k < 1f ? 118f : 152f);
                        pen.TextCentred(NameOf(e), D(cx + 117f, below), (k < 1f ? 17f : 19f) * u, Lead, 1.9f, seed + 1);
                        string met = kind switch
                        {
                            "horse" => Loc.F("rode one on day {0}", e.Day),
                            "goat" or "polar_bear" => Loc.F("met one on day {0}", e.Day),
                            "dolphin" => Loc.F("petted one on day {0}", e.Day),
                            _ => Loc.F("led one on day {0}", e.Day),
                        };
                        pen.TextCentred(met, D(cx + 117f, below + (k < 1f ? 15f : 20f)), (k < 1f ? 11.5f : 12.5f) * u, Soft, 1.35f, seed + 2);
                        if (!string.IsNullOrEmpty(e.Place)) pen.TextCentred(Hearthwick.World.WorldLayout.ShowRegion(e.Place), D(cx + 117f, below + (k < 1f ? 28f : 37f)), (k < 1f ? 10.5f : 11.5f) * u, Blue, 1.3f, seed + 3);
                        if (fresh.Contains(e)) NewMark(D(cx + 180f, cy + 18f * k), seed + 6);
                    });
                }
            }
            int firstDogPage = Spread == 0 ? 1 : 0;
            Heading(firstDogPage, Loc.T(Spread == 0 ? "Dogs" : "More dogs"), dogCount == 1 ? Loc.T("one friend") : Loc.F("{0} friends", dogCount), 300);
            if (dogCount == 0)
            {
                pen.Begin();
                Doodles.Icon(pen, "paw", R(PageW + 230f, 250f, 140f, 140f), 310, false);
                float y = 440f;
                foreach (var line in Pencil.Wrap(Loc.T("No dog is my friend yet. The wild ones like to be greeted, I hear."), 15f, 400f)) { pen.TextCentred(line, D(PageW * 1.5f, y), 15f * u, Faint, 1.5f, 311); y += 26f; }
                return;
            }
            for (int i = 0; i < dogs.Count; i++)
            {
                var e = dogs[i];
                int page = firstDogPage + i / 6;
                float cx = page * PageW + Margin + ((i % 6) % 2) * 248f, cy = 138f + ((i % 6) / 2) * 204f;
                int seed = 3000 + (Spread * 12 + i) * 31;
                var (look, pup) = Doodles.DogLook(e.Look);
                Entry(e, () =>
                {
                    Doodles.Dog(pen, look, pup, R(cx + 46f, cy - 6f, 142f, 142f), seed);
                    pen.TextCentred(e.Name, D(cx + 117f, cy + 152f), 19f * u, Lead, 1.9f, seed + 1);
                    pen.TextCentred(Loc.F("my friend since day {0}", e.Day), D(cx + 117f, cy + 172f), 12.5f * u, Soft, 1.35f, seed + 2);
                    if (!string.IsNullOrEmpty(e.Place)) pen.TextCentred(Hearthwick.World.WorldLayout.ShowRegion(e.Place), D(cx + 117f, cy + 189f), 11.5f * u, Blue, 1.3f, seed + 3);
                    if (fresh.Contains(e)) NewMark(D(cx + 180f, cy + 18f), seed + 6);
                });
            }
        }

        // ---- the sea: who lives there on the left, what lies there on the right

        void SeaPages()
        {
            Heading(0, Loc.T("The sea"), Loc.F("{0} of {1} met", Book.Count(JournalBook.Sea), JournalBook.SeaLife.Length), 500);
            for (int i = 0; i < JournalBook.SeaLife.Length; i++)
                SeaThing(0, i, false, JournalBook.SeaLife[i], Book.Find(JournalBook.Sea, JournalBook.SeaLife[i]), true, null);
            var places = Feature.SunkenPlaces;
            Heading(1, Loc.T("Down below"), Loc.F("{0} of {1} found", places.Count(p => Book.Has(JournalFeature.Place, p.JournalId)), places.Count), 540);
            for (int i = 0; i < places.Count; i++)
                SeaThing(1, i, i == places.Count - 1 && i % 2 == 0, places[i].JournalId, Book.Find(JournalFeature.Place, places[i].JournalId), false,
                    Book.Has(JournalFeature.Place, places[i].ToldId) ? Loc.T("Nerissa put it on my map") : null);
        }

        /// <summary>A creature or a place, six to a page; what is not found yet is an outline with a question mark, or a hint.</summary>
        void SeaThing(int page, int i, bool alone, string id, JournalEntry e, bool creature, string hint)
        {
            float cx = page * PageW + Margin + (alone ? 124f : (i % 2) * 248f), cy = 138f + (i / 2) * 204f;
            int seed = 5000 + page * 500 + i * 31;
            if (e == null)
            {
                pen.Begin();
                Doodles.Sea(pen, id, R(cx + 52f, cy, 130f, 130f), seed, false);
                if (hint != null) pen.TextCentred(hint, D(cx + 117f, cy + 160f), 12.5f * u, Blue, 1.35f, seed + 1);
                else pen.TextCentred("?", D(cx + 117f, cy + 160f), 22f * u, Faint, 1.9f, seed + 1);
                return;
            }
            Entry(e, () =>
            {
                Doodles.Sea(pen, id, R(cx + 46f, cy - 6f, 142f, 142f), seed);
                string name = NameOf(e);
                float size = 19f;
                while (size > 11f && Pencil.Measure(name, size) > 238f) size -= 0.5f;
                pen.TextCentred(name, D(cx + 117f, cy + 152f), size * u, Lead, 1.9f, seed + 1);
                pen.TextCentred(creature ? Loc.F("met one on day {0}", e.Day) : Loc.F("found on day {0}", e.Day), D(cx + 117f, cy + 172f), 12.5f * u, Soft, 1.35f, seed + 2);
                if (creature && !string.IsNullOrEmpty(e.Place)) pen.TextCentred(Hearthwick.World.WorldLayout.ShowRegion(e.Place), D(cx + 117f, cy + 189f), 11.5f * u, Blue, 1.3f, seed + 3);
                if (fresh.Contains(e)) NewMark(D(cx + 180f, cy + 18f), seed + 6);
            });
        }

        // ---- the trade: what there is to find, eight to a page; on the last spread who buys it, three to a page

        void TradePages()
        {
            if (Spread == Spreads("trade") - 1) { TraderPages(); return; }
            var all = JournalBook.Finds;
            Heading(0, Loc.T("To find"), Loc.F("{0} of {1} kinds", Book.Count(JournalBook.Goods), all.Length), 600);
            pen.Begin();
            string aside = Loc.T("(new ones every morning at six)");
            pen.Text(aside, D(PageW + PageW - Margin - Pencil.Measure(aside, 13f), 100f), 13f * u, Soft, 1.4f, 608);
            int first = Spread * 16;
            for (int i = 0; i < 16 && first + i < all.Length; i++)
            {
                var item = all[first + i];
                int page = i / 8, col = (i % 8) % 2, row = (i % 8) / 2;
                float cx = page * PageW + Margin - 14f + col * 258f, cy = 138f + row * 152f, tx = cx + 108f;
                const float wide = 144f;
                var e = Book.Find(JournalBook.Goods, item.Id);
                int seed = 6000 + (first + i) * 31;
                if (e == null)
                {
                    pen.Begin();
                    Doodles.Find(pen, item.Id, R(cx + 4f, cy + 4f, 92f, 92f), seed, false);
                    pen.Text("?", D(tx, cy + 34f), 22f * u, Faint, 1.9f, seed + 1);
                    float y = cy + 58f;
                    foreach (var line in Pencil.Wrap(Loc.F("look {0}", Loc.T(item.Where)), 12f, wide)) { pen.Text(line, D(tx, y), 12f * u, Faint, 1.3f, seed + 2); y += 16f; }
                    continue;
                }
                Entry(e, () =>
                {
                    Doodles.Find(pen, item.Id, R(cx, cy, 100f, 100f), seed);
                    float y = cy + 26f;
                    foreach (var line in Pencil.Wrap(Loc.T(item.Name), 17f, wide)) { pen.Text(line, D(tx, y), 17f * u, Lead, 1.8f, seed + 1); y += 21f; }
                    Doodles.Price(pen, D(tx + 13f, y + 5f), 14f * u, item.Price, seed + 3);
                    y += 36f;
                    foreach (var b in Feature.Buyers.Where(b => b.Trader.Want(item.Id) && b.Known()))
                    {
                        pen.Text(Loc.F("{0} pays {1}", b.Trader.Name, item.Price * 2), D(tx, y), 12.5f * u, Blue, 1.35f, seed + 4);
                        y += 17f;
                    }
                    if (fresh.Contains(e)) NewMark(D(cx + 56f, cy + 118f), seed + 6);
                });
            }
        }

        void TraderPages()
        {
            var all = Market.Traders.All;
            int met = Book.Count(JournalBook.Trader), coins = Book.Of(JournalBook.Trader).Sum(e => e.Count);
            Heading(0, Loc.T("Who buys it"), Loc.F("{0} of {1} met", met, all.Count), 640);
            if (coins > 0)
            {
                pen.Begin();
                string sum = Loc.F("{0} coins earned, all together", coins);
                pen.Text(sum, D(PageW + PageW - Margin - Pencil.Measure(sum, 13f), 100f), 13f * u, Soft, 1.4f, 648);
            }
            for (int i = 0; i < all.Count; i++)
            {
                var t = all[i];
                float x = i / 4 * PageW + Margin, y = 136f + (i % 4) * 153f, tx = x + 146f;
                var e = Book.Find(JournalBook.Trader, t.Id);
                var b = Feature.Buyers.FirstOrDefault(q => q.Trader == t);
                int seed = 6600 + i * 31;
                if (e == null)
                {
                    pen.Begin();
                    Doodles.Trader(pen, t.Id, R(x, y, 122f, 122f), seed, false);
                    pen.Text("?", D(tx, y + 40f), 26f * u, Faint, 2f, seed + 1);
                    // (a wagon is on the map; who else there is, one has to find out)
                    string hint = t.Home || b == null ? Loc.T("there must be somebody else who buys things") : Loc.F("{0}, I hear. We have not met.", b.Shown());
                    float ly = y + 68f;
                    foreach (var line in Pencil.Wrap(hint, 13f, 310f)) { pen.Text(line, D(tx, ly), 13f * u, Faint, 1.35f, seed + 2); ly += 18f; }
                    continue;
                }
                Entry(e, () =>
                {
                    Doodles.Trader(pen, t.Id, R(x, y, 122f, 122f), seed);
                    pen.Text(b?.Shown() ?? t.Name, D(tx, y + 24f), 19f * u, Lead, 1.9f, seed + 1);
                    if (!t.Home) pen.Text(Loc.T(t.Trade), D(tx, y + 43f), 13f * u, Soft, 1.4f, seed + 2);
                    float ly = y + 63f;
                    string wants = Loc.F("wants: {0}", string.Join(", ", t.Wants.Select(w => Loc.T(BagItems.All.Get(w).Name).ToLowerInvariant())));
                    foreach (var line in Pencil.Wrap(wants, 12.5f, 340f).Take(4)) { pen.Text(line, D(tx, ly), 12.5f * u, Blue, 1.4f, seed + 3); ly += 16f; }
                    pen.Text(e.Count > 0 ? Loc.F("paid me {0} coins so far", e.Count) : Loc.T("I have not sold them anything yet"), D(tx, ly + 3f), 13f * u, e.Count > 0 ? Lead : Soft, 1.4f, seed + 4);
                    if (fresh.Contains(e)) NewMark(D(x + 96f, y + 16f), seed + 6);
                });
            }
        }

        // ---- the runes: a rubbing of each rune woken, eight to a page; the ones still asleep say where to look

        void RunePages()
        {
            var all = Runes.All.All;
            Heading(0, Loc.T("Runes"), Loc.F("{0} of {1} woken", all.Count(r => Book.Has(JournalBook.Rune, r.Id)), all.Count), 700);
            pen.Begin();
            string aside = Spread == 0 ? Loc.T("(every stone I wake hums toward another)") : Loc.T("(the sea keeps runes of its own)");
            pen.Text(aside, D(PageW + PageW - Margin - Pencil.Measure(aside, 13f), 100f), 13f * u, Soft, 1.4f, 708);
            var told = new HashSet<string>(Feature.ToldRunes);
            int first = Spread * 16;
            for (int i = 0; i < 16 && first + i < all.Count; i++)
            {
                var rune = all[first + i];
                int page = i / 8, col = (i % 8) % 2, row = (i % 8) / 2;
                float cx = page * PageW + Margin - 14f + col * 258f, cy = 136f + row * 152f, tx = cx + 92f;
                const float wide = 158f;
                var e = Book.Find(JournalBook.Rune, rune.Id);
                int seed = 7100 + (first + i) * 31;
                if (e == null)
                {
                    pen.Begin();
                    Doodles.Rubbing(pen, rune, R(cx + 6f, cy + 6f, 76f, 124f), seed, false);
                    pen.Text("?", D(tx, cy + 34f), 22f * u, Faint, 1.9f, seed + 1);
                    float y = cy + 58f;
                    foreach (var line in Pencil.Wrap(Loc.F("look {0}", Loc.T(rune.Where)), 12f, wide).Take(3)) { pen.Text(line, D(tx, y), 12f * u, Faint, 1.3f, seed + 2); y += 16f; }
                    if (told.Contains(rune.Id)) pen.Text(Loc.T("(it is on my map)"), D(tx, y + 4f), 12f * u, Blue, 1.35f, seed + 3);
                    continue;
                }
                Entry(e, () =>
                {
                    Doodles.Rubbing(pen, rune, R(cx, cy, 84f, 136f), seed);
                    pen.Text(e.Name, D(tx, cy + 24f), 19f * u, Lead, 1.9f, seed + 1);
                    pen.Text(Loc.F("the rune of {0}", Loc.T(rune.Meaning).ToLowerInvariant()), D(tx, cy + 43f), 12.5f * u, Soft, 1.35f, seed + 2);
                    float y = cy + 66f;
                    foreach (var line in Pencil.Wrap("\u201c" + Loc.T(rune.Saying) + "\u201d", 12.5f, wide).Take(3)) { pen.Text(line, D(tx, y), 12.5f * u, Blue, 1.35f, seed + 3); y += 17f; }
                    pen.Text(Loc.F("woke it on day {0}", e.Day), D(tx, y + 4f), 11.5f * u, Faint, 1.3f, seed + 4);
                    if (fresh.Contains(e)) NewMark(D(cx + 60f, cy + 146f), seed + 6);
                });
            }
        }

        // ---- deeds: five to a page, a box to tick

        void DeedPages()
        {
            var all = Deeds.All.All;
            Heading(0, Loc.T(Spread == 0 ? "Deeds" : "More deeds"), Loc.F("{0} of {1}", Book.Count(JournalBook.Deed), all.Count), 400);
            int first = Spread * 10;
            for (int i = 0; i < 10 && first + i < all.Count; i++)
            {
                var d = all[first + i];
                int page = i / 5;
                float x = page * PageW + Margin, y = 140f + (i % 5) * 122f;
                var e = Book.Find(JournalBook.Deed, d.Id);
                int seed = 4000 + (first + i) * 31;
                void Row(bool done)
                {
                    Doodles.Icon(pen, d.Doodle, R(x - 4f, y + 2f, 96f, 96f), seed, done);
                    pen.Text(Loc.T(d.Name), D(x + 108f, y + 40f), 19f * u, done ? Lead : Faint, 1.9f, seed + 1);
                    float ly = y + 62f;
                    foreach (var line in Pencil.Wrap(Loc.T(d.How), 12.5f, 330f).Take(2)) { pen.Text(line, D(x + 108f, ly), 12.5f * u, done ? Blue : Faint, 1.35f, seed + 2); ly += 17f; }
                    // the box, and the tick in it
                    var b = D(x + 456f, y + 34f);
                    pen.Stroke(new[] { b, b + new Vector2(24f, 1f) * u, b + new Vector2(25f, 25f) * u, b + new Vector2(0f, 24f) * u, b + new Vector2(0f, -1f) * u }, done ? Lead : Faint, 1.5f, 1f, seed + 3);
                    if (!done) return;
                    pen.Stroke(new[] { b + new Vector2(4f, 12f) * u, b + new Vector2(11f, 21f) * u, b + new Vector2(31f, -9f) * u }, Red, 2.6f, 0.8f, seed + 4);
                    pen.TextCentred(Loc.F("day {0}", e.Day), b + new Vector2(13f, 45f) * u, 11.5f * u, Soft, 1.3f, seed + 5);
                }
                if (e == null) { pen.Begin(); Row(false); continue; }
                Entry(e, () =>
                {
                    Row(true);
                    if (fresh.Contains(e)) NewMark(D(x + 392f, y + 26f), seed + 6);
                });
            }
        }
    }

    /// <summary>The slip of paper in the corner of the screen: what was just written in the journal, drawn while one looks.
    /// A fish's slip stays for as long as the fish is held up; the others go by themselves.</summary>
    public sealed partial class JournalCard : Control
    {
        const float SlideIn = 0.28f, Stay = 4.4f, SlideOut = 0.35f, WriteSpeed = 2300f;
        static readonly Color Paper = Palette.Hex("#fbf3e0"), Lead = Doodles.Lead, Soft = new(Palette.Hex("#6b5a4a"), 0.85f), Red = new(Palette.Hex("#c8452f"), 0.95f);

        readonly Queue<(Noted N, bool Hold)> queue = new();
        Noted cur; bool showing, hold;
        float t, leaving = -1f;
        /// <summary>What is written on it, made off the main thread (some twenty milliseconds of strokes), and the one that is hung up.</summary>
        System.Threading.Tasks.Task<Pencil.Drawn> writing;
        Pencil.Drawn drawn;
        UI.MinimapPiece slip;
        Inked ink;
        float u = 1f;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            AddChild(slip = new UI.MinimapPiece { Name = "Slip", Paint = PaintSlip, Visible = false });
            slip.AddChild(ink = new Inked { Name = "Ink", Paint = on => { if (showing && drawn != null) { drawn.Hand(on); ink.Painted = true; } } });
        }

        void Again()
        {
            ink.Painted = false; ink.Lead = 0f; drawn = null;
            writing = Write();
            slip.QueueRedraw(); ink.QueueRedraw();
        }

        /// <summary>It is written: on to the slip (the pencil is not there yet: the slip is still sliding in).</summary>
        void Written()
        {
            if (writing is not { IsCompleted: true } t) return;
            writing = null;
            if (t.IsFaulted) { GD.PrintErr($"[journal] a slip: {t.Exception?.InnerException}"); return; }
            drawn = t.Result;
            ink.QueueRedraw();
        }

        /// <summary>The book is open: it shows what is new itself, so the slips stay away meanwhile (the one held for a fish
        /// in hand comes back when the book shuts).</summary>
        public bool BookOpen { get => bookOpen; set { if (bookOpen != value) { bookOpen = value; Place(); } } }
        bool bookOpen;

        public void Show(Noted n, bool holdIt)
        {
            if (bookOpen && !holdIt) return;
            if (showing)
            {
                if (!holdIt || hold) { queue.Enqueue((n, holdIt)); return; }
                // a fish in hand does not wait behind older news: its slip goes on top, and the rest follows after it
                var rest = queue.ToList();
                queue.Clear();
                if (leaving < 0f) queue.Enqueue((cur, false));
                foreach (var q in rest) queue.Enqueue(q);
            }
            cur = n; hold = holdIt; showing = true; t = 0f; leaving = -1f;
            Again();
            Place();
        }

        /// <summary>The held slip may go now (after it has been there long enough to read).</summary>
        public void Release()
        {
            hold = false;
            // (ones waiting that were to be held are for a fish no longer in hand)
            if (queue.Count > 0) { var rest = queue.Select(q => (q.N, false)).ToList(); queue.Clear(); foreach (var q in rest) queue.Enqueue(q); }
        }

        public override void _Process(double delta)
        {
            if (bookOpen) { if (!hold) showing = false; queue.Clear(); return; }
            if (!showing) { slip.Visible = false; return; }
            Written();
            t += (float)delta;
            if (leaving < 0f && !hold && t > Stay) leaving = 0f;
            if (leaving >= 0f)
            {
                leaving += (float)delta;
                if (leaving >= SlideOut)
                {
                    showing = false;
                    if (queue.Count > 0) { var (n, h) = queue.Dequeue(); Show(n, h); }
                }
            }
            Place();
        }

        float Wide => 300f;
        float High => cur.Entry.Kind == JournalBook.Fish ? 236f : 222f;

        /// <summary>The slip where it hangs now, and as much on it as the pencil has come to.</summary>
        void Place()
        {
            slip.Visible = showing && !bookOpen;
            if (!slip.Visible) return;
            float s = Mathf.Clamp(Size.Y / 1080f, 0.65f, 1.7f);
            if (s != u) { u = s; Again(); }
            float slide = leaving >= 0f ? Mathf.Clamp(leaving / SlideOut, 0f, 1f) : 1f - Mathf.Clamp(t / SlideIn, 0f, 1f);
            slide = slide * slide;
            // (under the minimap when it shows: UI/Minimap.cs; while building nothing hangs up there, and the floors' buttons come under it)
            float top = GameWorld.Current?.Mode is GameMode.Build or GameMode.Plot ? 36f : Math.Max(150f * s, UI.MinimapView.Bottom + 26f);
            slip.Position = new Vector2(Size.X - (Wide + 34f) * s + slide * (Wide + 80f) * s, top);
            slip.Rotation = Mathf.DegToRad(-3f + slide * 10f);
            ink.Lead = Math.Max(0f, t - SlideIn * 0.6f) * WriteSpeed * u;
        }

        void PaintSlip(UI.MinimapPiece on)
        {
            if (!showing) return;
            float w = Wide, h = High;
            on.DrawRect(new Rect2(5f * u, 7f * u, w * u, h * u), new Color(0f, 0f, 0f, 0.22f));
            on.DrawRect(new Rect2(0f, 0f, w * u, h * u), Paper);
            on.DrawRect(new Rect2(0f, 0f, w * u, h * u), Palette.Hex("#d9c8a4"), false, Math.Max(1f, 1.5f * u));
            // a piece of tape holds it
            on.DrawSetTransform(new Vector2((w * 0.5f - 44f) * u, -13f * u), Mathf.DegToRad(-4f), Vector2.One);
            on.DrawRect(new Rect2(0f, 0f, 88f * u, 26f * u), new Color(0.96f, 0.9f, 0.62f, 0.72f));
            on.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        }

        /// <summary>What is written and drawn on the slip: the words here, the strokes off the main thread.</summary>
        System.Threading.Tasks.Task<Pencil.Drawn> Write()
        {
            var e = cur.Entry;
            float u = this.u;
            bool fish = e.Kind == JournalBook.Fish;
            float w = Wide, h = High;
            Vector2 D(float x, float y) => new Vector2(x, y) * u;
            int seed = 7000 + Math.Abs((e.Kind + e.Id).GetHashCode() % 5000);
            string head = e.Kind switch
            {
                JournalBook.Fish => cur.New ? Loc.T("a new fish!") : Loc.T("caught one!"),
                JournalBook.Dog => Loc.T("a new friend!"),
                JournalBook.Deed => Loc.T("a deed done!"),
                JournalFeature.Place => Loc.T("found down below!"),
                JournalBook.Goods => Loc.T("that will sell!"),
                JournalBook.Trader => Loc.T("somebody who buys things:"),
                JournalBook.Rune => Loc.T("a rune woke!"),
                _ => Loc.T("for my journal:"),
            };
            var headInk = cur.New || e.Kind != JournalBook.Fish ? Red : Soft;
            var box = fish ? new Rect2(D(40f, 44f), D(220f, 110f)) : new Rect2(D(92f, 42f), D(116f, 116f));
            string name = JournalScreen.NameOf(e);
            float big = 21f;
            while (big > 12f && Pencil.Measure(name, big) > w - 24f) big -= 0.5f;
            string line = e.Kind switch
            {
                JournalBook.Fish => cur.Record ? Loc.F("{0} cm  - my biggest yet!", (int)MathF.Round(cur.Size))
                    : !cur.New && e.Count > 1 ? Loc.F("{0} cm  (number {1})", (int)MathF.Round(cur.Size), e.Count)
                    : Loc.F("{0} cm", (int)MathF.Round(cur.Size)),
                JournalBook.Deed => Loc.T(Deeds.All.Get(e.Id)?.How ?? ""),
                JournalBook.Goods => Loc.F("Worth {0} coins", BagItems.All.Get(e.Id)?.Price ?? 0),
                JournalBook.Trader => Loc.T(Market.Traders.Get(e.Id)?.Trade ?? ""),
                JournalBook.Dog => Loc.T("we are friends now"),
                JournalBook.Rune => Loc.F("the rune of {0}", Loc.T(Runes.All.Get(e.Id)?.Meaning ?? "").ToLowerInvariant()),
                JournalFeature.Place => e.Id switch
                {
                    "sea:marigold" => Loc.T("the fish are her crew now"), "sea:grey_heron" => Loc.T("broken in two, but still proud"), "sea:underholm" => Loc.T("a whole town, and nobody home"),
                    "sea:lighthouse" => Loc.T("who keeps the light on?"), _ => Loc.T("so many colours, so far down!"),
                },
                JournalBook.Sea => e.Id switch
                {
                    "turtle" => Loc.T("we swam side by side"), "seahorse" => Loc.T("so small! it held on to the weed"), "octopus" => Loc.T("it waved, I waved back"),
                    "jellyfish" => Loc.T("look, but do not touch"), "ray" => Loc.T("it flew right past me"), _ => Loc.T("I heard it sing"),
                },
                _ => e.Id switch { "horse" => Loc.T("I rode one!"), "goat" => Loc.T("I got close to one"), "polar_bear" => Loc.T("face to face, in its cave!"), "dolphin" => Loc.T("it smiled at me!"), _ => Loc.T("I led one on a rope") },
            };
            float size = 13.5f;
            while (size > 9.5f && Pencil.Measure(line, size) > w - 24f) size -= 0.5f;
            var lineInk = fish && cur.Record ? Red : Soft;
            string key = GameInput.KeyName(JournalFeature.Action);
            return System.Threading.Tasks.Task.Run(() =>
            {
                var pen = new Pencil(null) { Scale = u };
                pen.Begin();
                pen.Text(head, D(18f, 34f), 15f * u, headInk, 1.7f, seed);
                Doodles.Entry(pen, e, box, seed + 1);
                pen.TextCentred(name, D(w * 0.5f, h - 52f), big * u, Lead, 2f, seed + 2);
                pen.TextCentred(line, D(w * 0.5f, h - 26f), size * u, lineInk, 1.45f, seed + 3);
                pen.Text(key, D(w - 30f, 26f), 11f * u, Soft, 1.3f, seed + 4);
                return pen.Take();
            });
        }
    }

    /// <summary>A drawing in pencil, made once, of which one sees as much as its lead goes (Shaders/pencil.gdshader).</summary>
    internal sealed partial class Inked : UI.MinimapPiece
    {
        static readonly StringName leadName = "lead";
        readonly ShaderMaterial mat = new() { Shader = GD.Load<Shader>("res://Shaders/pencil.gdshader") };
        float lead = -1f;
        /// <summary>It has been drawn as it is to be.</summary>
        public bool Painted;

        public Inked() { Material = mat; }

        public float Lead { set { if (value != lead) mat.SetShaderParameter(leadName, lead = value); } }
    }
}
