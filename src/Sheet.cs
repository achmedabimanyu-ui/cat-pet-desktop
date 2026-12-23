using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace CatPet
{
    /// <summary>Developer tool: renders poses to a PNG so the art can be checked without a desktop.</summary>
    static class Sheet
    {
        class Shot { public string Name; public float[] P; public Act A; public Prop Pr; public float Speed, Time = 1.6f; public int Dir = 1; public float LX, LY; }
        static Shot S(string n, float[] p, Act a, Prop pr, float time, float speed, int dir, float lx, float ly) { return new Shot { Name = n, P = p, A = a, Pr = pr, Time = time, Speed = speed, Dir = dir, LX = lx, LY = ly }; }

        public static void Poses_(string file, bool dark)
        {
            Shot[] a = {
                S("sit", Poses.Sit, Act.None, Prop.None, 1.6f, 0, 1, .2f, 0), S("sit kiri", Poses.Sit, Act.None, Prop.Glass, 1.6f, 0, -1, -.8f, .4f), S("walk", Poses.Stand, Act.None, Prop.None, 1.7f, 62, 1, .5f, 0), S("bag", Poses.Stand, Act.None, Prop.Bag, 2.1f, 62, -1, 0, 0),
                S("run", Poses.Stand, Act.None, Prop.None, 1.75f, 260, 1, .6f, 0), S("loaf", Poses.Loaf, Act.None, Prop.None, 2, 0, 1, 0, 0), S("sleep", Poses.Sleep, Act.None, Prop.None, 2.4f, 0, 1, 0, 0), S("house", Poses.Loaf, Act.None, Prop.House, 2, 0, 1, 0, 0),
                S("bow", Poses.Bow, Act.None, Prop.None, 1.6f, 0, 1, .4f, .3f), S("crouch", Poses.Crouch, Act.Wiggle, Prop.None, 1.6f, 0, 1, .8f, .2f), S("back", Poses.Back, Act.Toy, Prop.Toy, 1.6f, 0, 1, 0, -.9f), S("groom", Poses.Sit, Act.Groom, Prop.None, 1.7f, 0, 1, 0, .4f),
                S("eat", Poses.Eat, Act.Eat, Prop.Bowl, 1.3f, 0, 1, .4f, .7f), S("box", Poses.Box, Act.None, Prop.Box, 1.6f, 0, 1, .3f, 0), S("hide", Poses.BoxHide, Act.None, Prop.Box, 1.6f, 0, 1, .3f, 0), S("hug", Poses.Hug, Act.Purr, Prop.Fish, 1.6f, 0, 1, 0, 0),
                S("purr", Poses.Sit, Act.Purr, Prop.None, 1.5f, 0, -1, 0, 0), S("yawn", Poses.Sit, Act.Yawn, Prop.None, 1.1f, 0, 1, 0, 0), S("hang", Poses.Hang, Act.None, Prop.None, 1.4f, 0, 1, 0, .3f), S("air", Poses.Air, Act.None, Prop.None, 1.2f, 0, 1, .5f, 0),
                S("scratch", Poses.Sit, Act.Scratch, Prop.None, 1.5f, 0, 1, 0, 0), S("fall", Poses.Fall, Act.None, Prop.None, 1.2f, 0, -1, 0, .6f), S("turn", Poses.Stand, Act.None, Prop.None, .11f, 0, -1, 0, 0), S("bat", Poses.Sit, Act.Bat, Prop.None, .3f, 0, 1, .7f, .5f) };
            Render(file, a, 4, 1.15f, dark);
        }

        public static void Strip(string file, float[] pose, float speed, Act act, float from, float dt)
        {
            var a = new Shot[12]; for (int i = 0; i < 12; i++) a[i] = S(i.ToString(), pose, act, Prop.None, from + i * dt, speed, 1, .3f, 0);
            Render(file, a, 4, 1, false);
        }

        static void Render(string file, Shot[] a, int cols, float k, bool dark)
        {
            int w = (int)(Rig.CW * k), h = (int)(Rig.CH * k), rows = (a.Length + cols - 1) / cols;
            using (var b = new Bitmap(w * cols, h * rows)) using (var g = Graphics.FromImage(b)) using (var f = new Font("Segoe UI", 11))
            {
                g.Clear(dark ? Color.FromArgb(24, 26, 34) : Color.FromArgb(240, 242, 246)); LayeredWindow.Quality(g);
                for (int i = 0; i < a.Length; i++)
                {
                    var s = a[i]; var r = new Rig(); r.Pose = s.P; for (int j = 0; j < 90 && s.Time > .5f; j++) r.Step(1 / 60f);
                    r.Do(s.A); r.SetProp(s.Pr); r.Speed = s.Speed; r.Facing = s.Dir; r.LookX = s.LX; r.LookY = s.LY;
                    for (float x = 0; x < s.Time; x += 1 / 60f) r.Step(1 / 60f);
                    using (var one = new Bitmap(w, h, PixelFormat.Format32bppPArgb)) using (var og = Graphics.FromImage(one))
                    { LayeredWindow.Quality(og); r.Draw(og, k, 0, 0); g.DrawImage(one, i % cols * w, i / cols * h, w, h); }
                    g.DrawString(s.Name, f, dark ? Brushes.White : Brushes.Black, i % cols * w + 6, i / cols * h + 6);
                }
                b.Save(file, ImageFormat.Png);
            }
        }
    }
}
