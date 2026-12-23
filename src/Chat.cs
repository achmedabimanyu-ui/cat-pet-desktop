using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CatPet
{
    /// <summary>Where you tell the cat what to do. A drawn window with one real text box on top, so typing, pasting and Windows dictation all work.</summary>
    class Chat : LayeredWindow
    {
        class Line { public bool Me; public string Text; public SizeF Size; public float Age; }
        class Hot { public string Id; public RectangleF R; public Action Do; }
        /// <summary>Never asks WinForms for its default font: that lookup makes GDI+ scan every installed font, which takes seconds.</summary>
        class Txt : TextBox { static readonly Font first = Type_.Px(Type_.Regular, 14); Font mine; public override Font Font { get { return mine ?? first; } set { base.Font = value; mine = value; } } }
        class Input : Form
        {
            public readonly TextBox Box = new Txt { BorderStyle = BorderStyle.None, MaxLength = 600, ShortcutsEnabled = true };
            public override Font Font { get { return Box.Font; } set { } }
            public Input() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; AutoScaleMode = AutoScaleMode.None; Text = "CatPet chat"; BackColor = Box.BackColor = Ui.Tint; Box.ForeColor = Ui.Text; Controls.Add(Box); }
            protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80; return c; } }
            protected override void WndProc(ref Message m) { if (m.Msg == 0x02E0) return; base.WndProc(ref m); }
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);

        const float W0 = 336, H0 = 424, Edge = 20, Pad = 14, Head = 66, Foot = 62;
        readonly List<Line> lines = new List<Line>(); readonly List<Hot> hots = new List<Hot>(); readonly Dictionary<string, float> ease = new Dictionary<string, float>(); readonly Input input = new Input(); readonly Rig face = new Rig(); readonly List<string> typed = new List<string>(); int typedAt;
        Fonts f; Font boxFont; float s = 1, scroll, scrollTo, dtNow, t, total, still; Spring pop; bool open, dirty, moving, setup, dragging; string hover, down; Point at, grab; IntPtr before;
        public Helper Helper; public Voice Voice; public Ai Ai; public Action HotKey; public Action<string> Spoke;
        public bool Open { get { return open || pop.X > .04f; } } public bool Thinking { get { return Ai.Busy; } }
        public bool NeedsFrames { get { return Open && (dirty || moving || Ai.Busy || Math.Abs(pop.X - (open ? 1 : 0)) > .002f); } }

        public Chat()
        {
            input.Box.KeyDown += (o, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Submit(); }
                else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; if (setup) Setup(false); else Shut(); }
                else if (e.KeyCode == Keys.Up && !setup && typed.Count > 0) { e.SuppressKeyPress = true; typedAt = Math.Max(0, typedAt - 1); input.Box.Text = typed[typedAt]; input.Box.SelectionStart = 999; }
            };
            input.Box.TextChanged += (o, e) => dirty = true;
        }
        public void StartHotKey() { RegisterHotKey(Handle, 1, 0x4000 | 1 | 2, (uint)Keys.M); }   // Ctrl+Alt+M
        protected override void WndProc(ref Message m) { if (m.Msg == 0x0312 && HotKey != null) HotKey(); base.WndProc(ref m); }
        protected override void Dispose(bool d) { if (IsHandleCreated) UnregisterHotKey(Handle, 1); if (d) input.Dispose(); base.Dispose(d); }

        public void OpenAt(Point p, string prefill)
        {
            var area = Screen.FromPoint(p).WorkingArea; float ns = Math.Min(Native.ScaleAt(p) * .96f, (area.Height - 16) / (H0 + 16));
            if (f == null || ns != s) { s = ns; if (f != null) f.Dispose(); f = new Fonts(s); boxFont = Type_.Px(Type_.Regular, 14 * s); input.Box.Font = boxFont; }
            SetCanvas((int)((W0 + Edge * 2) * s) + 1, (int)((H0 + Edge * 2) * s) + 1); foreach (var l in lines) Measure_(l);
            float x = p.X - W * .5f, y = p.Y - H + (Edge - 6) * s; if (y < area.Top - Edge * s) { y = p.Y - H * .5f; x = p.X + W + 60 * s < area.Right ? p.X + 50 * s : p.X - W - 50 * s; }
            at = new Point((int)M.Clamp(x, area.Left - 12 * s, area.Right - W + 12 * s), (int)M.Clamp(y, area.Top - 12 * s, area.Bottom - H + 12 * s)); before = Native.GetForegroundWindow();
            if (!open) { pop = new Spring(.55f); pop.V = 4; } open = true; dirty = true; ease.Clear(); scroll = scrollTo = 0; Setup(false); if (prefill != null) input.Box.Text = prefill;
        }
        public void Shut() { if (!open) return; bool mine = Native.GetForegroundWindow() == input.Handle; open = false; input.Hide(); if (mine && before != IntPtr.Zero) Native.SetForegroundWindow(before); }

        void PlaceInput()
        {
            float x = at.X + (Edge + Pad + 16) * s, w = (W0 - Pad * 2 - 16 - 82) * s, h = input.Box.PreferredHeight, y = at.Y + (Edge + H0 - Foot + 8 + 20) * s - h / 2; input.SetBounds((int)x, (int)y, (int)w, (int)h + 1); input.Box.SetBounds(0, 0, (int)w, (int)h);
        }
        void Setup(bool on)
        {
            setup = on; input.Box.Text = ""; input.Box.UseSystemPasswordChar = on; SendMessage(input.Box.Handle, 0x1501, (IntPtr)1, on ? "Tempel API key, lalu Enter" : "Suruh apa aja…"); dirty = true;
        }

        void Submit()
        {
            string q = input.Box.Text.Trim(); if (q == "") return; input.Box.Text = "";
            if (setup)
            {
                if (q.Length < 30 || !q.All(c => c < 128 && (char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.'))) { Setup(false); Add(false, "Itu kayaknya bukan API key. Salin utuh dari Google AI Studio, ya."); return; }
                Ai.SetKey(q); Setup(false); Add(false, "Otak AI terpasang. Coba tanya apa aja."); return;
            }
            Send(q);
        }
        public void Send(string q)
        {
            if (typed.Count == 0 || typed[typed.Count - 1] != q) typed.Add(q); typedAt = typed.Count; Add(true, q); Helper.Ask(q, a => { Add(false, a); if (Spoke != null) Spoke(a); });
        }
        void Add(bool me, string text) { var l = new Line { Me = me, Text = text }; if (f != null) Measure_(l); lines.Add(l); if (lines.Count > 60) lines.RemoveAt(0); scrollTo = 0; dirty = true; }
        void Measure_(Line l) { var z = Ui.Measure(G, l.Text, f.Body, 216, s); l.Size = new SizeF(z.Width + 24, z.Height + 17); }

        public void Tick(float dt)
        {
            if (!Open) { if (IsShown) Conceal(); return; } bool draw = NeedsFrames; t += dt; dtNow = dt;
            if (dragging) { var m = MousePosition; at.X += m.X - grab.X; at.Y += m.Y - grab.Y; grab = m; PlaceInput(); draw = true; if ((MouseButtons & MouseButtons.Left) == 0) dragging = false; }
            int n = (int)Math.Ceiling(dt / .0085f); for (int i = 0; i < n; i++) pop.Step(open ? 1 : 0, open ? 19 : 30, open ? .72f : 1, dt / n); face.LookX = .3f; face.LookY = Ai.Busy ? -.8f : .5f; if (Voice.Speaking && face.Act != Act.Talk) face.Do(Act.Talk); else if (!Voice.Speaking && face.Act == Act.Talk) face.Do(Act.None); face.Step(dt);
            if (open && !input.Visible && pop.X > .93f) { PlaceInput(); input.Show(); input.Activate(); Native.SetForegroundWindow(input.Handle); input.Box.Focus(); input.Box.SelectionStart = 999; }
            still += dt; if (!draw && still < (Voice.Speaking ? .05f : .16f)) return; still = 0; Render(); dirty = false; Present(at.X, at.Y, M.Clamp((pop.X - .3f) * 2, 0, 1));
        }

        // ------------------------------------------------------------ drawing

        float Zone(string id, RectangleF r, Action a) { hots.Add(new Hot { Id = id, R = r, Do = a }); float v, to = hover == id ? 1 : 0; ease.TryGetValue(id, out v); v += (to - v) * (1 - (float)Math.Exp(-17 * dtNow)); if (Math.Abs(v - to) < .015f) v = to; else moving = true; ease[id] = v; return v; }
        void T(string x, Font fo, Color c, float l, float tp, float w, float h, StringAlignment a) { Ui.Str(G, x, fo, c, new RectangleF(l, tp, w, h), s, a, false); }
        void Round_(string id, string icon, float cx, float cy, bool on, Action a) { float hv = Zone(id, new RectangleF(cx - 16, cy - 16, 32, 32), a); Ui.Fill(G, new RectangleF(cx - 15, cy - 15, 30, 30), 15, Bubble.Mix(on ? Ink.Lime : Ui.Tint, on ? Ink.LimeDeep : Color.FromArgb(224, 227, 198), hv)); Ui.Icon(G, icon, cx, cy, 16, Ink.Black); }

        void Render()
        {
            var g = G; moving = false; hots.Clear(); g.ResetTransform(); g.ResetClip(); g.Clear(Color.Transparent); g.ScaleTransform(s, s); float ox = Edge + W0 / 2, oy = Edge + H0; g.TranslateTransform(ox, oy); g.ScaleTransform(pop.X, pop.X); g.TranslateTransform(-ox + Edge, -oy + Edge);
            var card = new RectangleF(0, 0, W0, H0); Ui.Shadow(g, card, 26); using (var p = Ui.Round(card, 26)) using (var hair = new Pen(Ui.Hair, 2 / s)) g.DrawPath(hair, p); Ui.Fill(g, card, 26, Ink.Cream);
            Header(); var st = g.Save(); g.SetClip(new RectangleF(0, Head, W0, H0 - Head - Foot), CombineMode.Intersect); if (setup) SetupPage(); else Talk(); g.Restore(st); Footer();
        }
        void Header()
        {
            var g = G; var c = new RectangleF(Pad, 12, 42, 42); Ui.Fill(g, c, 15, Ink.Lime); var st = g.Save(); g.SetClip(new RectangleF(Pad - 4, 0, 50, 54), CombineMode.Intersect); face.Portrait(g, c.X + 21, 41, .36f); g.Restore(st);
            T(Settings.Name, f.Title, Ui.Text, 66, 14, 120, 20, StringAlignment.Near); T(Ai.Busy ? "Lagi mikir…" : Ai.Ready ? (Ai.Model == Ai.Best ? "Otak AI: Pintar" : "Otak AI: Hemat") : "Siap disuruh", f.Small, Ui.Soft, 66, 33, 130, 16, StringAlignment.Near);
            Round_("voice", Voice.On ? "voice" : "voiceoff", W0 - 110, 33, Voice.On, ToggleVoice); Round_("ai", "groom", W0 - 72, 33, Ai.Ready || setup, () => Setup(!setup)); Round_("close", "close", W0 - 34, 33, false, Shut);
        }
        void Talk()
        {
            float y = H0 - Foot - 8 + scroll, limit = Head - 10; scroll += (scrollTo - scroll) * (1 - (float)Math.Exp(-20 * dtNow)); if (Math.Abs(scroll - scrollTo) > .4f) moving = true; else scroll = scrollTo;
            if (Ai.Busy) { y -= 34; Ui.Fill(G, new RectangleF(Pad, y, 58, 30), 15, Ui.Tint); for (int i = 0; i < 3; i++) { float b = Math.Max(0, M.Sin(t * 6 - i * .8f)); Ui.Fill(G, new RectangleF(Pad + 16 + i * 10, y + 12 - b * 4, 6, 6), 3, Ui.Soft); } y -= 6; }
            total = 0;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                var l = lines[i]; l.Age += dtNow; float k = M.Smooth(l.Age / .22f); if (k < 1) moving = true; total += l.Size.Height + 7; y -= l.Size.Height * k; if (y < limit - 400) { continue; }
                var r = new RectangleF(l.Me ? W0 - Pad - l.Size.Width + (1 - k) * 30 : Pad - (1 - k) * 30, y, l.Size.Width, l.Size.Height); if (r.Bottom > Head) { Ui.Fill(G, r, Math.Min(17, r.Height / 2), l.Me ? Ink.Black : Ui.Tint); Ui.Str(G, l.Text, f.Body, l.Me ? Ink.Lime : Ui.Text, new RectangleF(r.X + 12, r.Y + 8, 216, r.Height), s, StringAlignment.Near, true); }
                y -= 7 * k;
            }
            if (lines.Count == 0)
            {
                T("Mau nyuruh apa?", f.Big, Ui.Text, 0, Head + 26, W0, 30, StringAlignment.Center); T("Ketik biasa aja, atau pilih contoh:", f.Body, Ui.Soft, 0, Head + 56, W0, 20, StringAlignment.Center);
                string[] ex = { "app", "Hari ini ada jadwal apa aja?", "window", "Buka Chrome", "nap", "Timer 25 menit", "play", "Kamu bisa apa aja?" };
                for (int i = 0; i < 4; i++) { string q = ex[i * 2 + 1]; var r = new RectangleF(Pad + 10, Head + 88 + i * 46, W0 - Pad * 2 - 20, 39); float hv = Zone("ex" + i, r, () => Send(q)); Ui.Fill(G, RectangleF.Inflate(r, hv, hv), 15, Bubble.Mix(Ui.Tint, Ink.Lime, hv)); Ui.Icon(G, ex[i * 2], r.X + 22, r.Y + 19.5f, 18, Ink.Black); T(q, f.Button, Ui.Text, r.X + 42, r.Y, 230, 38, StringAlignment.Near); }
            }
        }
        void SetupPage()
        {
            float y = Head + 14; T("Otak AI", f.Big, Ui.Text, Pad + 8, y, 200, 28, StringAlignment.Near);
            Ui.Str(G, "Dengan AI, aku bisa ngobrol bebas dan ngerti perintah yang ribet. Aku pakai Google Gemini: ada jatah gratis, cukup API key dari akun Google-mu. Perintah biasa tetap offline.", f.Body, Ui.Soft, new RectangleF(Pad + 8, y + 32, W0 - Pad * 2 - 16, 80), s, StringAlignment.Near, true);
            Ui.Str(G, "Pesan ke AI, obrolan terakhir, dan jadwal yang perlu dilihat akan terkirim ke Google. Di jatah gratis, Google boleh memakainya untuk melatih produknya, jadi jangan kirim rahasia.", f.Body, Ui.Soft, new RectangleF(Pad + 8, y + 112, W0 - Pad * 2 - 16, 80), s, StringAlignment.Near, true);
            float w = W0 - Pad * 2 - 16, x = Pad + 8, by = y + 195;
            if (!Ai.Ready) { Wide("getkey", new RectangleF(x, by, w, 36), "Ambil API key di Google AI Studio", true, () => Apps.Web("https://aistudio.google.com/apikey")); T("Lalu tempel di kotak bawah. Disimpan terenkripsi.", f.Small, Ui.Soft, x, by + 42, w, 18, StringAlignment.Center); }
            else { float half = (w - 8) / 2; Wide("best", new RectangleF(x, by, half, 36), "Pintar (Flash)", Ai.Model == Ai.Best, () => Ai.Model = Ai.Best); Wide("cheap", new RectangleF(x + half + 8, by, half, 36), "Hemat (Lite)", Ai.Model == Ai.Cheap, () => Ai.Model = Ai.Cheap); Wide("drop", new RectangleF(x, by + 44, w, 34), "Cabut API key", false, () => { Ai.SetKey(null); }); }
        }
        void Wide(string id, RectangleF r, string text, bool strong, Action a) { float hv = Zone(id, r, a); Ui.Fill(G, RectangleF.Inflate(r, hv, hv), 18, strong ? Bubble.Mix(Ink.Black, Color.FromArgb(58, 60, 48), hv) : Bubble.Mix(Ui.Tint, Color.FromArgb(224, 227, 198), hv)); T(text, f.Button, strong ? Ink.Lime : Ui.Text, r.X, r.Y - .5f, r.Width, r.Height, StringAlignment.Center); }
        void Footer()
        {
            var r = new RectangleF(Pad, H0 - Foot + 8, W0 - Pad * 2, 40); Ui.Fill(G, r, 20, Ui.Tint); float cy = r.Y + 20; if (!setup) { float hv = Zone("mic", new RectangleF(r.Right - 74, r.Y, 34, 40), Dictate); Ui.Icon(G, "mic", r.Right - 57, cy, 18 + hv * 2, Bubble.Mix(Ui.Soft, Ink.Black, hv)); }
            bool any = input.Box.TextLength > 0; float h2 = Zone("send", new RectangleF(r.Right - 38, r.Y, 38, 40), Submit); Ui.Fill(G, new RectangleF(r.Right - 36 - h2, r.Y + 4 - h2, 32 + h2 * 2, 32 + h2 * 2), 16 + h2, any ? Ink.Black : Color.FromArgb(214, 216, 196)); Ui.Icon(G, "up", r.Right - 20, cy, 17, any ? Ink.Lime : Ink.Cream);
        }

        void ToggleVoice()
        {
            Voice.On = !Voice.On; if (!Voice.On) return; Voice.Find();
            if (!Settings.En && !Voice.Indonesian) Add(false, "Suara nyala, tapi Windows-mu belum punya suara Indonesia, jadi logatku bakal aneh. Pasang lewat Pengaturan > Waktu & bahasa > Ucapan > Tambah suara > Indonesia, lalu nyalakan ulang aku.");
            Voice.Say(Settings.T("Hi, I'm " + Settings.Name + ".", "Halo, aku " + Settings.Name + "."));
        }
        /// <summary>Opens Windows' own voice typing for the text box.</summary>
        void Dictate() { input.Activate(); input.Box.Focus(); Native.keybd_event(0x5B, 0, 0, IntPtr.Zero); Native.keybd_event(0x48, 0, 0, IntPtr.Zero); Native.keybd_event(0x48, 0, 2, IntPtr.Zero); Native.keybd_event(0x5B, 0, 2, IntPtr.Zero); }

        Hot Hit(Point p) { float x = p.X / s - Edge, y = p.Y / s - Edge; return hots.LastOrDefault(h => h.R.Contains(x, y)); }
        protected override void OnMouseMove(MouseEventArgs e) { var h = Hit(e.Location); string id = h == null ? null : h.Id; if (id != hover) { hover = id; dirty = true; Cursor = id != null ? Cursors.Hand : Cursors.Default; } }
        protected override void OnMouseLeave(EventArgs e) { if (hover != null) { hover = null; dirty = true; } }
        protected override void OnMouseDown(MouseEventArgs e) { var h = Hit(e.Location); down = h == null ? null : h.Id; if (h == null && e.Y / s - Edge < Head) { dragging = true; grab = MousePosition; } }
        protected override void OnMouseUp(MouseEventArgs e) { var h = Hit(e.Location); if (open && h != null && h.Id == down) { h.Do(); dirty = true; if (open) { input.Activate(); input.Box.Focus(); } } down = null; }
        protected override void OnMouseWheel(MouseEventArgs e) { scrollTo = M.Clamp(scrollTo + e.Delta * .4f, 0, Math.Max(0, total - (H0 - Head - Foot - 20))); dirty = true; }
    }
}
