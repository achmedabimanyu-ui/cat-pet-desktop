using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace CatPet
{
    /// <summary>Schedule on the desktop, underneath normal windows. Drawn only when something on it changes.</summary>
    class Widget : LayeredWindow
    {
        class Hot { public string Id; public RectangleF R; public Action Do; }
        const float W0 = 284, Edge = 20, Pad = 14, Rows = 5, Row = 38; float H0 = 300, s = 1, dtNow; readonly List<Hot> hots = new List<Hot>(); readonly Dictionary<string, float> ease = new Dictionary<string, float>(); Fonts f; Font huge; readonly Rig face = new Rig();
        string hover, down; bool dirty = true, moving, dragging, raised; int seen = -1, minute = -1; DateTime day = DateTime.Now.Date, today = DateTime.Now.Date; Point at, grab; public Action<string> Compose;
        protected override bool Floating { get { return false; } }
        public bool On { get { return Settings.Int("widget", 1) == 1; } set { Settings.Set("widget", value ? "1" : "0"); dirty = true; if (!value) Conceal(); } }
        public bool NeedsFrames { get { return On && (dirty || moving || dragging); } }

        public void Place()
        {
            int x = Settings.Int("widgetx", int.MinValue), y = Settings.Int("widgety", int.MinValue); var p = x == int.MinValue ? new Point(Screen.PrimaryScreen.WorkingArea.Right - 5, 5) : new Point(x + 60, y + 60); var a = Screen.FromPoint(p).WorkingArea; float ns = Native.ScaleAt(p) * .94f;
            if (f == null || ns != s) { s = ns; if (f != null) { f.Dispose(); huge.Dispose(); } f = new Fonts(s); huge = Type_.Px(Type_.Black, 40 * s); } Fit(); if (x == int.MinValue) { x = a.Right - W - (int)(4 * s); y = a.Top + (int)(4 * s); }
            at = new Point((int)M.Clamp(x, a.Left - Edge * s, a.Right - W + Edge * s), (int)M.Clamp(y, a.Top - Edge * s, Math.Max(a.Top, a.Bottom - H))); dirty = true;
        }
        void Fit() { int n = Math.Max(1, Math.Min((int)Rows, Agenda.On(day).Count)); H0 = 172 + n * Row + (Agenda.On(day).Count > Rows ? 16 : 0) + 48; SetCanvas((int)((W0 + Edge * 2) * s) + 1, (int)((H0 + Edge * 2) * s) + 1); }

        /// <summary>Under the windows normally; lifted while the desktop itself is in front, or Win+D would hide it.</summary>
        public void Layer(bool desktop) { if (!IsShown || desktop == raised) return; raised = desktop; if (desktop) Native.SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13); else Sink(); }
        void Sink() { Native.SetWindowPos(Handle, (IntPtr)(-2), 0, 0, 0, 0, 0x13); Native.SetWindowPos(Handle, (IntPtr)1, 0, 0, 0, 0, 0x13); }

        public void Tick(float dt)
        {
            if (!On) return; if (f == null) Place(); dtNow = dt; var now = DateTime.Now;
            if (now.Date != today) { day = today = now.Date; dirty = true; } if (now.Minute != minute) { minute = now.Minute; dirty = true; } if (seen != Agenda.Version) { seen = Agenda.Version; dirty = true; }
            if (dragging) { var m = MousePosition; at.X += m.X - grab.X; at.Y += m.Y - grab.Y; grab = m; dirty = true; if ((MouseButtons & MouseButtons.Left) == 0) { dragging = false; Settings.Set("widgetx", at.X.ToString()); Settings.Set("widgety", at.Y.ToString()); Place(); } }
            if (!dirty && !moving) return; Fit(); Render(now); dirty = false; bool fresh = !IsShown; Present(at.X, at.Y, 1); if (fresh) { raised = false; Sink(); }
        }

        float Zone(string id, RectangleF r, Action a) { hots.Add(new Hot { Id = id, R = r, Do = a }); return To(id, hover == id); }
        float To(string id, bool on) { float v, to = on ? 1 : 0; if (!ease.TryGetValue(id, out v)) v = id[0] == 'v' ? to : 0; v += (to - v) * (1 - (float)Math.Exp(-16 * dtNow)); if (Math.Abs(v - to) < .015f) v = to; else moving = true; ease[id] = v; return v; }
        void T(string x, Font fo, Color c, float l, float t, float w, float h, StringAlignment a) { Ui.Str(G, x, fo, c, new RectangleF(l, t, w, h), s, a, false); }
        string Cut(string x, Font fo, float w) { if (Ui.Measure(G, x, fo, 2000, s).Width <= w) return x; while (x.Length > 1 && Ui.Measure(G, x + "…", fo, 2000, s).Width > w) x = x.Substring(0, x.Length - 1); return x.TrimEnd() + "…"; }

        void Render(DateTime now)
        {
            var g = G; moving = false; hots.Clear(); g.ResetTransform(); g.ResetClip(); g.Clear(Color.Transparent); g.ScaleTransform(s, s); g.TranslateTransform(Edge, Edge);
            var card = new RectangleF(0, 0, W0, H0); Ui.Shadow(g, card, 26); using (var p = Ui.Round(card, 26)) using (var hair = new Pen(Ui.Hair, 2 / s)) g.DrawPath(hair, p); Ui.Fill(g, card, 26, Ink.Cream);
            var head = new RectangleF(Pad - 4, Pad - 4, W0 - Pad * 2 + 8, 86); Ui.Fill(g, head, 20, Ink.Lime); var list = Agenda.On(day); bool isToday = day == now.Date; int left = isToday ? list.Count(e => !e.DoneOn(day)) : list.Count;
            var st = g.Save(); g.SetClip(new RectangleF(W0 - 100, -Edge, 96, head.Bottom + Edge), CombineMode.Intersect); face.Portrait(g, W0 - 54, head.Bottom - 14, .72f); g.Restore(st);
            T(day.Day.ToString(), huge, Ink.Black, head.X + 14, head.Y + 6, 64, 52, StringAlignment.Near); float dx = head.X + (day.Day > 9 ? 74 : 48); T(Agenda.Id.DateTimeFormat.GetDayName(day.DayOfWeek), f.Title, Ink.Black, dx, head.Y + 16, 110, 20, StringAlignment.Near); T(day.ToString("MMMM yyyy", Agenda.Id), f.Small, Color.FromArgb(74, 84, 28), dx, head.Y + 35, 110, 16, StringAlignment.Near);
            var next = isToday ? list.FirstOrDefault(e => !e.AllDay && !e.DoneOn(day) && now.Date + e.At.TimeOfDay > now) : null; string status = next != null ? Soon(now.Date + next.At.TimeOfDay - now) : left > 0 ? left + " jadwal" : list.Count > 0 ? "Beres semua" : "Kosong"; T(status, f.Small, Color.FromArgb(74, 84, 28), head.X + 16, head.Y + 61, 170, 16, StringAlignment.Near);

            var mon = now.Date.AddDays(-(((int)now.DayOfWeek + 6) % 7)); float cw = (W0 - Pad * 2) / 7;   // this week
            for (int i = 0; i < 7; i++)
            {
                var d = mon.AddDays(i); var r = new RectangleF(Pad + i * cw, 104, cw, 50); float hv = Zone("d" + i, r, () => { day = d; }), on = To("vd" + i, d == day); var c = new RectangleF(r.X + cw / 2 - 15, r.Y, 30, 48); Ui.Fill(g, c, 14, Bubble.Mix(Bubble.Mix(Ink.Cream, Ui.Tint, hv), Ink.Black, on)); var fg = Bubble.Mix(d < now.Date ? Color.FromArgb(150, 151, 138) : Ui.Text, Ink.Lime, on);
                T("SSRKJSM".Substring(i, 1), f.Small, Bubble.Mix(Ui.Soft, Ink.Lime, on), c.X, c.Y + 5, 30, 14, StringAlignment.Center); T(d.Day.ToString(), f.Button, fg, c.X, c.Y + 20, 30, 16, StringAlignment.Center); if (Agenda.On(d).Any(e => !e.DoneOn(d))) Ui.Fill(g, new RectangleF(c.X + 13, c.Y + 39, 4, 4), 2, d == now.Date ? Ink.Coral : fg);
            }
            float y = 164;
            if (list.Count == 0) { T(isToday ? "Nggak ada jadwal. Rebahan aja." : "Belum ada jadwal.", f.Body, Ui.Soft, 0, y, W0, Row, StringAlignment.Center); y += Row; }
            foreach (var e in list.OrderBy(e => e.DoneOn(day)).Take((int)Rows))
            {
                var en = e; var d = day; bool done = e.DoneOn(day), late = isToday && !done && !e.AllDay && now.Date + e.At.TimeOfDay < now; var r = new RectangleF(Pad, y, W0 - Pad * 2, Row); float v = To("v" + e.Id, done), hv = isToday ? Zone("c" + e.Id, r, () => Agenda.SetDone(en, d, !en.DoneOn(d))) : 0; if (hv > .02f) Ui.Fill(g, r, 13, Color.FromArgb((int)(255 * hv), Ui.Tint));
                T(e.Clock, e.AllDay ? f.Small : f.Button, done ? Color.FromArgb(150, 151, 138) : late ? Color.FromArgb(208, 66, 62) : Ui.Text, r.X + 8, y, 52, Row, StringAlignment.Near); string title = Cut(e.Title, f.Body, 148); T(title, f.Body, done ? Color.FromArgb(150, 151, 138) : Ui.Text, r.X + 62, y, 160, Row, StringAlignment.Near);
                if (v > .02f) using (var pn = new Pen(Color.FromArgb(150, 151, 138), 1.3f)) g.DrawLine(pn, r.X + 62, y + Row / 2 + 1, r.X + 62 + Ui.Measure(g, title, f.Body, 2000, s).Width * v, y + Row / 2 + 1);
                if (isToday) { float cx = r.Right - 18, cy = y + Row / 2; using (var pn = new Pen(Bubble.Mix(Color.FromArgb(190, 192, 170), Ink.Black, Math.Max(v, hv)), 1.8f)) g.DrawEllipse(pn, cx - 9, cy - 9, 18, 18); if (v > .02f) { Ui.Fill(g, new RectangleF(cx - 9 * v, cy - 9 * v, 18 * v, 18 * v), 9 * v, Ink.Black); if (v > .5f) Ui.Icon(g, "check", cx, cy, 13, Ink.Lime); } } y += Row;
            }
            if (list.Count > Rows) { T("+" + (list.Count - (int)Rows) + " lagi", f.Small, Ui.Soft, 0, y - 2, W0, 16, StringAlignment.Center); y += 16; }
            var b = new RectangleF(Pad, H0 - 46, W0 - Pad * 2, 34); float h = Zone("add", b, () => { if (Compose != null) Compose("ingetin "); }); Ui.Fill(g, RectangleF.Inflate(b, h, h), 17, Bubble.Mix(Ui.Tint, Ink.Lime, h)); T("+  Tambah jadwal", f.Button, Ui.Text, b.X, b.Y - .5f, b.Width, b.Height, StringAlignment.Center);
        }
        static string Soon(TimeSpan t) { int m = (int)Math.Ceiling(t.TotalMinutes); return "Berikutnya " + (m < 60 ? m + " menit lagi" : m / 60 + " jam" + (m % 60 > 0 ? " " + m % 60 + " mnt" : "") + " lagi"); }

        Hot Hit(Point p) { float x = p.X / s - Edge, y = p.Y / s - Edge; return hots.LastOrDefault(h => h.R.Contains(x, y)); }
        protected override void OnMouseMove(MouseEventArgs e) { var h = Hit(e.Location); string id = h == null ? null : h.Id; if (id != hover) { hover = id; dirty = true; } Cursor = id != null ? Cursors.Hand : e.Y / s - Edge < 96 ? Cursors.SizeAll : Cursors.Default; }
        protected override void OnMouseLeave(EventArgs e) { if (hover != null) { hover = null; dirty = true; } }
        protected override void OnMouseDown(MouseEventArgs e) { var h = Hit(e.Location); down = h == null ? null : h.Id; if (h == null && e.Y / s - Edge < 96 && e.Button == MouseButtons.Left) { dragging = true; grab = MousePosition; } }
        protected override void OnMouseUp(MouseEventArgs e) { var h = Hit(e.Location); if (h != null && h.Id == down && e.Button == MouseButtons.Left) { h.Do(); dirty = true; } down = null; }
    }
}
