using System;
using System.Drawing;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    /// <summary>
    /// Janela de configuracoes do Monitor de Ventoinhas, organizada em cartoes limpos
    /// com espacamento adequado, sem cortes de texto e com rodape moderno.
    /// </summary>
    public class ConfigForm : Form
    {
        private readonly Panel scrollPanel = new Panel();
        private readonly Panel footerPanel = new Panel();
        private readonly ModernButton closeBtn = new ModernButton();

        public ConfigForm()
        {
            Text = "Configuração";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(420, 640);
            ShowInTaskbar = false;
            Font = new Font("Segoe UI", 9f);
            BackColor = Theme.BgForm;
            ForeColor = Theme.TextPrimary;

            footerPanel.Dock = DockStyle.Bottom;
            footerPanel.Height = 52;
            footerPanel.BackColor = Theme.BgHeader;
            footerPanel.Padding = new Padding(14, 10, 14, 10);

            closeBtn.Text = "Fechar";
            closeBtn.Size = new Size(90, 32);
            closeBtn.Dock = DockStyle.Right;
            closeBtn.Click += delegate { Close(); };

            footerPanel.Controls.Add(closeBtn);

            scrollPanel.Dock = DockStyle.Fill;
            scrollPanel.AutoScroll = true;
            scrollPanel.BackColor = Theme.BgForm;
            scrollPanel.Padding = new Padding(12, 10, 12, 10);

            Controls.Add(scrollPanel);
            Controls.Add(footerPanel);
            Theme.ApplyToForm(this);
        }

        public void Setup(
            Control profileCombo,
            Control cpuLimitBox,
            Control gpuLimitBox,
            Control guardCheck,
            Control autostartCheck,
            Control darkCheck,
            Control readOnlyCheck,
            Control csvCheck,
            Control exportBtn,
            Control importBtn,
            Control updateBtn,
            Control biosAllBtn,
            ModernButton saveBtn)
        {
            scrollPanel.Controls.Clear();
            int cardW = 376;
            int y = 8;

            // 1. Card Perfil
            CardPanel pCard = CreateCard(cardW, 90, y);
            AddCardHeader(pCard, "Perfil Térmico", "Aplica curvas balanceadas a todas as ventoinhas.");
            profileCombo.Location = new Point(14, 48);
            profileCombo.Size = new Size(cardW - 28, 28);
            pCard.Controls.Add(profileCombo);
            scrollPanel.Controls.Add(pCard);
            y += 100;

            // 2. Card Seguranca e Limites
            CardPanel sCard = CreateCard(cardW, 148, y);
            AddCardHeader(sCard, "Segurança e Proteção Térmica", "Força 100% de rotação caso atinja o limite crítico.");
            guardCheck.Location = new Point(14, 46);
            guardCheck.Size = new Size(cardW - 28, 24);
            sCard.Controls.Add(guardCheck);

            Label cpuLbl = new Label { Text = "Limite CPU (°C):", Location = new Point(14, 80), Size = new Size(160, 18), Font = new Font("Segoe UI", 8.2f, FontStyle.Bold), ForeColor = Theme.TextSecondary };
            cpuLimitBox.Location = new Point(14, 102);
            cpuLimitBox.Size = new Size(160, 26);
            sCard.Controls.Add(cpuLbl);
            sCard.Controls.Add(cpuLimitBox);

            Label gpuLbl = new Label { Text = "Limite GPU (°C):", Location = new Point(194, 80), Size = new Size(160, 18), Font = new Font("Segoe UI", 8.2f, FontStyle.Bold), ForeColor = Theme.TextSecondary };
            gpuLimitBox.Location = new Point(194, 102);
            gpuLimitBox.Size = new Size(160, 26);
            sCard.Controls.Add(gpuLbl);
            sCard.Controls.Add(gpuLimitBox);
            scrollPanel.Controls.Add(sCard);
            y += 158;

            // 3. Card Sistema e Preferencias
            CardPanel sysCard = CreateCard(cardW, 160, y);
            AddCardHeader(sysCard, "Sistema e Visual", "Preferências de execução e inicialização.");
            autostartCheck.Location = new Point(14, 46);
            autostartCheck.Size = new Size(cardW - 28, 24);
            darkCheck.Location = new Point(14, 73);
            darkCheck.Size = new Size(cardW - 28, 24);
            readOnlyCheck.Location = new Point(14, 100);
            readOnlyCheck.Size = new Size(cardW - 28, 24);
            csvCheck.Location = new Point(14, 127);
            csvCheck.Size = new Size(cardW - 28, 24);
            sysCard.Controls.Add(autostartCheck);
            sysCard.Controls.Add(darkCheck);
            sysCard.Controls.Add(readOnlyCheck);
            sysCard.Controls.Add(csvCheck);
            scrollPanel.Controls.Add(sysCard);
            y += 170;

            // 4. Card Backup e Acoes
            CardPanel actCard = CreateCard(cardW, 126, y);
            AddCardHeader(actCard, "Perfis e Restauração", "Exportação, importação e atualização do aplicativo.");
            exportBtn.Location = new Point(14, 48);
            exportBtn.Size = new Size(168, 30);
            importBtn.Location = new Point(194, 48);
            importBtn.Size = new Size(168, 30);
            biosAllBtn.Location = new Point(14, 84);
            biosAllBtn.Size = new Size(168, 30);
            updateBtn.Location = new Point(194, 84);
            updateBtn.Size = new Size(168, 30);
            actCard.Controls.Add(exportBtn);
            actCard.Controls.Add(importBtn);
            actCard.Controls.Add(biosAllBtn);
            actCard.Controls.Add(updateBtn);
            scrollPanel.Controls.Add(actCard);
            y += 136;

            // Rodape: Botao Salvar
            saveBtn.Text = "Salvar Configuração";
            saveBtn.Primary = true;
            saveBtn.Size = new Size(160, 32);
            saveBtn.Dock = DockStyle.Right;
            saveBtn.Margin = new Padding(0, 0, 10, 0);

            Panel spacer = new Panel { Dock = DockStyle.Right, Width = 10, BackColor = Color.Transparent };
            footerPanel.Controls.Clear();
            footerPanel.Controls.Add(saveBtn);
            footerPanel.Controls.Add(spacer);
            footerPanel.Controls.Add(closeBtn);
        }

        private CardPanel CreateCard(int w, int h, int y)
        {
            CardPanel card = new CardPanel();
            card.Size = new Size(w, h);
            card.Location = new Point(12, y);
            card.BackColor = Theme.BgCard;
            card.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            return card;
        }

        private void AddCardHeader(CardPanel card, string title, string subtitle)
        {
            Label t = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                ForeColor = Theme.TextPrimary,
                Location = new Point(12, 8),
                AutoSize = true
            };
            Label sub = new Label
            {
                Text = subtitle,
                Font = new Font("Segoe UI", 7.8f),
                ForeColor = Theme.TextSecondary,
                Location = new Point(12, 26),
                AutoSize = true
            };
            card.Controls.Add(t);
            card.Controls.Add(sub);
        }
    }
}