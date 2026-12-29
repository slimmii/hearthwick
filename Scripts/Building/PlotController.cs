// Plot mode: the camera looks down over the land around the player (WASD moves it, right-drag turns, the wheel zooms) and
// a drag over the ground marks out a rectangle of building tiles. While it is drawn the tiles lie on the ground in green
// (or red, with the reason, where a plot cannot go), its front edge toward the nearest road is marked, and a ghost of the
// sign and the corner stakes shows where the lot will stand. R turns the front, Enter (or Claim) makes the plot. Clicking
// one of your plots offers to build on it or to remove it.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Building
{
    public sealed partial class PlotController : Node3D
    {
        readonly PlotsFeature plots;
        PlotPanel panel;
        MeshInstance3D area, ghost, cursor, mine;
        Label3D info;

        public bool Active { get; private set; }
        /// <summary>The plot being marked out (not in the world yet) and why it cannot go there (null: it can).</summary>
        public LotSite Candidate { get; private set; }
        public string Problem => reason?.English;
        /// <summary>Why the candidate cannot be a plot, as the player reads it (null: it can).</summary>
        public string ProblemShown => reason?.Shown;
        Plots.Reason? reason;
        /// <summary>One of the player's plots, clicked.</summary>
        public LotSite Selected { get; private set; }
        /// <summary>The plot just made (the panel offers to build on it).</summary>
        public LotNode Claimed { get; private set; }
        public bool Dragging => dragStart != null;
        /// <summary>One of the player's plots, under the pointer.</summary>
        public LotSite Over { get; private set; }
        /// <summary>Over the plot at hand: where its buttons float.</summary>
        public Vector3 QuickAt => info.Position + Vector3.Up * 1.4f;

        /// <summary>How far from the player's place one can look (the camera's reach), and choose a plot.</summary>
        const float Reach = 180f;
        public float Metres(LotSite s) { var c = W.Cam.OrbitCenter; return new Vector2(s.Center.X - c.X, s.Center.Z - c.Z).Length(); }
        public bool InSight(LotSite s) => s.Halls == Rock && (Rock || Metres(s) <= Reach);

        (int X, int Z)? dragStart;
        (int X0, int Z0, int X1, int Z1) rect;
        int turns;
        bool turnsSet;
        (int, int) hover = (int.MinValue, 0);
        float pad;
        const float T = WorldLayout.Tile;

        public PlotController(PlotsFeature owner) { plots = owner; }

        public override void _Ready()
        {
            panel = new PlotPanel(this, plots) { Name = "PlotPanel", Visible = false };
            UiRoot.Instance?.AddScreen(panel);
            area = new MeshInstance3D { Name = "PlotArea", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            ghost = new MeshInstance3D { Name = "PlotGhost", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            cursor = new MeshInstance3D { Name = "PlotCursor", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            mine = new MeshInstance3D { Name = "PlotsMine", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            info = new Label3D
            {
                Name = "PlotInfo", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FixedSize = true, PixelSize = 0.0009f, FontSize = 36,
                OutlineSize = 12, NoDepthTest = true, RenderPriority = 20, OutlineRenderPriority = 19, Visible = false,
                OutlineModulate = new Color(0.16f, 0.1f, 0.05f, 0.9f), HorizontalAlignment = HorizontalAlignment.Center,
            };
            AddChild(mine); AddChild(area); AddChild(ghost); AddChild(cursor); AddChild(info);
        }

        public override void _EnterTree()
        {
            if (panel != null && panel.GetParent() == null) UiRoot.Instance?.AddScreen(panel);
        }

        GameWorld W => GameWorld.Current;

        // ---- entering / leaving

        public void Enter()
        {
            var w = W;
            if (Active || w == null) return;
            Active = true;
            ResetSelection();
            w.SetMode(GameMode.Plot);
            if (EnterRock()) { panel.Open(); return; }
            var cam = w.Cam;
            var p = w.Player.GlobalPosition;
            cam.OrbitCenter = new Vector3(p.X, w.HF.Height(p.X, p.Z), p.Z);
            cam.OrbitPan = Vector2.Zero;
            cam.OrbitPanLimit = new Vector2(Reach, Reach);
            cam.Pitch = 0.95f;
            cam.Distance = 46f;
            cam.MinDistance = 12f; cam.MaxDistance = 120f;
            cam.Snap();
            ShowMine();
            panel.Open();
        }

        public void Exit()
        {
            if (!Active) return;
            var w = W;
            Active = false;
            ExitRock();
            ResetSelection();
            HidePreview();
            mine.Visible = false;
            panel.Close();
            w.Cam.MinDistance = 2.2f; w.Cam.MaxDistance = 16f;
            w.Cam.OrbitPanLimit = new Vector2(1e6f, 1e6f);
            if (w.Mode == GameMode.Plot) w.SetMode(GameMode.Play);
        }

        /// <summary>Forgets the rectangle being drawn, the clicked plot and the one just made.</summary>
        public void ResetSelection()
        {
            dragStart = null;
            Claimed = null;
            Candidate = null;
            reason = null;
            Selected = null;
            turnsSet = false;
            HidePreview();
            panel?.Refresh();
        }

        // ---- the candidate

        /// <summary>Turns the candidate's front a quarter turn.</summary>
        public void Turn()
        {
            if (Candidate == null || Rock) return;
            turns = (turns + 1) & 3;
            turnsSet = true;
            Recheck();
        }

        /// <summary>Makes the candidate a plot.</summary>
        public void Claim(string name)
        {
            if (Candidate == null || Problem != null) return;
            var lot = plots.Create(Candidate, name, out var why);
            if (lot == null) { reason = why; if (Rock) RockPreview(); else RebuildPreview(); panel.Refresh(); return; }
            ResetSelection();
            Claimed = lot;
            ShowMine();
            ShowSelected(lot.Site);
            panel.NewName();
            panel.Refresh();
            SaveSystem.Save(W, later: true);
        }

        /// <summary>Leaves plot mode and opens build mode on a plot, the player standing at its sign.</summary>
        public void BuildOn(LotNode lot)
        {
            var w = W;
            Exit();
            var f = WorldLayout.FrontDir(lot.Site.Turns);
            var at = lot.InteractPoint + new Vector3(f.X, 0, f.Z) * 1.6f;
            w.Player.Teleport((lot.Rock ? at : w.Terrain.OnGround(at.X, at.Z)) + Vector3.Up * 0.1f, Mathf.Atan2(f.X, f.Z) + Mathf.Pi);
            if (lot.Sea) w.Player.DiveNow();   // (a mermaid stays under)
            w.Feature<LotsFeature>()?.EnterBuild(lot);
        }

        public void RemoveSelected()
        {
            var s = Selected;
            if (s == null) return;
            var lot = W.Feature<LotsFeature>()?.Find(s.Id);
            if (lot != null && !lot.Bare) return;
            plots.Remove(s);
            ResetSelection();
            ShowMine();
            W.Toast(Loc.F(s.Halls ? "{0} is filled in again" : "{0} is open land again", s.Name));
            SaveSystem.Save(W, later: true);
        }

        /// <summary>Chooses one of the player's plots, as a click on it does, and looks at it.</summary>
        public void Show(LotSite s)
        {
            ResetSelection();
            Selected = s;
            ShowSelected(s);
            if (Rock) { panel.Refresh(); return; }
            var c = W.Cam.OrbitCenter;
            W.Cam.OrbitPan = new Vector2(s.Center.X - c.X, s.Center.Z - c.Z);
            panel.Refresh();
        }

        void SetRect((int X, int Z) a, (int X, int Z) b)
        {
            var r = (Math.Min(a.X, b.X), Math.Min(a.Z, b.Z), Math.Max(a.X, b.X), Math.Max(a.Z, b.Z));
            if (Candidate != null && r == rect) return;
            rect = r;
            if (!turnsSet)
            {
                var cp = W.Cam.Camera.GlobalPosition;
                turns = Plots.FacingRoad(rect.X0 * T, rect.Z0 * T, (rect.X1 + 1) * T, (rect.Z1 + 1) * T, new P2(cp.X, cp.Z));
            }
            Recheck();
        }

        void Recheck()
        {
            Candidate = Plots.Make(rect.X0, rect.Z0, rect.X1, rect.Z1, turns);
            Candidate.Name = "";
            reason = Plots.Why(Candidate, W.HF, out pad);
            if (reason == null && Plots.AtSea(Candidate) && !W.Player.Mermaid) reason = new Plots.Reason(Loc.N("Only a mermaid can build on the seabed"));
            RebuildPreview();
            panel.Refresh();
        }

        // ---- the pointer

        /// <summary>Where the pointer's ray meets the ground (marching along it, then halving the last step), or null.</summary>
        Vector3? PointerGround()
        {
            var hf = W.HF;
            var (o, d) = W.Cam.Ray(GameInput.Pointer);
            if (d.Y > -0.01f) return null;
            float prev = 0f;
            for (float t = 1f; t < 900f; t += 1.5f)
            {
                var p = o + d * t;
                if (p.Y > hf.Height(p.X, p.Z)) { prev = t; continue; }
                float a = prev, b = t;
                for (int i = 0; i < 16; i++)
                {
                    float m = (a + b) * 0.5f;
                    var q = o + d * m;
                    if (q.Y > hf.Height(q.X, q.Z)) a = m; else b = m;
                }
                return o + d * b;
            }
            return null;
        }

        LotSite OwnPlotAt(Vector3 g)
        {
            var p = new P2(g.X, g.Z);
            foreach (var s in plots.Sites) if (!s.Halls && WorldLayout.InLot(p, s, 0f)) return s;
            return null;
        }

        public override void _Process(double delta)
        {
            if (!Active) return;
            var w = W;
            if (w.Mode != GameMode.Plot) { Exit(); return; }
            if (GetTree().Paused) return;
            if (Rock) { RockProcess(); return; }
            // the camera's pivot rides on the ground as it moves
            var cam = w.Cam;
            var oc = cam.OrbitCenter;
            var at = oc + new Vector3(cam.OrbitPan.X, 0, cam.OrbitPan.Y);
            cam.OrbitCenter = new Vector3(oc.X, Mathf.Lerp(oc.Y, w.HF.Height(at.X, at.Z), 1f - Mathf.Exp(-(float)delta * 4f)), oc.Z);

            var g = panel.PointerOverUi() ? null : PointerGround();
            if (g is Vector3 gp)
            {
                var tile = Plots.TileAt(gp.X, gp.Z);
                if (dragStart is (int, int) ds) SetRect(ds, tile);
                if (tile != hover) { hover = tile; Over = OwnPlotAt(gp); ShowCursor(gp); }
            }
            else { cursor.Visible = false; Over = null; hover = (int.MinValue, 0); }
            if (Candidate != null || Selected != null) cursor.Visible = false;
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Active || W.Mode != GameMode.Plot) return;
            bool typing = GetViewport().GuiGetFocusOwner() is LineEdit;
            if (e.IsActionPressed(Names.Of(GameInput.Cancel)) && !e.IsEcho())
            {
                if (typing) GetViewport().GuiReleaseFocus();
                else if (Dragging || Candidate != null || Selected != null || Claimed != null) ResetSelection();
                else Exit();
                GetViewport().SetInputAsHandled();
                return;
            }
            if (typing) return;
            if (e.IsActionPressed(Names.Of(GameInput.Rotate)) && !e.IsEcho()) { Turn(); GetViewport().SetInputAsHandled(); return; }
            if (e.IsActionPressed(Names.Of(GameInput.Accept)) && !e.IsEcho())
            {
                if (Claimed != null) BuildOn(Claimed);
                else if (Selected != null) { if (W.Feature<LotsFeature>()?.Find(Selected.Id) is LotNode on) BuildOn(on); }
                else Claim(panel.PlotName);
                if (IsInsideTree()) GetViewport().SetInputAsHandled();
                return;
            }
            if (e.IsActionPressed(Names.Of(GameInput.Delete)) && !e.IsEcho()) { RemoveSelected(); GetViewport().SetInputAsHandled(); return; }
            if (e.IsActionPressed(Names.Of(GameInput.ToggleHud)) && !e.IsEcho()) { panel.ToggleKeys(); GetViewport().SetInputAsHandled(); return; }
            if (e.IsActionPressed(Names.Of(GameInput.Plot)) && !e.IsEcho() && !Dragging) { Exit(); GetViewport().SetInputAsHandled(); return; }
            if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
            {
                if (Rock) { RockMouse(mb); GetViewport().SetInputAsHandled(); return; }
                if (panel.PointerOverUi()) return;
                var g = PointerGround();
                if (mb.Pressed)
                {
                    if (g == null) return;
                    var tile = Plots.TileAt(g.Value.X, g.Value.Z);
                    ResetSelection();
                    dragStart = tile;
                    SetRect(tile, tile);
                }
                else if (dragStart != null)
                {
                    dragStart = null;
                    // a click (no drag) on one of your plots picks it
                    if (rect.X0 == rect.X1 && rect.Z0 == rect.Z1)
                    {
                        Candidate = null;
                        reason = null;
                        HidePreview();
                        Selected = g is Vector3 gp ? OwnPlotAt(gp) : null;
                        if (Selected != null) ShowSelected(Selected);
                    }
                    panel.Refresh();
                }
                GetViewport().SetInputAsHandled();
            }
        }

        // ---- previews

        void HidePreview()
        {
            if (area == null) return;
            area.Visible = ghost.Visible = info.Visible = cursor.Visible = false;
            hover = (int.MinValue, 0);   // the cursor comes back on the next frame
        }

        static readonly Color Good = Palette.Hex("#d4fbb0"), GoodEdge = Palette.Hex("#f7fff0"), Bad = Palette.Hex("#e8483a"), BadEdge = Palette.Hex("#a3241c"),
            FrontC = Palette.Hex("#ffd84a"), Mine = Palette.Hex("#7cc4ff");

        static readonly Dictionary<string, StandardMaterial3D> mats = new();

        /// <summary>Unshaded vertex colours, read as the sRGB they are authored in (so the reds read red on the grass).</summary>
        static StandardMaterial3D Overlay(float alpha, bool noDepth = false)
        {
            string key = $"{alpha}:{noDepth}";
            if (mats.TryGetValue(key, out var m)) return m;
            return mats[key] = new StandardMaterial3D
            {
                AlbedoColor = new Color(1, 1, 1, alpha), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true,
                NoDepthTest = noDepth, CullMode = BaseMaterial3D.CullModeEnum.Disabled, RenderPriority = noDepth ? 10 : 0,
            };
        }

        float Ground(float x, float z) => W.HF.Height(x, z);

        /// <summary>A strip lying on the ground from a to b (world xz), width wide.</summary>
        void Strip(MeshBuilder b, Vector2 a, Vector2 c, float width, float lift, Color col)
        {
            var dir = (c - a);
            float len = dir.Length();
            if (len < 1e-3f) return;
            dir /= len;
            var side = new Vector2(-dir.Y, dir.X) * (width * 0.5f);
            int n = Math.Max(1, (int)Mathf.Ceil(len / 1.5f));
            for (int i = 0; i < n; i++)
            {
                var p0 = a + dir * (len * i / n);
                var p1 = a + dir * (len * (i + 1) / n);
                Vector3 V(Vector2 p) => new(p.X, Ground(p.X, p.Y) + lift, p.Y);
                b.Quad(V(p0 - side), V(p1 - side), V(p1 + side), V(p0 + side), col, Vector3.Up);
            }
        }

        void RebuildPreview()
        {
            if (Candidate == null) { HidePreview(); return; }
            bool ok = Problem == null;
            var col = ok ? Good : Bad;
            var b = new MeshBuilder(Overlay(ok ? 0.5f : 0.55f));
            float x0 = rect.X0 * T, z0 = rect.Z0 * T, x1 = (rect.X1 + 1) * T, z1 = (rect.Z1 + 1) * T;
            const float lift = 0.12f, gap = 0.05f;
            for (int j = rect.Z0; j <= rect.Z1; j++)
                for (int i = rect.X0; i <= rect.X1; i++)
                {
                    float ax = i * T + gap, az = j * T + gap, bx = (i + 1) * T - gap, bz = (j + 1) * T - gap;
                    b.Quad(new Vector3(ax, Ground(ax, az) + lift, az), new Vector3(bx, Ground(bx, az) + lift, az),
                        new Vector3(bx, Ground(bx, bz) + lift, bz), new Vector3(ax, Ground(ax, bz) + lift, bz), col, Vector3.Up);
                }
            // the outline (seen through anything), the front edge brighter and wider, an arrow out of it toward the road
            var line = b.Use(Overlay(0.92f, noDepth: true));
            var edge = ok ? GoodEdge : BadEdge;
            var c00 = new Vector2(x0, z0); var c10 = new Vector2(x1, z0); var c11 = new Vector2(x1, z1); var c01 = new Vector2(x0, z1);
            var sides = new[] { (c00, c10), (c01, c00), (c11, c01), (c10, c11) };   // the edge facing turns 0 (north), 1 (west), 2 (south), 3 (east)
            for (int k = 0; k < 4; k++) Strip(line, sides[k].Item1, sides[k].Item2, k == turns ? 0.34f : 0.16f, lift + 0.02f, k == turns ? FrontC : edge);
            var f = WorldLayout.FrontDir(turns);
            var fv = new Vector2(f.X, f.Z);
            var mid = (sides[turns].Item1 + sides[turns].Item2) * 0.5f;
            var r = new Vector2(-fv.Y, fv.X);
            Vector3 G(Vector2 p) => new(p.X, Ground(p.X, p.Y) + lift + 0.03f, p.Y);
            line.Quad(G(mid + fv * 0.4f - r * 0.32f), G(mid + fv * 0.4f + r * 0.32f), G(mid + fv * 1.6f + r * 0.32f), G(mid + fv * 1.6f - r * 0.32f), FrontC, Vector3.Up);
            line.Triangle(G(mid + fv * 1.5f - r * 0.85f), G(mid + fv * 1.5f + r * 0.85f), G(mid + fv * 2.6f), FrontC, Vector3.Up);
            area.Mesh = b.ToMesh();
            area.Visible = true;
            BuildGhost(ok);
            // the size, or why not, floating over it
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
            info.Position = new Vector3(cx, Ground(cx, cz) + 3.5f, cz);
            info.Text = ok ? $"{Candidate.Width} × {Candidate.Depth}" : ProblemShown;
            info.Modulate = ok ? new Color(0.92f, 1f, 0.86f) : new Color(1f, 0.82f, 0.76f);
            info.Visible = true;
        }

        /// <summary>The corner stakes and the sign as they will stand (at the pad's height when the plot can go there).</summary>
        void BuildGhost(bool ok)
        {
            var s = Candidate;
            var (cx, cz) = (s.Center.X, s.Center.Z);
            float y = ok ? pad : Ground(cx, cz);
            float yaw = s.Turns * Mathf.Pi * 0.5f;
            var basis = new Basis(Vector3.Up, yaw);
            float w = s.Width * T, d = s.Depth * T;
            var origin = new Vector3(cx, y, cz) + basis * new Vector3(-w * 0.5f, 0, -d * 0.5f);
            var b = new MeshBuilder();
            foreach (var (x, z) in new[] { (0f, 0f), (w, 0f), (0f, d), (w, d) })
                b.Cylinder(new Vector3(x, -0.2f, z), new Vector3(x, 0.7f, z), 0.08f, 0.07f, Palette.WoodLight, 8);
            var sign = new Vector3(w * 0.5f - 2.6f, 0, -0.75f);
            b.Cylinder(sign + new Vector3(0, -0.3f, 0.075f), sign + new Vector3(0, 1.78f, 0.075f), 0.065f, 0.058f, Palette.WoodDark, 8);
            b.RoundBox(sign + new Vector3(0, 1.42f, 0f), new Vector3(1.3f, 0.56f, 0.06f), 0.05f, Palette.WoodLight);
            ghost.Mesh = b.ToMesh();
            ghost.MaterialOverride = Mat.Ghost(ok ? new Color(0.85f, 1f, 0.8f, 0.7f) : new Color(1f, 0.6f, 0.55f, 0.55f));
            ghost.GlobalTransform = new Transform3D(basis, origin);
            ghost.Visible = true;
        }

        void Outline(MeshBuilder line, LotSite s, float width)
        {
            var (x0, z0, x1, z1) = Plots.Bounds(s);
            var c00 = new Vector2(x0, z0); var c10 = new Vector2(x1, z0); var c11 = new Vector2(x1, z1); var c01 = new Vector2(x0, z1);
            foreach (var (a, c) in new[] { (c00, c10), (c10, c11), (c11, c01), (c01, c00) }) Strip(line, a, c, width, 0.15f, Mine);
        }

        /// <summary>The player's plots, outlined thinly while the mode is open: those there are to click.</summary>
        void ShowMine()
        {
            if (Rock) { ShowMineRock(); return; }
            var near = plots.Sites.FindAll(s => !s.Halls && InSight(s));
            mine.Visible = near.Count > 0;
            if (near.Count == 0) return;
            var line = new MeshBuilder(Overlay(0.5f, noDepth: true));
            foreach (var s in near) Outline(line, s, 0.16f);
            mine.Mesh = line.ToMesh();
        }

        /// <summary>One of the player's plots, picked: outlined in blue with its name over it.</summary>
        void ShowSelected(LotSite s)
        {
            if (Rock) { ShowSelectedRock(s); return; }
            var (x0, z0, x1, z1) = Plots.Bounds(s);
            var line = new MeshBuilder(Overlay(0.92f, noDepth: true));
            Outline(line, s, 0.3f);
            area.Mesh = line.ToMesh();
            area.Visible = true;
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
            info.Position = new Vector3(cx, W.HF.LotHeight.GetValueOrDefault(s.Id, Ground(cx, cz)) + 4.5f, cz);
            info.Text = s.Name;
            info.Modulate = new Color(0.9f, 0.96f, 1f);
            info.Visible = true;
        }

        /// <summary>The tile under the pointer (before a drag): where a plot would start.</summary>
        void ShowCursor(Vector3 g)
        {
            if (Candidate != null || Selected != null) { cursor.Visible = false; return; }
            var (tx, tz) = hover;
            var b = new MeshBuilder(Overlay(0.5f));
            float ax = tx * T, az = tz * T, bx = ax + T, bz = az + T;
            b.Quad(new Vector3(ax, Ground(ax, az) + 0.12f, az), new Vector3(bx, Ground(bx, az) + 0.12f, az),
                new Vector3(bx, Ground(bx, bz) + 0.12f, bz), new Vector3(ax, Ground(ax, bz) + 0.12f, bz), new Color(1f, 1f, 0.92f), Vector3.Up);
            cursor.Mesh = b.ToMesh();
            cursor.Visible = true;
        }
    }
}
