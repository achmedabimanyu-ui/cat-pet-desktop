using System;
using System.Collections;
using System.Drawing;
using System.Windows.Forms;

namespace CatPet
{
    /// <summary>The cat in the world: position, physics, mouse, moods. Behaviours are small coroutines that yield seconds to wait.</summary>
    class Cat : LayeredWindow
    {
        public readonly Rig Rig = new Rig(); public readonly Bubble Bubble = new Bubble(); public readonly Ball Ball = new Ball();
        public float X, Y, S = 1, UiS = 1; float vx, vy, vyAir; Rectangle area; Screen screen;
        IntPtr perch; Native.RECT perchRect; float perchOff;           // window the cat is sitting on
        readonly Stack routine = new Stack(); float wait;
        bool dragging, pressed, falling, busy, asleep, scripted; Point pressAt; float dragV;
        float petHeat, petCool, lookTimer, lookTX, lookTY, mouseStill = 9; Point lastMouse;
        public Action<Kind, bool> Answered; public Action<Point> MenuWanted; public Action Clicked; public Action<string> Heard; public Func<bool> Voicing;
        Reminder pending; bool news; public bool Reminding { get { return pending != null; } }
        public bool Quiet;

        public Cat()
        {
            Cursor = Cursors.Hand; screen = Screen.PrimaryScreen; Measure();
            X = area.Left + area.Width * .72f; Y = area.Bottom; Rig.Sink = 200; Rig.Facing = -1;
            Run(Hello());
        }

        // ------------------------------------------------------------ world

        public void Measure()
        {
            area = screen.WorkingArea; UiS = Native.ScaleAt(new Point(screen.Bounds.Left + 5, screen.Bounds.Top + 5)); S = UiS * Settings.Size; UiS *= .94f;   // text keeps its size when the cat shrinks
            SetCanvas((int)Math.Ceiling(Rig.CW * S) + 1, (int)Math.Ceiling(Rig.CH * S) + 1);
        }
        public void Rescreen() { screen = Screen.FromPoint(new Point((int)X, (int)Y - 5)); Measure(); X = M.Clamp(X, area.Left + 60 * S, area.Right - 60 * S); if (perch == IntPtr.Zero && !dragging) Y = Math.Min(Y, area.Bottom); }

        void Run(IEnumerator r) { routine.Clear(); routine.Push(r); wait = 0; vx = 0; Rig.Tempo = 1; Rig.SinkTarget = 0; asleep = false; scripted = false; if (Rig.Act != Act.None) Rig.Do(Act.None); }

        public void Interrupt(IEnumerator r) { Rig.SetProp(Prop.None); Run(r); }

        void Think(float dt)
        {
            if ((wait -= dt) > 0) return;
            for (int guard = 0; guard < 20; guard++)
            {
                if (routine.Count == 0) { Run(Choose()); }
                var top = (IEnumerator)routine.Peek();
                if (!top.MoveNext()) { if (routine.Count > 0 && routine.Peek() == top) routine.Pop(); continue; }
                if (top.Current is IEnumerator) { routine.Push(top.Current); continue; }
                wait = Convert.ToSingle(top.Current); return;
            }
        }

        public void Tick(float dt, float idle)
        {
            Mouse_(dt, idle);
            if (dragging) DragStep(dt);
            else
            {
                if (!falling) FollowPerch();
                if (news && !falling && !jumping) { news = false; if (pending != null) Interrupt(Deliver()); }
                if (falling) FallStep(dt); else { Think(dt); Pet(dt); }
                X += vx * dt; X = M.Clamp(X, area.Left + 40 * S, area.Right - 40 * S);
            }
            Rig.Speed = falling || dragging ? 0 : Math.Abs(vx) / S;
            Rig.Height = dragging ? 200 : falling || jumping ? Math.Max(0, (area.Bottom - Y) / S) : 0;
            Rig.Step(dt);

            float left = X - Rig.OX * S, top = Y - Rig.OY * S; int ix = (int)Math.Floor(left), iy = (int)Math.Floor(top);
            G.ResetTransform(); G.ResetClip(); G.Clear(Color.Transparent); Rig.Draw(G, S, left - ix, top - iy);   // sub-pixel offset: slow walks glide instead of stepping
            Present(ix, iy, 1);
            Ball.Tick(dt);
            Bubble.Tick(dt, new PointF(X + Rig.HeadX * S * .6f, Y + (Rig.HeadY - 68) * S), 74 * S, area);
        }

