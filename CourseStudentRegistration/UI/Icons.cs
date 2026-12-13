using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CourseStudentRegistration.UI
{
    public enum IconKind { Dashboard, Enroll, Students, Courses, Payments, Reports, Settings }

    /// <summary>Modern two-tone icons (solid shape + soft shape), drawn with GDI+ so no image files are needed.</summary>
    public static class Icons
    {
        private static GraphicsPath RR(float x, float y, float w, float h, float r)
        {
            float d = Math.Min(r * 2, Math.Min(w, h));
            GraphicsPath p = new GraphicsPath();
            p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Draw(Graphics g, IconKind kind, Rectangle rect, Color color)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = Math.Min(rect.Width, rect.Height) / 24f;                // everything is designed on a 24 x 24 grid
            float ox = rect.X + (rect.Width - 24 * u) / 2, oy = rect.Y + (rect.Height - 24 * u) / 2;
            Func<float, float> X = delegate (float v) { return ox + v * u; };
            Func<float, float> Y = delegate (float v) { return oy + v * u; };
            Color soft = Color.FromArgb(Math.Max(60, color.A * 105 / 255), color);
            using (SolidBrush solid = new SolidBrush(color))
            using (SolidBrush faint = new SolidBrush(soft))
            using (Pen pen = new Pen(color, 1.9f * u) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                switch (kind)
                {
                    case IconKind.Dashboard:
                        using (GraphicsPath a = RR(X(3), Y(3), 8 * u, 10 * u, 2.6f * u)) g.FillPath(solid, a);
                        using (GraphicsPath b = RR(X(13), Y(3), 8 * u, 6 * u, 2.6f * u)) g.FillPath(faint, b);
                        using (GraphicsPath c = RR(X(13), Y(11), 8 * u, 10 * u, 2.6f * u)) g.FillPath(solid, c);
                        using (GraphicsPath d = RR(X(3), Y(15), 8 * u, 6 * u, 2.6f * u)) g.FillPath(faint, d);
                        break;
                    case IconKind.Enroll:
                        g.FillEllipse(solid, X(5), Y(3.5f), 8 * u, 8 * u);
                        using (GraphicsPath body = RR(X(2.5f), Y(14), 13 * u, 7 * u, 3.5f * u)) g.FillPath(faint, body);
                        g.FillEllipse(solid, X(14.5f), Y(9.5f), 9 * u, 9 * u);
                        using (Pen pl = new Pen(Color.FromArgb(255, 20, 60, 120), 1.8f * u) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        {
                            using (Pen white = new Pen(Color.White, 1.8f * u) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            { g.DrawLine(white, X(19), Y(12.2f), X(19), Y(15.8f)); g.DrawLine(white, X(17.2f), Y(14), X(20.8f), Y(14)); }
                        }
                        break;
                    case IconKind.Students:
                        g.FillEllipse(faint, X(13), Y(4.5f), 6.5f * u, 6.5f * u);
                        using (GraphicsPath back = RR(X(11.5f), Y(13), 11 * u, 7.5f * u, 3.5f * u)) g.FillPath(faint, back);
                        g.FillEllipse(solid, X(4.2f), Y(3.5f), 8 * u, 8 * u);
                        using (GraphicsPath front = RR(X(2), Y(13.5f), 13 * u, 7.5f * u, 3.8f * u)) g.FillPath(solid, front);
                        break;
                    case IconKind.Courses:
                        using (GraphicsPath l = new GraphicsPath())
                        {
                            l.AddBezier(X(12), Y(6.5f), X(9.5f), Y(4.6f), X(5.5f), Y(4.2f), X(2.5f), Y(5.4f));
                            l.AddLine(X(2.5f), Y(5.4f), X(2.5f), Y(18.2f));
                            l.AddBezier(X(2.5f), Y(18.2f), X(5.5f), Y(17f), X(9.5f), Y(17.4f), X(12), Y(19.4f));
                            l.CloseFigure(); g.FillPath(faint, l);
                        }
                        using (GraphicsPath r2 = new GraphicsPath())
                        {
                            r2.AddBezier(X(12), Y(6.5f), X(14.5f), Y(4.6f), X(18.5f), Y(4.2f), X(21.5f), Y(5.4f));
                            r2.AddLine(X(21.5f), Y(5.4f), X(21.5f), Y(18.2f));
                            r2.AddBezier(X(21.5f), Y(18.2f), X(18.5f), Y(17f), X(14.5f), Y(17.4f), X(12), Y(19.4f));
                            r2.CloseFigure(); g.FillPath(solid, r2);
                        }
                        break;
                    case IconKind.Payments:
                        using (GraphicsPath card = RR(X(2), Y(5), 20 * u, 14 * u, 3.2f * u)) g.FillPath(faint, card);
                        g.FillRectangle(solid, X(2), Y(9), 20 * u, 3.2f * u);
                        using (GraphicsPath chip = RR(X(5), Y(14.2f), 6 * u, 2.4f * u, 1.2f * u)) g.FillPath(solid, chip);
                        break;
                    case IconKind.Reports:
                        using (GraphicsPath b1 = RR(X(3.5f), Y(12), 4.4f * u, 8.5f * u, 1.8f * u)) g.FillPath(faint, b1);
                        using (GraphicsPath b2 = RR(X(9.8f), Y(4), 4.4f * u, 16.5f * u, 1.8f * u)) g.FillPath(solid, b2);
                        using (GraphicsPath b3 = RR(X(16.1f), Y(8.5f), 4.4f * u, 12 * u, 1.8f * u)) g.FillPath(faint, b3);
                        break;
                    case IconKind.Settings:
                        using (Pen thin = new Pen(soft, 2.6f * u) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        {
                            g.DrawLine(thin, X(3.5f), Y(7), X(20.5f), Y(7));
                            g.DrawLine(thin, X(3.5f), Y(12), X(20.5f), Y(12));
                            g.DrawLine(thin, X(3.5f), Y(17), X(20.5f), Y(17));
                        }
                        g.FillEllipse(solid, X(14), Y(4), 6 * u, 6 * u);
                        g.FillEllipse(solid, X(4), Y(9), 6 * u, 6 * u);
                        g.FillEllipse(solid, X(11), Y(14), 6 * u, 6 * u);
                        break;
                }
            }
            g.SmoothingMode = old;
        }
    }
}
