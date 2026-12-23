using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CatPet
{
    /// <summary>Shared look of the bubble and the panel: soft shadow, rounded shapes, crisp text, one icon family.</summary>
    static class Ui
    {
        public static readonly Color Text = Color.FromArgb(22, 22, 24), Soft = Color.FromArgb(104, 105, 94), Tint = Color.FromArgb(240, 241, 224), Hair = Color.FromArgb(34, 20, 20, 10);

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath(); float d = Math.Max(.1f, Math.Min(rad * 2, Math.Min(r.Width, r.Height)));
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
        }
        public static void Fill(Graphics g, RectangleF r, float rad, Color c) { using (var p = Round(r, rad)) using (var b = new SolidBrush(c)) g.FillPath(b, p); }

        public static void Shadow(Graphics g, RectangleF r, float rad)
        {
            for (int i = 11; i >= 0; i--) { float e = i * i * .115f; Fill(g, new RectangleF(r.X - e, r.Y - e + 4, r.Width + e * 2, r.Height + e * 2), rad + e, Color.FromArgb(5, 10, 12, 4)); }
        }

        /// <summary>Text laid out in device pixels, so glyphs stay sharp whatever the UI scale.</summary>
        public static void Str(Graphics g, string t, Font f, Color c, RectangleF r, float scale, StringAlignment h, bool wrap)
        {
            using (var b = new SolidBrush(c)) using (var sf = new StringFormat(StringFormat.GenericTypographic) { Alignment = h, LineAlignment = wrap ? StringAlignment.Near : StringAlignment.Center })
            {
                sf.FormatFlags = wrap ? 0 : StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
                var st = g.Save(); g.ScaleTransform(1 / scale, 1 / scale); g.DrawString(t, f, b, new RectangleF(r.X * scale, r.Y * scale, r.Width * scale, r.Height * scale), sf); g.Restore(st);
            }
        }
        public static SizeF Measure(Graphics g, string t, Font f, float width, float scale) { var s = g.MeasureString(t, f, (int)(width * scale), StringFormat.GenericTypographic); return new SizeF((float)Math.Ceiling(s.Width) / scale + 1, (float)Math.Ceiling(s.Height) / scale + 1); }

        public static GraphicsPath DropPath(float x, float y, float r)
        {
            var p = new GraphicsPath(); p.AddBezier(x, y - r * 1.55f, x + r * .5f, y - r * .75f, x + r, y - r * .25f, x + r, y + r * .3f); p.AddArc(x - r, y - r * .7f, r * 2, r * 2, 0, 180);
            p.AddBezier(x - r, y + r * .3f, x - r, y - r * .25f, x - r * .5f, y - r * .75f, x, y - r * 1.55f); p.CloseFigure(); return p;
        }

        /// <summary>Icons live in a 24-unit box around the centre: 1.9 stroke, round ends.</summary>
        public static void Icon(Graphics g, string k, float cx, float cy, float size, Color c)
        {
            var st = g.Save(); g.TranslateTransform(cx, cy); g.ScaleTransform(size / 24, size / 24);
            using (var p = new Pen(c, 1.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) using (var b = new SolidBrush(c)) using (var q = new GraphicsPath())
            {
                switch (k)
                {
                    case "ball": g.DrawEllipse(p, -9, -9, 18, 18); g.DrawArc(p, -14, -5, 18, 18, -62, 88); g.DrawArc(p, -4, -14, 18, 18, 92, 84); break;
                    case "food": q.AddLines(new[] { new PointF(-7, 0), new PointF(7, 0), new PointF(10, 8), new PointF(-10, 8) }); q.CloseFigure(); g.DrawPath(p, q); g.DrawArc(p, -8, -6, 7, 8, 190, 150); g.DrawArc(p, -3.5f, -9, 7, 8, 190, 160); g.DrawArc(p, 1, -6, 7, 8, 200, 150); break;
                    case "box": g.DrawPolygon(p, new[] { new PointF(-8, -3), new PointF(8, -3), new PointF(8, 9), new PointF(-8, 9) }); g.DrawLines(p, new[] { new PointF(-8, -3), new PointF(-11, -8), new PointF(-3, -8), new PointF(0, -3), new PointF(3, -8), new PointF(11, -8), new PointF(8, -3) }); break;
                    case "fish": q.AddBezier(-4, 0, 0, -8, 8, -8, 11, 0); q.AddBezier(11, 0, 8, 8, 0, 8, -4, 0); q.AddLine(-4, 0, -11, 6); q.AddLine(-11, 6, -11, -6); q.CloseFigure(); g.DrawPath(p, q); g.FillEllipse(b, 4.6f, -3, 2.8f, 2.8f); break;
                    case "roll": g.DrawArc(p, -8, -8, 16, 16, -30, 290); g.DrawLines(p, new[] { new PointF(2.5f, -5), new PointF(7.5f, -4), new PointF(8.8f, -9) }); break;
                    case "house": q.AddLine(-10, 8, -10, 2); q.AddArc(-10, -9, 20, 21, 180, 180); q.AddLine(10, 2, 10, 8); q.CloseFigure(); g.DrawPath(p, q); g.DrawArc(p, -5, -2, 10, 12, 180, 180); g.DrawLine(p, -5, 4, -5, 8); g.DrawLine(p, 5, 4, 5, 8); break;
                    case "window": using (var r = Round(new RectangleF(-10, -5, 20, 14), 3)) g.DrawPath(p, r); g.DrawLine(p, -10, 0, 10, 0); g.DrawLines(p, new[] { new PointF(-3, -8), new PointF(0, -11), new PointF(3, -8) }); break;
                    case "walk": g.FillEllipse(b, -10.5f, -3.5f, 5, 6.4f); g.FillEllipse(b, -5.6f, -9, 5, 6.8f); g.FillEllipse(b, .6f, -9, 5, 6.8f); g.FillEllipse(b, 5.5f, -3.5f, 5, 6.4f); q.AddBezier(0, -.5f, 4, -.5f, 7, 5, 5.5f, 8); q.AddBezier(5.5f, 8, 4, 10, 2, 8.4f, 0, 8.4f); q.AddBezier(0, 8.4f, -2, 8.4f, -4, 10, -5.5f, 8); q.AddBezier(-5.5f, 8, -7, 5, -4, -.5f, 0, -.5f); g.FillPath(b, q); break;
                    case "stretch": case "rest": g.DrawLine(p, -9, 9, 9, 9); g.DrawLine(p, 0, 5, 0, -9); g.DrawLines(p, new[] { new PointF(-5, -4.5f), new PointF(0, -9.5f), new PointF(5, -4.5f) }); break;
                    case "groom": q.AddBezier(-2, -9, -1, -2, 0, -1, 7, 1); q.AddBezier(7, 1, 0, 3, -1, 4, -2, 11); q.AddBezier(-2, 11, -3, 4, -4, 3, -11, 1); q.AddBezier(-11, 1, -4, -1, -3, -2, -2, -9); g.DrawPath(p, q); g.DrawLine(p, 8, -10, 8, -5); g.DrawLine(p, 5.5f, -7.5f, 10.5f, -7.5f); break;
                    case "nap": g.DrawLines(p, new[] { new PointF(-9, -2), new PointF(0, -2), new PointF(-9, 9), new PointF(0, 9) }); g.DrawLines(p, new[] { new PointF(4, -10), new PointF(10, -10), new PointF(4, -3), new PointF(10, -3) }); break;
                    case "scratch": for (int i = -1; i < 2; i++) g.DrawBezier(p, i * 6 + 3, -9, i * 6 + 2, -3, i * 6, 3, i * 6 - 4, 9); break;
                    case "water": using (var d = DropPath(0, 2, 7.6f)) g.DrawPath(p, d); g.DrawArc(p, -4, 0, 8, 7, 20, 70); break;
                    case "eyes": q.AddBezier(-11, 0, -6, -9, 6, -9, 11, 0); q.AddBezier(11, 0, 6, 9, -6, 9, -11, 0); g.DrawPath(p, q); g.FillEllipse(b, -3.4f, -3.4f, 6.8f, 6.8f); break;
                    case "app": g.DrawEllipse(p, -9.5f, -9.5f, 19, 19); g.DrawLines(p, new[] { new PointF(0, -5), new PointF(0, 0), new PointF(3.8f, 2.6f) }); break;
                    case "night": q.AddArc(-9, -9, 18, 18, 20, 230); q.AddBezier(-3, -8.5f, -5, 0, 2, 6, 8.4f, 3.1f); q.CloseFigure(); g.DrawPath(p, q); break;
                    case "play": q.AddLines(new[] { new PointF(-4, -7), new PointF(7, 0), new PointF(-4, 7) }); q.CloseFigure(); g.FillPath(b, q); g.DrawPath(p, q); break;
                    case "minus": g.DrawLine(p, -6, 0, 6, 0); break;
                    case "bell": q.AddBezier(-8, 5, -5, 2, -7, -9, 0, -9); q.AddBezier(0, -9, 7, -9, 5, 2, 8, 5); q.CloseFigure(); g.DrawPath(p, q); g.DrawArc(p, -3, 4, 6, 6, 10, 160); break;
                    case "close": g.DrawLine(p, -5.5f, -5.5f, 5.5f, 5.5f); g.DrawLine(p, 5.5f, -5.5f, -5.5f, 5.5f); break;
                    case "up": g.DrawLine(p, 0, 8, 0, -7); g.DrawLines(p, new[] { new PointF(-6, -1.5f), new PointF(0, -7.5f), new PointF(6, -1.5f) }); break;
                    case "check": p.Width = 3; g.DrawLines(p, new[] { new PointF(-6, .5f), new PointF(-1.5f, 5), new PointF(6.5f, -5) }); break;
                    case "mic": using (var r = Round(new RectangleF(-3.8f, -10.5f, 7.6f, 13), 3.8f)) g.DrawPath(p, r); g.DrawArc(p, -7.5f, -7, 15, 13.5f, 0, 180); g.DrawLine(p, 0, 6.5f, 0, 10); break;
                    case "chat": using (var r = Round(new RectangleF(-10, -9, 20, 15), 5)) g.DrawPath(p, r); g.DrawLines(p, new[] { new PointF(-4, 6), new PointF(-4, 10.5f), new PointF(1.5f, 6) }); break;
                    case "voice": case "voiceoff": g.DrawPolygon(p, new[] { new PointF(-10, -3.5f), new PointF(-6, -3.5f), new PointF(-1, -8), new PointF(-1, 8), new PointF(-6, 3.5f), new PointF(-10, 3.5f) }); if (k == "voice") { g.DrawArc(p, -1.5f, -4.5f, 7, 9, -60, 120); g.DrawArc(p, -2.5f, -8.5f, 13, 17, -55, 110); } else { g.DrawLine(p, 4, -3.5f, 11, 3.5f); g.DrawLine(p, 11, -3.5f, 4, 3.5f); } break;
                    case "plus": g.DrawLine(p, -6, 0, 6, 0); g.DrawLine(p, 0, -6, 0, 6); break;
                }
            }
            g.Restore(st);
        }
    }

    /// <summary>One set of fonts per UI scale.</summary>
    class Fonts : IDisposable
    {
        public readonly float Scale; public readonly Font Big, Title, Body, Button, Small;
        public Fonts(float s) { Scale = s; Big = Type_.Px(Type_.Black, 21 * s); Title = Type_.Px(Type_.Semibold, 15.5f * s); Body = Type_.Px(Type_.Regular, 13 * s); Button = Type_.Px(Type_.Semibold, 12.5f * s); Small = Type_.Px(Type_.Semibold, 11 * s); }
        public void Dispose() { Big.Dispose(); Title.Dispose(); Body.Dispose(); Button.Dispose(); Small.Dispose(); }
    }
}
