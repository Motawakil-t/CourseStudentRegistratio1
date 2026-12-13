using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Models;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    /// <summary>"Final Balance" - the home page.</summary>
    public class DashboardPage : Page
    {
        private readonly HeroCard _hero;
        private readonly StatTile _students, _courses, _enrolls;
        private readonly BarChart _chart;
        private readonly ActivityList _listEnroll, _listPay;
        private readonly TextLabel _chartTitle;

        public DashboardPage()
        {
            float sc = Math.Max(1f, FontManager.Scale);
            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80 * sc));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 216 * sc));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(UIX.Header(L.T("nav_dashboard"), L.T("sub_dashboard")), 0, 0);

            TableLayoutPanel top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Color.Transparent, Margin = new Padding(0) };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
            for (int i = 0; i < 3; i++) top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 19));
            _hero = new HeroCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 16, 10) };
            _students = new StatTile { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 16, 10), Caption = L.T("dash_students"), Icon = IconKind.Students };
            _courses = new StatTile { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 16, 10), Caption = L.T("dash_courses"), Icon = IconKind.Courses };
            _enrolls = new StatTile { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10), Caption = L.T("dash_enrollments"), Icon = IconKind.Enroll };
            top.Controls.Add(_hero, 0, 0); top.Controls.Add(_students, 1, 0); top.Controls.Add(_courses, 2, 0); top.Controls.Add(_enrolls, 3, 0);
            root.Controls.Add(top, 0, 1);

            TableLayoutPanel body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent, Margin = new Padding(0) };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));

            CardPanel chartCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 16, 6) };
            _chartTitle = Title(L.T("dash_chart"));
            _chart = new BarChart { Dock = DockStyle.Fill, Font = FontManager.Regular(9f) };
            chartCard.Controls.Add(_chart); chartCard.Controls.Add(_chartTitle);

            CardPanel c1 = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 16, 6) };
            _listEnroll = new ActivityList { Dock = DockStyle.Fill, EmptyText = L.T("empty_list") };
            c1.Controls.Add(_listEnroll); c1.Controls.Add(Title(L.T("dash_recent_enrollments")));

            CardPanel c2 = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6) };
            _listPay = new ActivityList { Dock = DockStyle.Fill, EmptyText = L.T("empty_list") };
            c2.Controls.Add(_listPay); c2.Controls.Add(Title(L.T("dash_recent_payments")));

            body.Controls.Add(chartCard, 0, 0); body.Controls.Add(c1, 1, 0); body.Controls.Add(c2, 2, 0);
            root.Controls.Add(body, 0, 2);
            Controls.Add(root);
        }

        private static TextLabel Title(string text)
        {
            return new TextLabel { Text = text, Dock = DockStyle.Top, Height = (int)(34 * Math.Max(1f, FontManager.Scale)), Font = FontManager.Bold(11.5f), ForeColor = Theme.Dark, BackColor = Color.Transparent, TextAlign = L.IsRtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft };
        }

        public override void Reload()
        {
            string disp = AppConfig.DisplayCurrency;
            DashboardStats st = Database.GetDashboard(disp);
            _students.SetCount(st.TotalStudents);
            _courses.SetCount(st.TotalCourses);
            _enrolls.SetCount(st.TotalEnrollments);

            double pct = st.TotalFees > 0m ? (double)(st.TotalPaid / st.TotalFees) : 0;
            if (pct > 1) pct = 1;
            _hero.RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            _hero.Title = L.T("dash_finance");
            _hero.BigCaption = L.T("dash_remaining");
            _hero.SetBig(st.TotalRemaining, Money.Label(disp), true);
            _hero.SetPct(pct, true);
            _hero.PctText = L.Fmt("dash_collected", Math.Round(pct * 100).ToString("0")) + (st.LegacyUnknownCurrencyCount > 0 ? "  -  " + L.Fmt("dash_legacy_note", st.LegacyUnknownCurrencyCount) : "");
            _hero.Rows.Clear();
            _hero.Rows.Add(new KeyValuePair<string, string>(L.T("sum_fee"), Money.Format(st.TotalFees, disp)));
            _hero.Rows.Add(new KeyValuePair<string, string>(L.T("dash_paid"), Money.Format(st.TotalPaid, disp)));
            _hero.Invalidate();

            _chartTitle.Text = L.T("dash_chart") + " (" + Money.Label(disp) + ")";
            _chart.RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            _chart.Points.Clear();
            foreach (MonthPoint m in st.MonthlyPayments) _chart.Points.Add(new KeyValuePair<string, decimal>(m.Label, m.Value));
            _chart.Replay();

            _listEnroll.RightToLeft = _listPay.RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            _listEnroll.Items.Clear();
            foreach (EnrollmentView e in st.RecentEnrollments)
                _listEnroll.Items.Add(new ActivityItem { Title = e.StudentName, Subtitle = e.CourseName, Amount = Money.Format(e.NetFee, e.Currency), Date = e.EnrollDate.ToString("yyyy-MM-dd") });
            _listPay.Items.Clear();
            foreach (PaymentView p in st.RecentPayments)
                _listPay.Items.Add(new ActivityItem { Title = p.StudentName, Subtitle = p.CourseName, Amount = Money.Format(p.Amount, p.Currency), Date = p.Date.ToString("yyyy-MM-dd") });
            _listEnroll.Replay(); _listPay.Replay();
        }
    }
}