        /// <summary>Frames per second the scene deserves right now.</summary>
        public int WantedFps(float idle)
        {
            if (dragging || falling || Math.Abs(vx) > 1 || Ball.Moving || Bubble.NeedsFrames || Rig.Prop != Rig.NextProp || Rig.PropAge < .8f && Rig.Prop != Prop.None) return 60;
            int a = Rig.Activity; if (asleep) return idle > 120 ? 8 : a == 0 ? 10 : 20;
            return a == 2 ? 60 : a == 1 ? 30 : 14;
        }

        // ------------------------------------------------------------ senses

        void Mouse_(float dt, float idle)
        {
            var m = MousePosition; float moved = M.Hyp(m.X - lastMouse.X, m.Y - lastMouse.Y); mouseStill = moved > 2 ? 0 : mouseStill + dt;
            float hx = X + Rig.HeadX * S, hy = Y + Rig.HeadY * S, dx = m.X - hx, dy = m.Y - hy, d = M.Hyp(dx, dy);

            bool near = Math.Abs(dx) < 62 * S && dy > -58 * S && dy < 75 * S;
            petHeat = near && !pressed ? Math.Min(400, petHeat + moved / S) : petHeat; petHeat = Math.Max(0, petHeat - dt * 130);

            if (!scripted)
            {
                if (Ball.Active && Ball.Moving) { Aim(Ball.X - hx, Ball.Y - hy); }
                else if (mouseStill < 2.2f && d < 900 * S) Aim(dx, dy);
                else if ((lookTimer -= dt) < 0) { lookTimer = M.Rnd(1.3f, 4.5f); lookTX = M.Chance(.35f) ? 0 : M.Rnd(-.8f, .8f); lookTY = M.Rnd(-.35f, .4f); }
            }
            Rig.LookX = lookTX; Rig.LookY = lookTY; lastMouse = m;
        }
        void Aim(float dx, float dy) { float d = Math.Max(1, M.Hyp(dx, dy)), k = Math.Min(1, d / (170 * S)); lookTX = dx / d * k; lookTY = dy / d * k; }
        void Look(float x, float y) { scripted = true; lookTX = x; lookTY = y; }

        void Pet(float dt)
        {
            petCool -= dt;
            if (petHeat > 230 && petCool < 0 && !busy) { petCool = 1; Interrupt(Petted()); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            pressed = true; pressAt = MousePosition; Capture = true;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!pressed || dragging) return; var m = MousePosition;
            if (M.Hyp(m.X - pressAt.X, m.Y - pressAt.Y) > 6)
            {
                dragging = true; falling = false; jumping = false; perch = IntPtr.Zero; vx = 0; dragV = 0; Rig.Pose = Poses.Hang; Rig.SetProp(Prop.None); Rig.SinkTarget = 0; Rig.Do(Act.None); routine.Clear(); wait = 0; busy = false; asleep = false; scripted = false;
            }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { if (MenuWanted != null) MenuWanted(MousePosition); return; }
            if (e.Button != MouseButtons.Left || !pressed) return;
            pressed = false; Capture = false;
            if (dragging) Release(); else if (!busy) { if (Clicked != null && pending == null) { Rig.EarFlick(); Rig.Squash(1.8f); Clicked(); } else Interrupt(Poked()); }
        }

        void DragStep(float dt)
        {
            var m = MousePosition;
            if ((MouseButtons & MouseButtons.Left) == 0) { pressed = false; Release(); return; }
            float k = 1 - (float)Math.Exp(-24 * dt), nx = M.Lerp(X, m.X, k), ny = M.Lerp(Y, m.Y + 112 * S, k);
            dragV = M.Lerp(dragV, (nx - X) / dt, .2f); vyAir = M.Lerp(vyAir, (ny - Y) / dt, .2f); X = nx; Y = ny;
            Rig.SwingTarget = M.Clamp(dragV / S * .055f, -48, 48);
            var s = Screen.FromPoint(m); if (s.DeviceName != screen.DeviceName) { screen = s; Measure(); }
        }
        void Release()
        {
            dragging = false; Rig.SwingTarget = 0; area = screen.WorkingArea;
            vx = M.Clamp(dragV, -1500 * S, 1500 * S); vy = M.Clamp(vyAir, -1500 * S, 900 * S); StartFall();
        }
        void StartFall() { falling = true; Rig.Pose = Poses.Fall; Rig.Tempo = 1.3f; }

        void FallStep(float dt)
        {
            float py = Y; vy = Math.Min(vy + 2500 * S * dt, 2400 * S); Y += vy * dt;
            if (X <= area.Left + 41 * S || X >= area.Right - 41 * S) vx = -vx * .4f;
            float floor = area.Bottom; IntPtr w; Native.RECT r;
            if (vy > 0 && Standable(out w, out r) && X > r.L + 30 * S && X < r.R - 30 * S && py <= r.T + 2 && Y >= r.T) { SetPerch(w, r); floor = r.T; }
            if (Y < floor) return;
            Y = floor; falling = false; float hit = vy; vy = 0; vx = 0; Rig.Squash(M.Clamp(hit / S / 260, 1, 5.5f)); Rig.Tempo = 1; Dust();
            Run(Landed(hit / S));
        }
        void Dust() { for (int i = 0; i < 4; i++) Rig.Emit(Fx.Dust, M.Rnd(-40, 40), -4); }

