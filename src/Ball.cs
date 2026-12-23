using System;
using System.Drawing;
using System.Windows.Forms;

namespace CatPet
{
    /// <summary>A yarn ball that rolls along the bottom of the screen. It can be grabbed and thrown.</summary>
    class Ball : LayeredWindow
    {
        const float R = 17; public float X, Y, VX, VY, Rot; public bool Active, Held; float s = 1, lastX, lastY, fade; Rectangle area; bool drawn;
        public float Radius { get { return R * s; } }
        public bool Moving { get { return Active && (Held || Math.Abs(VX) > 4 || Math.Abs(VY) > 4 || Y < area.Bottom - Radius - 1 || fade < 1); } }

        public Ball() { Cursor = Cursors.Hand; }
        public void Drop(float x, float y, float vx, float scale, Rectangle a) { s = scale; area = a; X = x; Y = y; VX = vx; VY = 0; Active = true; fade = 0; drawn = false; }
        public void Remove() { Active = false; Held = false; Conceal(); }

        public void Tick(float dt)
        {
            if (!Active) return;
            if (!Moving && drawn) return;
            fade = Math.Min(1, fade + dt * 4);
            float r = Radius, px = X;
            if (Held)
            {
                var m = MousePosition; VX = M.Lerp(VX, (m.X - lastX) / dt, .35f); VY = M.Lerp(VY, (m.Y - lastY) / dt, .35f); X = lastX = m.X; Y = lastY = m.Y;
                if ((MouseButtons & MouseButtons.Left) == 0) { Held = false; VX = M.Clamp(VX, -2200, 2200); VY = M.Clamp(VY, -2200, 2200); }
            }
            else
            {
                VY += 2300 * s * dt; X += VX * dt; Y += VY * dt; float floor = area.Bottom - r;
                if (Y > floor) { Y = floor; VY = VY > 130 * s ? -VY * .52f : 0; VX *= (float)Math.Exp(-1.15f * dt); if (Math.Abs(VX) < 6) VX = 0; }
                if (X < area.Left + r) { X = area.Left + r; VX = Math.Abs(VX) * .65f; } if (X > area.Right - r) { X = area.Right - r; VX = -Math.Abs(VX) * .65f; }
            }
            Rot += (X - px) / r * 57.3f;
            int c = (int)((R + 3) * 2 * s) + 2; SetCanvas(c, c); G.ResetTransform(); G.Clear(Color.Transparent); painter.DrawBall(G, s, Rot, R);
            Present((int)Math.Round(X - (R + 3) * s), (int)Math.Round(Y - (R + 3) * s), fade); drawn = true;
        }
        readonly Rig painter = new Rig();
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Held = true; lastX = MousePosition.X; lastY = MousePosition.Y; VX = VY = 0; } }
    }
}
