using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    /// <summary>Historico do sensor selecionado na arvore.</summary>
    public class SensorChart : Control
    {
        private readonly List<double> values = new List<double>();
        private string unit = "";
        private string title = "Selecione um sensor";
        private double? alertLimit;

        public SensorChart()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.BgCard;
            MinimumSize = new Size(220, 140);
        }

        public string Unit
        {
            get { return unit; }
            set { unit = value ?? ""; Invalidate(); }
        }

        public string Title
        {
            get { return title; }
            set { title = value ?? ""; Invalidate(); }
        }

        public double? AlertLimit
        {
            get { return alertLimit; }
            set { alertLimit = value; Invalidate(); }
        }

        public void Clear()
        {
            values.Clear();
            Invalidate();
        }

        public void Add(double value)
        {
            values.Add(value);
            while (values.Count > 300) values.RemoveAt(0);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            Rectangle plot = new Rectangle(50, 44, Math.Max(20, Width - 66), Math.Max(20, Height - 78));
            using (SolidBrush bg = new SolidBrush(Theme.PlotBg)) g.FillRectangle(bg, plot);

            double min = 0, max = 1, current = 0;
            if (values.Count > 0)
            {
                min = values[0]; max = values[0]; current = values[values.Count - 1];
                foreach (double v in values) { if (v < min) min = v; if (v > max) max = v; }
                if (alertLimit.HasValue && alertLimit.Value > max) max = alertLimit.Value;
                double pad = Math.Max(0.5, (max - min) * 0.12);
                min -= pad; max += pad;
            }

            using (Pen grid = new Pen(Theme.GridLine))
            using (Pen border = new Pen(Theme.Border))
            using (Font small = new Font("Segoe UI", 7.5f))
            using (SolidBrush text = new SolidBrush(Theme.ChartText))
            {
                for (int i = 0; i <= 4; i++)
                {
                    float y = plot.Top + plot.Height * i / 4f;
                    g.DrawLine(grid, plot.Left, y, plot.Right, y);
                    double v = max - (max - min) * i / 4.0;
                    g.DrawString(v.ToString("0.#"), small, text, 4, y - 6);
                }
                g.DrawRectangle(border, plot);

                using (Font f = new Font("Segoe UI", 10f, FontStyle.Bold))
                using (SolidBrush t = new SolidBrush(Theme.TextPrimary))
                    g.DrawString(title, f, t, 10, 8);

                if (values.Count > 0)
                {
                    using (Font big = new Font("Segoe UI", 18f, FontStyle.Bold))
                    using (SolidBrush b = new SolidBrush(Theme.Accent))
                        g.DrawString(current.ToString("0.#") + " " + unit, big, b, Width - 130, 6);
                }
                else
                {
                    g.DrawString("Clique em um sensor na árvore para ver o histórico.", small, text, 10, plot.Top + 12);
                }
            }

            if (alertLimit.HasValue && values.Count > 0 && alertLimit.Value >= min && alertLimit.Value <= max)
            {
                float y = plot.Bottom - (float)((alertLimit.Value - min) / (max - min)) * plot.Height;
                using (Pen p = new Pen(Theme.Hot, 1.5f) { DashStyle = DashStyle.Dash })
                    g.DrawLine(p, plot.Left, y, plot.Right, y);
                using (Font f = new Font("Segoe UI", 7f))
                using (SolidBrush b = new SolidBrush(Theme.Hot))
                    g.DrawString("alerta " + alertLimit.Value.ToString("0.#"), f, b, plot.Left + 4, y - 12);
            }

            if (values.Count < 2) return;

            PointF[] pts = new PointF[values.Count];
            for (int i = 0; i < values.Count; i++)
            {
                float x = plot.Left + (float)i / (values.Count - 1) * plot.Width;
                float y = plot.Bottom - (float)((values[i] - min) / (max - min)) * plot.Height;
                pts[i] = new PointF(x, y);
            }

            using (GraphicsPath area = new GraphicsPath())
            {
                area.AddLine(pts[0].X, plot.Bottom, pts[0].X, pts[0].Y);
                for (int i = 1; i < pts.Length; i++) area.AddLine(pts[i - 1].X, pts[i - 1].Y, pts[i].X, pts[i].Y);
                area.AddLine(pts[pts.Length - 1].X, pts[pts.Length - 1].Y, pts[pts.Length - 1].X, plot.Bottom);
                area.CloseFigure();
                using (SolidBrush b = new SolidBrush(Color.FromArgb(28, Theme.Accent.R, Theme.Accent.G, Theme.Accent.B)))
                    g.FillPath(b, area);
            }
            using (Pen p = new Pen(Theme.Accent, 2f)) g.DrawLines(p, pts);
            using (SolidBrush b = new SolidBrush(Theme.Accent))
                g.FillEllipse(b, pts[pts.Length - 1].X - 3, pts[pts.Length - 1].Y - 3, 6, 6);
        }
    }
}