        // ------------------------------------------------------------ windows as furniture

        /// <summary>The window in use, if there is room for a cat on its top edge.</summary>
        bool Standable(out IntPtr h, out Native.RECT r)
        {
            h = Native.GetForegroundWindow(); r = new Native.RECT();
            if (h == IntPtr.Zero || h == Handle || h == Bubble.Handle || Native.IsZoomed(h) || Native.IsIconic(h) || !Native.IsWindowVisible(h) || !Native.Frame(h, out r)) return false;
            string c = Native.ClassOf(h); if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c.StartsWith("Windows.UI") || c.StartsWith("XamlExplorer")) return false;
            return r.Width > 260 * S && r.T > area.Top + 172 * S && r.T < area.Bottom - 60 * S && r.R > area.Left + 120 * S && r.L < area.Right - 120 * S;
        }
        void SetPerch(IntPtr h, Native.RECT r) { perch = h; perchRect = r; perchOff = X - r.L; }
        void FollowPerch()
        {
            if (perch == IntPtr.Zero) { if (Math.Abs(Y - area.Bottom) > 1 && !jumping) { if (Y < area.Bottom) { vy = 0; StartFall(); } else Y = area.Bottom; } return; }
            if (jumping) return;
            Native.RECT r; bool ok = Native.IsWindowVisible(perch) && !Native.IsIconic(perch) && !Native.IsZoomed(perch) && Native.Frame(perch, out r);
            if (!ok) { LosePerch(); return; }
            Native.Frame(perch, out r);
            if (r.L != perchRect.L || r.T != perchRect.T) { X += r.L - perchRect.L; Y = r.T; Rig.SwingTarget = 0; }
            perchRect = r;
            var fg = Native.GetForegroundWindow(); Native.RECT fr;
            bool covered = fg != perch && fg != Handle && fg != IntPtr.Zero && Native.Frame(fg, out fr) && Native.ClassOf(fg) != "Progman" && fr.L < X && fr.R > X && fr.T < r.T + 10 && fr.B > r.T;
            if (covered || X < r.L + 8 || X > r.R - 8 || r.T < area.Top + 60 * S || r.T > area.Bottom - 10) LosePerch();
        }
        void LosePerch() { perch = IntPtr.Zero; vy = 0; routine.Clear(); wait = 0; busy = false; Rig.SetProp(Prop.None); Rig.Do(Act.None); StartFall(); }

        // ------------------------------------------------------------ movement

        IEnumerator Walk(float tx, float speed)
        {
            float lo = area.Left + 90 * S, hi = area.Right - 90 * S; if (perch != IntPtr.Zero) { lo = Math.Max(lo, perchRect.L + 45 * S); hi = Math.Min(hi, perchRect.R - 45 * S); }
            tx = M.Clamp(tx, lo, Math.Max(lo, hi)); int dir = Math.Sign(tx - X); if (Math.Abs(tx - X) < 6 * S) yield break;
            Rig.Pose = Poses.Stand; if (Rig.Facing != dir) { Rig.Facing = dir; Rig.Blink(false); yield return .16f; }
            float last = 0; var sw = System.Diagnostics.Stopwatch.StartNew();
            while ((tx - X) * dir > 0)
            {
                float now = (float)sw.Elapsed.TotalSeconds, dt = Math.Min(.05f, now - last); last = now;
                float left = Math.Abs(tx - X) / S, v = Math.Min(speed, 16 + left * 2.6f) * S * dir;    // ease out into the stop
                vx += (v - vx) * (1 - (float)Math.Exp(-6 * dt)); yield return 0f;
            }
            vx = 0;
        }

