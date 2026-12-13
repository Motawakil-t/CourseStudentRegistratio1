using System;
using System.Windows.Forms;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Services;
using CourseStudentRegistration.UI;

namespace CourseStudentRegistration
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            NativeLoader.Prepare();     // unpack the embedded SQLite files before anything uses the database
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                FontManager.Load();
                Database.Initialize();      // creates the local SQLite file and all tables on first run
                AppConfig.Load();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not open the local database:\n" + ex.Message + "\n\nIf you copied only the .exe, copy the whole output folder instead.", "Course Manager", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Application.ThreadException += delegate (object s, System.Threading.ThreadExceptionEventArgs e)
            {
                MessageBox.Show(e.Exception.Message, L.T("msg_error_title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new MainForm());
        }
    }
}
