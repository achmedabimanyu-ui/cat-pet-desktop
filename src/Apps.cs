using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;

namespace CatPet
{
    /// <summary>Everything in the Start menu, desktop and Store apps alike. Only things listed there can be opened.</summary>
    static class Apps
    {
        static volatile Dictionary<string, string> list = new Dictionary<string, string>(); static Thread loader;
        static readonly Dictionary<string, string> Alias = new Dictionary<string, string> { { "wa", "whatsapp" }, { "vscode", "visual studio code" }, { "vs code", "visual studio code" }, { "ppt", "powerpoint" }, { "power point", "powerpoint" }, { "kalkulator", "calculator" }, { "kalender", "calendar" }, { "pengaturan", "settings" }, { "setting", "settings" }, { "catatan", "notepad" }, { "file", "file explorer" }, { "files", "file explorer" }, { "explorer", "file explorer" }, { "kamera", "camera" }, { "foto", "photos" }, { "cmd", "command prompt" }, { "edge", "microsoft edge" }, { "browser", "chrome" }, { "jam", "clock" }, { "toko", "microsoft store" } };
        static readonly Dictionary<string, string> Sites = new Dictionary<string, string> { { "youtube", "https://www.youtube.com" }, { "yt", "https://www.youtube.com" }, { "gmail", "https://mail.google.com" }, { "email", "https://mail.google.com" }, { "google", "https://www.google.com" }, { "whatsapp", "https://web.whatsapp.com" }, { "instagram", "https://www.instagram.com" }, { "ig", "https://www.instagram.com" }, { "tiktok", "https://www.tiktok.com" }, { "facebook", "https://www.facebook.com" }, { "fb", "https://www.facebook.com" }, { "twitter", "https://x.com" }, { "github", "https://github.com" }, { "google drive", "https://drive.google.com" }, { "drive", "https://drive.google.com" }, { "google docs", "https://docs.google.com" }, { "google calendar", "https://calendar.google.com" }, { "maps", "https://maps.google.com" }, { "google maps", "https://maps.google.com" }, { "shopee", "https://shopee.co.id" }, { "tokopedia", "https://www.tokopedia.com" }, { "netflix", "https://www.netflix.com" }, { "spotify", "https://open.spotify.com" }, { "canva", "https://www.canva.com" }, { "claude", "https://claude.ai" }, { "chatgpt", "https://chatgpt.com" } };

        public static void Refresh()
        {
            if (loader != null && loader.IsAlive) return;
            loader = new Thread(() =>
            {
                try
                {
                    var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); var shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); const BindingFlags get = BindingFlags.GetProperty, call = BindingFlags.InvokeMethod;
                    var folder = shell.GetType().InvokeMember("NameSpace", call, null, shell, new object[] { "shell:AppsFolder" }); var items = folder.GetType().InvokeMember("Items", call, null, folder, null); int n = (int)items.GetType().InvokeMember("Count", get, null, items, null);
                    for (int i = 0; i < n; i++)
                    {
                        var it = items.GetType().InvokeMember("Item", call, null, items, new object[] { i }); string name = (string)it.GetType().InvokeMember("Name", get, null, it, null), path = (string)it.GetType().InvokeMember("Path", get, null, it, null);
                        if (!Regex.IsMatch(name, "uninstall|readme|release notes|copot", RegexOptions.IgnoreCase) && !d.ContainsKey(name)) d[name] = path;
                    }
                    list = d;
                }
                catch (Exception) { }   // no list simply means apps are not found by name
            }) { IsBackground = true, Priority = ThreadPriority.Lowest };
            loader.SetApartmentState(ApartmentState.STA); loader.Start();
        }
        public static void Wait() { if (loader != null) loader.Join(4000); }
        public static int Count { get { return list.Count; } }

        public static string Find(string q)
        {
            q = q.Trim().ToLowerInvariant(); string a; if (Alias.TryGetValue(q, out a)) q = a; if (q.Length < 2) return null;
            string best = null; int score = 0;
            foreach (var name in list.Keys)
            {
                string n = name.ToLowerInvariant(); int s = n == q ? 1000 : Regex.IsMatch(n, @"(^|\W)" + Regex.Escape(q) + @"($|\W)") ? 600 : n.StartsWith(q) ? 500 : q.Length > 2 && n.Replace(" ", "").Contains(q.Replace(" ", "")) ? 350 : q.Length > 4 && n.Split(' ').Any(w => Near(w, q)) ? 200 : 0;
                if (s > 0) s -= Math.Min(150, n.Length); if (s > score) { score = s; best = name; }
            }
            return best;
        }
        static bool Near(string a, string b)
        {   // one or two typos
            if (a.Length < 3 || a[0] != b[0] || Math.Abs(a.Length - b.Length) > 2) return false; var p = Enumerable.Range(0, b.Length + 1).ToArray();
            for (int i = 1; i <= a.Length; i++) { int prev = p[0]; p[0] = i; for (int j = 1; j <= b.Length; j++) { int t = p[j]; p[j] = Math.Min(Math.Min(p[j] + 1, p[j - 1] + 1), prev + (a[i - 1] == b[j - 1] ? 0 : 1)); prev = t; } }
            return p[b.Length] <= (b.Length > 7 ? 2 : 1);
        }

        public static Action<string, string> Launch = (file, args) => { using (Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true })) { } };

        /// <summary>Opens an app by its everyday name, or a well-known site. Returns what was opened, or null.</summary>
        public static string Open(string q)
        {
            q = q.Trim().ToLowerInvariant(); if (Regex.IsMatch(q, @"^(https?://)?[\w-]+(\.[\w-]+)+(/\S*)?$")) return Web(q.StartsWith("http") ? q : "https://" + q) ? q : null;
            string app = Find(q), site; bool exactSite = Sites.TryGetValue(q, out site); if (app == null) return exactSite && Web(site) ? q : null;
            try { Launch("explorer.exe", "\"shell:AppsFolder\\" + list[app] + "\""); return app; } catch (Win32Exception) { return null; }
        }
        public static bool Web(string url)
        {
            Uri u; if (!Uri.TryCreate(url, UriKind.Absolute, out u) || u.Scheme != "https" && u.Scheme != "http") return false;
            try { Launch(u.AbsoluteUri, ""); return true; } catch (Win32Exception) { return false; }
        }
    }
}
