using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace CatPet
{
    /// <summary>Speaks using edge-tts (id-ID-ArdiNeural, Indonesian male) when available, falling back to Windows SAPI voices offline.</summary>
    class Voice
    {
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        static extern int mciSendString(string command, StringBuilder buffer, int bufferSize, IntPtr hwndCallback);

        const string MciAlias = "cattts";
        const string DefaultNeuralVoice = "id-ID-ArdiNeural";

        object sp;
        bool tried, usingMci;
        float poll;
        string edgeExe, activeFile, pendingFile, pendingFallback;
        int seq, pendingSeq;
        Process edgeProc;
        readonly object gate = new object();
        static readonly string TempDir = Path.Combine(Path.GetTempPath(), "CatPet");

        public bool Indonesian, Speaking;
        public bool On
        {
            get { return Settings.Int("voice", 0) == 1; }
            set { Settings.Set("voice", value ? "1" : "0"); if (!value) Stop(); }
        }
        public string NeuralVoice
        {
            get
            {
                string custom = Settings.Text("voiceName", "");
                if (!string.IsNullOrEmpty(custom)) return custom;
                return Settings.En ? "en-US-AndrewNeural" : DefaultNeuralVoice;
            }
        }
        public string Rate
        {
            get { return Settings.Text("voiceRate", "+0%"); }
        }
        public string Pitch
        {
            get { return Settings.Text("voicePitch", "+0Hz"); }
        }

        static object Get(object o, string n, params object[] a) { return o.GetType().InvokeMember(n, BindingFlags.GetProperty, null, o, a); }
        static object Call(object o, string n, params object[] a) { return o.GetType().InvokeMember(n, BindingFlags.InvokeMethod, null, o, a); }

        static string FindEdgeTts()
        {
            try
            {
                string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
                foreach (var dir in pathEnv.Split(';'))
                {
                    if (string.IsNullOrEmpty(dir)) continue;
                    string candidate = Path.Combine(dir.Trim(), "edge-tts.exe");
                    if (File.Exists(candidate)) return candidate;
                }
                string[] roots = {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Python"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Python")
                };
                foreach (var root in roots)
                {
                    if (!Directory.Exists(root)) continue;
                    foreach (var pyDir in Directory.GetDirectories(root, "Python*"))
                    {
                        string candidate = Path.Combine(pyDir, @"Scripts\edge-tts.exe");
                        if (File.Exists(candidate)) return candidate;
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return null;
        }

        public void Find()
        {
            tried = true;
            Indonesian = false;
            edgeExe = FindEdgeTts();
            if (edgeExe != null && NeuralVoice.StartsWith("id-", StringComparison.OrdinalIgnoreCase))
                Indonesian = true;

            try
            {
                sp = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice"));
                var cat = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpObjectTokenCategory"));
                object indo = null, englishMale = null, english = null;
                foreach (var root in new[] { @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech_OneCore\Voices", @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices" })
                {
                    try { Call(cat, "SetId", root, false); } catch (TargetInvocationException) { continue; }
                    var list = Call(cat, "EnumerateTokens", "", ""); int n = (int)Get(list, "Count");
                    for (int i = 0; i < n; i++)
                    {
                        var tok = Call(list, "Item", i);
                        string lang = ((string)Call(tok, "GetAttribute", "Language")).Split(';')[0];
                        string name = (string)Call(tok, "GetDescription", 0);
                        string gender = "";
                        try { gender = (string)Call(tok, "GetAttribute", "Gender") ?? ""; } catch (TargetInvocationException) { }
                        if (lang == "421")
                        {
                            if (indo == null || gender.Equals("Male", StringComparison.OrdinalIgnoreCase)) indo = tok;
                        }
                        else if (lang == "409")
                        {
                            if (english == null) english = tok;
                            if (englishMale == null && (gender.Equals("Male", StringComparison.OrdinalIgnoreCase) || name.Contains("David") || name.Contains("Mark")))
                                englishMale = tok;
                        }
                    }
                }
                if (indo != null) { Use(indo); Indonesian = true; }
                else if (englishMale != null) Use(englishMale);
                else if (english != null) Use(english);
            }
            catch (Exception e)
            {
                if (!(e is COMException || e is TargetInvocationException || e is ArgumentNullException || e is MissingMethodException)) throw;
                sp = null;
            }
        }

        void Use(object token) { sp.GetType().InvokeMember("Voice", BindingFlags.PutRefDispProperty, null, sp, new[] { token }); }

        static string CleanText(string text)
        {
            text = Regex.Replace(text ?? "", @"[•✓]", ",");
            text = Regex.Replace(text, @"\b(\d{1,2})\.(\d{2})\b", m => m.Groups[2].Value == "00" ? m.Groups[1].Value.TrimStart('0').PadLeft(1, '0') : m.Groups[1].Value + " " + m.Groups[2].Value);
            text = text.Replace("\r", " ").Replace("\n", ". ").Trim();
            return text;
        }

        static void TryDelete(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        void CloseMci()
        {
            if (!usingMci) return;
            mciSendString("stop " + MciAlias, null, 0, IntPtr.Zero);
            mciSendString("close " + MciAlias, null, 0, IntPtr.Zero);
            usingMci = false;
            TryDelete(activeFile);
            activeFile = null;
        }

        void PlayMci(string mp3Path)
        {
            CloseMci();
            StopSapi();
            string openCmd = "open \"" + mp3Path + "\" type mpegvideo alias " + MciAlias;
            if (mciSendString(openCmd, null, 0, IntPtr.Zero) == 0 &&
                mciSendString("play " + MciAlias, null, 0, IntPtr.Zero) == 0)
            {
                activeFile = mp3Path;
                usingMci = true;
                Speaking = true;
                poll = .25f;
            }
            else
            {
                TryDelete(mp3Path);
            }
        }

        void SaySapi(string text)
        {
            if (sp == null || string.IsNullOrEmpty(text)) return;
            CloseMci();
            try
            {
                Call(sp, "Speak", "<pitch absmiddle=\"-2\"/><rate absspeed=\"0\"/>" + System.Security.SecurityElement.Escape(text), 1 | 2 | 8);
                Speaking = true;
                poll = .3f;
            }
            catch (TargetInvocationException) { sp = null; }
        }

        void StopSapi()
        {
            if (sp != null)
                try { Call(sp, "Speak", "", 1 | 2); } catch (TargetInvocationException) { }
        }

        public void Say(string text)
        {
            if (!On) return;
            if (!tried) Find();
            text = CleanText(text);
            if (string.IsNullOrEmpty(text)) return;

            Stop();
            int mySeq = Interlocked.Increment(ref seq);

            if (edgeExe != null)
            {
                string exe = edgeExe, voice = NeuralVoice, rate = Rate, pitch = Pitch;
                ThreadPool.QueueUserWorkItem(_ => SynthesizeEdge(mySeq, exe, voice, rate, pitch, text));
                return;
            }
            SaySapi(text);
        }

        void SynthesizeEdge(int mySeq, string exe, string voice, string rate, string pitch, string text)
        {
            string txtFile = null, mp3File = null;
            try
            {
                Directory.CreateDirectory(TempDir);
                txtFile = Path.Combine(TempDir, "tts_" + mySeq + ".txt");
                mp3File = Path.Combine(TempDir, "tts_" + mySeq + ".mp3");
                File.WriteAllText(txtFile, text, new UTF8Encoding(false));

                var psi = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = "-f \"" + txtFile + "\" -v " + voice + " --rate=" + rate + " --pitch=" + pitch + " --write-media \"" + mp3File + "\" --no-progress",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                Process proc = Process.Start(psi);
                lock (gate)
                {
                    if (mySeq != seq) { try { proc.Kill(); } catch { } TryDelete(mp3File); return; }
                    edgeProc = proc;
                }
                bool exited = proc.WaitForExit(15000);
                lock (gate)
                {
                    if (edgeProc == proc) edgeProc = null;
                }
                if (!exited) { try { proc.Kill(); } catch { } TryDelete(mp3File); }
                else if (proc.ExitCode == 0 && File.Exists(mp3File) && new FileInfo(mp3File).Length > 0)
                {
                    lock (gate)
                    {
                        if (mySeq == seq)
                        {
                            TryDelete(pendingFile);
                            pendingFile = mp3File;
                            pendingFallback = null;
                            pendingSeq = mySeq;
                            mp3File = null;
                        }
                    }
                    return;
                }
            }
            catch { }
            finally
            {
                TryDelete(txtFile);
                TryDelete(mp3File);
            }

            // Fallback to SAPI if edge-tts fails or is offline
            lock (gate)
            {
                if (mySeq == seq && pendingFile == null)
                {
                    pendingFallback = text;
                    pendingSeq = mySeq;
                }
            }
        }

        public void Stop()
        {
            Interlocked.Increment(ref seq);
            lock (gate)
            {
                if (edgeProc != null)
                {
                    try { if (!edgeProc.HasExited) edgeProc.Kill(); } catch { }
                    edgeProc = null;
                }
                TryDelete(pendingFile);
                pendingFile = null;
                pendingFallback = null;
            }
            CloseMci();
            StopSapi();
            Speaking = false;
        }

        public void Tick(float dt)
        {
            string readyFile = null, fallback = null;
            lock (gate)
            {
                if (pendingSeq == seq)
                {
                    if (pendingFile != null) { readyFile = pendingFile; pendingFile = null; }
                    else if (pendingFallback != null) { fallback = pendingFallback; pendingFallback = null; }
                }
                else
                {
                    TryDelete(pendingFile);
                    pendingFile = null;
                    pendingFallback = null;
                }
            }
            if (readyFile != null) { PlayMci(readyFile); return; }
            if (fallback != null) { SaySapi(fallback); return; }

            if (!Speaking || (poll -= dt) > 0) return;
            poll = .15f;

            if (usingMci)
            {
                var buf = new StringBuilder(64);
                int rc = mciSendString("status " + MciAlias + " mode", buf, buf.Capacity, IntPtr.Zero);
                string mode = rc == 0 ? buf.ToString().Trim().ToLowerInvariant() : "";
                if (mode != "playing" && mode != "seeking")
                {
                    CloseMci();
                    Speaking = false;
                }
                return;
            }

            try
            {
                Speaking = sp != null && Convert.ToInt32(Get(Get(sp, "Status"), "RunningState"), CultureInfo.InvariantCulture) == 2;
            }
            catch (TargetInvocationException)
            {
                Speaking = false;
            }
        }
    }
}