        bool jumping;
        IEnumerator Jump(float tx, float ty, IntPtr onto)
        {
            jumping = true; busy = true; Rig.Facing = tx > X ? 1 : -1; Rig.Pose = Poses.Crouch; Rig.Do(Act.Wiggle); Look(Math.Sign(tx - X) * .6f, ty < Y ? -.8f : .5f); yield return .75f;
            Rig.Do(Act.None); Rig.Squash(-2.4f); Rig.Pose = Poses.Air; Rig.Tempo = 1.7f; Dust();
            float sx = X, sy = Y, rise = Math.Max(0, sy - ty) + 46 * S, drop = Math.Max(0, ty - (sy - rise)), g = 2600 * S, up = (float)Math.Sqrt(2 * rise / g), T = up + (float)Math.Sqrt(2 * drop / g), v0 = g * up;
            var sw = System.Diagnostics.Stopwatch.StartNew(); float t = 0;
            while ((t = (float)sw.Elapsed.TotalSeconds) < T)
            {
                Native.RECT r; if (onto != IntPtr.Zero && Native.Frame(onto, out r) && t > up) ty = r.T;
                X = M.Lerp(sx, tx, t / T); Y = sy - v0 * t + g * t * t / 2; if (t > up) Y = Math.Min(Y, ty); if (t > T * .62f) Rig.Pose = Poses.Fall; yield return 0f;
            }
            X = tx; Y = ty; jumping = false; busy = false; scripted = false; Rig.Tempo = 1; Native.RECT fr;
            if (onto != IntPtr.Zero && Native.Frame(onto, out fr)) { Y = fr.T; SetPerch(onto, fr); } else perch = IntPtr.Zero;
            Rig.Pose = Poses.Crouch; Rig.Squash(3.4f); Dust(); yield return .22f; Rig.Pose = Poses.Stand; yield return .25f;
        }

        // ------------------------------------------------------------ moods

        IEnumerator Hello()
        {
            Rig.Pose = Poses.Sit; Rig.SinkTarget = 78; Rig.Emit(Fx.Tick, -64, -70); yield return 1.3f; Rig.Blink(true); yield return .9f; Rig.SinkTarget = 0; yield return .7f;
            Bubble.Say("Halo, aku " + Settings.Name, "Klik aku buat nyuruh-nyuruh. Klik kanan buat menu.", null, null, 6, UiS); yield return 5f;
        }

        IEnumerator Choose()
        {
            busy = false; if (pending != null) return Bubble.Open ? SitAround() : Deliver();   // interrupted halfway: finish the errand
            bool night = DateTime.Now.Hour >= 22 || DateTime.Now.Hour < 6; float r = M.Rnd(0, night ? 13 : 15.4f);
            if (perch != IntPtr.Zero && M.Chance(.22f)) return HopDown();
            if ((r -= 2.4f) < 0) return SitAround();
            if ((r -= 2.6f) < 0) return LoafAround();
            if ((r -= night ? 4f : 2.4f) < 0) return Nap(M.Rnd(35, 100));
            if ((r -= 2.3f) < 0) return Stroll();
            if ((r -= 1.2f) < 0) return Groom();
            if ((r -= .9f) < 0) return Stretch();
            if ((r -= .5f) < 0) return ScratchEar();
            if ((r -= .8f) < 0) return RollOver();
            if ((r -= .7f) < 0) return Cuddle();
            if (perch != IntPtr.Zero) return LoafAround();
            if ((r -= .7f) < 0) return BoxTime();
            if ((r -= .5f) < 0) return HouseTime();
            if ((r -= .5f) < 0) return Dinner();
            if (Quiet) return Nap(60);
            if ((r -= .8f) < 0) return PlayBall();
            return HopOntoWindow();
        }

