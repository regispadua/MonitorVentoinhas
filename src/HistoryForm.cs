using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace MonitorVentoinhas
{
    public class HistoryForm : Form
    {
        private readonly AppSettings settings;
        private readonly ComboBox daysBox = new ComboBox();
        private readonly Chart chart = new Chart();

        public HistoryForm(AppSettings settings)
        {
            this.settings = settings;
            Text = "Histórico longo";
            Size = new Size(900, 520);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.BgForm; ForeColor = Theme.TextPrimary;

            Panel top = new Panel { Dock = DockStyle.Top, Height = 40 };
            top.Controls.Add(new Label { Text = "Período:", Location = new Point(10, 12), AutoSize = true });
            daysBox.Location = new Point(70, 8); daysBox.Width = 120; daysBox.DropDownStyle = ComboBoxStyle.DropDownList;
            daysBox.Items.Add("1 dia"); daysBox.Items.Add("7 dias"); daysBox.Items.Add("30 dias");
            daysBox.SelectedIndex = 1;
            daysBox.SelectedIndexChanged += delegate { LoadData(); };
            Button refresh = new Button { Text = "Atualizar", Location = new Point(200, 7), Width = 90 };
            refresh.FlatStyle = FlatStyle.Flat; refresh.Click += delegate { LoadData(); };
            CheckBox enable = new CheckBox { Text = "Ativar histórico", Location = new Point(310, 10), AutoSize = true, Checked = settings.HistoryEnabled };
            enable.CheckedChanged += delegate { settings.HistoryEnabled = enable.Checked; settings.Save(); };
            top.Controls.Add(daysBox); top.Controls.Add(refresh); top.Controls.Add(enable);

            chart.Dock = DockStyle.Fill; chart.BackColor = Theme.BgCard;
            ChartArea area = new ChartArea("main");
            area.BackColor = Theme.BgCard;
            area.AxisX.LabelStyle.ForeColor = Theme.TextSecondary;
            area.AxisY.LabelStyle.ForeColor = Theme.TextSecondary;
            area.AxisX.MajorGrid.LineColor = Theme.GridLine;
            area.AxisY.MajorGrid.LineColor = Theme.GridLine;
            area.AxisX.LineColor = Theme.Border; area.AxisY.LineColor = Theme.Border;
            chart.ChartAreas.Add(area);
            chart.Legends.Add(new Legend { ForeColor = Theme.TextPrimary, BackColor = Theme.BgCard });
            AddSeries("CPU °C", Color.OrangeRed);
            AddSeries("GPU °C", Color.DodgerBlue);
            AddSeries("Fan RPM", Color.MediumSeaGreen, true);

            Controls.Add(chart); Controls.Add(top);
            LoadData();
        }

        private void AddSeries(string name, Color color, bool y2 = false)
        {
            Series s = new Series(name);
            s.ChartType = SeriesChartType.Line;
            s.Color = color; s.BorderWidth = 2; s.XValueType = ChartValueType.DateTime;
            if (y2) { s.YAxisType = AxisType.Secondary; chart.ChartAreas[0].AxisY2.Enabled = AxisEnabled.True; chart.ChartAreas[0].AxisY2.LabelStyle.ForeColor = Theme.TextSecondary; }
            chart.Series.Add(s);
        }

        private void LoadData()
        {
            int days = daysBox.SelectedIndex == 0 ? 1 : daysBox.SelectedIndex == 1 ? 7 : 30;
            List<HistorySample> samples = HistoryStore.LoadDays(days);
            foreach (Series s in chart.Series) s.Points.Clear();
            int step = Math.Max(1, samples.Count / 2000);
            for (int i = 0; i < samples.Count; i += step)
            {
                HistorySample sm = samples[i];
                chart.Series["CPU °C"].Points.AddXY(sm.Time, sm.Cpu);
                chart.Series["GPU °C"].Points.AddXY(sm.Time, sm.Gpu);
                chart.Series["Fan RPM"].Points.AddXY(sm.Time, sm.Rpm);
            }
            if (samples.Count == 0)
                Text = "Histórico longo - sem dados (ative o histórico e aguarde coletas)";
            else
                Text = "Histórico longo - " + samples.Count + " amostras";
        }
    }
}
