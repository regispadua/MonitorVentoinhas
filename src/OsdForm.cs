using System;
using System.Drawing;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    public class OsdForm : Form
    {
        private readonly Label label = new Label();
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly Func<string> getText;

        public OsdForm(Func<string> getText)
        {
            this.getText = getText;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(20, 20);
            Size = new Size(260, 90);
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.Black;
            Opacity = 0.75;
            label.Dock = DockStyle.Fill;
            label.ForeColor = Color.Lime;
            label.Font = new Font("Consolas", 10f, FontStyle.Bold);
            label.Padding = new Padding(8);
            Controls.Add(label);
            timer.Interval = 1000;
            timer.Tick += delegate { try { label.Text = getText != null ? getText() : ""; } catch { } };
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x80 | 0x20; return cp; } // WS_EX_TOOLWINDOW | WS_EX_TRANSPARENT
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); timer.Start(); }
        protected override void OnFormClosing(FormClosingEventArgs e) { timer.Stop(); base.OnFormClosing(e); }
    }
}
