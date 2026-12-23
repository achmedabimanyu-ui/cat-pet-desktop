using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CatPet
{
    static class Ink
    {
        public static readonly Color Black = Color.FromArgb(10, 10, 11), Lime = Color.FromArgb(226, 243, 124), LimeDeep = Color.FromArgb(201, 226, 98),
            Coral = Color.FromArgb(250, 112, 108), Inner = Color.FromArgb(62, 62, 66), Brown = Color.FromArgb(112, 66, 38), Water = Color.FromArgb(142, 212, 245), Cream = Color.FromArgb(253, 253, 244);
    }

    partial class Rig
    {
        // design canvas; the origin (between the paws, on the ground) sits at (OX, OY)
        public const int CW = 350, CH = 262, OX = 175, OY = 248;
        float OutW = 2.1f, LineW = 1.25f;     // sticker edge that keeps a black cat visible on dark wallpapers, and inner lines

        readonly Pen pen = new Pen(Color.Black, 1), thin = new Pen(Color.Black, 1);
        readonly SolidBrush br = new SolidBrush(Color.Black);
        Graphics g; float F;                        // F: current facing -1..1
        readonly PointF[] tp = new PointF[TailN + 1];

        PointF P(float x, float y) { return new PointF(x * F, y); }
        void Dot(Color c, float x, float y, float r) { br.Color = c; g.FillEllipse(br, x - r, y - r, r * 2, r * 2); }
        void Oval(Color c, float x, float y, float rx, float ry) { br.Color = c; g.FillEllipse(br, x - rx, y - ry, rx * 2, ry * 2); }
        void Line(Color c, float w, float x1, float y1, float x2, float y2) { thin.Color = c; thin.Width = w; g.DrawLine(thin, x1, y1, x2, y2); }

        struct Leg { public PointF A, K, B; public float W; public bool Down; }

        public void Draw(Graphics gr, float scale, float fracX, float fracY)
        {
            g = gr; F = face.X; OutW = Math.Max(2.1f, 1.35f / scale); LineW = Math.Max(1.25f, .95f / scale);   // lines keep a minimum weight when the cat is tiny
            if (Math.Abs(F) < .02f) F = .02f;
            pen.StartCap = pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
            thin.StartCap = thin.EndCap = LineCap.Round; thin.LineJoin = LineJoin.Round;
            var c = new float[Ch.N]; for (int i = 0; i < Ch.N; i++) c[i] = ch[i].X;
            Gait(c);

            g.ResetTransform(); g.ResetClip();
            g.TranslateTransform(OX * scale + fracX, OY * scale + fracY); g.ScaleTransform(scale, scale);
            var baseState = g.Save();
            if (sink.X > .5f) g.SetClip(new RectangleF(-OX, -OY, CW, OY + 1));
            g.TranslateTransform(0, sink.X);

            ContactShadow(c);
            var rigState = g.Save();
            DrawProp(0, c);
            g.ScaleTransform(1 / (float)Math.Sqrt(squash.X), squash.X);
            if (Math.Abs(swing.X) > .1f) { g.TranslateTransform(0, -108); g.RotateTransform(swing.X); g.TranslateTransform(0, 108); }

            // lateral offset keeps the four legs readable while the body turns towards the viewer
            float side = (1 - Math.Abs(F)) * 11;
            Leg fn = MakeLeg(c[Ch.Cx] + 1, c[Ch.Cy] + 7, c[Ch.FnX], c[Ch.FnY], 20.5f, -1, side), ff = MakeLeg(c[Ch.Cx] - 3, c[Ch.Cy] + 7, c[Ch.FfX], c[Ch.FfY], 20, -1, -side);
            Leg bn = MakeLeg(c[Ch.Hx] - 2, c[Ch.Hy] + 4, c[Ch.BnX], c[Ch.BnY], 22, 1, side), bf = MakeLeg(c[Ch.Hx] - 1, c[Ch.Hy] + 4, c[Ch.BfX], c[Ch.BfY], 21, 1, -side);
            MakeTail(c);
            PointF[] body = Body(c, 0), bodyO = Body(c, OutW);
            var head = HeadXf(c);
            bool tailFront = c[Ch.TF] > .5f;

            // 1. one light silhouette behind everything
            LegStroke(ff, Ink.Lime, OutW); LegStroke(bf, Ink.Lime, OutW); LegStroke(bn, Ink.Lime, OutW); LegStroke(fn, Ink.Lime, OutW);
            TailStroke(Ink.Lime, OutW); FillBody(bodyO, c, Ink.Lime, OutW); Head(c, head, Ink.Lime, OutW);

            // 2. the cat, far to near
            LegStroke(ff, Ink.Black, 0); LegStroke(bf, Ink.Black, 0);
            if (!tailFront) TailStroke(Ink.Black, 0);
            FillBody(body, c, Ink.Black, 0);
            NearLeg(bn, c[Ch.Hr] * .74f, body, c);
            if (c[Ch.Haunch] > .1f) Haunch(c, c[Ch.Haunch]);
            NearLeg(fn, 15, body, c);
            if (tailFront) { TailStroke(Color.FromArgb((int)(255 * M.Clamp((c[Ch.TF] - .5f) * 2, 0, 1)), Ink.Lime), LineW); TailStroke(Ink.Black, 0); }
            float chin = M.Clamp((c[Ch.Chin] - .15f) * 1.6f, 0, 1);
            if (chin > 0) Head(c, head, Color.FromArgb((int)(255 * chin), Ink.Lime), LineW);
            Head(c, head, Ink.Black, 0);
            Face(c, head);
            if (Prop == Prop.Fish) { DrawProp(1, c); NearPaw(fn); }
            else if (Act == Act.Groom) NearPaw(fn);

            g.Restore(rigState);
            DrawProp(2, c);
            if (Prop == Prop.Box) BoxPaws(c);
            g.Restore(baseState);
            foreach (var p in Fxs) DrawFx(p);
        }

        void ContactShadow(float[] c)
        {
            float a = M.Clamp(1 - Height / 90, 0, 1) * M.Clamp(1 - sink.X / 30, 0, 1); if (a < .03f || Prop == Prop.Box || Prop == Prop.House) return;
            float l = Math.Min(c[Ch.Hx] - c[Ch.Hr], c[Ch.BnX] - 12), r = Math.Max(c[Ch.FnX] + 14, c[Ch.Cx] + 18), x = (l + r) / 2 * F, w = (r - l) / 2 * (.6f + .4f * Math.Abs(F)) * (.7f + .3f * a);
            for (int i = 0; i < 4; i++) Oval(Color.FromArgb((int)(17 * a), 0, 0, 0), x, 1.5f, w + 9 - i * 5, 6.5f - i * 1.1f);
        }

        void Gait(float[] c)
        {
            float w = M.Clamp(gaitW.X, 0, 1), r = M.Clamp(runW.X, 0, 1); if (w < .01f) return;
            float s = Stride, duty = M.Lerp(.62f, .42f, r), lift = M.Lerp(13, 20, r), x, y;
            float[] off = { M.Lerp(.25f, .5f, r), M.Lerp(.75f, .6f, r), 0, M.Lerp(.5f, .1f, r) };
            float[] home = { c[Ch.Cx] + 3, c[Ch.Cx] - 2, c[Ch.Hx] - 4, c[Ch.Hx] + 1 };
            for (int i = 0; i < 4; i++)
            {
                Paw(phase + off[i], home[i], s, duty, lift, out x, out y);
                c[Ch.FnX + i * 2] = M.Lerp(c[Ch.FnX + i * 2], x, w); c[Ch.FnY + i * 2] = M.Lerp(c[Ch.FnY + i * 2], y, w);
            }
            float a = phase * 2 * M.PI, walk = w * (1 - r), run = w * r;
            // shoulders and hips rise over the planted leg, head counters the bob; running flexes the spine
            c[Ch.Cy] += M.Sin(a * 2 + .6f) * 1.7f * walk - M.Sin(a - 1.9f) * 7 * run; c[Ch.Hy] += M.Sin(a * 2 + 2.4f) * 1.9f * walk - M.Sin(a + .4f) * 7 * run;
            c[Ch.Dy] += M.Sin(a * 2 - .3f) * 1.5f * walk - M.Sin(a - 2.2f) * 4 * run; c[Ch.Dx] += M.Sin(a * 2) * 1.2f * walk + 5 * run;
            c[Ch.Dr] += M.Sin(a) * 1.4f * walk; c[Ch.Mb] += M.Sin(a * 2) * 1.2f * walk + M.Sin(a) * 6 * run;
        }

        // ---------------------------------------------------------------- body parts

        Leg MakeLeg(float ax, float ay, float bx, float by, float w, int bend, float side)
        {
            var l = new Leg(); l.W = w; l.Down = by > -15;
            float dx = bx - ax, dy = by - ay, d = Math.Max(1, M.Hyp(dx, dy)), seg = 31;
            float h = d >= seg * 2 ? 0 : (float)Math.Sqrt(seg * seg - d * d / 4); h = Math.Min(h, 20);
            float mx = (ax + bx) / 2 - dy / d * h * bend, my = (ay + by) / 2 + dx / d * h * bend;
            my = Math.Min(my, -9);
            l.A = new PointF(ax * F + side * .6f, ay); l.B = new PointF(bx * F + side, by); l.K = new PointF(mx * F + side, my);
            return l;
        }

        void LegStroke(Leg l, Color col, float grow)
        {
            pen.Color = col; pen.Width = l.W + grow * 2;
            using (var p = new GraphicsPath())
            {
                float k = .62f;
                p.AddBezier(l.A, new PointF(M.Lerp(l.A.X, l.K.X, k), M.Lerp(l.A.Y, l.K.Y, k)), new PointF(M.Lerp(l.B.X, l.K.X, k), M.Lerp(l.B.Y, l.K.Y, k)), l.B);
                g.DrawPath(pen, p);
            }
            // toe bump, fades out as the paw leaves the ground
            float d = M.Clamp((l.B.Y + 30) / 20, 0, 1);
            if (d > 0) Oval(col, l.B.X + 4 * F * d, l.B.Y + 1.4f, 12.6f + grow, 8.6f + grow);
        }

        void NearLeg(Leg l, float patch, PointF[] body, float[] c)
        {
            LegStroke(l, Ink.Lime, LineW); LegStroke(l, Ink.Black, 0);
            Dot(Ink.Black, l.A.X, l.A.Y, Math.Max(patch, l.W / 2 + 2.5f));   // melt the limb into the body: no line across the shoulder
            Toes(l);
        }
        void NearPaw(Leg l)
        {   // a raised paw in front of the face: outline only its tip
            LegStroke(l, Ink.Black, 0); float a = (float)(Math.Atan2(l.B.Y - l.K.Y, l.B.X - l.K.X) * 180 / Math.PI), r = l.W / 2 + 1;
            Dot(Ink.Black, l.B.X, l.B.Y, r); thin.Color = Ink.Lime; thin.Width = LineW * 1.15f; g.DrawArc(thin, l.B.X - r, l.B.Y - r, r * 2, r * 2, a - 118, 236); Toes(l);
        }
        void Toes(Leg l)
        {
            if (!l.Down && Act != Act.Groom) return;
            float x = l.B.X + 9 * F, y = l.B.Y + 5;
            Line(Ink.Inner, 1.1f, x, y - 5, x + 1.2f * F, y); Line(Ink.Inner, 1.1f, x + 4.6f * F, y - 4, x + 5 * F, y);
        }

        void Haunch(float[] c, float a)
        {
            float r = c[Ch.Hr] * .78f, x = (c[Ch.Hx] + 3) * F, y = c[Ch.Hy] + 6;
            thin.Color = Color.FromArgb((int)(230 * M.Clamp(a, 0, 1)), Ink.Lime); thin.Width = LineW;
            g.DrawArc(thin, x - r, y - r, r * 2, r * 2, F > 0 ? -82 : 188, 74);
        }

        PointF[] Body(float[] c, float grow)
        {
            const int n = 18; var pts = new PointF[n * 2];
            float x0 = c[Ch.Cx], y0 = c[Ch.Cy], x2 = c[Ch.Hx], y2 = c[Ch.Hy], x1 = (x0 + x2) / 2, y1 = (y0 + y2) / 2 + c[Ch.Mb];
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1), v = 1 - u;
                float x = (v * v * x0 + 2 * u * v * x1 + u * u * x2) * F, y = v * v * y0 + 2 * u * v * y1 + u * u * y2;
                float tx = (2 * v * (x1 - x0) + 2 * u * (x2 - x1)) * F, ty = 2 * v * (y1 - y0) + 2 * u * (y2 - y1), d = Math.Max(.01f, M.Hyp(tx, ty));
                float r = M.Lerp(c[Ch.Cr], c[Ch.Hr], M.Smooth(u)) + grow;
                pts[i] = new PointF(x - ty / d * r, y + tx / d * r); pts[n * 2 - 1 - i] = new PointF(x + ty / d * r, y - tx / d * r);
            }
            return pts;
        }

        void FillBody(PointF[] pts, float[] c, Color col, float grow)
        {
            br.Color = col; g.FillPolygon(br, pts, FillMode.Winding);
            Dot(col, c[Ch.Cx] * F, c[Ch.Cy], c[Ch.Cr] + grow); Dot(col, c[Ch.Hx] * F, c[Ch.Hy], c[Ch.Hr] + grow);
            pen.Color = col; pen.Width = 40 + grow * 2;                                         // neck
            g.DrawLine(pen, c[Ch.Cx] * F, c[Ch.Cy], M.Lerp(c[Ch.Cx], c[Ch.Dx], .8f) * F, M.Lerp(c[Ch.Cy], c[Ch.Dy], .8f));
        }

        void MakeTail(float[] c)
        {
            float x = c[Ch.Hx] + c[Ch.TX], y = c[Ch.Hy] + c[Ch.TY], l = 10.5f * c[Ch.TL];
            tp[0] = P(x + 8, Math.Min(y, -9));
            for (int i = 0; i < TailN; i++)
            {
                float a = tail[i].X * M.PI / 180; x -= M.Cos(a) * l; y -= M.Sin(a) * l; if (y > -9 && Pose != Poses.Hang && Pose != Poses.Fall && Pose != Poses.Air) y = -9;
                tp[i + 1] = P(x, y);
            }
        }
        void TailStroke(Color col, float grow) { pen.Color = col; pen.Width = 16.5f + grow * 2; g.DrawCurve(pen, tp, .5f); }

        // ---------------------------------------------------------------- head

        Matrix HeadXf(float[] c) { var m = new Matrix(); m.Translate(c[Ch.Dx] * F, c[Ch.Dy]); m.Rotate(c[Ch.Dr] * F); return m; }

        void Head(float[] c, Matrix m, Color col, float grow)
        {
            var s = g.Save(); g.MultiplyTransform(m); br.Color = col;
            float yw = yaw.X;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var es = g.Save();
                float w = 1 - .13f * yw * sd;                         // the ear on the far side gets narrower
                g.TranslateTransform(sd * 27 - yw * 4, -17 - pitch.X * 2); g.RotateTransform(sd * c[Ch.Ear] + (sd < 0 ? earL.X : earR.X)); g.ScaleTransform(w, 1);
                PointF[] e = { new PointF(-15 * sd, -7), new PointF(9 * sd, -37), new PointF(12 * sd, 5) };
                pen.Color = col; pen.Width = 7 + grow * 2; br.Color = col; g.DrawPolygon(pen, e); g.FillPolygon(br, e);
                if (grow == 0)
                {
                    PointF[] q = { new PointF(-4 * sd, -10), new PointF(8 * sd, -29), new PointF(12 * sd, -4) };
                    pen.Color = Ink.Inner; pen.Width = 3; br.Color = Ink.Inner; g.DrawPolygon(pen, q); g.FillPolygon(br, q);
                }
                g.Restore(es);
            }
            br.Color = col;
            using (var p = new GraphicsPath())
            {
                float k = grow, W = 47 + k, T = -33 - k, B = 36 + k;
                p.AddBezier(0, T, 27, T, W, -20, W, 5); p.AddBezier(W, 5, W, 27, 27, B, 0, B);
                p.AddBezier(0, B, -27, B, -W, 27, -W, 5); p.AddBezier(-W, 5, -W, -20, -27, T, 0, T);
                g.FillPath(br, p);
            }
            g.Restore(s);
        }

        void Face(float[] c, Matrix m)
        {
            var s = g.Save(); g.MultiplyTransform(m);
            float yw = yaw.X, pt = pitch.X, happy = c[Ch.Happy], mouth = M.Clamp(c[Ch.Mouth], 0, 1);
            float open = M.Clamp(c[Ch.Open], 0, 1); if (blink >= 0) open *= Math.Abs(1 - 2 * M.Smooth(blink));
            float ex = yw * 9, ey = 3 + pt * 5;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float x = ex + sd * (20 - Math.Abs(yw) * 1.5f), r = 13.2f * (1 - .09f * -yw * sd);
                if (open < .24f || happy > .5f)
                {   // closed: a smile-shaped arc when happy, a resting one when asleep
                    thin.Color = Color.White; thin.Width = 2.3f;
                    if (happy > .3f) g.DrawArc(thin, x - 10, ey - 5, 20, 16, 200, 140); else g.DrawArc(thin, x - 10, ey - 7, 20, 14, 25, 130);
                    continue;
                }
                var es = g.Save(); g.TranslateTransform(x, ey); g.RotateTransform(sd * -5 * (1 - open));  // heavy, slightly bored lids
                float ly = M.Lerp(r, -r, open), th = (float)(Math.Asin(M.Clamp(ly / r, -1, 1)) * 180 / Math.PI);
                using (var p = new GraphicsPath()) { p.AddArc(-r, -r, r * 2, r * 2, th, 180 - 2 * th); p.CloseFigure(); br.Color = Color.White; g.FillPath(br, p); }
                float pr = 6.3f, px = M.Clamp(lookX.X, -1, 1) * 5.6f, py = M.Clamp(lookY.X, -1, 1) * 5; py = Math.Max(py, ly + pr * .55f); py = Math.Min(py, r - pr * .6f);
                Dot(Ink.Black, px, py, pr);
                if (open > .3f) Dot(Color.White, px + 2.2f, Math.Max(py - 2.2f, ly + 2.4f), 1.5f);
                g.Restore(es);
            }
            float nx = yw * 13, ny = 14 + pt * 7 - mouth * 2;
            if (mouth > .04f)
            {
                float mh = 3 + mouth * 13, mw = 4 + mouth * 6; Oval(Color.FromArgb(120, 36, 40), nx, ny + 6 + mh / 2, mw, mh / 2 + 1);
                Oval(Ink.Coral, nx, ny + 6 + mh * .72f, mw * .72f, mh * .3f + .8f);
            }
            else
            {
                thin.Color = Ink.Inner; thin.Width = 1.5f; g.DrawArc(thin, nx - 8, ny + 1, 8, 7, 15, 140); g.DrawArc(thin, nx, ny + 1, 8, 7, 25, 140);
            }
            PointF[] nose = { new PointF(nx - 3.4f, ny - 1.6f), new PointF(nx + 3.4f, ny - 1.6f), new PointF(nx, ny + 2) };
            pen.Color = Color.FromArgb(150, 150, 128); pen.Width = 1.8f; br.Color = pen.Color; g.DrawPolygon(pen, nose); g.FillPolygon(br, nose);
            for (int sd = -1; sd <= 1; sd += 2)
            {   // whiskers on the body side fade out, they would only draw lines across the back
                float wa = sd * F > 0 ? 1 : 1 - M.Clamp(Math.Max(c[Ch.Chin] * 2, (c[Ch.Prof] - .35f) * 7), 0, 1); if (wa < .05f) continue; int A = (int)(255 * wa);
                for (int i = 0; i < 2; i++)
                {
                    float x1 = sd * 43, y1 = 12 + i * 8, x2 = sd * (59 - i * 2) - yw * 2, y2 = 9.5f + i * 11 + M.Sin(t * 2 + i) * .6f;
                    Line(Color.FromArgb(A, Ink.Lime), 4, sd * 49, M.Lerp(y1, y2, .4f), x2, y2); Line(Color.FromArgb(A, Ink.Black), 1.9f, x1, y1, x2, y2);
                }
            }
            g.Restore(s);
        }

        // ---------------------------------------------------------------- props (layer 0 behind, 1 in the arms, 2 in front)

        static readonly Font BoxFont = Type_.Px(Type_.Black, 19);
        static readonly StringFormat Mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        void Shape(Color fill, float w, params float[] xy)
        {
            var pts = new PointF[xy.Length / 2]; for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[i * 2], xy[i * 2 + 1]);
            br.Color = fill; g.FillPolygon(br, pts); if (w > 0) { thin.Color = Ink.Black; thin.Width = w; g.DrawPolygon(thin, pts); }
        }
        void PathShape(GraphicsPath p, Color fill, float w) { br.Color = fill; g.FillPath(br, p); if (w > 0) { thin.Color = Ink.Black; thin.Width = w; g.DrawPath(thin, p); } }

        void DrawProp(int layer, float[] c)
        {
            if (Prop == Prop.None) return;
            float s = propS.X; if (s < .03f) return;
            var st = g.Save(); const float w = 2.2f;
            switch (Prop)
            {
                case Prop.Box:
                    if (layer == 1) break; g.ScaleTransform(s, s);
                    if (layer == 0) { Shape(Color.FromArgb(28, 28, 30), w, -66, -78, -50, -92, 74, -92, 62, -78); break; }
                    Shape(Ink.Black, w, 58, -76, 78, -92, 78, -11, 58, 3);
                    Shape(Ink.LimeDeep, w, -66, 3, -66, -76, 58, -76, 58, 3);
                    Shape(Ink.Lime, w, -66, -76, 58, -76, 50, -54, -82, -54);
                    Shape(Ink.Black, w, 58, -76, 78, -92, 94, -72, 74, -56);
                    br.Color = Ink.Black; g.DrawString("miaw", BoxFont, br, new RectangleF(-66, -52, 124, 50), Mid);
                    break;
                case Prop.House:
                    if (layer != 0) break; g.TranslateTransform(8 * F, 0); g.ScaleTransform(s, s);
                    using (var p = new GraphicsPath()) { p.AddBezier(-118, 0, -124, -100, -66, -158, 0, -158); p.AddBezier(0, -158, 66, -158, 124, -100, 118, 0); p.CloseFigure(); PathShape(p, Ink.LimeDeep, w); }
                    using (var p = new GraphicsPath()) { p.AddBezier(-92, 0, -98, -80, -56, -124, 0, -124); p.AddBezier(0, -124, 56, -124, 98, -80, 92, 0); p.CloseFigure(); PathShape(p, Color.FromArgb(44, 45, 40), 0); }
                    break;
                case Prop.Bowl:
                    if (layer != 2) break; g.TranslateTransform(98 * F, 0); g.ScaleTransform(s, s);
                    for (int i = 0; i < 9; i++) { float kx = -18 + i % 5 * 9 + (i > 4 ? 5 : 0), ky = i > 4 ? -31 : -26; Dot(Ink.Black, kx, ky, 6.6f); Dot(Ink.Brown, kx, ky, 5.4f); }
                    Shape(Ink.Coral, w, -26, -25, 26, -25, 33, 0, -33, 0);
                    Shape(Ink.Black, 0, -9, -6, -10, -17, -4.5f, -12, 0, -19, 4.5f, -12, 10, -17, 9, -6);
                    break;
                case Prop.Toy:
                    if (layer != 2) break; g.TranslateTransform((M.Lerp(c[Ch.FnX], c[Ch.FfX], .5f)) * F, M.Lerp(c[Ch.FnY], c[Ch.FfY], .5f) - 17); g.RotateTransform(M.Sin(t * 5) * 14); g.ScaleTransform(s, s);
                    Yarn(17); break;
                case Prop.Fish:
                    if (layer != 1) break; g.TranslateTransform(33 * F, -56); g.ScaleTransform(s * 1.18f * Math.Sign(F), s * 1.18f); g.RotateTransform(-62 + M.Sin(t * 1.6f) * 3);
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(-24, 0, -10, -24, 26, -26, 40, -2); p.AddBezier(40, -2, 28, 20, -8, 20, -24, 4); p.AddLine(-24, 4, -44, 16); p.AddBezier(-44, 16, -38, 4, -38, -4, -46, -14); p.CloseFigure();
                        PathShape(p, Ink.LimeDeep, w);
                    }
                    Line(Ink.Black, 2.6f, 22, -10, 30, -2); Line(Ink.Black, 2.6f, 30, -10, 22, -2); thin.Color = Ink.Black; thin.Width = 1.8f; g.DrawArc(thin, 2, -14, 14, 24, -60, 120);
                    break;
                case Prop.Glass:
                    if (layer != 2) break; g.TranslateTransform(76 * F, 0); g.ScaleTransform(s, s);
                    Shape(Color.FromArgb(235, Ink.Cream), 0, -19, -52, 19, -52, 15, 0, -15, 0);
                    float lv = -38 + M.Sin(t * 2.2f) * 1.6f; Shape(Ink.Water, 0, -17.6f, lv, 17.6f, -76 - lv, 15, 0, -15, 0);
                    thin.Color = Ink.Black; thin.Width = 2.4f; g.DrawPolygon(thin, new[] { new PointF(-19, -52), new PointF(19, -52), new PointF(15, 0), new PointF(-15, 0) });
                    Line(Color.White, 2.6f, -11, -31, -9.4f, -11); Line(Ink.Coral, 4, 3, -26, 13, -70);
                    break;
                case Prop.Bag:
                    if (layer != 2) break; g.TranslateTransform(c[Ch.Dx] * F + yaw.X * 13, c[Ch.Dy] + 24); g.RotateTransform(M.Sin(phase * 4 * M.PI) * 5 * gaitW.X); g.ScaleTransform(s, s);
                    thin.Color = Ink.Black; thin.Width = 6; g.DrawArc(thin, -11, -2, 22, 30, 180, 180); thin.Color = Ink.LimeDeep; thin.Width = 2.6f; g.DrawArc(thin, -11, -2, 22, 30, 180, 180);
                    Shape(Ink.Black, w, 17, 12, 25, 16, 27, 47, 20, 51); Shape(Ink.LimeDeep, w, -19, 12, 17, 12, 20, 51, -22, 51);
                    Drop(-1, 32, 9, Ink.Water, 1.8f); break;
            }
            g.Restore(st);
        }

        void Drop(float x, float y, float r, Color col, float w)
        {
            using (var p = new GraphicsPath()) { p.AddBezier(x, y - r * 1.5f, x + r * .5f, y - r * .7f, x + r, y - r * .2f, x + r, y + r * .3f); p.AddArc(x - r, y - r * .7f, r * 2, r * 2, 0, 180); p.AddBezier(x - r, y + r * .3f, x - r, y - r * .2f, x - r * .5f, y - r * .7f, x, y - r * 1.5f); PathShape(p, col, w); }
        }

        void Yarn(float r)
        {
            Dot(Ink.Lime, 0, 0, r + 1.8f); Dot(Ink.Coral, 0, 0, r); thin.Color = Color.FromArgb(200, 78, 78); thin.Width = 1.7f;
            g.DrawArc(thin, -r * 1.3f, -r * .6f, r * 2, r * 2, -58, 80); g.DrawArc(thin, -r * .7f, -r * 1.3f, r * 2, r * 2, 62, 80); g.DrawArc(thin, -r * .75f, -r * .5f, r * 1.2f, r * 1.2f, 190, 130);
        }

        void BoxPaws(float[] c)
        {
            float a = M.Clamp((-74 - c[Ch.Dy]) / 14, 0, 1) * propS.X; if (a < .05f) return;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float x = sd * 33, y = -75 + (1 - a) * 6; Oval(Ink.Lime, x, y, 14.5f * a, 10.5f * a); Oval(Ink.Black, x, y, 13 * a, 9 * a);
                if (a > .8f) { Line(Ink.Inner, 1.3f, x - 3.5f, y + 1, x - 3.5f, y + 6); Line(Ink.Inner, 1.3f, x + 3.5f, y + 1, x + 3.5f, y + 6); }
            }
        }

        void DrawFx(Particle p)
        {
            float u = p.T / p.Life, a = M.Smooth(Math.Min(1, u * 6)) * (1 - M.Smooth((u - .55f) / .45f)), k = p.Size * (.5f + .5f * M.Smooth(Math.Min(1, u * 5)));
            var st = g.Save(); g.TranslateTransform(p.X, p.Y); g.ScaleTransform(k, k); int A = (int)(255 * M.Clamp(a, 0, 1));
            Color blk = Color.FromArgb(A, Ink.Black), lime = Color.FromArgb(A, Ink.Lime);
            switch (p.Kind)
            {
                case Fx.Heart:
                    g.RotateTransform(M.Sin(p.T * 4) * 9);
                    using (var h = new GraphicsPath())
                    {
                        h.AddBezier(0, 8, -14, -1, -9, -12, 0, -5); h.AddBezier(0, -5, 9, -12, 14, -1, 0, 8); h.CloseFigure();
                        thin.Color = Color.FromArgb(A, 255, 255, 255); thin.Width = 3; g.DrawPath(thin, h); br.Color = Color.FromArgb(A, Ink.Coral); g.FillPath(br, h);
                    }
                    break;
                case Fx.Zzz:
                    float zk = .55f + u * .6f; g.ScaleTransform(zk, zk); g.RotateTransform(-10 + M.Sin(p.T * 2) * 8);
                    using (var z = new GraphicsPath()) { z.AddString("z", BoxFont.FontFamily, (int)BoxFont.Style, 26, new PointF(0, 0), Mid); thin.Color = blk; thin.Width = 4; g.DrawPath(thin, z); br.Color = lime; g.FillPath(br, z); }
                    break;
                case Fx.Spark:
                    using (var q = new GraphicsPath())
                    {
                        q.AddBezier(0, -12, 1.5f, -3, 3, -1.5f, 12, 0); q.AddBezier(12, 0, 3, 1.5f, 1.5f, 3, 0, 12); q.AddBezier(0, 12, -1.5f, 3, -3, 1.5f, -12, 0); q.AddBezier(-12, 0, -3, -1.5f, -1.5f, -3, 0, -12);
                        thin.Color = lime; thin.Width = 3; g.DrawPath(thin, q); br.Color = blk; g.FillPath(br, q);
                    }
                    break;
                case Fx.Tick:
                    for (int i = 0; i < 2; i++) { float x = i * 9, l = 13 * M.Smooth(u * 4); Line(lime, 5, x, 0, x - 5, -l); Line(blk, 2.6f, x, 0, x - 5, -l); }
                    break;
                case Fx.Dust: Oval(Color.FromArgb(A / 3, 200, 200, 190), 0, 0, 7, 5); break;
                case Fx.Drop: Drop(0, 0, 4, Color.FromArgb(A, Ink.Water), 0); break;
            }
            g.Restore(st);
        }

        /// <summary>Live head for the control panel.</summary>
        public void Portrait(Graphics gr, float x, float y, float k)
        {
            var st = gr.Save(); gr.TranslateTransform(x, y); gr.ScaleTransform(k, k); g = gr; F = 1; OutW = 0; pen.LineJoin = thin.LineJoin = LineJoin.Round; pen.StartCap = pen.EndCap = thin.StartCap = thin.EndCap = LineCap.Round;
            var c = new float[Ch.N]; for (int i = 0; i < Ch.N; i++) c[i] = ch[i].X; c[Ch.Prof] = 0; c[Ch.Chin] = 0;
            using (var m = new Matrix()) { m.Rotate(lookX.X * 5); Head(c, m, Ink.Black, 0); Face(c, m); }
            gr.Restore(st);
        }

        /// <summary>Cat head only, for the tray and exe icon.</summary>
        public static Bitmap HeadIcon(int size)
        {
            var b = new Bitmap(size, size); var r = new Rig(); r.F = 1; r.yaw.X = 0; r.Pose = Poses.Sit;
            using (var gr = Graphics.FromImage(b))
            {
                LayeredWindow.Quality(gr); float k = size / 112f; gr.TranslateTransform(size / 2f, size * .6f); gr.ScaleTransform(k, k); r.g = gr;
                r.pen.LineJoin = r.thin.LineJoin = LineJoin.Round; r.thin.StartCap = r.thin.EndCap = LineCap.Round;
                var c = (float[])Poses.Sit.Clone(); var m = new Matrix(); r.Head(c, m, Ink.Lime, 3); r.Head(c, m, Ink.Black, 0); r.Face(c, m);
            }
            return b;
        }

        public void DrawBall(Graphics gr, float scale, float rot, float r)
        {
            g = gr; g.ResetTransform(); g.ScaleTransform(scale, scale); g.TranslateTransform(r + 3, r + 3); g.RotateTransform(rot);
            thin.StartCap = thin.EndCap = LineCap.Round; Yarn(r);
        }
    }
}
