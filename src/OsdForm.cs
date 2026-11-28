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
        private readonly AppSettings settings;
        private bool dragging;
        private Point dragStart;

        public OsdForm(AppSettings settings, Func<string> getText)
        {
            this.settings = settings;
            this.getText = getText;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(Math.Max(0, settings.OsdX), Math.Max(0, settings.OsdY));
            Size = new Size(320, 170);
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.Black;
            Opacity = Math.Max(0.2, Math.Min(1.0, settings.OsdOpacity));
            label.Dock = DockStyle.Fill;
            label.ForeColor = Color.Lime;
            label.Font = new Font("Consolas", Math.Max(8, settings.OsdFontSize), FontStyle.Bold);
            label.Padding = new Padding(8);
            label.Cursor = Cursors.SizeAll;
            label.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { dragging = true; dragStart = e.Location; } };
            label.MouseMove += delegate(object s, MouseEventArgs e) { if (dragging) { Location = new Point(Left + e.X - dragStart.X, Top + e.Y - dragStart.Y); } };
            label.MouseUp += delegate(object s, MouseEventArgs e) { if (dragging) { dragging = false; settings.OsdX = Left; settings.OsdY = Top; settings.Save(); } };
            Controls.Add(label);
            timer.Interval = 1000;
            timer.Tick += delegate { try { label.Text = getText != null ? getText() : ""; } catch { } };
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x80; return cp; } // WS_EX_TOOLWINDOW
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); timer.Start(); }
        protected override void OnFormClosing(FormClosingEventArgs e) { timer.Stop(); base.OnFormClosing(e); }
    }
}
