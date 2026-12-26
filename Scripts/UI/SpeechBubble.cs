// What somebody in the world says, over their head: a SpeechBubble is a point in the world with words to it (a villager's,
// a resident's, a trader's, another player's, a voice behind a gate), and the feature draws a card with a tail there for
// each that is speaking. The cards are the interface's, not the world's: letters drawn in the world are scaled with it,
// fogged and tinted, and were hard to read. They are sharp whatever the graphics level, dark on cream whatever is behind
// them, no smaller far away than one can read, whole on the screen, and never one over the other. The HUD, the chat and
// the pages lie over them.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    /// <summary>Where somebody's words hang (the tip of the card's tail). Whoever has one says when they are gone.</summary>
    public sealed partial class SpeechBubble : Node3D
    {
        /// <summary>All that are speaking now.</summary>
        internal static readonly List<SpeechBubble> Speaking = new();

        public string Text { get; private set; } = "";
        /// <summary>Who says it (over the words: in a crowd a card may hang well over its speaker).</summary>
        public string Who { get; private set; } = "";
        /// <summary>The card's colours, where it is not the ordinary cream.</summary>
        public Color Paper = UiTheme.Cream, Ink = UiTheme.Ink, Edge = UiTheme.Brown;

        public void Say(string who, string text)
        {
            Who = who ?? "";
            Text = text ?? "";
            if (!Speaking.Contains(this)) Speaking.Add(this);
        }

        public void Hush() => Speaking.Remove(this);
        public override void _ExitTree() => Hush();

        /// <summary>How long a text stays up: as long as reading it takes, at ease (s).</summary>
        public static float ReadTime(string text) => Mathf.Clamp(2.2f + (text ?? "").Length * 0.065f, 4f, 30f);
    }

    [GameFeature("speech", 333)]
    public sealed partial class SpeechFeature : Node, IGameFeature
    {
        /// <summary>From here (m from the camera) on the letters are smaller, and from Fade to Gone the card goes.</summary>
        const float Near = 11f, Fade = 26f, Gone = 32f;
        const int Most = 8;
        const float Side = 8f, Gap = 6f;

        GameWorld world;
        Control layer;
        readonly Dictionary<SpeechBubble, SpeechCard> cards = new();
        readonly List<(float Far, SpeechBubble B)> near = new();
        readonly List<Rect2> taken = new();
        readonly List<SpeechBubble> done = new();

        public void Init(GameWorld w)
        {
            world = w;
            ProcessPriority = 1000;   // (after the camera and whoever speaks have moved)
            if (DisplayServer.GetName() == "headless") { SetProcess(false); return; }
            w.AfterStart(() =>
            {
                if (UiRoot.Instance is not { } ui) return;
                layer = new Control { Name = "Speech", MouseFilter = Control.MouseFilterEnum.Ignore };
                ui.AddScreen(layer);
                ui.Root.MoveChild(layer, 0);
            });
        }

        public override void _Process(double delta)
        {
            if (layer == null || SpeechBubble.Speaking.Count == 0 && cards.Count == 0) return;
            var cam = GetViewport().GetCamera3D();
            near.Clear();
            if (cam != null && world.Mode is not (GameMode.Title or GameMode.Creator))
                foreach (var b in SpeechBubble.Speaking)
                {
                    if (!b.IsVisibleInTree()) continue;
                    var at = b.GlobalPosition;
                    float far = at.DistanceTo(cam.GlobalPosition);
                    if (far < Gone && !cam.IsPositionBehind(at)) near.Add((far, b));
                }
            near.Sort((x, y) => x.Far.CompareTo(y.Far));
            taken.Clear();
            var screen = layer.Size;
            int n = 0;
            foreach (var (far, b) in near)
            {
                if (n == Most) break;
                var tip = cam.UnprojectPosition(b.GlobalPosition);
                // (who is out of the picture is not heard in it; just over its top, right in front of one, is)
                if (tip.X < -20f || tip.X > screen.X + 20f || tip.Y > screen.Y + 20f) continue;
                n++;
                if (!cards.TryGetValue(b, out var card))
                {
                    card = new SpeechCard();
                    layer.AddChild(card);
                    cards[b] = card;
                }
                // (the interact key floats over the head of who is in focus: over that)
                if (world.Mode == GameMode.Play && world.Focus is { } f && f.MarkerPoint.DistanceTo(b.GlobalPosition) < 0.7f) tip.Y = Mathf.Min(tip.Y, cam.UnprojectPosition(f.MarkerPoint).Y - 44f);
                card.Show(b, far > (card.Small ? Near - 1f : Near + 1f));
                var size = card.Card;
                float x = Mathf.Clamp(tip.X - size.X * 0.5f, Side, Mathf.Max(Side, screen.X - size.X - Side));
                float y = Mathf.Max(Side, tip.Y - SpeechCard.Tail - size.Y);
                // (the nearest has its place, those behind go up over it, or down under it where there is no room)
                foreach (var up in new[] { true, false })
                {
                    float to = y;
                    for (int again = 0; again < taken.Count; again++)
                        foreach (var t in taken)
                            if (t.Grow(Gap - 1f).Intersects(new Rect2(x, to, size))) to = up ? t.Position.Y - Gap - size.Y : t.End.Y + Gap;
                    if (up && to < Side) continue;
                    y = to;
                    break;
                }
                taken.Add(new Rect2(x, y, size));
                card.Place(new Vector2(x, y), tip, 1f - Mathf.Clamp((far - Fade) / (Gone - Fade), 0f, 1f), (float)delta);
            }
            // (the nearest is drawn last)
            done.Clear();
            foreach (var (b, card) in cards) if (!card.Used) done.Add(b); else card.Used = false;
            foreach (var b in done) { cards[b].QueueFree(); cards.Remove(b); }
        }
    }

    /// <summary>One card: the words on paper, and a tail to who says them.</summary>
    public sealed partial class SpeechCard : Control
    {
        public const float Tail = 13f;
        const int Large = 19, Little = 16, Pad = 13;
        PanelContainer panel;
        Control tail;
        Label words, name;
        StyleBoxFlat paper;
        SpeechBubble of;
        string shown;
        float shift, there, tailAt;
        bool placed;
        public bool Small { get; private set; }
        public bool Used;
        /// <summary>The card's size without its tail.</summary>
        public Vector2 Card { get; private set; }

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            words = UiTheme.Label("", Large, UiTheme.Ink);
            words.MouseFilter = MouseFilterEnum.Ignore;
            words.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            paper = UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 2, 14, Pad, 4);
            name = UiTheme.Label("", 14, UiTheme.Brown);
            name.AddThemeFontOverride("font", UiTheme.Bold);
            name.MouseFilter = MouseFilterEnum.Ignore;
            var col = UiTheme.VBox(0);
            col.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(name);
            col.AddChild(words);
            panel = UiTheme.Panel(col, paper);
            panel.MouseFilter = MouseFilterEnum.Ignore;
            AddChild(panel);
            // (drawn over the card: it opens the lower edge where it begins)
            AddChild(tail = new Control { MouseFilter = MouseFilterEnum.Ignore });
            tail.Draw += DrawTail;
        }

        /// <summary>The words as they are now, laid out (only when they or their size change).</summary>
        public void Show(SpeechBubble b, bool small)
        {
            Used = true;
            if (of == b && shown == b.Text && name.Text == b.Who && Small == small) return;
            of = b; shown = b.Text; Small = small;
            int size = small ? Little : Large;
            paper.BgColor = b.Paper;
            paper.BorderColor = b.Edge;
            words.AddThemeColorOverride("font_color", b.Ink);
            words.AddThemeFontSizeOverride("font_size", size);
            words.Text = shown;
            name.Text = b.Who;
            name.Visible = b.Who.Length > 0;
            name.AddThemeColorOverride("font_color", b.Edge);
            // (a short line as wide as it is; a long one wider, so that it does not become a tower)
            float most = (shown.Length > 160 ? 25f : 18f) * size;
            float wide = words.GetThemeFont("font").GetStringSize(shown, HorizontalAlignment.Left, -1, size).X + 2f;
            // (over a few lines they are about as long, not a last one of a single word)
            int rows = Mathf.CeilToInt(wide / most);
            if (rows is > 1 and < 4) wide = wide / rows + 3.5f * size;
            wide = Mathf.Ceil(Mathf.Min(wide, most));
            words.CustomMinimumSize = words.Size = new Vector2(wide, 0);
            panel.Size = Vector2.Zero;
            Card = panel.Size = panel.GetCombinedMinimumSize();
            Size = Card;
            tail.QueueRedraw();
        }

        /// <summary>At its place, the tail to the tip; it comes up quickly, and slides when others make it move over.</summary>
        public void Place(Vector2 at, Vector2 tip, float clear, float dt)
        {
            float own = tip.Y - Tail - Card.Y;
            shift = placed ? Mathf.Lerp(at.Y - own, shift, Mathf.Exp(-dt * 14f)) : at.Y - own;
            placed = true;
            there = Mathf.MoveToward(there, 1f, dt / 0.14f);
            Modulate = new Color(1, 1, 1, clear * there);
            Position = new Vector2(Mathf.Round(at.X), Mathf.Round(own + shift + (1f - there) * 8f));
            float t = Mathf.Round(Mathf.Clamp(tip.X - at.X, 24f, Mathf.Max(24f, Card.X - 24f)));
            if (t == tailAt) return;
            tailAt = t;
            tail.QueueRedraw();
        }

        void DrawTail()
        {
            if (of == null) return;
            var a = new Vector2(tailAt - 10f, Card.Y - 2f);
            var b = new Vector2(tailAt + 10f, Card.Y - 2f);
            var c = new Vector2(tailAt, Card.Y + Tail - 2f);
            tail.DrawColoredPolygon(new[] { a, b, c }, paper.BgColor);
            tail.DrawPolyline(new[] { a + new Vector2(0, 1), c, b + new Vector2(0, 1) }, paper.BorderColor, 2f, true);
        }
    }
}
