using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    public class DiagnosticsForm : Form
    {
        private readonly SensorHost sensors;
        private readonly Action refreshSensors;
        private readonly AppSettings settings;
        private readonly CheckedListBox tests = new CheckedListBox();
        private readonly NumericUpDown durationBox = new NumericUpDown();
        private readonly NumericUpDown cpuLimitBox = new NumericUpDown();
        private readonly NumericUpDown gpuLimitBox = new NumericUpDown();
        private readonly Button runBtn = new Button();
        private readonly Button stopBtn = new Button();
        private readonly ProgressBar progress = new ProgressBar();
        private readonly Label statusLabel = new Label();
        private readonly TextBox resultBox = new TextBox();
        private volatile bool cancel;
        private Thread worker;

        public DiagnosticsForm(SensorHost sensors, Action refreshSensors, AppSettings settings = null)
        {
            this.sensors = sensors;
            this.refreshSensors = refreshSensors;
            this.settings = settings;
            Text = "Diagnóstico e Stress Test";
            Size = new Size(860, 680);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.BgForm;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Segoe UI", 9f);

            Label intro = new Label();
            intro.Text = "Selecione os testes, duração e limites. O teste pode elevar temperatura e ruído; feche apps pesados antes de iniciar.";
            intro.Dock = DockStyle.Top;
            intro.Height = 36;
            intro.Padding = new Padding(10, 8, 10, 0);

            Panel top = new Panel { Dock = DockStyle.Top, Height = 150, Padding = new Padding(10) };
            tests.Items.Add("CPU - stress de carga", true);
            tests.Items.Add("Memória RAM - padrões", true);
            tests.Items.Add("Armazenamento - SMART/leitura", true);
            tests.Items.Add("GPU - monitoramento sob carga", true);
            tests.Items.Add("GPU - comando externo (se configurado)", false);
            tests.Location = new Point(10, 10); tests.Size = new Size(320, 110); tests.BackColor = Theme.BgCard; tests.ForeColor = Theme.TextPrimary;

            int lx = 350;
            top.Controls.Add(MakeLabel("Duração (segundos)", lx, 12));
            durationBox.Location = new Point(lx, 32); durationBox.Minimum = 30; durationBox.Maximum = 1800; durationBox.Value = 120; durationBox.Width = 100;
            top.Controls.Add(MakeLabel("Limite CPU (°C)", lx + 140, 12));
            cpuLimitBox.Location = new Point(lx + 140, 32); cpuLimitBox.Minimum = 60; cpuLimitBox.Maximum = 105; cpuLimitBox.Value = 95; cpuLimitBox.Width = 100;
            top.Controls.Add(MakeLabel("Limite GPU (°C)", lx + 280, 12));
            gpuLimitBox.Location = new Point(lx + 280, 32); gpuLimitBox.Minimum = 60; gpuLimitBox.Maximum = 105; gpuLimitBox.Value = 90; gpuLimitBox.Width = 100;

            runBtn.Text = "Iniciar diagnóstico"; runBtn.Location = new Point(lx, 75); runBtn.Size = new Size(150, 32);
            stopBtn.Text = "Parar"; stopBtn.Location = new Point(lx + 160, 75); stopBtn.Size = new Size(80, 32); stopBtn.Enabled = false;
            runBtn.Click += delegate { StartRun(); };
            stopBtn.Click += delegate { cancel = true; statusLabel.Text = "Cancelando..."; };
            StyleButton(runBtn); StyleButton(stopBtn);
            top.Controls.Add(tests); top.Controls.Add(durationBox); top.Controls.Add(cpuLimitBox); top.Controls.Add(gpuLimitBox);
            top.Controls.Add(runBtn); top.Controls.Add(stopBtn);

            Panel mid = new Panel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(10) };
            progress.Dock = DockStyle.Top; progress.Height = 20;
            statusLabel.Dock = DockStyle.Bottom; statusLabel.Height = 24; statusLabel.Text = "Pronto.";
            mid.Controls.Add(statusLabel); mid.Controls.Add(progress);

            resultBox.Dock = DockStyle.Fill; resultBox.Multiline = true; resultBox.ScrollBars = ScrollBars.Both;
            resultBox.ReadOnly = true; resultBox.Font = new Font("Consolas", 9f);
            resultBox.BackColor = Theme.BgCard; resultBox.ForeColor = Theme.TextPrimary; resultBox.BorderStyle = BorderStyle.FixedSingle;

            Controls.Add(resultBox); Controls.Add(mid); Controls.Add(top); Controls.Add(intro);
        }

        private Label MakeLabel(string text, int x, int y)
        {
            Label l = new Label { Text = text, Location = new Point(x, y), AutoSize = true, ForeColor = Theme.TextSecondary };
            return l;
        }

        private void StyleButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat; b.BackColor = Theme.BgCard; b.ForeColor = Theme.TextPrimary; b.FlatAppearance.BorderColor = Theme.Border;
        }

        private void StartRun()
        {
            if (worker != null && worker.IsAlive) return;
            List<string> selected = new List<string>();
            foreach (object item in tests.CheckedItems) selected.Add(item.ToString());
            if (selected.Count == 0) { MessageBox.Show(this, "Selecione ao menos um teste.", "Diagnóstico", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (MessageBox.Show(this, "O stress test pode aumentar temperatura e ruído. Deseja iniciar?", "Diagnóstico", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                var ps = SystemInformation.PowerStatus;
                if (ps.BatteryChargeStatus != BatteryChargeStatus.NoSystemBattery && ps.PowerLineStatus != PowerLineStatus.Online)
                {
                    if (MessageBox.Show(this, "O computador parece estar na bateria. Stress test pode reduzir autonomia e aquecer. Continuar mesmo assim?", "Modo seguro", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                }
            }
            catch { }

            cancel = false; runBtn.Enabled = false; stopBtn.Enabled = true; resultBox.Clear(); progress.Value = 0;
            try
            {
                if (sensors != null) { sensors.Refresh(); }
                float cpu = 0, gpu = 0;
                foreach (var hw in sensors.Hardware) foreach (var s in hw.Sensors) {
                    if (s.SensorType == LibreHardwareMonitor.Hardware.SensorType.Temperature && s.Value.HasValue) {
                        string n = (s.Name ?? "").ToLowerInvariant();
                        if (n.Contains("package") || n.Contains("core max")) cpu = Math.Max(cpu, s.Value.Value);
                        if (n.Contains("gpu core")) gpu = Math.Max(gpu, s.Value.Value);
                    }
                }
                if (cpu > 85 || gpu > 85)
                {
                    if (MessageBox.Show(this, "Temperatura atual já está alta (CPU " + cpu.ToString("0") + "°C, GPU " + gpu.ToString("0") + "°C). Iniciar stress test pode ser arriscado. Continuar?", "Modo seguro", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                }
            }
            catch { }
            DiagContext ctx = new DiagContext();
            ctx.Sensors = sensors;
            ctx.DurationSeconds = (int)durationBox.Value;
            ctx.CpuTempLimit = (float)cpuLimitBox.Value;
            ctx.GpuTempLimit = (float)gpuLimitBox.Value;
            ctx.IsCancelled = delegate { return cancel; };
            ctx.RefreshSensors = delegate { try { if (refreshSensors != null) { if (InvokeRequired) Invoke(refreshSensors); else refreshSensors(); } } catch { } };
            ctx.Report = delegate(DiagProgress p) { try { BeginInvoke((MethodInvoker)delegate { progress.Value = Math.Max(0, Math.Min(100, p.Percent)); statusLabel.Text = p.Test + ": " + p.Status; }); } catch { } };

            worker = new Thread(delegate() { RunSelected(selected, ctx); });
            worker.IsBackground = true;
            worker.Start();
        }

        private void RunSelected(List<string> selected, DiagContext ctx)
        {
            List<DiagResult> results = new List<DiagResult>();
            int idx = 0;
            foreach (string s in selected)
            {
                if (cancel) break;
                DiagResult r = null;
                if (s.StartsWith("CPU")) r = DiagnosticsRunner.RunCpu(ctx);
                else if (s.StartsWith("Memória")) r = DiagnosticsRunner.RunMemory(ctx);
                else if (s.StartsWith("Armazenamento")) r = DiagnosticsRunner.RunDisk(ctx);
                else if (s.StartsWith("GPU - comando externo"))
                {
                    r = new DiagResult { Name = "GPU externo", Started = DateTime.Now };
                    string cmd = settings != null ? settings.GpuStressCommand : "";
                    if (string.IsNullOrWhiteSpace(cmd)) r.Add(new DiagFinding(DiagLevel.Atencao, "Comando externo não configurado", "Defina Configuração > GpuStressCommand nas configurações completas ou ajuste settings.", "Configure um executável de stress GPU (ex.: FurMark/OCCT) para carga real."));
                    else
                    {
                        try { System.Diagnostics.Process.Start(cmd); r.Add(new DiagFinding(DiagLevel.Ok, "Comando externo iniciado", cmd, "Monitore temperaturas no app durante o teste externo.")); }
                        catch (Exception ex) { r.Add(new DiagFinding(DiagLevel.Falha, "Falha ao iniciar comando externo", ex.Message, "Verifique o caminho do comando.")); }
                    }
                    r.Ended = DateTime.Now;
                }
                else if (s.StartsWith("GPU")) r = DiagnosticsRunner.RunGpu(ctx);
                if (r != null) results.Add(r);
                idx++;
                int overall = (idx * 100) / selected.Count;
                DiagProgress gp = new DiagProgress { Test = "Geral", Percent = overall, Status = idx + "/" + selected.Count + " concluídos" };
                if (ctx.Report != null) ctx.Report(gp);
            }
            string report = BuildReport(results, cancel);
            try { BeginInvoke((MethodInvoker)delegate { resultBox.Text = report; runBtn.Enabled = true; stopBtn.Enabled = false; statusLabel.Text = cancel ? "Cancelado." : "Concluído."; progress.Value = 100; }); } catch { }
        }

        private string BuildReport(List<DiagResult> results, bool cancelled)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("DIAGNÓSTICO - Monitor de Ventoinhas");
            sb.AppendLine("Data: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine(cancelled ? "Status: CANCELADO pelo usuário" : "Status: CONCLUÍDO");
            sb.AppendLine(new string('=', 70));
            foreach (DiagResult r in results)
            {
                sb.AppendLine();
                sb.AppendLine("[" + r.Level.ToString().ToUpperInvariant() + "] " + r.Name + " - " + r.Summary);
                sb.AppendLine("  Início: " + r.Started.ToString("HH:mm:ss") + "  Fim: " + r.Ended.ToString("HH:mm:ss"));
                foreach (DiagFinding f in r.Findings)
                {
                    sb.AppendLine("  - (" + f.Level + ") " + f.Title);
                    sb.AppendLine("    Achado: " + f.Detail);
                    sb.AppendLine("    Sugestão: " + f.Suggestion);
                }
            }
            if (results.Count == 0) sb.AppendLine("Nenhum teste executado.");
            sb.AppendLine();
            sb.AppendLine(new string('=', 70));
            bool anyFail = false, anyWarn = false;
            foreach (DiagResult r in results) { if (r.Level == DiagLevel.Falha) anyFail = true; else if (r.Level == DiagLevel.Atencao) anyWarn = true; }
            if (anyFail) sb.AppendLine("CONCLUSÃO: Foram encontrados problemas que exigem atenção/manutenção.");
            else if (anyWarn) sb.AppendLine("CONCLUSÃO: Sistema funcional, mas há pontos de atenção.");
            else sb.AppendLine("CONCLUSÃO: Tudo OK nos testes executados.");
            return sb.ToString();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            cancel = true;
            base.OnFormClosing(e);
        }
    }
}
