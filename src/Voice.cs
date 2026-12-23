using System;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace CatPet
{
    /// <summary>Speaks with the voices installed in Windows (no download, works offline). Prefers an Indonesian one.</summary>
    class Voice
    {
        object sp; bool tried; float poll; public bool Indonesian, Speaking; public bool On { get { return Settings.Int("voice", 0) == 1; } set { Settings.Set("voice", value ? "1" : "0"); if (!value) Stop(); } }
        static object Get(object o, string n, params object[] a) { return o.GetType().InvokeMember(n, BindingFlags.GetProperty, null, o, a); }
        static object Call(object o, string n, params object[] a) { return o.GetType().InvokeMember(n, BindingFlags.InvokeMethod, null, o, a); }

        public void Find()
        {
            tried = true; Indonesian = false;
            try
            {
                sp = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice")); var cat = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpObjectTokenCategory")); object english = null;
                foreach (var root in new[] { @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech_OneCore\Voices", @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices" })
                {
                    try { Call(cat, "SetId", root, false); } catch (TargetInvocationException) { continue; }
                    var list = Call(cat, "EnumerateTokens", "", ""); int n = (int)Get(list, "Count");
                    for (int i = 0; i < n; i++)
                    {
                        var tok = Call(list, "Item", i); string lang = ((string)Call(tok, "GetAttribute", "Language")).Split(';')[0], name = (string)Call(tok, "GetDescription", 0);
                        if (lang == "421") { Use(tok); Indonesian = true; return; } if (lang == "409" && (english == null || name.Contains("Zira"))) english = tok;
                    }
                }
                if (english != null) Use(english);
            }
            catch (Exception e) { if (!(e is COMException || e is TargetInvocationException || e is ArgumentNullException || e is MissingMethodException)) throw; sp = null; }
        }
        void Use(object token) { sp.GetType().InvokeMember("Voice", BindingFlags.PutRefDispProperty, null, sp, new[] { token }); }

        public void Say(string text)
        {
            if (!On) return; if (!tried) Find(); if (sp == null) return;
            text = Regex.Replace(text, @"[•✓]", ","); text = Regex.Replace(text, @"\b(\d{1,2})\.(\d{2})\b", m => m.Groups[2].Value == "00" ? m.Groups[1].Value.TrimStart('0').PadLeft(1, '0') : m.Groups[1].Value + " " + m.Groups[2].Value).Replace("\n", ". ");
            try { Call(sp, "Speak", "<pitch absmiddle=\"5\"/><rate absspeed=\"1\"/>" + System.Security.SecurityElement.Escape(text), 1 | 2 | 8); Speaking = true; poll = .3f; } catch (TargetInvocationException) { sp = null; }   // async, drop what is still being said, XML
        }
        public void Stop() { if (sp != null) try { Call(sp, "Speak", "", 1 | 2); } catch (TargetInvocationException) { } Speaking = false; }
        public void Tick(float dt) { if (!Speaking || (poll -= dt) > 0) return; poll = .15f; try { Speaking = sp != null && Convert.ToInt32(Get(Get(sp, "Status"), "RunningState"), CultureInfo.InvariantCulture) == 2; } catch (TargetInvocationException) { Speaking = false; } }
    }
}
