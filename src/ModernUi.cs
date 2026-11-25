using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    /// <summary>Cartao com cantos arredondados e sombra suave.</summary>
    public class CardPanel : Panel
    {
        private int radius = 10;
        private bool leftAccent;
        private Color accentColor = Theme.Accent;

        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.BgCard;
        }

        public int Radius
        {
            get { return radius; }
            set { radius = Math.Max(0, value); Invalidate(); }
        }

        public bool LeftAccent
        {
            get { return leftAccent; }
            set { leftAccent = value; Invalidate(); }
        }

        public Color AccentColor
        {
            get { return accentColor; }
            set { accentColor = value; Invalidate(); }
        }

        public static GraphicsPath Rounded(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = Math.Max(2, radius * 2);
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);

            using (GraphicsPath shadowPath = Rounded(new Rectangle(0, 2, Width - 1, Height - 1), radius))
            using (SolidBrush sh = new SolidBrush(Theme.Shadow))
                g.FillPath(sh, shadowPath);

            using (GraphicsPath path = Rounded(r, radius))
            {
                using (SolidBrush b = new SolidBrush(BackColor)) g.FillPath(b, path);
                using (Pen p = new Pen(Theme.Border)) g.DrawPath(p, path);
            }

            if (leftAccent)
            {
                using (SolidBrush a = new SolidBrush(accentColor))
                    g.FillRectangle(a, 0, radius, 3, Math.Max(4, Height - radius * 2));
            }
            base.OnPaint(e);
        }
    }

    /// <summary>Etiqueta em pastilha para estados (monitorando, alerta, somente leitura).</summary>
    public class PillLabel : Label
    {
        private Color pillColor = Theme.Good;

        public PillLabel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            AutoSize = false;
            TextAlign = ContentAlignment.MiddleCenter;
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 8f, FontStyle.Bold);
        }

        public Color PillColor
        {
            get { return pillColor; }
            set { pillColor = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = CardPanel.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), Height / 2))
            using (SolidBrush b = new SolidBrush(pillColor))
                g.FillPath(b, p);
            using (SolidBrush t = new SolidBrush(ForeColor))
                g.DrawString(Text, Font, t, new RectangleF(0, 0, Width, Height),
                    new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
        }
    }

    /// <summary>Botao com realce no mouse e estilo primario opcional.</summary>
    public class ModernButton : Button
    {
        private bool primary;

        public ModernButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 1;
            Font = new Font("Segoe UI", 9f);
            Height = 28;
            MouseEnter += delegate { if (Enabled) BackColor = primary ? Theme.AccentHover : Theme.HoverBg; };
            MouseLeave += delegate { ApplyThemeColors(); };
        }

        public bool Primary
        {
            get { return primary; }
            set { primary = value; ApplyThemeColors(); }
        }

        public void ApplyThemeColors()
        {
            if (!Enabled) return;
            BackColor = primary ? Theme.Accent : Theme.BgInput;
            ForeColor = primary ? Color.White : Theme.TextPrimary;
            FlatAppearance.BorderColor = primary ? Theme.Accent : Theme.Border;
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            ApplyThemeColors();
        }
    }

    /// <summary>Nome da ventoinha com um ponto indicador do modo atual.</summary>
    public class ChannelNameLabel : Label
    {
        private Color dotColor = Theme.Accent;

        public ChannelNameLabel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            AutoSize = false;
            TextAlign = ContentAlignment.MiddleLeft;
            Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            ForeColor = Theme.TextPrimary;
        }

        public Color DotColor
        {
            get { return dotColor; }
            set { dotColor = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = CardPanel.Rounded(new Rectangle(0, 3, Width - 1, Height - 7), 8))
            using (SolidBrush b = new SolidBrush(Theme.BgInput))
                g.FillPath(b, p);
            using (SolidBrush d = new SolidBrush(dotColor))
                g.FillEllipse(d, 10, Height / 2 - 4, 8, 8);
            using (SolidBrush t = new SolidBrush(ForeColor))
                g.DrawString(Text, Font, t, 25, Height / 2 - g.MeasureString(Text, Font).Height / 2);
        }
    }

    /// <summary>Container em estilo Card moderno com titulo, subtitulo e bordas arredondadas.</summary>
    public class SectionCard : Panel
    {
        private readonly Label titleLabel = new Label();
        private readonly Label subtitleLabel = new Label();
        private readonly Label statsLabel = new Label();
        private readonly Panel contentPanel = new Panel();
        private readonly Panel headerPanel = new Panel();

        public SectionCard(string title, string subtitle)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.BgCard;
            Padding = new Padding(12, 10, 12, 10);

            headerPanel.Dock = DockStyle.Top;
            headerPanel.Height = 38;
            headerPanel.BackColor = Color.Transparent;

            titleLabel.Text = title;
            titleLabel.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            titleLabel.ForeColor = Theme.TextPrimary;
            titleLabel.AutoSize = true;
            titleLabel.Location = new Point(4, 2);

            subtitleLabel.Text = subtitle;
            subtitleLabel.Font = new Font("Segoe UI", 8f);
            subtitleLabel.ForeColor = Theme.TextSecondary;
            subtitleLabel.AutoSize = true;
            subtitleLabel.Location = new Point(4, 22);

            statsLabel.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            statsLabel.ForeColor = Theme.Accent;
            statsLabel.AutoSize = false;
            statsLabel.Dock = DockStyle.Right;
            statsLabel.Width = 420;
            statsLabel.TextAlign = ContentAlignment.MiddleRight;
            statsLabel.Text = "";

            headerPanel.Controls.Add(statsLabel);
            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(subtitleLabel);

            contentPanel.Dock = DockStyle.Fill;
            contentPanel.BackColor = Color.Transparent;

            Controls.Add(contentPanel);
            Controls.Add(headerPanel);
        }

        public string Title
        {
            get { return titleLabel.Text; }
            set { titleLabel.Text = value; }
        }

        public string Subtitle
        {
            get { return subtitleLabel.Text; }
            set { subtitleLabel.Text = value; }
        }

        public string StatsText
        {
            get { return statsLabel.Text; }
            set { statsLabel.Text = value; }
        }

        public Panel Content { get { return contentPanel; } }
        public Panel CardHeader { get { return headerPanel; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);

            using (GraphicsPath path = CardPanel.Rounded(r, 11))
            {
                using (SolidBrush b = new SolidBrush(BackColor)) g.FillPath(b, path);
                using (Pen p = new Pen(Theme.Border)) g.DrawPath(p, path);
            }
            base.OnPaint(e);
        }
    }
}
