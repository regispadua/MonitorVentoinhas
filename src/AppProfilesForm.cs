using System;
using System.Drawing;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    public class AppProfilesForm : Form
    {
        private readonly AppSettings settings;
        private readonly ListView list = new ListView();
        private readonly TextBox processBox = new TextBox();
        private readonly ComboBox profileBox = new ComboBox();
        private readonly CheckBox enabledBox = new CheckBox();
        private readonly Button addBtn = new Button();
        private readonly Button removeBtn = new Button();
        private readonly Button saveBtn = new Button();

        public AppProfilesForm(AppSettings settings)
        {
            this.settings = settings;
            Text = "Perfis por aplicativo/processo";
            Size = new Size(700, 420);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.BgForm; ForeColor = Theme.TextPrimary; Font = new Font("Segoe UI", 9f);

            Label info = new Label { Dock = DockStyle.Top, Height = 34, Padding = new Padding(8, 8, 8, 0),
                Text = "Quando o processo estiver em primeiro plano, o perfil selecionado será aplicado e restaurado ao sair." };

            list.Dock = DockStyle.Top; list.Height = 220; list.View = View.Details; list.FullRowSelect = true; list.GridLines = true;
            list.Columns.Add("Processo", 220); list.Columns.Add("Perfil", 140); list.Columns.Add("Ativo", 70);
            list.BackColor = Theme.BgCard; list.ForeColor = Theme.TextPrimary;
            list.SelectedIndexChanged += delegate { LoadSelected(); };

            Panel edit = new Panel { Dock = DockStyle.Top, Height = 90, Padding = new Padding(8) };
            edit.Controls.Add(new Label { Text = "Processo (.exe sem extensão)", Location = new Point(8, 8), AutoSize = true });
            processBox.Location = new Point(8, 28); processBox.Width = 220;
            edit.Controls.Add(new Label { Text = "Perfil", Location = new Point(240, 8), AutoSize = true });
            profileBox.Location = new Point(240, 28); profileBox.Width = 160; profileBox.DropDownStyle = ComboBoxStyle.DropDownList;
            foreach (string n in FanProfiles.Nomes()) profileBox.Items.Add(n);
            profileBox.SelectedItem = "Desempenho";
            enabledBox.Text = "Ativo"; enabledBox.Location = new Point(415, 30); enabledBox.Checked = true; enabledBox.AutoSize = true;
            addBtn.Text = "Adicionar/Atualizar"; addBtn.Location = new Point(490, 26); addBtn.Size = new Size(140, 28);
            removeBtn.Text = "Remover"; removeBtn.Location = new Point(8, 58); removeBtn.Size = new Size(90, 26);
            saveBtn.Text = "Salvar"; saveBtn.Location = new Point(560, 58); saveBtn.Size = new Size(90, 26);
            foreach (Button b in new[] { addBtn, removeBtn, saveBtn }) { b.FlatStyle = FlatStyle.Flat; b.BackColor = Theme.BgCard; b.ForeColor = Theme.TextPrimary; }
            addBtn.Click += delegate { AddOrUpdate(); };
            removeBtn.Click += delegate { RemoveSelected(); };
            saveBtn.Click += delegate { settings.Save(); DialogResult = DialogResult.OK; Close(); };
            edit.Controls.Add(processBox); edit.Controls.Add(profileBox); edit.Controls.Add(enabledBox); edit.Controls.Add(addBtn); edit.Controls.Add(removeBtn); edit.Controls.Add(saveBtn);

            Controls.Add(edit); Controls.Add(list); Controls.Add(info);
            Reload();
        }

        private void Reload()
        {
            list.Items.Clear();
            if (settings.AppProfiles == null) return;
            foreach (AppProfileRule r in settings.AppProfiles)
            {
                if (r == null) continue;
                ListViewItem it = new ListViewItem(r.ProcessName ?? "");
                it.SubItems.Add(r.Profile ?? "Desempenho");
                it.SubItems.Add(r.Enabled ? "Sim" : "Não");
                it.Tag = r;
                list.Items.Add(it);
            }
        }

        private void LoadSelected()
        {
            if (list.SelectedItems.Count == 0) return;
            AppProfileRule r = list.SelectedItems[0].Tag as AppProfileRule;
            if (r == null) return;
            processBox.Text = r.ProcessName ?? "";
            profileBox.SelectedItem = r.Profile ?? "Desempenho";
            enabledBox.Checked = r.Enabled;
        }

        private void AddOrUpdate()
        {
            string proc = (processBox.Text ?? "").Trim();
            if (proc.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) proc = proc.Substring(0, proc.Length - 4);
            if (string.IsNullOrEmpty(proc)) { MessageBox.Show(this, "Informe o nome do processo."); return; }
            string prof = profileBox.SelectedItem != null ? profileBox.SelectedItem.ToString() : "Desempenho";
            if (settings.AppProfiles == null) settings.AppProfiles = new System.Collections.Generic.List<AppProfileRule>();
            AppProfileRule found = null;
            foreach (AppProfileRule r in settings.AppProfiles)
                if (r != null && string.Equals(r.ProcessName, proc, StringComparison.OrdinalIgnoreCase)) { found = r; break; }
            if (found == null) { found = new AppProfileRule(); settings.AppProfiles.Add(found); }
            found.ProcessName = proc; found.Profile = prof; found.Enabled = enabledBox.Checked;
            Reload();
        }

        private void RemoveSelected()
        {
            if (list.SelectedItems.Count == 0) return;
            AppProfileRule r = list.SelectedItems[0].Tag as AppProfileRule;
            if (r != null) settings.AppProfiles.Remove(r);
            Reload();
        }
    }
}
