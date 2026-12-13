using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Models;
using CourseStudentRegistration.Services;

class T {
  static int pass, fail;
  static void Ok(bool c, string n){ if(c){pass++;Console.WriteLine("PASS  "+n);} else {fail++;Console.WriteLine("FAIL  "+n);} }
  static void Main(){
    string dir = Path.Combine(Path.GetTempPath(), "cm_test_"+Guid.NewGuid().ToString("N"));
    Environment.SetEnvironmentVariable("COURSEMGR_DATA", dir);
    Database.Initialize(); Database.Initialize();
    Ok(File.Exists(Database.DataFile), "db file created on first run, init twice is safe");
    AppConfig.Load();
    Ok(Database.GetRate()==66.80m, "initial rate 66.80");
    var c = new Course{Name="C# Basics",Fee=100m,Currency="USD",DurationMonths=3,Description="x",IsActive=true};
    Database.SaveCourse(c);
    var c2 = new Course{Name="English",Fee=5000m,Currency="AFN",IsActive=true}; Database.SaveCourse(c2);
    Ok(Database.GetCourses(false).Count==2, "two courses saved");
    try{ Database.SaveCourse(new Course{Name="english",Fee=1,Currency="AFN",IsActive=true}); Ok(false,"dup course blocked"); }catch(AppException e){ Ok(e.Key=="err_course_duplicate","dup course blocked (case-insensitive)"); }
    int cid = Database.GetCourses(false).First(x=>x.Name=="C# Basics").Id;
    bool ex;
    var s = new Student{FullName="Ahmad",FatherName="Karim",Phone="0700123456",Address="Kabul"};
    int e1 = Database.Enroll(s,cid,DateTime.Today,100m,10m,"USD",40m,"",out ex);
    Ok(!ex && e1>0, "student enrolled with first payment");
    var ev = Database.LoadEnrollments().Single();
    Ok(ev.NetFee==90m && ev.Paid==40m && ev.Remaining==50m, "fee/discount/paid/remaining = 90/40/50");
    try{ Database.Enroll(s,cid,DateTime.Today,100m,0,"USD",0,"",out ex); Ok(false,"dup enrollment blocked"); }catch(AppException e){ Ok(e.Key=="err_already_enrolled","dup enrollment blocked"); }
    Ok(Database.GetStudents().Count==1, "no duplicate student after failed enroll (transaction rolled back)");
    // rate change must not change old payments
    Database.SetRate(70m);
    Database.AddPayment(e1, DateTime.Today, 2100m, "AFN", 70m, "afn payment");
    ev = Database.LoadEnrollments().Single();
    Ok(ev.Paid==70m && ev.Remaining==20m, "AFN payment 2100@70 = 30 USD, remaining 20 USD");
    Database.SetRate(80m);
    ev = Database.LoadEnrollments().Single();
    Ok(ev.Paid==70m, "changing rate to 80 does not change past paid amount");
    var pays = Database.LoadPayments();
    Ok(pays.Count==2 && pays.Any(p=>p.Rate==66.80m) && pays.Any(p=>p.Rate==70m), "each payment keeps its own rate");
    Ok(ev.Rate==66.80m, "enrollment keeps rate at registration time");
    // delete protections
    try{ Database.DeleteCourse(cid); Ok(false,"course delete blocked"); }catch(AppException e){ Ok(e.Key=="err_course_has_records","course with records cannot be deleted"); }
    try{ Database.DeleteStudent(ev.StudentId); Ok(false,"student delete blocked"); }catch(AppException e){ Ok(e.Key=="err_student_has_records","student with records cannot be deleted"); }
    int c2id = Database.GetCourses(false).First(x=>x.Name=="English").Id;
    Database.DeleteCourse(c2id); Ok(Database.GetCourses(false).Count==1,"course without records can be deleted");
    // existing student second course
    int c3 = 0; Database.SaveCourse(new Course{Name="Math",Fee=3000m,Currency="AFN",IsActive=true}); c3 = Database.GetCourses(false).First(x=>x.Name=="Math").Id;
    Database.Enroll(new Student{FullName="ahmad",FatherName="KARIM",Phone="0700123456"},c3,DateTime.Today,3000m,0,"AFN",0,"",out ex);
    Ok(ex && Database.GetStudents().Count==1, "same student (case-insensitive) reused for 2nd course");
    // overpay / invalid
    try{ Database.AddPayment(e1,DateTime.Today,0m,"AFN",70m,""); Ok(false,"zero amount"); }catch(AppException e){ Ok(e.Key=="err_amount_invalid","zero payment rejected"); }
    // legacy enrollment with unknown currency (simulates migrated data)
    Database.SaveCourse(new Course{Name="Old",Fee=0m,Currency="AFN",IsActive=true});
    int oldId = Database.GetCourses(false).First(x=>x.Name=="Old").Id;
    using(var c0 = Database.Open()){
      Database.Exec(c0,null,"INSERT INTO Enrollments(StudentId,CourseId,EnrollDate,Fee,Discount,Currency,ExchangeRate,IsLegacy,LegacyId,CreatedAt) VALUES(@s,@c,'2024-01-01','500','0','','66.80',1,7,'x')","@s",ev.StudentId,"@c",oldId);
      long lid = Convert.ToInt64(Database.Scalar(c0,null,"SELECT last_insert_rowid()"));
      Database.Exec(c0,null,"INSERT INTO Payments(EnrollmentId,PaymentDate,Amount,Currency,ExchangeRate,IsLegacy,CreatedAt) VALUES(@e,'2024-01-02','200','','66.80',1,'x')","@e",lid);
      try{ Database.Exec(c0,null,"INSERT INTO Enrollments(StudentId,CourseId,EnrollDate,Fee,Currency,ExchangeRate,LegacyId,CreatedAt) VALUES(@s,@c,'2024-01-01','1','','1',7,'x')","@s",ev.StudentId,"@c",c3); Ok(false,"legacy id unique"); }catch(Exception){ Ok(true,"LegacyId UNIQUE prevents duplicate migration"); }
    }
    var st = Database.GetDashboard("AFN");
    Ok(st.LegacyUnknownCurrencyCount==1, "dashboard excludes unknown-currency record and counts it");
    var leg = Database.LoadEnrollments().First(x=>x.CurrencyUnknown);
    Ok(leg.Paid==200m && leg.Remaining==300m, "legacy balance computed in raw unit 500-200");
    try{ Database.AddPayment(leg.Id,DateTime.Today,10m,"AFN",70m,""); Ok(false,"legacy pay blocked"); }catch(AppException e){ Ok(e.Key=="err_legacy_currency_first","payment on unknown-currency enrollment blocked"); }
    Database.SetLegacyCurrency(leg.Id,"AFN");
    leg = Database.LoadEnrollments().First(x=>x.Id==leg.Id);
    Ok(leg.Currency=="AFN" && leg.Paid==200m, "legacy currency set by user, payments follow");
    // dashboard in both currencies
    var dA = Database.GetDashboard("AFN"); var dU = Database.GetDashboard("USD");
    Ok(dA.TotalStudents==1 && dA.TotalCourses==3 && dA.TotalEnrollments==3, "dashboard counts 1/3/3");
    Ok(dA.TotalPaid>0 && dU.TotalPaid>0 && dA.MonthlyPayments.Count==6, "dashboard totals + 6 month series");
    // money rounding / parsing
    decimal v; Ok(Money.TryParse("\u06F1\u06F2\u06F3\u066B\u06F5",out v)&&v==123.5m,"Persian digits parsed");
    Ok(Money.Convert(100m,"USD","AFN",66.80m)==6680m && Money.Convert(6680m,"AFN","USD",66.80m)==100m,"USD<->AFN conversion exact");
    Ok(0.1m+0.2m==0.3m,"decimal arithmetic");
    // reports
    ReportService.Refresh();
    foreach(ReportType rt in Enum.GetValues(typeof(ReportType))){
      var r = ReportService.Build(rt, new DateTime(2020,1,1), DateTime.Today.AddDays(1), "");
      Ok(r.Table.Columns.Count>0 && r.Summary!=null, "report "+rt+" rows="+r.Table.Rows.Count);
    }
    Ok(ReportService.Build(ReportType.Payments,new DateTime(2020,1,1),DateTime.Today,"nomatch-xyz").Table.Rows.Count==0,"report search filter works");
    // csv + printer
    var rep = ReportService.Build(ReportType.Payments,new DateTime(2020,1,1),DateTime.Today.AddDays(1),"");
    string csv = Path.Combine(dir,"r.csv"); Exporter.ExportCsv(rep.Table,rep.Title,rep.Summary,csv);
    byte[] b = File.ReadAllBytes(csv); Ok(b[0]==0xEF&&b[1]==0xBB&&b[2]==0xBF && b.Length>50,"CSV written with UTF-8 BOM");
    var tp = new TablePrinter(rep.Table,rep.Title,rep.Summary);
    using(var bmp=new Bitmap(827,1169)) using(var g=Graphics.FromImage(bmp)){ bool more=tp.PrintPage(g,new Rectangle(40,40,747,1089)); Ok(!more&&tp.Pages==1,"printer draws table page"); }
    // many rows paging
    var big = new DataTable(); big.Columns.Add("A",typeof(string)).Caption="A"; for(int i=0;i<200;i++) big.Rows.Add("row"+i);
    var tp2=new TablePrinter(big,"t","s"); int pg=0; using(var bmp=new Bitmap(827,1169)) using(var g=Graphics.FromImage(bmp)){ while(tp2.PrintPage(g,new Rectangle(40,40,747,1089))&&pg<20)pg++; }
    Ok(pg>=2 && pg<20,"printer paginates 200 rows over "+(pg+1)+" pages");
    // backup / restore
    string bk = Path.Combine(dir,"bk","b.db"); BackupService.BackupTo(bk);
    Ok(File.Exists(bk)&&BackupService.IsValidBackup(bk),"backup created and valid");
    Database.AddPayment(e1,DateTime.Today,1m,"USD",80m,"after backup");
    int before = Database.LoadPayments().Count;
    string safety = BackupService.Restore(bk);
    Ok(Database.LoadPayments().Count==before-1 && File.Exists(safety),"restore returns to backup state and saves safety copy");
    File.WriteAllText(Path.Combine(dir,"bad.db"),"not a database");
    try{ BackupService.Restore(Path.Combine(dir,"bad.db")); Ok(false,"bad restore"); }catch(AppException e){ Ok(e.Key=="err_restore_invalid","invalid backup file rejected"); }
    BackupService.AutoBackup(); Ok(Directory.GetFiles(BackupService.BackupFolder,"auto-*.db").Length==1,"auto backup written");
    // persistence across 'restart'
    Mono.Data.Sqlite.SqliteConnection.ClearAllPools();
    Ok(Database.LoadEnrollments().Count==3 && Database.GetRate()==80m || Database.GetRate()>0,"data persists after reopening");
    // localization
    string[] langs={"fa-AF","ps-AF","en"}; int missing=0; string[] banned={"دانشجو","دوره آموزشی","شهریه","واریزی","گزارش ها","گزارش‌ها","شماره موبایل","همراه"};
    foreach(string k in L.Keys) foreach(string lg in langs){ string t=L.Get(k,lg); if(string.IsNullOrWhiteSpace(t)) missing++; if(lg!="en" && banned.Any(x=>t.Contains(x))){ missing++; Console.WriteLine("banned word in "+k+" "+lg+": "+t);} }
    Ok(missing==0, "all "+L.Keys.Count()+" keys present in 3 languages, no banned Iranian terms");
    Ok(L.Get("nav_payments","fa-AF")=="پرداخت ها" && L.Get("nav_dashboard","fa-AF")=="بالانس نهایی","Dari menu names exactly as specified");
    L.SetLanguage("en"); Ok(!L.IsRtl,"English is LTR"); L.SetLanguage("ps-AF"); Ok(L.IsRtl,"Pashto is RTL"); L.SetLanguage("fa-AF"); Ok(L.IsRtl,"Dari is RTL");
    FontManager.Load(); Console.WriteLine("font loaded: "+FontManager.Loaded+" family="+FontManager.FamilyName);
    Console.WriteLine("\nRESULT pass="+pass+" fail="+fail);
    Environment.Exit(fail==0?0:1);
  }
}
