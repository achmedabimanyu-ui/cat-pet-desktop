using System;
using System.Collections.Generic;

namespace CatPet
{
    /// <summary>Pose channels. Body space: +x is forward, y is up-negative, ground is y = 0.</summary>
    static class Ch
    {
        public const int Cx = 0, Cy = 1, Cr = 2, Hx = 3, Hy = 4, Hr = 5, Mb = 6,        // chest, hip, spine bend
            Dx = 7, Dy = 8, Dr = 9,                                                     // head position, tilt (deg)
            FnX = 10, FnY = 11, FfX = 12, FfY = 13, BnX = 14, BnY = 15, BfX = 16, BfY = 17, // paws: front/back, near/far
            TX = 18, TY = 19, Tb = 20, Tc = 21, TL = 22, TF = 23,                       // tail base, angle, curl, length, in-front
            Open = 24, Ear = 25, Haunch = 26, Chin = 27, Prof = 28, Mouth = 29, Happy = 30, N = 31;
    }

    static class Poses
    {
        static float[] Mk(float cx, float cy, float cr, float hx, float hy, float hr, float mb, float dx, float dy, float dr,
            float fnx, float fny, float ffx, float ffy, float bnx, float bny, float bfx, float bfy,
            float tx, float ty, float tb, float tc, float tl, float tf,
            float open, float ear, float haunch, float chin, float prof)
        {
            return new[] { cx, cy, cr, hx, hy, hr, mb, dx, dy, dr, fnx, fny, ffx, ffy, bnx, bny, bfx, bfy, tx, ty, tb, tc, tl, tf, open, ear, haunch, chin, prof, 0, 0 };
        }
        //                                             chest          hip             bend  head            front paws          back paws             tail                        open ear hau chin prof
        public static readonly float[] Sit     = Mk(8, -74, 23,    -10, -33, 33,  2,   12, -116, 4,    26, -10, 9, -10,    12, -9, -4, -9,     -30, 20, -6, 15, 1, 0,      .52f, 0, 1, 0, .35f);
        public static readonly float[] Stand   = Mk(32, -60, 24,   -34, -59, 23,  3,   54, -88, 2,     36, -10, 25, -10,   -40, -10, -29, -10, -17, -8, 58, 7, 1, 0,      .55f, 0, 0, 0, .6f);
        public static readonly float[] Loaf    = Mk(18, -31, 28,   -20, -31, 31,  -4,  30, -66, 0,     32, -10, 20, -10,   -6, -9, -12, -9,   -22, 14, -80, -15, 1, 1,     .4f, 4, .6f, .7f, .35f);
        public static readonly float[] Sleep   = Mk(16, -27, 26,   -20, -29, 30,  -4,  30, -38, 9,     44, -9, 30, -9,     -4, -9, -12, -9,   -22, 16, -84, -14, 1.1f, 1,  0, 14, .6f, 1, .3f);
        public static readonly float[] Bow     = Mk(26, -31, 24,   -36, -68, 25,  8,   52, -47, -4,    84, -9, 70, -9,     -42, -10, -31, -10, -12, -14, 80, -9, 1, 0,    .5f, 0, 0, .8f, .5f);
        public static readonly float[] Crouch  = Mk(26, -33, 24,   -30, -42, 27,  2,   52, -54, 0,     44, -9, 32, -9,     -26, -10, -16, -10, -20, 0, 6, 8, 1, 0,        .95f, 0, .5f, .7f, .6f);
        public static readonly float[] Back    = Mk(14, -27, 25,   -30, -27, 28,  5,   54, -48, 40,    28, -90, 10, -84,    -48, -76, -30, -80, -22, 14, -8, 6, .9f, 0,    .85f, 6, 0, .5f, .1f);
        public static readonly float[] Air     = Mk(28, -70, 23,   -32, -58, 23,  -2,  54, -92, -8,    66, -58, 56, -50,   -62, -28, -52, -22, -17, -6, 10, 3, 1, 0,      .95f, -4, 0, 0, .7f);
        public static readonly float[] Fall    = Mk(26, -62, 23,   -30, -66, 23,  -6,  46, -94, 0,     48, -24, 34, -20,   -50, -26, -36, -22, -16, -10, 80, 4, 1, 0,     1, -6, 0, 0, .55f);
        public static readonly float[] Hang    = Mk(2, -92, 23,    -3, -46, 27,  0,   2, -130, 0,     20, -62, -10, -58,  14, -10, -14, -8,  -14, 16, -50, 17, .9f, 0,     1, 10, 0, 0, .1f);
        public static readonly float[] Eat     = Mk(26, -46, 24,   -30, -38, 29,  -2,  50, -66, 10,    34, -10, 22, -10,   -12, -9, -24, -9,  -24, 14, -6, 12, 1, 0,       .35f, 2, .9f, .5f, .6f);
        public static readonly float[] Box     = Mk(0, -56, 24,    -2, -36, 28,  0,   0, -98, 0,      24, -78, -26, -78,  8, -9, -8, -9,     0, 0, 90, 0, .05f, 0,        .5f, 0, 0, 0, 0);
        public static readonly float[] BoxHide = Mk(0, -40, 22,    -2, -34, 28,  0,   0, -46, 0,      14, -50, -14, -50,  8, -9, -8, -9,     0, 0, 90, 0, .05f, 0,        .8f, 0, 0, 0, 0);
        public static readonly float[] Hug     = Mk(4, -72, 23,    -10, -33, 33,  2,   8, -114, 9,     36, -70, 26, -40,   26, -10, 12, -9,   -30, 20, -40, 20, 1, 0,      .1f, 4, 1, .4f, .2f);
    }

