using System; using System.Diagnostics; using System.Drawing; using System.IO; using System.Windows.Forms; using CourseStudentRegistration.Data; using CourseStudentRegistration.Models; using CourseStudentRegistration.Services; using CourseStudentRegistration.UI;
class B { static void Main(){
  Environment.SetEnvironmentVariable("COURSEMGR_DATA", Path.Combine(Path.GetTempPath(),"cm_b_"+Guid.NewGuid().ToString("N")));
  Application.EnableVisualStyles(); FontManager.Load(); Database.Initialize(); AppConfig.Load(); AppConfig.SetLanguage("fa-AF");
  var sw=Stopwatch.StartNew();
  for(int c=0;c<12;c++) Database.SaveCourse(new Course{Name="Course "+c,Fee=1000+c*100,Currency="AFN",IsActive=true});
  var courses=Database.GetCourses(false); bool ex; var rnd=new Random(1);
  for(int i=0;i<3000;i++){ var co=courses[i%courses.Count]; int id=Database.Enroll(new Student{FullName="Student "+i,FatherName="Father "+i,Phone="07"+(10000000+i)},co.Id,DateTime.Today.AddDays(-rnd.Next(300)),co.Fee,0,"AFN",co.Fee/2,"",out ex); Database.AddPayment(id,DateTime.Today.AddDays(-rnd.Next(100)),100,"AFN",66.8m,""); }
  Console.WriteLine("seed 3000 students/enrollments/6000 payments: "+sw.ElapsedMilliseconds+" ms");
  MainForm f=new MainForm(); f.Location=new Point(0,0); f.Size=new Size(1320,800); f.Show(); Application.DoEvents();
  string[] names={"dashboard","enroll","students","courses","payments","reports","settings"};
  for(int i=0;i<7;i++){ sw.Restart(); f.Navigate(i,false); Application.DoEvents(); Console.WriteLine("open page "+names[i]+": "+sw.ElapsedMilliseconds+" ms"); }
  sw.Restart(); ReportService.Refresh(); Console.WriteLine("reports data load: "+sw.ElapsedMilliseconds+" ms");
  foreach(ReportType t in Enum.GetValues(typeof(ReportType))){ sw.Restart(); var r=ReportService.Build(t,DateTime.Today.AddYears(-1),DateTime.Today,""); Console.WriteLine("report "+t+" ("+r.Table.Rows.Count+" rows): "+sw.ElapsedMilliseconds+" ms"); }
  sw.Restart(); var tp=new TablePrinter(ReportService.Build(ReportType.Payments,DateTime.Today.AddYears(-1),DateTime.Today,"").Table,"t","s"); int pg=0; using(var bmp=new Bitmap(827,1169)) using(var g=Graphics.FromImage(bmp)){ while(tp.PrintPage(g,new Rectangle(40,40,747,1089))&&pg<400)pg++; } Console.WriteLine("print layout 3000 rows -> "+(pg+1)+" pages: "+sw.ElapsedMilliseconds+" ms");
} }
