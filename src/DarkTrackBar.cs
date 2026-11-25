using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    /// <summary>
    /// Deslizante desenhado pelo aplicativo. Substitui o TrackBar nativo, que insiste
    /// em pintar quadros claros (thumbnail e marcas) mesmo no tema escuro.
    /// </summary>
    public class DarkTrackBar : Control
    {
        private int minimum;
        private int maximum = 100;
        private int current;
        private bool dragging;

        public event EventHandler Scroll;

        public DarkTrackBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = true;
        }

        public int Minimum
        {
            get { return minimum; }
            set
            {
                minimum = value;
                if (current < minimum) current = minimum;
                if (current > maximum) current = maximum;
                Invalidate();
            }
        }

        public int Maximum
        {
            get { return maximum; }
            set
            {
                maximum = Math.Max(minimum + 1, value);
                if (current < minimum) current = minimum;
                if (current > maximum) current = maximum;
                Invalidate();
            }
        }

        public int Value
        {
            get { return current; }
            set
            {
                int v = Math.Max(minimum, Math.Min(maximum, value));
                if (v == current) return;
                current = v;
                Invalidate();
                if (Scroll != null) Scroll(this, EventArgs.Empty);
            }
        }

        public int SmallChange { get; set; }
        public int LargeChange { get; set; }

        private int LeftEdge { get { return 11; } }
        private int RightEdge { get { return Math.Max(LeftEdge + 2, Width - 11); } }

        private int Position
        {
            get
            {
                int span = maximum - minimum;
                if (span <= 0) return LeftEdge;
                return LeftEdge + (int)Math.Round((current - minimum) * (double)(RightEdge - LeftEdge) / span);
            }
        }

        private int ValueAtX(int x)
        {
            int width = RightEdge - LeftEdge;
            if (width <= 0) return minimum;
            double ratio = (x - LeftEdge) / (double)width;
            ratio = Math.Max(0.0, Math.Min(1.0, ratio));
            return minimum + (int)Math.Round(ratio * (maximum - minimum));
        }

        private void ChangeValue(int delta)
        {
            Value = Math.Max(minimum, Math.Min(maximum, current + delta));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(LeftEdge, Height / 2 - 3, RightEdge - LeftEdge, 6);
            Color rail = Enabled ? Theme.BgInput : Theme.BorderLight;
            Color fill = Enabled ? Theme.Accent : Theme.TextMuted;

            using (GraphicsPath path = CardPanel.Rounded(track, 3))
            {
                using (SolidBrush b = new SolidBrush(rail)) g.FillPath(b, path);
                using (Pen p = new Pen(Theme.Border)) g.DrawPath(p, path);
            }

            int pos = Position;
            if (pos > LeftEdge)
            {
                Rectangle done = new Rectangle(LeftEdge, track.Y, pos - LeftEdge, track.Height);
                using (GraphicsPath path = CardPanel.Rounded(done, 3))
                using (SolidBrush b = new SolidBrush(fill))
                    g.FillPath(b, path);
            }

            Rectangle thumb = new Rectangle(pos - 8, Height / 2 - 8, 16, 16);
            using (SolidBrush b = new SolidBrush(fill)) g.FillEllipse(b, thumb);
            using (Pen p = new Pen(Theme.BgCard, 2)) g.DrawEllipse(p, thumb);
            if (Focused && Enabled)
            {
                Rectangle ring = new Rectangle(thumb.Left - 2, thumb.Top - 2, thumb.Width + 4, thumb.Height + 4);
                using (Pen p = new Pen(Theme.Accent, 1)) g.DrawEllipse(p, ring);
            }
            base.OnPaint(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (!Enabled) return;
            base.OnMouseDown(e);
            Focus();
            dragging = true;
            Capture = true;
            Value = ValueAtX(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging && Enabled) Value = ValueAtX(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
            Capture = false;
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            int step = (e.Modifiers & Keys.Shift) != 0 ? Math.Max(1, LargeChange) : Math.Max(1, SmallChange);
            switch (e.KeyCode)
            {
                case Keys.Left:
                case Keys.Down: ChangeValue(-step); break;
                case Keys.Right:
                case Keys.Up: ChangeValue(step); break;
                case Keys.PageDown: ChangeValue(-Math.Max(1, LargeChange)); break;
                case Keys.PageUp: ChangeValue(Math.Max(1, LargeChange)); break;
                case Keys.Home: Value = minimum; break;
                case Keys.End: Value = maximum; break;
                default: base.OnKeyDown(e); return;
            }
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }
    }
}