    enum Act { None, Groom, Eat, Wiggle, Toy, Bat, Yawn, Purr, Scratch, Knead, Talk }
    enum Prop { None, Box, Bowl, Fish, Glass, House, Bag, Toy }
    enum Fx { Heart, Zzz, Spark, Tick, Dust, Drop }

    class Particle { public Fx Kind; public float X, Y, VX, VY, T, Life, Size, Rot; }

    /// <summary>
    /// One procedural skeleton for everything. Poses are only targets; springs carry the body between them,
    /// so any action can blend into any other at any moment without a cut.
    /// </summary>
    partial class Rig
    {
        public const int TailN = 9;
        readonly Spring[] ch = new Spring[Ch.N];
        readonly float[] tgt = new float[Ch.N];
        public float[] Pose = Poses.Sit;
        public Act Act; public float ActT; public float Tempo = 1;

        public int Facing = 1;
        Spring face = new Spring(1), yaw, pitch, lookX, lookY, squash = new Spring(1), swing, earL, earR, gaitW, runW, propS, sink;
        readonly Spring[] tail = new Spring[TailN];
        public float LookX, LookY;           // where the cat wants to look, -1..1
        public float Speed;                  // forward ground speed, body units/s
        public float SwingTarget, SinkTarget, Height;   // Height: body units above whatever is below, for the contact shadow
        public Prop Prop, NextProp; public float PropAge;
        public readonly List<Particle> Fxs = new List<Particle>();

        float t, phase, blink = -1, nextBlink = 2, nextEar = 3, nextFlick = 4, flick;
        bool slowBlink;

        public Rig()
        {
            for (int i = 0; i < Ch.N; i++) ch[i].X = Pose[i];
            for (int i = 0; i < TailN; i++) tail[i].X = Pose[Ch.Tb] + Pose[Ch.Tc] * i;
        }

        public float Sink { get { return sink.X; } set { sink.X = value; sink.V = 0; } }
        public float HeadX { get { return ch[Ch.Dx].X * face.X; } }
        public float HeadY { get { return ch[Ch.Dy].X + sink.X; } }
        public void Squash(float v) { squash.V -= v; }
        public void Do(Act a) { Act = a; ActT = 0; }
        public void SetProp(Prop p) { NextProp = p; }
        public void Blink(bool slow) { if (blink < 0) { blink = 0; slowBlink = slow; } }
        public void EarFlick() { earL.V += M.Rnd(-260, 260); earR.V += M.Rnd(-260, 260); }

