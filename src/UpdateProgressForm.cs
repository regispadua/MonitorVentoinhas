using System;
using System.ComponentModel;
using System.Drawing;
using System.Net;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    /// <summary>Baixa o instalador da atualizacao mostrando progresso.</summary>
    public class UpdateProgressForm : Form
    {
        private readonly ProgressBar bar = new ProgressBar();
        private readonly Label label = new Label();
        private readonly Label detail = new Label();
        private readonly WebClient client = new TimeoutWebClient(60000);
        private readonly string url;
        private readonly string destination;
        private bool started;

        public UpdateProgressForm(string url, string destination, string version)
        {
            this.url = url;
            this.destination = destination;

            Text = "Atualizando para " + version;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(420, 132);
            Font = new Font("Segoe UI", 9f);
            BackColor = Theme.BgForm;
            ForeColor = Theme.TextPrimary;

            label.Text = "Baixando a nova versão do GitHub...";
            label.Location = new Point(16, 16);
            label.Size = new Size(388, 20);

            bar.Location = new Point(16, 44);
            bar.Size = new Size(388, 22);
            bar.Minimum = 0;
            bar.Maximum = 100;

            detail.Text = "0%";
            detail.Location = new Point(16, 74);
            detail.Size = new Size(388, 18);
            detail.ForeColor = Theme.TextSecondary;

            Controls.Add(label);
            Controls.Add(bar);
            Controls.Add(detail);

            client.Headers[HttpRequestHeader.UserAgent] = "MonitorVentoinhas/" + UpdateChecker.AppVersion;
            client.DownloadProgressChanged += delegate(object sender, DownloadProgressChangedEventArgs e)
            {
                int pct = Math.Max(0, Math.Min(100, e.ProgressPercentage));
                if (bar.Value != pct) bar.Value = pct;
                detail.Text = pct + "%  (" + FormatSize(e.BytesReceived) + " de " + FormatSize(e.TotalBytesToReceive) + ")";
            };
            client.DownloadFileCompleted += delegate(object sender, AsyncCompletedEventArgs e)
            {
                if (e.Cancelled)
                {
                    DialogResult = DialogResult.Cancel;
                    Close();
                    return;
                }
                if (e.Error != null)
                {
                    Fail(e.Error);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (started) return;
            started = true;
            try
            {
                client.DownloadFileAsync(new Uri(url), destination);
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        private void Fail(Exception ex)
        {
            Program.LogError(ex);
            MessageBox.Show(this, "Falha ao baixar a atualização:\n" + ex.Message,
                "Atualização", MessageBoxButtons.OK, MessageBoxIcon.Error);
            DialogResult = DialogResult.Abort;
            Close();
        }

        private static string FormatSize(long bytes)
        {
            if (bytes <= 0) return "0 MB";
            return (bytes / (1024.0 * 1024.0)).ToString("0.0") + " MB";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) client.Dispose();
            base.Dispose(disposing);
        }
    }
}
