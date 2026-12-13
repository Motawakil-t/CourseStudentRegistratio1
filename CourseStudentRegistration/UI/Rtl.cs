using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    /// <summary>
    /// Right-to-left done explicitly, the same on every computer. The program never depends on Windows "mirroring" rules
    /// (which differ between layout panels, labels and grids). Instead:
    ///  - layout panels are always left-to-right internally and this class puts their content in the mirrored order itself;
    ///  - every text control gets its reading direction set explicitly and aligns text with absolute left/right.
    /// </summary>
    public static class Rtl
    {
        public static RightToLeft Dir { get { return L.IsRtl ? RightToLeft.Yes : RightToLeft.No; } }

        public static void Apply(Control root)
        {
            Walk(root, L.IsRtl);
        }

        private static bool IsContainer(Control c)
        {
            return c is TableLayoutPanel || c is FlowLayoutPanel || c is Panel || c is UserControl || c is Form || c is ToolStrip;
        }

        private static void Walk(Control c, bool rtl)
        {
            bool container = IsContainer(c) || c is DataGridView;
            c.RightToLeft = container ? RightToLeft.No : Dir;

            TableLayoutPanel t = c as TableLayoutPanel;
            if (t != null && rtl && !(t is WrapGrid)) MirrorTable(t);

            FlowLayoutPanel f = c as FlowLayoutPanel;
            if (f != null && rtl)
            {
                if (f.FlowDirection == FlowDirection.LeftToRight) f.FlowDirection = FlowDirection.RightToLeft;
                else if (f.FlowDirection == FlowDirection.TopDown || f.FlowDirection == FlowDirection.BottomUp)
                    foreach (Control k in f.Controls) k.Anchor = (k.Anchor & ~AnchorStyles.Left) | AnchorStyles.Right;
            }

            bool mirrorMargins = rtl && !(c is WrapGrid) && (c is TableLayoutPanel || c is FlowLayoutPanel);
            foreach (Control k in c.Controls)
            {
                if (mirrorMargins) { Padding m = k.Margin; k.Margin = new Padding(m.Right, m.Top, m.Left, m.Bottom); }
                Walk(k, rtl);
            }
        }

        private static void MirrorTable(TableLayoutPanel t)
        {
            int n = t.ColumnCount;
            if (n < 2) return;
            List<ColumnStyle> styles = new List<ColumnStyle>();
            foreach (ColumnStyle s in t.ColumnStyles) styles.Add(new ColumnStyle(s.SizeType, s.Width));
            List<KeyValuePair<Control, int[]>> cells = new List<KeyValuePair<Control, int[]>>();
            foreach (Control k in t.Controls) cells.Add(new KeyValuePair<Control, int[]>(k, new[] { t.GetColumn(k), t.GetColumnSpan(k) }));
            t.ColumnStyles.Clear();
            for (int i = styles.Count - 1; i >= 0; i--) t.ColumnStyles.Add(styles[i]);
            foreach (KeyValuePair<Control, int[]> cell in cells) t.SetColumn(cell.Key, n - (cell.Value[0] + cell.Value[1]));
        }
    }

    /// <summary>
    /// Text label that is drawn by this program: alignment is absolute (left means left, right means right) and the reading
    /// direction is explicit, so Arabic-script text is placed correctly on every computer.
    /// </summary>
    public class TextLabel : SeeThrough
    {
        private ContentAlignment _align;
        private bool _alignSet;

        public TextLabel()
        {
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
            ForeColor = Theme.Text;
            Font = FontManager.Regular(10f);
        }

        public override Color BackColor { get { return base.BackColor; } set { /* always shows what is behind */ } }

        public ContentAlignment TextAlign
        {
            get { return _alignSet ? _align : (L.IsRtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft); }
            set { _align = value; _alignSet = true; Invalidate(); }
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); if (AutoSize) AdjustSize(); Invalidate(); }
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); if (AutoSize) AdjustSize(); Invalidate(); }

        private void AdjustSize() { Size s = GetPreferredSize(Size.Empty); if (s != Size) Size = s; }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int w = proposedSize.Width > 0 ? proposedSize.Width : 4000;
            Size sz = TextRenderer.MeasureText(Text ?? "", Font, new Size(w, 0), TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
            return new Size(sz.Width + Padding.Horizontal + 2, sz.Height + Padding.Vertical + 2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (string.IsNullOrEmpty(Text)) return;
            TextFormatFlags f = TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis;
            if (Rtl) f |= TextFormatFlags.RightToLeft;
            ContentAlignment a = TextAlign;
            if (a == ContentAlignment.TopLeft || a == ContentAlignment.MiddleLeft || a == ContentAlignment.BottomLeft) f |= TextFormatFlags.Left;
            else if (a == ContentAlignment.TopRight || a == ContentAlignment.MiddleRight || a == ContentAlignment.BottomRight) f |= TextFormatFlags.Right;
            else f |= TextFormatFlags.HorizontalCenter;
            if (a == ContentAlignment.MiddleLeft || a == ContentAlignment.MiddleCenter || a == ContentAlignment.MiddleRight) f |= TextFormatFlags.VerticalCenter;
            else if (a == ContentAlignment.BottomLeft || a == ContentAlignment.BottomCenter || a == ContentAlignment.BottomRight) f |= TextFormatFlags.Bottom;
            Rectangle r = new Rectangle(Padding.Left, Padding.Top, Math.Max(1, Width - Padding.Horizontal), Math.Max(1, Height - Padding.Vertical));
            TextRenderer.DrawText(e.Graphics, Text, Font, r, ForeColor, f);
        }
    }
}

