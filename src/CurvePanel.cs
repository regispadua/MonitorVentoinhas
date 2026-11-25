using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    /// <summary>Editor grafico da curva temperatura x velocidade, com pontos arrastaveis.</summary>
    public class CurvePanel : Control
    {
        public const float MinTemp = 25f;
        public const float MaxTemp = 95f;
        private const int PadLeft = 40;
        private const int PadRight = 10;
        private const int PadTop = 8;
        private const int PadBottom = 24;

        private List<CurvePoint> points;
        private CurvePoint dragging;
        private float? currentTemp;
        private float? currentSpeed;

        public event EventHandler CurveChanged;

        public CurvePanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, true);
            BackColor = Theme.BgCard;
            MinimumSize = new Size(220, 120);
            Cursor = Cursors.Hand;
        }

        public List<CurvePoint> Points
        {
            get { return points; }
            set { points = value; dragging = null; Invalidate(); }
        }

        public float? MarkerTemp
        {
            get { return currentTemp; }
            set { currentTemp = value; Invalidate(); }
        }

        public float? MarkerSpeed
        {
            get { return currentSpeed; }
            set { currentSpeed = value; Invalidate(); }
        }

        private Rectangle PlotArea
        {
            get
            {
                return new Rectangle(PadLeft, PadTop,
                    Math.Max(20, Width - PadLeft - PadRight),
                    Math.Max(20, Height - PadTop - PadBottom));
            }
        }

        private float XOfTemp(float t)
        {
            Rectangle r = PlotArea;
            float f = (t - MinTemp) / (MaxTemp - MinTemp);
            return r.Left + f * r.Width;
        }

        private float YOfSpeed(float s)
        {
            Rectangle r = PlotArea;
            float f = s / 100f;
            return r.Bottom - f * r.Height;
        }

        private float TempOfX(float x)
        {
            Rectangle r = PlotArea;
            float f = (x - r.Left) / (float)r.Width;
            return MinTemp + f * (MaxTemp - MinTemp);
        }

        private float SpeedOfY(float y)
        {
            Rectangle r = PlotArea;
            float f = (r.Bottom - y) / (float)r.Height;
            return f * 100f;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.BgCard);

            Rectangle plot = PlotArea;
            using (SolidBrush bg = new SolidBrush(Theme.PlotBg))
            {
                g.FillRectangle(bg, plot);
            }

            // faixa de risco
            using (SolidBrush risk = new SolidBrush(Color.FromArgb(24, 220, 38, 38)))
            {
                float xr = XOfTemp(85f);
                g.FillRectangle(risk, xr, plot.Top, plot.Right - xr, plot.Height);
            }

            using (Pen gridPen = new Pen(Theme.GridLine))
            using (Pen axisPen = new Pen(Theme.Border))
            {
                for (float t = 30f; t <= 90f; t += 10f)
                {
                    float x = XOfTemp(t);
                    g.DrawLine(gridPen, x, plot.Top, x, plot.Bottom);
                }
                for (float s = 20f; s <= 100f; s += 20f)
                {
                    float y = YOfSpeed(s);
                    g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                }
                g.DrawRectangle(axisPen, plot);
            }

            using (Font small = new Font("Segoe UI", 7.5f))
            using (SolidBrush text = new SolidBrush(Theme.ChartText))
            {
                for (float t = 30f; t <= 90f; t += 10f)
                {
                    string s = t.ToString("0") + "°";
                    SizeF sz = g.MeasureString(s, small);
                    g.DrawString(s, small, text, XOfTemp(t) - sz.Width / 2, plot.Bottom + 4);
                }
                for (float v = 0f; v <= 100f; v += 20f)
                {
                    string s = v.ToString("0") + "%";
                    SizeF sz = g.MeasureString(s, small);
                    g.DrawString(s, small, text, plot.Left - sz.Width - 6, YOfSpeed(v) - sz.Height / 2);
                }
                g.DrawString("temperatura do sensor (°C) →", small, text, plot.Left, Height - 14);

                // Legenda discreta no topo
                float legX = plot.Right - 280;
                float legY = plot.Top + 4;
                if (legX > plot.Left + 100)
                {
                    // Curva alvo (azul)
                    using (Pen pTarget = new Pen(Color.FromArgb(37, 99, 235), 2f))
                        g.DrawLine(pTarget, legX, legY + 6, legX + 16, legY + 6);
                    g.DrawString("Curva alvo", small, text, legX + 20, legY);

                    // Ponto atual (laranja)
                    using (Pen pCurrent = new Pen(Color.FromArgb(234, 88, 12), 1.6f))
                    {
                        pCurrent.DashStyle = DashStyle.Dash;
                        g.DrawLine(pCurrent, legX + 90, legY + 6, legX + 106, legY + 6);
                    }
                    g.DrawString("Atual", small, text, legX + 110, legY);

                    // Alerta termico
                    using (SolidBrush bWarn = new SolidBrush(Color.FromArgb(80, 220, 38, 38)))
                        g.FillRectangle(bWarn, legX + 150, legY + 2, 10, 10);
                    using (Pen pWarn = new Pen(Color.FromArgb(220, 38, 38), 1f))
                        g.DrawRectangle(pWarn, legX + 150, legY + 2, 10, 10);
                    g.DrawString("Zona térmica (>85°C)", small, text, legX + 164, legY);
                }
            }

            if (points != null && points.Count > 0)
            {
                PointF[] pts = new PointF[points.Count];
                for (int i = 0; i < points.Count; i++)
                {
                    pts[i] = new PointF(XOfTemp(points[i].Temp), YOfSpeed(points[i].Speed));
                }

                // area sob a curva
                if (pts.Length >= 2)
                {
                    GraphicsPath path = new GraphicsPath();
                    path.AddLine(pts[0].X, plot.Bottom, pts[0].X, pts[0].Y);
                    for (int i = 1; i < pts.Length; i++)
                    {
                        path.AddLine(pts[i - 1].X, pts[i - 1].Y, pts[i].X, pts[i].Y);
                    }
                    path.AddLine(pts[pts.Length - 1].X, pts[pts.Length - 1].Y, pts[pts.Length - 1].X, plot.Bottom);
                    path.CloseFigure();
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(26, 37, 99, 235)))
                    {
                        g.FillPath(fill, path);
                    }
                    path.Dispose();
                }

                using (Pen curve = new Pen(Color.FromArgb(37, 99, 235), 2.4f))
                {
                    curve.LineJoin = LineJoin.Round;
                    if (pts.Length >= 2) g.DrawLines(curve, pts);
                }

                foreach (PointF p in pts)
                {
                    using (SolidBrush pointBrush = new SolidBrush(Theme.BgCard))
                    {
                        g.FillEllipse(pointBrush, p.X - 5f, p.Y - 5f, 10f, 10f);
                    }
                    bool isDrag = dragging != null && Math.Abs(XOfTemp(dragging.Temp) - p.X) < 0.5f;
                    using (Pen border = new Pen(isDrag ? Color.FromArgb(234, 88, 12) : Color.FromArgb(37, 99, 235), 2f))
                    {
                        g.DrawEllipse(border, p.X - 5f, p.Y - 5f, 10f, 10f);
                    }
                }
            }

            if (currentTemp.HasValue)
            {
                float x = XOfTemp(Math.Max(MinTemp, Math.Min(MaxTemp, currentTemp.Value)));
                using (Pen marker = new Pen(Color.FromArgb(234, 88, 12), 1.6f))
                {
                    marker.DashStyle = DashStyle.Dash;
                    g.DrawLine(marker, x, plot.Top, x, plot.Bottom);
                }
                string label = currentTemp.Value.ToString("0") + "°C";
                if (currentSpeed.HasValue) label += " → " + currentSpeed.Value.ToString("0") + "%";
                using (Font f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(234, 88, 12)))
                {
                    SizeF sz = g.MeasureString(label, f);
                    float lx = Math.Min(x + 6, plot.Right - sz.Width - 2);
                    g.DrawString(label, f, b, lx, plot.Top + 20);
                }
            }

            // Badge flutuante ao arrastar ponto (Temperatura | % PWM)
            if (dragging != null)
            {
                float dx = XOfTemp(dragging.Temp);
                float dy = YOfSpeed(dragging.Speed);
                string tip = dragging.Temp.ToString("0") + "°C  ·  " + dragging.Speed.ToString("0") + "% PWM";
                using (Font tf = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                {
                    SizeF tsz = g.MeasureString(tip, tf);
                    RectangleF tr = new RectangleF(dx - tsz.Width / 2 - 6, dy - 26, tsz.Width + 12, 20);
                    if (tr.Left < plot.Left) tr.X = plot.Left;
                    if (tr.Right > plot.Right) tr.X = plot.Right - tr.Width;
                    if (tr.Top < plot.Top) tr.Y = dy + 10;
                    using (GraphicsPath tp = CardPanel.Rounded(Rectangle.Round(tr), 5))
                    {
                        using (SolidBrush tb = new SolidBrush(Color.FromArgb(230, 20, 23, 28))) g.FillPath(tb, tp);
                        using (Pen tpn = new Pen(Color.FromArgb(234, 88, 12), 1.2f)) g.DrawPath(tpn, tp);
                        using (SolidBrush ttext = new SolidBrush(Color.White))
                            g.DrawString(tip, tf, ttext, tr.Left + 6, tr.Top + 2);
                    }
                }
            }
        }

        private CurvePoint HitTest(Point location)
        {
            if (points == null) return null;
            CurvePoint best = null;
            float bestDist = 14f;
            foreach (CurvePoint p in points)
            {
                float dx = XOfTemp(p.Temp) - location.X;
                float dy = YOfSpeed(p.Speed) - location.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }
            return best;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (points == null) return;

            if (e.Button == MouseButtons.Left)
            {
                dragging = HitTest(e.Location);
                Invalidate();
            }
            else if (e.Button == MouseButtons.Right)
            {
                CurvePoint hit = HitTest(e.Location);
                if (hit != null && points.Count > 2)
                {
                    points.Remove(hit);
                    Normalize();
                    RaiseChanged();
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging == null || points == null) return;

            float t = TempOfX(e.X);
            float s = SpeedOfY(e.Y);
            t = Math.Max(MinTemp, Math.Min(MaxTemp, t));
            s = Math.Max(0f, Math.Min(100f, s));

            // Snap suave: 5 em 5% no PWM (1% se segurar Shift)
            if ((ModifierKeys & Keys.Shift) == 0)
            {
                s = (float)(Math.Round(s / 5.0) * 5.0);
            }
            dragging.Temp = (float)Math.Round(t);
            dragging.Speed = (float)Math.Round(s);
            Normalize();
            dragging.Temp = Math.Max(MinTemp, Math.Min(MaxTemp, dragging.Temp));
            RaiseChanged();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragging != null)
            {
                dragging = null;
                Invalidate();
                RaiseChanged();
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button != MouseButtons.Left || points == null || points.Count >= 12) return;
            Rectangle plot = PlotArea;
            if (!plot.Contains(e.Location)) return;
            float t = Math.Max(MinTemp, Math.Min(MaxTemp, TempOfX(e.X)));
            float s = Math.Max(0f, Math.Min(100f, SpeedOfY(e.Y)));
            points.Add(new CurvePoint((float)Math.Round(t), (float)Math.Round(s)));
            Normalize();
            RaiseChanged();
        }

        private void Normalize()
        {
            if (points == null) return;
            List<CurvePoint> sorted = new List<CurvePoint>(points);
            sorted.Sort(delegate(CurvePoint a, CurvePoint b) { return a.Temp.CompareTo(b.Temp); });
            points.Clear();
            points.AddRange(sorted);
            Invalidate();
        }

        /// <summary>Forca redesenho com as cores do tema atual.</summary>
        public void RefreshTheme()
        {
            BackColor = Theme.BgCard;
            Invalidate();
        }

        private void RaiseChanged()
        {
            Invalidate();
            if (CurveChanged != null) CurveChanged(this, EventArgs.Empty);
        }
    }
}

