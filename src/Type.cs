using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;

namespace CatPet
{
    /// <summary>
    /// Loads only the Segoe UI files we need. Asking GDI+ for a font by name makes it scan every installed font first,
    /// which can burn seconds of CPU at startup on a PC with many fonts.
    /// </summary>
    static class Type_
    {
        static PrivateFontCollection keepA, keepB, keepC;    // must outlive the fonts
        public static readonly FontFamily Regular = Load("segoeui.ttf", ref keepA), Semibold = Load("seguisb.ttf", ref keepB), Black = Load("seguibl.ttf", ref keepC);

        static FontFamily Load(string file, ref PrivateFontCollection keep)
        {
            try { keep = new PrivateFontCollection(); keep.AddFontFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), file)); return keep.Families[0]; }
            catch (Exception) { return FontFamily.GenericSansSerif; }
        }
        public static Font Px(FontFamily f, float size) { return new Font(f, size, f.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold, GraphicsUnit.Pixel); }
    }
}
