using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CatPet
{
    /// <summary>
    /// The control panel that replaces a context menu. Immediate-mode: each render lays out the widgets and records
    /// where they are, and every hover, switch and tab eases towards its target. It never takes keyboard focus.
    /// </summary>
    class CatPanel : LayeredWindow
    {
        class Hot { public string Id; public RectangleF R; public Action Do; }
        const float W0 = 316, H0 = 436, Edge = 20, Pad = 14, HeadRoom = 26;
        readonly List<Hot> hots = new List<Hot>(); readonly Dictionary<string, float> ease = new Dictionary<string, float>();
        readonly Rig face = new Rig(); Fonts f; Spring pop, tabX; float s = 1; bool open, dirty, animating; int tab; string hover, down; Point at; PointF origin;
        public Cat Cat; public Reminders Rem; public Func<bool> Hidden, Paused; public Action ToggleHidden, TogglePause, Quit, Talk; public Widget Desk;

        public bool Open { get { return open || pop.X > .04f; } }
        public bool NeedsFrames { get { return Open && (animating || dirty || face.Activity > 0 || Math.Abs(pop.X - (open ? 1 : 0)) > .002f || Math.Abs(tabX.X - tab) > .002f); } }

        static readonly string[] Acts = { "ball", "Bola", "food", "Makan", "fish", "Ikan", "box", "Kotak", "house", "Rumah", "window", "Jendela", "walk", "Jalan", "roll", "Guling", "stretch", "Stretching", "groom", "Mandi", "scratch", "Garuk", "nap", "Tidur" };
        static readonly string[] Tabs = { "Main", "Pengingat", "Atur" }, Short = { "Minum air", "Istirahat mata", "Stretching", "Kelamaan 1 app", "Waktunya tidur" };
        static readonly int[] Steps = { 0, 15, 20, 30, 40, 45, 60, 75, 90, 120 };

        public void OpenAt(Point p, int startTab)
        {
            var area = Screen.FromPoint(p).WorkingArea; s = Native.ScaleAt(p) * .96f; s = Math.Min(s, (area.Height - 16) / (H0 + HeadRoom + 16));
            if (f == null || f.Scale != s) { if (f != null) f.Dispose(); f = new Fonts(s); }
            SetCanvas((int)((W0 + Edge * 2) * s) + 1, (int)((H0 + HeadRoom + Edge * 2) * s) + 1);
            float x = p.X - W * .5f, y = p.Y - H + (Edge - 8) * s; if (y < area.Top - Edge * s) { y = p.Y - H * .5f; x = p.X + W + 60 * s < area.Right ? p.X + 50 * s : p.X - W - 50 * s; }
            at = new Point((int)M.Clamp(x, area.Left - (Edge - 8) * s, area.Right - W + (Edge - 8) * s), (int)M.Clamp(y, area.Top - Edge * s, area.Bottom - H + (Edge - 8) * s));
            origin = new PointF(M.Clamp((p.X - at.X) / s, Edge, W0 + Edge), M.Clamp((p.Y - at.Y) / s, Edge, H0 + HeadRoom + Edge));
            tab = startTab; tabX = new Spring(tab); open = true; pop = new Spring(.55f); pop.V = 4; hover = null; ease.Clear(); dirty = true; Native.GetAsyncKeyState(1); Native.GetAsyncKeyState(2);
        }
        public void Shut() { open = false; }

        public void Tick(float dt)
        {
            if (!Open) { if (IsShown) Conceal(); return; }
            var m = MousePosition;
            if (open && ((Native.GetAsyncKeyState(1) | Native.GetAsyncKeyState(2)) != 0) && !new RectangleF(at.X + Edge * s, at.Y + Edge * s, (W0) * s, (H0 + HeadRoom) * s).Contains(m)) Shut();   // click elsewhere closes it
            bool redraw = NeedsFrames;
            int n = (int)Math.Ceiling(dt / .0085f); for (int i = 0; i < n; i++) { pop.Step(open ? 1 : 0, open ? 19 : 30, open ? .72f : 1, dt / n); tabX.Step(tab, 20, .82f, dt / n); }
            float fx = at.X + (Edge + W0 - 62) * s, fy = at.Y + (Edge + 62) * s, dx = m.X - fx, dy = m.Y - fy, d = Math.Max(1, M.Hyp(dx, dy)), k = Math.Min(1, d / (110 * s)); face.LookX = dx / d * k; face.LookY = dy / d * k; face.Step(dt);
            if (!redraw) return;
            Render(dt); dirty = false; Present(at.X, at.Y, M.Clamp((pop.X - .3f) * 2, 0, 1));
        }

        // ------------------------------------------------------------ building blocks

        float dtNow; float dragX;       // dragX: horizontal offset of the page being drawn
        float To(string id, bool on) { float v, t = on ? 1 : 0; if (!ease.TryGetValue(id, out v)) { ease[id] = t; return t; } v += (t - v) * (1 - (float)Math.Exp(-17 * dtNow)); if (Math.Abs(v - t) < .015f) v = t; else animating = true; ease[id] = v; return v; }
        float Zone(string id, RectangleF r, Action a) { if (Math.Abs(dragX) < 40) hots.Add(new Hot { Id = id, R = r, Do = a }); float v; if (!ease.TryGetValue(id, out v)) ease[id] = 0; return To(id, hover == id); }
        void T(string t, Font fo, Color c, float x, float y, float w, float h, StringAlignment a) { Ui.Str(G, t, fo, c, new RectangleF(x, y, w, h), s, a, false); }
        static RectangleF Grow(RectangleF r, float e) { return RectangleF.Inflate(r, e, e); }

        void Render(float dt)
        {
            dtNow = dt; animating = false; hots.Clear(); dragX = 0; var g = G; g.ResetTransform(); g.ResetClip(); g.Clear(Color.Transparent);
            g.ScaleTransform(s, s); g.TranslateTransform(origin.X, origin.Y); g.ScaleTransform(pop.X, pop.X); g.TranslateTransform(-origin.X, -origin.Y); g.TranslateTransform(Edge, Edge + HeadRoom);
            var card = new RectangleF(0, 0, W0, H0); Ui.Shadow(g, card, 26); using (var p = Ui.Round(card, 26)) using (var hair = new Pen(Ui.Hair, 2 / s)) g.DrawPath(hair, p); Ui.Fill(g, card, 26, Ink.Cream);
            Header(); TabBar();
            var st = g.Save(); g.SetClip(new RectangleF(4, 156, W0 - 8, H0 - 158), CombineMode.Intersect);
            for (int i = 0; i < 3; i++)
            {
                dragX = (i - tabX.X) * W0; if (Math.Abs(dragX) >= W0 - 1) continue;
                var pg = g.Save(); g.TranslateTransform(dragX, 0); if (i == 0) PagePlay(); else if (i == 1) PageRemind(); else PageSettings(); g.Restore(pg);
            }
            g.Restore(st);
            float up = M.Clamp(tabX.X - 1, 0, 1); if (up < .98f)
            {
                dragX = 0; var r = new RectangleF(Pad, 386 + up * 60, W0 - Pad * 2, 36); st = g.Save(); g.SetClip(card, CombineMode.Intersect); float hv = Zone("talk", r, () => { Shut(); Talk(); });
                Ui.Fill(g, Grow(r, hv), 18, Bubble.Mix(Ink.Black, Color.FromArgb(58, 60, 48), hv)); Ui.Icon(g, "chat", r.X + 22, r.Y + 18, 18, Ink.Lime); T("Suruh " + Settings.Name + "…", f.Button, Ink.Lime, r.X + 42, r.Y - .5f, 160, 36, StringAlignment.Near); T("Ctrl+Alt+M", f.Small, Color.FromArgb(150, 160, 110), r.Right - 114, r.Y - .5f, 100, 36, StringAlignment.Far); g.Restore(st);
            }
        }

        void Header()
        {
            var g = G; var r = new RectangleF(Pad, Pad, W0 - Pad * 2, 88); Ui.Fill(g, r, 18, Ink.Lime);
            // the portrait leans over the card and is cut off by its lower edge
            var st = g.Save(); g.SetClip(new RectangleF(W0 - 170, -HeadRoom, 170, HeadRoom + r.Bottom), CombineMode.Intersect); face.Portrait(g, W0 - 80, r.Bottom - 35, 1.19f); g.Restore(st);
            T(Settings.Name, f.Big, Ink.Black, r.X + 14, r.Y + 9, 150, 28, StringAlignment.Near);
            int min = (int)Rem.SessionMinutes; T(min < 1 ? "Baru mulai, santai" : min < 60 ? min + " menit di laptop" : min / 60 + " jam " + min % 60 + " mnt di laptop", f.Small, Color.FromArgb(74, 84, 28), r.X + 14, r.Y + 36, 160, 16, StringAlignment.Near);
            int glasses = Settings.Glasses; var row = new RectangleF(r.X + 8, r.Y + 56, 148, 26); float hv = Zone("glass", row, () => { Settings.AddGlass(); });
            Ui.Fill(g, row, 13, Color.FromArgb((int)(60 + 90 * hv), 255, 255, 240)); Bubble.DropRow(g, row.X + 14, row.Y + 14, glasses, 14, Color.FromArgb(60, 70, 90, 20));
            Ui.Icon(g, "plus", row.Right - 14, row.Y + 13, 14 + 2 * hv, Ink.Black);
        }

        void TabBar()
        {
            var g = G; float y = 114, w = (W0 - Pad * 2) / 3; Ui.Fill(g, new RectangleF(Pad, y, W0 - Pad * 2, 32), 16, Ui.Tint);
            Ui.Fill(g, new RectangleF(Pad + 3 + tabX.X * w, y + 3, w - 6, 26), 13, Ink.Black);
            for (int i = 0; i < 3; i++) { int n = i; var r = new RectangleF(Pad + i * w, y, w, 32); float hv = Zone("tab" + i, r, () => tab = n), on = M.Clamp(1 - Math.Abs(tabX.X - i), 0, 1); T(Tabs[i], f.Button, Bubble.Mix(Bubble.Mix(Ui.Soft, Ui.Text, hv), Ink.Lime, on), r.X, r.Y - .5f, r.Width, r.Height, StringAlignment.Center); }
        }

        void PagePlay()
        {
            const float gap = 6, y0 = 158; float w = (W0 - Pad * 2 - gap * 3) / 4, h = 66;
            for (int i = 0; i < 12; i++)
            {
                string k = Acts[i * 2]; var r = new RectangleF(Pad + i % 4 * (w + gap), y0 + i / 4 * (h + gap), w, h); float hv = Zone("a" + k, r, () => { Shut(); if (Hidden()) ToggleHidden(); Cat.Request(k); });
                Ui.Fill(G, Grow(r, hv * 1.2f), 15, Bubble.Mix(Ui.Tint, Ink.Lime, hv)); Ui.Icon(G, k, r.X + w / 2, r.Y + 26 - hv * 2, 23 + hv * 2, Ink.Black); T(Acts[i * 2 + 1], f.Small, Bubble.Mix(Ui.Soft, Ui.Text, hv), r.X, r.Y + 43, w, 16, StringAlignment.Center);
            }
        }

        void PageRemind()
        {
            for (int i = 0; i < 5; i++)
            {
                var kind = (Kind)i; string key = Reminders.Keys[i]; int min = Reminders.Minutes(kind); float y = 158 + i * 43.5f; float on = To("on" + key, min > 0);
                var ic = new RectangleF(Pad, y + 2, 36, 36); float hv = Zone("try" + key, ic, () => { Shut(); if (Hidden()) ToggleHidden(); Cat.Remind(Rem.Make(kind)); });
                Ui.Fill(G, Grow(ic, hv), 12, Bubble.Mix(Bubble.Mix(Ui.Tint, Ink.Lime, on), Ink.Black, hv)); Ui.Icon(G, hv > .5f ? "play" : key, ic.X + 18, ic.Y + 18, hv > .5f ? 15 : 21, Bubble.Mix(Color.FromArgb((int)M.Lerp(110, 255, on), Ink.Black), Ink.Lime, hv));
                T(Short[i], f.Button, Bubble.Mix(Ui.Soft, Ui.Text, on), Pad + 46, y + 2, 130, 36, StringAlignment.Near);
                float bx = W0 - Pad - 112; Ui.Fill(G, new RectangleF(bx, y + 5, 112, 30), 15, Ui.Tint);
                Step("m" + key, "minus", bx + 15, y + 20, () => Shift(key, min, -1), min > 0); Step("p" + key, "plus", bx + 97, y + 20, () => Shift(key, min, 1), min < 120);
                T(min == 0 ? "Mati" : min + " mnt", f.Small, min == 0 ? Ui.Soft : Ui.Text, bx + 28, y + 5, 56, 30, StringAlignment.Center);
            }
        }
        void Step(string id, string icon, float x, float y, Action a, bool can)
        {
            float hv = can ? Zone(id, new RectangleF(x - 15, y - 15, 30, 30), a) : To(id, false); if (hv > .02f) Ui.Fill(G, new RectangleF(x - 12, y - 12, 24, 24), 12, Color.FromArgb((int)(255 * hv), Ink.Lime)); Ui.Icon(G, icon, x, y, 15, can ? Ink.Black : Color.FromArgb(70, Ink.Black));
        }
        static void Shift(string key, int now, int d) { int i = 0; while (i < Steps.Length - 1 && Steps[i] < now) i++; if (d > 0 && Steps[i] > now) i--; Settings.Set(key, Steps[(int)M.Clamp(i + d, 0, Steps.Length - 1)].ToString()); }

        void PageSettings()
        {
            string[] sn = { "Mini", "Kecil", "Sedang", "Besar" }; float w = (W0 - Pad * 2) / 4, y = 158; Ui.Fill(G, new RectangleF(Pad, y, W0 - Pad * 2, 36), 18, Ui.Tint);
            for (int i = 0; i < 4; i++)
            {
                float v = Settings.Sizes[i]; var r = new RectangleF(Pad + i * w, y, w, 36); float hv = Zone("s" + i, r, () => { Settings.Size = v; Cat.Measure(); }), on = To("sz" + i, Math.Abs(Settings.Size - v) < .01f);
                if (on > .02f) Ui.Fill(G, Grow(new RectangleF(r.X + 3, r.Y + 3, w - 6, 30), -(1 - on) * 6), 15, Color.FromArgb((int)(255 * on), Ink.Black)); T(sn[i], f.Button, Bubble.Mix(Bubble.Mix(Ui.Soft, Ui.Text, hv), Ink.Lime, on), r.X, r.Y - .5f, w, 36, StringAlignment.Center);
            }
            Switch(0, "Mode tenang", "Tidak lari-lari atau lompat", Cat.Quiet, () => { Cat.Quiet = !Cat.Quiet; Settings.Set("quiet", Cat.Quiet ? "1" : "0"); });
            Switch(1, "Jeda pengingat 1 jam", "Buat rapat atau fokus", Paused(), TogglePause);
            Switch(2, "Nyala bareng Windows", "Otomatis muncul saat login", Settings.AutoStart, () => Settings.AutoStart = !Settings.AutoStart);
            Switch(3, "Widget jadwal", "Kalender kecil di desktop", Desk.On, () => Desk.On = !Desk.On);
            float bw = (W0 - Pad * 2 - 8) / 2, by = 386; Flat("hide", new RectangleF(Pad, by, bw, 34), Hidden() ? "Tampilkan" : "Sembunyikan", Ui.Tint, Ink.Lime, () => { Shut(); ToggleHidden(); }); Flat("quit", new RectangleF(Pad + bw + 8, by, bw, 34), "Keluar", Ui.Tint, Ink.Coral, Quit);
        }
        void Flat(string id, RectangleF r, string t, Color a, Color b, Action act) { float hv = Zone(id, r, act); Ui.Fill(G, Grow(r, hv), 17, Bubble.Mix(a, b, hv)); T(t, f.Button, Ui.Text, r.X, r.Y - .5f, r.Width, r.Height, StringAlignment.Center); }
        void Switch(int i, string t, string sub, bool on, Action a)
        {
            float y = 201 + i * 45; float hv = Zone("w" + i, new RectangleF(Pad, y, W0 - Pad * 2, 43), a), v = To("sw" + i, on);
            T(t, f.Button, Ui.Text, Pad + 4, y + 4, 200, 18, StringAlignment.Near); T(sub, f.Small, Color.FromArgb(135, 136, 122), Pad + 4, y + 21, 200, 16, StringAlignment.Near);
            var r = new RectangleF(W0 - Pad - 46, y + 9, 42, 25); Ui.Fill(G, r, 13, Bubble.Mix(Bubble.Mix(Color.FromArgb(214, 216, 196), Color.FromArgb(198, 201, 176), hv), Ink.Black, v)); float k = 19 + hv; Ui.Fill(G, new RectangleF(r.X + 3 + v * 17 - hv / 2, r.Y + 3 - hv / 2, k, k), k / 2, Bubble.Mix(Color.White, Ink.Lime, v));
        }

        // ------------------------------------------------------------ mouse

        Hot Hit(Point p) { float x = p.X / s - Edge, y = p.Y / s - Edge - HeadRoom; for (int i = hots.Count - 1; i >= 0; i--) if (hots[i].R.Contains(x, y)) return hots[i]; return null; }
        protected override void OnMouseMove(MouseEventArgs e) { var h = Hit(e.Location); string id = h == null ? null : h.Id; if (id != hover) { hover = id; dirty = true; Cursor = id != null ? Cursors.Hand : Cursors.Default; } }
        protected override void OnMouseLeave(EventArgs e) { if (hover != null) { hover = null; dirty = true; } }
        protected override void OnMouseDown(MouseEventArgs e) { var h = Hit(e.Location); down = h == null ? null : h.Id; }
        protected override void OnMouseUp(MouseEventArgs e) { var h = Hit(e.Location); if (open && h != null && h.Id == down && e.Button == MouseButtons.Left) { h.Do(); dirty = true; } down = null; }
        public void Press(string id) { foreach (var h in hots) if (h.Id == id) { h.Do(); dirty = true; return; } throw new ArgumentException("no widget " + id); }   // used by the test run
    }
}