        /// <summary>0 = only breathing, 1 = eyes, blinks, tail, particles, 2 = the body is moving. Sets the frame rate.</summary>
        public int Activity
        {
            get
            {
                float body = Math.Abs(face.V) * 40 + Math.Abs(squash.V) * 60 + Math.Abs(propS.V) * 40 + Math.Abs(sink.V) + Math.Abs(swing.V);
                for (int i = 0; i <= Ch.BfY; i++) if (i != Ch.Dr) body = Math.Max(body, Math.Abs(ch[i].V));
                if (body > 26) return 2;
                bool small = blink >= 0 || Fxs.Count > 0 || Act != Act.None || body > 7 || Math.Abs(lookX.V) + Math.Abs(lookY.V) > .25f || Math.Abs(yaw.V) + Math.Abs(pitch.V) > .2f
                    || Math.Abs(tail[TailN - 1].V) > 9 || Math.Abs(earL.V) + Math.Abs(earR.V) > 12 || Math.Abs(ch[Ch.Open].V) > .3f;
                return small ? 1 : 0;
            }
        }

        public void Emit(Fx k, float x, float y)
        {
            if (Fxs.Count > 24) return;
            var p = new Particle(); p.Kind = k; p.X = x; p.Y = y; p.Life = 1.5f; p.Size = M.Rnd(.8f, 1.15f);
            switch (k)
            {
                case Fx.Heart: p.VX = M.Rnd(-14, 14); p.VY = M.Rnd(-46, -32); break;
                case Fx.Zzz: p.VX = 13; p.VY = -20; p.Life = 2.8f; break;
                case Fx.Spark: p.Life = .9f; p.Rot = M.Rnd(-10, 10); break;
                case Fx.Tick: p.Life = .55f; break;
                case Fx.Dust: p.VX = M.Rnd(-40, 40); p.VY = M.Rnd(-16, -4); p.Life = .5f; break;
                case Fx.Drop: p.VX = M.Rnd(-20, 20); p.VY = -50; p.Life = .8f; break;
            }
            Fxs.Add(p);
        }

        public void Step(float dt)
        {
            int n = Math.Max(1, (int)Math.Ceiling(dt / .0085f)); float h = dt / n;
            for (int i = 0; i < n; i++) Sub(h);
        }

