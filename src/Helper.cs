using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace CatPet
{
    /// <summary>Understands what the user types. Everyday requests are handled here, offline; the rest goes to Gemini when a key is set.</summary>
    class Helper
    {
        public Action<string> Pet = s => { }, Key = s => { }; public Action Lock = () => { }, Widget = () => { }; public Func<int> Drink = () => 0; public Func<DateTime> Clock = () => DateTime.Now;
        public Ai Ai; string openTitle; Repeat openRepeat; DateTime? openDate;   // a reminder still missing its time
        const string Polite = @"^(?:(?:tolong|coba|bisa|bisakah|eh|hei|hey|hai|halo|miko|please|pls|minta|dong|kamu|aku mau|saya mau|mau)\s+)+";

        public static readonly Dictionary<string, string> Tricks = new Dictionary<string, string> { { "main bola", "ball" }, { "play ball", "ball" }, { "bola", "ball" }, { "ball", "ball" }, { "makan", "food" }, { "eat", "food" }, { "tidur", "nap" }, { "bobo", "nap" }, { "sleep", "nap" }, { "nap", "nap" }, { "masuk kotak", "box" }, { "box", "box" }, { "ngumpet", "box" }, { "hide", "box" }, { "peluk ikan", "fish" }, { "hug", "fish" }, { "guling", "roll" }, { "guling guling", "roll" }, { "roll", "roll" }, { "masuk rumah", "house" }, { "house", "house" }, { "naik jendela", "window" }, { "naik ke jendela", "window" }, { "window", "window" }, { "jalan", "walk" }, { "jalan jalan", "walk" }, { "walk", "walk" }, { "stretching", "stretch" }, { "stretch", "stretch" }, { "mandi", "groom" }, { "groom", "groom" }, { "garuk", "scratch" }, { "scratch", "scratch" } };

        /// <summary>Replies through say, possibly later. say is always called on the UI thread.</summary>
        public void Ask(string text, Action<string> say)
        {
            text = text.Trim(); if (text == "") return; string local = Local(text);
            if (local != null) { if (Ai != null) Ai.Remember(text, local); say(local); }
            else if (Ai != null && Ai.Ready) Ai.Ask(text, say);
            else say(Settings.T("I didn't quite catch that. I can open apps, manage schedules, set timers, search Google, and control volume. Turn on AI above for free-form chat.", "Yang itu aku belum ngerti. Aku bisa buka aplikasi, pegang jadwal, pasang timer, cari di Google, dan atur volume. Kalau mau ngobrol bebas, nyalakan AI lewat tombol di atas."));
        }

        public string Local(string text)
        {
            var now = Clock(); string raw = Regex.Replace(text.Trim(), @"\s+", " "), s = Regex.Replace(raw.ToLowerInvariant(), @"[?!,""]+", " ").Trim().TrimEnd('.'); s = Regex.Replace(s, @"\s+", " "); string p = Regex.Replace(s, Polite, ""); p = Regex.Replace(p, @"(?:\s+(?:dong|ya|deh|yuk|sih|miko|please|donk|yah|kak))+$", "").Trim(); Match m;

            if (openTitle != null)
            {
                string t = openTitle; openTitle = null; if (Regex.IsMatch(p, "^(gak|ga|nggak|tidak|batal|gak jadi|ga jadi|nggak jadi)")) return "Oke, nggak jadi.";
                var w = When.Parse(Regex.IsMatch(p, @"^\d{1,2}([.:]\d{2})?$") ? "jam " + p : p, now); if (w.HasTime && w.Rest.Length < 12) { if (w.Date == null && w.Exact == null) w.Date = openDate; if (w.Repeat == Repeat.None) w.Repeat = openRepeat; return Add(t, w, now); }
            }
            if (p == "" || Regex.IsMatch(s, @"^(halo|hai|hei|hey|hello|hi|miko|p|pagi|siang|sore|malam)( miko)?$")) return Settings.T(M.Pick("Hm? I'm just lounging. Need something?", "Hi! Ask me anything, just don't make me go jogging.", "Meow. How can I help?"), M.Pick("Hm? Aku lagi rebahan. Mau apa?", "Halo. Suruh aku apa aja, asal jangan lari pagi.", "Miaw. Ada yang bisa kubantu?"));
            if (Regex.IsMatch(p, @"^(makasih|terima kasih|thanks|thank you|mantap|pinter|good)")) return Settings.T(M.Pick("You're welcome. Pay me in head pats.", "Of course. I'm a smart cat."), M.Pick("Sama-sama. Bayar pakai elusan ya.", "Tentu. Aku kan pinter."));
            if (Regex.IsMatch(p, @"^(help|bantuan|bantu|bisa apa|apa aja|kamu bisa apa|bisa ngapain|ngapain aja|what can you do)")) return Settings.T("Examples:\n• open Chrome and Spotify\n• what's my schedule today\n• remind me meeting tomorrow at 10\n• every Monday at 8 workout\n• timer 25 minutes\n• search pasta recipe on youtube\n• volume down", "Contohnya:\n• buka Chrome dan Spotify\n• jadwal hari ini apa aja\n• ingetin rapat besok jam 10\n• tiap Senin jam 8 olahraga\n• timer 25 menit\n• cari resep nasi goreng\n• kecilin volume");
            if (Regex.IsMatch(p, @"^(balikin|kembalikan|undo)")) { var e = Agenda.Restore(); return e == null ? Settings.T("Nothing to undo.", "Nggak ada yang bisa dibalikin.") : Settings.T("Restored: " + e.Title + ".", "Sudah kubalikin: " + e.Title + "."); }

            if ((m = Regex.Match(p, @"^(?:pasang |set |bikin |buat |start )?timer\s+(\d{1,4}|setengah|se|half)\s*(detik|seconds?|secs?|menit|mnt|minutes?|mins?|jam|hours?|hrs?)")).Success || (m = Regex.Match(p, @"^(?:pasang |set |bikin |buat )?timer\s+(se)(jam)")).Success)
            {
                string u = m.Groups[2].Value, n = m.Groups[1].Value; double v = (n == "setengah" || n == "half") ? .5 : n == "se" ? 1 : int.Parse(n);
                bool isSec = u.StartsWith("detik") || u.StartsWith("sec"), isHr = u.StartsWith("jam") || u.StartsWith("h");
                var span = isSec ? TimeSpan.FromSeconds(v) : isHr ? TimeSpan.FromHours(v) : TimeSpan.FromMinutes(v);
                if (span.TotalSeconds < 1 || span.TotalHours > 24) return Settings.T("Timer must be between 1 second and 24 hours.", "Timernya antara 1 detik sampai 24 jam, ya.");
                string label = (n == "setengah" || n == "half") ? Settings.T("half an hour", "setengah jam") : n == "se" ? "sejam" : n + " " + (isSec ? Settings.T("sec", "detik") : isHr ? Settings.T("hr", "jam") : Settings.T("min", "menit"));
                Agenda.Add(Settings.T("Timer " + label + " done", "Timer " + label + " selesai"), now + span, Repeat.None, false, true);
                return Settings.T("Timer " + label + " started. Ends at " + (now + span).ToString("HH:mm") + ".", "Timer " + label + " jalan. Selesai jam " + (now + span).ToString("HH.mm") + ".");
            }

            if ((m = Regex.Match(p, @"^(?:hapus|hapusin|batalin|batalkan|cancel|buang)\s+(?:jadwal|pengingat|acara|agenda)?\s*(.*)$")).Success) return OneOf(m.Groups[1].Value, now, "hapus", e => { Agenda.Remove(e); return "Kuhapus: " + e.Title + " (" + Agenda.Describe(e, now) + "). Bilang \"balikin\" kalau salah."; });
            if (Regex.IsMatch(p, @"^(?:udah|sudah|abis|habis|barusan)\s+minum")) return "Mantap. Gelas ke-" + Drink() + " hari ini.";
            if ((m = Regex.Match(p, @"^(?:selesai|beres|kelar|udah|sudah|tandai selesai|centang)\s+(.+?)(?:\s+(?:selesai|beres|kelar))?$")).Success && Agenda.Find(m.Groups[1].Value).Count > 0) return OneOf(m.Groups[1].Value, now, "selesai", e => { Agenda.SetDone(e, now, true); return "Sip, " + e.Title + " beres."; });

            if (Regex.IsMatch(p, @"^(?:sekarang\s+)?jam berapa|^what time is it")) return Settings.T("It's " + now.ToString("HH:mm") + ".", "Jam " + now.ToString("HH.mm") + ".");
            if (Regex.IsMatch(p, @"((tanggal|hari) (berapa|apa)( sekarang| ini)?|what (day|date) is it)$") && !Regex.IsMatch(p, "jadwal|agenda|acara|schedule")) return Settings.T("Today is " + now.ToString("dddd, MMMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture) + ".", "Hari " + now.ToString("dddd, d MMMM yyyy", Agenda.Id) + ".");

            if ((m = Regex.Match(p, @"^(?:buka|bukain|bukakan|jalankan|jalanin|nyalain|nyalakan|open|start|launch)\s+(.+)$")).Success)
            {
                string what = Regex.Replace(m.Groups[1].Value, @"\b(aplikasi|aplikasinya|app|program|website|situs|web)\b", "").Trim(); if (Regex.IsMatch(what, "widget")) { Widget(); return "Widget jadwalnya kuatur."; }
                var opened = new List<string>(); var missing = new List<string>();
                foreach (var part in Regex.Split(what, @"\s+(?:dan|sama|terus|lalu|&)\s+|\s*,\s*")) { if (part.Trim() == "") continue; string o = Apps.Open(part); if (o != null) opened.Add(o); else missing.Add(part.Trim()); }
                if (opened.Count == 0) return Ai != null && Ai.Ready ? null : "Aku nggak nemu \"" + string.Join("\", \"", missing) + "\" di PC ini."; return "Kubuka " + string.Join(" dan ", opened) + "." + (missing.Count > 0 ? " Tapi \"" + string.Join("\", \"", missing) + "\" nggak ketemu." : "");
            }
            if ((m = Regex.Match(p, @"^(?:cari|cariin|carikan|googling|search|google)\s+(.+?)(?:\s+(?:di|lewat)\s+(youtube|yt|google))?$")).Success)
            { bool yt = m.Groups[2].Value.StartsWith("y"); string q = Regex.Replace(m.Groups[1].Value, @"^(video|tentang)\s+", ""); return Apps.Web((yt ? "https://www.youtube.com/results?search_query=" : "https://www.google.com/search?q=") + Uri.EscapeDataString(q)) ? "Kucariin \"" + q + "\" di " + (yt ? "YouTube" : "Google") + "." : "Browsernya nggak mau kebuka."; }

            if (Regex.IsMatch(p, @"^(mute|unmute|bisukan|matikan suara|matiin suara|nyalain suara)")) { Key("mute"); return Settings.T("Audio toggled.", "Suaranya kuganti."); }
            if (Regex.IsMatch(p, @"^(kecilin|kecilkan|turunin|turunkan|pelanin|volume down|lower volume)( volume| suara)?")) { Key("down"); return Settings.T("Volume down.", "Kukecilin."); }
            if (Regex.IsMatch(p, @"^(gedein|besarin|besarkan|naikin|naikkan|kerasin|kencengin|volume up|raise volume)( volume| suara)?")) { Key("up"); return Settings.T("Volume up.", "Kukerasin."); }
            if (Regex.IsMatch(p, @"^(next|skip|(ganti )?lagu (berikutnya|selanjutnya)|ganti lagu|next song)")) { Key("next"); return Settings.T("Next track.", "Ganti lagu."); }
            if (Regex.IsMatch(p, @"^(pause|play|jeda|lanjutin|putar|stop)( lagu| musik| video| music)?( lagunya| musiknya| videonya)?$")) { Key("play"); return Settings.T("Done.", "Oke."); }
            if (Regex.IsMatch(p, @"^(kunci|lock)( laptop| pc| komputer| layar| screen| computer)?$")) { Lock(); return Settings.T("Locked. I'll guard it.", "Kukunci. Aku jagain."); }
            string trick; if (Tricks.TryGetValue(Regex.Replace(p, "[- ]+", " "), out trick)) { Pet(trick); return M.Pick("Siap.", "Ya udah, sini.", "Oke, demi kamu."); }

            // schedule: adding needs a verb or a clear time, asking is everything else that mentions it
            bool add = Regex.IsMatch(p, @"^(ingat|inget|ingatin|ingetin|ingatkan|jadwalkan|jadwalin|catat|catet|tambah|tambahin|remind)|^(?:buat|bikin|pasang|set)\w*\s+(?:jadwal|pengingat|acara|agenda|alarm)|^alarm"), mention = Regex.IsMatch(p, @"\b(jadwal|jadwalku|schedule|agenda|acara|kegiatan)\b") || Regex.IsMatch(p, @"^(?:ada apa|ngapain|besok ada|hari ini ada|ada apa aja)|(ada|ngapain) (apa|aja)( aja)?");
            var when = When.Parse(Regex.Replace(raw, @"[?!]", ""), now); string title = Title(raw, now);
            if (!add && mention && !(when.HasTime && title.Length > 1 && !Regex.IsMatch(title, @"\b(apa|aja|ada|kapan)\b"))) return List(when, now);
            if (add || when.HasTime && when.HasDate && title.Length > 1 && !Regex.IsMatch(s, @"\b(apa|kenapa|gimana|bagaimana|siapa|berapa|mana)\b"))
            {
                if (title.Length < 2) title = Regex.IsMatch(p, "alarm") ? "Alarm" : ""; if (title == "") return "Diingetin soal apa? Contoh: ingetin rapat besok jam 10.";
                if (!when.HasTime && (when.Date == null || add && !Regex.IsMatch(p, "catat|catet|tambah"))) { openTitle = title; openRepeat = when.Repeat; openDate = when.Date; return "\"" + title + "\", oke. Jam berapa?"; }
                return Add(title, when, now);
            }
            return null;
        }

        string Add(string title, When w, DateTime now)
        {
            var at = w.Resolve(now); if (w.Repeat == Repeat.None && w.HasTime && at < now) return "Jam segitu udah lewat. Mau diganti kapan?";
            if (w.Repeat == Repeat.Daily && at <= now) at = at.AddDays(1); var e = Agenda.Add(title, at, w.Repeat, !w.HasTime, false); return "Kucatat: " + e.Title + ", " + (w.Exact != null ? "jam " + at.ToString("HH.mm") : Agenda.Describe(e, now)) + ". Nanti kuingetin.";
        }

        static string Title(string raw, DateTime now)
        {
            string low = When.Parse(raw, now).Rest; low = Regex.Replace(low, Polite, "");
            low = Regex.Replace(low, @"^(?:ingat(?:kan|in)?|inget(?:in)?|jadwal(?:kan|in)|catat(?:in|kan)?|catet(?:in)?|tambah(?:in|kan)?|remind(?: me)?|alarm|(?:buat|bikin|pasang|set)(?:in|kan)?)\b", ""); low = Regex.Replace(low.Trim(), @"^(?:(?:jadwal|pengingat|acara|agenda|alarm|aku|saya|gue|gw|ada|buat|untuk|bahwa|kalau|soal|pada|di|ke|supaya|biar|dong|ya|kalo)\b\s*)+", "");
            low = Regex.Replace(low, @"(?:[\s,.!?]+(?:dong|ya|deh|yuk|miko|please|pada|di|ada|pas|untuk|aku|donk)?)+$", "").Trim(' ', ',', '.', '-', ':'); if (low == "") return "";
            int i = raw.ToLowerInvariant().IndexOf(low, StringComparison.Ordinal); if (i >= 0) low = raw.Substring(i, low.Length);   // keep the user's own capitals
            return char.ToUpper(low[0]) + low.Substring(1);
        }

        public static string List(When w, DateTime now)
        {
            if (w.Week)
            {
                var from = w.NextWeek ? now.Date.AddDays(((8 - (int)now.DayOfWeek) % 7 == 0) ? 7 : (8 - (int)now.DayOfWeek) % 7) : now.Date; var lines = new List<string>();
                for (int i = 0; i < 7; i++) { var d = from.AddDays(i); var l = Agenda.On(d); if (l.Count > 0) lines.Add(Agenda.DayName(d, now) + ": " + string.Join(", ", l.Select(e => (e.AllDay ? "" : e.Clock + " ") + e.Title))); }
                return lines.Count == 0 ? "Seminggu itu kosong. Enak banget." : string.Join("\n", lines);
            }
            var day = w.Date ?? now.Date; var on = Agenda.On(day); string name = Agenda.DayName(day, now); if (on.Count == 0) return name + " kosong. " + M.Pick("Rebahan aja, yuk.", "Waktunya santai.");
            int left = day == now.Date ? on.Count(e => !e.DoneOn(day)) : on.Count; return name + " ada " + on.Count + (left == 0 ? ", beres semua" : left < on.Count ? ", tinggal " + left : "") + ":\n" + string.Join("\n", on.Select(e => (e.DoneOn(day) ? "✓ " : "• ") + (e.AllDay ? "" : e.Clock + " ") + e.Title));
        }

        static string OneOf(string q, DateTime now, string verb, Func<Entry, string> act)
        {
            q = q.Trim(); if (q == "" || q == "semua") return "Yang mana? Sebut nama jadwalnya, contoh: " + verb + " rapat."; var w = When.Parse(q, now); var l = Agenda.Find(q); if (l.Count == 0) { l = Agenda.Find(w.Rest); if (w.Date != null) l = l.Where(e => e.On(w.Date.Value)).ToList(); if (w.Time != null) l = l.Where(e => e.At.TimeOfDay == w.Time.Value).ToList(); }
            if (l.Count == 0) return "Aku nggak nemu jadwal \"" + q + "\"."; if (l.Count > 1) return "Ada " + l.Count + ", yang mana? Tambahin hari atau jamnya:\n" + string.Join("\n", l.Take(5).Select(e => "• " + e.Title + ", " + Agenda.Describe(e, now))); return act(l[0]);
        }
    }
}
