using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace CatPet
{
    enum Kind { Water, Eyes, Rest, App, Night, Event }

    class Reminder { public Kind Kind; public string Title, Body, Ok, Icon; }

    /// <summary>Counts time actually spent at the PC. Stepping away for five minutes counts as a break and resets the clocks.</summary>
    class Reminders
    {
        public static readonly string[] Keys = { "water", "eyes", "rest", "app", "night" };
        public static readonly string[] Labels = { "Minum air", "Istirahatkan mata", "Istirahat & stretching", "Kelamaan di satu aplikasi", "Waktunya tidur (jam 23–04)" };
        static readonly int[] Defaults = { 45, 30, 60, 90, 40 };
        readonly float[] acc = new float[5];
        float gap = 180, session; string app = "", appSeen = ""; float appSeenFor;
        uint lastPid; string lastName = ""; static readonly uint Self = (uint)Process.GetCurrentProcess().Id;

        public static int Minutes(Kind k) { return Settings.Int(Keys[(int)k], Defaults[(int)k]); }
        public float SessionMinutes { get { return session / 60; } }

        /// <summary>Call about once a second. Returns a reminder when one is due.</summary>
        public Reminder Tick(float dt, float idle, IntPtr fg)
        {
            if (idle > 300) { acc[1] = acc[2] = acc[3] = 0; session = 0; return null; }   // already resting; thirst keeps its clock
            if (idle > 60) return null;                                                  // nobody is looking right now
            session += dt; gap -= dt;
            TrackApp(fg, dt);
            for (int i = 0; i < 5; i++) if (i != 4 || Late) acc[i] += dt;
            if (gap > 0) return null;
            Kind[] order = { Kind.Night, Kind.Rest, Kind.App, Kind.Water, Kind.Eyes };
            foreach (var k in order)
            {
                int m = Minutes(k); if (m <= 0 || acc[(int)k] < m * 60) continue;
                acc[(int)k] = 0; gap = 8 * 60;                                            // never two nags close together
                if (k == Kind.Rest) acc[1] = 0;
                return Make(k);
            }
            return null;
        }
        public void Snooze(Kind k, int minutes) { acc[(int)k] = Math.Max(0, Minutes(k) - minutes) * 60; gap = Math.Min(gap, minutes * 60); }

        static bool Late { get { int h = DateTime.Now.Hour; return h >= 23 || h < 4; } }

        void TrackApp(IntPtr h, float dt)
        {
            uint pid; Native.GetWindowThreadProcessId(h, out pid);
            if (pid != lastPid)
            {   // looking up a process name is slow, so only when the active app changes
                lastPid = pid; lastName = "";
                try { using (var p = Process.GetProcessById((int)pid)) lastName = p.ProcessName; } catch (ArgumentException) { } catch (InvalidOperationException) { }
            }
            string n = lastName; if (n == "" || n == "explorer" || pid == Self) return;
            if (n == app) { appSeenFor = 0; return; }
            if (n != appSeen) { appSeen = n; appSeenFor = 0; }
            if ((appSeenFor += dt) > 120 || app == "") { app = n; acc[3] = 0; appSeenFor = 0; }  // a short detour is still the same session
        }

        string AppName
        {
            get
            {
                switch (app.ToLowerInvariant())
                {
                    case "chrome": return "Chrome"; case "msedge": return "Edge"; case "firefox": return "Firefox"; case "code": return "VS Code"; case "winword": return "Word";
                    case "excel": return "Excel"; case "powerpnt": return "PowerPoint"; case "windowsterminal": return "Terminal"; case "": return "sini";
                    default: return char.ToUpper(app[0]) + app.Substring(1);
                }
            }
        }

        public Reminder Make(Kind k)
        {
            var r = new Reminder(); r.Kind = k; r.Icon = Keys[(int)k];
            switch (k)
            {
                case Kind.Water: r.Title = M.Pick("Minum dulu, yuk", "Haus nggak?", "Air putih datang"); r.Body = M.Pick("Seteguk dua teguk juga boleh. Aku tungguin.", "Aku udah capek-capek bawain, lho.", "Badanmu butuh air, bukan cuma kopi."); r.Ok = "Udah minum"; break;
                case Kind.Eyes: r.Title = M.Pick("Matanya istirahat dulu", "Kedip, dong"); r.Body = "Lihat yang jauh 20 detik. Bareng aku, ya."; r.Ok = "Mulai"; break;
                case Kind.Rest: r.Title = M.Pick("Berdiri bentar, yuk", "Stretching dulu"); r.Body = SessionMinutes > 20 ? "Kamu udah " + Dur(session) + " di depan laptop. Lurusin punggung kayak aku." : "Lurusin punggung kayak aku. Enak, lho."; r.Ok = "Oke, istirahat"; break;
                case Kind.App: r.Title = "Masih di " + AppName + " aja?"; r.Body = "Udah lama, lho. Jeda sebentar, terus lanjut lagi."; r.Ok = "Iya, jeda"; break;
                default: r.Title = M.Pick("Udah malam, lho", "Tidur, yuk"); r.Body = "Sekarang jam " + DateTime.Now.ToString("HH.mm") + ". Kerjaannya masih ada besok."; r.Ok = "Bentar lagi tidur"; break;
            }
            return r;
        }
        static string Dur(float s) { int m = (int)(s / 60); return m < 60 ? m + " menit" : m % 60 < 5 ? m / 60 + " jam" : m / 60 + " jam " + m % 60 + " menit"; }
    }
}
