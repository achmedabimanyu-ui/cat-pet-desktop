using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Cat Pet Desktop")]
[assembly: AssemblyProduct("Cat Pet Desktop")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace CatPet
{
    static class Program
    {
        static Cat cat; static Reminders rem; static NotifyIcon tray; static CatPanel panel; static Chat chat; static Widget desk; static Ai ai; static Voice voice; static Entry current; static bool quit, hidden, fullscreen, away; static int pauseUntil;

        [STAThread]
        static void Main(string[] a)
        {
            if (a.Length == 2 && a[0] == "--sheet") { Sheet.Poses_(a[1], false); return; }
            if (a.Length == 2 && a[0] == "--icon") { WriteIcon(a[1]); return; }
            bool first; using (var mx = new Mutex(true, "CatPetDesktop", out first))
            {
                if (!first) return;
                Application.EnableVisualStyles(); Settings.Load();
                Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;   // real work always comes first
                rem = new Reminders(); cat = new Cat(); cat.MenuWanted = p => OpenPanel(cat.PanelAnchor, 0);
                cat.Answered = (k, ok) => { if (k == Kind.Event) { var e = current; current = null; if (e == null) return; if (!ok) e.Snooze = DateTime.Now.AddMinutes(10); else if (e.Timer || !early) Agenda.SetDone(e, DateTime.Now, true); } else if (!ok) rem.Snooze(k, 10); };
                Agenda.Load(); Apps.Refresh(); ai = new Ai(); voice = new Voice(); desk = new Widget { Compose = Talk };
                var help = new Helper { Ai = ai, Pet = cat.Request, Key = MediaKey, Lock = () => Native.LockWorkStation(), Drink = Settings.AddGlass, Widget = () => desk.On = !desk.On }; ai.Pet = t => { trick = t; }; help.Pet = t => { trick = t; };
                chat = new Chat { Helper = help, Voice = voice, Ai = ai, HotKey = () => { if (chat.Open) chat.Shut(); else Talk(null); }, Spoke = voice.Say }; chat.StartHotKey(); cat.Clicked = () => { if (chat.Open) chat.Shut(); else Talk(null); }; cat.Heard = voice.Say; cat.Voicing = () => voice.Speaking;
                cat.Quiet = Settings.Int("quiet", 0) == 1;
                panel = new CatPanel { Desk = desk, Talk = () => Talk(null), Cat = cat, Rem = rem, Hidden = () => hidden, Paused = () => Paused, ToggleHidden = Toggle, Quit = () => quit = true, TogglePause = () => pauseUntil = Paused ? 0 : unchecked(Environment.TickCount + 3600000) | 1 };
                var hicon = Rig.HeadIcon(32).GetHicon(); tray = new NotifyIcon { Icon = Icon.FromHandle(hicon), Text = "Cat Pet", Visible = true };
                tray.MouseUp += (s, e) => OpenPanel(Control.MousePosition, 0);
                Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (s, e) => { cat.Rescreen(); desk.Place(); };
                string demo = a.Length == 2 && a[0] == "--do" ? a[1] : null;
                Loop(demo);
                tray.Visible = false; tray.Dispose(); Native.DestroyIcon(hicon);
            }
        }

        /// <summary>
        /// Own loop instead of a timer: in step with the monitor while something moves, slow while the cat rests,
        /// and asleep in the kernel when hidden.
        /// </summary>
        static void Loop(string demo)
        {
            demoWanted = demo;
            while (!quit)
            {
                Application.DoEvents(); if (quit) break;
                double now = Frame();
                if ((hidden || fullscreen) && !panel.Open && !chat.Open) { Native.MsgWaitForMultipleObjectsEx(0, IntPtr.Zero, 500, 0x4FF, 4); continue; }
                int fps = hidden || fullscreen ? 30 : cat.WantedFps(idle); if (panel.Open) fps = panel.NeedsFrames ? 60 : Math.Max(fps, 30); if (chat.Open) fps = chat.NeedsFrames ? 60 : Math.Max(fps, 30); if (desk.NeedsFrames) fps = Math.Max(fps, 30);
                if (fps >= 60) { Vsync(sw, now, 1 / 75.0); }
                else { double left = 1.0 / fps - (sw.Elapsed.TotalSeconds - now); if (left > .001) Native.MsgWaitForMultipleObjectsEx(0, IntPtr.Zero, (uint)(left * 1000), 0x4FF, 4); }
            }
        }
        static readonly Stopwatch sw = Stopwatch.StartNew(); static double last, second; static float idle; static string demoWanted;
        static double Frame()
        {
            double now = sw.Elapsed.TotalSeconds; float dt = (float)Math.Min(.1, Math.Max(.0005, now - last)); last = now;
            if (now - second >= .5) { float d = (float)Math.Min(2, now - second); second = now; idle = Native.IdleSeconds(); Slow(d, idle); if (demoWanted != null && now > 4) { var d2 = demoWanted; demoWanted = null; Demo(d2); } }
            if (!hidden && !fullscreen) cat.Tick(dt, idle);
            panel.Tick(dt); ai.Pump(); voice.Tick(dt); chat.Tick(dt); if (!fullscreen) desk.Tick(dt);
            if (trick != null && !chat.Thinking) { var t = trick; trick = null; if (!hidden) cat.Request(t); }
            return now;
        }
        static void Vsync(Stopwatch sw, double start, double min)
        {   // on fast monitors skip refreshes so we never draw more than ~75 fps; if DWM does not block, sleep instead
            for (int i = 0; i < 4; i++) { double t = sw.Elapsed.TotalSeconds; bool ok = Native.DwmFlush() == 0; if (!ok || sw.Elapsed.TotalSeconds - t < .0002) Thread.Sleep(8); if (sw.Elapsed.TotalSeconds - start >= min * .9) return; }
        }

        static int topTick;
        static void Slow(float dt, float idle)
        {
            var fg = Native.GetForegroundWindow(); bool fs = IsFullscreen(fg);
            if (fs != fullscreen) { fullscreen = fs; if (fs) cat.HideAll(); }
            bool paused = pauseUntil != 0 && unchecked(Environment.TickCount - pauseUntil) < 0; if (!paused) pauseUntil = 0;
            if (!hidden && !fullscreen && ++topTick % 8 == 0) { cat.ToTop(); cat.Bubble.ToTop(); panel.ToTop(); }
            if (idle > 300 && !away) { away = true; if (!fullscreen && !hidden) cat.UserAway(); } else if (idle < 5 && away) { away = false; cat.UserBack(); }
            if (!fullscreen) desk.Layer(DesktopInFront(fg));
            if (cat.Reminding || panel.Open || fullscreen) return;
            var due = Agenda.Due(DateTime.Now, out early);                                   // asked for by the user, so it ignores "paused" and shows a hidden cat
            if (due != null) { current = due; if (hidden) Toggle(); chat.Shut(); cat.Remind(Announce(due, early)); return; }
            if (chat.Open || paused || hidden) return;                    // never over a game, film or presentation
            var r = rem.Tick(dt, idle, fg); if (r != null) cat.Remind(r);
        }

        static bool IsFullscreen(IntPtr h)
        {
            Native.RECT r; if (h == IntPtr.Zero || !Native.GetWindowRect(h, out r)) return false;
            string c = Native.ClassOf(h); if (c == "Progman" || c == "WorkerW" || c.StartsWith("Windows.UI.Core") || c.StartsWith("XamlExplorer") || c == "ForegroundStaging") return false;
            var b = Screen.FromHandle(h).Bounds; return r.L <= b.Left && r.T <= b.Top && r.R >= b.Right && r.B >= b.Bottom && !(Native.IsZoomed(h) && Screen.FromHandle(h).WorkingArea != b);
        }

        static void Toggle() { hidden = !hidden; if (hidden) cat.HideAll(); }
        static void Demo(string what) { Kind k; if (what.StartsWith("chat:")) { Talk(null); foreach (var q in what.Substring(5).Split('|')) if (q != "") chat.Send(q); return; } if (what.StartsWith("panel")) { OpenPanel(cat.PanelAnchor, what[5] - '0'); return; } if (Enum.TryParse(what, true, out k)) cat.Remind(rem.Make(k)); else cat.Request(what); }

        // ------------------------------------------------------------ menu

        static void OpenPanel(Point p, int tab) { if (panel.Open) { panel.Shut(); return; } if (!hidden) cat.Attend(() => panel.Open); cat.Bubble.ShutIfIdle(); panel.OpenAt(p, tab); }
        static bool early; static string trick;
        static void Talk(string prefill) { panel.Shut(); if (!hidden) cat.Attend(() => chat.Open || voice.Speaking); cat.Bubble.ShutIfIdle(); chat.OpenAt(hidden || fullscreen ? new Point(Screen.PrimaryScreen.WorkingArea.Right - 200, Screen.PrimaryScreen.WorkingArea.Bottom) : cat.PanelAnchor, prefill); }
        static bool DesktopInFront(IntPtr fg) { string c = Native.ClassOf(fg); return c == "Progman" || c == "WorkerW"; }
        static Reminder Announce(Entry e, bool soon)
        {
            var at = DateTime.Now.Date + e.At.TimeOfDay; double late = (DateTime.Now - at).TotalMinutes;
            return new Reminder { Kind = Kind.Event, Icon = e.Timer ? "app" : "bell", Title = e.Title, Body = e.Timer ? "Waktunya habis, nih." : e.AllDay ? "Buat hari ini. Jangan lupa." : soon ? "10 menit lagi, jam " + e.Clock + ". Siap-siap." : late > 5 ? "Tadi jam " + e.Clock + ". Kelewat, ya?" : "Sekarang waktunya, jam " + e.Clock + ".", Ok = e.Timer ? "Oke" : soon ? "Siap" : "Beres" };
        }
        static void MediaKey(string k) { byte v = (byte)(k == "mute" ? 0xAD : k == "down" ? 0xAE : k == "up" ? 0xAF : k == "next" ? 0xB0 : 0xB3); for (int i = 0; i < (k == "up" || k == "down" ? 5 : 1); i++) { Native.keybd_event(v, 0, 0, IntPtr.Zero); Native.keybd_event(v, 0, 2, IntPtr.Zero); } }
        static bool Paused { get { return pauseUntil != 0; } }

        static void WriteIcon(string file)
        {
            int[] sizes = { 16, 24, 32, 48, 256 }; var png = new byte[sizes.Length][];
            for (int i = 0; i < sizes.Length; i++) using (var b = Rig.HeadIcon(sizes[i])) using (var ms = new MemoryStream()) { b.Save(ms, ImageFormat.Png); png[i] = ms.ToArray(); }
            using (var w = new BinaryWriter(File.Create(file)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length); int off = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++) { byte z = (byte)(sizes[i] == 256 ? 0 : sizes[i]); w.Write(z); w.Write(z); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(png[i].Length); w.Write(off); off += png[i].Length; }
                foreach (var p in png) w.Write(p);
            }
        }
    }
}
