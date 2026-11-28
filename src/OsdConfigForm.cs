using System;
using System.Drawing;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    public class OsdConfigForm : Form
    {
        private readonly AppSettings settings;
        private readonly Action apply;

        public OsdConfigForm(AppSettings settings, Action apply)
        {
            this.settings = settings;
            this.apply = apply;
            Text = "ConfiguraÃ§Ã£o do OSD";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(360, 300);
            BackColor = Theme.BgForm;
            ForeColor = Theme.TextPrimary;

            Label title = new Label();
            title.Text = "Escolha quais informaÃ§Ãµes aparecem no OSD";
            title.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(16, 14);
            Controls.Add(title);

            int y = 48;
            CheckBox cbEnabled = Mk("Mostrar OSD (overlay)", settings.OsdEnabled, ref y);
            y += 6;
            CheckBox cbCpu = Mk("CPU (uso e temperatura)", settings.OsdShowCpu, ref y);
            CheckBox cbGpu = Mk("GPU (uso e temperatura)", settings.OsdShowGpu, ref y);
            CheckBox cbRpm = Mk("Ventoinha (RPM)", settings.OsdShowRpm, ref y);
            CheckBox cbFps = Mk("FPS (best-effort via RTSS)", settings.OsdShowFps, ref y);
            CheckBox cbHdr = Mk("HDR (ligado/desligado)", settings.OsdShowHdr, ref y);

            Button ok = new Button();
            ok.Text = "Salvar";
            ok.FlatStyle = FlatStyle.Flat;
            ok.BackColor = Theme.BgCard;
            ok.ForeColor = Theme.TextPrimary;
            ok.Size = new Size(100, 32);
            ok.Location = new Point(ClientSize.Width - 224, ClientSize.Height - 48);
            ok.Click += delegate
            {
                settings.OsdEnabled = cbEnabled.Checked;
                settings.OsdShowCpu = cbCpu.Checked;
                settings.OsdShowGpu = cbGpu.Checked;
                settings.OsdShowRpm = cbRpm.Checked;
                settings.OsdShowFps = cbFps.Checked;
                settings.OsdShowHdr = cbHdr.Checked;
                if (!settings.OsdShowCpu && !settings.OsdShowGpu && !settings.OsdShowRpm && !settings.OsdShowFps && !settings.OsdShowHdr)
                {
                    settings.OsdShowCpu = true;
                    settings.OsdShowGpu = true;
                    settings.OsdShowRpm = true;
                }
                settings.Save();
                if (apply != null) apply();
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancelar";
            cancel.FlatStyle = FlatStyle.Flat;
            cancel.BackColor = Theme.BgCard;
            cancel.ForeColor = Theme.TextPrimary;
            cancel.Size = new Size(100, 32);
            cancel.Location = new Point(ClientSize.Width - 112, ClientSize.Height - 48);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);
        }

        private CheckBox Mk(string text, bool val, ref int y)
        {
            CheckBox cb = new CheckBox();
            cb.Text = text;
            cb.Checked = val;
            cb.AutoSize = true;
            cb.Location = new Point(20, y);
            cb.ForeColor = Theme.TextPrimary;
            Controls.Add(cb);
            y += 30;
            return cb;
        }
    }
}
