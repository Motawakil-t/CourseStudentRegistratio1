using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    public enum BtnKind { Primary, Secondary, Danger }

    /// <summary>Base of all custom-drawn controls. It paints what is behind it itself (see Behind), so no black box can ever show.</summary>
    public abstract class SeeThrough : Control
    {
        protected SeeThrough()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
            RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
        }
        protected bool Rtl { get { return RightToLeft == RightToLeft.Yes; } }
        protected override void OnPaintBackground(PaintEventArgs e) { Behind.Paint(e.Graphics, this); }
    }

    // ------------------------------------------------------------ buttons
    /// <summary>
    /// Button drawn completely by this program. It is a plain control (not the Windows button), has no shadow and no second shape
    /// behind it: the background is painted first, then one rounded face on top.
    /// </summary>
    public class RoundButton : Control, IButtonControl
    {
        public BtnKind Kind { get; set; }
        private bool _down, _default;
        private readonly Tween _hover = new Tween(0), _ripple = new Tween(1);
        private Point _rp;
        public DialogResult DialogResult { get; set; }

        public RoundButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.StandardClick, true);
            BackColor = Theme.Background;
            RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            Height = 42; MinimumSize = new Size(96, 42);
            Cursor = Cursors.Hand; TabStop = true;
            Margin = new Padding(0, 0, 10, 0);
            _hover.Changed = delegate { Invalidate(); };
            _ripple.Changed = delegate { Invalidate(); };
            _ripple.Ease = Anim.OutCubic;
        }

        public void NotifyDefault(bool value) { _default = value; Invalidate(); }
        public void PerformClick() { if (Enabled && Visible) OnClick(EventArgs.Empty); }

        protected override void OnPaintBackground(PaintEventArgs e) { Behind.Paint(e.Graphics, this); }
        protected override void OnMouseEnter(EventArgs e) { _hover.To(1f, 150); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _down = false; _hover.To(0f, 220); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _down = true; _rp = e.Location; _ripple.Jump(0); _ripple.To(1f, 520); Focus(); }
            Invalidate(); base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Enter && _default || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { _ripple.Jump(0); _rp = new Point(Width / 2, Height / 2); _ripple.To(1f, 520); PerformClick(); e.Handled = true; } base.OnKeyDown(e); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs pe)
        {
            Graphics g = pe.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float t = _hover.Value;
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);       // the face fills the control; nothing is drawn outside it
            if (_down) r.Inflate(-1, -1);
            Color text, rip;
            using (GraphicsPath path = GfxUtil.Round(r, Theme.InnerRadius))
            {
                if (!Enabled)
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(150, 226, 232, 240))) g.FillPath(b, path);
                    text = Color.FromArgb(120, 130, 146); rip = Color.Transparent;
                }
                else if (Kind == BtnKind.Primary)
                {
                    Color top = _down ? Theme.Primary : GfxUtil.Mix(Theme.Primary, Theme.Light, 0.30 + 0.28 * t);
                    Color bot = _down ? Theme.Dark : GfxUtil.Mix(GfxUtil.Mix(Theme.Primary, Theme.Dark, 0.20), Theme.Primary, t);
                    using (LinearGradientBrush b = new LinearGradientBrush(r, top, bot, 90f)) g.FillPath(b, path);
                    using (Pen hi = new Pen(Color.FromArgb(90, 255, 255, 255))) g.DrawLine(hi, r.X + Theme.InnerRadius, r.Y + 1, r.Right - Theme.InnerRadius, r.Y + 1);
                    text = Color.White; rip = Color.FromArgb(90, 255, 255, 255);
                }
                else if (Kind == BtnKind.Danger)
                {
                    // calm at rest, vivid red when the mouse is over it
                    Color fill = Anim.Lerp(Color.FromArgb(235, 255, 255, 255), _down ? GfxUtil.Mix(Theme.Red, Color.Black, 0.18) : Theme.Red, t);
                    using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                    using (Pen p = new Pen(Anim.Lerp(Color.FromArgb(200, Theme.Red), Theme.Red, t), 1.4f)) g.DrawPath(p, path);
                    text = Anim.Lerp(Theme.Red, Color.White, t); rip = Color.FromArgb(80, 255, 255, 255);
                }
                else
                {
                    Color fill = Anim.Lerp(Color.FromArgb(225, 255, 255, 255), _down ? Theme.Selection : Color.FromArgb(255, 241, 248, 255), t);
                    using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                    using (Pen p = new Pen(Anim.Lerp(Color.FromArgb(200, Theme.Border), Theme.Primary, t), 1.4f)) g.DrawPath(p, path);
                    text = Anim.Lerp(Theme.Dark, Theme.Primary, t); rip = Color.FromArgb(60, Theme.Primary);
                }
                // click ripple, clipped to the button face
                float rp = _ripple.Value;
                if (Enabled && rp < 0.999f && rip.A > 0)
                {
                    GraphicsState st = g.Save();
                    g.SetClip(path);
                    float rad = rp * Math.Max(Width, Height) * 1.1f;
                    using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(rip.A * (1 - rp)), rip.R, rip.G, rip.B))) g.FillEllipse(b, _rp.X - rad, _rp.Y - rad, rad * 2, rad * 2);
                    g.Restore(st);
                }
                if ((Focused && ShowFocusCues || _default) && Enabled)
                    using (Pen fp = new Pen(Color.FromArgb(Focused ? 255 : 150, Theme.Light), 2f)) g.DrawPath(fp, path);
            }
            TextFormatFlags f = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (RightToLeft == RightToLeft.Yes) f |= TextFormatFlags.RightToLeft;
            TextRenderer.DrawText(g, Text, Font, new Rectangle(r.X + 6, r.Y, r.Width - 12, r.Height), text, f);
        }
    }

    /// <summary>Frosted glass panel.</summary>
    public class CardPanel : Panel
    {
        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
            Padding = new Padding(18, 16, 18, 22);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { Backdrop.Paint(e.Graphics, this); }
        protected override void OnPaint(PaintEventArgs e) { Glass.DrawCard(e.Graphics, ClientRectangle, Theme.Radius); }
    }

    /// <summary>The window scene behind everything: used by pages.</summary>
    public class BackdropPanel : Panel
    {
        public BackdropPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnPaintBackground(PaintEventArgs e) { Backdrop.Paint(e.Graphics, this); }
    }

    // ------------------------------------------------------------ side bar
    public class SidebarPanel : Panel
    {
        public SidebarPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void DrawBackground(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush b = new LinearGradientBrush(ClientRectangle, Theme.Dark, GfxUtil.Mix(Theme.Dark, Theme.Primary, 0.62), 70f)) g.FillRectangle(b, ClientRectangle);
            GfxUtil.Blob(g, Width * 0.9f, Height * 0.08f, Width * 0.9f, Theme.Light, 55);
            GfxUtil.Blob(g, Width * 0.05f, Height * 0.98f, Width * 1.1f, Theme.Light, 70);
            bool rtl = RightToLeft == RightToLeft.Yes;
            using (Pen p = new Pen(Color.FromArgb(40, 255, 255, 255))) g.DrawLine(p, rtl ? 0 : Width - 1, 0, rtl ? 0 : Width - 1, Height);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { DrawBackground(e.Graphics); }
    }

    public class BrandHeader : SeeThrough
    {
        public string Title = "", Tagline = "";
        public BrandHeader() { Height = 112; }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int logo = 58;
            int y = (Height - logo) / 2 + 2;
            int x = Rtl ? Width - 20 - logo : 20;
            Logo.Draw(g, new Rectangle(x, y, logo, logo));
            Rectangle tr = Rtl ? new Rectangle(10, y - 2, Width - 20 - logo - 10 - 12, 30) : new Rectangle(x + logo + 12, y - 2, Width - x - logo - 12 - 10, 30);
            TextFormatFlags f = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | (Rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : 0);
            using (Font b = FontManager.Bold(12.5f)) TextRenderer.DrawText(g, Title, b, tr, Color.White, f | TextFormatFlags.VerticalCenter);
            tr.Y += 30; tr.Height = 24;
            using (Font s = FontManager.Regular(8.5f)) TextRenderer.DrawText(g, Tagline, s, tr, Color.FromArgb(215, 230, 246, 255), f | TextFormatFlags.Top);
        }
    }

    public class SideFooter : SeeThrough
    {
        public string Caption = "", Value = "", Version = "";
        public SideFooter() { Height = 118; }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(14, 10, Width - 28, 74);
            using (GraphicsPath p = GfxUtil.Round(r, 12))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(34, 255, 255, 255))) g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(70, 255, 255, 255))) g.DrawPath(pen, p);
            }
            TextFormatFlags f = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | (Rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : 0);
            using (Font s = FontManager.Regular(8.5f)) TextRenderer.DrawText(g, Caption, s, new Rectangle(r.X + 12, r.Y + 8, r.Width - 24, 20), Color.FromArgb(215, 232, 246, 255), f);
            using (Font b = FontManager.Bold(10.5f)) TextRenderer.DrawText(g, Value, b, new Rectangle(r.X + 12, r.Y + 32, r.Width - 24, 30), Color.White, f);
            using (Font s = FontManager.Regular(8.5f)) TextRenderer.DrawText(g, Version, s, new Rectangle(14, 92, Width - 28, 20), Color.FromArgb(200, 215, 236, 255), TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
        }
    }

    public class NavItem : SeeThrough
    {
        public IconKind Icon { get; set; }
        private bool _active;
        private readonly Tween _hov = new Tween(0), _act = new Tween(0), _pulse = new Tween(1);

        public bool Active { get { return _active; } set { if (_active == value) return; _active = value; _act.To(value ? 1f : 0f, 260); if (value) { _pulse.Jump(0); _pulse.To(1f, 420); } } }

        public NavItem()
        {
            SetStyle(ControlStyles.Selectable, true);
            Height = 56; Cursor = Cursors.Hand; TabStop = true;
            _hov.Changed = delegate { Invalidate(); };
            _act.Changed = delegate { Invalidate(); };
            _pulse.Changed = delegate { Invalidate(); };
        }

        protected override void OnMouseEnter(EventArgs e) { _hov.To(1f, 140); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hov.To(0f, 220); base.OnMouseLeave(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty); base.OnKeyDown(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float a = _act.Value, h = _hov.Value;
            float strength = Math.Max(a, h * 0.45f);
            Rectangle r = new Rectangle(12, 4, Width - 24, Height - 8);
            if (strength > 0.01f)
                using (GraphicsPath p = GfxUtil.Round(r, 13))
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb((int)(78 * strength), 255, 255, 255), Color.FromArgb((int)(34 * strength), 255, 255, 255), 90f)) g.FillPath(b, p);
                    using (Pen pen = new Pen(Color.FromArgb((int)(125 * strength), 255, 255, 255))) g.DrawPath(pen, p);
                }
            if (a > 0.01f)
            {
                int bh = (int)(26 * a);
                int bx = Rtl ? Width - 7 : 3;
                using (SolidBrush b = new SolidBrush(Theme.Light))
                using (GraphicsPath p = GfxUtil.Round(new Rectangle(bx, Height / 2 - bh / 2, 4, Math.Max(2, bh)), 2)) g.FillPath(b, p);
            }
            int tile = 36;
            Rectangle tr = new Rectangle(Rtl ? r.Right - 10 - tile : r.X + 10, (Height - tile) / 2, tile, tile);
            int grow = (int)Math.Round(4 * Math.Sin(Math.PI * _pulse.Value));          // small "pop" of the icon tile when the page opens
            tr.Inflate(grow, grow);
            using (GraphicsPath tp = GfxUtil.Round(tr, 11))
            using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(26 + 44 * a + 14 * h), 255, 255, 255))) g.FillPath(b, tp);
            Icons.Draw(g, Icon, new Rectangle(tr.X + 7 + grow / 2, tr.Y + 7 + grow / 2, 22, 22), Color.White);
            Rectangle txt = Rtl ? new Rectangle(r.X + 8, 0, r.Width - tile - 30, Height) : new Rectangle(r.X + tile + 22, 0, r.Width - tile - 30, Height);
            TextFormatFlags f = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (Rtl) f |= TextFormatFlags.RightToLeft | TextFormatFlags.Right;
            using (Font font = FontManager.Bold(11f)) TextRenderer.DrawText(g, Text, font, txt, Color.White, f);
            if (Focused) using (Pen fp = new Pen(Theme.Light, 1.5f) { DashStyle = DashStyle.Dot }) g.DrawRectangle(fp, r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3);
        }
    }

    // ------------------------------------------------------------ dashboard parts
    public class StatTile : SeeThrough
    {
        public string Caption = "";
        public IconKind Icon;
        private readonly Tween _n = new Tween(0), _lift = new Tween(0);
        public StatTile() { _n.Changed = delegate { Invalidate(); }; _lift.Changed = delegate { Invalidate(); }; }
        protected override void OnMouseEnter(EventArgs e) { _lift.To(1f, 180); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _lift.To(0f, 240); base.OnMouseLeave(e); }
        /// <summary>Counts up to the number (animated).</summary>
        public void SetCount(int n) { _n.Jump(0); _n.To(n, 800); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.TranslateTransform(0, -3 * _lift.Value);                 // gentle lift while the mouse is over the card
            Glass.DrawCard(g, ClientRectangle, Theme.Radius);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int tile = 46;
            Rectangle br = new Rectangle(Rtl ? Width - 20 - tile : 20, 18, tile, tile);
            using (GraphicsPath p = GfxUtil.Round(br, 14))
            using (LinearGradientBrush b = new LinearGradientBrush(br, Theme.Light, Theme.Primary, 55f)) g.FillPath(b, p);
            Icons.Draw(g, Icon, new Rectangle(br.X + 12, br.Y + 12, 22, 22), Color.White);
            TextFormatFlags f = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | (Rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : 0);
            // number and caption sit at the bottom of the tile, under the icon
            Rectangle cap = new Rectangle(20, Height - 6 - 12 - 40, Width - 40, 40);
            Rectangle num = new Rectangle(20, cap.Y - 38, Width - 40, 38);
            using (Font b2 = FontManager.Bold(22f)) TextRenderer.DrawText(g, ((int)Math.Round(_n.Value)).ToString(), b2, num, Theme.Dark, f | TextFormatFlags.VerticalCenter);
            using (Font s2 = FontManager.Regular(9.5f)) TextRenderer.DrawText(g, Caption, s2, cap, Theme.Muted, (f & ~TextFormatFlags.EndEllipsis) | TextFormatFlags.WordBreak | TextFormatFlags.Top);
        }
    }

    public class HeroCard : SeeThrough
    {
        public string Title = "", BigCaption = "", BigSuffix = "", PctText = "";
        public List<KeyValuePair<string, string>> Rows = new List<KeyValuePair<string, string>>();
        private readonly Tween _amount = new Tween(0), _pct = new Tween(0);
        public HeroCard() { _amount.Changed = delegate { Invalidate(); }; _pct.Changed = delegate { Invalidate(); }; _amount.Ease = Anim.OutCubic; }

        public void SetBig(decimal amount, string suffix, bool fromZero)
        {
            BigSuffix = suffix;
            if (fromZero) _amount.Jump(0);
            if ((decimal)_amount.Target != amount || fromZero) _amount.To((float)amount, 800);
        }
        public void SetPct(double pct, bool fromZero)
        {
            if (fromZero) _pct.Jump(0);
            if (Math.Abs(_pct.Target - (float)pct) > 0.0001f || fromZero) _pct.To((float)pct, 900);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(2, 1, Width - 5, Height - 6);
            for (int i = 4; i >= 1; i--)
                using (GraphicsPath sp = GfxUtil.Round(new Rectangle(r.X - i + 1, r.Y + 3 + i, r.Width + i * 2 - 2, r.Height), Theme.Radius + i))
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(14, Theme.Dark))) g.FillPath(sb, sp);
            using (GraphicsPath p = GfxUtil.Round(r, Theme.Radius))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(r, Theme.Dark, Theme.Primary, 20f)) g.FillPath(b, p);
                g.SetClip(p);
                GfxUtil.Blob(g, r.Right - 40, r.Y + 10, r.Height * 1.1f, Theme.Light, 110);
                GfxUtil.Blob(g, r.X + 30, r.Bottom, r.Height * 0.9f, Theme.Light, 60);
                g.ResetClip();
                using (Pen pen = new Pen(Color.FromArgb(90, 255, 255, 255))) g.DrawPath(pen, p);
            }
            TextFormatFlags f = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | (Rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : 0);
            int x = r.X + 22, w = r.Width - 44;
            using (Font t = FontManager.Bold(10.5f)) TextRenderer.DrawText(g, Title, t, new Rectangle(x, r.Y + 14, w, 24), Color.FromArgb(235, 245, 255), f);
            string big = Money.Format((decimal)_amount.Value) + " " + BigSuffix;
            using (Font bigF = FontManager.Bold(23f)) TextRenderer.DrawText(g, big, bigF, new Rectangle(x, r.Y + 40, w, 44), Color.White, f | TextFormatFlags.VerticalCenter);
            using (Font s = FontManager.Regular(9f)) TextRenderer.DrawText(g, BigCaption, s, new Rectangle(x, r.Y + 84, w, 20), Color.FromArgb(225, 238, 252), f);
            Rectangle track = new Rectangle(x, r.Y + 112, w, 10);
            using (GraphicsPath tp = GfxUtil.Round(track, 5)) using (SolidBrush tb = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) g.FillPath(tb, tp);
            int fw = (int)(track.Width * Math.Max(0, Math.Min(1, _pct.Value)));
            if (fw >= 6)
            {
                Rectangle fr = new Rectangle(Rtl ? track.Right - fw : track.X, track.Y, fw, track.Height);
                using (GraphicsPath fp = GfxUtil.Round(fr, 5)) using (LinearGradientBrush fb = new LinearGradientBrush(fr, Color.White, Theme.Light, 0f)) g.FillPath(fb, fp);
            }
            using (Font s = FontManager.Regular(9f)) TextRenderer.DrawText(g, PctText, s, new Rectangle(x, r.Y + 126, w, 20), Color.FromArgb(235, 245, 255), f);
            int rowW = Rows.Count > 0 ? w / Rows.Count : w;
            for (int i = 0; i < Rows.Count; i++)
            {
                int rx = Rtl ? x + w - (i + 1) * rowW : x + i * rowW;
                Rectangle rr = new Rectangle(rx, r.Y + 152, rowW - 8, 20);
                using (Font s = FontManager.Regular(8.5f)) TextRenderer.DrawText(g, Rows[i].Key, s, rr, Color.FromArgb(215, 232, 250), f);
                rr.Y += 18;
                using (Font b = FontManager.Bold(9.5f)) TextRenderer.DrawText(g, Rows[i].Value, b, rr, Color.White, f);
            }
        }
    }

    public class ActivityItem
    {
        public string Title, Subtitle, Amount, Date;
    }

    public class ActivityList : SeeThrough
    {
        public List<ActivityItem> Items = new List<ActivityItem>();
        public string EmptyText = "";
        private readonly Tween _reveal = new Tween(1);
        public ActivityList() { _reveal.Changed = delegate { Invalidate(); }; _reveal.Ease = Anim.Linear; }
        /// <summary>Rows slide in one after the other.</summary>
        public void Replay() { _reveal.Jump(0); _reveal.To(1, 380 + Items.Count * 90); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            TextFormatFlags f = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | (Rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : 0);
            if (Items.Count == 0)
            {
                using (Font s = FontManager.Regular(10f)) TextRenderer.DrawText(g, EmptyText, s, new Rectangle(0, 0, Width, Math.Min(Height, 80)), Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            Color bg = Color.FromArgb(247, 250, 255);
            int rowH = (int)(56 * Math.Max(1f, FontManager.Scale));
            int av = 38, n = Items.Count;
            for (int i = 0; i < n && (i + 1) * rowH <= Height + 4; i++)
            {
                float p = Math.Max(0f, Math.Min(1f, _reveal.Value * (n + 1.5f) - i * 0.9f));
                p = Anim.OutCubic(p);
                if (p <= 0.01f) continue;
                int slide = (int)((1 - p) * 22) * (Rtl ? -1 : 1);
                ActivityItem it = Items[i];
                int y = i * rowH;
                Rectangle a = new Rectangle((Rtl ? Width - av : 0) + slide, y + (rowH - av) / 2, av, av);
                using (LinearGradientBrush b = new LinearGradientBrush(a, Color.FromArgb((int)(255 * p), GfxUtil.Mix(Theme.Light, Color.White, 0.55)), Color.FromArgb((int)(255 * p), GfxUtil.Mix(Theme.Primary, Color.White, 0.25)), 60f)) g.FillEllipse(b, a);
                string initial = string.IsNullOrEmpty(it.Title) ? "?" : it.Title.Substring(0, 1).ToUpperInvariant();
                using (Font bf = FontManager.Bold(11f)) TextRenderer.DrawText(g, initial, bf, a, Anim.Lerp(bg, Theme.Dark, p), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                bool narrow = Width < 300;           // small card: name on top, amount below, nothing is squeezed
                int amountW = 90;
                foreach (ActivityItem x in Items) using (Font mf = FontManager.Bold(10f)) amountW = Math.Max(amountW, TextRenderer.MeasureText(x.Amount ?? "", mf).Width + 12);
                amountW = Math.Min(amountW, Width * 56 / 100);
                int textX = (Rtl ? (narrow ? 0 : amountW + 6) : av + 12) + slide;
                int textW = narrow ? Width - av - 12 : Width - av - 12 - amountW - 6;
                using (Font bf = FontManager.Bold(10f)) TextRenderer.DrawText(g, it.Title, bf, new Rectangle(textX, y + 6, textW, 24), Anim.Lerp(bg, Theme.Text, p), f);
                if (narrow)
                {
                    using (Font bf = FontManager.Bold(9.5f)) TextRenderer.DrawText(g, it.Amount, bf, new Rectangle(textX, y + 28, textW, 22), Anim.Lerp(bg, Theme.Primary, p), f);
                }
                else
                {
                    using (Font sf = FontManager.Regular(8.5f)) TextRenderer.DrawText(g, it.Subtitle, sf, new Rectangle(textX, y + 28, textW, 20), Anim.Lerp(bg, Theme.Muted, p), f);
                    TextFormatFlags rf = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | (Rtl ? TextFormatFlags.Left : TextFormatFlags.Right);
                    Rectangle ar = Rtl ? new Rectangle(0 + slide, y + 6, amountW, 24) : new Rectangle(Width - amountW + slide, y + 6, amountW, 24);
                    using (Font bf = FontManager.Bold(10f)) TextRenderer.DrawText(g, it.Amount, bf, ar, Anim.Lerp(bg, Theme.Primary, p), rf);
                    ar.Y += 22;
                    using (Font sf = FontManager.Regular(8.5f)) TextRenderer.DrawText(g, "\u200E" + it.Date + "\u200E", sf, ar, Anim.Lerp(bg, Theme.Muted, p), rf);
                }
                if (i < n - 1 && (i + 2) * rowH <= Height + 4)
                    using (Pen pn = new Pen(Color.FromArgb((int)(70 * p), Theme.Border))) g.DrawLine(pn, 0, y + rowH - 1, Width, y + rowH - 1);
            }
        }
    }

    public class BarChart : SeeThrough
    {
        public List<KeyValuePair<string, decimal>> Points = new List<KeyValuePair<string, decimal>>();
        private readonly Tween _grow = new Tween(1);
        public BarChart() { _grow.Changed = delegate { Invalidate(); }; }
        /// <summary>Bars grow from the bottom, one after the other.</summary>
        public void Replay() { _grow.Jump(0); _grow.Ease = Anim.Linear; _grow.To(1, 900); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Points.Count == 0) return;
            Rectangle area = new Rectangle(4, 22, Width - 8, Height - 22 - 28);
            decimal max = 0m;
            foreach (KeyValuePair<string, decimal> p in Points) if (p.Value > max) max = p.Value;
            using (Pen grid = new Pen(Color.FromArgb(110, Theme.Border)) { DashStyle = DashStyle.Dash })
                for (int i = 0; i <= 3; i++) g.DrawLine(grid, area.X, area.Bottom - i * area.Height / 3, area.Right, area.Bottom - i * area.Height / 3);
            int n = Points.Count;
            int slot = area.Width / n;
            int barW = Math.Max(16, Math.Min(46, slot * 5 / 9));
            for (int i = 0; i < n; i++)
            {
                int idx = Rtl ? n - 1 - i : i;
                KeyValuePair<string, decimal> p = Points[idx];
                float local = Anim.OutCubic(Math.Max(0f, Math.Min(1f, _grow.Value * (n + 1.2f) - i * 0.8f)));
                int h = max > 0m ? (int)((double)(p.Value / max) * (area.Height - 10) * local) : 0;
                int x = area.X + i * slot + (slot - barW) / 2;
                bool last = idx == n - 1;
                if (h > 1)
                {
                    Rectangle bar = new Rectangle(x, area.Bottom - h, barW, h);
                    using (GraphicsPath bp = GfxUtil.Round(bar, Math.Min(8, Math.Max(1, Math.Min(barW, h) / 2))))
                    using (LinearGradientBrush b = new LinearGradientBrush(bar, last ? Theme.Light : GfxUtil.Mix(Theme.Light, Color.White, 0.35), last ? Theme.Primary : Theme.Light, 90f)) g.FillPath(b, bp);
                }
                else
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(120, Theme.Border))) g.FillRectangle(b, x, area.Bottom - 3, barW, 3);
                Rectangle lab = new Rectangle(area.X + i * slot, area.Bottom + 6, slot, 22);
                using (Font s = FontManager.Regular(8.5f)) TextRenderer.DrawText(g, p.Key.Substring(Math.Max(0, p.Key.Length - 2)), s, lab, last ? Theme.Dark : Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
                if (p.Value > 0m && local > 0.85f)
                    using (Font s = FontManager.Bold(8.5f)) TextRenderer.DrawText(g, Compact(p.Value), s, new Rectangle(area.X + i * slot - 6, area.Bottom - h - 20, slot + 12, 18), Theme.Dark, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private static string Compact(decimal v)
        {
            if (v >= 1000000m) return (v / 1000000m).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "M";
            if (v >= 1000m) return (v / 1000m).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "K";
            return v.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Small summary pills above a table: "Total payments: 4,672 AFN".</summary>
    public class ChipBar : FlowLayoutPanel
    {
        public ChipBar()
        {
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; WrapContents = true; BackColor = Color.Transparent; Margin = new Padding(0);
            Dock = DockStyle.Fill;          // fills the row, so in right-to-left the pills start at the right edge
        }

        public void Set(string summary)
        {
            SuspendLayout();
            foreach (Control c in new List<Control>(Controls.OfType<Control>())) { Controls.Remove(c); c.Dispose(); }
            int k = 0;
            if (!string.IsNullOrEmpty(summary))
                foreach (string part in summary.Split('|'))
                {
                    string t = part.Trim();
                    if (t.Length == 0) continue;
                    int i = t.IndexOf(':');
                    Chip c = new Chip { Caption = i > 0 ? t.Substring(0, i).Trim() : "", Value = i > 0 ? t.Substring(i + 1).Trim() : t, Margin = new Padding(0, 0, 10, 8), RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No };
                    Controls.Add(c);
                    c.Appear(k++ * 70);
                }
            ResumeLayout();
        }
    }

    public class Chip : SeeThrough
    {
        private string _cap = "", _val = "";
        private readonly Tween _in = new Tween(1);
        public string Caption { get { return _cap; } set { _cap = value; Fit(); } }
        public string Value { get { return _val; } set { _val = value; Fit(); } }
        public Chip() { _in.Changed = delegate { Invalidate(); }; }
        public void Appear(int delay) { _in.Jump(0); _in.To(1, 320, delay); }

        private void Fit()
        {
            using (Font a = FontManager.Regular(9f)) using (Font b = FontManager.Bold(10.5f))
            {
                int w = TextRenderer.MeasureText(_cap, a).Width + TextRenderer.MeasureText(_val, b).Width + 44;
                Size = new Size(Math.Max(90, w), (int)(40 * Math.Max(1f, FontManager.Scale)));
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float p = _in.Value;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 3);
            using (GraphicsPath path = GfxUtil.Round(r, r.Height / 2))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(185 * p), 255, 255, 255))) g.FillPath(b, path);
                using (Pen pen = new Pen(Color.FromArgb((int)(150 * p), Theme.Border))) g.DrawPath(pen, path);
            }
            if (p < 0.3f) return;
            TextFormatFlags f = TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | (Rtl ? TextFormatFlags.RightToLeft : 0);
            using (Font a = FontManager.Regular(9f)) using (Font b = FontManager.Bold(10.5f))
            {
                int wc = TextRenderer.MeasureText(_cap, a).Width;
                int wv = TextRenderer.MeasureText(_val, b).Width;
                if (Rtl)
                {
                    TextRenderer.DrawText(g, _cap, a, new Rectangle(Width - 18 - wc - 4, 0, wc + 8, r.Height), Theme.Muted, f | TextFormatFlags.Right);
                    TextRenderer.DrawText(g, _val, b, new Rectangle(14, 0, Width - 18 - wc - 24, r.Height), Theme.Dark, f);
                }
                else
                {
                    TextRenderer.DrawText(g, _cap, a, new Rectangle(18, 0, wc + 8, r.Height), Theme.Muted, f);
                    TextRenderer.DrawText(g, _val, b, new Rectangle(18 + wc + 8, 0, wv + 12, r.Height), Theme.Dark, f);
                }
            }
        }
    }

    // ------------------------------------------------------------ inputs
    public static class DropHelper
    {
        /// <summary>Opens a drop-down exactly under the owner (works in both directions and keeps it on screen) with a quick fade.</summary>
        public static void Show(ToolStripDropDown dd, Control owner, Size size, bool alignRight)
        {
            Point tl = owner.PointToScreen(Point.Empty);
            Rectangle wa = Screen.FromControl(owner).WorkingArea;
            int x = alignRight ? tl.X + owner.Width - size.Width : tl.X;
            int y = tl.Y + owner.Height - 2;
            if (y + size.Height > wa.Bottom) y = tl.Y - size.Height + 2;
            if (x + size.Width > wa.Right) x = wa.Right - size.Width;
            if (x < wa.Left) x = wa.Left;
            dd.RightToLeft = RightToLeft.No;
            dd.Opacity = 0;
            dd.Show(new Point(x, y));
            Tween t = new Tween(0);
            t.Changed = delegate { try { if (dd.Visible) dd.Opacity = Math.Min(1.0, t.Value); } catch { } };
            t.To(1f, 160);
        }
    }

    public class InputBox : Control
    {
        private readonly TextBox _tb = new TextBox();
        private bool _readOnly;
        private readonly Tween _focus = new Tween(0);

        public InputBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Background;
            RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            _tb.BorderStyle = BorderStyle.None;
            _tb.BackColor = Theme.InputFill;
            _tb.ForeColor = Theme.Text;
            _tb.Font = FontManager.Regular(10.5f);
            _tb.TextChanged += delegate { OnTextChanged(EventArgs.Empty); };
            _tb.Enter += delegate { _focus.To(1f, 160); };
            _tb.Leave += delegate { _focus.To(0f, 220); };
            _focus.Changed = delegate { Invalidate(); };
            Controls.Add(_tb);
            Height = (int)(44 * Math.Max(1f, FontManager.Scale));
            DoLayout();
        }

        protected override void OnPaintBackground(PaintEventArgs e) { Behind.Paint(e.Graphics, this); }
        public override string Text { get { return _tb.Text; } set { _tb.Text = value; } }
        public void Clear() { _tb.Clear(); }
        public bool ReadOnly { get { return _readOnly; } set { _readOnly = value; _tb.ReadOnly = value; _tb.BackColor = value ? Color.FromArgb(238, 244, 252) : Theme.InputFill; Invalidate(); } }
        public bool Multiline { get { return _tb.Multiline; } set { _tb.Multiline = value; DoLayout(); } }
        public int MaxLength { get { return _tb.MaxLength; } set { _tb.MaxLength = value; } }
        public new bool Focus() { return _tb.Focus(); }
        protected override void OnGotFocus(EventArgs e) { _tb.Focus(); base.OnGotFocus(e); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); DoLayout(); }
        protected override void OnRightToLeftChanged(EventArgs e) { base.OnRightToLeftChanged(e); _tb.RightToLeft = RightToLeft; DoLayout(); }

        private void DoLayout()
        {
            int pad = 14;
            if (_tb.Multiline) _tb.SetBounds(pad, 10, Math.Max(10, Width - pad * 2), Math.Max(10, Height - 24));
            else
            {
                int h = _tb.PreferredHeight;
                _tb.SetBounds(pad, Math.Max(2, (Height - 4 - h) / 2), Math.Max(10, Width - pad * 2), h);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float t = _focus.Value;
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 5);
            using (GraphicsPath p = GfxUtil.Round(r, Theme.InnerRadius))
            {
                if (t > 0.01f) using (GraphicsPath gp = GfxUtil.Round(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Theme.InnerRadius + 1)) using (Pen glow = new Pen(Color.FromArgb((int)(95 * t), Theme.Light), 3f)) g.DrawPath(glow, gp);
                using (SolidBrush b = new SolidBrush(_tb.BackColor)) g.FillPath(b, p);
                using (Pen pen = new Pen(Anim.Lerp(Theme.Border, Theme.Primary, t), 1f + 0.7f * t)) g.DrawPath(pen, p);
            }
        }
    }

    public class SelectItems : List<object>
    {
        public new bool Contains(object o)
        {
            foreach (object x in this) if (string.Equals(Convert.ToString(x), Convert.ToString(o), StringComparison.Ordinal)) return true;
            return false;
        }
    }

    /// <summary>Drop-down list in the same glass style as the other inputs.</summary>
    public class SelectBox : Control
    {
        public readonly SelectItemsHost Items;
        private int _index = -1;
        private bool _open;
        private readonly Tween _hover = new Tween(0), _focus = new Tween(0);
        private ToolStripDropDown _drop;
        public event EventHandler SelectedIndexChanged;
        public event EventHandler SelectionChangeCommitted;

        public class SelectItemsHost
        {
            private readonly SelectBox _o; internal readonly SelectItems List = new SelectItems();
            internal SelectItemsHost(SelectBox o) { _o = o; }
            public void Add(object item) { List.Add(item); }
            public void Clear() { List.Clear(); _o.SetIndex(-1, false); _o.Invalidate(); }
            public bool Contains(object item) { return List.Contains(item); }
            public int Count { get { return List.Count; } }
            public object this[int i] { get { return List[i]; } }
        }

        public SelectBox()
        {
            Items = new SelectItemsHost(this);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Background; Cursor = Cursors.Hand; TabStop = true;
            RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            Height = (int)(44 * Math.Max(1f, FontManager.Scale));
            _hover.Changed = delegate { Invalidate(); }; _focus.Changed = delegate { Invalidate(); };
        }

        protected override void OnPaintBackground(PaintEventArgs e) { Behind.Paint(e.Graphics, this); }
        public int SelectedIndex { get { return _index; } set { SetIndex(value, false); } }
        public object SelectedItem
        {
            get { return _index >= 0 && _index < Items.Count ? Items[_index] : null; }
            set { for (int i = 0; i < Items.Count; i++) if (string.Equals(Convert.ToString(Items[i]), Convert.ToString(value), StringComparison.Ordinal)) { SetIndex(i, false); return; } SetIndex(-1, false); }
        }

        internal void SetIndex(int i, bool user)
        {
            if (i < -1 || i >= Items.Count) i = -1;
            bool changed = i != _index;
            _index = i;
            Invalidate();
            if (changed && SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            if (user && SelectionChangeCommitted != null) SelectionChangeCommitted(this, EventArgs.Empty);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover.To(1f, 140); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover.To(0f, 200); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { _focus.To(1f, 160); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { if (!_open) _focus.To(0f, 200); base.OnLostFocus(e); }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); Toggle(); base.OnMouseDown(e); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down && _index < Items.Count - 1) SetIndex(_index + 1, true);
            else if (e.KeyCode == Keys.Up && _index > 0) SetIndex(_index - 1, true);
            else if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) Toggle();
            base.OnKeyDown(e);
        }

        private void Toggle()
        {
            if (_open && _drop != null) { _drop.Close(); return; }
            if (Items.Count == 0) return;
            ListBox lb = new ListBox
            {
                BorderStyle = BorderStyle.None, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = (int)(40 * Math.Max(1f, FontManager.Scale)),
                BackColor = Color.White, Font = FontManager.Regular(10.5f), IntegralHeight = false, RightToLeft = RightToLeft.No
            };
            foreach (object o in Items.List) lb.Items.Add(Convert.ToString(o));
            Native.ModernScrollbars(lb);
            int hover = _index;
            bool rtl = Rtl;
            lb.DrawItem += delegate (object s, DrawItemEventArgs ev)
            {
                if (ev.Index < 0) return;
                Graphics g = ev.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rr = new Rectangle(ev.Bounds.X + 5, ev.Bounds.Y + 2, ev.Bounds.Width - 10, ev.Bounds.Height - 4);
                g.FillRectangle(Brushes.White, ev.Bounds);
                bool sel = ev.Index == hover;
                if (sel) using (GraphicsPath p = GfxUtil.Round(rr, 9)) using (SolidBrush b = new SolidBrush(ev.Index == _index ? Theme.Selection : Theme.RowHover)) g.FillPath(b, p);
                TextFormatFlags f = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | (rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : 0);
                TextRenderer.DrawText(g, lb.Items[ev.Index].ToString(), lb.Font, new Rectangle(rr.X + 10, rr.Y, rr.Width - 20, rr.Height), ev.Index == _index ? Theme.Dark : Theme.Text, f);
            };
            lb.MouseMove += delegate (object s, MouseEventArgs ev) { int i = lb.IndexFromPoint(ev.Location); if (i != hover && i >= 0) { hover = i; lb.Invalidate(); } };
            lb.MouseUp += delegate (object s, MouseEventArgs ev)
            {
                int i = lb.IndexFromPoint(ev.Location);
                if (i >= 0) { if (_drop != null) _drop.Close(); SetIndex(i, true); }
            };
            int rows = Math.Min(Items.Count, 8);
            Size size = new Size(Math.Max(Width, 160), rows * lb.ItemHeight + 8);
            lb.Size = size;
            ToolStripControlHost host = new ToolStripControlHost(lb) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = size };
            _drop = new ToolStripDropDown { Padding = Padding.Empty, DropShadowEnabled = true, BackColor = Color.White };
            _drop.Items.Add(host);
            _drop.Closed += delegate { _open = false; if (!Focused) _focus.To(0f, 200); Invalidate(); };
            _open = true; Invalidate();
            DropHelper.Show(_drop, this, new Size(size.Width + 2, size.Height + 2), Rtl);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float h = _hover.Value, fo = Math.Max(_focus.Value, _open ? 1f : 0f);
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 5);
            using (GraphicsPath p = GfxUtil.Round(r, Theme.InnerRadius))
            {
                if (fo > 0.01f) using (GraphicsPath gp = GfxUtil.Round(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Theme.InnerRadius + 1)) using (Pen glow = new Pen(Color.FromArgb((int)(95 * fo), Theme.Light), 3f)) g.DrawPath(glow, gp);
                using (SolidBrush b = new SolidBrush(Anim.Lerp(Theme.InputFill, Color.White, h))) g.FillPath(b, p);
                using (Pen pen = new Pen(Anim.Lerp(Anim.Lerp(Theme.Border, Theme.Light, h), Theme.Primary, fo), 1f + 0.7f * fo)) g.DrawPath(pen, p);
            }
            int cx = Rtl ? r.X + 18 : r.Right - 18, cy = r.Y + r.Height / 2;
            using (Pen ch = new Pen(Theme.Primary, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(ch, _open ? new[] { new Point(cx - 5, cy + 2), new Point(cx, cy - 3), new Point(cx + 5, cy + 2) } : new[] { new Point(cx - 5, cy - 2), new Point(cx, cy + 3), new Point(cx + 5, cy - 2) });
            string text = _index >= 0 && _index < Items.Count ? Convert.ToString(Items[_index]) : "";
            TextFormatFlags f = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | (Rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : 0);
            Rectangle tr = Rtl ? new Rectangle(r.X + 36, r.Y, r.Width - 50, r.Height) : new Rectangle(r.X + 14, r.Y, r.Width - 50, r.Height);
            TextRenderer.DrawText(g, text, Font, tr, Theme.Text, f);
        }

        private bool Rtl { get { return RightToLeft == RightToLeft.Yes; } }
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); Invalidate(); }
    }

    /// <summary>Date field with a calendar drop-down. With ShowCheckBox it can also be empty (no date chosen).</summary>
    public class DateBox : Control
    {
        private DateTime _value = DateTime.Today;
        private bool _checked = true, _optional, _open;
        private readonly Tween _hover = new Tween(0), _focus = new Tween(0);
        private ToolStripDropDown _drop;
        public event EventHandler ValueChanged;

        public DateBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Background; Cursor = Cursors.Hand; TabStop = true;
            RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            Height = (int)(44 * Math.Max(1f, FontManager.Scale));
            _hover.Changed = delegate { Invalidate(); }; _focus.Changed = delegate { Invalidate(); };
        }

        protected override void OnPaintBackground(PaintEventArgs e) { Behind.Paint(e.Graphics, this); }
        public DateTime Value { get { return _value; } set { _value = value.Date; _checked = true; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); } }
        public bool ShowCheckBox { get { return _optional; } set { _optional = value; Invalidate(); } }
        public bool Checked { get { return _checked; } set { if (_checked == value) return; _checked = value; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); } }

        protected override void OnMouseEnter(EventArgs e) { _hover.To(1f, 140); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover.To(0f, 200); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { _focus.To(1f, 160); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { if (!_open) _focus.To(0f, 200); base.OnLostFocus(e); }
        private bool Rtl { get { return RightToLeft == RightToLeft.Yes; } }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            bool onClear = _optional && _checked && (Rtl ? e.X < 44 : e.X > Width - 44);
            if (onClear) { Checked = false; return; }
            Open();
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) Open();
            else if (e.KeyCode == Keys.Delete && _optional) Checked = false;
            base.OnKeyDown(e);
        }

        private void Open()
        {
            if (_open && _drop != null) { _drop.Close(); return; }
            MonthCalendar mc = new MonthCalendar { MaxSelectionCount = 1, SelectionStart = _value, RightToLeft = RightToLeft, Font = FontManager.Regular(9.5f), CalendarDimensions = new Size(1, 1) };
            mc.DateSelected += delegate { if (_drop != null) _drop.Close(); Value = mc.SelectionStart; };
            ToolStripControlHost host = new ToolStripControlHost(mc) { Margin = Padding.Empty, Padding = new Padding(4), AutoSize = true };
            _drop = new ToolStripDropDown { Padding = Padding.Empty, DropShadowEnabled = true, BackColor = Color.White };
            _drop.Items.Add(host);
            _drop.Closed += delegate { _open = false; if (!Focused) _focus.To(0f, 200); Invalidate(); };
            _open = true; Invalidate();
            DropHelper.Show(_drop, this, new Size(mc.Width + 10, mc.Height + 10), Rtl);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float h = _hover.Value, fo = Math.Max(_focus.Value, _open ? 1f : 0f);
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 5);
            using (GraphicsPath p = GfxUtil.Round(r, Theme.InnerRadius))
            {
                if (fo > 0.01f) using (GraphicsPath gp = GfxUtil.Round(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Theme.InnerRadius + 1)) using (Pen glow = new Pen(Color.FromArgb((int)(95 * fo), Theme.Light), 3f)) g.DrawPath(glow, gp);
                using (SolidBrush b = new SolidBrush(Anim.Lerp(Theme.InputFill, Color.White, h))) g.FillPath(b, p);
                using (Pen pen = new Pen(Anim.Lerp(Anim.Lerp(Theme.Border, Theme.Light, h), Theme.Primary, fo), 1f + 0.7f * fo)) g.DrawPath(pen, p);
            }
            int ix = Rtl ? r.X + 12 : r.Right - 30, iy = r.Y + (r.Height - 16) / 2;
            using (Pen ip = new Pen(Theme.Primary, 1.8f))
            {
                g.DrawRectangle(ip, ix, iy + 2, 16, 14);
                g.DrawLine(ip, ix, iy + 7, ix + 16, iy + 7);
                g.DrawLine(ip, ix + 4, iy, ix + 4, iy + 4); g.DrawLine(ip, ix + 12, iy, ix + 12, iy + 4);
            }
            string text = _checked || !_optional ? "\u200E" + _value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) : "-";
            TextFormatFlags f = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | (Rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : 0);
            Rectangle tr = Rtl ? new Rectangle(r.X + 40, r.Y, r.Width - 54, r.Height) : new Rectangle(r.X + 14, r.Y, r.Width - 54, r.Height);
            TextRenderer.DrawText(g, text, Font, tr, _checked || !_optional ? Theme.Text : Theme.Muted, f);
            if (_optional && _checked)
            {
                int cx = Rtl ? r.X + 44 : r.Right - 44;
                using (Pen xp = new Pen(Theme.Muted, 1.6f)) { g.DrawLine(xp, cx - 4, r.Y + r.Height / 2 - 4, cx + 4, r.Y + r.Height / 2 + 4); g.DrawLine(xp, cx - 4, r.Y + r.Height / 2 + 4, cx + 4, r.Y + r.Height / 2 - 4); }
            }
        }
    }
}
