using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace CourseStudentRegistration.Services
{
    public static class Exporter
    {
        public static string CellText(object v, Type type)
        {
            if (v == null || v == DBNull.Value) return "";
            if (type == typeof(decimal)) return Money.Format((decimal)v);
            if (type == typeof(DateTime)) return ((DateTime)v).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        /// <summary>Visible columns only (Id columns are internal).</summary>
        public static List<DataColumn> VisibleColumns(DataTable t)
        {
            List<DataColumn> cols = new List<DataColumn>();
            foreach (DataColumn c in t.Columns) if (!c.ColumnName.EndsWith("Id")) cols.Add(c);
            return cols;
        }

        static string Csv(string s)
        {
            if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0) return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        /// <summary>UTF-8 with BOM so Excel shows Dari/Pashto text correctly.</summary>
        public static void ExportCsv(DataTable t, string title, string summary, string path)
        {
            List<DataColumn> cols = VisibleColumns(t);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Csv(title));
            List<string> head = new List<string>();
            foreach (DataColumn c in cols) head.Add(Csv(c.Caption));
            sb.AppendLine(string.Join(",", head.ToArray()));
            foreach (DataRow r in t.Rows)
            {
                List<string> cells = new List<string>();
                foreach (DataColumn c in cols) cells.Add(Csv(CellText(r[c], c.DataType)));
                sb.AppendLine(string.Join(",", cells.ToArray()));
            }
            if (!string.IsNullOrEmpty(summary)) { sb.AppendLine(); sb.AppendLine(Csv(summary)); }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        public static void Print(IWin32Window owner, DataTable t, string title, string summary)
        {
            TablePrinter tp = new TablePrinter(t, title, summary);
            using (PrintDocument doc = new PrintDocument())
            {
                doc.DefaultPageSettings.Landscape = t.Columns.Count > 6;
                doc.DocumentName = title;
                doc.PrintPage += delegate (object s, PrintPageEventArgs e) { e.HasMorePages = tp.PrintPage(e.Graphics, e.MarginBounds); };
                using (PrintPreviewDialog dlg = new PrintPreviewDialog())
                {
                    dlg.Document = doc;
                    dlg.WindowState = FormWindowState.Maximized;
                    dlg.UseAntiAlias = true;
                    dlg.RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
                    dlg.ShowDialog(owner);
                }
            }
        }
    }

    /// <summary>Draws a DataTable as a simple ruled table over as many pages as needed.</summary>
    public class TablePrinter
    {
        private readonly DataTable _t;
        private readonly string _title, _summary;
        private readonly List<DataColumn> _cols;
        private int _row;
        public int Pages { get; private set; }

        public TablePrinter(DataTable t, string title, string summary)
        {
            _t = t; _title = title; _summary = summary; _cols = Exporter.VisibleColumns(t);
        }

        public bool PrintPage(Graphics g, Rectangle m)
        {
            bool rtl = L.IsRtl;
            Pages++;
            using (Font fTitle = FontManager.Print(15f, true))
            using (Font fHead = FontManager.Print(9f, true))
            using (Font fBody = FontManager.Print(9f, false))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center })
            using (Pen line = new Pen(Color.FromArgb(190, 198, 208)))
            using (SolidBrush head = new SolidBrush(Color.FromArgb(232, 241, 252)))
            {
                if (rtl) sf.FormatFlags |= StringFormatFlags.DirectionRightToLeft;
                sf.Alignment = StringAlignment.Near;
                int y = m.Top;
                Rectangle tr = new Rectangle(m.Left, y, m.Width, 30);
                g.DrawString(_title, fTitle, Brushes.Black, tr, sf);
                y += 32;
                g.DrawString(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "   -   " + L.T("page") + " " + Pages, fBody, Brushes.DimGray, new Rectangle(m.Left, y, m.Width, 20), sf);
                y += 26;

                // column widths follow the length of their content
                double[] w = new double[_cols.Count]; double sum = 0;
                for (int i = 0; i < _cols.Count; i++)
                {
                    int len = _cols[i].Caption.Length;
                    int rows = Math.Min(_t.Rows.Count, 60);
                    for (int r = 0; r < rows; r++) len = Math.Max(len, Exporter.CellText(_t.Rows[r][_cols[i]], _cols[i].DataType).Length);
                    w[i] = Math.Min(30, Math.Max(6, len)); sum += w[i];
                }
                int[] px = new int[_cols.Count];
                for (int i = 0; i < px.Length; i++) px[i] = (int)(m.Width * w[i] / sum);

                int rowH = 24;
                DrawRow(g, null, m, y, rowH, px, fHead, head, line, sf, rtl);
                y += rowH;
                while (_row < _t.Rows.Count && y + rowH + 30 < m.Bottom)
                {
                    DrawRow(g, _t.Rows[_row], m, y, rowH, px, fBody, null, line, sf, rtl);
                    y += rowH; _row++;
                }
                if (_row >= _t.Rows.Count)
                {
                    if (!string.IsNullOrEmpty(_summary))
                    {
                        sf.Alignment = StringAlignment.Near;
                        g.DrawString(_summary, fHead, Brushes.Black, new RectangleF(m.Left, y + 10, m.Width, 40), sf);
                    }
                    return false;
                }
                return true;
            }
        }

        private void DrawRow(Graphics g, DataRow row, Rectangle m, int y, int h, int[] px, Font f, Brush back, Pen line, StringFormat sf, bool rtl)
        {
            int x = rtl ? m.Right : m.Left;
            if (back != null) g.FillRectangle(back, m.Left, y, m.Width, h);
            for (int i = 0; i < _cols.Count; i++)
            {
                int cx = rtl ? x - px[i] : x;
                string text = row == null ? _cols[i].Caption : Exporter.CellText(row[_cols[i]], _cols[i].DataType);
                Rectangle cell = new Rectangle(cx + 3, y, px[i] - 6, h);
                g.DrawString(text, f, Brushes.Black, cell, sf);
                x += rtl ? -px[i] : px[i];
            }
            g.DrawLine(line, m.Left, y + h, m.Right, y + h);
        }
    }
}
