using System;
using System.Drawing;
using System.Windows.Forms;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    /// <summary>Base for every pop-up window: same scene, font, direction and logo icon.</summary>
    public class BaseDialog : Form
    {
        public FlowLayoutPanel ButtonBar;

        public BaseDialog(string title)
        {
            Text = title;
            Font = FontManager.Regular(10.5f);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            RightToLeftLayout = false;
            DoubleBuffered = true;
            Icon ic = Logo.WindowIcon(); if (ic != null) Icon = ic;
            KeyPreview = true;
            ButtonBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 70, Padding = new Padding(22, 12, 22, 8),
                BackColor = Color.Transparent, FlowDirection = FlowDirection.LeftToRight, WrapContents = false
            };
            Controls.Add(ButtonBar);
            KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape && CancelButton != null) { DialogResult = DialogResult.Cancel; } };
        }

        protected override void OnPaintBackground(PaintEventArgs e) { Backdrop.Paint(e.Graphics, this); }

        protected override void OnLoad(EventArgs e)
        {
            Rtl.Apply(this);          // explicit right-to-left (or left-to-right) for everything inside
            base.OnLoad(e);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try
            {
                int y = Top;
                Opacity = 0; Top = y + 16;
                Tween t = new Tween(0);
                t.Changed = delegate { try { Opacity = Math.Min(1.0, t.Value); Top = y + (int)(16 * (1 - t.Value)); } catch { } };
                t.To(1f, 220);
            }
            catch { }
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(true); }
    }

    /// <summary>Message box with translated buttons (the system MessageBox would show the Windows language).</summary>
    public static class Msg
    {
        public static void Info(IWin32Window owner, string text) { Show(owner, text, L.T("app_name"), false, false, false); }
        public static void Error(IWin32Window owner, string text) { Show(owner, text, L.T("msg_error_title"), false, false, true); }
        public static bool Confirm(IWin32Window owner, string text) { return Show(owner, text, L.T("msg_confirm_title"), true, false, false); }
        public static bool ConfirmDanger(IWin32Window owner, string text) { return Show(owner, text, L.T("msg_confirm_title"), true, true, false); }

        private static bool Show(IWin32Window owner, string text, string title, bool question, bool danger, bool error)
        {
            using (BaseDialog d = new BaseDialog(title))
            {
                Font f = FontManager.Regular(10.5f);
                Size sz = TextRenderer.MeasureText(text, f, new Size(360, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                IconKind dummy = IconKind.Dashboard;
                Panel badge = new Panel { Size = new Size(44, 44), BackColor = Color.Transparent };
                badge.Paint += delegate (object s, PaintEventArgs e)
                {
                    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    Color c = (error || danger) ? Theme.Danger : Theme.Primary;
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(28, c))) e.Graphics.FillEllipse(b, 0, 0, 43, 43);
                    using (Pen p = new Pen(c, 2.6f) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
                    {
                        if (question || error || danger) { e.Graphics.DrawLine(p, 21.5f, 11, 21.5f, 24); e.Graphics.DrawLine(p, 21.5f, 31, 21.5f, 31.2f); }
                        else { e.Graphics.DrawLines(p, new[] { new PointF(12, 22), new PointF(19, 29), new PointF(32, 14) }); }
                    }
                };
                TextLabel l = new TextLabel { Text = text, Font = f, AutoSize = false, Size = new Size(380, Math.Max(44, sz.Height + 8)), BackColor = Color.Transparent };
                int h = Math.Max(badge.Height, l.Height);
                bool rtl = L.IsRtl;
                badge.Location = new Point(rtl ? 460 - 24 - badge.Width : 24, 24);
                l.Location = new Point(rtl ? 460 - 24 - badge.Width - 14 - l.Width : 24 + badge.Width + 14, 24 + (h - l.Height) / 2);
                d.Controls.Add(badge); d.Controls.Add(l);
                d.ClientSize = new Size(460, 24 + h + 24 + d.ButtonBar.Height);
                if (question)
                {
                    RoundButton yes = UIX.Button(L.T("btn_yes"), danger ? BtnKind.Danger : BtnKind.Primary, delegate { d.DialogResult = DialogResult.Yes; });
                    RoundButton no = UIX.Button(L.T("btn_no"), BtnKind.Secondary, delegate { d.DialogResult = DialogResult.No; });
                    d.ButtonBar.Controls.Add(no); d.ButtonBar.Controls.Add(yes);
                    d.AcceptButton = no; d.CancelButton = no;
                }
                else
                {
                    RoundButton ok = UIX.Button(L.T("btn_ok"), BtnKind.Primary, delegate { d.DialogResult = DialogResult.OK; });
                    d.ButtonBar.Controls.Add(ok);
                    d.AcceptButton = ok; d.CancelButton = ok;
                }
                return d.ShowDialog(owner) == DialogResult.Yes;
            }
        }
    }
}
