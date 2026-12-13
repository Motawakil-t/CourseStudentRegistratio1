using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Models;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    /// <summary>Student registration form.</summary>
    public class EnrollPage : Page
    {
        private InputBox _name, _father, _phone, _address, _fee, _discount, _paid, _balance, _notes;
        private SelectBox _course, _currency;
        private DateBox _date;
        private TextLabel _equiv, _rateInfo;
        private readonly ErrorProvider _err = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink, RightToLeft = L.IsRtl };
        private List<Course> _courses = new List<Course>();
        private string _prevCur = Cur.AFN;
        private decimal _exchangeRate = Money.DefaultRate;
        private bool _loading;

        private HeroCard _hero;

        public EnrollPage()
        {
            float sc = Math.Max(1f, FontManager.Scale);
            AutoScrollMinSize = new Size(690, (int)(660 * sc));
            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80 * sc));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330));
            PageHeader hd = UIX.Header(L.T("nav_enroll"), L.T("sub_enroll"));
            root.Controls.Add(hd, 0, 0); root.SetColumnSpan(hd, 2);

            const int W = 260;
            _name = UIX.Text(W); _father = UIX.Text(W); _phone = UIX.Text(W); _address = UIX.Text(W * 2 + 18);
            _course = UIX.Combo(W); _currency = UIX.Combo(W); _date = UIX.Date(W);
            _fee = UIX.Text(W); _discount = UIX.Text(W); _paid = UIX.Text(W);
            _balance = UIX.Text(W); _balance.ReadOnly = true; _balance.TabStop = false;
            _notes = UIX.Text(W * 2 + 18); _notes.Multiline = true; _notes.Height = 84;
            _name.MaxLength = 100; _father.MaxLength = 100; _phone.MaxLength = 30; _address.MaxLength = 200; _notes.MaxLength = 500;
            _currency.Items.Add(Money.Name(Cur.AFN)); _currency.Items.Add(Money.Name(Cur.USD));
            _currency.SelectedIndex = 0;

            CardPanel form = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 16, 6), Padding = new Padding(24, 18, 24, 24) };
            SmoothPanel scroller = new SmoothPanel { Dock = DockStyle.Fill };
            _grid = new WrapGrid();
            scroller.Controls.Add(_grid);
            AddSection(L.T("sec_student"));
            AddField(L.T("f_student_name"), _name, false);
            AddField(L.T("f_father_name"), _father, false);
            AddField(L.T("f_phone"), _phone, false);
            AddField(L.T("f_address"), _address, true);
            AddSection(L.T("sec_course"));
            AddField(L.T("f_course"), _course, false);
            AddField(L.T("f_enroll_date"), _date, false);
            AddField(L.T("f_currency"), _currency, false);
            AddField(L.T("f_fee"), _fee, false);
            AddField(L.T("f_discount"), _discount, false);
            AddField(L.T("f_paid"), _paid, false);
            AddField(L.T("f_balance"), _balance, false);
            AddField(L.T("f_notes"), _notes, true);
            form.Controls.Add(scroller);
            scroller.SizeChanged += delegate { _grid.Relayout(scroller.ClientSize.Width - 26, 270); };
            scroller.HandleCreated += delegate { _grid.Relayout(scroller.ClientSize.Width - 26, 270); };
            root.Controls.Add(form, 0, 1);

            // right column: live summary + buttons
            TableLayoutPanel right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 216 * sc));
            right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _hero = new HeroCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10) };
            right.Controls.Add(_hero, 0, 0);

            CardPanel eq = new CardPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = new Padding(0, 0, 0, 12), Padding = new Padding(18, 14, 18, 20) };
            _equiv = new TextLabel { AutoSize = false, Dock = DockStyle.Top, Height = (int)(92 * sc), ForeColor = Theme.Text, BackColor = Color.Transparent, Font = FontManager.Regular(9.5f) };
            _rateInfo = new TextLabel { AutoSize = false, Dock = DockStyle.Top, Height = (int)(26 * sc), ForeColor = Theme.Muted, BackColor = Color.Transparent, Font = FontManager.Regular(9f) };
            eq.Controls.Add(_rateInfo); eq.Controls.Add(_equiv);
            TextLabel eqt = new TextLabel { Text = L.T("equiv"), Dock = DockStyle.Top, Height = (int)(26 * sc), Font = FontManager.Bold(10.5f), ForeColor = Theme.Dark, BackColor = Color.Transparent };
            eq.Controls.Add(eqt);
            right.Controls.Add(eq, 0, 1);

            FlowLayoutPanel buttons = UIX.Flow();
            buttons.FlowDirection = FlowDirection.TopDown; buttons.WrapContents = false; buttons.Dock = DockStyle.Top;
            RoundButton save = UIX.Button(L.T("btn_save"), BtnKind.Primary, OnSave); save.Width = 322;
            RoundButton clr = UIX.Button(L.T("btn_clear"), BtnKind.Danger, delegate { ClearForm(); }); clr.Width = 322;
            RoundButton cancel = UIX.Button(L.T("btn_cancel"), BtnKind.Danger, OnCancel); cancel.Width = 322;
            foreach (RoundButton rb in new[] { save, clr, cancel }) rb.Margin = new Padding(0, 0, 0, 8);
            buttons.Controls.Add(save); buttons.Controls.Add(clr); buttons.Controls.Add(cancel);
            right.Controls.Add(buttons, 0, 2);
            root.Controls.Add(right, 1, 1);
            Controls.Add(root);

            _course.SelectedIndexChanged += delegate { OnCourseChanged(); };
            _currency.SelectedIndexChanged += delegate { OnCurrencyChanged(); };
            _fee.TextChanged += delegate { Recalc(); };
            _discount.TextChanged += delegate { Recalc(); };
            _paid.TextChanged += delegate { Recalc(); };
        }

        private WrapGrid _grid;

        private void AddField(string caption, Control input, bool wide)
        {
            _grid.AddItem(UIX.Field(caption, input, 260), wide);
        }

        private void AddSection(string text)
        {
            TextLabel l = Section(text);
            _grid.AddItem(l, true);
        }

        private static TextLabel Section(string text)
        {
            return new TextLabel { Text = text, AutoSize = false, Width = 520, Height = (int)(34 * Math.Max(1f, FontManager.Scale)), Font = FontManager.Bold(11.5f), ForeColor = Theme.Dark, BackColor = Color.Transparent, Margin = new Padding(0, 6, 0, 4), TextAlign = L.IsRtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft };
        }

        private string CurrentCurrency { get { return _currency.SelectedIndex == 1 ? Cur.USD : Cur.AFN; } }

        public override void Reload()
        {
            _loading = true;
            _courses = Database.GetCourses(true);
            string keep = _course.SelectedItem == null ? null : _course.SelectedItem.ToString();
            _course.Items.Clear();
            foreach (Course c in _courses) _course.Items.Add(c.Name);
            if (keep != null && _course.Items.Contains(keep)) _course.SelectedItem = keep;
            _loading = false;
            _exchangeRate = Database.GetRate();
            _rateInfo.Text = L.T("dash_rate") + ": " + Money.RateText(_exchangeRate);
            Recalc();
        }

        private Course SelectedCourse
        {
            get { return _course.SelectedIndex >= 0 && _course.SelectedIndex < _courses.Count ? _courses[_course.SelectedIndex] : null; }
        }

        private void OnCourseChanged()
        {
            if (_loading) return;
            Course c = SelectedCourse;
            if (c == null) return;
            _fee.Text = Money.Format(Money.Convert(c.Fee, c.Currency, CurrentCurrency, _exchangeRate)).Replace(",", "");
            Recalc();
        }

        private void OnCurrencyChanged()
        {
            if (_loading) return;
            string now = CurrentCurrency;
            if (now == _prevCur) return;
            foreach (InputBox tb in new[] { _fee, _discount, _paid })
            {
                decimal v;
                if (Money.TryParse(tb.Text, out v)) tb.Text = Money.Convert(v, _prevCur, now, _exchangeRate).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            }
            _prevCur = now;
            Recalc();
        }

        private void Recalc()
        {
            decimal fee = 0, disc = 0, paid = 0;
            Money.TryParse(_fee.Text, out fee); Money.TryParse(_discount.Text, out disc); Money.TryParse(_paid.Text, out paid);
            decimal net = Math.Max(0m, fee - disc);
            decimal bal = Math.Max(0m, net - paid);
            string cur = CurrentCurrency, other = cur == Cur.AFN ? Cur.USD : Cur.AFN;
            _balance.Text = Money.Format(bal) + " " + Money.Label(cur);
            _equiv.Text = L.T("sum_fee") + ":  " + Money.Format(Money.Convert(net, cur, other, _exchangeRate), other)
                + "\n" + L.T("f_paid") + ":  " + Money.Format(Money.Convert(paid, cur, other, _exchangeRate), other)
                + "\n" + L.T("f_balance") + ":  " + Money.Format(Money.Convert(bal, cur, other, _exchangeRate), other);
            if (_hero == null) return;
            double pct = net > 0m ? (double)(paid / net) : 0; if (pct > 1) pct = 1;
            _hero.RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            _hero.Title = L.T("enroll_summary");
            _hero.BigCaption = L.T("f_balance");
            _hero.SetBig(bal, Money.Label(cur), false);
            _hero.SetPct(pct, false);
            _hero.PctText = L.Fmt("dash_collected", Math.Round(pct * 100).ToString("0"));
            _hero.Rows.Clear();
            _hero.Rows.Add(new System.Collections.Generic.KeyValuePair<string, string>(L.T("sum_fee"), Money.Format(net, cur)));
            _hero.Rows.Add(new System.Collections.Generic.KeyValuePair<string, string>(L.T("f_paid"), Money.Format(paid, cur)));
            _hero.Invalidate();
        }

        private bool Check(Control c, bool ok, string key, ref Control first)
        {
            _err.SetError(c, ok ? "" : L.T(key));
            if (!ok && first == null) first = c;
            return ok;
        }

        private bool Validate(out decimal fee, out decimal disc, out decimal paid)
        {
            Control first = null;
            fee = disc = paid = 0m;
            string phone = UIX.Phone(_phone.Text);
            int digits = 0; foreach (char ch in phone) if (char.IsDigit(ch)) digits++;
            bool phoneChars = true; foreach (char ch in phone) if (!(char.IsDigit(ch) || ch == '+' || ch == ' ' || ch == '-')) phoneChars = false;

            Check(_name, _name.Text.Trim().Length >= 2, "v_name", ref first);
            Check(_father, _father.Text.Trim().Length >= 2, "v_father", ref first);
            Check(_phone, phoneChars && digits >= 9 && digits <= 15, "v_phone", ref first);
            Check(_course, SelectedCourse != null, "v_course", ref first);
            bool feeOk = Money.TryParse(_fee.Text, out fee) && fee > 0m;
            Check(_fee, feeOk, "v_fee", ref first);
            bool discOk = string.IsNullOrWhiteSpace(_discount.Text) || Money.TryParse(_discount.Text, out disc);
            Check(_discount, discOk && (!feeOk || disc <= fee), "v_discount", ref first);
            bool paidOk = string.IsNullOrWhiteSpace(_paid.Text) || Money.TryParse(_paid.Text, out paid);
            Check(_paid, paidOk && (!feeOk || paid <= fee - disc), "v_paid", ref first);
            Check(_date, _date.Value.Date <= DateTime.Today.AddDays(1), "v_date", ref first);
            if (first != null) first.Focus();
            return first == null;
        }

        private void OnSave(object sender, EventArgs e)
        {
            decimal fee, disc, paid;
            if (!Validate(out fee, out disc, out paid)) { Msg.Error(Owner, L.T("v_fix_fields")); return; }
            try
            {
                bool existing;
                Student s = new Student { FullName = _name.Text.Trim(), FatherName = _father.Text.Trim(), Phone = UIX.Phone(_phone.Text), Address = _address.Text.Trim() };
                Database.Enroll(s, SelectedCourse.Id, _date.Value.Date, Money.Round(fee), Money.Round(disc), CurrentCurrency, Money.Round(paid), _notes.Text.Trim(), out existing);
                Msg.Info(Owner, existing ? L.T("ok_enrolled_existing") : L.T("ok_enrolled"));
                ClearForm();
            }
            catch (AppException ex) { Msg.Error(Owner, L.T(ex.Key)); }
            catch (Exception ex) { Msg.Error(Owner, L.T("err_unexpected") + "\n" + ex.Message); }
        }

        private bool IsDirty()
        {
            return _name.Text.Length > 0 || _father.Text.Length > 0 || _phone.Text.Length > 0 || _address.Text.Length > 0 || _paid.Text.Length > 0 || _notes.Text.Length > 0;
        }

        private void OnCancel(object sender, EventArgs e)
        {
            if (IsDirty() && !Msg.Confirm(Owner, L.T("confirm_discard"))) return;
            ClearForm();
            GoTo(MainForm.PageDashboard);
        }

        private void ClearForm()
        {
            _loading = true;
            _name.Clear(); _father.Clear(); _phone.Clear(); _address.Clear(); _notes.Clear();
            _fee.Clear(); _discount.Clear(); _paid.Clear();
            _course.SelectedIndex = -1; _date.Value = DateTime.Today;
            _currency.SelectedIndex = AppConfig.DisplayCurrency == Cur.USD ? 1 : 0; _prevCur = CurrentCurrency;
            foreach (Control c in new Control[] { _name, _father, _phone, _course, _fee, _discount, _paid, _date }) _err.SetError(c, "");
            _loading = false;
            Recalc();
            _name.Focus();
        }
    }
}
