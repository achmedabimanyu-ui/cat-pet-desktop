using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace CatPet
{
    enum Repeat { None, Daily, Workdays, Weekly }

    class Entry
    {
        public string Id, Title; public DateTime At; public Repeat Repeat; public bool AllDay, Timer; public string Done = "", Told = ""; public DateTime Snooze;
        public bool On(DateTime day)
        {
            day = day.Date; if (day < At.Date) return false;
            switch (Repeat) { case Repeat.Daily: return true; case Repeat.Workdays: return day.DayOfWeek != DayOfWeek.Saturday && day.DayOfWeek != DayOfWeek.Sunday; case Repeat.Weekly: return day.DayOfWeek == At.DayOfWeek; default: return day == At.Date; }
        }
        public bool DoneOn(DateTime day) { return Done == Agenda.Key(day); }
        public string Clock { get { return AllDay ? "Seharian" : At.ToString("HH.mm"); } }
    }

    /// <summary>The schedule. One readable tab-separated file next to the settings.</summary>
    static class Agenda
    {
        public static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");
        public static string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"CatPet\jadwal.tsv");
        static readonly List<Entry> all = new List<Entry>(); public static int Version; static Entry lastRemoved;

        public static string Key(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        public static void Load()
        {
            all.Clear(); Version++;
            try
            {
                foreach (var l in File.ReadAllLines(FilePath))
                {
                    var c = l.Split('\t'); DateTime at; Repeat r; if (c.Length < 7 || !DateTime.TryParseExact(c[1], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out at) || !Enum.TryParse(c[2], out r)) continue;
                    all.Add(new Entry { Id = c[0], At = at, Repeat = r, AllDay = c[3].Contains("a"), Timer = c[3].Contains("t"), Done = c[4], Told = c[5], Title = c[6] });
                }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        static void Save()
        {
            Version++; all.RemoveAll(e => e.Repeat == Repeat.None && e.At < DateTime.Now.AddDays(e.Timer ? -1 : -60));
            var lines = all.Select(e => string.Join("\t", new[] { e.Id, e.At.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), e.Repeat.ToString(), (e.AllDay ? "a" : "") + (e.Timer ? "t" : "") + "-", e.Done, e.Told, e.Title }));
            try { Directory.CreateDirectory(Path.GetDirectoryName(FilePath)); var tmp = FilePath + ".tmp"; File.WriteAllLines(tmp, lines.ToArray()); File.Copy(tmp, FilePath, true); File.Delete(tmp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        public static Entry Add(string title, DateTime at, Repeat r, bool allDay, bool timer)
        {
            var e = new Entry { Id = Guid.NewGuid().ToString("N").Substring(0, 8), Title = Regex.Replace(title, @"\s+", " ").Trim(), At = at, Repeat = r, AllDay = allDay, Timer = timer };
            if (r == Repeat.None && at - DateTime.Now < TimeSpan.FromMinutes(30)) e.Told = Key(at) + "/10";    // too close for a heads-up
            all.Add(e); Save(); return e;
        }
        public static void Remove(Entry e) { all.Remove(e); lastRemoved = e; Save(); }
        public static Entry Restore() { var e = lastRemoved; if (e != null) { all.Add(e); lastRemoved = null; Save(); } return e; }
        public static void SetDone(Entry e, DateTime day, bool done) { e.Done = done ? Key(day) : ""; e.Snooze = DateTime.MinValue; Save(); }
        public static List<Entry> On(DateTime day) { return all.Where(e => e.On(day) && !e.Timer).OrderBy(e => e.AllDay ? TimeSpan.Zero : e.At.TimeOfDay).ToList(); }
        public static Entry ById(string id) { return all.FirstOrDefault(e => e.Id == id); }
        public static List<Entry> Find(string words)
        {
            var w = words.ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (w.Length == 0) return new List<Entry>();
            return all.Where(e => e.Repeat != Repeat.None || e.At >= DateTime.Now.Date).Where(e => w.All(x => e.Title.ToLowerInvariant().Contains(x))).OrderBy(e => e.At).ToList();
        }

        /// <summary>The next thing to announce, if any. early: this is the ten-minute heads-up.</summary>
        public static Entry Due(DateTime now, out bool early)
        {
            early = false; string day = Key(now);
            foreach (var e in all)
            {
                if (!e.On(now) || e.DoneOn(now)) continue;
                if (e.Snooze > DateTime.MinValue) { if (now < e.Snooze) continue; e.Snooze = DateTime.MinValue; return e; }
                var at = now.Date + (e.AllDay ? TimeSpan.FromHours(8) : e.At.TimeOfDay);
                if (now >= at) { if (e.Told == day) continue; e.Told = day; Save(); return e; }
                if (!e.AllDay && now >= at.AddMinutes(-10) && e.Told != day + "/10" && e.Told != day) { e.Told = day + "/10"; Save(); early = true; return e; }
            }
            return null;
        }

        public static string DayName(DateTime d, DateTime now)
        {
            int n = (d.Date - now.Date).Days; return n == 0 ? "Hari ini" : n == 1 ? "Besok" : n == 2 ? "Lusa" : n > 0 && n < 7 ? Id.DateTimeFormat.GetDayName(d.DayOfWeek) : d.ToString("d MMMM", Id);
        }
        public static string Describe(Entry e, DateTime now)
        {
            string t = e.AllDay ? "" : " jam " + e.Clock;
            switch (e.Repeat) { case Repeat.Daily: return "tiap hari" + t; case Repeat.Workdays: return "tiap hari kerja" + t; case Repeat.Weekly: return "tiap " + Id.DateTimeFormat.GetDayName(e.At.DayOfWeek) + t; default: string n = DayName(e.At, now); return ((e.At.Date - now.Date).Days < 3 ? n.ToLower(Id) : n) + t; }
        }
    }

    /// <summary>Finds a date, time and repetition in everyday Indonesian and hands back whatever text is left.</summary>
    class When
    {
        public DateTime? Date; public TimeSpan? Time; public DateTime? Exact; public Repeat Repeat; public bool Week, NextWeek; public string Rest;
        public bool HasTime { get { return Time != null || Exact != null; } } public bool HasDate { get { return Date != null || Exact != null || Repeat != Repeat.None; } }

        static readonly string[] Days = { "minggu", "senin", "selasa", "rabu", "kamis", "jumat", "sabtu" }, Months = { "januari", "februari", "maret", "april", "mei", "juni", "juli", "agustus", "september", "oktober", "november", "desember" };
        static readonly Dictionary<string, int> Num = new Dictionary<string, int> { { "satu", 1 }, { "dua", 2 }, { "tiga", 3 }, { "empat", 4 }, { "lima", 5 }, { "enam", 6 }, { "tujuh", 7 }, { "delapan", 8 }, { "sembilan", 9 }, { "sepuluh", 10 }, { "sebelas", 11 }, { "dua belas", 12 }, { "lima belas", 15 }, { "dua puluh", 20 }, { "tiga puluh", 30 } };
        string s;
        Match Take(string pattern) { var m = Regex.Match(s, @"(?<![\w])(?:" + pattern + @")(?![\w])"); if (m.Success) s = s.Remove(m.Index, m.Length).Insert(m.Index, " "); return m; }

        public static When Parse(string text, DateTime now)
        {
            var w = new When(); string s = text.ToLowerInvariant(); s = Regex.Replace(s, @"jum'?at", "jumat"); s = Regex.Replace(s, @"\bjam-?an\b", "");
            foreach (var n in Num.OrderByDescending(n => n.Key.Length)) s = Regex.Replace(s, @"(?<=\b(?:jam|pukul|setengah|dalam)\s)" + n.Key + @"\b|\b" + n.Key + @"(?=\s+(?:menit|jam|detik|hari)\s+lagi)", n.Value.ToString());
            w.s = " " + s + " "; Match m;

            if ((m = w.Take(@"(?:dalam\s+)?setengah jam (?:lagi|dari sekarang)")).Success) w.Exact = now.AddMinutes(30);
            else if ((m = w.Take(@"(?:dalam\s+)?sejam (?:lagi|dari sekarang)")).Success) w.Exact = now.AddHours(1);
            else if ((m = w.Take(@"(?:dalam\s+)?(\d+)\s*(detik|menit|mnt|jam|hari)\s*(?:lagi|dari sekarang)|dalam\s+(\d+)\s*(detik|menit|mnt|jam|hari)")).Success)
            {
                int n = Math.Min(100000, int.Parse((m.Groups[1].Success ? m.Groups[1] : m.Groups[3]).Value.PadLeft(1, '0').Substring(0, Math.Min(6, (m.Groups[1].Success ? m.Groups[1] : m.Groups[3]).Length)))); string u = (m.Groups[2].Success ? m.Groups[2] : m.Groups[4]).Value;
                if (u == "hari") w.Date = now.Date.AddDays(n); else w.Exact = u == "detik" ? now.AddSeconds(n) : u == "jam" ? now.AddHours(n) : now.AddMinutes(n);
            }

            if (w.Take(@"(?:se)?tiap hari kerja").Success) w.Repeat = Repeat.Workdays;
            else if ((m = w.Take(@"(?:se)?tiap\s+(?:hari\s+)?(" + string.Join("|", Days) + ")")).Success) { w.Repeat = Repeat.Weekly; w.Date = Next(now, Array.IndexOf(Days, m.Groups[1].Value), true); }
            else if (w.Take(@"(?:se)?tiap hari|sehari-hari").Success) w.Repeat = Repeat.Daily;
            else if ((m = w.Take(@"(?:se)?tiap\s+(pagi|siang|sore|malam)")).Success) { w.Repeat = Repeat.Daily; w.s = w.s + m.Groups[1].Value + " "; }

            if (w.Take(@"minggu ini|seminggu(?: ini| ke depan)?|pekan ini").Success) w.Week = true; else if (w.Take(@"minggu depan|pekan depan").Success) { w.Week = w.NextWeek = true; }
            if (w.Date == null)
            {
                if (w.Take(@"hari ini|sekarang").Success) w.Date = now.Date; else if (w.Take(@"besok lusa|lusa").Success) w.Date = now.Date.AddDays(2); else if (w.Take(@"besok|esok|bsk|bsok").Success) w.Date = now.Date.AddDays(1);
                else if (w.Take(@"nanti").Success) w.Date = now.Date;
                else if ((m = w.Take(@"(?:tanggal|tgl)?\s*(\d{1,2})\s+(" + string.Join("|", Months.Select(x => x + "|" + x.Substring(0, 3))) + @")(?:\s+(\d{4}))?")).Success)
                {
                    int mo = Array.FindIndex(Months, x => x.StartsWith(m.Groups[2].Value.Substring(0, 3))) + 1; w.Date = Make(m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : now.Year, mo, int.Parse(m.Groups[1].Value)); if (w.Date < now.Date && !m.Groups[3].Success) w.Date = w.Date.Value.AddYears(1);
                }
                else if ((m = w.Take(@"(\d{1,2})/(\d{1,2})(?:/(\d{4}))?")).Success) { w.Date = Make(m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : now.Year, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[1].Value)); if (w.Date < now.Date && !m.Groups[3].Success) w.Date = w.Date.Value.AddYears(1); }
                else if ((m = w.Take(@"(?:tanggal|tgl)\s*(\d{1,2})")).Success) { int d = int.Parse(m.Groups[1].Value); var b = new DateTime(now.Year, now.Month, 1); if (d < now.Day) b = b.AddMonths(1); w.Date = Make(b.Year, b.Month, d); }
                else if ((m = w.Take(@"(?:hari\s+)?(" + string.Join("|", Days) + @")(?:\s+(?:ini|depan))?")).Success) { w.Date = Next(now, Array.IndexOf(Days, m.Groups[1].Value), false); if (w.NextWeek && (w.Date.Value - now.Date).Days < 7 && w.Date.Value.DayOfWeek != DayOfWeek.Sunday && w.Date.Value.DayOfWeek > now.DayOfWeek) w.Date = w.Date.Value.AddDays(7); }
                if (w.NextWeek && w.Date != null) w.Week = false;
            }

            const string part = @"(?:\s*(pagi|siang|sore|malam|malem|subuh))?";
            if (w.Exact == null)
            {
                int h = -1, min = 0; string p = null;
                if ((m = w.Take(@"(?:(?:jam|pukul|jm)\s+)?setengah\s+(\d{1,2})" + part)).Success) { h = int.Parse(m.Groups[1].Value) - 1; if (h == 0) h = 12; min = 30; p = m.Groups[2].Value; }
                else if ((m = w.Take(@"(?:jam|pukul|jm)\s*(\d{1,2})(?:[.:](\d{2}))?" + part)).Success || (m = w.Take(@"(\d{1,2})[.:](\d{2})" + part)).Success || (m = w.Take(@"(\d{1,2})()\s*(pagi|siang|sore|malam|malem|subuh)")).Success) { h = int.Parse(m.Groups[1].Value); min = m.Groups[2].Value == "" ? 0 : int.Parse(m.Groups[2].Value); p = m.Groups[3].Value; }
                if (h >= 0 && h < 25 && min < 60)
                {
                    if (p == "" || p == null) { m = w.Take("pagi|siang|sore|malam|malem|subuh"); p = m.Value.Trim(); }
                    bool nextDay = false; h %= 24;
                    if (p == "sore" && h < 12) h += 12; else if (p == "siang" && h < 7) h += 12; else if (p == "malam" || p == "malem") { if (h == 12 || h == 0) { h = 0; nextDay = true; } else if (h >= 6 && h < 12) h += 12; }
                    else if (p == "" && h > 0 && h < 12)
                    {   // no "pagi/sore": the next sensible moment
                        var day = w.Date ?? now.Date; bool today = day == now.Date && w.Repeat == Repeat.None;
                        if (today ? day.AddHours(h).AddMinutes(min) <= now : h < 6) h += 12;
                    }
                    w.Time = new TimeSpan(h, min, 0); if (nextDay) w.Date = (w.Date ?? now.Date).AddDays(1);
                }
                else if ((m = w.Take("subuh|pagi|siang|sore|malam|malem")).Success) { string q = m.Value.Trim(); w.Time = TimeSpan.FromHours(q == "subuh" ? 5 : q == "pagi" ? 8 : q == "siang" ? 12 : q == "sore" ? 16 : 19); }
            }
            w.Rest = Regex.Replace(w.s, @"\s+", " ").Trim(); return w;
        }
        static DateTime? Make(int y, int m, int d) { try { return new DateTime(y, m, d); } catch (ArgumentOutOfRangeException) { return null; } }
        static DateTime Next(DateTime now, int dow, bool todayOk) { int n = (dow - (int)now.DayOfWeek + 7) % 7; if (n == 0 && !todayOk) n = 7; return now.Date.AddDays(n); }

        /// <summary>The moment this describes; without a date, the next time the clock shows it.</summary>
        public DateTime Resolve(DateTime now)
        {
            if (Exact != null) return Exact.Value; var t = Time ?? TimeSpan.Zero; if (Date != null) return Date.Value + t;
            var at = now.Date + t; return at <= now && Time != null && Repeat == Repeat.None ? at.AddDays(1) : at;
        }
    }
}