namespace CourseStudentRegistration.UI
{
    /// <summary>Scrolling panel with eased wheel scrolling.</summary>
    public class SmoothPanel : Panel
    {
        private readonly SmoothScroller _sc;
        public SmoothPanel()
        {
            DoubleBuffered = true; AutoScroll = true; BackColor = Color.Transparent;
            _sc = new SmoothScroller(
                delegate { return -AutoScrollPosition.Y; },
                delegate { return Math.Max(0, DisplayRectangle.Height - ClientSize.Height); },
                delegate (float v) { AutoScrollPosition = new Point(-AutoScrollPosition.X, (int)v); }, 90f);
            Native.ModernScrollbars(this);
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            HandledMouseEventArgs h = e as HandledMouseEventArgs;
            if (_sc.Wheel(e.Delta)) { if (h != null) h.Handled = true; return; }
            base.OnMouseWheel(e);
        }
    }

    /// <summary>
    /// Wrapping grid of fields/cards: one column on narrow windows, two columns on wide ones. The right-to-left order is decided here
    /// (the first item is placed on the right), so it looks identical on every computer.
    /// </summary>
    public class WrapGrid : TableLayoutPanel
    {
        private readonly List<Control> _items = new List<Control>();
        private readonly List<bool> _wide = new List<bool>();
        private int _lastAvail = -1;
        public int Gap = 18;

        public WrapGrid()
        {
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; BackColor = Color.Transparent; Dock = DockStyle.Top;
            ColumnCount = 1; RowCount = 1; Margin = new Padding(0); Padding = new Padding(0);
        }

        public bool FixedWidth;                 // keep the item's own width and align it to the start side of its cell
        public void AddItem(Control c) { AddItem(c, false); }
        public void AddItem(Control c, bool wide) { _items.Add(c); _wide.Add(wide); _lastAvail = -1; }

        public void Relayout(int avail, int minCol)
        {
            if (avail < 120 || (avail == _lastAvail)) return;
            _lastAvail = avail;
            bool rtl = L.IsRtl;
            int cols = avail >= 2 * minCol + Gap ? 2 : 1;
            int colW = cols == 2 ? (avail - Gap) / 2 : Math.Min(avail, 460);
            int full = cols == 2 ? colW * 2 + Gap : colW;
            SuspendLayout();
            Controls.Clear();
            ColumnStyles.Clear(); RowStyles.Clear();
            ColumnCount = cols;
            for (int i = 0; i < cols; i++) ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, colW + (cols == 2 && i == 0 ? Gap : 0)));
            int row = 0, k = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                Control c = _items[i];
                bool wide = _wide[i] && cols == 2;
                if (wide && k % 2 == 1) { k = 0; row++; }
                int w = wide ? full : colW;
                Panel fp = c as Panel;
                if (FixedWidth) c.Anchor = AnchorStyles.Top | (rtl ? AnchorStyles.Right : AnchorStyles.Left);
                else if (fp != null && fp.Tag as string == "field") UIX.ResizeField(fp, w); else c.Width = w;
                c.Margin = new Padding(0);
                while (RowStyles.Count <= row) RowStyles.Add(new RowStyle(SizeType.AutoSize));
                if (cols == 1) Controls.Add(c, 0, row++);
                else if (wide) { Controls.Add(c, 0, row); SetColumnSpan(c, 2); row++; k = 0; }
                else
                {
                    int col = rtl ? 1 - (k % 2) : (k % 2);
                    Controls.Add(c, col, row);
                    // gap between the two columns sits on the inner side of the first column
                    c.Margin = new Padding(0, 0, (col == 0 && !rtl) ? Gap : 0, 0);
                    if (col == 1 && rtl) c.Margin = new Padding(0, 0, 0, 0);
                    if (k % 2 == 1) row++;
                    k++;
                }
            }
            RowCount = row + 1;
            ResumeLayout(true);
        }
    }
}
