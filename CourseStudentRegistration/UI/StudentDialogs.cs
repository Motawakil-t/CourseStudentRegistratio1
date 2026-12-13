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
    /// <summary>Edit the personal data of a student.</summary>
    public class StudentEditDialog : BaseDialog
    {
        private readonly Student _s;
        private readonly InputBox _name, _father, _phone, _address, _notes;
        private readonly ErrorProvider _err = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink, RightToLeft = L.IsRtl };

        public StudentEditDialog(Student s) : base(L.T("dlg_edit_student"))
        {
            _s = s;
            const int W = 340;
            _name = UIX.Text(W); _father = UIX.Text(W); _phone = UIX.Text(W); _address = UIX.Text(W); _notes = UIX.Text(W); _notes.Multiline = true; _notes.Height = 60;
            _name.Text = s.FullName; _father.Text = s.FatherName; _phone.Text = s.Phone; _address.Text = s.Address; _notes.Text = s.Notes;
            FlowLayoutPanel f = UIX.Flow();
            f.FlowDirection = FlowDirection.TopDown; f.WrapContents = false; f.Padding = new Padding(22, 18, 22, 0); f.Dock = DockStyle.Fill;
            f.Controls.Add(UIX.Field(L.T("f_student_name"), _name, W));
            f.Controls.Add(UIX.Field(L.T("f_father_name"), _father, W));
            f.Controls.Add(UIX.Field(L.T("f_phone"), _phone, W));
            f.Controls.Add(UIX.Field(L.T("f_address"), _address, W));
            f.Controls.Add(UIX.Field(L.T("f_notes"), _notes, W));
            Controls.Add(f);
            ClientSize = new Size(W + 70, 480 + ButtonBar.Height - 40);
            RoundButton save = UIX.Button(L.T("btn_save"), BtnKind.Primary, OnSave);
            RoundButton cancel = UIX.Button(L.T("btn_cancel"), BtnKind.Secondary, delegate { DialogResult = DialogResult.Cancel; });
            ButtonBar.Controls.Add(save); ButtonBar.Controls.Add(cancel);
            AcceptButton = save; CancelButton = cancel;
        }

        private void OnSave(object sender, EventArgs e)
        {
            string phone = UIX.Phone(_phone.Text);
            int digits = phone.Count(char.IsDigit);
            bool chars = phone.All(ch => char.IsDigit(ch) || ch == '+' || ch == ' ' || ch == '-');
            bool ok = true;
            _err.SetError(_name, _name.Text.Trim().Length >= 2 ? "" : L.T("v_name")); ok &= _name.Text.Trim().Length >= 2;
            _err.SetError(_father, _father.Text.Trim().Length >= 2 ? "" : L.T("v_father")); ok &= _father.Text.Trim().Length >= 2;
            bool pOk = chars && digits >= 9 && digits <= 15;
            _err.SetError(_phone, pOk ? "" : L.T("v_phone")); ok &= pOk;
            if (!ok) { Msg.Error(this, L.T("v_fix_fields")); return; }
            _s.FullName = _name.Text.Trim(); _s.FatherName = _father.Text.Trim(); _s.Phone = phone; _s.Address = _address.Text.Trim(); _s.Notes = _notes.Text.Trim();
            try { Database.UpdateStudent(_s); DialogResult = DialogResult.OK; }
            catch (AppException ex) { Msg.Error(this, L.T(ex.Key)); }
            catch (Exception ex) { Msg.Error(this, L.T("err_unexpected") + "\n" + ex.Message); }
        }
    }

    /// <summary>Register a payment for an existing enrollment.</summary>
    public class PaymentDialog : BaseDialog
    {
        private readonly SelectBox _student, _enroll, _currency;
        private readonly DateBox _date;
        private readonly InputBox _amount, _rate, _notes;
        private readonly TextLabel _info;
        private readonly ErrorProvider _err = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink, RightToLeft = L.IsRtl };
        private List<EnrollmentView> _all;
        private List<int> _studentIds = new List<int>();
        private List<EnrollmentView> _forStudent = new List<EnrollmentView>();
        private bool _loading;

        public PaymentDialog(int presetEnrollmentId) : base(L.T("dlg_new_payment"))
        {
            const int W = 340;
            _all = Database.LoadEnrollments();
            _student = UIX.Combo(W); _enroll = UIX.Combo(W); _currency = UIX.Combo(W);
            _date = UIX.Date(W); _amount = UIX.Text(W); _rate = UIX.Text(W); _notes = UIX.Text(W); _notes.Multiline = true; _notes.Height = 54;
            _currency.Items.Add(Money.Name(Cur.AFN)); _currency.Items.Add(Money.Name(Cur.USD));
            _rate.Text = Money.Format(Database.GetRate()).Replace(",", "");
            _info = new TextLabel { AutoSize = false, Width = W, Height = 48, ForeColor = Theme.Dark, BackColor = Color.Transparent };

            FlowLayoutPanel f = UIX.Flow();
            f.FlowDirection = FlowDirection.TopDown; f.WrapContents = false; f.Dock = DockStyle.Fill; f.Padding = new Padding(22, 18, 22, 0);
            f.Controls.Add(UIX.Field(L.T("f_student"), _student, W));
            f.Controls.Add(UIX.Field(L.T("f_course"), _enroll, W));
            f.Controls.Add(UIX.Field(L.T("f_pay_date"), _date, W));
            f.Controls.Add(UIX.Field(L.T("f_pay_amount"), _amount, W));
            f.Controls.Add(UIX.Field(L.T("f_currency"), _currency, W));
            f.Controls.Add(UIX.Field(L.T("f_rate_usd"), _rate, W));
            f.Controls.Add(UIX.Field(L.T("f_notes"), _notes, W));
            f.Controls.Add(_info);
            Controls.Add(f);
            ClientSize = new Size(W + 70, 700 + ButtonBar.Height - 40);

            RoundButton save = UIX.Button(L.T("btn_save"), BtnKind.Primary, OnSave);
            RoundButton cancel = UIX.Button(L.T("btn_cancel"), BtnKind.Secondary, delegate { DialogResult = DialogResult.Cancel; });
            ButtonBar.Controls.Add(save); ButtonBar.Controls.Add(cancel);
            AcceptButton = save; CancelButton = cancel;

            _loading = true;
            var students = _all.GroupBy(e => e.StudentId).Select(g => g.First()).OrderBy(e => e.StudentName).ToList();
            foreach (EnrollmentView e in students)
            {
                _studentIds.Add(e.StudentId);
                _student.Items.Add(e.StudentName + (string.IsNullOrEmpty(e.FatherName) ? "" : " - " + e.FatherName) + "  (" + e.Phone + ")");
            }
            _loading = false;
            _student.SelectedIndexChanged += delegate { FillEnrollments(0); };
            _enroll.SelectedIndexChanged += delegate { OnEnrollChanged(); };
            _amount.TextChanged += delegate { UpdateInfo(); };
            _rate.TextChanged += delegate { UpdateInfo(); };
            _currency.SelectedIndexChanged += delegate { UpdateInfo(); };

            if (presetEnrollmentId > 0)
            {
                EnrollmentView pre = _all.FirstOrDefault(x => x.Id == presetEnrollmentId);
                if (pre != null) { _student.SelectedIndex = _studentIds.IndexOf(pre.StudentId); FillEnrollments(presetEnrollmentId); }
            }
        }

        private void FillEnrollments(int selectId)
        {
            if (_loading) return;
            _enroll.Items.Clear();
            _forStudent = new List<EnrollmentView>();
            if (_student.SelectedIndex >= 0)
            {
                int sid = _studentIds[_student.SelectedIndex];
                _forStudent = _all.Where(e => e.StudentId == sid).OrderBy(e => e.CourseName).ToList();
                foreach (EnrollmentView e in _forStudent)
                    _enroll.Items.Add(e.CourseName + "  -  " + L.T("col_remaining") + ": " + Money.Format(e.Remaining, e.Currency));
            }
            int idx = selectId > 0 ? _forStudent.FindIndex(x => x.Id == selectId) : (_forStudent.Count == 1 ? 0 : -1);
            if (idx >= 0) _enroll.SelectedIndex = idx;
            UpdateInfo();
        }

        private EnrollmentView Selected { get { return _enroll.SelectedIndex >= 0 && _enroll.SelectedIndex < _forStudent.Count ? _forStudent[_enroll.SelectedIndex] : null; } }

        private void OnEnrollChanged()
        {
            EnrollmentView e = Selected;
            if (e != null && !e.CurrencyUnknown) _currency.SelectedIndex = e.Currency == Cur.USD ? 1 : 0;
            UpdateInfo();
        }

        private void UpdateInfo()
        {
            EnrollmentView e = Selected;
            if (e == null) { _info.Text = ""; return; }
            if (e.CurrencyUnknown) { _info.Text = L.T("err_legacy_currency_first"); return; }
            decimal amt, rate;
            Money.TryParse(_amount.Text, out amt); Money.TryParse(_rate.Text, out rate);
            string cur = _currency.SelectedIndex == 1 ? Cur.USD : Cur.AFN;
            decimal inFee = Money.Convert(amt, cur, e.Currency, rate);
            string other = cur == Cur.AFN ? Cur.USD : Cur.AFN;
            _info.Text = L.T("col_remaining") + ": " + Money.Format(e.Remaining, e.Currency) + "   >   " + Money.Format(Math.Max(0m, e.Remaining - inFee), e.Currency)
                + "\n" + L.T("equiv") + ": " + Money.Format(Money.Convert(amt, cur, other, rate), other);
        }

        private void OnSave(object sender, EventArgs e)
        {
            decimal amt, rate;
            bool ok = true;
            EnrollmentView en = Selected;
            _err.SetError(_student, _student.SelectedIndex >= 0 ? "" : L.T("v_student")); ok &= _student.SelectedIndex >= 0;
            _err.SetError(_enroll, en != null ? "" : L.T("v_course")); ok &= en != null;
            bool aOk = Money.TryParse(_amount.Text, out amt) && amt > 0m;
            _err.SetError(_amount, aOk ? "" : L.T("v_amount")); ok &= aOk;
            bool rOk = Money.TryParse(_rate.Text, out rate) && rate > 0m;
            _err.SetError(_rate, rOk ? "" : L.T("v_rate")); ok &= rOk;
            bool dOk = _date.Value.Date <= DateTime.Today.AddDays(1);
            _err.SetError(_date, dOk ? "" : L.T("v_date")); ok &= dOk;
            if (!ok) { Msg.Error(this, L.T("v_fix_fields")); return; }
            if (en.CurrencyUnknown) { Msg.Error(this, L.T("err_legacy_currency_first")); return; }
            string cur = _currency.SelectedIndex == 1 ? Cur.USD : Cur.AFN;
            if (Money.Convert(amt, cur, en.Currency, rate) > en.Remaining + 0.005m && !Msg.Confirm(this, L.T("confirm_overpay"))) return;
            try
            {
                Database.AddPayment(en.Id, _date.Value.Date, Money.Round(amt), cur, rate, _notes.Text.Trim());
                DialogResult = DialogResult.OK;
            }
            catch (AppException ex) { Msg.Error(this, L.T(ex.Key)); }
            catch (Exception ex) { Msg.Error(this, L.T("err_unexpected") + "\n" + ex.Message); }
        }
    }

    /// <summary>Student file: personal data, enrollments, payments and balance.</summary>
    public class StudentProfileDialog : BaseDialog
    {
        private readonly int _studentId;
        private Student _s;
        private TextLabel _head, _details, _totals;
        private DataGridView _gEnroll, _gPay;
        private readonly RoundButton _btnPay, _btnCur;
        private List<EnrollmentView> _enrollments;

        private readonly ChipBar _chips = new ChipBar();
        private readonly AvatarBox _avatar = new AvatarBox { Size = new Size(72, 72) };
        private readonly TextLabel _name;

        private class AvatarBox : SeeThrough
        {
            public string Initial = "?";
            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(2, 2, Width - 6, Height - 6);
                using (System.Drawing.Drawing2D.LinearGradientBrush b = new System.Drawing.Drawing2D.LinearGradientBrush(r, Theme.Light, Theme.Primary, 55f)) g.FillEllipse(b, r);
                using (Font f = FontManager.Bold(20f)) TextRenderer.DrawText(g, Initial, f, r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }

        private static CardPanel TitledCard(string title, Control content)
        {
            CardPanel c = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(12, 10, 12, 18) };
            c.Controls.Add(content);
            c.Controls.Add(new TextLabel { Text = title, Dock = DockStyle.Top, Height = 30, Font = FontManager.Bold(11f), ForeColor = Theme.Dark, BackColor = Color.Transparent, Padding = new Padding(6, 0, 6, 0), TextAlign = L.IsRtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft });
            return c;
        }

        public StudentProfileDialog(int studentId) : base(L.T("dlg_profile"))
        {
            _studentId = studentId;
            FormBorderStyle = FormBorderStyle.Sizable; MaximizeBox = true;
            ClientSize = new Size(1020, 740); MinimumSize = new Size(860, 640);

            _name = new TextLabel { Dock = DockStyle.Top, Height = 40, Font = FontManager.Bold(17f), ForeColor = Theme.Dark, BackColor = Color.Transparent, TextAlign = L.IsRtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft };
            _details = new TextLabel { Dock = DockStyle.Fill, ForeColor = Theme.Text, BackColor = Color.Transparent, Font = FontManager.Regular(10.5f), TextAlign = L.IsRtl ? ContentAlignment.TopRight : ContentAlignment.TopLeft };
            _head = _name;
            CardPanel top = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(20, 14, 20, 22) };
            Panel info = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            info.Controls.Add(_details); info.Controls.Add(_name);
            _avatar.Dock = L.IsRtl ? DockStyle.Right : DockStyle.Left; _avatar.Width = 90;
            top.Controls.Add(info); top.Controls.Add(_avatar);

            _gEnroll = UIX.Grid(); _gPay = UIX.Grid();
            _totals = new TextLabel { Visible = false };
            _chips.Margin = new Padding(0, 0, 0, 2); _chips.RightToLeft = RightToLeft;

            TableLayoutPanel body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(22, 18, 22, 0), BackColor = Color.Transparent };
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 152));
            body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            body.Controls.Add(top, 0, 0);
            body.Controls.Add(_chips, 0, 1);
            body.Controls.Add(TitledCard(L.T("prof_enrollments"), _gEnroll), 0, 2);
            body.Controls.Add(TitledCard(L.T("prof_payments"), _gPay), 0, 3);
            Controls.Add(body);
            body.BringToFront();

            _btnPay = UIX.Button(L.T("btn_new_payment"), BtnKind.Primary, OnPay);
            _btnCur = UIX.Button(L.T("btn_set_currency"), BtnKind.Secondary, OnSetCurrency);
            RoundButton edit = UIX.Button(L.T("btn_edit"), BtnKind.Secondary, OnEdit);
            RoundButton close = UIX.Button(L.T("btn_close"), BtnKind.Secondary, delegate { Close(); });
            ButtonBar.Controls.Add(_btnPay); ButtonBar.Controls.Add(edit); ButtonBar.Controls.Add(_btnCur); ButtonBar.Controls.Add(close);
            CancelButton = close;
            _gEnroll.SelectionChanged += delegate { UpdateButtons(); };
            Reload();
        }

        private void Reload()
        {
            _s = Database.GetStudent(_studentId);
            if (_s == null) { Close(); return; }
            _head.Text = _s.FullName; _avatar.Initial = _s.FullName.Length > 0 ? _s.FullName.Substring(0, 1).ToUpperInvariant() : "?"; _avatar.Invalidate();
            _details.Text = L.T("f_father_name") + ": " + _s.FatherName + "\n" + L.T("f_phone") + ": " + _s.Phone + "\n" + L.T("f_address") + ": " + _s.Address
                + (string.IsNullOrEmpty(_s.Notes) ? "" : "\n" + L.T("f_notes") + ": " + _s.Notes);
            _enrollments = Database.LoadEnrollments().Where(e => e.StudentId == _studentId).ToList();

            DataTable te = UIX.Table("Id", typeof(int), "Course", typeof(string), "Date", typeof(DateTime), "Fee", typeof(decimal), "Discount", typeof(decimal),
                "Paid", typeof(decimal), "Remaining", typeof(decimal), "Currency", typeof(string));
            string[] k = { "Course", "col_course", "Date", "col_date", "Fee", "col_fee", "Discount", "col_discount", "Paid", "col_paid", "Remaining", "col_remaining", "Currency", "col_currency" };
            for (int i = 0; i < k.Length; i += 2) te.Columns[k[i]].Caption = L.T(k[i + 1]);
            string disp = AppConfig.DisplayCurrency; decimal paidSum = 0m, remSum = 0m;
            foreach (EnrollmentView e in _enrollments)
            {
                te.Rows.Add(e.Id, e.CourseName, e.EnrollDate, e.Fee, e.Discount, e.Paid, e.Remaining, Money.Label(e.Currency));
                if (!e.CurrencyUnknown) { remSum += Money.Convert(e.Remaining, e.Currency, disp, e.Rate); }
            }
            _gEnroll.DataSource = te; UIX.FinishGrid(_gEnroll);

            DataTable tp = UIX.Table("Id", typeof(int), "Date", typeof(DateTime), "Course", typeof(string), "Amount", typeof(decimal), "Currency", typeof(string), "Rate", typeof(decimal), "Notes", typeof(string));
            string[] k2 = { "Date", "col_date", "Course", "col_course", "Amount", "col_amount", "Currency", "col_currency", "Rate", "col_rate", "Notes", "col_notes" };
            for (int i = 0; i < k2.Length; i += 2) tp.Columns[k2[i]].Caption = L.T(k2[i + 1]);
            foreach (PaymentView p in Database.LoadPayments().Where(p => p.StudentId == _studentId))
            {
                tp.Rows.Add(p.Id, p.Date, p.CourseName, p.Amount, Money.Label(p.Currency), p.Rate, p.IsLegacy ? L.T("legacy") + " " + p.Notes : p.Notes);
                if (!p.CurrencyUnknown) paidSum += Money.Convert(p.Amount, p.Currency, disp, p.Rate);
            }
            _gPay.DataSource = tp; UIX.FinishGrid(_gPay);
            _chips.Set(L.T("sum_paid") + ": " + Money.Format(paidSum, disp) + " | " + L.T("sum_remaining") + ": " + Money.Format(remSum, disp));
            UpdateButtons();
        }

        private EnrollmentView SelectedEnrollment()
        {
            int id = UIX.SelectedId(_gEnroll);
            return _enrollments == null ? null : _enrollments.FirstOrDefault(e => e.Id == id);
        }

        private void UpdateButtons()
        {
            EnrollmentView e = SelectedEnrollment();
            _btnPay.Enabled = e != null && !e.CurrencyUnknown;
            _btnCur.Visible = e != null && e.CurrencyUnknown;
        }

        private void OnPay(object sender, EventArgs ev)
        {
            EnrollmentView e = SelectedEnrollment();
            if (e == null) { Msg.Info(this, L.T("select_row")); return; }
            using (PaymentDialog d = new PaymentDialog(e.Id)) if (d.ShowDialog(this) == DialogResult.OK) Reload();
        }

        private void OnEdit(object sender, EventArgs ev)
        {
            using (StudentEditDialog d = new StudentEditDialog(_s)) if (d.ShowDialog(this) == DialogResult.OK) Reload();
        }

        private void OnSetCurrency(object sender, EventArgs ev)
        {
            EnrollmentView e = SelectedEnrollment();
            if (e == null || !e.CurrencyUnknown) return;
            using (BaseDialog d = new BaseDialog(L.T("btn_set_currency")))
            {
                TextLabel l = new TextLabel { Text = L.T("legacy_currency_help"), AutoSize = false, Location = new Point(20, 18), Size = new Size(360, 70), BackColor = Color.Transparent };
                SelectBox c = UIX.Combo(360); c.Location = new Point(20, 96);
                c.Items.Add(Money.Name(Cur.AFN)); c.Items.Add(Money.Name(Cur.USD)); c.SelectedIndex = 0;
                d.Controls.Add(l); d.Controls.Add(c);
                d.ClientSize = new Size(400, 150 + d.ButtonBar.Height);
                RoundButton ok = UIX.Button(L.T("btn_save"), BtnKind.Primary, delegate { d.DialogResult = DialogResult.OK; });
                RoundButton no = UIX.Button(L.T("btn_cancel"), BtnKind.Secondary, delegate { d.DialogResult = DialogResult.Cancel; });
                d.ButtonBar.Controls.Add(ok); d.ButtonBar.Controls.Add(no);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (!Msg.Confirm(this, L.T("confirm_set_currency"))) return;
                try { Database.SetLegacyCurrency(e.Id, c.SelectedIndex == 1 ? Cur.USD : Cur.AFN); Reload(); }
                catch (AppException ex) { Msg.Error(this, L.T(ex.Key)); }
            }
        }
    }
}
