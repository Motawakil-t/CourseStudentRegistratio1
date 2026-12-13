using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Models;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    public class PaymentsPage : Page
    {
        private readonly DateBox _from, _to;
        private readonly SelectBox _student, _course;
        private readonly InputBox _search;
        private readonly DataGridView _grid;
        private readonly TextLabel _summary;
        private List<Student> _students = new List<Student>();
        private List<Course> _courses = new List<Course>();
        private DataTable _table;
        private string _summaryText = "";
        private bool _loading;
        private List<PaymentView> _allPay = new List<PaymentView>();
        private List<EnrollmentView> _allEn = new List<EnrollmentView>();

        private readonly ChipBar _chips = new ChipBar();

        public PaymentsPage()
        {
            float sc = Math.Max(1f, FontManager.Scale);
            _from = UIX.Date(160); _from.ShowCheckBox = true; _from.Checked = false;
            _to = UIX.Date(160); _to.ShowCheckBox = true; _to.Checked = false;
            _student = UIX.Combo(230); _course = UIX.Combo(210); _search = UIX.Text(190);
            _grid = UIX.Grid();
            _summary = new TextLabel { Visible = false };

            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80 * sc));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(UIX.Header(L.T("nav_payments"), L.T("sub_payments")), 0, 0);

            FlowLayoutPanel filters = UIX.Flow();
            filters.Controls.Add(UIX.Field(L.T("flt_from"), _from, 160));
            filters.Controls.Add(UIX.Field(L.T("flt_to"), _to, 160));
            filters.Controls.Add(UIX.Field(L.T("f_student"), _student, 230));
            filters.Controls.Add(UIX.Field(L.T("f_course"), _course, 210));
            filters.Controls.Add(UIX.Field(L.T("btn_search"), _search, 190));

            FlowLayoutPanel btns = UIX.Flow();
            btns.Controls.Add(UIX.Button(L.T("btn_new_payment"), BtnKind.Primary, OnNew));
            btns.Controls.Add(UIX.Button(L.T("btn_print"), BtnKind.Secondary, delegate { if (_table != null) Exporter.Print(Owner, _table, L.T("nav_payments"), _summaryText); }));
            btns.Controls.Add(UIX.Button(L.T("btn_export"), BtnKind.Secondary, OnExport));
            btns.Controls.Add(UIX.Button(L.T("btn_reset_filters"), BtnKind.Secondary, delegate { ResetFilters(); }));
            btns.Controls.Add(UIX.Button(L.T("btn_delete"), BtnKind.Danger, OnDelete));
            root.Controls.Add(UIX.ToolbarCard(filters, btns), 0, 1);
            _chips.Margin = new Padding(0, 0, 0, 4); _chips.RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            root.Controls.Add(_chips, 0, 2);
            root.Controls.Add(UIX.GridCard(_grid, null), 0, 3);
            Controls.Add(root);

            EventHandler refill = delegate { if (!_loading) Fill(); };
            _from.ValueChanged += refill; _to.ValueChanged += refill; _student.SelectedIndexChanged += refill; _course.SelectedIndexChanged += refill; _search.TextChanged += refill;
        }

        public override void Reload()
        {
            _loading = true;
            _students = Database.GetStudents();
            _courses = Database.GetCourses(false);
            _allPay = Database.LoadPayments();
            _allEn = Database.LoadEnrollments();
            int ks = _student.SelectedIndex, kc = _course.SelectedIndex;
            _student.Items.Clear(); _student.Items.Add(L.T("flt_all")); foreach (Student s in _students) _student.Items.Add(s.FullName + (s.FatherName.Length > 0 ? " - " + s.FatherName : ""));
            _course.Items.Clear(); _course.Items.Add(L.T("flt_all")); foreach (Course c in _courses) _course.Items.Add(c.Name);
            _student.SelectedIndex = ks >= 0 && ks < _student.Items.Count ? ks : 0;
            _course.SelectedIndex = kc >= 0 && kc < _course.Items.Count ? kc : 0;
            _loading = false;
            Fill();
        }

        private void ResetFilters()
        {
            _loading = true;
            _from.Checked = false; _to.Checked = false; _student.SelectedIndex = 0; _course.SelectedIndex = 0; _search.Clear();
            _loading = false;
            Fill();
        }

        private void Fill()
        {
            string disp = AppConfig.DisplayCurrency;
            int sid = _student.SelectedIndex > 0 ? _students[_student.SelectedIndex - 1].Id : 0;
            int cid = _course.SelectedIndex > 0 ? _courses[_course.SelectedIndex - 1].Id : 0;
            string q = Money.NormalizeDigits(_search.Text ?? "").Trim().ToLowerInvariant();
            IEnumerable<PaymentView> list = _allPay;
            if (_from.Checked) list = list.Where(p => p.Date >= _from.Value.Date);
            if (_to.Checked) list = list.Where(p => p.Date <= _to.Value.Date);
            if (sid > 0) list = list.Where(p => p.StudentId == sid);
            if (cid > 0) list = list.Where(p => p.CourseId == cid);
            if (q.Length > 0) list = list.Where(p => Money.NormalizeDigits(p.StudentName + " " + p.CourseName + " " + p.Notes).ToLowerInvariant().Contains(q));
            List<PaymentView> rows = list.ToList();

            DataTable t = UIX.Table("Id", typeof(int), "Date", typeof(DateTime), "Student", typeof(string), "Course", typeof(string), "Amount", typeof(decimal),
                "Currency", typeof(string), "Rate", typeof(decimal), "Equivalent", typeof(string), "Notes", typeof(string));
            string[] k = { "Date", "col_date", "Student", "col_student", "Course", "col_course", "Amount", "col_amount", "Currency", "col_currency", "Rate", "col_rate", "Equivalent", "col_equivalent", "Notes", "col_notes" };
            for (int i = 0; i < k.Length; i += 2) t.Columns[k[i]].Caption = L.T(k[i + 1]);
            decimal total = 0m;
            foreach (PaymentView p in rows)
            {
                string other = p.Currency == Cur.AFN ? Cur.USD : Cur.AFN;
                string eq = p.CurrencyUnknown ? "-" : Money.Format(Money.Convert(p.Amount, p.Currency, other, p.Rate), other);
                t.Rows.Add(p.Id, p.Date, p.StudentName, p.CourseName, p.Amount, Money.Label(p.Currency), p.Rate, eq, p.IsLegacy ? L.T("legacy") + " " + p.Notes : p.Notes);
                if (!p.CurrencyUnknown) total += Money.Convert(p.Amount, p.Currency, disp, p.Rate);
            }
            decimal remaining = _allEn
                .Where(e => (sid == 0 || e.StudentId == sid) && (cid == 0 || e.CourseId == cid) && !e.CurrencyUnknown)
                .Sum(e => Money.Convert(e.Remaining, e.Currency, disp, e.Rate));
            _table = t;
            _grid.DataSource = t; UIX.FinishGrid(_grid);
            _summaryText = L.T("rep_count") + ": " + rows.Count + "   |   " + L.T("sum_payments") + ": " + Money.Format(total, disp) + "   |   " + L.T("sum_remaining") + ": " + Money.Format(remaining, disp);
            _chips.Set(_summaryText);
        }

        private void OnNew(object s, EventArgs e)
        {
            if (Database.LoadEnrollments().Count == 0) { Msg.Info(Owner, L.T("no_enrollments_yet")); return; }
            using (PaymentDialog d = new PaymentDialog(0))
                if (d.ShowDialog(Owner) == DialogResult.OK) { Reload(); Msg.Info(Owner, L.T("ok_saved")); }
        }

        private void OnDelete(object s, EventArgs e)
        {
            int id = UIX.SelectedId(_grid);
            if (id == 0) { Msg.Info(Owner, L.T("select_row")); return; }
            if (!Msg.ConfirmDanger(Owner, L.T("confirm_delete_payment"))) return;
            Database.DeletePayment(id);
            Reload();
            Msg.Info(Owner, L.T("ok_deleted"));
        }

        private void OnExport(object s, EventArgs e)
        {
            if (_table == null) return;
            using (SaveFileDialog d = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = L.T("nav_payments") + "-" + DateTime.Today.ToString("yyyyMMdd") + ".csv", Title = L.T("btn_export") })
                if (d.ShowDialog(Owner) == DialogResult.OK)
                {
                    try { Exporter.ExportCsv(_table, L.T("nav_payments"), _summaryText, d.FileName); Msg.Info(Owner, L.T("ok_exported")); }
                    catch (Exception ex) { Msg.Error(Owner, L.T("err_unexpected") + "\n" + ex.Message); }
                }
        }
    }
}
