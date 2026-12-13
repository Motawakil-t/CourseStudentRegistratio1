using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Models;

namespace CourseStudentRegistration.Services
{
    public enum ReportType { Enrollments, Students, Courses, Payments, Balances, Revenue, Daily, Monthly, Yearly }

    public class ReportResult
    {
        public DataTable Table;
        public string Title;
        public string Summary;
    }

    public static class ReportService
    {
        public static string TypeName(ReportType t)
        {
            switch (t)
            {
                case ReportType.Enrollments: return L.T("rep_enrollments");
                case ReportType.Students: return L.T("rep_students");
                case ReportType.Courses: return L.T("rep_courses");
                case ReportType.Payments: return L.T("rep_payments");
                case ReportType.Balances: return L.T("rep_balances");
                case ReportType.Revenue: return L.T("rep_revenue");
                case ReportType.Daily: return L.T("rep_daily");
                case ReportType.Monthly: return L.T("rep_monthly");
                default: return L.T("rep_yearly");
            }
        }

        static DataColumn Col(DataTable t, string name, Type type, string captionKey)
        {
            DataColumn c = t.Columns.Add(name, type);
            c.Caption = L.T(captionKey);
            return c;
        }

        static bool Match(string search, params string[] fields)
        {
            if (string.IsNullOrWhiteSpace(search)) return true;
            string s = Money.NormalizeDigits(search).Trim().ToLowerInvariant();
            foreach (string f in fields) if (f != null && Money.NormalizeDigits(f).ToLowerInvariant().Contains(s)) return true;
            return false;
        }

        static string Disp() { return AppConfig.DisplayCurrency; }

        private static List<EnrollmentView> _snapEn;
        private static List<PaymentView> _snapPay;

        /// <summary>Reads the data once; the report page then re-uses it while filters change (fast typing in the search box).</summary>
        public static void Refresh() { _snapEn = Database.LoadEnrollments(); _snapPay = Database.LoadPayments(); }

