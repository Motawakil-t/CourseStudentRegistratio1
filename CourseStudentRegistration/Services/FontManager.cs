using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace CourseStudentRegistration.Services
{
    /// <summary>Loads the Vazirmatn fonts that are embedded in the program, so no manual font installation is needed.</summary>
    public static class FontManager
    {
        [DllImport("gdi32.dll")]
        private static extern IntPtr AddFontMemResourceEx(IntPtr pbFont, uint cbFont, IntPtr pdv, ref uint pcFonts);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        private static extern int AddFontResourceEx(string lpszFilename, uint fl, IntPtr pdv);

        private static PrivateFontCollection _collection;
        private static FontFamily _family;
        public static bool Loaded { get; private set; }
        public static string FamilyName { get { return Loaded && _family != null ? _family.Name : Fallback.Name; } }

        // 1.0 = normal, 1.2 = large (appearance setting)
        public static float Scale = 1.0f;

        public static void Load()
        {
            if (Loaded) return;
            try
            {
                _collection = new PrivateFontCollection();
                Assembly asm = Assembly.GetExecutingAssembly();
                foreach (string name in new[] { "Fonts.Vazirmatn-400.ttf", "Fonts.Vazirmatn-700.ttf", "Fonts.Vazirmatn-800.ttf" })
                {
                    using (Stream s = asm.GetManifestResourceStream(name))
                    {
                        if (s == null) continue;
                        byte[] data = new byte[s.Length];
                        s.Read(data, 0, data.Length);
                        bool done = false;
                        if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                        {
                            // preferred: real files, registered privately for this program only (works for GDI and GDI+ text)
                            try
                            {
                                string baseDir = Environment.GetEnvironmentVariable("COURSEMGR_DATA");
                                if (string.IsNullOrEmpty(baseDir)) baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CourseManager");
                                string dir = Path.Combine(baseDir, "fonts");
                                Directory.CreateDirectory(dir);
                                string file = Path.Combine(dir, name.Substring("Fonts.".Length));
                                if (!File.Exists(file) || new FileInfo(file).Length != data.Length) File.WriteAllBytes(file, data);
                                _collection.AddFontFile(file);
                                done = AddFontResourceEx(file, 0x10, IntPtr.Zero) > 0;     // FR_PRIVATE
                            }
                            catch { done = false; }
                        }
                        if (!done)
                        {
                            IntPtr ptr = Marshal.AllocCoTaskMem(data.Length);   // must stay allocated for the life of the process
                            Marshal.Copy(data, 0, ptr, data.Length);
                            _collection.AddMemoryFont(ptr, data.Length);
                            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                            {
                                uint n = 0;
                                AddFontMemResourceEx(ptr, (uint)data.Length, IntPtr.Zero, ref n);
                            }
                        }
                    }
                }
                foreach (FontFamily f in _collection.Families)
                {
                    if (f.Name == "Vazirmatn") _family = f;
                    else if (f.Name == "Vazirmatn ExtraBold") _heavy = f;
                }
                Loaded = _family != null;
                if (Loaded)
                {
                    // make sure the font really works on this machine; otherwise use the system fallback
                    using (Font probe = new Font(_family, 10f, FontStyle.Regular, GraphicsUnit.Point)) { float h = probe.Height; }
                }
            }
            catch
            {
                Loaded = false;
                _family = null;
            }
        }

        private static FontFamily _heavy;
        private static FontFamily _fallback;
        private static FontFamily Fallback
        {
            get
            {
                if (_fallback == null)
                {
                    try { _fallback = new FontFamily("Tahoma"); } catch { _fallback = FontFamily.GenericSansSerif; }
                }
                return _fallback;
            }
        }

        private static Font Make(float pt, FontStyle style)
        {
            float size = pt * Scale;
            if (Loaded && _family != null && _family.IsStyleAvailable(style))
                return new Font(_family, size, style, GraphicsUnit.Point);
            return new Font(Fallback, size, Fallback.IsStyleAvailable(style) ? style : FontStyle.Regular, GraphicsUnit.Point);
        }

        /// <summary>Fixed-size font for printing (ignores the on-screen size setting).</summary>
        public static Font Print(float pt, bool bold)
        {
            FontStyle st = bold ? FontStyle.Bold : FontStyle.Regular;
            if (Loaded && _family != null && _family.IsStyleAvailable(st)) return new Font(_family, pt, st, GraphicsUnit.Point);
            return new Font(Fallback, pt, Fallback.IsStyleAvailable(st) ? st : FontStyle.Regular, GraphicsUnit.Point);
        }

        /// <summary>Normal text. The whole program uses a strong weight (Vazirmatn Bold) for every text.</summary>
        public static Font Regular(float pt) { return Make(pt, FontStyle.Bold); }

        /// <summary>Titles, menu and buttons: Vazirmatn ExtraBold.</summary>
        public static Font Bold(float pt)
        {
            float size = pt * Scale;
            if (Loaded && _heavy != null) return new Font(_heavy, size, FontStyle.Regular, GraphicsUnit.Point);
            return Make(pt, FontStyle.Bold);
        }
    }
}
