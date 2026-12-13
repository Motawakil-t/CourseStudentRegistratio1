using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Models;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    public class SettingsPage : Page
    {
        private readonly SelectBox _lang, _disp, _font;
        private readonly InputBox _rate;
        private readonly TextLabel _rateInfo;

        private static readonly string[] LangCodes = { "fa-AF", "ps-AF", "en" };

        public SettingsPage()
        {
            float sc = Math.Max(1f, FontManager.Scale);
            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80 * sc));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(UIX.Header(L.T("nav_settings"), L.T("sub_settings")), 0, 0);
            SmoothPanel scroll = new SmoothPanel { Dock = DockStyle.Fill };
            WrapGrid col = new WrapGrid { Gap = 16, FixedWidth = true };
            scroll.Controls.Add(col);
            const int CW = 470;

            _lang = UIX.Combo(CW - 50);
            _lang.Items.Add("دری (Dari)"); _lang.Items.Add("پښتو (Pashto)"); _lang.Items.Add("English");
            _lang.SelectedIndex = Math.Max(0, Array.IndexOf(LangCodes, L.Language));
            _lang.SelectionChangeCommitted += OnLanguage;
            col.AddItem(Card("set_language", CW, 150, UIX.Field(L.T("set_language_label"), _lang, CW - 50)));

            _disp = UIX.Combo(CW - 50); _disp.Items.Add(Money.Name(Cur.AFN)); _disp.Items.Add(Money.Name(Cur.USD));
            _disp.SelectedIndex = AppConfig.DisplayCurrency == Cur.USD ? 1 : 0;
            _disp.SelectionChangeCommitted += delegate { AppConfig.SetDisplayCurrency(_disp.SelectedIndex == 1 ? Cur.USD : Cur.AFN); Msg.Info(Owner, L.T("ok_saved")); };
            _rate = UIX.Text(250);
            _rateInfo = new TextLabel { AutoSize = false, Width = CW - 50, Height = (int)(48 * sc), ForeColor = Theme.Muted, BackColor = Color.Transparent, Font = FontManager.Regular(9.5f) };
            FlowLayoutPanel rateRow = UIX.Flow();
            rateRow.Controls.Add(UIX.Field(L.T("set_rate_label"), _rate, 250));
            FlowLayoutPanel rb = UIX.Flow(); rb.Margin = new Padding(0, (int)(26 * sc), 0, 0);
            rb.Controls.Add(UIX.Button(L.T("btn_save_rate"), BtnKind.Primary, OnSaveRate));
            rateRow.Controls.Add(rb);
            col.AddItem(Card("set_currency", CW, 330, UIX.Field(L.T("set_display_currency"), _disp, CW - 50), rateRow, _rateInfo));

            _font = UIX.Combo(CW - 50); _font.Items.Add(L.T("set_font_normal")); _font.Items.Add(L.T("set_font_large"));
            _font.SelectedIndex = AppConfig.FontScaleName == "large" ? 1 : 0;
            _font.SelectionChangeCommitted += delegate { AppConfig.SetFontScale(_font.SelectedIndex == 1 ? "large" : "normal"); RebuildAll(); };
            col.AddItem(Card("set_appearance", CW, 150, UIX.Field(L.T("set_font_size"), _font, CW - 50)));

            FlowLayoutPanel dataBtns = UIX.Flow();
            dataBtns.Controls.Add(UIX.Button(L.T("btn_backup"), BtnKind.Primary, OnBackup));
            dataBtns.Controls.Add(UIX.Button(L.T("btn_restore"), BtnKind.Secondary, OnRestore));
            dataBtns.Controls.Add(UIX.Button(L.T("btn_migrate"), BtnKind.Secondary, OnMigrate));
            TextLabel path = new TextLabel { AutoSize = false, Width = CW - 50, Height = (int)(64 * sc), ForeColor = Theme.Muted, BackColor = Color.Transparent, Font = FontManager.Regular(9f), Text = L.T("set_data_path") + ":\n" + Database.DataFile };
            col.AddItem(Card("set_data", CW, 250, dataBtns, path));

            LogoBox lb = new LogoBox { Size = new Size(72, 72) };
            TextLabel about = new TextLabel { AutoSize = false, Width = CW - 50, Height = (int)(110 * sc), ForeColor = Theme.Text, BackColor = Color.Transparent,
                Text = L.T("app_name") + "\n" + L.T("version") + ": " + AppConfig.Version + "\n" + L.Fmt("set_font_status", FontManager.Loaded ? "Vazirmatn" : FontManager.FamilyName) + "\n" + L.T("set_offline_note") };
            col.AddItem(Card("set_about", CW, 270, lb, about));
            scroll.SizeChanged += delegate { col.Relayout(scroll.ClientSize.Width - 26, 470); };
            scroll.HandleCreated += delegate { col.Relayout(scroll.ClientSize.Width - 26, 470); };
            root.Controls.Add(scroll, 0, 1);
            Controls.Add(root);
        }

        private class LogoBox : SeeThrough
        {
            protected override void OnPaint(PaintEventArgs e) { Logo.Draw(e.Graphics, new Rectangle(0, 0, Math.Min(Width, Height) - 2, Math.Min(Width, Height) - 2)); }
        }

        private static CardPanel Card(string titleKey, int width, int height, params Control[] content)
        {
            CardPanel c = new CardPanel { Width = width, Height = (int)(height * Math.Max(1f, FontManager.Scale)), Margin = new Padding(0, 0, 16, 8), Padding = new Padding(24, 18, 24, 26) };
            FlowLayoutPanel f = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent };
            foreach (Control x in content) { x.Margin = new Padding(0, 0, 0, 8); f.Controls.Add(x); }
            c.Controls.Add(f);
            c.Controls.Add(new TextLabel { Text = L.T(titleKey), Dock = DockStyle.Top, Height = (int)(36 * Math.Max(1f, FontManager.Scale)), Font = FontManager.Bold(12f), ForeColor = Theme.Dark, BackColor = Color.Transparent, TextAlign = L.IsRtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft });
            return c;
        }

        public override void Reload()
        {
            _rate.Text = Money.Format(Database.GetRate()).Replace(",", "");
            _rateInfo.Text = L.T("set_rate_note");
        }

        private void OnLanguage(object s, EventArgs e)
        {
            AppConfig.SetLanguage(LangCodes[Math.Max(0, _lang.SelectedIndex)]);
            RebuildAll();       // whole window is rebuilt in the new language and direction, no restart needed
        }

        private void OnSaveRate(object s, EventArgs e)
        {
            decimal r;
            if (!Money.TryParse(_rate.Text, out r) || r <= 0m || r > 100000m) { Msg.Error(Owner, L.T("v_rate")); return; }
            if (!Msg.Confirm(Owner, L.T("confirm_rate"))) return;
            try { Database.SetRate(Money.Round(r)); Msg.Info(Owner, L.T("ok_saved")); }
            catch (AppException ex) { Msg.Error(Owner, L.T(ex.Key)); }
        }

        private void OnBackup(object s, EventArgs e)
        {
            using (SaveFileDialog d = new SaveFileDialog { Filter = "Backup (*.db)|*.db", FileName = "course-manager-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".db", Title = L.T("btn_backup") })
                if (d.ShowDialog(Owner) == DialogResult.OK)
                {
                    try { BackupService.BackupTo(d.FileName); Msg.Info(Owner, L.T("ok_backup") + "\n" + d.FileName); }
                    catch (AppException ex) { Msg.Error(Owner, L.T(ex.Key)); }
                    catch (Exception ex) { Msg.Error(Owner, L.T("err_backup_failed") + "\n" + ex.Message); }
                }
        }

        private void OnRestore(object s, EventArgs e)
        {
            using (OpenFileDialog d = new OpenFileDialog { Filter = "Backup (*.db)|*.db", Title = L.T("btn_restore") })
            {
                if (d.ShowDialog(Owner) != DialogResult.OK) return;
                if (!Msg.ConfirmDanger(Owner, L.T("confirm_restore"))) return;
                try
                {
                    string safety = BackupService.Restore(d.FileName);
                    AppConfig.Load();
                    Msg.Info(Owner, L.T("ok_restore") + "\n" + safety);
                    RebuildAll();
                }
                catch (AppException ex) { Msg.Error(Owner, L.T(ex.Key)); }
                catch (Exception ex) { Msg.Error(Owner, L.T("err_unexpected") + "\n" + ex.Message); }
            }
        }

        private void OnMigrate(object s, EventArgs e)
        {
            string conn;
            using (BaseDialog d = new BaseDialog(L.T("btn_migrate")))
            {
                TextLabel help = new TextLabel { Text = L.T("migrate_help"), AutoSize = false, Location = new Point(20, 16), Size = new Size(500, 96), BackColor = Color.Transparent };
                InputBox tb = UIX.Text(500); tb.Location = new Point(20, 118); tb.Text = LegacyMigration.DefaultConnection; tb.RightToLeft = RightToLeft.No;
                d.Controls.Add(help); d.Controls.Add(tb);
                d.ClientSize = new Size(540, 170 + d.ButtonBar.Height);
                RoundButton go = UIX.Button(L.T("btn_migrate_start"), BtnKind.Primary, delegate { d.DialogResult = DialogResult.OK; });
                RoundButton no = UIX.Button(L.T("btn_cancel"), BtnKind.Secondary, delegate { d.DialogResult = DialogResult.Cancel; });
                d.ButtonBar.Controls.Add(go); d.ButtonBar.Controls.Add(no);
                if (d.ShowDialog(Owner) != DialogResult.OK) return;
                conn = tb.Text;
            }
            try
            {
                Cursor = Cursors.WaitCursor;
                MigrationResult r = LegacyMigration.Run(conn);
                Cursor = Cursors.Default;
                Msg.Info(Owner, L.Fmt("migrate_done", r.Found, r.Students, r.Courses, r.Enrollments, r.Payments, r.Skipped));
            }
            catch (AppException ex) { Cursor = Cursors.Default; Msg.Error(Owner, L.T(ex.Key) + (ex.Detail.Length > 0 ? "\n\n" + ex.Detail : "")); }
            catch (Exception ex) { Cursor = Cursors.Default; Msg.Error(Owner, L.T("err_unexpected") + "\n" + ex.Message); }
        }
    }
}