        public static ReportResult Build(ReportType type, DateTime from, DateTime to, string search)
        {
            from = from.Date; to = to.Date;
            string disp = Disp();
            if (_snapEn == null) Refresh();
            List<EnrollmentView> en = _snapEn.Where(e => e.EnrollDate >= from && e.EnrollDate <= to && Match(search, e.StudentName, e.FatherName, e.Phone, e.CourseName)).ToList();
            List<PaymentView> pay = _snapPay.Where(p => p.Date >= from && p.Date <= to).ToList();
            Dictionary<int, EnrollmentView> allEn = _snapEn.ToDictionary(e => e.Id);
            pay = pay.Where(p => { EnrollmentView e; return allEn.TryGetValue(p.EnrollmentId, out e) && Match(search, e.StudentName, e.FatherName, e.Phone, e.CourseName); }).ToList();

            ReportResult r = new ReportResult { Table = new DataTable(), Title = TypeName(type) };
            DataTable t = r.Table;
            string dl = " (" + Money.Label(disp) + ")";
            decimal sumA = 0m, sumB = 0m, sumC = 0m;

            switch (type)
            {
                case ReportType.Enrollments:
                    Col(t, "Date", typeof(DateTime), "col_date"); Col(t, "Student", typeof(string), "col_student"); Col(t, "Father", typeof(string), "col_father");
                    Col(t, "Course", typeof(string), "col_course"); Col(t, "Fee", typeof(decimal), "col_fee"); Col(t, "Discount", typeof(decimal), "col_discount");
                    Col(t, "Paid", typeof(decimal), "col_paid"); Col(t, "Remaining", typeof(decimal), "col_remaining"); Col(t, "Currency", typeof(string), "col_currency");
                    foreach (EnrollmentView e in en)
                    {
                        t.Rows.Add(e.EnrollDate, e.StudentName, e.FatherName, e.CourseName, e.Fee, e.Discount, e.Paid, e.Remaining, Money.Label(e.Currency));
                        if (!e.CurrencyUnknown) { sumA += Money.Convert(e.NetFee, e.Currency, disp, e.Rate); sumB += Money.Convert(e.Remaining, e.Currency, disp, e.Rate); }
                    }
                    r.Summary = L.T("rep_count") + ": " + en.Count + "   |   " + L.T("sum_fee") + ": " + Money.Format(sumA, disp) + "   |   " + L.T("sum_remaining") + ": " + Money.Format(sumB, disp);
                    break;

                case ReportType.Students:
                    Col(t, "Student", typeof(string), "col_student"); Col(t, "Father", typeof(string), "col_father"); Col(t, "Phone", typeof(string), "col_phone");
                    Col(t, "Courses", typeof(int), "col_courses_count"); Col(t, "Fee", typeof(decimal), "col_fee"); Col(t, "Paid", typeof(decimal), "col_paid"); Col(t, "Remaining", typeof(decimal), "col_remaining");
                    t.Columns["Fee"].Caption += dl; t.Columns["Paid"].Caption += dl; t.Columns["Remaining"].Caption += dl;
                    foreach (IGrouping<int, EnrollmentView> g in en.GroupBy(e => e.StudentId).OrderBy(g => g.First().StudentName))
                    {
                        decimal f = 0, p = 0, rem = 0;
                        foreach (EnrollmentView e in g)
                            if (!e.CurrencyUnknown)
                            {
                                f += Money.Convert(e.NetFee, e.Currency, disp, e.Rate);
                                p += Money.Convert(e.Paid, e.Currency, disp, e.Rate);
                                rem += Money.Convert(e.Remaining, e.Currency, disp, e.Rate);
                            }
                        EnrollmentView first = g.First();
                        t.Rows.Add(first.StudentName, first.FatherName, first.Phone, g.Count(), f, p, rem);
                        sumA += f; sumB += p; sumC += rem;
                    }
                    r.Summary = L.T("rep_count") + ": " + t.Rows.Count + "   |   " + L.T("sum_fee") + ": " + Money.Format(sumA, disp) + "   |   " + L.T("sum_paid") + ": " + Money.Format(sumB, disp) + "   |   " + L.T("sum_remaining") + ": " + Money.Format(sumC, disp);
                    break;

                case ReportType.Courses:
                    Col(t, "Course", typeof(string), "col_course"); Col(t, "Students", typeof(int), "col_students_count"); Col(t, "Fee", typeof(decimal), "col_fee");
                    Col(t, "Paid", typeof(decimal), "col_paid"); Col(t, "Remaining", typeof(decimal), "col_remaining");
                    t.Columns["Fee"].Caption += dl; t.Columns["Paid"].Caption += dl; t.Columns["Remaining"].Caption += dl;
                    foreach (IGrouping<int, EnrollmentView> g in en.GroupBy(e => e.CourseId).OrderBy(g => g.First().CourseName))
                    {
                        decimal f = 0, p = 0, rem = 0;
                        foreach (EnrollmentView e in g)
                            if (!e.CurrencyUnknown)
                            {
                                f += Money.Convert(e.NetFee, e.Currency, disp, e.Rate);
                                p += Money.Convert(e.Paid, e.Currency, disp, e.Rate);
                                rem += Money.Convert(e.Remaining, e.Currency, disp, e.Rate);
                            }
                        t.Rows.Add(g.First().CourseName, g.Count(), f, p, rem);
                        sumA += f; sumB += p; sumC += rem;
                    }
                    r.Summary = L.T("rep_count") + ": " + t.Rows.Count + "   |   " + L.T("sum_fee") + ": " + Money.Format(sumA, disp) + "   |   " + L.T("sum_paid") + ": " + Money.Format(sumB, disp) + "   |   " + L.T("sum_remaining") + ": " + Money.Format(sumC, disp);
                    break;

                case ReportType.Payments:
                    Col(t, "Date", typeof(DateTime), "col_date"); Col(t, "Student", typeof(string), "col_student"); Col(t, "Course", typeof(string), "col_course");
                    Col(t, "Amount", typeof(decimal), "col_amount"); Col(t, "Currency", typeof(string), "col_currency"); Col(t, "Rate", typeof(decimal), "col_rate");
                    Col(t, "InDisplay", typeof(decimal), "col_in_display"); t.Columns["InDisplay"].Caption += dl;
                    foreach (PaymentView p in pay)
                    {
                        object inDisp = p.CurrencyUnknown ? (object)DBNull.Value : Money.Convert(p.Amount, p.Currency, disp, p.Rate);
                        t.Rows.Add(p.Date, p.StudentName, p.CourseName, p.Amount, Money.Label(p.Currency), p.Rate, inDisp);
                        if (!p.CurrencyUnknown) sumA += (decimal)inDisp;
                    }
                    r.Summary = L.T("rep_count") + ": " + pay.Count + "   |   " + L.T("sum_payments") + ": " + Money.Format(sumA, disp);
                    break;

                case ReportType.Balances:
                    Col(t, "Student", typeof(string), "col_student"); Col(t, "Phone", typeof(string), "col_phone"); Col(t, "Course", typeof(string), "col_course");
                    Col(t, "Fee", typeof(decimal), "col_fee"); Col(t, "Paid", typeof(decimal), "col_paid"); Col(t, "Remaining", typeof(decimal), "col_remaining");
                    Col(t, "Currency", typeof(string), "col_currency"); Col(t, "InDisplay", typeof(decimal), "col_in_display"); t.Columns["InDisplay"].Caption += dl;
                    foreach (EnrollmentView e in en.Where(x => x.Remaining > 0m).OrderByDescending(x => x.Remaining))
                    {
                        object inDisp = e.CurrencyUnknown ? (object)DBNull.Value : Money.Convert(e.Remaining, e.Currency, disp, e.Rate);
                        t.Rows.Add(e.StudentName, e.Phone, e.CourseName, e.NetFee, e.Paid, e.Remaining, Money.Label(e.Currency), inDisp);
                        if (!e.CurrencyUnknown) sumA += (decimal)inDisp;
                    }
                    r.Summary = L.T("rep_count") + ": " + t.Rows.Count + "   |   " + L.T("sum_remaining") + ": " + Money.Format(sumA, disp);
                    break;

                case ReportType.Revenue:
                    Col(t, "Course", typeof(string), "col_course"); Col(t, "Count", typeof(int), "col_payments_count");
                    Col(t, "AFN", typeof(decimal), "col_received_afn"); Col(t, "USD", typeof(decimal), "col_received_usd"); Col(t, "Total", typeof(decimal), "col_total");
                    t.Columns["Total"].Caption += dl;
                    foreach (IGrouping<int, PaymentView> g in pay.GroupBy(p => p.CourseId).OrderBy(g => g.First().CourseName))
                    {
                        decimal afn = g.Where(p => p.Currency == Cur.AFN).Sum(p => p.Amount);
                        decimal usd = g.Where(p => p.Currency == Cur.USD).Sum(p => p.Amount);
                        decimal total = g.Where(p => !p.CurrencyUnknown).Sum(p => Money.Convert(p.Amount, p.Currency, disp, p.Rate));
                        t.Rows.Add(g.First().CourseName, g.Count(), afn, usd, total);
                        sumA += total;
                    }
                    r.Summary = L.T("sum_revenue") + ": " + Money.Format(sumA, disp);
                    break;

                default:    // Daily, Monthly, Yearly
                    string fmt = type == ReportType.Daily ? "yyyy-MM-dd" : (type == ReportType.Monthly ? "yyyy-MM" : "yyyy");
                    Col(t, "Period", typeof(string), "col_period"); Col(t, "Enrollments", typeof(int), "col_enrollments_count");
                    Col(t, "Payments", typeof(int), "col_payments_count"); Col(t, "Total", typeof(decimal), "col_total"); t.Columns["Total"].Caption += dl;
                    SortedDictionary<string, int[]> counts = new SortedDictionary<string, int[]>();
                    SortedDictionary<string, decimal> totals = new SortedDictionary<string, decimal>();
                    foreach (EnrollmentView e in en)
                    {
                        string k = e.EnrollDate.ToString(fmt, CultureInfo.InvariantCulture);
                        if (!counts.ContainsKey(k)) { counts[k] = new int[2]; totals[k] = 0m; }
                        counts[k][0]++;
                    }
                    foreach (PaymentView p in pay)
                    {
                        string k = p.Date.ToString(fmt, CultureInfo.InvariantCulture);
                        if (!counts.ContainsKey(k)) { counts[k] = new int[2]; totals[k] = 0m; }
                        counts[k][1]++;
                        if (!p.CurrencyUnknown) totals[k] += Money.Convert(p.Amount, p.Currency, disp, p.Rate);
                    }
                    foreach (KeyValuePair<string, int[]> kv in counts)
                    {
                        t.Rows.Add(kv.Key, kv.Value[0], kv.Value[1], totals[kv.Key]);
                        sumA += totals[kv.Key];
                    }
                    r.Summary = L.T("rep_enrollments") + ": " + counts.Values.Sum(v => v[0]) + "   |   " + L.T("rep_payments") + ": " + counts.Values.Sum(v => v[1]) + "   |   " + L.T("sum_payments") + ": " + Money.Format(sumA, disp);
                    break;
            }
            return r;
        }
    }
}
