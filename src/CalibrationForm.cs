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
            Text = "Calibração avançada de ventoinha";
            Size = new Size(780, 560);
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
            if (MessageBox.Show(this, "A calibração vai alterar a velocidade da ventoinha (subida e descida) por alguns minutos. Continuar?", "Calibração", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            cancel = false; runBtn.Enabled = false; stopBtn.Enabled = true; resultBox.Clear();
            worker = new Thread(delegate() { RunCalibration(ch); }); worker.IsBackground = true; worker.Start();
        }

        private void RunCalibration(FanChannel ch)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Calibração avançada: " + ch.Title);
            sb.AppendLine("Início: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine();
            int[] up = new int[] { 20, 30, 40, 50, 60, 80, 100 };
            int[] down = new int[] { 80, 60, 50, 40, 30, 20 };
            Dictionary<int, float> upRpm = new Dictionary<int, float>();
            Dictionary<int, float> downRpm = new Dictionary<int, float>();
            try
            {
                sb.AppendLine("Subida:");
                AppendLine(sb, "Subida:");
                foreach (int pct in up)
                {
                    if (cancel) break;
                    float rpm = Measure(ch, pct);
                    upRpm[pct] = rpm;
                    AppendLine(sb, "  PWM " + pct.ToString().PadLeft(3) + "% -> " + FmtRpm(rpm));
                }
                sb.AppendLine("Descida:");
                AppendLine(sb, "Descida:");
                foreach (int pct in down)
                {
                    if (cancel) break;
                    float rpm = Measure(ch, pct);
                    downRpm[pct] = rpm;
                    AppendLine(sb, "  PWM " + pct.ToString().PadLeft(3) + "% -> " + FmtRpm(rpm));
                }
            }
            catch (Exception ex) { sb.AppendLine("Erro: " + ex.Message); }
            finally { try { ch.Control.SetDefault(); } catch { } }

            sb.AppendLine();
            sb.AppendLine("Análise:");
            float minResponsive = 101;
            foreach (var kv in upRpm) if (kv.Value > 0 && kv.Key < minResponsive) minResponsive = kv.Key;
            if (minResponsive > 100) sb.AppendLine("- Sem resposta de tacômetro detectada. Pode ser ventoinha sem sensor RPM ou canal sem controle efetivo.");
            else sb.AppendLine("- Menor PWM com resposta (subida): " + minResponsive.ToString("0") + "%. Sugestão: MinPct >= " + Math.Max(0, minResponsive).ToString("0") + "%.");

            float maxHyst = 0; int hystAt = -1;
            foreach (var kv in upRpm)
            {
                float d;
                if (!downRpm.TryGetValue(kv.Key, out d)) continue;
                if (kv.Value < 0 || d < 0) continue;
                float diff = Math.Abs(d - kv.Value);
                if (diff > maxHyst) { maxHyst = diff; hystAt = kv.Key; }
            }
            if (hystAt >= 0) sb.AppendLine("- Histerese máxima observada: " + maxHyst.ToString("0") + " RPM em " + hystAt + "% (diferença subida/descida).");
            else sb.AppendLine("- Histerese: dados insuficientes.");

            sb.AppendLine("- Curva PWM↔RPM (subida):");
            foreach (int pct in up) { float r; if (upRpm.TryGetValue(pct, out r)) sb.AppendLine("  " + pct + "% => " + FmtRpm(r)); }
            sb.AppendLine();
            sb.AppendLine("Fim: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            string report = sb.ToString();
            try { BeginInvoke((MethodInvoker)delegate { resultBox.Text = report; runBtn.Enabled = true; stopBtn.Enabled = false; }); } catch { }
        }

        private float Measure(FanChannel ch, int pct)
        {
            try { ch.Control.SetSoftware(pct); } catch { }
            Thread.Sleep(5000);
            if (refreshSensors != null) try { if (InvokeRequired) Invoke(refreshSensors); else refreshSensors(); } catch { }
            return ch.Tach != null && ch.Tach.Value.HasValue ? ch.Tach.Value.Value : -1f;
        }

        private string FmtRpm(float rpm) { return rpm >= 0 ? rpm.ToString("0") + " RPM" : "n/d"; }
        private void AppendLine(StringBuilder sb, string line) { try { BeginInvoke((MethodInvoker)delegate { resultBox.AppendText(line + Environment.NewLine); }); } catch { } }
        protected override void OnFormClosing(FormClosingEventArgs e) { cancel = true; base.OnFormClosing(e); }
    }
}