        IEnumerator SitAround()
        {
            Rig.Pose = Poses.Sit; float n = M.Rnd(2, 5);
            for (int i = 0; i < n; i++) { yield return M.Rnd(1.6f, 4); if (M.Chance(.3f)) Rig.Blink(true); else if (M.Chance(.3f)) Rig.EarFlick(); if (M.Chance(.12f)) { Rig.Do(Act.Yawn); yield return 2.3f; } }
        }
        IEnumerator LoafAround() { Rig.Pose = Poses.Loaf; for (int i = 0; i < 4; i++) { yield return M.Rnd(3, 8); Rig.Blink(true); } if (M.Chance(.45f)) yield return Nap(M.Rnd(30, 80)); }
        IEnumerator Nap(float secs)
        {
            Rig.Pose = Poses.Loaf; yield return 1.2f; Rig.Do(Act.Yawn); yield return 2.4f; Rig.Blink(true); yield return 1f;
            Rig.Pose = Poses.Sleep; Rig.Tempo = .45f; yield return 1.6f; Rig.Tempo = 1; asleep = true;
            for (float t = 0; t < secs; t += 3.2f) { Rig.Emit(Fx.Zzz, Rig.HeadX + 34 * Rig.Facing, -78); if (M.Chance(.12f)) Rig.EarFlick(); yield return 3.2f; }
            yield return Wake();
        }
        IEnumerator Wake() { asleep = false; Rig.Pose = Poses.Loaf; Rig.Tempo = .7f; yield return 1.1f; Rig.Tempo = 1; Rig.Blink(true); yield return .7f; yield return Stretch(); }
        IEnumerator Stroll()
        {
            float span = area.Width * M.Rnd(.12f, .45f); float tx = X + (M.Chance(.5f) ? span : -span); if (tx < area.Left + 100 * S || tx > area.Right - 100 * S) tx = X - (tx - X);
            yield return Walk(tx, M.Rnd(48, 66)); yield return .3f; if (M.Chance(.6f)) yield return SitAround(); else yield return LoafAround();
        }
        IEnumerator Groom() { Rig.Pose = Poses.Sit; yield return .8f; Look(0, .4f); Rig.Do(Act.Groom); yield return M.Rnd(7, 13); Rig.Do(Act.None); scripted = false; yield return 1.5f; }
        IEnumerator Stretch() { Rig.Pose = Poses.Stand; yield return .5f; Rig.Tempo = .55f; Rig.Pose = Poses.Bow; yield return .7f; Rig.Do(Act.Yawn); yield return 2.2f; Rig.Tempo = .8f; Rig.Pose = Poses.Stand; yield return .8f; Rig.Tempo = 1; Rig.Pose = Poses.Sit; yield return 1.5f; }
        IEnumerator ScratchEar() { Rig.Pose = Poses.Sit; yield return .8f; Rig.Do(Act.Scratch); yield return 1.9f; Rig.Do(Act.None); Rig.EarFlick(); yield return 1.8f; }
        IEnumerator RollOver()
        {
            Rig.Pose = Poses.Loaf; yield return .7f; Rig.Pose = Poses.Back; Rig.Tempo = .75f; yield return .9f; Rig.Tempo = 1; Rig.SetProp(Prop.Toy); Look(-.3f * Rig.Facing, -.9f); Rig.Do(Act.Toy); yield return M.Rnd(7, 12);
            Rig.SetProp(Prop.None); Rig.Do(Act.None); yield return 1.2f; scripted = false; Rig.Tempo = .8f; Rig.Pose = Poses.Loaf; yield return 1.2f; Rig.Tempo = 1; yield return LoafAround();
        }
        IEnumerator Cuddle() { Rig.Pose = Poses.Hug; Rig.SetProp(Prop.Fish); yield return .7f; Rig.Do(Act.Purr); for (int i = 0; i < 5; i++) { yield return 1.9f; if (i % 2 == 0) Rig.Emit(Fx.Heart, M.Rnd(-40, 40), -165); } Rig.Do(Act.None); Rig.SetProp(Prop.None); Rig.Pose = Poses.Sit; yield return 1.5f; }
        IEnumerator BoxTime()
        {
            Rig.Pose = Poses.Loaf; yield return .4f; Rig.Pose = Poses.BoxHide; yield return .25f; Rig.SetProp(Prop.Box); yield return 1.6f;
            for (int i = 0; i < 3; i++)
            {
                Rig.Pose = Poses.Box; if (i == 0) Rig.Emit(Fx.Tick, -72, -128); yield return .5f; Look(-.9f, 0); yield return 1.4f; Look(.9f, 0); yield return 1.4f; scripted = false; yield return M.Rnd(2, 5); Rig.Blink(true); yield return .8f;
                if (i < 2) { Rig.Pose = Poses.BoxHide; yield return M.Rnd(1.4f, 3); }
            }
            Rig.SetProp(Prop.None); yield return .25f; Rig.Pose = Poses.Sit; yield return 1.5f;
        }
        IEnumerator HouseTime()
        {
            Rig.Pose = Poses.Loaf; Rig.SetProp(Prop.House); yield return M.Rnd(4, 7); Rig.Blink(true); yield return 1; Rig.Pose = Poses.Sleep; Rig.Tempo = .5f; yield return 1.5f; Rig.Tempo = 1; asleep = true;
            for (int i = 0; i < 14; i++) { Rig.Emit(Fx.Zzz, Rig.HeadX + 34 * Rig.Facing, -78); yield return 3.2f; } asleep = false; Rig.Pose = Poses.Loaf; yield return 1.5f; Rig.SetProp(Prop.None); yield return .6f; yield return Stretch();
        }
        IEnumerator Dinner()
        {
            Rig.Pose = Poses.Stand; Rig.SetProp(Prop.Bowl); yield return .8f; Rig.Pose = Poses.Eat; yield return .5f; Look(.5f * Rig.Facing, .8f); Rig.Do(Act.Eat); yield return 9.5f; Rig.Do(Act.None); scripted = false; Rig.Pose = Poses.Sit; yield return .7f; Rig.SetProp(Prop.None);
            Rig.Do(Act.Purr); Rig.Emit(Fx.Heart, 30, -160); yield return 2.2f; Rig.Do(Act.None); yield return Groom();
        }
        IEnumerator PlayBall()
        {
            if (perch != IntPtr.Zero) yield return HopDown();
            int side = X > area.Left + area.Width / 2f ? -1 : 1;
            if (!Ball.Active) Ball.Drop(X + side * 230 * S, area.Bottom - 260 * S, side * 60 * S, S, area);
            for (int round = 0; round < 7 && Ball.Active; round++)
            {
                Rig.Pose = Poses.Crouch; Rig.Facing = Ball.X > X ? 1 : -1; Rig.Do(Act.Wiggle); yield return M.Rnd(.7f, 1.3f); Rig.Do(Act.None);
                float give = 0;
                while (Ball.Active && Math.Abs(Ball.X - X) > 62 * S && give < 7)
                {   // chase: re-aim every frame, brake close to the ball
                    int d = Ball.X > X ? 1 : -1; Rig.Facing = d; Rig.Pose = Poses.Stand; float left = (Math.Abs(Ball.X - X) / S) - 50, v = Math.Min(270, 30 + left * 2.4f) * S * d; vx += (v - vx) * .11f; give += 1 / 60f; yield return 0f;
                }
                vx = 0; if (!Ball.Active || Ball.Held) { Rig.Pose = Poses.Sit; yield return 1.2f; continue; }
                Rig.Pose = Poses.Crouch; yield return .22f; Rig.Do(Act.Bat); yield return .17f;
                if (Math.Abs(Ball.X - X) < 100 * S) { int d = Rig.Facing; if (Ball.X < area.Left + 160 * S) d = 1; if (Ball.X > area.Right - 160 * S) d = -1; Ball.VX = d * M.Rnd(330, 780) * S; Ball.VY = -M.Rnd(60, 420) * S; }
                yield return .5f;
            }
            Rig.Pose = Poses.Sit; yield return 1.4f; Ball.Remove(); Rig.Do(Act.Yawn); yield return 2.5f; yield return LoafAround();
        }
        IEnumerator HopOntoWindow()
        {
            IntPtr h; Native.RECT r; if (!Standable(out h, out r)) { yield return Stroll(); yield break; }
            yield return GoOnto(h, r, 66); yield return M.Chance(.5f) ? LoafAround() : SitAround();
        }
        IEnumerator GoOnto(IntPtr h, Native.RECT r, float speed)
        {
            float lo = Math.Max(r.L, area.Left) + 100 * S, hi = Math.Min(r.R, area.Right) - 100 * S; float tx = hi > lo ? M.Clamp(X, lo, hi) : (r.L + r.R) / 2f; int side = tx > area.Left + area.Width / 2f ? -1 : 1;
            yield return Walk(tx + side * 90 * S, speed); IntPtr h2; if (!Standable(out h2, out r) || h2 != h) yield break;
            yield return Jump(M.Clamp(tx, r.L + 50 * S, r.R - 50 * S), r.T, h);
        }
        IEnumerator HopDown() { if (perch == IntPtr.Zero) yield break; int d = X > area.Left + area.Width / 2f ? -1 : 1; yield return Jump(M.Clamp(X + d * 120 * S, area.Left + 90 * S, area.Right - 90 * S), area.Bottom, IntPtr.Zero); }

