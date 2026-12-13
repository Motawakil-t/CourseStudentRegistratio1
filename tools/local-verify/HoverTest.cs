using System; using System.Drawing; using System.IO; using System.Windows.Forms; using CourseStudentRegistration.Data; using CourseStudentRegistration.Services; using CourseStudentRegistration.UI; using CourseStudentRegistration.Models;
class H {
  static RoundButton Find(Control c, string text){ foreach(Control k in c.Controls){ var b=k as RoundButton; if(b!=null && b.Text==text) return b; var r=Find(k,text); if(r!=null) return r;} return null; }
  static void Main(string[] a){
    Environment.SetEnvironmentVariable("COURSEMGR_DATA", Path.Combine(Path.GetTempPath(),"cm_h_"+Guid.NewGuid().ToString("N")));
    Application.EnableVisualStyles(); FontManager.Load(); Database.Initialize(); AppConfig.Load(); AppConfig.SetLanguage(a.Length>0?a[0]:"fa-AF");
    MainForm f=new MainForm(); f.Location=new Point(0,0); f.Size=new Size(1320,800); f.Show(); f.Navigate(1);
    for(int i=0;i<20;i++){Application.DoEvents();System.Threading.Thread.Sleep(50);}
    var b=Find(f,L.T("btn_clear")); var p=b.PointToScreen(new Point(b.Width/2,b.Height/2));
    var sv=Find(f,L.T("btn_save")); var tl=sv.PointToScreen(Point.Empty); File.WriteAllText("/tmp/save.txt",tl.X+" "+tl.Y+" "+sv.Width+" "+sv.Height); var cl=b.PointToScreen(Point.Empty); File.WriteAllText("/tmp/clear.txt",cl.X+" "+cl.Y+" "+b.Width+" "+b.Height); File.WriteAllText("/tmp/btn.txt",p.X+" "+p.Y);
    for(int i=0;i<80;i++){Application.DoEvents();System.Threading.Thread.Sleep(50);}
    File.WriteAllText("/tmp/hover_done","1");
  }
}
