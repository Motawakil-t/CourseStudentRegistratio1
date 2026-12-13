using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace CourseStudentRegistration.UI
{
    public static class GfxUtil
    {
        public static GraphicsPath Round(Rectangle r, int radius)
        {
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Color Alpha(Color c, int a) { return Color.FromArgb(Math.Max(0, Math.Min(255, a)), c); }

        public static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static void Blob(Graphics g, float cx, float cy, float radius, Color c, int alpha)
        {
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(cx - radius, cy - radius, radius * 2, radius * 2);
                using (PathGradientBrush pg = new PathGradientBrush(gp))
                {
                    pg.CenterColor = Alpha(c, alpha);
                    pg.SurroundColors = new[] { Alpha(c, 0) };
                    g.FillPath(pg, gp);
                }
            }
        }
    }

    /// <summary>The soft blue scene behind all glass panels. Every glass control draws its own slice of it, so no corner is ever black.</summary>
    public static class Backdrop
    {
        private static Bitmap _bmp;
        private static Size _size;

        private static Bitmap Get(Size want)
        {
            Size s = new Size(((Math.Max(want.Width, 400) + 127) / 128) * 128, ((Math.Max(want.Height, 300) + 127) / 128) * 128);
            if (_bmp != null && _size == s) return _bmp;
            if (_bmp != null) _bmp.Dispose();
            _bmp = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppPArgb);
            _size = s;
            using (Graphics g = Graphics.FromImage(_bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, s.Width, s.Height), ColorTranslator.FromHtml("#E4F0FF"), ColorTranslator.FromHtml("#F7FAFF"), 62f))
                    g.FillRectangle(b, 0, 0, s.Width, s.Height);
                GfxUtil.Blob(g, s.Width * 0.88f, s.Height * 0.08f, Math.Max(s.Width, s.Height) * 0.42f, Theme.Light, 120);
                GfxUtil.Blob(g, s.Width * 0.18f, s.Height * 0.95f, Math.Max(s.Width, s.Height) * 0.40f, Theme.Primary, 62);
                GfxUtil.Blob(g, s.Width * 0.55f, s.Height * 0.55f, Math.Max(s.Width, s.Height) * 0.30f, Theme.Light, 46);
            }
            return _bmp;
        }

        public static void Paint(Graphics g, Control c)
        {
            try
            {
                Form f = c.FindForm();
                if (f == null || f.ClientSize.Width <= 0 || f.ClientSize.Height <= 0 || c.Width <= 0 || c.Height <= 0) { g.Clear(Theme.Background); return; }
                Point o = f.PointToClient(c.PointToScreen(Point.Empty));
                Bitmap b = Get(f.ClientSize);
                Rectangle src = new Rectangle(o.X, o.Y, c.Width, c.Height);
                if (src.X < 0 || src.Y < 0 || src.Right > b.Width || src.Bottom > b.Height) { g.Clear(Theme.Background); return; }
                GraphicsState st = g.Save();
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                using (ImageAttributes ia = new ImageAttributes())
                {
                    ia.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(b, new Rectangle(0, 0, c.Width, c.Height), src.X, src.Y, src.Width, src.Height, GraphicsUnit.Pixel, ia);
                }
                g.Restore(st);
            }
            catch { try { g.Clear(Theme.Background); } catch { } }
        }
    }

    public static class Glass
    {
        /// <summary>Frosted panel: translucent white, bright edge, soft shadow.</summary>
        public static void DrawCard(Graphics g, Rectangle bounds, int radius)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(bounds.X + 2, bounds.Y + 1, bounds.Width - 5, bounds.Height - 6);
            for (int i = 4; i >= 1; i--)
            {
                Rectangle s = new Rectangle(r.X - i + 1, r.Y + 2 + i / 2, r.Width + i * 2 - 2, r.Height + i);
                using (GraphicsPath sp = GfxUtil.Round(s, radius + i))
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(7, 13, 62, 124))) g.FillPath(sb, sp);
            }
            using (GraphicsPath p = GfxUtil.Round(r, radius))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(226, 255, 255, 255), Color.FromArgb(188, 250, 253, 255), 90f))
                    g.FillPath(b, p);
                using (Pen edge = new Pen(Color.FromArgb(120, 150, 186, 226))) g.DrawPath(edge, p);
                Rectangle inner = new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
                using (GraphicsPath ip = GfxUtil.Round(inner, Math.Max(1, radius - 1)))
                using (Pen hi = new Pen(Color.FromArgb(200, 255, 255, 255))) g.DrawPath(hi, ip);
            }
        }
    }

    /// <summary>Paints what is behind a control (glass card, side bar or the window scene). Controls call this instead of relying on
    /// WinForms transparency, so there is never a black box behind a button, even while the mouse moves over it.</summary>
    public static class Behind
    {
        public static void Paint(Graphics g, Control c)
        {
            try { PaintCore(g, c); }
            catch { try { g.Clear(Theme.Background); } catch { } }
        }

        private static void PaintCore(Graphics g, Control c)
        {
            Control p = c.Parent;
            while (p != null)
            {
                if (p is CardPanel)
                {
                    Point o = p.PointToClient(c.PointToScreen(Point.Empty));
                    GraphicsState st = g.Save();
                    g.TranslateTransform(-o.X, -o.Y);
                    Backdrop.Paint(g, p);
                    Glass.DrawCard(g, p.ClientRectangle, Theme.Radius);
                    g.Restore(st);
                    return;
                }
                SidebarPanel sp = p as SidebarPanel;
                if (sp != null)
                {
                    Point o = sp.PointToClient(c.PointToScreen(Point.Empty));
                    GraphicsState st = g.Save();
                    g.TranslateTransform(-o.X, -o.Y);
                    sp.DrawBackground(g);
                    g.Restore(st);
                    return;
                }
                if (p is Form || p is Page || p is BackdropPanel) { Backdrop.Paint(g, c); return; }
                p = p.Parent;
            }
            g.Clear(Theme.Background);
        }
    }

    /// <summary>The program logo: a shield with an open book, a star and a laurel wreath. Drawn with GDI+ (same shape as Resources/logo.png and app.ico).</summary>
    public static class Logo
    {
        public static GraphicsPath Shield(Func<float, float> X, Func<float, float> Y)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddBezier(X(0.14f), Y(0.16f), X(0.30f), Y(0.16f), X(0.40f), Y(0.08f), X(0.50f), Y(0.04f));
            p.AddBezier(X(0.50f), Y(0.04f), X(0.60f), Y(0.08f), X(0.70f), Y(0.16f), X(0.86f), Y(0.16f));
            p.AddLine(X(0.86f), Y(0.16f), X(0.86f), Y(0.52f));
            p.AddBezier(X(0.86f), Y(0.52f), X(0.86f), Y(0.76f), X(0.66f), Y(0.89f), X(0.50f), Y(0.97f));
            p.AddBezier(X(0.50f), Y(0.97f), X(0.34f), Y(0.89f), X(0.14f), Y(0.76f), X(0.14f), Y(0.52f));
            p.CloseFigure();
            return p;
        }

        public static void Draw(Graphics g, Rectangle r)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float S = Math.Min(r.Width, r.Height);
            Func<float, float> X = delegate (float v) { return r.X + v * S; };
            Func<float, float> Y = delegate (float v) { return r.Y + v * S; };
            const float K = 0.60f;                                           // book size inside the shield
            Func<float, float> BX = delegate (float v) { return X(0.5f + (v - 0.5f) * K); };
            Func<float, float> BY = delegate (float v) { return Y(0.55f + (v - 0.54f) * K); };

            using (GraphicsPath sh = Shield(X, Y))
            {
                RectangleF bb = sh.GetBounds();
                using (LinearGradientBrush b = new LinearGradientBrush(bb, Theme.Primary, Theme.Dark, 80f)) g.FillPath(b, sh);
                GraphicsState st = g.Save();
                g.SetClip(sh);
                GfxUtil.Blob(g, X(0.28f), Y(0.12f), S * 0.55f, Theme.Light, 120);
                g.Restore(st);
                using (Pen outer = new Pen(Theme.Dark, Math.Max(1f, S * 0.02f)) { LineJoin = LineJoin.Round }) g.DrawPath(outer, sh);
            }
            using (GraphicsPath inner = Shield(delegate (float v) { return X(0.5f + (v - 0.5f) * 0.88f); }, delegate (float v) { return Y(0.52f + (v - 0.52f) * 0.88f); }))
            using (Pen ip = new Pen(Color.FromArgb(150, 255, 255, 255), Math.Max(1f, S * 0.012f)) { LineJoin = LineJoin.Round }) g.DrawPath(ip, inner);

            // laurel wreath: two curved stems with leaves placed exactly along the curve
            using (Pen stem = new Pen(Color.FromArgb(215, 255, 255, 255), Math.Max(1f, S * 0.013f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (SolidBrush leaf = new SolidBrush(Color.FromArgb(225, 255, 255, 255)))
                for (int side = 0; side < 2; side++)
                {
                    float sg = side == 0 ? -1f : 1f;
                    PointF p0 = new PointF(0.5f + sg * 0.215f, 0.665f), p1 = new PointF(0.5f + sg * 0.23f, 0.735f), p2 = new PointF(0.5f + sg * 0.17f, 0.80f), p3 = new PointF(0.5f + sg * 0.06f, 0.855f);
                    g.DrawBezier(stem, X(p0.X), Y(p0.Y), X(p1.X), Y(p1.Y), X(p2.X), Y(p2.Y), X(p3.X), Y(p3.Y));
                    for (int i = 0; i < 4; i++)
                    {
                        float t = 0.14f + i * 0.24f, u = 1 - t;
                        float px = u * u * u * p0.X + 3 * u * u * t * p1.X + 3 * u * t * t * p2.X + t * t * t * p3.X;
                        float py = u * u * u * p0.Y + 3 * u * u * t * p1.Y + 3 * u * t * t * p2.Y + t * t * t * p3.Y;
                        float dx = 3 * u * u * (p1.X - p0.X) + 6 * u * t * (p2.X - p1.X) + 3 * t * t * (p3.X - p2.X);
                        float dy = 3 * u * u * (p1.Y - p0.Y) + 6 * u * t * (p2.Y - p1.Y) + 3 * t * t * (p3.Y - p2.Y);
                        float ang = (float)(Math.Atan2(dy, dx) * 180 / Math.PI);
                        GraphicsState st = g.Save();
                        g.TranslateTransform(X(px), Y(py));
                        g.RotateTransform(ang + (sg < 0 ? 46f : -46f));          // outward, away from the book
                        g.FillEllipse(leaf, 0, -S * 0.014f, S * 0.066f, S * 0.028f);
                        g.Restore(st);
                    }
                }

            using (GraphicsPath left = new GraphicsPath())
            using (GraphicsPath right = new GraphicsPath())
            {
                left.AddBezier(BX(0.50f), BY(0.42f), BX(0.40f), BY(0.34f), BX(0.28f), BY(0.33f), BX(0.17f), BY(0.37f));
                left.AddLine(BX(0.17f), BY(0.37f), BX(0.17f), BY(0.70f));
                left.AddBezier(BX(0.17f), BY(0.70f), BX(0.28f), BY(0.66f), BX(0.40f), BY(0.67f), BX(0.50f), BY(0.75f));
                left.CloseFigure();
                right.AddBezier(BX(0.50f), BY(0.42f), BX(0.60f), BY(0.34f), BX(0.72f), BY(0.33f), BX(0.83f), BY(0.37f));
                right.AddLine(BX(0.83f), BY(0.37f), BX(0.83f), BY(0.70f));
                right.AddBezier(BX(0.83f), BY(0.70f), BX(0.72f), BY(0.66f), BX(0.60f), BY(0.67f), BX(0.50f), BY(0.75f));
                right.CloseFigure();
                using (SolidBrush w = new SolidBrush(Color.White)) { g.FillPath(w, left); g.FillPath(w, right); }
            }
            using (Pen spine = new Pen(Theme.Primary, Math.Max(1f, S * 0.014f))) g.DrawLine(spine, BX(0.5f), BY(0.42f), BX(0.5f), BY(0.75f));
            using (Pen line = new Pen(Theme.Light, Math.Max(1f, S * 0.009f)))
                for (int i = 0; i < 3; i++)
                {
                    float yy = 0.46f + i * 0.08f;
                    g.DrawBezier(line, BX(0.23f), BY(yy - 0.005f), BX(0.30f), BY(yy - 0.03f), BX(0.38f), BY(yy - 0.03f), BX(0.45f), BY(yy + 0.015f));
                    g.DrawBezier(line, BX(0.77f), BY(yy - 0.005f), BX(0.70f), BY(yy - 0.03f), BX(0.62f), BY(yy - 0.03f), BX(0.55f), BY(yy + 0.015f));
                }
            PointF[] star = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double a = Math.PI / 5 * i - Math.PI / 2; float rad = (i % 2 == 0) ? 0.085f : 0.034f;
                star[i] = new PointF(X(0.5f + rad * (float)Math.Cos(a)), Y(0.285f + rad * (float)Math.Sin(a)));
            }
            using (SolidBrush sb = new SolidBrush(Color.White)) g.FillPolygon(sb, star);
            g.SmoothingMode = old;
        }

        public static Icon WindowIcon()
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("App.ico")) { if (s != null) return new Icon(s); }
            }
            catch { }
            return null;
        }
    }
}