        IEnumerator Petted()
        {
            if (Rig.Pose != Poses.Loaf && Rig.Pose != Poses.Sleep) Rig.Pose = Poses.Sit; else Rig.Pose = Poses.Loaf;
            Rig.Do(Act.Purr); float cold = 0; int n = 0;
            while (cold < 1.3f) { if (n++ % 2 == 0) Rig.Emit(Fx.Heart, Rig.HeadX + M.Rnd(-34, 34), Rig.HeadY - 52); cold = petHeat > 40 ? 0 : cold + .4f; yield return .4f; }
            Rig.Do(Act.None); Rig.Blink(true); petCool = 1.5f; yield return 2f;
        }
        IEnumerator Poked()
        {
            Rig.EarFlick(); Rig.Squash(1.8f); if (Rig.Pose == Poses.Sleep || Rig.Pose == Poses.Back) Rig.Pose = Poses.Loaf; else if (Rig.Pose != Poses.Loaf) Rig.Pose = Poses.Sit;
            Rig.Emit(Fx.Tick, Rig.HeadX - 60, Rig.HeadY - 36); if (pending == null) Bubble.Say(M.Pick("Apa?", "Miaw.", "Hmm.", "Lagi sibuk rebahan.", "Elus dong, jangan dicolek.", "Lima menit lagi."), null, null, null, 2.4f, UiS); yield return 2.8f;
        }
        IEnumerator Landed(float speed)
        {
            Rig.Pose = Poses.Crouch; yield return .35f; Rig.Pose = Poses.Sit; yield return .5f;
            if (speed > 1300) { Look(0, 0); Rig.Emit(Fx.Spark, -50, -165); Rig.Emit(Fx.Spark, 48, -172); yield return 1f; scripted = false; }
            if (M.Chance(.6f)) yield return Groom(); else yield return SitAround();
        }

