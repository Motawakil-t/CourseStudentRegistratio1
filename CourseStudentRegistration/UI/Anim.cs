using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CourseStudentRegistration.UI
{
    /// <summary>One animated number. All tweens share a single 16 ms timer which stops when nothing moves, so the cost is near zero when idle.</summary>
    public class Tween
    {
        public float Value;
        public Action Changed;
        public Action Completed;
        public Func<float, float> Ease = Anim.OutCubic;
        private float _from, _to; private long _start; private int _dur, _delay;

        public Tween(float initial) { Value = initial; _to = initial; }
        public bool Running { get; private set; }

        public void To(float target, int ms) { To(target, ms, 0); }
        public void To(float target, int ms, int delayMs)
        {
            _from = Value; _to = target; _dur = Math.Max(1, ms); _delay = delayMs + Anim.StartDelay; _start = Anim.Now; Running = true;
            Anim.Add(this);
        }
        public void Jump(float v) { Value = v; _to = v; Running = false; if (Changed != null) Changed(); }
        public void Cancel()
        {
            Running = false;
            Anim.Remove(this);
        }
        public float Target { get { return _to; } }

        internal bool Step(long now)
        {
            long el = now - _start - _delay;
            if (el < 0) return true;
            float t = Math.Min(1f, el / (float)_dur);
            Value = _from + (_to - _from) * Ease(t);
            if (Changed != null) Changed();
            if (t >= 1f) { Running = false; if (Completed != null) Completed(); return false; }
            return true;
        }
    }

    public static class Anim
    {
        private static readonly Timer Timer = new Timer { Interval = 15 };
        private static readonly List<Tween> Active = new List<Tween>();
        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        public static long Now { get { return Clock.ElapsedMilliseconds; } }
        /// <summary>While a page is being filled, its animations wait this long (until the page transition has finished).</summary>
        public static int StartDelay;

        static Anim() { Timer.Tick += Tick; }

        public static float OutCubic(float t) { float u = 1 - t; return 1 - u * u * u * u * u; }   // strong ease-out (quint), the default for everything that enters
        public static float OutQuad(float t) { return 1 - (1 - t) * (1 - t); }
        public static float InOut(float t) { return t < 0.5f ? 2 * t * t : 1 - (float)Math.Pow(-2 * t + 2, 2) / 2; }
        public static float Linear(float t) { return t; }

        internal static void Add(Tween t)
        {
            if (!Active.Contains(t)) Active.Add(t);
            if (!Timer.Enabled) Timer.Start();
        }

        internal static void Remove(Tween t)
        {
            Active.Remove(t);
            if (Active.Count == 0 && Timer.Enabled) Timer.Stop();
        }

        private static void Tick(object s, EventArgs e)
        {
            long now = Now;
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                Tween current = Active[i];
                bool keep = true;
                try { keep = current.Step(now); } catch { keep = false; }
                // A completion callback may dispose its owner and cancel this tween,
                // removing it from Active while Step is still on the stack.
                if (!keep) Active.Remove(current);
            }
            if (Active.Count == 0) Timer.Stop();
        }

        public static Color Lerp(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
    }

    public static class Native
    {
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string appName, string idList);

        /// <summary>Thin modern scroll bars (Windows 10 look) instead of the old grey ones.</summary>
        public static void ModernScrollbars(Control c)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return;
            EventHandler apply = delegate { try { SetWindowTheme(c.Handle, "Explorer", null); } catch { } };
            if (c.IsHandleCreated) apply(c, EventArgs.Empty);
            c.HandleCreated += apply;
        }
    }

    /// <summary>Eased wheel scrolling for panels and grids.</summary>
    public class SmoothScroller
    {
        private readonly Tween _tw = new Tween(0);
        private float _target;
        private readonly Func<float> _current;
        private readonly Func<float> _max;
        private readonly Action<float> _apply;
        private readonly float _step;

        public SmoothScroller(Func<float> current, Func<float> max, Action<float> apply, float stepPerNotch)
        {
            _current = current; _max = max; _apply = apply; _step = stepPerNotch;
            _tw.Ease = Anim.OutCubic;
            _tw.Changed = delegate { _apply(_tw.Value); };
        }

        /// <summary>Returns true when the wheel was used (so the default jump must be skipped).</summary>
        public bool Wheel(int delta)
        {
            float max = _max();
            if (max <= 0) return false;
            float baseV = _tw.Running ? _target : _current();
            _target = Math.Max(0, Math.Min(max, baseV - delta / 120f * _step));
            _tw.Jump(_current());
            _tw.To(_target, 280);
            return true;
        }
    }

    public class SmoothGrid : DataGridView
    {
        private readonly SmoothScroller _sc;
        private readonly Tween _reveal = new Tween(1);

        /// <summary>Rows fade in one after the other (quick, never blocks clicking).</summary>
        public void Replay()
        {
            _reveal.Jump(0);
            _reveal.Ease = Anim.Linear;
            _reveal.To(1f, 280 + Math.Min(RowCount, 10) * 40);
        }

        /// <summary>0..1 progress of one row's fade-in.</summary>
        public float RowReveal(int row)
        {
            if (_reveal.Value >= 0.999f) return 1f;
            int n = Math.Min(Math.Max(RowCount, 1), 10);
            float p = _reveal.Value * (n + 2.5f) - Math.Min(row, 9) * 0.9f;
            return Anim.OutCubic(Math.Max(0f, Math.Min(1f, p)));
        }

        public SmoothGrid()
        {
            DoubleBuffered = true;
            _reveal.Changed = delegate { Invalidate(); };
            _sc = new SmoothScroller(
                delegate { return FirstDisplayedScrollingRowIndex < 0 ? 0 : FirstDisplayedScrollingRowIndex; },
                delegate { return Math.Max(0, RowCount - DisplayedRowCount(false)); },
                delegate (float v) { int i = (int)Math.Round(v); if (i >= 0 && i < RowCount && i != FirstDisplayedScrollingRowIndex) { try { FirstDisplayedScrollingRowIndex = i; } catch { } } },
                3f);
            Native.ModernScrollbars(this);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            HandledMouseEventArgs h = e as HandledMouseEventArgs;
            if (RowCount > 0 && _sc.Wheel(e.Delta)) { if (h != null) h.Handled = true; return; }
            base.OnMouseWheel(e);
        }
    }

    public class SmoothFlow : FlowLayoutPanel
    {
        private readonly SmoothScroller _sc;
        public SmoothFlow()
        {
            DoubleBuffered = true;
            _sc = new SmoothScroller(
                delegate { return -AutoScrollPosition.Y; },
                delegate { return Math.Max(0, DisplayRectangle.Height - ClientSize.Height); },
                delegate (float v) { AutoScrollPosition = new Point(-AutoScrollPosition.X, (int)v); },
                90f);
            Native.ModernScrollbars(this);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            HandledMouseEventArgs h = e as HandledMouseEventArgs;
            if (_sc.Wheel(e.Delta)) { if (h != null) h.Handled = true; return; }
            base.OnMouseWheel(e);
        }
    }
}
