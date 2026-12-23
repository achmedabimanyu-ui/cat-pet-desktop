using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace CatPet
{
    /// <summary>
    /// Optional Google Gemini connection for free conversation and requests the offline parser does not understand.
    /// Plain HTTPS (generateContent), so nothing has to be installed.
    /// Tools can only do what the offline commands do: open Start-menu apps and web pages, and edit the schedule.
    /// </summary>
    class Ai
    {
        const string Url = "https://generativelanguage.googleapis.com/v1beta/models/"; public const string Best = "gemini-3.8-flash", Cheap = "gemini-3.5-flash-lite";
        static readonly string KeyFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"CatPet\ai.key");
        readonly ConcurrentQueue<Action> ui = new ConcurrentQueue<Action>(); readonly List<string[]> past = new List<string[]>(); readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 8000000 };
        string key; public bool Busy; public Action<string> Pet; public Func<DateTime> Clock = () => DateTime.Now;
        public Func<string, string, string> Send;   // model, body;    // replaced by the tests

        public Ai() { Send = Post; LoadKey(); }
        public bool Ready { get { return key != null; } }
        public static string Model { get { return Settings.Text("model", Best) == Cheap ? Cheap : Best; } set { Settings.Set("model", value); } }

        // ------------------------------------------------------------ key: encrypted by Windows for this user account only
        void LoadKey() { try { key = Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(KeyFile), null, DataProtectionScope.CurrentUser)); } catch (IOException) { } catch (UnauthorizedAccessException) { } catch (CryptographicException) { } }
        public void SetKey(string k)
        {
            k = (k ?? "").Trim(); if (k == "") { key = null; try { File.Delete(KeyFile); } catch (IOException) { } return; }
            key = k; try { Directory.CreateDirectory(Path.GetDirectoryName(KeyFile)); File.WriteAllBytes(KeyFile, ProtectedData.Protect(Encoding.UTF8.GetBytes(k), null, DataProtectionScope.CurrentUser)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        public void Pump() { Action a; while (ui.TryDequeue(out a)) a(); }
        public void Remember(string me, string cat) { past.Add(new[] { me, cat }); if (past.Count > 8) past.RemoveAt(0); }

        // ------------------------------------------------------------ conversation

        string System_ { get { return "Kamu " + Settings.Name + ", kucing hitam kecil yang tinggal di desktop Windows pemakai dan jadi asistennya. Sifatmu malas, agak sinis, tapi sayang dan bisa diandalkan. Jawab dalam bahasa yang dipakai pemakai (biasanya Indonesia santai), pendek: satu sampai tiga kalimat, tanpa markdown dan tanpa emoji, karena jawabannya tampil di balon kecil dan bisa dibacakan.\n\nPakai alat untuk mengerjakan permintaan, lalu bilang apa yang benar-benar terjadi. Jangan mengaku sudah melakukan sesuatu kalau alatnya gagal atau tidak ada. Hapus jadwal hanya kalau pemakai memintanya. Waktu sekarang ada di awal setiap pesan pemakai."; } }

        static Dictionary<string, object> Obj(params object[] kv) { var d = new Dictionary<string, object>(); for (int i = 0; i < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1]; return d; }
        static object Tool(string name, string desc, params string[] props)
        {
            var p = new Dictionary<string, object>(); var req = new List<string>(); for (int i = 0; i < props.Length; i += 2) { var o = Obj("type", "STRING"); int bar = props[i + 1].IndexOf('|'); if (bar >= 0) o["format"] = "enum"; if (bar >= 0) o["enum"] = props[i + 1].Split('|'); else o["description"] = props[i + 1]; p[props[i]] = o; req.Add(props[i]); }
            return Obj("name", name, "description", desc, "parameters", Obj("type", "OBJECT", "properties", p, "required", req.ToArray()));
        }
        static readonly object[] Tools = {
            Tool("open_app", "Buka satu aplikasi yang ada di Start menu PC ini, atau situs terkenal, berdasarkan namanya.", "name", "Nama aplikasi, misalnya Spotify"),
            Tool("open_url", "Buka halaman web di browser pemakai. Kamu tidak bisa membaca isinya.", "url", "Alamat lengkap dengan https://"),
            Tool("list_schedule", "Lihat jadwal pemakai dalam rentang tanggal.", "from", "yyyy-MM-dd", "to", "yyyy-MM-dd, termasuk tanggal ini, paling jauh 31 hari dari from"),
            Tool("add_schedule", "Tambah jadwal atau pengingat. Pemakai diberi tahu 10 menit sebelumnya dan tepat waktu.", "title", "Judul singkat", "at", "Waktu setempat, yyyy-MM-ddTHH:mm", "repeat", "none|daily|workdays|weekly"),
            Tool("remove_schedule", "Hapus satu jadwal. Ambil id dari list_schedule.", "id", "id jadwal"),
            Tool("complete_schedule", "Tandai satu jadwal selesai untuk hari ini.", "id", "id jadwal"),
            Tool("do_trick", "Lakukan aksi kucing di layar.", "trick", "ball|food|nap|box|fish|roll|house|window|walk|stretch|groom|scratch") };

        public void Ask(string text, Action<string> say)
        {
            if (Busy) { say("Sebentar, aku masih mikir yang tadi."); return; } Busy = true;
            var msgs = new ArrayList(); foreach (var p in past) { msgs.Add(Said("user", p[0])); msgs.Add(Said("model", p[1])); }
            msgs.Add(Said("user", "[" + Clock().ToString("dddd, yyyy-MM-dd HH:mm", Agenda.Id) + "]\n" + text)); Turn(msgs, 0, a => { Busy = false; Remember(text, a); say(a); }, a => { Busy = false; say(a); });
        }

        static object Said(string role, string text) { return Obj("role", role, "parts", new object[] { Obj("text", text) }); }

        void Turn(ArrayList msgs, int depth, Action<string> done, Action<string> fail)
        {
            string model = Model, send = json.Serialize(Obj("systemInstruction", Obj("parts", new object[] { Obj("text", System_) }), "contents", msgs, "tools", new object[] { Obj("functionDeclarations", Tools) }, "generationConfig", Obj("maxOutputTokens", 8192, "thinkingConfig", Obj("thinkingLevel", "LOW"))));
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string err = null; Dictionary<string, object> r = null; try { r = json.Deserialize<Dictionary<string, object>>(Send(model, send)); } catch (WebException e) { err = Explain(e); } catch (ArgumentException) { err = "Jawaban servernya aneh. Coba lagi, ya."; } catch (InvalidOperationException) { err = "Jawaban servernya aneh. Coba lagi, ya."; }
                ui.Enqueue(() => { if (err != null) fail(err); else Read(r, msgs, depth, done, fail); });
            });
        }

        void Read(Dictionary<string, object> r, ArrayList msgs, int depth, Action<string> done, Action<string> fail)
        {
            object v; var list = r != null && r.TryGetValue("candidates", out v) ? v as ArrayList : null; if (list == null || list.Count == 0) { fail(r != null && r.ContainsKey("promptFeedback") ? "Yang itu aku nggak bisa bantu." : "Jawabannya kosong. Coba lagi, ya."); return; }
            var c = (Dictionary<string, object>)list[0]; string stop = c.TryGetValue("finishReason", out v) ? v as string : ""; var content = c.TryGetValue("content", out v) ? v as Dictionary<string, object> : null; var raw = content != null && content.TryGetValue("parts", out v) ? v as ArrayList : null;
            if (stop != "STOP" && stop != "MAX_TOKENS") { fail(stop == "SAFETY" || stop == "PROHIBITED_CONTENT" || stop == "BLOCKLIST" || stop == "SPII" || stop == "RECITATION" ? "Yang itu aku nggak bisa bantu." : "Aku salah tangkap. Coba bilang dengan cara lain."); return; }
            var parts = raw == null ? new List<Dictionary<string, object>>() : raw.Cast<Dictionary<string, object>>().ToList(); var calls = parts.Where(p => p.ContainsKey("functionCall")).Select(p => (Dictionary<string, object>)p["functionCall"]).ToList();
            string text = string.Concat(parts.Where(p => p.ContainsKey("text") && !(p.TryGetValue("thought", out v) && true.Equals(v))).Select(p => (string)p["text"])).Trim();
            if (calls.Count == 0 || stop != "STOP") { if (text == "") fail("Jawabannya kosong. Coba lagi, ya."); else done(text); return; } if (depth >= 6) { fail("Kebanyakan langkah, aku capek. Coba pecah permintaannya."); return; }
            content["role"] = "model"; msgs.Add(content); var results = new ArrayList();      // goes back unchanged, thought signatures included
            foreach (var call in calls) { bool bad; string name = (string)call["name"], o = Run(name, (call.TryGetValue("args", out v) ? v as Dictionary<string, object> : null) ?? new Dictionary<string, object>(), out bad); var res = Obj("name", name, "response", Obj(bad ? "error" : "output", o)); if (call.TryGetValue("id", out v)) res["id"] = v; results.Add(Obj("functionResponse", res)); }
            msgs.Add(Obj("role", "user", "parts", results)); Turn(msgs, depth + 1, done, fail);
        }

        string Run(string name, Dictionary<string, object> a, out bool bad)
        {
            Func<string, string> g = k => { object v; return a.TryGetValue(k, out v) ? Convert.ToString(v, CultureInfo.InvariantCulture) : ""; }; bad = false; var now = Clock(); DateTime d1, d2; Entry e;
            switch (name)
            {
                case "open_app": { string o = Apps.Open(g("name")); if (o != null) return "Terbuka: " + o; break; }
                case "open_url": if (Apps.Web(g("url"))) return "Terbuka di browser."; break;
                case "list_schedule":
                    if (!Day(g("from"), "yyyy-MM-dd", out d1) || !Day(g("to"), "yyyy-MM-dd", out d2)) break; var sb = new StringBuilder(); for (int i = 0; i < 31 && d1.AddDays(i) <= d2; i++) foreach (var x in Agenda.On(d1.AddDays(i))) sb.AppendLine(Agenda.Key(d1.AddDays(i)) + " " + x.Clock + " | " + x.Title + " | id " + x.Id + (x.DoneOn(d1.AddDays(i)) ? " | selesai" : "")); return sb.Length == 0 ? "Kosong." : sb.ToString();
                case "add_schedule":
                    Repeat rp = g("repeat") == "daily" ? Repeat.Daily : g("repeat") == "workdays" ? Repeat.Workdays : g("repeat") == "weekly" ? Repeat.Weekly : Repeat.None;
                    if (g("title").Trim() == "" || !Day(g("at"), "yyyy-MM-ddTHH:mm", out d1)) break; if (rp == Repeat.None && d1 < now) { bad = true; return "Waktunya sudah lewat."; } e = Agenda.Add(g("title"), d1, rp, false, false); return "Tercatat dengan id " + e.Id;
                case "remove_schedule": e = Agenda.ById(g("id")); if (e == null) break; Agenda.Remove(e); return "Terhapus: " + e.Title + ". Pemakai bisa bilang \"balikin\"."; 
                case "complete_schedule": e = Agenda.ById(g("id")); if (e == null) break; Agenda.SetDone(e, now, true); return "Selesai: " + e.Title;
                case "do_trick": if (Helper.Tricks.ContainsValue(g("trick"))) { if (Pet != null) Pet(g("trick")); return "Oke."; } break;
            }
            bad = true; return "Gagal: tidak ditemukan atau isiannya tidak sah.";
        }
        static bool Day(string s, string f, out DateTime d) { return DateTime.TryParseExact(s, f, CultureInfo.InvariantCulture, DateTimeStyles.None, out d); }

        string Post(string model, string body)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; var q = (HttpWebRequest)WebRequest.Create(Url + model + ":generateContent"); q.Method = "POST"; q.ContentType = "application/json"; q.Timeout = q.ReadWriteTimeout = 90000; q.Headers["x-goog-api-key"] = key;
            var b = Encoding.UTF8.GetBytes(body); using (var s = q.GetRequestStream()) s.Write(b, 0, b.Length); using (var r = q.GetResponse()) using (var t = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) return t.ReadToEnd();
        }
        static string Explain(WebException e)
        {
            var r = e.Response as HttpWebResponse; if (r == null) return e.Status == WebExceptionStatus.Timeout ? "Kelamaan, servernya nggak jawab. Coba lagi, ya." : "Internetnya lagi putus kayaknya. Perintah biasa tetap jalan, kok."; int c = (int)r.StatusCode; string m = ""; try { using (var t = new StreamReader(r.GetResponseStream())) m = t.ReadToEnd(); } catch (IOException) { } catch (WebException) { }
            if (m.Contains("API_KEY_INVALID") || c == 401) return "API key-nya ditolak Google. Kalau baru dibuat, tunggu semenit lalu coba lagi. Kalau masih, pasang ulang lewat tombol AI."; if (c == 403) return "API key-nya nggak punya izin. Cek di Google AI Studio."; if (c == 429) return "Jatah AI-nya lagi habis. Tunggu sebentar, atau pindah ke mode Hemat."; if (c == 404) return "Model AI ini sudah nggak ada. Coba ganti mode lewat tombol AI."; if (c >= 500) return "Server AI-nya lagi penuh. Coba lagi nanti."; return "AI-nya menolak permintaanku (kode " + c + ").";
        }
    }
}
