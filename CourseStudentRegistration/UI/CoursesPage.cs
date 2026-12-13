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
    public class CourseEditDialog : BaseDialog
    {
        private readonly Course _c;
        private readonly InputBox _name, _fee, _duration, _desc;
        private readonly SelectBox _cur;
        private readonly CheckBox _active;
        private readonly ErrorProvider _err = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink, RightToLeft = L.IsRtl };

        public CourseEditDialog(Course c) : base(c.Id == 0 ? L.T("dlg_new_course") : L.T("dlg_edit_course"))
        {
            _c = c;
            const int W = 340;
            _name = UIX.Text(W); _fee = UIX.Text(W); _duration = UIX.Text(W); _desc = UIX.Text(W); _desc.Multiline = true; _desc.Height = 70;
            _name.MaxLength = 80; _desc.MaxLength = 500;
            _cur = UIX.Combo(W); _cur.Items.Add(Money.Name(Cur.AFN)); _cur.Items.Add(Money.Name(Cur.USD));
            _active = new CheckBox { Text = L.T("col_active"), Checked = c.IsActive || c.Id == 0, AutoSize = true, ForeColor = Theme.Text, Font = FontManager.Regular(10f) };
            _name.Text = c.Name; _fee.Text = c.Id == 0 ? "" : c.Fee.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            _duration.Text = c.DurationMonths > 0 ? c.DurationMonths.ToString() : ""; _desc.Text = c.Description; _cur.SelectedIndex = c.Currency == Cur.USD ? 1 : 0;

            FlowLayoutPanel f = UIX.Flow();
            f.FlowDirection = FlowDirection.TopDown; f.WrapContents = false; f.Dock = DockStyle.Fill; f.Padding = new Padding(22, 18, 22, 0);
            f.Controls.Add(UIX.Field(L.T("f_course_name"), _name, W));
            f.Controls.Add(UIX.Field(L.T("f_fee"), _fee, W));
            f.Controls.Add(UIX.Field(L.T("f_currency"), _cur, W));
            f.Controls.Add(UIX.Field(L.T("f_duration"), _duration, W));
            f.Controls.Add(UIX.Field(L.T("f_description"), _desc, W));
            f.Controls.Add(_active);
            Controls.Add(f);
            ClientSize = new Size(W + 70, 520 + ButtonBar.Height - 40);
            RoundButton save = UIX.Button(L.T("btn_save"), BtnKind.Primary, OnSave);
            RoundButton cancel = UIX.Button(L.T("btn_cancel"), BtnKind.Secondary, delegate { DialogResult = DialogResult.Cancel; });
            ButtonBar.Controls.Add(save); ButtonBar.Controls.Add(cancel);
            AcceptButton = save; CancelButton = cancel;
        }

        private void OnSave(object sender, EventArgs e)
        {
            decimal fee; int months = 0;
            bool ok = true;
            bool nOk = _name.Text.Trim().Length >= 2; _err.SetError(_name, nOk ? "" : L.T("v_course_name")); ok &= nOk;
            bool fOk = Money.TryParse(_fee.Text, out fee) && fee > 0m; _err.SetError(_fee, fOk ? "" : L.T("v_fee")); ok &= fOk;
            bool dOk = string.IsNullOrWhiteSpace(_duration.Text) || (int.TryParse(Money.NormalizeDigits(_duration.Text).Trim(), out months) && months >= 0 && months <= 120);
            _err.SetError(_duration, dOk ? "" : L.T("v_duration")); ok &= dOk;
            if (!ok) { Msg.Error(this, L.T("v_fix_fields")); return; }
            _c.Name = _name.Text.Trim(); _c.Fee = Money.Round(fee); _c.Currency = _cur.SelectedIndex == 1 ? Cur.USD : Cur.AFN;
            _c.DurationMonths = months; _c.Description = _desc.Text.Trim(); _c.IsActive = _active.Checked;
            try { Database.SaveCourse(_c); DialogResult = DialogResult.OK; }
            catch (AppException ex) { Msg.Error(this, L.T(ex.Key)); }
            catch (Exception ex) { Msg.Error(this, L.T("err_unexpected") + "\n" + ex.Message); }
        }
    }

    public class CourseStudentsDialog : BaseDialog
    {
        public CourseStudentsDialog(Course c) : base(L.T("dlg_course_students") + " - " + c.Name)
        {
            FormBorderStyle = FormBorderStyle.Sizable; MaximizeBox = true;
            ClientSize = new Size(900, 520); MinimumSize = new Size(700, 400);
            DataGridView g = UIX.Grid();
            DataTable t = UIX.Table("Id", typeof(int), "Student", typeof(string), "Father", typeof(string), "Phone", typeof(string), "Date", typeof(DateTime),
                "Fee", typeof(decimal), "Paid", typeof(decimal), "Remaining", typeof(decimal), "Currency", typeof(string));
            string[] k = { "Student", "col_student", "Father", "col_father", "Phone", "col_phone", "Date", "col_date", "Fee", "col_fee", "Paid", "col_paid", "Remaining", "col_remaining", "Currency", "col_currency" };
            for (int i = 0; i < k.Length; i += 2) t.Columns[k[i]].Caption = L.T(k[i + 1]);
            foreach (EnrollmentView e in Database.LoadEnrollments().Where(x => x.CourseId == c.Id).OrderBy(x => x.StudentName))
                t.Rows.Add(e.Id, e.StudentName, e.FatherName, e.Phone, e.EnrollDate, e.NetFee, e.Paid, e.Remaining, Money.Label(e.Currency));
            g.DataSource = t; UIX.FinishGrid(g);
            Panel p = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = Color.Transparent };
            p.Controls.Add(g);
            Controls.Add(p);
            p.BringToFront();
            RoundButton close = UIX.Button(L.T("btn_close"), BtnKind.Secondary, delegate { Close(); });
            ButtonBar.Controls.Add(close); CancelButton = close;
        }
    }

    public class CoursesPage : Page
    {
        private readonly DataGridView _grid;
        private readonly TextLabel _count;
        private List<Course> _courses = new List<Course>();

        private readonly ChipBar _chips = new ChipBar();

        public CoursesPage()
        {
            float sc = Math.Max(1f, FontManager.Scale);
            _grid = UIX.Grid();
            _count = new TextLabel { Visible = false };
            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80 * sc));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(UIX.Header(L.T("nav_courses"), L.T("sub_courses")), 0, 0);
            FlowLayoutPanel btns = UIX.Flow();
            btns.Controls.Add(UIX.Button(L.T("btn_add_course"), BtnKind.Primary, OnAdd));
            btns.Controls.Add(UIX.Button(L.T("btn_edit"), BtnKind.Secondary, OnEdit));
            btns.Controls.Add(UIX.Button(L.T("btn_toggle_active"), BtnKind.Secondary, OnToggle));
            btns.Controls.Add(UIX.Button(L.T("btn_course_students"), BtnKind.Secondary, OnStudents));
            btns.Controls.Add(UIX.Button(L.T("btn_delete"), BtnKind.Danger, OnDelete));
            root.Controls.Add(UIX.ToolbarCard(btns), 0, 1);
            _chips.Margin = new Padding(0, 0, 0, 4); _chips.RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            root.Controls.Add(_chips, 0, 2);
            root.Controls.Add(UIX.GridCard(_grid, null), 0, 3);
            Controls.Add(root);
            _grid.CellDoubleClick += delegate (object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) OnEdit(null, null); };
        }

        public override void Reload()
        {
            _courses = Database.GetCourses(false);
            DataTable t = UIX.Table("Id", typeof(int), "Name", typeof(string), "Fee", typeof(decimal), "Currency", typeof(string), "Months", typeof(int),
                "Active", typeof(string), "Students", typeof(int), "Description", typeof(string));
            string[] k = { "Name", "col_course", "Fee", "col_fee", "Currency", "col_currency", "Months", "col_duration", "Active", "col_active", "Students", "col_students_count", "Description", "col_description" };
            for (int i = 0; i < k.Length; i += 2) t.Columns[k[i]].Caption = L.T(k[i + 1]);
            foreach (Course c in _courses) t.Rows.Add(c.Id, c.Name, c.Fee, Money.Label(c.Currency), c.DurationMonths, c.IsActive ? L.T("yes") : L.T("no"), c.StudentCount, c.Description);
            _grid.DataSource = t; UIX.FinishGrid(_grid);
            _chips.Set(L.T("rep_count") + ": " + t.Rows.Count);
        }

        private Course Selected()
        {
            int id = UIX.SelectedId(_grid);
            Course c = _courses.FirstOrDefault(x => x.Id == id);
            if (c == null) Msg.Info(Owner, L.T("select_row"));
            return c;
        }

        private void OnAdd(object s, EventArgs e)
        {
            using (CourseEditDialog d = new CourseEditDialog(new Course { Currency = AppConfig.DisplayCurrency, IsActive = true }))
                if (d.ShowDialog(Owner) == DialogResult.OK) { Reload(); Msg.Info(Owner, L.T("ok_saved")); }
        }

        private void OnEdit(object s, EventArgs e)
        {
            Course c = Selected(); if (c == null) return;
            if (c.StudentCount > 0 && !Msg.Confirm(Owner, L.T("confirm_edit_course_fee"))) return;
            using (CourseEditDialog d = new CourseEditDialog(c)) if (d.ShowDialog(Owner) == DialogResult.OK) { Reload(); Msg.Info(Owner, L.T("ok_saved")); }
        }

        private void OnToggle(object s, EventArgs e)
        {
            Course c = Selected(); if (c == null) return;
            Database.SetCourseActive(c.Id, !c.IsActive);
            Reload();
        }

        private void OnStudents(object s, EventArgs e)
        {
            Course c = Selected(); if (c == null) return;
            using (CourseStudentsDialog d = new CourseStudentsDialog(c)) d.ShowDialog(Owner);
        }

        private void OnDelete(object s, EventArgs e)
        {
            Course c = Selected(); if (c == null) return;
            if (c.StudentCount > 0) { Msg.Error(Owner, L.T("err_course_has_records")); return; }
            if (!Msg.ConfirmDanger(Owner, L.T("confirm_delete_course"))) return;
            try { Database.DeleteCourse(c.Id); Reload(); Msg.Info(Owner, L.T("ok_deleted")); }
            catch (AppException ex) { Msg.Error(Owner, L.T(ex.Key)); }
        }
    }
}
