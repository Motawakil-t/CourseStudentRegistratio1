using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Data.SqlClient;
using System.Globalization;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Models;

namespace CourseStudentRegistration.Services
{
    public class MigrationResult
    {
        public int Found, Students, Courses, Enrollments, Payments, Skipped;
    }

    /// <summary>
    /// Copies data of the old version (SQL Server table dbo.StudentEnrollments) into the new SQLite file.
    /// The old database is only read, never changed. Running it twice does not create duplicates.
    /// The old version never stored a currency, so migrated amounts are marked as legacy with unknown currency.
    /// </summary>
    public static class LegacyMigration
    {
        public const string DefaultConnection = "Data Source=.;Initial Catalog=CourseAcademyDB;Integrated Security=True;Connect Timeout=5;";

        private class Row
        {
            public int Id; public string Name, Phone, Course, Shift, Instructor, Status; public decimal Fee, Paid; public DateTime Date;
        }

        public static MigrationResult Run(string connectionString)
        {
            List<Row> rows = new List<Row>();
            try
            {
                using (SqlConnection sc = new SqlConnection(connectionString))
                {
                    sc.Open();
                    using (SqlCommand cmd = new SqlCommand("SELECT EnrollmentID, StudentName, Phone, CourseName, ScheduleShift, InstructorName, CourseFee, PaidAmount, Status, EnrollDate FROM dbo.StudentEnrollments ORDER BY EnrollmentID", sc))
                    using (SqlDataReader r = cmd.ExecuteReader())
                        while (r.Read())
                            rows.Add(new Row
                            {
                                Id = Convert.ToInt32(r["EnrollmentID"]), Name = Convert.ToString(r["StudentName"]), Phone = Convert.ToString(r["Phone"]),
                                Course = Convert.ToString(r["CourseName"]), Shift = Convert.ToString(r["ScheduleShift"]), Instructor = Convert.ToString(r["InstructorName"]),
                                Fee = Convert.ToDecimal(r["CourseFee"]), Paid = Convert.ToDecimal(r["PaidAmount"]), Status = Convert.ToString(r["Status"]),
                                Date = Convert.ToDateTime(r["EnrollDate"])
                            });
                }
            }
            catch (Exception ex)
            {
                throw new AppException("err_legacy_connect", ex.Message);
            }

            MigrationResult res = new MigrationResult { Found = rows.Count };
            decimal rate = Database.GetRate();
            using (SQLiteConnection c = Database.Open())
            using (SQLiteTransaction t = c.BeginTransaction())
            {
                foreach (Row r in rows)
                {
                    object done = Database.Scalar(c, t, "SELECT Id FROM Enrollments WHERE LegacyId=@l", "@l", r.Id);
                    string name = (r.Name ?? "").Trim();
                    if ((done != null && done != DBNull.Value) || name.Length == 0) { res.Skipped++; continue; }
                    string phone = Money.NormalizeDigits(r.Phone ?? "").Trim();
                    string courseName = string.IsNullOrWhiteSpace(r.Course) ? "-" : r.Course.Trim();

                    int studentId = Database.FindStudentId(c, t, name, "", phone, 0);
                    if (studentId == 0)
                    {
                        Database.Exec(c, t, "INSERT INTO Students(FullName, FatherName, Phone, Address, Notes, CreatedAt, IsLegacy) VALUES(@n,'',@p,'','',@t,1)", "@n", name, "@p", phone, "@t", Database.Now());
                        studentId = Convert.ToInt32(Database.Scalar(c, t, "SELECT last_insert_rowid()"));
                        res.Students++;
                    }
                    object cid = Database.Scalar(c, t, "SELECT Id FROM Courses WHERE Name=@n COLLATE NOCASE", "@n", courseName);
                    int courseId;
                    if (cid == null || cid == DBNull.Value)
                    {
                        // fee stays 0: the old fee has no known currency, so it is kept on the enrollment only
                        Database.Exec(c, t, "INSERT INTO Courses(Name, Fee, Currency, DurationMonths, Description, IsActive, CreatedAt) VALUES(@n,'0','AFN',0,@d,1,@t)",
                            "@n", courseName, "@d", "Legacy", "@t", Database.Now());
                        courseId = Convert.ToInt32(Database.Scalar(c, t, "SELECT last_insert_rowid()"));
                        res.Courses++;
                    }
                    else courseId = Convert.ToInt32(cid);

                    object clash = Database.Scalar(c, t, "SELECT Id FROM Enrollments WHERE StudentId=@s AND CourseId=@c", "@s", studentId, "@c", courseId);
                    if (clash != null && clash != DBNull.Value) { res.Skipped++; continue; }

                    string notes = "Legacy #" + r.Id.ToString(CultureInfo.InvariantCulture) + " | " + (r.Shift ?? "") + " | " + (r.Instructor ?? "") + " | " + (r.Status ?? "");
                    Database.Exec(c, t, "INSERT INTO Enrollments(StudentId, CourseId, EnrollDate, Fee, Discount, Currency, ExchangeRate, Notes, IsLegacy, LegacyId, CreatedAt) VALUES(@s,@c,@d,@f,'0','',@r,@o,1,@l,@t)",
                        "@s", studentId, "@c", courseId, "@d", Database.D(r.Date), "@f", Money.ToDb(r.Fee), "@r", Money.ToDb(rate), "@o", notes, "@l", r.Id, "@t", Database.Now());
                    int enrollId = Convert.ToInt32(Database.Scalar(c, t, "SELECT last_insert_rowid()"));
                    res.Enrollments++;
                    if (r.Paid > 0m)
                    {
                        Database.Exec(c, t, "INSERT INTO Payments(EnrollmentId, PaymentDate, Amount, Currency, ExchangeRate, Notes, IsLegacy, CreatedAt) VALUES(@e,@d,@a,'',@r,'Legacy',1,@t)",
                            "@e", enrollId, "@d", Database.D(r.Date), "@a", Money.ToDb(r.Paid), "@r", Money.ToDb(rate), "@t", Database.Now());
                        res.Payments++;
                    }
                }
                t.Commit();
            }
            Database.NotifyDataChanged();
            return res;
        }
    }
}
