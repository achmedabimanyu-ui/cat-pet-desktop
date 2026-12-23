using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace CatPet
{
    /// <summary>
    /// Borderless, per-pixel-alpha, never-focused window. We draw straight into its DIB, so a frame costs one small blit.
    /// Fully transparent pixels let mouse clicks through to whatever is below.
    /// </summary>
    class LayeredWindow : Form
    {
        IntPtr dc, dib, old; Bitmap bmp;
        public Graphics G; public int W, H; bool shown;

        public LayeredWindow()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None; Text = "CatPet";
        }

        protected override CreateParams CreateParams
        {
            get { var c = base.CreateParams; c.ExStyle |= 0x80000 | (Floating ? 0x8 : 0) | 0x80 | 0x08000000; return c; } // LAYERED | TOPMOST | TOOLWINDOW | NOACTIVATE
        }
        protected virtual bool Floating { get { return true; } }      // false: lives below other windows
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; }  // MOUSEACTIVATE -> NOACTIVATE
            if (m.Msg == 0x02E0) return;                          // we handle DPI ourselves
            base.WndProc(ref m);
        }

        public void SetCanvas(int w, int h)
        {
            if (w == W && h == H && G != null) return;
            FreeCanvas();
            W = w; H = h;
            var bi = new Native.BITMAPINFO(); bi.Size = 40; bi.Width = w; bi.Height = -h; bi.Planes = 1; bi.BitCount = 32;
            var screen = Native.GetDC(IntPtr.Zero); IntPtr bits;
            dc = Native.CreateCompatibleDC(screen);
            dib = Native.CreateDIBSection(dc, ref bi, 0, out bits, IntPtr.Zero, 0);
            Native.ReleaseDC(IntPtr.Zero, screen);
            old = Native.SelectObject(dc, dib);
            bmp = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits);
            G = Graphics.FromImage(bmp); Quality(G);
        }

        public static void Quality(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
        }

        public void Present(int x, int y, float alpha)
        {
            G.Flush(FlushIntention.Sync);
            var pos = new Native.POINT(x, y); var size = new Native.SIZE(W, H); var src = new Native.POINT(0, 0);
            var b = new Native.BLEND(); b.Alpha = (byte)(255 * M.Clamp(alpha, 0, 1)); b.Format = 1;
            Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref pos, ref size, dc, ref src, 0, ref b, 2);
            if (!shown) { shown = true; Show(); if (Floating) ToTop(); }
        }

        public void ToTop() { if (shown) Native.SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13); }
        public void Conceal() { if (shown) { shown = false; Hide(); } }
        public bool IsShown { get { return shown; } }

        void FreeCanvas()
        {
            if (G == null) return;
            G.Dispose(); bmp.Dispose(); G = null;
            Native.SelectObject(dc, old); Native.DeleteObject(dib); Native.DeleteDC(dc);
        }
        protected override void Dispose(bool d) { FreeCanvas(); base.Dispose(d); }
    }

    static class M
    {
        public static readonly Random R = new Random();
        public static float Rnd(float a, float b) { return a + (float)R.NextDouble() * (b - a); }
        public static bool Chance(float p) { return R.NextDouble() < p; }
        public static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        public static float Smooth(float t) { t = Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
        public static float Sin(float a) { return (float)Math.Sin(a); }
        public static float Cos(float a) { return (float)Math.Cos(a); }
        public static float Frac(float a) { return a - (float)Math.Floor(a); }
        public static float Hyp(float a, float b) { return (float)Math.Sqrt(a * a + b * b); }
        public const float PI = 3.14159265f;
        public static T Pick<T>(params T[] a) { return a[R.Next(a.Length)]; }
    }

    /// <summary>Damped spring: every moving value in the app goes through one, so nothing ever snaps.</summary>
    struct Spring
    {
        public float X, V;
        public Spring(float x) { X = x; V = 0; }
        public void Step(float target, float freq, float damp, float dt)
        {
            V += (freq * freq * (target - X) - 2 * damp * freq * V) * dt;
            X += V * dt;
        }
    }
}
