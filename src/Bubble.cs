using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CatPet
{
    /// <summary>Speech bubble. Redrawn only while it animates or the pointer is on it.</summary>
    class Bubble : LayeredWindow
    {
        const float Pad = 16, Tail = 11, Edge = 18, Tile = 40;
        string title = "", body = "", ok, later, icon; float scale = 1, w, h, titleH, bodyH, textX, textY, age, ttl, tipX, hvOk, hvLater;
        Spring pop; bool open, dirty; int hover = -1, side; RectangleF bOk, bLater; Point last; Fonts f;
        public Action<int> Answer;      // 0 ok, 1 later or timed out
        public float Ring = -1; public string RingText;   // countdown drawn in the icon's place
        public int Drops = -1;                            // glasses today, drawn as a row of eight

        public bool Open { get { return open; } }
        public bool NeedsFrames { get { return dirty || Math.Abs(pop.X - (open ? 1 : 0)) > .002f || hvOk != (hover == 0 ? 1 : 0) || hvLater != (hover == 1 ? 1 : 0); } }

        public void Say(string t, string b, string okText, string laterText, float seconds, float s, string ic = null, int drops = -1)
        {
            title = t; body = b ?? ""; ok = okText; later = laterText; ttl = seconds; age = 0; hover = -1; hvOk = hvLater = 0; scale = s; icon = ic; Ring = -1; Drops = drops; Arrange();
            if (!open) { open = true; pop.X = Math.Max(pop.X, .3f); pop.V = 6; } else pop.V = 1.6f;
            dirty = true;
        }
        public void Count(float ring, string text) { Ring = ring; RingText = text; age = 0; dirty = true; }
        public void Shut() { open = false; Answer = null; }

        public void ShutIfIdle() { if (Answer == null) Shut(); }

        void Arrange()
        {
            if (f == null || f.Scale != scale) { if (f != null) f.Dispose(); f = new Fonts(scale); }
            if (G == null) SetCanvas(8, 8);
            var st = G.Save(); G.ResetTransform(); bool quick = body == "" && ok == null && icon == null; float max = icon != null ? 190 : 218;
            SizeF a = Ui.Measure(G, title, f.Title, max, scale), b = body == "" ? SizeF.Empty : Ui.Measure(G, body, f.Body, max, scale);
            float o = ok == null ? 0 : Ui.Measure(G, ok, f.Button, 400, scale).Width + 28, l = later == null ? 0 : Ui.Measure(G, later, f.Button, 400, scale).Width + 24; G.Restore(st);
            titleH = a.Height; bodyH = b.Height; float pad = quick ? 13 : Pad, tile = icon != null ? Tile + 12 : 0, textH = titleH + (bodyH > 0 ? bodyH + 2 : 0) + (Drops >= 0 ? 24 : 0), top = Math.Max(textH, icon != null ? Tile : 0);
            textX = pad + tile; textY = (quick ? 9 : Pad) + (top - textH) / 2;
            float inner = Math.Max(tile + Math.Max(Math.Max(a.Width, b.Width), Drops >= 0 ? 126 : 0), o + (l > 0 ? l + 8 : 0));
            w = inner + pad * 2; h = (quick ? 18 : Pad * 2) + top + (ok == null ? 0 : 46);
            float by = Pad + top + 14; if (ok != null && later != null) { float extra = inner - o - l - 8; o += extra; }    // main button takes the spare room
            bOk = ok == null ? RectangleF.Empty : new RectangleF(pad, by, o, 32); bLater = later == null ? RectangleF.Empty : new RectangleF(pad + o + 8, by, l, 32);
            SetCanvas((int)((w + Edge * 2) * scale) + 1, (int)((h + Edge * 2) * scale) + 1);
        }

        /// <summary>head: a point just above the cat's head, in screen pixels.</summary>
        public void Tick(float dt, PointF head, float catHalf, Rectangle area)
        {
            if (open && ttl > 0 && hover < 0 && (age += dt) > ttl) { var a = Answer; Shut(); if (a != null) a(1); }
            if (!open && pop.X < .04f) { pop = new Spring(0); Conceal(); return; }
            bool moving = NeedsFrames || Math.Abs(pop.V) > .02f; float target = open ? 1 : 0;
            hvOk = Ease(hvOk, hover == 0, dt); hvLater = Ease(hvLater, hover == 1, dt);
            int n = (int)Math.Ceiling(dt / .0085f); for (int i = 0; i < n; i++) pop.Step(target, open ? 17 : 24, open ? .62f : 1, dt / n);

            float cw = (w + Edge * 2) * scale, bh = (h + Edge + Tail) * scale, bx, by; int sd = 0;
            if (head.Y - h * scale - Tail * scale < area.Top) sd = head.X + catHalf + cw < area.Right ? 1 : 2;
            if (sd == 0) { bx = head.X - cw / 2; by = head.Y - bh; }
            else { bx = sd == 1 ? head.X + catHalf - (Edge - Tail) * scale : head.X - catHalf - cw + (Edge - Tail) * scale; by = head.Y - Edge * scale; }
            float slack = (Edge - 6) * scale; int ix = (int)M.Clamp(bx, area.Left - slack, area.Right - cw + slack), iy = (int)M.Clamp(by, area.Top - slack, area.Bottom - (h + Edge) * scale);
            if (sd != side) { side = sd; dirty = true; }
            float tip = head.X - ix; if (side == 0 && Math.Abs(tip - tipX) > .5f) { tipX = tip; dirty = true; }
            if (moving || dirty) { Render(); dirty = false; Present(ix, iy, M.Clamp(pop.X * 1.6f, 0, 1)); last = new Point(ix, iy); }
            else if (last.X != ix || last.Y != iy) { Present(ix, iy, 1); last = new Point(ix, iy); }
        }
        static float Ease(float v, bool on, float dt) { float t = on ? 1 : 0; v += (t - v) * (1 - (float)Math.Exp(-18 * dt)); return Math.Abs(v - t) < .02f ? t : v; }

        void Render()
        {
            var g = G; g.ResetTransform(); g.Clear(Color.Transparent); var r = new RectangleF(Edge, Edge, w, h);
            float s = scale, tx = M.Clamp(tipX / s, r.Left + 26, r.Right - 26), ty = r.Bottom + Tail;
            if (side == 1) { tx = r.Left - Tail; ty = r.Top + 34; } if (side == 2) { tx = r.Right + Tail; ty = r.Top + 34; }
            g.ScaleTransform(s, s); g.TranslateTransform(tx, ty); g.ScaleTransform(pop.X, pop.X); g.TranslateTransform(-tx, -ty);
            float rad = Math.Min(20, h / 2); Ui.Shadow(g, r, rad);
            using (var p = Ui.Round(r, rad)) using (var t = new GraphicsPath()) using (var hair = new Pen(Ui.Hair, 2 / s)) using (var b = new SolidBrush(Ink.Cream))
            {   // the tail curves out of the card
                if (side == 0) { t.AddBezier(tx - 13, r.Bottom - 1, tx - 5, r.Bottom - 1, tx - 3, ty - 3, tx, ty); t.AddBezier(tx, ty, tx + 3, ty - 3, tx + 5, r.Bottom - 1, tx + 13, r.Bottom - 1); }
                else { float ex = side == 1 ? r.Left + 1 : r.Right - 1, d = side == 1 ? 3 : -3; t.AddBezier(ex, ty - 13, ex, ty - 5, tx + d, ty - 3, tx, ty); t.AddBezier(tx, ty, tx + d, ty + 3, ex, ty + 5, ex, ty + 13); }
                g.DrawPath(hair, p); g.DrawPath(hair, t); g.FillPath(b, p); g.FillPath(b, t);
            }
            g.TranslateTransform(r.X, r.Y);
            if (icon != null)
            {
                var tile = new RectangleF(Pad, Pad, Tile, Tile); float cx = Pad + Tile / 2, cy = Pad + Tile / 2;
                if (Ring >= 0)
                {
                    using (var p1 = new Pen(Ui.Tint, 4)) using (var p2 = new Pen(Ink.Black, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    { var rr = RectangleF.Inflate(tile, -2, -2); g.DrawEllipse(p1, rr); if (Ring > .01f) g.DrawArc(p2, rr, -90, 360 * Ring); }
                    Ui.Str(g, RingText, f.Button, Ui.Text, tile, s, StringAlignment.Center, false);
                }
                else { Ui.Fill(g, tile, 13, icon == "water" ? Color.FromArgb(203, 235, 250) : Ink.Lime); Ui.Icon(g, icon, cx, cy, 24, Ink.Black); }
            }
            Ui.Str(g, title, f.Title, Ui.Text, new RectangleF(textX, textY, w, titleH), s, StringAlignment.Near, true);
            if (body != "") Ui.Str(g, body, f.Body, Ui.Soft, new RectangleF(textX, textY + titleH + 2, w - textX - 8, bodyH + 2), s, StringAlignment.Near, true);
            if (Drops >= 0) DropRow(g, textX + 6, textY + titleH + bodyH + 16, Drops, 16, Ui.Tint);
            if (ok != null) Button(bOk, ok, Mix(Ink.Black, Color.FromArgb(58, 60, 48), hvOk), Ink.Lime, hvOk);
            if (later != null) Button(bLater, later, Mix(Ui.Tint, Color.FromArgb(224, 227, 198), hvLater), Ui.Text, hvLater);
        }
        public static void DropRow(Graphics g, float x, float y, int filled, float step, Color empty)
        {
            for (int i = 0; i < 8; i++) using (var p = Ui.DropPath(x + i * step, y, 4.6f)) using (var b = new SolidBrush(i < filled ? Color.FromArgb(66, 170, 226) : empty)) g.FillPath(b, p);
        }
        public static Color Mix(Color a, Color b, float t) { return Color.FromArgb((int)M.Lerp(a.A, b.A, t), (int)M.Lerp(a.R, b.R, t), (int)M.Lerp(a.G, b.G, t), (int)M.Lerp(a.B, b.B, t)); }
        void Button(RectangleF r, string t, Color bg, Color fg, float hv) { float e = hv * .8f; Ui.Fill(G, RectangleF.Inflate(r, e, e), 16 + e, bg); Ui.Str(G, t, f.Button, fg, new RectangleF(r.X, r.Y - .5f, r.Width, r.Height), scale, StringAlignment.Center, false); }

        int Hit(Point p) { float x = p.X / scale - Edge, y = p.Y / scale - Edge; return bOk.Contains(x, y) ? 0 : bLater.Contains(x, y) ? 1 : -1; }
        protected override void OnMouseMove(MouseEventArgs e) { int n = Hit(e.Location); if (n != hover) { hover = n; dirty = true; Cursor = n >= 0 ? Cursors.Hand : Cursors.Default; } }
        protected override void OnMouseLeave(EventArgs e) { if (hover >= 0) { hover = -1; dirty = true; } }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            int n = Hit(e.Location); if (e.Button != MouseButtons.Left || ok != null && n < 0) return;
            var a = Answer; Shut(); if (a != null) a(Math.Max(0, n));
        }
    }
}
