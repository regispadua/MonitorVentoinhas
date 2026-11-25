using System;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace MonitorVentoinhas
{
    /// <summary>Tema claro/escuro centralizado. Troca em tempo de execucao.</summary>
    public static class Theme
    {
        public static bool Dark = false;

        // fundos
        public static Color BgForm       { get { return Dark ? Color.FromArgb(24, 26, 32) : Color.FromArgb(244, 246, 250); } }
        public static Color BgCard       { get { return Dark ? Color.FromArgb(36, 39, 46) : Color.White; } }
        public static Color BgInput     { get { return Dark ? Color.FromArgb(48, 52, 60) : Color.White; } }
        public static Color BgHeader    { get { return Dark ? Color.FromArgb(30, 33, 40) : Color.FromArgb(244, 246, 250); } }

        // texto
        public static Color TextPrimary   { get { return Dark ? Color.FromArgb(230, 233, 240) : Color.FromArgb(31, 41, 55); } }
        public static Color TextSecondary  { get { return Dark ? Color.FromArgb(150, 156, 170) : Color.FromArgb(110, 118, 132); } }
        public static Color TextMuted     { get { return Dark ? Color.FromArgb(110, 116, 130) : Color.FromArgb(150, 156, 170); } }

        // bordas
        public static Color Border       { get { return Dark ? Color.FromArgb(58, 62, 72) : Color.FromArgb(226, 231, 239); } }
        public static Color BorderLight  { get { return Dark ? Color.FromArgb(48, 52, 60) : Color.FromArgb(238, 241, 246); } }

        // acentos
        public static Color Accent       { get { return Color.FromArgb(37, 99, 235); } }
        public static Color AccentHover  { get { return Dark ? Color.FromArgb(59, 130, 246) : Color.FromArgb(29, 78, 216); } }
        public static Color AccentSoft   { get { return Dark ? Color.FromArgb(30, 58, 110) : Color.FromArgb(219, 234, 254); } }
        public static Color Good         { get { return Dark ? Color.FromArgb(34, 197, 94) : Color.FromArgb(21, 128, 61); } }
        public static Color Warn         { get { return Dark ? Color.FromArgb(251, 146, 60) : Color.FromArgb(180, 83, 9); } }
        public static Color Hot          { get { return Dark ? Color.FromArgb(248, 113, 113) : Color.FromArgb(185, 28, 28); } }
        public static Color GridLine     { get { return Dark ? Color.FromArgb(48, 52, 60) : Color.FromArgb(228, 232, 240); } }
        public static Color PlotBg       { get { return Dark ? Color.FromArgb(30, 33, 40) : Color.FromArgb(250, 251, 253); } }
        public static Color Shadow       { get { return Dark ? Color.FromArgb(60, 0, 0, 0) : Color.FromArgb(24, 15, 23, 42); } }
        public static Color HoverBg      { get { return Dark ? Color.FromArgb(58, 63, 73) : Color.FromArgb(239, 246, 255); } }

        // grafico
        public static Color ChartBg      { get { return Dark ? Color.FromArgb(30, 33, 40) : Color.White; } }
        public static Color ChartText    { get { return Dark ? Color.FromArgb(180, 186, 200) : Color.FromArgb(110, 118, 132); } }

        public static void ApplyToForm(Form form)
        {
            form.BackColor = BgForm;
            form.ForeColor = TextPrimary;
        }

        /// <summary>Aplica as cores atuais a um controle e a todos os seus filhos.</summary>
        public static void ApplyToControl(Control c)
        {
            if (c == null) return;

            if (c is CardPanel || c is SectionCard)
            {
                c.BackColor = BgCard;
                c.Invalidate();
            }
            else if (c is PillLabel)
            {
                c.BackColor = Color.Transparent;
                c.ForeColor = Color.White;
                c.Invalidate();
            }
            else if (c is SensorChart)
            {
                c.BackColor = BgCard;
                c.Invalidate();
            }
            else if (c is ModernButton)
            {
                ((ModernButton)c).ApplyThemeColors();
            }
            else if (c is ChannelNameLabel)
            {
                c.ForeColor = TextPrimary;
                c.Invalidate();
            }
            else if (c is SplitContainer)
            {
                c.BackColor = BgForm;
            }
            else if (c is CurvePanel)
            {
                CurvePanel cp = (CurvePanel)c;
                cp.BackColor = BgCard;
                cp.RefreshTheme();
            }
            else if (c is ComboBox)
            {
                ComboBox cb = (ComboBox)c;
                cb.BackColor = BgInput;
                cb.ForeColor = TextPrimary;
                cb.FlatStyle = FlatStyle.Flat;
                if (cb is DarkComboBox) ((DarkComboBox)cb).RefreshTheme();
            }
            else if (c is Button)
            {
                Button btn = (Button)c;
                btn.BackColor = BgInput;
                btn.ForeColor = TextPrimary;
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderColor = Border;
            }
            else if (c is NumericUpDown || c is TextBox)
            {
                c.BackColor = BgInput;
                c.ForeColor = TextPrimary;
            }
            else if (c is LinkLabel)
            {
                LinkLabel link = (LinkLabel)c;
                link.BackColor = Color.Transparent;
                link.LinkColor = Hot;
                link.ActiveLinkColor = Hot;
                link.VisitedLinkColor = Hot;
                link.ForeColor = Hot;
            }
            else if (c is Label || c is CheckBox)
            {
                c.ForeColor = TextPrimary;
                c.BackColor = Color.Transparent;
            }
            else if (c is GroupBox || c is TabPage || c is TabControl)
            {
                c.BackColor = BgCard;
                c.ForeColor = TextPrimary;
                if (c is TabControl) c.Invalidate();
            }
            else if (c is StatusStrip)
            {
                c.BackColor = BgHeader;
                c.ForeColor = TextPrimary;
                ApplyToStripItems(((ToolStrip)c).Items);
            }
            else if (c is ToolStrip)
            {
                c.BackColor = BgHeader;
                c.ForeColor = TextPrimary;
                ApplyToStripItems(((ToolStrip)c).Items);
            }
            else if (c is Chart)
            {
                Chart ch = (Chart)c;
                ch.BackColor = ChartBg;
                foreach (ChartArea a in ch.ChartAreas)
                {
                    a.BackColor = ChartBg;
                    a.AxisX.LabelStyle.ForeColor = ChartText;
                    a.AxisY.LabelStyle.ForeColor = ChartText;
                    a.AxisY2.LabelStyle.ForeColor = ChartText;
                    a.AxisX.MajorGrid.LineColor = GridLine;
                    a.AxisY.MajorGrid.LineColor = GridLine;
                    a.AxisY2.MajorGrid.LineColor = GridLine;
                    a.AxisX.LineColor = Border;
                    a.AxisY.LineColor = Border;
                    a.AxisY2.LineColor = Border;
                }
                foreach (Legend l in ch.Legends) l.ForeColor = ChartText;
            }
            else if (c is TreeView)
            {
                c.BackColor = BgCard;
                c.ForeColor = TextPrimary;
            }
            else if (c is DarkTrackBar)
            {
                c.BackColor = Color.Transparent;
                c.ForeColor = TextPrimary;
                c.Invalidate();
            }
            else if (c is Panel || c is FlowLayoutPanel || c is TableLayoutPanel)
            {
                c.BackColor = BgCard;
                c.ForeColor = TextPrimary;
            }
            else
            {
                c.BackColor = BgForm;
                c.ForeColor = TextPrimary;
            }

            foreach (Control child in c.Controls) ApplyToControl(child);
        }

        private static void ApplyToStripItems(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                item.ForeColor = TextPrimary;
                ToolStripMenuItem menu = item as ToolStripMenuItem;
                if (menu != null && menu.HasDropDownItems)
                    ApplyToStripItems(menu.DropDown.Items);
            }
        }
    }
}