        void Sub(float dt)
        {
            t += dt; ActT += dt;
            Array.Copy(Pose, tgt, Ch.N);
            Overlay();

            // breathing: slow and deep when asleep
            bool asleep = Pose == Poses.Sleep;
            float br = M.Sin(t * (asleep ? 1.5f : 2.3f));
            tgt[Ch.Cr] += br * (asleep ? 1.6f : .8f); tgt[Ch.Hr] += br * (asleep ? 1.3f : .4f);
            tgt[Ch.Dy] += br * (asleep ? .8f : .9f);

            for (int i = 0; i < Ch.N; i++)
            {
                float f = 11, z = .82f;                                  // body: weighty
                if (i >= Ch.Dx && i <= Ch.Dr) { f = 9.5f; z = .68f; }    // head trails the body and settles late
                else if (i >= Ch.FnX && i <= Ch.BfY) { f = 15; z = .85f; }
                else if (i == Ch.Open || i == Ch.Mouth || i == Ch.Happy) { f = 17; z = 1; }
                else if (i >= Ch.TX && i <= Ch.TF) { f = 8; z = 1; }
                if (Act == Act.Scratch || Act == Act.Eat || Act == Act.Bat || Act == Act.Toy) f *= 1.35f;
                ch[i].Step(tgt[i], f * Tempo, z, dt);
            }

            // turning: points are mirrored smoothly, limbs keep their thickness, so it reads as a real turn
            face.Step(Facing, 12, .9f, dt);
            float prof = ch[Ch.Prof].X;
            yaw.Step(M.Clamp(Facing * prof + LookX * .55f, -1, 1), 9, .85f, dt);
            pitch.Step(M.Clamp(LookY, -1, 1), 9, .85f, dt);
            lookX.Step(LookX, 24, .9f, dt); lookY.Step(LookY, 24, .9f, dt);  // eyes lead, head follows
            squash.Step(1, 17, .42f, dt); squash.X = M.Clamp(squash.X, .7f, 1.25f);
            swing.Step(SwingTarget, 7, .28f, dt);
            sink.Step(SinkTarget, 9, .72f, dt);

            // walk cycle is driven by distance travelled, so planted paws never slide
            float sp = Math.Abs(Speed);
            gaitW.Step(sp > 8 ? 1 : 0, 13, 1, dt); runW.Step(sp > 130 ? 1 : 0, 9, 1, dt);
            phase += sp * dt / Stride;

            // tail: every joint is a softer, later spring than the one before it
            flick = Math.Max(0, flick - dt * 1.4f);
            float rest = M.Smooth(M.Sin(t * .33f) * 2.2f + .3f);               // the tail sways for a while, then rests
            float wagAmp = asleep ? 0 : 9 * rest + flick * 26, wagF = asleep ? .8f : 1.7f;
            for (int i = 0; i < TailN; i++)
            {
                float u = i / (float)(TailN - 1);
                float a = ch[Ch.Tb].X + ch[Ch.Tc].X * i + M.Sin(t * wagF - i * .55f) * wagAmp * u + flick * M.Sin(t * 13 - i * .6f) * 16 * u * u;
                a -= M.Clamp(Speed * .06f, 0, 18) * u;
                a += M.Sin(phase * 2 * M.PI - i * .5f) * 7 * u * gaitW.X;
                tail[i].Step(a, 13 - i * .8f, .55f, dt);
            }

            earL.Step(0, 24, .3f, dt); earR.Step(0, 24, .3f, dt);
            if ((nextEar -= dt) < 0) { nextEar = M.Rnd(2.5f, 8); if (M.Chance(.5f)) earL.V += 420; else earR.V -= 420; }
            if ((nextFlick -= dt) < 0) { nextFlick = M.Rnd(4, 12); flick = 1; }
            if (blink >= 0) { blink += dt * (slowBlink ? 1.6f : 5.5f); if (blink > 1) { blink = -1; if (!slowBlink && M.Chance(.2f)) blink = 0; } }
            else if ((nextBlink -= dt) < 0) { nextBlink = M.Rnd(2, 6.5f); Blink(M.Chance(.25f)); }

            PropAge += dt;
            if (Prop != NextProp) { propS.Step(0, 22, 1, dt); if (propS.X < .04f) { Prop = NextProp; propS = new Spring(0); PropAge = 0; } }
            else propS.Step(Prop == Prop.None ? 0 : 1, 15, .52f, dt);

            for (int i = Fxs.Count - 1; i >= 0; i--)
            {
                var p = Fxs[i]; p.T += dt; p.X += p.VX * dt; p.Y += p.VY * dt;
                if (p.Kind == Fx.Drop) p.VY += 180 * dt; else p.VX *= 1 - dt;
                if (p.T > p.Life) Fxs.RemoveAt(i);
            }
        }

        float Stride { get { return M.Lerp(66, 128, M.Clamp(runW.X, 0, 1)); } }

