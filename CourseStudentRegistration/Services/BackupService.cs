using System;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using CourseStudentRegistration.Data;

namespace CourseStudentRegistration.Services
{
    public static class BackupService
    {
        public static string BackupFolder { get { return Path.Combine(Database.DataFolder, "backups"); } }

        /// <summary>Writes a consistent copy of the database to the given file.</summary>
        public static void BackupTo(string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            if (File.Exists(path)) File.Delete(path);
            try
            {
                using (SQLiteConnection c = Database.Open())
                    Database.Exec(c, null, "VACUUM INTO @p", "@p", path);
            }
            catch
            {
                SQLiteConnection.ClearAllPools();
                File.Copy(Database.DataFile, path, true);
            }
            if (!File.Exists(path)) throw new AppException("err_backup_failed");
        }

        /// <summary>One automatic copy per day, the newest 10 are kept.</summary>
        public static void AutoBackup()
        {
            if (!File.Exists(Database.DataFile)) return;
            Directory.CreateDirectory(BackupFolder);
            string target = Path.Combine(BackupFolder, "auto-" + DateTime.Now.ToString("yyyyMMdd") + ".db");
            if (!File.Exists(target)) BackupTo(target);
            foreach (FileInfo old in new DirectoryInfo(BackupFolder).GetFiles("auto-*.db").OrderByDescending(f => f.Name).Skip(10))
                old.Delete();
        }

        public static bool IsValidBackup(string path)
        {
            try
            {
                using (SQLiteConnection c = new SQLiteConnection("Data Source=" + path + ";Version=3;Read Only=True;"))
                {
                    c.Open();
                    object ic = Database.Scalar(c, null, "PRAGMA integrity_check");
                    if (ic == null || Convert.ToString(ic) != "ok") return false;
                    long n = Convert.ToInt64(Database.Scalar(c, null,
                        "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('Students','Courses','Enrollments','Payments','AppSettings')"));
                    return n == 5;
                }
            }
            catch { return false; }
        }

        /// <summary>Replaces the current database with a backup. The current data is first saved to the backups folder.</summary>
        public static string Restore(string path)
        {
            if (!File.Exists(path) || !IsValidBackup(path)) throw new AppException("err_restore_invalid");
            Directory.CreateDirectory(BackupFolder);
            string safety = Path.Combine(BackupFolder, "before-restore-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".db");
            BackupTo(safety);
            SQLiteConnection.ClearAllPools();
            GC.Collect(); GC.WaitForPendingFinalizers();
            File.Copy(path, Database.DataFile, true);
            Database.Initialize();      // adds anything an older backup may lack
            return safety;
        }
    }
}