        // ------------------------------------------------------------ reminders

        public void Remind(Reminder r)
        {
            if (dragging) { Release(); }
            pending = r; news = true; if (Ball.Active) Ball.Remove(); Bubble.Shut();
        }

        /// <summary>Come to the window in use: on its title bar if there is room, otherwise pop up along the bottom of it.</summary>
        IEnumerator Deliver()
        {
            var r = pending; if (r == null) yield break; bool water = r.Kind == Kind.Water; Rig.EarFlick();
            IntPtr h = Native.GetForegroundWindow(); Native.RECT w; bool has = h != IntPtr.Zero && h != Handle && Native.ClassOf(h) != "Progman" && Native.Frame(h, out w); if (has) Native.Frame(h, out w); else w = new Native.RECT { L = area.Left, R = area.Right, T = area.Top, B = area.Bottom };
            var target = Screen.FromPoint(new Point((w.L + w.R) / 2, M_(w))); bool otherScreen = target.DeviceName != screen.DeviceName; float tx = w.L + w.Width * .68f; IntPtr hs; Native.RECT rs;

            if (!otherScreen && perch != IntPtr.Zero && perch == h) { }
            else if (otherScreen || perch != IntPtr.Zero || Math.Abs(tx - X) > 900 * S)
            {   // too far to walk: duck below the edge and pop up where you are looking
                if (perch != IntPtr.Zero) { yield return HopDown(); }
                Rig.SinkTarget = 205; yield return .55f; if (otherScreen) { screen = target; Measure(); }
                X = M.Clamp(tx, area.Left + 130 * S, area.Right - 130 * S); Y = area.Bottom; Rig.Facing = X > (w.L + w.R) / 2f ? -1 : 1; Rig.Pose = Poses.Sit;
                Rig.SinkTarget = 82; Look(0, -.3f); yield return .5f; Rig.Emit(Fx.Tick, -66, -78); yield return 1f; Rig.SinkTarget = 0; scripted = false; yield return .5f;
            }
            else { if (water) Rig.SetProp(Prop.Bag); Rig.Pose = Poses.Stand; yield return .4f; yield return Walk(tx, 105); }
            if (perch == IntPtr.Zero && Standable(out hs, out rs)) { if (water) Rig.SetProp(Prop.Bag); yield return GoOnto(hs, rs, 120); }

            float mid = perch != IntPtr.Zero ? (perchRect.L + perchRect.R) / 2f : area.Left + area.Width / 2f; Rig.Facing = X > mid ? -1 : 1;
            Rig.Pose = r.Kind == Kind.Night ? Poses.Loaf : Poses.Sit; if (water) { Rig.SetProp(Prop.Glass); Rig.Squash(1); } else Rig.SetProp(Prop.None); yield return .45f;
            Bubble.Say(r.Title, r.Body, r.Ok, "Nanti", 45, UiS, r.Icon); if (Heard != null) Heard(r.Title + ". " + r.Body); Bubble.Answer = Reply; Rig.Emit(Fx.Tick, Rig.HeadX - 62, Rig.HeadY - 34);
            for (int i = 0; ; i++)
            {
                yield return M.Rnd(2.4f, 4);
                if (r.Kind == Kind.Night || i % 4 == 3) { Rig.Do(Act.Yawn); yield return 2.2f; } else if (r.Kind == Kind.Rest && i % 3 == 1) yield return Stretch(); else if (water && i % 3 == 1) { Look(Rig.Facing, .7f); yield return 1.2f; scripted = false; } else { Rig.EarFlick(); Rig.Emit(Fx.Tick, Rig.HeadX - 62, Rig.HeadY - 34); }
            }
        }
        static int M_(Native.RECT r) { return (r.T + r.B) / 2; }

