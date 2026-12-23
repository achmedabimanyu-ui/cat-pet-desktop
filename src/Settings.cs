using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Win32;

namespace CatPet
{
    /// <summary>Plain key=value file in %APPDATA%\CatPet. Nothing leaves the computer.</summary>
    static class Settings
    {
        static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CatPet"), File_ = Path.Combine(Dir, "settings.ini");
        static readonly Dictionary<string, string> D = new Dictionary<string, string>();
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static void Load()
        {
            try { foreach (var l in File.ReadAllLines(File_)) { int i = l.IndexOf('='); if (i > 0) D[l.Substring(0, i)] = l.Substring(i + 1); } } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        static string Get(string k, string d) { string v; return D.TryGetValue(k, out v) ? v : d; }
        public static void Set(string k, string v)
        {
            D[k] = v;
            try { Directory.CreateDirectory(Dir); var l = new List<string>(); foreach (var e in D) l.Add(e.Key + "=" + e.Value); File.WriteAllLines(File_, l.ToArray()); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        public static string Text(string k, string d) { return Get(k, d); }
        public static int Int(string k, int d) { int v; return int.TryParse(Get(k, ""), out v) ? v : d; }
        public static readonly float[] Sizes = { .42f, .56f, .74f, 1f };
        public static float Size { get { float v; return float.TryParse(Get("size", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? M.Clamp(v, .3f, 2) : Sizes[1]; } set { Set("size", value.ToString(CultureInfo.InvariantCulture)); } }
        public static string Name { get { return Get("name", "Miko"); } }
        public static string Lang { get { var l = Get("lang", "en").ToLowerInvariant(); return l == "id" ? "id" : "en"; } set { Set("lang", value == "id" ? "id" : "en"); } }
        public static bool En { get { return Lang == "en"; } }
        public static string T(string en, string id) { return En ? en : id; }

        static string Today { get { return DateTime.Now.ToString("yyyy-MM-dd"); } }
        public static int Glasses { get { return Get("glassday", "") == Today ? Int("glasses", 0) : 0; } }
        public static int AddGlass() { int n = Glasses + 1; Set("glassday", Today); Set("glasses", n.ToString()); return n; }

        public static bool AutoStart
        {
            get { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("CatPet") != null; }
            set { using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) { if (value) k.SetValue("CatPet", "\"" + System.Windows.Forms.Application.ExecutablePath + "\""); else k.DeleteValue("CatPet", false); } }
        }
    }
}
