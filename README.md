# Course Manager (مدیریت کورس‌ها)

Offline Windows desktop program for courses, students, enrollments and payments (Afghanistan).
C# / Windows Forms / .NET Framework 4.6.1 / local SQLite. No internet, no SQL Server.

## Folder structure
```
CourseStudentRegistration.sln
.github/workflows/build.yml          GitHub Actions build (windows-latest + MSBuild)
CourseStudentRegistration/
  CourseStudentRegistration.csproj   SDK-style project, net461, packages: SQLite + 4.6.1 reference assemblies
  Program.cs                         start-up: font, database, settings
  Models/Models.cs                   Student, Course, EnrollmentView, PaymentView, DashboardStats, currencies
  Data/Database.cs                   SQLite schema (auto-created) and all queries (parameterised, transactions)
  Services/                          Money, Localizer (fa-AF / ps-AF / en), FontManager, ReportService,
                                     Exporter (CSV + print), BackupService, LegacyMigration, AppConfig
  UI/                                MainForm, 7 pages, dialogs, theme, controls, icons
  Resources/Fonts/                   Vazirmatn Regular + Bold (embedded in the exe)
tools/local-verify/                  scripts used for the Mono compile check and tests (optional)
```

## Build
* GitHub: push, or Actions -> "Build Windows app" -> Run workflow. Download artifact `CourseManager-Release`.
* Visual Studio 2017+ : open the .sln, Release, Build. (NuGet restore is automatic.)
* Command line: `msbuild CourseStudentRegistration.sln /t:Restore` then `msbuild CourseStudentRegistration.sln /p:Configuration=Release`

Download artifact `CourseManager-SingleExe`: the exe alone is enough (SQLite engine and fonts are compiled into it; on first start it unpacks SQLite to `%LocalAppData%\CourseManager\runtime`). The artifact `CourseManager-Release` is the full folder.

## Where is the data?
`%LocalAppData%\CourseManager\courses.db` (created on first start). Automatic daily copies go to `...\CourseManager\backups` (newest 10 kept).

## Use
Menu: Final Balance / Student Registration / Students / Courses / Payments / Reports / Settings (Ctrl+1 .. Ctrl+7).
1. Courses -> add a course with fee and currency.
2. Student Registration -> fill the form, Save. A first payment can be recorded at the same time.
3. Payments -> New payment. Choose student, course, amount, currency and rate (default = today's rate).
4. Reports -> choose type and dates, Print or Export (CSV opens in Excel).
5. Settings -> language (changes at once), dollar rate, text size, backup, restore, import of old data.

Rules built in: past payments never change when the rate or a course fee changes (each record keeps its own rate and fee);
a student or course that has enrollments or payments cannot be deleted (a course can be deactivated);
amounts are `decimal` in C# and exact text in SQLite.

## Importing data of the old version
Settings -> "Import old data". It reads `dbo.StudentEnrollments` from the old SQL Server database (read only).
The old version never saved a currency, so those amounts are marked "Unknown (old)". Open the student profile and
use "Set currency" to decide the currency yourself. Running the import twice does not create duplicates.