        /// <summary>Living motion on top of the base pose.</summary>
        void Overlay()
        {
            float a = ActT;
            switch (Act)
            {
                case Act.Groom:
                    {   // lick the paw: long strokes with a pause every few licks
                        float cyc = M.Frac(a / 5.2f), on = cyc < .72f ? 1 : 0, l = M.Sin(a * 6.2f);
                        tgt[Ch.FnX] = 41; tgt[Ch.FnY] = -78 + l * 3 * on; tgt[Ch.Dx] += 5; tgt[Ch.Dy] += 8 + l * 4 * on; tgt[Ch.Dr] = 14 + l * 3 * on;
                        tgt[Ch.Open] = on > 0 ? .08f : .5f; tgt[Ch.Mouth] = on * (.32f + .22f * l); tgt[Ch.Prof] = .6f;
                        break;
                    }
                case Act.Eat:
                    {
                        float cyc = M.Frac(a / 3.4f); float dip = cyc < .55f ? 1 : 0;
                        tgt[Ch.Dy] += dip * 9 + M.Sin(a * 11) * (dip > 0 ? 2.4f : 1.2f); tgt[Ch.Dr] += M.Sin(a * 5.5f) * 2.5f - (1 - dip) * 8;
                        tgt[Ch.Mouth] = dip > 0 ? 0 : .12f + .1f * M.Sin(a * 11); tgt[Ch.Open] = dip > 0 ? .2f : .45f;
                        break;
                    }
                case Act.Wiggle:
                    {   // the hunting wiggle before a pounce
                        float w = M.Sin(a * 17) * M.Smooth(a / .5f);
                        tgt[Ch.Hx] += w * 4.5f; tgt[Ch.Hy] += Math.Abs(w) * -2; tgt[Ch.Tb] += w * 16; break;
                    }
                case Act.Toy:
                    {
                        float s1 = M.Sin(a * 5.1f), s2 = M.Sin(a * 4.3f + 1.3f);
                        tgt[Ch.FnX] += s1 * 9; tgt[Ch.FnY] += s2 * 7; tgt[Ch.FfX] -= s1 * 8; tgt[Ch.FfY] += s1 * 6;
                        tgt[Ch.BnX] += s2 * 7; tgt[Ch.BnY] += M.Sin(a * 3.7f) * 10; tgt[Ch.BfY] -= M.Sin(a * 3.7f) * 9;
                        tgt[Ch.Dr] += s2 * 6; tgt[Ch.Hx] += s1 * 3; tgt[Ch.Cx] -= s1 * 2; break;
                    }
                case Act.Bat:
                    {
                        float p = M.Clamp(a / .42f, 0, 1), k = M.Sin(p * M.PI);
                        tgt[Ch.FnX] += 30 * p; tgt[Ch.FnY] -= 38 * k; tgt[Ch.Dx] += 7 * k; tgt[Ch.Cx] += 5 * k; if (a > .6f) Act = Act.None; break;
                    }
                case Act.Yawn:
                    {
                        float k = M.Smooth(a / .5f) * (1 - M.Smooth((a - 1.5f) / .5f));
                        tgt[Ch.Mouth] = k; tgt[Ch.Open] = M.Lerp(tgt[Ch.Open], 0, k); tgt[Ch.Dr] -= 13 * k; tgt[Ch.Dy] -= 5 * k; tgt[Ch.Ear] += 16 * k;
                        if (a > 2.1f) Act = Act.None; break;
                    }
                case Act.Purr:
                    tgt[Ch.Open] = 0; tgt[Ch.Happy] = 1; tgt[Ch.Dr] += M.Sin(a * 2.4f) * 7; tgt[Ch.Dx] += M.Sin(a * 2.4f) * 3; tgt[Ch.Ear] += 7; break;
                case Act.Scratch:
                    {
                        float s = M.Sin(a * 30);
                        tgt[Ch.BnX] = -34 + s * 5; tgt[Ch.BnY] = -98 + s * 8; tgt[Ch.Dr] = -17 + s * 2; tgt[Ch.Dx] += 1; tgt[Ch.Dy] += 6; tgt[Ch.Open] = .1f; tgt[Ch.Hx] += 2; break;
                    }
                case Act.Talk: { float k = Math.Abs(M.Sin(a * 9.5f) * M.Sin(a * 4.1f + .7f)); tgt[Ch.Mouth] = .08f + k * .5f; tgt[Ch.Dr] += M.Sin(a * 2.3f) * 3; tgt[Ch.Dy] -= k * 1.6f; break; }
                case Act.Knead:
                    {
                        float s = M.Sin(a * 4.2f);
                        tgt[Ch.FnY] -= Math.Max(0, s) * 9; tgt[Ch.FfY] -= Math.Max(0, -s) * 9; tgt[Ch.Cy] += Math.Abs(s) * 2; tgt[Ch.Open] = 0; tgt[Ch.Happy] = 1; break;
                    }
            }
        }

        /// <summary>Paw position for one leg of the walk or run cycle, in body space.</summary>
        static void Paw(float p, float home, float stride, float duty, float lift, out float x, out float y)
        {
            p = M.Frac(p); float reach = stride * duty;
            if (p < duty) { x = home + reach * (.5f - p / duty); y = -10; }
            else { float u = (p - duty) / (1 - duty); x = home + reach * (M.Smooth(u) - .5f); y = -10 - lift * M.Sin(u * M.PI); }
        }
    }
}
