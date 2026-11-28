using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    public class CalibrationForm : Form
    {
        private readonly IList<FanChannel> channels;
        private readonly Action refreshSensors;
        private readonly ComboBox fanBox = new ComboBox();
        private readonly Button runBtn = new Button();
        private readonly Button stopBtn = new Button();
        private readonly TextBox resultBox = new TextBox();
        private volatile bool cancel;
        private Thread worker;

        public CalibrationForm(IList<FanChannel> channels, Action refreshSensors)
        {
            this.channels = channels;
            this.refreshSensors = refreshSensors;
            Text = "Calibração de ventoinha";
            Size = new Size(760, 520);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.BgForm; ForeColor = Theme.TextPrimary; Font = new Font("Segoe UI", 9f);

            Panel top = new Panel { Dock = DockStyle.Top, Height = 56 };
            top.Controls.Add(new Label { Text = "Ventoinha:", Location = new Point(10, 18), AutoSize = true });
            fanBox.Location = new Point(80, 14); fanBox.Width = 420; fanBox.DropDownStyle = ComboBoxStyle.DropDownList;
            foreach (FanChannel ch in channels) fanBox.Items.Add(ch.Title);
            if (fanBox.Items.Count > 0) fanBox.SelectedIndex = 0;
            runBtn.Text = "Calibrar"; runBtn.Location = new Point(520, 12); runBtn.Size = new Size(90, 28);
            stopBtn.Text = "Parar"; stopBtn.Location = new Point(620, 12); stopBtn.Size = new Size(80, 28); stopBtn.Enabled = false;
            runBtn.Click += delegate { Start(); }; stopBtn.Click += delegate { cancel = true; };
            foreach (Button b in new[] { runBtn, stopBtn }) { b.FlatStyle = FlatStyle.Flat; b.BackColor = Theme.BgCard; b.ForeColor = Theme.TextPrimary; }
            top.Controls.Add(fanBox); top.Controls.Add(runBtn); top.Controls.Add(stopBtn);

            resultBox.Dock = DockStyle.Fill; resultBox.Multiline = true; resultBox.ScrollBars = ScrollBars.Both; resultBox.ReadOnly = true;
            resultBox.BackColor = Theme.BgCard; resultBox.ForeColor = Theme.TextPrimary; resultBox.Font = new Font("Consolas", 9f);
            Controls.Add(resultBox); Controls.Add(top);
        }

        private void Start()
        {
            if (worker != null && worker.IsAlive) return;
            if (fanBox.SelectedIndex < 0) return;
            FanChannel ch = channels[fanBox.SelectedIndex];
            if (ch.Control == null) { MessageBox.Show(this, "Este canal não tem controle."); return; }
            if (MessageBox.Show(this, "A calibração vai alterar a velocidade da ventoinha por alguns minutos. Continuar?", "Calibração", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            cancel = false; runBtn.Enabled = false; stopBtn.Enabled = true; resultBox.Clear();
            worker = new Thread(delegate() { RunCalibration(ch); }); worker.IsBackground = true; worker.Start();
        }

        private void RunCalibration(FanChannel ch)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Calibração: " + ch.Title);
            sb.AppendLine("Início: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine();
            int[] steps = new int[] { 100, 80, 60, 40, 20, 0 };
            float minResponsive = 101;
            bool anyResponse = false;
            try
            {
                foreach (int pct in steps)
                {
                    if (cancel) break;
                    try { ch.Control.SetSoftware(pct); } catch { }
                    Thread.Sleep(5000);
                    if (refreshSensors != null) try { if (InvokeRequired) Invoke(refreshSensors); else refreshSensors(); } catch { }
                    float rpm = ch.Tach != null && ch.Tach.Value.HasValue ? ch.Tach.Value.Value : -1f;
                    bool responds = rpm > 0;
                    if (responds) { anyResponse = true; if (pct < minResponsive) minResponsive = pct; }
                    string line = "PWM " + pct.ToString().PadLeft(3) + "% -> RPM " + (rpm >= 0 ? rpm.ToString("0") : "n/d") + (responds ? " (responde)" : " (sem leitura/resposta)");
                    sb.AppendLine(line);
                    try { BeginInvoke((MethodInvoker)delegate { resultBox.AppendText(line + Environment.NewLine); }); } catch { }
                }
            }
            catch (Exception ex) { sb.AppendLine("Erro: " + ex.Message); }
            finally
            {
                try { ch.Control.SetDefault(); } catch { }
            }
            sb.AppendLine();
            if (!anyResponse) sb.AppendLine("Resultado: sem resposta de tacômetro/RPM detectada. A ventoinha pode não reportar RPM ou não ser controlável por este canal.");
            else sb.AppendLine("Resultado: menor PWM com resposta observada: " + minResponsive.ToString("0") + "%. Recomenda-se definir mínimo acima desse ponto se a ventoinha parar.");
            sb.AppendLine("Fim: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            string report = sb.ToString();
            try { BeginInvoke((MethodInvoker)delegate { resultBox.Text = report; runBtn.Enabled = true; stopBtn.Enabled = false; }); } catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e) { cancel = true; base.OnFormClosing(e); }
    }
}
