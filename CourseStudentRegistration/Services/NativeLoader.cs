using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace CourseStudentRegistration.Services
{
    /// <summary>
    /// Makes the exe work on its own. System.Data.SQLite.dll and the native SQLite engine are compiled into the exe;
    /// on start they are unpacked to %LocalAppData%\CourseManager\runtime and loaded from there.
    /// If the files already sit next to the exe, those are used and nothing is unpacked.
    /// Must run before any code that touches SQLite.
    /// </summary>
    public static class NativeLoader
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string path);

        private static string _dir;

        public static void Prepare()
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return;
            try
            {
                Assembly me = Assembly.GetExecutingAssembly();
                if (me.GetManifestResourceStream("Native.System.Data.SQLite.dll") == null) return;   // not embedded: normal loading
                string baseDir = Environment.GetEnvironmentVariable("COURSEMGR_DATA");
                if (string.IsNullOrEmpty(baseDir)) baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CourseManager");
                _dir = Path.Combine(baseDir, "runtime", me.GetName().Version.ToString());
                Extract(me, "Native.System.Data.SQLite.dll", Path.Combine(_dir, "System.Data.SQLite.dll"));
                Extract(me, "Native.x86.SQLite.Interop.dll", Path.Combine(_dir, "x86", "SQLite.Interop.dll"));
                Extract(me, "Native.x64.SQLite.Interop.dll", Path.Combine(_dir, "x64", "SQLite.Interop.dll"));
                AppDomain.CurrentDomain.AssemblyResolve += OnResolve;
                string interop = Path.Combine(_dir, Environment.Is64BitProcess ? "x64" : "x86", "SQLite.Interop.dll");
                if (File.Exists(interop)) LoadLibrary(interop);      // already loaded by name when SQLite asks for it
            }
            catch { /* the normal error message from the database start-up will explain what is missing */ }
        }

        private static Assembly OnResolve(object sender, ResolveEventArgs args)
        {
            if (args.Name.StartsWith("System.Data.SQLite,", StringComparison.OrdinalIgnoreCase))
            {
                string p = Path.Combine(_dir, "System.Data.SQLite.dll");
                if (File.Exists(p)) return Assembly.LoadFrom(p);
            }
            return null;
        }

        private static void Extract(Assembly asm, string resource, string target)
        {
            using (Stream s = asm.GetManifestResourceStream(resource))
            {
                if (s == null) return;
                if (File.Exists(target) && new FileInfo(target).Length == s.Length) return;
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                string tmp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
                using (FileStream f = File.Create(tmp)) s.CopyTo(f);
                try { if (File.Exists(target)) File.Delete(target); File.Move(tmp, target); }
                catch { if (File.Exists(tmp)) File.Delete(tmp); if (!File.Exists(target)) throw; }
            }
        }
    }
}