        void Reply(int a)
        {
            var r = pending; if (r == null) return; pending = null; if (Answered != null) Answered(r.Kind, a == 0); if (falling || dragging) return;
            var keep = Rig.Prop; Interrupt(a != 0 ? Sulk() : r.Kind == Kind.Eyes ? EyeBreak() : r.Kind == Kind.Water ? Cheers() : r.Kind == Kind.Night ? Nap(60) : r.Kind == Kind.Event ? Proud() : Relax()); if (keep == Prop.Glass && a == 0) Rig.SetProp(Prop.Glass);
        }
        IEnumerator Sulk() { Rig.Pose = Poses.Sit; Look(-Rig.Facing * .9f, -.2f); yield return .6f; Rig.Facing = -Rig.Facing; Bubble.Say(M.Pick("Ya udah.", "Nanti aku balik lagi.", "Hmph."), null, null, null, 2.6f, UiS); yield return 2.4f; scripted = false; yield return LoafAround(); }
        IEnumerator Cheers()
        {
            int n = Settings.AddGlass(); Rig.Pose = Poses.Sit; Rig.Do(Act.Purr); Bubble.Say("Gelas ke-" + n + " hari ini", n >= 8 ? "Target tercapai. Bangga aku." : M.Pick("Mantap. Lanjut kerja sana.", "Pinter.", "Badanmu bilang makasih."), null, null, 4.5f, UiS, "water", n);
            for (int i = 0; i < 4; i++) { Rig.Emit(Fx.Heart, Rig.HeadX + M.Rnd(-36, 36), Rig.HeadY - 50); Rig.Emit(Fx.Drop, 76 * Rig.Facing, -56); yield return .55f; } Rig.SetProp(Prop.None); yield return 1.2f; Rig.Do(Act.None); yield return 1.5f;
        }
        IEnumerator EyeBreak()
        {
            Rig.Pose = Poses.Sit; Look(.9f * Rig.Facing, -.5f); Bubble.Say("Lihat yang jauh", "Biar otot matanya lemas.", null, null, 30, UiS, "eyes");
            for (int i = 20; i > 0; i--) { Bubble.Count(i / 20f, i.ToString()); if (i % 5 == 0) Rig.Blink(true); yield return 1f; }
            Rig.Do(Act.Purr); Bubble.Say("Segar lagi, kan?", null, null, null, 3, UiS); Rig.Emit(Fx.Spark, Rig.HeadX - 58, Rig.HeadY - 30); Rig.Emit(Fx.Spark, Rig.HeadX + 60, Rig.HeadY - 44); yield return 2.6f; Rig.Do(Act.None); scripted = false;
        }
        IEnumerator Proud() { Rig.Pose = Poses.Sit; Rig.Do(Act.Purr); for (int i = 0; i < 3; i++) { Rig.Emit(Fx.Heart, Rig.HeadX + M.Rnd(-36, 36), Rig.HeadY - 50); yield return .5f; } Rig.Do(Act.None); yield return 1.5f; }
        IEnumerator Relax() { Bubble.Say("Aku ikutan", "Balik lagi kalau udah enakan.", null, null, 5, UiS, "rest"); yield return Stretch(); yield return Nap(60); }

        // ------------------------------------------------------------ requests from the menu

        public void Request(string what)
        {
            if (dragging || falling || jumping || pending != null) return;
            switch (what)
            {
                case "ball": Interrupt(PlayBall()); break; case "food": Interrupt(Dinner()); break; case "nap": Interrupt(Nap(90)); break; case "box": Interrupt(BoxTime()); break; case "house": Interrupt(HouseTime()); break;
                case "fish": Interrupt(Cuddle()); break; case "roll": Interrupt(RollOver()); break; case "groom": Interrupt(Groom()); break; case "stretch": Interrupt(Stretch()); break; case "scratch": Interrupt(ScratchEar()); break; case "window": Interrupt(HopOntoWindow()); break; case "walk": Interrupt(Stroll()); break;
            }
        }
        /// <summary>Sit and pay attention while the panel is open.</summary>
        public void Attend(Func<bool> open) { if (!falling && !dragging && !jumping && pending == null && !Ball.Active) Interrupt(Listen(open)); }
        IEnumerator Listen(Func<bool> open) { Rig.Pose = Rig.Pose == Poses.Sleep || Rig.Pose == Poses.Loaf ? Poses.Loaf : Poses.Sit; Rig.EarFlick(); while (open()) { if (Voicing != null && Voicing()) { if (Rig.Act != Act.Talk) Rig.Do(Act.Talk); } else if (Rig.Act == Act.Talk) Rig.Do(Act.None); yield return .1f; } if (Rig.Act == Act.Talk) Rig.Do(Act.None); yield return .6f; }
        public Point PanelAnchor { get { return new Point((int)X, (int)(Y + (Rig.HeadY - 66) * S)); } }
        public void UserAway() { if (!asleep && !dragging && !falling && !jumping && pending == null) Interrupt(Nap(100000)); }
        public void UserBack() { if (asleep) Interrupt(Wake()); }
        public void HideAll()
        {
            if (pending != null) { var k = pending.Kind; pending = null; news = false; if (Answered != null) Answered(k, false); Interrupt(SitAround()); }
            Bubble.Shut(); Conceal(); Bubble.Conceal(); Ball.Remove();
        }
    }
}
