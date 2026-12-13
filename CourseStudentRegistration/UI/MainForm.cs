using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    /// <summary>Base class of every page shown in the main window.</summary>
    public abstract class Page : UserControl
    {
        public event Action<int> NavigateRequested;
        public event Action RebuildRequested;

        protected Page()
        {
            DoubleBuffered = true;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            AutoScrollMinSize = new Size(690, 540);
            BackColor = Color.Transparent;
        }

        private SmoothScroller _scroll;
        private long _loadedDataVersion = -1;

        // Expensive page queries and grid binding are repeated only after a database
        // mutation. Switching back to an unchanged page reuses its existing view state.
        public bool ReloadIfStale()
        {
            long version = Database.DataVersion;
            if (_loadedDataVersion == version) return false;
            Reload();
            _loadedDataVersion = Database.DataVersion;
            return true;
        }

        protected override void OnPaintBackground(PaintEventArgs e) { Backdrop.Paint(e.Graphics, this); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (_scroll == null)
            {
                _scroll = new SmoothScroller(
                    delegate { return -AutoScrollPosition.Y; },
                    delegate { return Math.Max(0, DisplayRectangle.Height - ClientSize.Height); },
                    delegate (float v) { AutoScrollPosition = new Point(-AutoScrollPosition.X, (int)v); }, 90f);
            }
            HandledMouseEventArgs h = e as HandledMouseEventArgs;
            if (_scroll.Wheel(e.Delta)) { if (h != null) h.Handled = true; return; }
            base.OnMouseWheel(e);
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.ModernScrollbars(this); }
        public abstract void Reload();

        /// <summary>Starts the entrance animations of tables on this page (called after Reload when the page is opened).</summary>
        public void Entrance() { Play(this); }
        private static void Play(Control c)
        {
            SmoothGrid g = c as SmoothGrid;
            if (g != null) g.Replay();
            foreach (Control k in c.Controls) Play(k);
        }
        protected void GoTo(int index) { if (NavigateRequested != null) NavigateRequested(index); }
        protected void RebuildAll() { if (RebuildRequested != null) RebuildRequested(); }
        protected IWin32Window Owner { get { return FindForm(); } }
    }

    /// <summary>
    /// Window that shows a picture of the page that was just left, exactly on top of it, while the new page is built underneath.
    /// It then fades and glides away, so the new page appears finished and smoothly instead of building up piece by piece.
    /// Mouse clicks go straight through it.
    /// </summary>
    public class TransitionForm : Form
    {
        private Bitmap _bmp;
        private readonly Tween _t = new Tween(0);
        private readonly Point _origin;

        public TransitionForm(Bitmap bmp, Rectangle screenBounds)
        {
            _bmp = bmp; _origin = screenBounds.Location;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            Bounds = screenBounds; Opacity = 0.999; DoubleBuffered = true; BackColor = Color.White;
            _t.Ease = Anim.OutCubic;
            _t.Changed = delegate { try { Opacity = Math.Max(0.0, 1.0 - _t.Value); Location = new Point(_origin.X, _origin.Y - (int)(14 * _t.Value)); } catch { } };
            _t.Completed = delegate { try { Close(); } catch { } };
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x80 | 0x20; return cp; }   // no activation, tool window, click-through
        }
        public void Run() { _t.To(1f, 300); }
        public void Cancel()
        {
            _t.Cancel();
            if (!IsDisposed) Close();
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { if (_bmp != null) e.Graphics.DrawImageUnscaled(_bmp, 0, 0); }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _t.Cancel();
                if (_bmp != null) { _bmp.Dispose(); _bmp = null; }
            }
            base.Dispose(disposing);
        }
    }

    public class MainForm : Form
    {
        public const int PageDashboard = 0, PageEnroll = 1, PageStudents = 2, PageCourses = 3, PagePayments = 4, PageReports = 5, PageSettings = 6;

        private SidebarPanel _side;
        private BackdropPanel _content;
        private SideFooter _footer;
        private readonly List<NavItem> _items = new List<NavItem>();
        private readonly List<Page> _pages = new List<Page>();
        private int _current = -1;

        public MainForm()
        {
            Text = L.T("app_name");
            MinimumSize = new Size(1060, 680);
            Size = new Size(1360, 820);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            DoubleBuffered = true;
            Icon ic = Logo.WindowIcon(); if (ic != null) Icon = ic;
            Build(PageDashboard);
            KeyDown += OnShortcut;
            Resize += delegate { FitSidebar(); Invalidate(true); };
            FormClosing += delegate { try { BackupService.AutoBackup(); } catch { /* never block closing */ } };
        }

        /// <summary>Narrower menu on small windows, so the page keeps enough room.</summary>
        private void FitSidebar()
        {
            if (_side == null) return;
            int w = (int)((ClientSize.Width < 1200 ? 244 : 268) * Math.Min(1.12f, FontManager.Scale));
            if (_side.Width != w) _side.Width = w;
        }

        private void OnShortcut(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D7) { Navigate(e.KeyCode - Keys.D1); e.Handled = true; }
        }

        private void Build(int pageIndex)
        {
            SuspendLayout();
            Control[] old = new Control[Controls.Count]; Controls.CopyTo(old, 0);
            foreach (Control c in old) { Controls.Remove(c); c.Dispose(); }
            _items.Clear(); _pages.Clear(); _current = -1;

            bool rtl = L.IsRtl;
            RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
            RightToLeftLayout = false;
            Font = FontManager.Regular(10.5f);
            Text = L.T("app_name");
            BackColor = Theme.Background;

            _content = new BackdropPanel { Dock = DockStyle.Fill, Padding = new Padding(28, 20, 28, 12) };
            _side = new SidebarPanel { Dock = rtl ? DockStyle.Right : DockStyle.Left, Width = (int)(268 * Math.Min(1.12f, FontManager.Scale)) };
            Controls.Add(_content);
            Controls.Add(_side);

            BrandHeader brand = new BrandHeader { Title = L.T("app_name"), Tagline = L.T("tagline"), Dock = DockStyle.Top };
            _footer = new SideFooter { Caption = L.T("dash_rate"), Value = "", Version = L.T("version") + " " + AppConfig.Version, Dock = DockStyle.Bottom };
            _footerDataVersion = -1; // a rebuilt footer has no cached display value

            string[] names = { "nav_dashboard", "nav_enroll", "nav_students", "nav_courses", "nav_payments", "nav_reports", "nav_settings" };
            IconKind[] icons = { IconKind.Dashboard, IconKind.Enroll, IconKind.Students, IconKind.Courses, IconKind.Payments, IconKind.Reports, IconKind.Settings };
            Page[] pages = { new DashboardPage(), new EnrollPage(), new StudentsPage(), new CoursesPage(), new PaymentsPage(), new ReportsPage(), new SettingsPage() };

            for (int i = names.Length - 1; i >= 0; i--)
            {
                int idx = i;
                NavItem it = new NavItem { Text = L.T(names[i]), Icon = icons[i], Dock = DockStyle.Top, Height = (int)(54 * Math.Max(1f, FontManager.Scale)), RightToLeft = RightToLeft };
                it.Click += delegate { Navigate(idx); };
                _side.Controls.Add(it);
                _items.Insert(0, it);
            }
            _side.Controls.Add(_footer);
            _side.Controls.Add(brand);

            for (int i = 0; i < pages.Length; i++)
            {
                Rtl.Apply(pages[i]);
                pages[i].Visible = false;
                pages[i].NavigateRequested += Navigate;
                pages[i].RebuildRequested += OnRebuild;
                _content.Controls.Add(pages[i]);
                _pages.Add(pages[i]);
            }
            FitSidebar();
            ResumeLayout(true);
            Navigate(pageIndex, false);
        }

        private void OnRebuild()
        {
            int keep = _current;
            BeginInvoke(new Action(delegate { Build(keep < 0 ? PageDashboard : keep); }));
        }

        private TransitionForm _overlay;
        private long _footerDataVersion = -1;

        public void Navigate(int index) { Navigate(index, true); }

        public void Navigate(int index, bool animate)
        {
            if (index < 0 || index >= _pages.Count) return;

            // Clicking the selected tab again must not repeat database reads, rebuild grids,
            // or restart entrance animations.
            if (index == _current) return;

            // Stop the previous transition timer as well as closing its window. Otherwise
            // rapid tab changes leave obsolete tweens running against disposed forms.
            if (_overlay != null)
            {
                TransitionForm previous = _overlay;
                _overlay = null;
                try { previous.Cancel(); } catch { }
            }

            // 1. take a picture of what is on screen now (the page being left)
            TransitionForm tf = null;
            if (animate && _current >= 0 && index != _current && Visible && WindowState != FormWindowState.Minimized)
            {
                Bitmap bmp = null;
                try
                {
                    Page old = _pages[_current];
                    Rectangle sb = _content.RectangleToScreen(old.Bounds);
                    if (sb.Width > 40 && sb.Height > 40)
                    {
                        bmp = new Bitmap(sb.Width, sb.Height);
                        using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(sb.Location, Point.Empty, sb.Size);
                        tf = new TransitionForm(bmp, sb);
                        bmp = null; // ownership transferred to TransitionForm
                        tf.Show(this);                      // covers the page; the new page is prepared behind it
                    }
                }
                catch
                {
                    if (bmp != null) bmp.Dispose();
                    if (tf != null) { try { tf.Dispose(); } catch { } }
                    tf = null;
                }
            }

            // 2. build the new page completely
            Page page = _pages[index];
            _content.SuspendLayout();
            for (int i = 0; i < _pages.Count; i++)
            {
                _pages[i].Visible = i == index;
                _items[i].Active = i == index;
            }
            _current = index;
            page.SuspendLayout();
            Anim.StartDelay = animate ? 70 : 0;      // the page's own animations start as the cover fades away
            try
            {
                long dataVersion = Database.DataVersion;
                if (_footerDataVersion != dataVersion)
                {
                    _footer.Value = Money.RateText(Database.GetRate());
                    _footerDataVersion = dataVersion;
                    _footer.Invalidate();
                }
                if (page.ReloadIfStale()) page.Entrance();
            }
            catch (Exception ex) { Anim.StartDelay = 0; Msg.Error(this, ex.Message); }
            finally { Anim.StartDelay = 0; }
            page.ResumeLayout(true);
            _content.ResumeLayout(true);
            page.Update();

            // 3. let the cover glide away
            if (tf != null) { _overlay = tf; tf.FormClosed += delegate { if (_overlay == tf) _overlay = null; }; tf.Run(); }
            page.Focus();
        }
    }
}
