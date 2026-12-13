using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Models;
using CourseStudentRegistration.Services;
using CourseStudentRegistration.UI;

class U {
  static void Shot(string name){ for(int k=0;k<6;k++){Application.DoEvents();System.Threading.Thread.Sleep(80);} File.Delete("/tmp/ack"); File.WriteAllText("/tmp/req",name); int w=0; while(!File.Exists("/tmp/ack") && w++<100){Application.DoEvents();System.Threading.Thread.Sleep(100);} }
  static void Main(){
    string dir = Path.Combine(Path.GetTempPath(), "cm_ui_"+Guid.NewGuid().ToString("N"));
    Environment.SetEnvironmentVariable("COURSEMGR_DATA", dir);
    Application.EnableVisualStyles();
    FontManager.Load(); Database.Initialize(); AppConfig.Load();
    Database.SaveCourse(new Course{Name="کامپیوتر",Fee=100m,Currency="USD",DurationMonths=3,IsActive=true});
    Database.SaveCourse(new Course{Name="English",Fee=5000m,Currency="AFN",DurationMonths=2,IsActive=true});
    int c1=Database.GetCourses(false)[0].Id; bool ex;
    Database.Enroll(new Student{FullName="احمد ولی",FatherName="کریم",Phone="0700123456",Address="کابل"},c1,DateTime.Today,100m,10m,"USD",40m,"",out ex);
    Database.Enroll(new Student{FullName="Sara",FatherName="Nazir",Phone="0788111222",Address="Herat"},Database.GetCourses(false)[1].Id,DateTime.Today,5000m,0,"AFN",2000m,"",out ex);
    int errors=0;
    foreach(string lang in new[]{"fa-AF","ps-AF","en"}){
      AppConfig.SetLanguage(lang);
      MainForm f = new MainForm(); f.WindowState=FormWindowState.Normal; f.Location=new Point(0,0); f.Size=(Environment.GetEnvironmentVariable("SMALL")=="1")?new Size(1060,680):new Size(1320,800); f.Show(); Application.DoEvents();
      for(int i=0;i<7;i++){
        try{ f.Navigate(i); Application.DoEvents();
          f.Refresh(); Shot("shot_"+lang+"_"+i);
          Console.WriteLine("OK   "+lang+" page "+i+" rtl="+f.RightToLeft);
        }catch(Exception e){ errors++; Console.WriteLine("FAIL "+lang+" page "+i+": "+e); }
      }
      f.Close(); f.Dispose();
    }
    // dialogs
    AppConfig.SetLanguage("fa-AF");
    MainForm mf = new MainForm(); mf.Location=new Point(0,0); mf.Show(); Application.DoEvents();
    Form[] dlgs = { new StudentProfileDialog(Database.GetStudents()[0].Id), new PaymentDialog(0), new CourseEditDialog(new Course{Currency="AFN",IsActive=true}), new StudentEditDialog(Database.GetStudents()[0]) };
    int di=0;
    foreach(Form d in dlgs){ try{ d.StartPosition=FormStartPosition.Manual; d.Location=new Point(40,40); d.Show(); Shot("dlg_"+di); d.Close(); Console.WriteLine("OK dialog "+di);}catch(Exception e){errors++;Console.WriteLine("FAIL dialog "+di+": "+e);} di++; }
    Console.WriteLine("errors="+errors); Environment.Exit(errors);
  }
}
