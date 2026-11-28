using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using Microsoft.Win32;
using LibreHardwareMonitor.Hardware;

namespace MonitorVentoinhas
{
    public class MainForm : Form
    {
        private const float CpuCritical = 92f;
        private const float GpuCritical = 88f;

        private readonly SensorHost host = new SensorHost();
        private readonly List<FanChannel> channels = new List<FanChannel>();
        private readonly List<ChannelUi> uis = new List<ChannelUi>();
        private readonly List<TempChip> chips = new List<TempChip>();
        private readonly List<TempSource> tempSources = new List<TempSource>();

        private readonly Timer timer = new Timer();
        private readonly Timer gameTimer = new Timer();
        private readonly Timer updateTimer = new Timer();
        private readonly ToolStripMenuItem autoGameItem = new ToolStripMenuItem("Perfil automático para jogos");
        private readonly ToolStripMenuItem notifyAlertsItem = new ToolStripMenuItem("Notificações de alerta");
        private readonly ToolStripMenuItem osdItem = new ToolStripMenuItem("Overlay em jogo (OSD)");
        private readonly TableLayoutPanel channelGrid = new TableLayoutPanel();
        private readonly Panel channelScroll = new Panel();
        private readonly FlowLayoutPanel chipsFlow = new FlowLayoutPanel();
        private readonly CurvePanel curvePanel = new CurvePanel();
        private readonly DarkComboBox editChannelCombo = new DarkComboBox();
        private readonly Label hintLabel = new Label();
        private readonly StatusStrip statusStrip = new StatusStrip();
        private readonly ToolStripStatusLabel statusLabel = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel clockLabel = new ToolStripStatusLabel();
        private readonly CheckBox guardCheck = new CheckBox();
        private readonly NotifyIcon trayIcon = new NotifyIcon();
        private readonly ContextMenuStrip trayMenu = new ContextMenuStrip();
        private readonly DarkComboBox profileCombo = new DarkComboBox();
        private readonly CheckBox autostartCheck = new CheckBox();
        private readonly NumericUpDown cpuLimitBox = new NumericUpDown();
        private readonly NumericUpDown gpuLimitBox = new NumericUpDown();

        private readonly TabControl tabs = new TabControl();
        private readonly TreeView sensorTree = new TreeView();
        private readonly ModernButton resetMinMaxBtn = new ModernButton();
        private readonly Panel infoPanel = new Panel();
        private readonly Dictionary<string, TreeNode> sensorNodes = new Dictionary<string, TreeNode>();
        private readonly Dictionary<string, double[]> minMax = new Dictionary<string, double[]>();
        private readonly Dictionary<string, ISensor> sensorById = new Dictionary<string, ISensor>();
        private readonly Dictionary<string, bool> alertActive = new Dictionary<string, bool>();
        private readonly CheckBox darkCheck = new CheckBox();
        private readonly CheckBox readOnlyCheck = new CheckBox();
        private readonly CheckBox csvCheck = new CheckBox();

        private readonly MenuStrip mainMenu = new MenuStrip();
        private readonly ToolStripMenuItem configMenu = new ToolStripMenuItem("⚙ Configuração");
        private readonly ToolStripMenuItem openConfigItem = new ToolStripMenuItem("Abrir configurações...");
        private readonly ToolStripMenuItem saveConfigItem = new ToolStripMenuItem("Salvar configuração");
        private readonly ToolStripMenuItem biosAllItem = new ToolStripMenuItem("Restaurar BIOS (todas)");
        private readonly ToolStripMenuItem exportProfileItem = new ToolStripMenuItem("Exportar perfil...");
        private readonly ToolStripMenuItem importProfileItem = new ToolStripMenuItem("Importar perfil...");
        private readonly ToolStripMenuItem checkUpdateItem = new ToolStripMenuItem("Verificar atualização");
        private readonly ToolStripMenuItem helpMenu = new ToolStripMenuItem("Ajuda");
        private readonly ToolStripMenuItem aboutItem = new ToolStripMenuItem("Sobre...");
        private readonly PillLabel statePill = new PillLabel();
        private readonly LinkLabel adminWarning = new LinkLabel();
        private readonly SplitContainer sensorsSplit = new SplitContainer();
        private readonly SensorChart sensorChart = new SensorChart();
        private readonly CheckBox alertEnabledCheck = new CheckBox();
        private readonly NumericUpDown alertLimitBox = new NumericUpDown();
        private readonly ModernButton alertApplyBtn = new ModernButton();
        private readonly ModernButton alertRemoveBtn = new ModernButton();
        private readonly Label alertTargetLabel = new Label();
        private readonly ModernButton biosAllBtn = new ModernButton();
        private readonly ModernButton exportBtn = new ModernButton();
        private readonly ModernButton importBtn = new ModernButton();
        private readonly ModernButton updateBtn = new ModernButton();
        private readonly ModernButton addPtBtn = new ModernButton();
        private readonly ModernButton removePtBtn = new ModernButton();
        private readonly ModernButton resetPtBtn = new ModernButton();
        private readonly ModernButton copyCurveBtn = new ModernButton();
        private readonly ToolTip tips = new ToolTip();
        private Panel headerPanel;
        private ConfigForm configForm;
        private bool thermalLocked;
        private SplitContainer split;

        private FanChannel editing;
        private ISensor cpuTempSensor;
        private ISensor gpuTempSensor;
        private ISensor cpuLoadSensor;
        private ISensor gpuLoadSensor;
        private ISensor selectedSensor;
        private AppSettings settings = new AppSettings();
        private int tick;
        private DateTime lastHistoryWrite = DateTime.MinValue;
        private OsdForm osdForm;
        private bool syncing;
        private bool loading;
        private bool gameProfileActive;
        private string profileBeforeGame;
        private readonly bool isAdmin;

        /// <summary>Somente leitura tambem quando o programa nao foi aberto como administrador.</summary>
        private bool ReadOnlyEffective { get { return settings.ReadOnlyMode || !isAdmin; } }

        private class TempSource { public string Id; public string Text; public ISensor Sensor; }
        private class TempChip { public Panel Box; public Label TitleLabel; public Label Value; public ISensor Sensor; public List<double> History = new List<double>(); public Panel Spark; public string Unit = "°C"; public string Format = "0"; public float Warn = 70f; public float Hot = 85f; public bool IsMemoryUsage; public long TotalMemoryMb; public bool IsDisk; public string DriveRoot; }
        private class ChannelUi { public FanChannel Channel; public Label Rpm; public Label Pct; public DarkTrackBar Slider; public DarkComboBox Mode; public DarkComboBox Temp; public ChannelNameLabel Name; public ModernButton EditCurveBtn; }

        public MainForm(bool admin) { isAdmin = admin; BuildUi(); }

        /// <summary>Icone da aplicacao para a barra de titulo, taskbar e bandeja.</summary>
        private static Icon LoadAppIcon()
        {
            try
            {
                string path = Path.Combine(Application.StartupPath, "app.ico");
                if (File.Exists(path)) return new Icon(path);
            }
            catch { }
            try
            {
                Icon exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (exeIcon != null) return exeIcon;
            }
            catch { }
            return SystemIcons.Application;
        }

        private void BuildUi()
        {
            // Evita que os valores iniciais dos controles disparem eventos de salvamento.
            loading = true;
            SuspendLayout();
            Text = "Monitor de Ventoinhas";
            Icon = LoadAppIcon();
            Font = new Font("Segoe UI", 9f);
            BackColor = Theme.BgForm;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1180, 900);
            MinimumSize = new Size(1000, 640);

            statusLabel.Text = "Iniciando...";
            statusLabel.Spring = true;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            clockLabel.Text = "";
            statusStrip.Items.Add(statusLabel);
            statusStrip.Items.Add(clockLabel);

            // Todas as opcoes saem da janela principal e ficam dentro deste menu.
            configMenu.DropDown.Items.Add(openConfigItem);
            configMenu.DropDown.Items.Add(new ToolStripSeparator());
            configMenu.DropDown.Items.Add(saveConfigItem);
            configMenu.DropDown.Items.Add(biosAllItem);
            configMenu.DropDown.Items.Add(new ToolStripSeparator());
            configMenu.DropDown.Items.Add(exportProfileItem);
            configMenu.DropDown.Items.Add(importProfileItem);
            ToolStripMenuItem exportConfigItem = new ToolStripMenuItem("Exportar configuração completa...");
            ToolStripMenuItem importConfigItem = new ToolStripMenuItem("Importar configuração completa...");
            exportConfigItem.Click += delegate { ExportFullConfig(); };
            importConfigItem.Click += delegate { ImportFullConfig(); };
            configMenu.DropDown.Items.Add(new ToolStripSeparator());
            configMenu.DropDown.Items.Add(exportConfigItem);
            configMenu.DropDown.Items.Add(importConfigItem);
            configMenu.DropDown.Items.Add(new ToolStripSeparator());
            configMenu.DropDown.Items.Add(checkUpdateItem);
            configMenu.DropDown.Items.Add(new ToolStripSeparator());
            notifyAlertsItem.CheckOnClick = true;
            notifyAlertsItem.Checked = settings.NotifyAlerts;
            notifyAlertsItem.Click += delegate { settings.NotifyAlerts = notifyAlertsItem.Checked; settings.Save(); };
            configMenu.DropDown.Items.Add(notifyAlertsItem);
            ToolStripMenuItem osdConfigItem = new ToolStripMenuItem("Configuração do OSD...");
            osdConfigItem.Click += delegate
            {
                using (OsdConfigForm f = new OsdConfigForm(settings, delegate { osdItem.Checked = settings.OsdEnabled; ToggleOsd(); }))
                {
                    f.ShowDialog(this);
                }
                osdItem.Checked = settings.OsdEnabled;
            };
            configMenu.DropDown.Items.Add(osdConfigItem);
            mainMenu.Items.Add(configMenu);

            ToolStripMenuItem profileMenu = new ToolStripMenuItem("Perfil: Balanceado");
            foreach (string p in FanProfiles.Nomes())
            {
                string pName = p;
                ToolStripMenuItem pItem = new ToolStripMenuItem(pName, null, delegate
                {
                    ApplyProfile(pName);
                    profileMenu.Text = "Perfil: " + pName;
                });
                profileMenu.DropDown.Items.Add(pItem);
            }
            profileMenu.DropDown.Items.Add(new ToolStripSeparator());
            autoGameItem.CheckOnClick = true;
            autoGameItem.Checked = settings.AutoGameProfile != false;
            autoGameItem.Click += delegate
            {
                settings.AutoGameProfile = autoGameItem.Checked;
                settings.Save();
                if (!autoGameItem.Checked && gameProfileActive)
                {
                    gameProfileActive = false;
                    string restore = string.IsNullOrEmpty(profileBeforeGame) ? "Balanceado" : profileBeforeGame;
                    ApplyProfile(restore);
                    profileCombo.SelectedItem = restore;
                }
                SetStatus(autoGameItem.Checked
                    ? "Perfil automático para jogos ativado."
                    : "Perfil automático para jogos desativado.", false);
            };
            profileMenu.DropDown.Items.Add(autoGameItem);
            ToolStripMenuItem appProfilesItem = new ToolStripMenuItem("Perfis por aplicativo...");
            appProfilesItem.Click += delegate { using (AppProfilesForm f = new AppProfilesForm(settings)) { f.ShowDialog(this); settings.Save(); } };
            profileMenu.DropDown.Items.Add(appProfilesItem);
            mainMenu.Items.Add(profileMenu);

            ToolStripMenuItem diagMenu = new ToolStripMenuItem("Diagnóstico");
            ToolStripMenuItem stressItem = new ToolStripMenuItem("Stress test / validação...");
            stressItem.Click += delegate { using (DiagnosticsForm df = new DiagnosticsForm(host, delegate { host.Refresh(); }, settings)) { df.ShowDialog(this); } };
            diagMenu.DropDown.Items.Add(stressItem);
            ToolStripMenuItem calibItem = new ToolStripMenuItem("Calibração de ventoinha...");
            calibItem.Click += delegate { using (CalibrationForm cf = new CalibrationForm(channels, delegate { host.Refresh(); })) { cf.ShowDialog(this); } };
            diagMenu.DropDown.Items.Add(calibItem);
            ToolStripMenuItem historyItem = new ToolStripMenuItem("Histórico longo...");
            historyItem.Click += delegate { using (HistoryForm hf = new HistoryForm(settings)) { hf.ShowDialog(this); } };
            diagMenu.DropDown.Items.Add(historyItem);
            ToolStripMenuItem reportItem = new ToolStripMenuItem("Relatório de saúde...");
            reportItem.Click += delegate { GenerateHealthReport(); };
            diagMenu.DropDown.Items.Add(reportItem);
            diagMenu.DropDown.Items.Add(new ToolStripSeparator());
            osdItem.CheckOnClick = true;
            osdItem.Checked = settings.OsdEnabled;
            osdItem.Click += delegate { settings.OsdEnabled = osdItem.Checked; settings.Save(); ToggleOsd(); };
            diagMenu.DropDown.Items.Add(osdItem);
            ToolStripMenuItem maintItem = new ToolStripMenuItem("Lembrete de manutenção...");
            maintItem.Click += delegate { ShowMaintenanceReminder(true); };
            diagMenu.DropDown.Items.Add(maintItem);
            mainMenu.Items.Add(diagMenu);

            ToolStripMenuItem manualItem = new ToolStripMenuItem("Manual do usuário...");
            manualItem.Click += delegate { ShowManual(); };
            helpMenu.DropDown.Items.Add(manualItem);
            helpMenu.DropDown.Items.Add(aboutItem);
            mainMenu.Items.Add(helpMenu);

            ToolStripMenuItem driverStatusItem = new ToolStripMenuItem();
            driverStatusItem.Text = isAdmin ? "● Hardware OK (Elevado)" : "⚠ Somente Leitura (Sem Admin)";
            driverStatusItem.ForeColor = isAdmin ? Theme.Good : Theme.Warn;
            driverStatusItem.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            driverStatusItem.Alignment = ToolStripItemAlignment.Right;
            if (!isAdmin)
            {
                driverStatusItem.Click += delegate
                {
                    Program.RestartAsAdmin(new string[0]);
                    Close();
                };
            }
            mainMenu.Items.Add(driverStatusItem);
            MainMenuStrip = mainMenu;

            openConfigItem.Click += delegate { ShowConfig(); };
            saveConfigItem.Click += delegate { SaveSettings(); SetStatus("Configuração salva.", false); };
            biosAllItem.Click += delegate { RestoreAllToBios(); };
            exportProfileItem.Click += delegate { ExportProfile(); };
            importProfileItem.Click += delegate { ImportProfile(); };
            checkUpdateItem.Click += delegate { CheckForUpdate(); };
            aboutItem.Click += delegate { ShowAbout(); };

            configForm = new ConfigForm();

            split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.Orientation = Orientation.Horizontal;
            split.SplitterWidth = 8;

            headerPanel = new Panel();
            headerPanel.Dock = DockStyle.Top;
            headerPanel.Height = isAdmin ? 84 : 112;
            headerPanel.Padding = new Padding(10, 6, 10, 4);

            chipsFlow.Dock = DockStyle.Fill;
            chipsFlow.WrapContents = true;
            chipsFlow.AutoScroll = true;
            chipsFlow.Padding = new Padding(0, 0, 160, 0);
            chipsFlow.BackColor = Color.Transparent;
            chipsFlow.Layout += delegate { AdjustHeaderHeight(); };

            statePill.Text = isAdmin ? "MONITORANDO" : "SOMENTE LEITURA";
            statePill.PillColor = isAdmin ? Theme.Good : Theme.Warn;
            statePill.Size = new Size(150, 24);
            statePill.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            statePill.Location = new Point(headerPanel.ClientSize.Width - 160, isAdmin ? 6 : 34);

            adminWarning.Text = "⚠ Modo somente leitura. Clique aqui para abrir como Administrador e controlar as ventoinhas.";
            adminWarning.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            adminWarning.ForeColor = Theme.Hot;
            adminWarning.LinkColor = Theme.Hot;
            adminWarning.ActiveLinkColor = Theme.Hot;
            adminWarning.VisitedLinkColor = Theme.Hot;
            adminWarning.Cursor = Cursors.Hand;
            adminWarning.Dock = DockStyle.Top;
            adminWarning.Height = 24;
            adminWarning.Padding = new Padding(4, 2, 160, 2);
            adminWarning.TextAlign = ContentAlignment.MiddleLeft;
            adminWarning.Visible = !isAdmin;
            adminWarning.LinkClicked += delegate
            {
                Program.RestartAsAdmin(new string[0]);
                Close();
            };

            headerPanel.Controls.Add(chipsFlow);
            headerPanel.Controls.Add(adminWarning);
            headerPanel.Controls.Add(statePill);
            statePill.BringToFront();
            headerPanel.Resize += delegate
            {
                statePill.Location = new Point(headerPanel.ClientSize.Width - 160, isAdmin ? 6 : 34);
                AdjustHeaderHeight();
            };

            biosAllBtn.Text = "Restaurar BIOS (todas)";
            biosAllBtn.Click += delegate { RestoreAllToBios(); };

            ModernButton saveBtn = new ModernButton();
            saveBtn.Text = "Salvar configuração";
            saveBtn.Click += delegate { SaveSettings(); SetStatus("Configuração salva.", false); };

            guardCheck.Text = "Proteção térmica";
            guardCheck.Checked = true;
            guardCheck.CheckedChanged += delegate
            {
                if (loading) return;
                settings.ThermalGuard = guardCheck.Checked;
                SaveSettings();
            };

            foreach (string p in FanProfiles.Nomes()) profileCombo.Items.Add(p);
            profileCombo.SelectedIndexChanged += delegate
            {
                if (loading || syncing) return;
                ApplyProfile(profileCombo.SelectedItem != null ? profileCombo.SelectedItem.ToString() : "Balanceado");
            };

            gameTimer.Interval = 3000;
            gameTimer.Tick += delegate { CheckGameProfile(); };
            updateTimer.Interval = 2000;
            updateTimer.Tick += delegate { updateTimer.Stop(); CheckForUpdate(true); };

            cpuLimitBox.Minimum = 60; cpuLimitBox.Maximum = 100; cpuLimitBox.Value = 92;
            cpuLimitBox.ValueChanged += delegate
            {
                if (loading) return;
                settings.ThermalCpuLimit = (float)cpuLimitBox.Value;
                SaveSettings();
            };

            gpuLimitBox.Minimum = 60; gpuLimitBox.Maximum = 100; gpuLimitBox.Value = 88;
            gpuLimitBox.ValueChanged += delegate
            {
                if (loading) return;
                settings.ThermalGpuLimit = (float)gpuLimitBox.Value;
                SaveSettings();
            };

            autostartCheck.Text = "Iniciar com o Windows";
            autostartCheck.CheckedChanged += delegate
            {
                if (loading) return;
                settings.StartWithWindows = autostartCheck.Checked;
                ApplyAutostart(autostartCheck.Checked);
                SaveSettings();
            };

            darkCheck.Text = "Modo escuro";
            darkCheck.CheckedChanged += delegate
            {
                if (loading) return;
                Theme.Dark = darkCheck.Checked;
                settings.DarkMode = darkCheck.Checked;
                ApplyTheme();
                SaveSettings();
            };

            readOnlyCheck.Text = "Somente leitura";
            readOnlyCheck.CheckedChanged += delegate
            {
                if (loading) return;
                settings.ReadOnlyMode = readOnlyCheck.Checked;
                ApplyReadOnly();
                ApplyTheme();
                SaveSettings();
                SetStatus(ReadOnlyEffective ? "Modo somente leitura: controles bloqueados." : "Controles liberados.", false);
            };

            csvCheck.Text = "Registrar CSV";
            csvCheck.CheckedChanged += delegate
            {
                if (loading) return;
                settings.CsvLogging = csvCheck.Checked;
                SaveSettings();
                SetStatus(settings.CsvLogging ? "Registro CSV ativado." : "Registro CSV desativado.", false);
            };

            exportBtn.Text = "Exportar perfil...";
            exportBtn.Click += delegate { ExportProfile(); };
            importBtn.Text = "Importar perfil...";
            importBtn.Click += delegate { ImportProfile(); };
            updateBtn.Text = "Verificar atualização";
            updateBtn.Click += delegate { CheckForUpdate(); };

            configForm.Setup(profileCombo, cpuLimitBox, gpuLimitBox, guardCheck, autostartCheck,
                darkCheck, readOnlyCheck, csvCheck, exportBtn, importBtn, updateBtn, biosAllBtn, saveBtn);

            tips.SetToolTip(biosAllBtn, "Devolve todas as ventoinhas ao controle do BIOS");
            tips.SetToolTip(updateBtn, "Consulta update.json ao lado do programa ou em %APPDATA%");

            SectionCard fansCard = new SectionCard("Controle de Ventoinhas", "Monitore rotações e configure o modo de operação de cada canal.");
            fansCard.Dock = DockStyle.Fill;

            channelScroll.Dock = DockStyle.Fill;
            channelScroll.AutoScroll = true;
            channelScroll.BackColor = Theme.BgCard;
            EnableDoubleBuffering(channelScroll);

            channelGrid.Dock = DockStyle.Top;
            channelGrid.AutoSize = true;
            channelGrid.AutoSizeMode = AutoSizeMode.GrowOnly;
            channelGrid.BackColor = Theme.BgCard;
            channelGrid.Padding = new Padding(6, 2, 6, 6);
            channelGrid.ColumnCount = 7;
            channelGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 195f));
            channelGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160f));
            channelGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 65f));
            channelGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160f));
            channelGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110f));
            channelGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210f));
            channelGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110f));
            EnableDoubleBuffering(channelGrid);
            channelScroll.Controls.Add(channelGrid);
            fansCard.Content.Controls.Add(channelScroll);

            split.Panel1.Controls.Add(fansCard);
            split.Panel1.Controls.Add(headerPanel);
            split.Panel1.Resize += delegate { AdjustHeaderHeight(); };

            SectionCard curveCard = new SectionCard("Curva de Temperatura", "Define como a velocidade da ventoinha responde à temperatura do sensor selecionado.");
            curveCard.Dock = DockStyle.Fill;

            Panel topBar = new Panel();
            topBar.Dock = DockStyle.Top;
            topBar.Height = 40;

            Label chLabel = new Label();
            chLabel.Text = "Ventoinha:";
            chLabel.AutoSize = true;
            chLabel.Location = new Point(4, 11);

            editChannelCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            editChannelCombo.Location = new Point(76, 8);
            editChannelCombo.Size = new Size(220, 24);
            editChannelCombo.SelectedIndexChanged += delegate { SetEditing(editChannelCombo.SelectedIndex); };

            addPtBtn.Text = "+ Ponto";
            addPtBtn.Size = new Size(90, 26);
            addPtBtn.Location = new Point(306, 7);
            addPtBtn.Click += delegate { AddCurvePoint(); };

            removePtBtn.Text = "− Remover";
            removePtBtn.Size = new Size(95, 26);
            removePtBtn.Location = new Point(402, 7);
            removePtBtn.Click += delegate { RemoveLastCurvePoint(); };

            resetPtBtn.Text = "↺ Padrão";
            resetPtBtn.Size = new Size(90, 26);
            resetPtBtn.Location = new Point(503, 7);
            resetPtBtn.Click += delegate { ResetCurve(); };

            copyCurveBtn.Text = "⧉ Aplicar a todas";
            copyCurveBtn.Size = new Size(125, 26);
            copyCurveBtn.Location = new Point(599, 7);
            copyCurveBtn.Click += delegate { CopyCurveToAll(); };

            tips.SetToolTip(addPtBtn, "Adiciona um ponto no maior intervalo da curva");
            tips.SetToolTip(removePtBtn, "Remove o último ponto de controle da curva");
            tips.SetToolTip(resetPtBtn, "Curva padrão: restaura a curva balanceada recomendada de fábrica");
            tips.SetToolTip(copyCurveBtn, "Aplicar a todas: copia a curva de temperatura atual para todas as demais ventoinhas controláveis");

            hintLabel.AutoSize = false;
            hintLabel.Dock = DockStyle.Right;
            hintLabel.Width = 360;
            hintLabel.TextAlign = ContentAlignment.MiddleRight;
            hintLabel.ForeColor = Theme.TextSecondary;
            hintLabel.Font = new Font("Segoe UI", 7.5f);

            topBar.Controls.Add(chLabel);
            topBar.Controls.Add(editChannelCombo);
            topBar.Controls.Add(addPtBtn);
            topBar.Controls.Add(removePtBtn);
            topBar.Controls.Add(resetPtBtn);
            topBar.Controls.Add(copyCurveBtn);
            topBar.Controls.Add(hintLabel);

            curvePanel.Dock = DockStyle.Fill;
            curvePanel.BackColor = Theme.BgCard;
            curvePanel.MinimumSize = new Size(220, 120);
            curvePanel.CurveChanged += delegate { if (!loading) MarkDirty(); };

            curveCard.Content.Controls.Add(curvePanel);
            curveCard.Content.Controls.Add(topBar);

            split.Panel2.Controls.Add(curveCard);

            tabs.Dock = DockStyle.Fill;
            tabs.Font = new Font("Segoe UI", 9f);
            tabs.ItemSize = new Size(130, 32);
            tabs.SizeMode = TabSizeMode.Fixed;
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabs.Padding = new Point(12, 6);
            tabs.DrawItem += delegate(object sender, DrawItemEventArgs e) { DrawTabHeader(e); };

            TabPage tabFans = new TabPage("Principal");
            tabFans.Controls.Add(split);
            tabFans.BackColor = Theme.BgForm;
            tabs.TabPages.Add(tabFans);

            TabPage tabSensors = new TabPage("Sensores");
            sensorsSplit.Dock = DockStyle.Fill;
            sensorsSplit.Orientation = Orientation.Vertical;
            sensorsSplit.SplitterWidth = 8;

            sensorTree.Dock = DockStyle.Fill;
            sensorTree.Font = new Font("Consolas", 9f);
            sensorTree.BackColor = Theme.BgCard;
            sensorTree.ForeColor = Theme.TextPrimary;
            sensorTree.HideSelection = false;
            sensorTree.AfterSelect += delegate { SelectSensor(sensorTree.SelectedNode != null ? sensorTree.SelectedNode.Tag as ISensor : null); };
            resetMinMaxBtn.Text = "Zerar min/max";
            resetMinMaxBtn.Dock = DockStyle.Bottom;
            resetMinMaxBtn.Height = 28;
            resetMinMaxBtn.Click += delegate { ResetMinMax(); };
            sensorsSplit.Panel1.Controls.Add(sensorTree);
            sensorsSplit.Panel1.Controls.Add(resetMinMaxBtn);

            Panel alertBar = new Panel();
            alertBar.Dock = DockStyle.Top;
            alertBar.Height = 38;
            alertTargetLabel.Text = "Sensor: nenhum";
            alertTargetLabel.AutoSize = false;
            alertTargetLabel.Location = new Point(8, 11);
            alertTargetLabel.Size = new Size(190, 18);
            alertTargetLabel.ForeColor = Theme.TextSecondary;
            alertEnabledCheck.Text = "Alerta";
            alertEnabledCheck.Location = new Point(205, 8);
            alertEnabledCheck.Size = new Size(70, 22);
            alertLimitBox.Location = new Point(280, 8);
            alertLimitBox.Size = new Size(70, 24);
            alertLimitBox.Minimum = 0;
            alertLimitBox.Maximum = 100000;
            alertLimitBox.DecimalPlaces = 1;
            alertLimitBox.Value = 80;
            alertApplyBtn.Text = "Aplicar";
            alertApplyBtn.Size = new Size(74, 26);
            alertApplyBtn.Location = new Point(360, 7);
            alertApplyBtn.Click += delegate { ApplyAlert(); };
            alertRemoveBtn.Text = "Remover";
            alertRemoveBtn.Size = new Size(74, 26);
            alertRemoveBtn.Location = new Point(440, 7);
            alertRemoveBtn.Click += delegate { RemoveAlert(); };
            alertBar.Controls.Add(alertTargetLabel);
            alertBar.Controls.Add(alertEnabledCheck);
            alertBar.Controls.Add(alertLimitBox);
            alertBar.Controls.Add(alertApplyBtn);
            alertBar.Controls.Add(alertRemoveBtn);

            sensorChart.Dock = DockStyle.Fill;
            tips.SetToolTip(sensorTree, "Clique em um sensor para ver o historico e criar alertas");
            sensorsSplit.Panel2.Controls.Add(sensorChart);
            sensorsSplit.Panel2.Controls.Add(alertBar);

            tabSensors.Controls.Add(sensorsSplit);
            tabs.TabPages.Add(tabSensors);

            TabPage tabInfo = new TabPage("Informações");
            infoPanel.Dock = DockStyle.Fill;
            infoPanel.AutoScroll = true;
            infoPanel.BackColor = Theme.BgCard;
            tabInfo.Controls.Add(infoPanel);
            tabs.TabPages.Add(tabInfo);

            Controls.Add(tabs);
            Controls.Add(statusStrip);
            Controls.Add(mainMenu);

            ResumeLayout(false);
            PerformLayout();
        }

        /// <summary>Reduz o flicker das atualizacoes periodic do grid e dos rotulos.</summary>
        private static void EnableDoubleBuffering(Control c)
        {
            try
            {
                System.Reflection.PropertyInfo p = typeof(Control).GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (p != null) p.SetValue(c, true, null);
            }
            catch { }
        }

        private void DrawTabHeader(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= tabs.TabPages.Count) return;
            Rectangle r = e.Bounds;
            bool selected = e.Index == tabs.SelectedIndex;
            Color bg = selected ? Theme.BgCard : Theme.BgHeader;
            Color fg = selected ? Theme.TextPrimary : Theme.TextSecondary;

            using (SolidBrush b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, r);
            using (Pen p = new Pen(Theme.Border))
                e.Graphics.DrawRectangle(p, r.Left, r.Top, r.Width - 1, r.Height - 1);
            if (selected)
            {
                using (SolidBrush a = new SolidBrush(Theme.Accent))
                    e.Graphics.FillRectangle(a, r.Left, r.Bottom - 3, r.Width, 3);
            }
            using (Font f = new Font("Segoe UI", 9.2f, selected ? FontStyle.Bold : FontStyle.Regular))
            using (SolidBrush t = new SolidBrush(fg))
            {
                string txt = tabs.TabPages[e.Index].Text;
                SizeF sz = e.Graphics.MeasureString(txt, f);
                e.Graphics.DrawString(txt, f, t, r.Left + (r.Width - sz.Width) / 2, r.Top + (r.Height - sz.Height) / 2);
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            try
            {
                split.SplitterDistance = Math.Max(200, (int)(split.Height * 0.56));
            }
            catch { }

            try
            {
                trayIcon.Icon = Icon;
            }
            catch { trayIcon.Icon = SystemIcons.Application; }
            trayIcon.Text = "Monitor de Ventoinhas";
            trayIcon.Visible = true;
            trayMenu.Items.Add("Abrir", null, delegate { ShowFromTray(); });
            trayMenu.Items.Add("Sair", null, delegate { Close(); });
            trayIcon.ContextMenuStrip = trayMenu;
            trayIcon.DoubleClick += delegate { ShowFromTray(); };

            Resize += delegate
            {
                if (WindowState == FormWindowState.Minimized)
                {
                    Hide();
                    trayIcon.ShowBalloonTip(1500, "Monitor de Ventoinhas", "Rodando em segundo plano. Duplo clique no ícone para abrir.", ToolTipIcon.Info);
                }
            };

            bool sensorsOpen = true;
            try
            {
                host.Open();
                host.Refresh();
            }
            catch (Exception ex)
            {
                Program.LogError(ex);
                sensorsOpen = false;
            }

            if (sensorsOpen) Discover();
            LoadSettings();
            ApplyTheme();
            timer.Interval = settings.IntervalMs;
            if (sensorsOpen)
            {
                timer.Tick += delegate { OnTick(); };
                timer.Start();
                OnTick();
                gameTimer.Start();
            }
            else
            {
                SetStatus("Não foi possível ler os sensores. Verifique o PawnIO e as permissões.", true);
            }
            updateTimer.Start();
            ToggleOsd();
            HistoryStore.Prune(settings);
            ShowMaintenanceReminder(false);
        }

        private void Discover()
        {
            channels.Clear();
            tempSources.Clear();
            chips.Clear();
            channelGrid.Controls.Clear();
            channelGrid.RowStyles.Clear();
            channelGrid.RowCount = 0;

            foreach (IHardware hw in host.Hardware)
            {
                foreach (ISensor s in hw.Sensors)
                {
                    if (s.SensorType != SensorType.Temperature) continue;
                    if (s.Name.IndexOf("Distance to TjMax", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    TempSource ts = new TempSource();
                    ts.Id = s.Identifier.ToString();
                    ts.Sensor = s;
                    ts.Text = hw.Name + " · " + s.Name;
                    tempSources.Add(ts);
                    if (s.Name == "CPU Package") cpuTempSensor = s;
                    if (s.Name == "GPU Core") gpuTempSensor = s;
                }
            }
            foreach (IHardware hw in host.Hardware)
            {
                foreach (ISensor s in hw.Sensors)
                {
                    if (s.SensorType != SensorType.Load) continue;
                    if (s.Name == "CPU Total") cpuLoadSensor = s;
                    if (s.Name == "GPU Core") gpuLoadSensor = s;
                }
            }

            AddCompositeTempSources();

            foreach (IHardware hw in host.Hardware)
            {
                foreach (ISensor s in hw.Sensors)
                {
                    if (s.SensorType != SensorType.Control || s.Control == null) continue;
                    if (s.Name.IndexOf("Fan", StringComparison.OrdinalIgnoreCase) < 0) continue;

                    FanChannel ch = new FanChannel();
                    ch.Control = s.Control;
                    ch.ControlSensor = s;
                    ch.Hw = hw;
                    ch.Key = s.Identifier.ToString();
                    ch.HardwareName = hw.Name;
                    string typeName = hw.HardwareType.ToString();
                    ch.IsGpu = typeName.StartsWith("Gpu", StringComparison.OrdinalIgnoreCase);
                    ch.Title = BuildTitle(hw, s.Name);
                    ch.Tach = FindTach(hw, s);
                    ch.MinPct = s.Control.MinSoftwareValue;
                    ch.MaxPct = s.Control.MaxSoftwareValue;
                    if (ch.MinPct < 0f) ch.MinPct = 0f;
                    if (ch.MaxPct > 100f) ch.MaxPct = 100f;
                    if (ch.MaxPct <= ch.MinPct) { ch.MinPct = 0f; ch.MaxPct = 100f; }
                    ch.TempSourceId = ch.IsGpu ? FindSourceId("GPU Core") : FindSourceId("CPU Package");
                    if (ch.TempSourceId == null) ch.TempSourceId = FindSourceId(null);
                    channels.Add(ch);
                }
            }

            if (cpuTempSensor == null) cpuTempSensor = FindSensorByName("Core Max");
            BuildChips();
            BuildGrid();
            FillEditorCombo();
            BuildSensorTree();
            BuildInfoPanel();
            WriteDiagnostic();
        }

        private string BuildTitle(IHardware hw, string sensorName)
        {
            string typeName = hw.HardwareType.ToString();
            if (typeName == "SuperIO") return "Placa-mãe · " + sensorName;
            if (typeName.StartsWith("Gpu", StringComparison.OrdinalIgnoreCase)) return "Placa de vídeo · " + sensorName;
            return hw.Name + " · " + sensorName;
        }

        private ISensor FindTach(IHardware hw, ISensor control)
        {
            foreach (ISensor s in hw.Sensors)
            {
                if (s.SensorType == SensorType.Fan && s.Name == control.Name) return s;
            }
            foreach (ISensor s in hw.Sensors)
            {
                if (s.SensorType == SensorType.Fan && s.Index == control.Index) return s;
            }
            return null;
        }

        private string FindSourceId(string name)
        {
            foreach (TempSource ts in tempSources)
            {
                if (name != null && ts.Sensor.Name == name) return ts.Id;
            }
            foreach (TempSource ts in tempSources)
            {
                if (name != null) continue;
                return ts.Id;
            }
            return null;
        }

        private ISensor FindSensorByName(string name)
        {
            foreach (TempSource ts in tempSources)
            {
                if (ts.Sensor.Name == name) return ts.Sensor;
            }
            return null;
        }

        private ISensor FindMemoryLoadSensor()
        {
            foreach (IHardware hw in host.Hardware)
            {
                string hwType = hw.HardwareType.ToString();
                if (hwType.IndexOf("Memory", StringComparison.OrdinalIgnoreCase) < 0) continue;
                ISensor fallback = null;
                foreach (ISensor s in hw.Sensors)
                {
                    if (s.SensorType != SensorType.Load) continue;
                    if (s.Name.Equals("Memory", StringComparison.OrdinalIgnoreCase)) return s;
                    if (s.Name.IndexOf("Memory", StringComparison.OrdinalIgnoreCase) >= 0
                        && s.Name.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) < 0)
                        fallback = s;
                }
                if (fallback != null) return fallback;
            }
            return null;
        }

        private void BuildChips()
        {
            chips.Clear();
            chipsFlow.Controls.Clear();

            if (!AddChipIfFound("CPU", "CPU Package"))
                if (!AddChipIfFound("CPU", "Core Max"))
                    AddChipIfFound("CPU", "Core Average");
            AddChipIfFound("GPU", "GPU Core");
            if (!AddChipIfFound("GPU Hotspot", "GPU Hot Spot"))
                AddChipIfFound("GPU Hotspot", "GPU Hotspot");

            // memoria: card unico com total e consumo
            long smbiosTotalMb = 0;
            if (host.Computer.SMBios != null && host.Computer.SMBios.MemoryDevices != null)
            {
                foreach (var m in host.Computer.SMBios.MemoryDevices)
                {
                    if (m.Size > 0) smbiosTotalMb += (long)m.Size;
                }
            }
            long memTotalMb = Math.Max(smbiosTotalMb, GetTotalPhysicalMemoryMb());
            ISensor memLoad = FindMemoryLoadSensor();
            if (memLoad != null && memTotalMb > 0)
            {
                TempChip chip = AddChip("Memória RAM", memLoad);
                if (chip != null)
                {
                    chip.IsMemoryUsage = true;
                    chip.TotalMemoryMb = memTotalMb;
                    chip.Unit = "%";
                    chip.Warn = 75f;
                    chip.Hot = 90f;
                }
            }
            else if (memTotalMb > 0)
            {
                AddStaticChip("Memória RAM", (memTotalMb / 1024).ToString() + " GB Total");
            }

            BuildDiskChips();
            AdjustHeaderHeight();
        }

        private void BuildDiskChips()
        {
            try
            {
                DriveInfo[] drives = DriveInfo.GetDrives();
                foreach (DriveInfo d in drives)
                {
                    try
                    {
                        if (d.DriveType != DriveType.Fixed) continue;
                        if (!d.IsReady) continue;
                        string root = d.Name;
                        string label = root.TrimEnd('\\');
                        AddDiskChip(label, root);
                    }
                    catch { }
                }
            }
            catch { }
        }

        private TempChip AddDiskChip(string title, string driveRoot)
        {
            TempChip chip = new TempChip();
            chip.IsDisk = true;
            chip.DriveRoot = driveRoot;
            chip.Unit = "%";
            chip.Warn = 80f;
            chip.Hot = 90f;

            CardPanel box = new CardPanel();
            box.Size = new Size(230, 78);
            box.Margin = new Padding(0, 0, 10, 8);
            box.LeftAccent = true;
            box.AccentColor = Theme.Accent;
            box.BackColor = Theme.BgCard;

            Label titleLabel = new Label();
            titleLabel.Text = "HD " + title;
            titleLabel.ForeColor = Theme.TextSecondary;
            titleLabel.Font = new Font("Segoe UI", 8f);
            titleLabel.AutoSize = false;
            titleLabel.Location = new Point(10, 6);
            titleLabel.Size = new Size(210, 16);

            Label valueLabel = new Label();
            valueLabel.Text = "—";
            valueLabel.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            valueLabel.ForeColor = Theme.TextPrimary;
            valueLabel.AutoSize = false;
            valueLabel.Location = new Point(8, 22);
            valueLabel.Size = new Size(214, 50);

            tips.SetToolTip(box, "Disco " + title + ": total, espaço consumido e disponível.");

            box.Controls.Add(titleLabel);
            box.Controls.Add(valueLabel);
            chip.Box = box;
            chip.TitleLabel = titleLabel;
            chip.Value = valueLabel;
            chips.Add(chip);
            chipsFlow.Controls.Add(box);
            return chip;
        }

        private bool AddChipIfFound(string title, string sensorName)
        {
            foreach (TempSource ts in tempSources)
            {
                if (ts.Sensor.Name == sensorName)
                {
                    AddChip(title, ts.Sensor);
                    return true;
                }
            }
            return false;
        }

        private TempChip AddChip(string title, ISensor sensor)
        {
            TempChip chip = new TempChip();
            chip.Sensor = sensor;

            CardPanel box = new CardPanel();
            box.Size = new Size(175, 66);
            box.Margin = new Padding(0, 0, 10, 8);
            box.LeftAccent = true;
            box.AccentColor = Theme.Accent;
            box.BackColor = Theme.BgCard;

            Label titleLabel = new Label();
            titleLabel.Text = title;
            titleLabel.ForeColor = Theme.TextSecondary;
            titleLabel.Font = new Font("Segoe UI", 8f);
            titleLabel.AutoSize = false;
            titleLabel.Location = new Point(10, 6);
            titleLabel.Size = new Size(155, 16);

            Label valueLabel = new Label();
            valueLabel.Text = "—";
            valueLabel.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
            valueLabel.ForeColor = Theme.TextPrimary;
            valueLabel.AutoSize = false;
            valueLabel.Location = new Point(8, 22);
            valueLabel.Size = new Size(155, 24);

            Panel spark = new Panel();
            spark.Size = new Size(155, 12);
            spark.Location = new Point(10, 46);
            spark.BackColor = Color.Transparent;
            spark.Paint += delegate(object sender, PaintEventArgs pe)
            {
                if (chip.History.Count < 2) return;
                Graphics g = pe.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                int w = spark.Width, h = spark.Height;
                double min = chip.History[0], max = chip.History[0];
                foreach (double v in chip.History) { if (v < min) min = v; if (v > max) max = v; }
                double range = max - min;
                if (range < 0.5) range = 0.5;
                PointF[] pts = new PointF[chip.History.Count];
                for (int i = 0; i < chip.History.Count; i++)
                {
                    float x = (float)i / (chip.History.Count - 1) * (w - 2) + 1;
                    float y = h - 1 - (float)((chip.History[i] - min) / range) * (h - 2);
                    pts[i] = new PointF(x, y);
                }
                using (Pen p = new Pen(Theme.Accent, 1.3f))
                {
                    g.DrawLines(p, pts);
                }
            };
            chip.Spark = spark;

            if (title.IndexOf("hotspot", StringComparison.OrdinalIgnoreCase) >= 0)
                tips.SetToolTip(box, "GPU Hotspot: pico térmico interno do chip gráfico (costuma ficar 10–20°C acima da GPU média).");
            else if (title.IndexOf("CPU", StringComparison.OrdinalIgnoreCase) >= 0)
                tips.SetToolTip(box, "Temperatura da CPU obtida diretamente via registradores internos.");
            else if (title.IndexOf("GPU", StringComparison.OrdinalIgnoreCase) >= 0)
                tips.SetToolTip(box, "Temperatura média do núcleo da GPU (GPU Core).");
            else if (title.IndexOf("Memória", StringComparison.OrdinalIgnoreCase) >= 0 || title.IndexOf("RAM", StringComparison.OrdinalIgnoreCase) >= 0)
                tips.SetToolTip(box, "Uso de memória RAM: consumo atual / total instalado.");

            box.Controls.Add(titleLabel);
            box.Controls.Add(valueLabel);
            box.Controls.Add(spark);
            chip.Box = box;
            chip.TitleLabel = titleLabel;
            chip.Value = valueLabel;
            chips.Add(chip);
            chipsFlow.Controls.Add(box);
            return chip;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        private static long GetTotalPhysicalMemoryMb()
        {
            try
            {
                MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(mem)) return (long)(mem.ullTotalPhys / (1024UL * 1024UL));
            }
            catch { }
            return 0;
        }

        private void AddStaticChip(string title, string value)
        {
            CardPanel box = new CardPanel();
            box.Size = new Size(175, 66);
            box.Margin = new Padding(0, 0, 10, 8);
            box.LeftAccent = true;
            box.AccentColor = Theme.AccentSoft;
            box.BackColor = Theme.BgCard;

            Label titleLabel = new Label();
            titleLabel.Text = title;
            titleLabel.ForeColor = Theme.TextSecondary;
            titleLabel.Font = new Font("Segoe UI", 8f);
            titleLabel.AutoSize = false;
            titleLabel.Location = new Point(10, 6);
            titleLabel.Size = new Size(155, 16);

            Label valueLabel = new Label();
            valueLabel.Text = value;
            valueLabel.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            valueLabel.ForeColor = Theme.Accent;
            valueLabel.AutoSize = false;
            valueLabel.Location = new Point(8, 24);
            valueLabel.Size = new Size(160, 32);

            tips.SetToolTip(box, "Módulo de memória física detectado via tabela SMBIOS/DMI.");

            box.Controls.Add(titleLabel);
            box.Controls.Add(valueLabel);
            chipsFlow.Controls.Add(box);
        }

        private void BuildGrid()
        {
            channelGrid.RowCount = 1;
            channelGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
            string[] heads = new string[] { "Ventoinha", "Rotação", "Atual", "Velocidade manual", "Modo", "Sensor de temperatura", "Ações" };
            for (int c = 0; c < heads.Length; c++)
            {
                Label head = new Label();
                head.Text = heads[c];
                head.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
                head.ForeColor = Theme.TextSecondary;
                head.Dock = DockStyle.Fill;
                head.TextAlign = ContentAlignment.MiddleLeft;
                channelGrid.Controls.Add(head, c, 0);
            }

            uis.Clear();
            foreach (FanChannel ch in channels)
            {
                int row = channelGrid.RowCount;
                channelGrid.RowCount = row + 1;
                channelGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));

                ChannelUi ui = new ChannelUi();
                ui.Channel = ch;

                ui.Name = new ChannelNameLabel();
                ui.Name.Text = ch.Title;
                ui.Name.Dock = DockStyle.Fill;
                ui.Name.Margin = new Padding(2, 4, 8, 4);

                ui.Rpm = new Label();
                ui.Rpm.Text = "—";
                ui.Rpm.Dock = DockStyle.Fill;
                ui.Rpm.TextAlign = ContentAlignment.MiddleLeft;
                ui.Rpm.ForeColor = Theme.TextSecondary;
                ui.Rpm.Font = new Font("Segoe UI", 8.5f);

                ui.Pct = new Label();
                ui.Pct.Text = "—";
                ui.Pct.Dock = DockStyle.Fill;
                ui.Pct.TextAlign = ContentAlignment.MiddleLeft;
                ui.Pct.ForeColor = Theme.Accent;
                ui.Pct.Font = new Font("Segoe UI", 9f, FontStyle.Bold);

                ui.Slider = new DarkTrackBar();
                ui.Slider.Minimum = 0;
                ui.Slider.Maximum = 100;
                ui.Slider.Dock = DockStyle.Fill;
                ui.Slider.SmallChange = 1;
                ui.Slider.LargeChange = 5;
                ui.Slider.Margin = new Padding(2, 4, 8, 4);
                ui.Slider.Enabled = (ch.Mode == FanMode.Manual && !ReadOnlyEffective);
                tips.SetToolTip(ui.Slider, "Ativo apenas no modo Manual. No modo Automático a velocidade segue a curva.");
                EnableDoubleBuffering(ui.Rpm);
                EnableDoubleBuffering(ui.Pct);
                ui.Slider.Value = (int)Math.Round(ch.Manual);
                ui.Slider.Scroll += delegate
                {
                    if (syncing) return;
                    ch.Manual = ui.Slider.Value;
                    if (ch.Mode != FanMode.Manual)
                    {
                        syncing = true;
                        ui.Mode.SelectedIndex = (int)FanMode.Manual;
                        syncing = false;
                        ch.Mode = FanMode.Manual;
                    }
                    ApplyValue(ch, ch.Manual);
                    UpdateRow(ui);
                    MarkDirty();
                };

                ui.Mode = new DarkComboBox();
                ui.Mode.DropDownStyle = ComboBoxStyle.DropDownList;
                ui.Mode.Dock = DockStyle.Fill;
                ui.Mode.Items.Add("Automático");
                ui.Mode.Items.Add("Manual");
                ui.Mode.Items.Add("BIOS (padrão)");
                ui.Mode.SelectedIndex = (int)ch.Mode;
                ui.Mode.SelectedIndexChanged += delegate
                {
                    if (syncing) return;
                    ApplyModeChange(ui);
                };

                ui.Temp = new DarkComboBox();
                ui.Temp.DropDownStyle = ComboBoxStyle.DropDownList;
                ui.Temp.Dock = DockStyle.Fill;
                int selected = 0;
                for (int i = 0; i < tempSources.Count; i++)
                {
                    ui.Temp.Items.Add(tempSources[i].Text);
                    if (tempSources[i].Id == ch.TempSourceId) selected = i;
                }
                ui.Temp.SelectedIndex = selected;
                ui.Temp.SelectedIndexChanged += delegate
                {
                    if (syncing) return;
                    if (ui.Temp.SelectedIndex >= 0 && ui.Temp.SelectedIndex < tempSources.Count)
                    {
                        ch.TempSourceId = tempSources[ui.Temp.SelectedIndex].Id;
                        MarkDirty();
                    }
                };

                ui.EditCurveBtn = new ModernButton();
                ui.EditCurveBtn.Text = "Editar curva";
                ui.EditCurveBtn.Size = new Size(95, 26);
                ui.EditCurveBtn.Margin = new Padding(2, 6, 2, 4);
                FanChannel localCh = ch;
                ui.EditCurveBtn.Click += delegate
                {
                    int idx = channels.IndexOf(localCh);
                    if (idx >= 0 && idx < editChannelCombo.Items.Count)
                    {
                        editChannelCombo.SelectedIndex = idx;
                        SetEditing(idx);
                    }
                };
                tips.SetToolTip(ui.EditCurveBtn, "Seleciona a curva desta ventoinha para edição no painel abaixo");

                channelGrid.Controls.Add(ui.Name, 0, row);
                channelGrid.Controls.Add(ui.Rpm, 1, row);
                channelGrid.Controls.Add(ui.Pct, 2, row);
                channelGrid.Controls.Add(ui.Slider, 3, row);
                channelGrid.Controls.Add(ui.Mode, 4, row);
                channelGrid.Controls.Add(ui.Temp, 5, row);
                channelGrid.Controls.Add(ui.EditCurveBtn, 6, row);

                uis.Add(ui);
            }

            if (channels.Count == 0)
            {
                channelGrid.RowCount = 2;
                channelGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));
                Panel emptyPanel = new Panel();
                emptyPanel.Dock = DockStyle.Fill;
                emptyPanel.Margin = new Padding(0);

                Label none = new Label();
                none.Text = isAdmin
                    ? "Nenhuma ventoinha controlável detectada no hardware atual."
                    : "Nenhuma ventoinha disponível em modo somente leitura.";
                none.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                none.ForeColor = Theme.Hot;
                none.AutoSize = true;
                none.Location = new Point(6, 12);
                emptyPanel.Controls.Add(none);

                if (!isAdmin)
                {
                    ModernButton elevateBtn = new ModernButton();
                    elevateBtn.Text = "Abrir como Administrador";
                    elevateBtn.Primary = true;
                    elevateBtn.Size = new Size(180, 28);
                    elevateBtn.Location = new Point(none.Right + 20, 6);
                    elevateBtn.Click += delegate
                    {
                        Program.RestartAsAdmin(new string[0]);
                        Close();
                    };
                    emptyPanel.Controls.Add(elevateBtn);
                }

                channelGrid.Controls.Add(emptyPanel, 0, 1);
                channelGrid.SetColumnSpan(emptyPanel, 7);
            }
        }

        private void FillEditorCombo()
        {
            editChannelCombo.Items.Clear();
            foreach (FanChannel ch in channels) editChannelCombo.Items.Add(ch.Title);
            if (editChannelCombo.Items.Count > 0) editChannelCombo.SelectedIndex = 0;
            else SetEditing(-1);
        }

        private void BuildSensorTree()
        {
            sensorTree.Nodes.Clear();
            sensorNodes.Clear();
            sensorById.Clear();
            minMax.Clear();
            selectedSensor = null;
            sensorChart.Clear();
            sensorChart.Title = "Selecione um sensor";
            alertTargetLabel.Text = "Sensor: nenhum";

            foreach (IHardware hw in host.Hardware)
            {
                if (hw.Parent != null) continue;
                TreeNode hwNode = new TreeNode(hw.Name + "  [" + hw.HardwareType + "]");
                sensorTree.Nodes.Add(hwNode);
                AddHwToTree(hw, hwNode);
            }
            sensorTree.ExpandAll();
        }

        private void AddHwToTree(IHardware hw, TreeNode parent)
        {
            foreach (ISensor s in hw.Sensors)
            {
                TreeNode n = new TreeNode(s.Name);
                n.Tag = s;
                parent.Nodes.Add(n);
                string key = s.Identifier.ToString();
                sensorNodes[key] = n;
                sensorById[key] = s;
            }
            foreach (IHardware sub in hw.SubHardware)
            {
                TreeNode subNode = new TreeNode(sub.Name + "  [" + sub.HardwareType + "]");
                parent.Nodes.Add(subNode);
                AddHwToTree(sub, subNode);
            }
        }

        private void UpdateSensorTree()
        {
            foreach (KeyValuePair<string, TreeNode> kv in sensorNodes)
            {
                ISensor s = kv.Value.Tag as ISensor;
                if (s == null) continue;
                if (s.Value.HasValue)
                {
                    double v = s.Value.Value;
                    if (!minMax.ContainsKey(kv.Key))
                        minMax[kv.Key] = new double[] { v, v };
                    else
                    {
                        if (v < minMax[kv.Key][0]) minMax[kv.Key][0] = v;
                        if (v > minMax[kv.Key][1]) minMax[kv.Key][1] = v;
                    }
                }
                string unit = UnitFor(s.SensorType);
                string val = s.Value.HasValue ? s.Value.Value.ToString("0.##") : "—";
                string mn = minMax.ContainsKey(kv.Key) ? minMax[kv.Key][0].ToString("0.##") : "—";
                string mx = minMax.ContainsKey(kv.Key) ? minMax[kv.Key][1].ToString("0.##") : "—";
                string text = string.Format("{0}: {1} {2}   (min {3} / max {4})", s.Name, val, unit, mn, mx);
                if (kv.Value.Text != text) kv.Value.Text = text;
            }
        }

        private void ResetMinMax()
        {
            minMax.Clear();
            UpdateSensorTree();
        }

        private string UnitFor(SensorType t)
        {
            switch (t)
            {
                case SensorType.Temperature: return "°C";
                case SensorType.Fan: return "RPM";
                case SensorType.Voltage: return "V";
                case SensorType.Current: return "A";
                case SensorType.Power: return "W";
                case SensorType.Clock: return "MHz";
                case SensorType.Frequency: return "MHz";
                case SensorType.Load: return "%";
                case SensorType.Level: return "%";
                case SensorType.Data: return "GB";
                case SensorType.SmallData: return "MB";
                case SensorType.Throughput: return "B/s";
                default: return "";
            }
        }

        private void BuildInfoPanel()
        {
            infoPanel.Controls.Clear();
            int y = 12;
            Action<string, string> addLine = delegate(string label, string value)
            {
                Label l = new Label();
                l.Text = label;
                l.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                l.ForeColor = Theme.TextSecondary;
                l.AutoSize = false;
                l.Location = new Point(12, y);
                l.Size = new Size(180, 18);
                Label v = new Label();
                v.Text = (string.IsNullOrEmpty(value) ? "—" : value);
                v.Font = new Font("Segoe UI", 9f);
                v.ForeColor = Theme.TextPrimary;
                v.AutoSize = false;
                v.Location = new Point(196, y);
                v.Size = new Size(420, 18);
                infoPanel.Controls.Add(l);
                infoPanel.Controls.Add(v);
                y += 22;
            };

            Label title = new Label();
            title.Text = "Informações do sistema";
            title.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            title.ForeColor = Theme.TextPrimary;
            title.AutoSize = true;
            title.Location = new Point(12, y);
            infoPanel.Controls.Add(title);
            y += 30;

            SMBios smbios = null;
            try { smbios = host.Computer.SMBios; } catch { }
            if (smbios != null)
            {
                addLine("Sistema", smbios.System != null ? smbios.System.ManufacturerName + " " + smbios.System.ProductName : null);
                addLine("Versão do sistema", smbios.System != null ? smbios.System.Version : null);
                addLine("Placa-mãe", smbios.Board != null ? smbios.Board.ManufacturerName + " " + smbios.Board.ProductName : null);
                addLine("Versão da placa", smbios.Board != null ? smbios.Board.Version : null);
                addLine("BIOS", smbios.Bios != null ? smbios.Bios.Vendor + " " + smbios.Bios.Version : null);
                if (smbios.Bios != null && smbios.Bios.Date.HasValue)
                    addLine("Data do BIOS", smbios.Bios.Date.Value.ToString("dd/MM/yyyy"));
                if (smbios.Processors != null && smbios.Processors.Length > 0)
                {
                    var p = smbios.Processors[0];
                    addLine("Processador", p.ManufacturerName + " " + p.Version);
                    addLine("Soquete", p.SocketDesignation);
                    addLine("Núcleos / threads", p.CoreCount + " / " + p.ThreadCount);
                    addLine("Clock base / máx", p.ExternalClock + " MHz / " + p.MaxSpeed + " MHz");
                }
                if (smbios.MemoryDevices != null && smbios.MemoryDevices.Length > 0)
                {
                    long total = 0;
                    foreach (var m in smbios.MemoryDevices) total += m.Size;
                    long osTotalMb = GetTotalPhysicalMemoryMb();
                    if (osTotalMb > total) total = osTotalMb;
                    addLine("Memória instalada", (total / 1024).ToString() + " GB");
                    foreach (var m in smbios.MemoryDevices)
                    {
                        if (m.Size == 0) continue;
                        addLine("  Slot " + m.DeviceLocator, m.Size / 1024 + " GB  " + m.Speed + " MHz  " + m.ManufacturerName + " " + m.PartNumber);
                    }
                }
            }

            y += 8;
            Label t2 = new Label();
            t2.Text = "Hardware detectado";
            t2.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            t2.ForeColor = Theme.TextPrimary;
            t2.AutoSize = true;
            t2.Location = new Point(12, y);
            infoPanel.Controls.Add(t2);
            y += 30;

            foreach (IHardware hw in host.Hardware)
            {
                if (hw.Parent != null) continue;
                addLine(hw.Name, "[" + hw.HardwareType + "]");
                if (hw.Properties != null)
                {
                    foreach (KeyValuePair<string, string> kv in hw.Properties)
                    {
                        if (string.IsNullOrEmpty(kv.Value)) continue;
                        addLine("  " + kv.Key, kv.Value);
                    }
                }
            }

            y += 14;
            Label t3 = new Label();
            t3.Text = "Guia e Boas Práticas";
            t3.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            t3.ForeColor = Theme.TextPrimary;
            t3.AutoSize = true;
            t3.Location = new Point(12, y);
            infoPanel.Controls.Add(t3);
            y += 30;

            Action<string, string> addGuide = delegate(string topic, string desc)
            {
                int maxW = infoPanel.ClientSize.Width > 100 ? infoPanel.ClientSize.Width - 40 : 620;

                Label hl = new Label();
                hl.Text = topic;
                hl.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                hl.ForeColor = Theme.Accent;
                hl.AutoSize = true;
                hl.MaximumSize = new Size(maxW, 0);
                hl.Location = new Point(12, y);

                Label dl = new Label();
                dl.Text = desc;
                dl.Font = new Font("Segoe UI", 8.8f);
                dl.ForeColor = Theme.TextPrimary;
                dl.AutoSize = true;
                dl.MaximumSize = new Size(maxW, 0);
                dl.Location = new Point(12, y + hl.PreferredHeight + 4);

                infoPanel.Controls.Add(hl);
                infoPanel.Controls.Add(dl);
                y += hl.PreferredHeight + 4 + dl.PreferredHeight + 16;
            };

            addGuide("Como os sensores e ventoinhas são acessados",
                "O aplicativo utiliza a biblioteca LibreHardwareMonitorLib acoplada ao serviço de baixo nível PawnIO para leitura direta de registradores SuperIO na placa-mãe e chamadas de driver proprietário da GPU.");

            addGuide("Modos de operação das ventoinhas",
                "Automático: calcula continuamente a velocidade interpolando os pontos da curva térmica configurada.\nManual: fixa uma velocidade constante.\nBIOS: restaura a gerência de fábrica da placa-mãe.");

            addGuide("Boas práticas de curva e acústica",
                "Mantenha transições suaves entre 40°C e 75°C. Evite degraus muito íngremes para prevenir acelerações e desacelerações bruscas (efeito serra).");

            addGuide("GPU Hotspot vs GPU Core",
                "O Hotspot registra o ponto térmico mais elevado dentro do silício gráfico. É perfeitamente normal que opere entre 10°C e 20°C acima da temperatura média do núcleo da GPU.");

            addGuide("Proteção Térmica e Histerese",
                "Ao atingir o limite térmico de segurança (92°C CPU / 88°C GPU), as ventoinhas são forçadas em 100% PWM. O controle só é liberado quando a temperatura recua 5°C abaixo do limite.");
        }

        private void WriteDiagnostic()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Ventoinha | controle | sensor de rotacao | valor");
                foreach (FanChannel ch in channels)
                {
                    string tachId = ch.Tach != null ? ch.Tach.Identifier.ToString() : "NENHUM";
                    string value = ch.Tach != null && ch.Tach.Value.HasValue
                        ? ch.Tach.Value.Value.ToString("0")
                        : "sem leitura";
                    sb.AppendLine(ch.Title + " | " + ch.Key + " | " + tachId + " | " + value);
                }
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MonitorVentoinhas");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "sensores-encontrados.txt"), sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        private void OnTick()
        {
            if (loading) return;
            // Nao mexe no hardware nem redesenha a grade enquanto uma lista suspensa esta aberta,
            // senao o ComboBox perde o foco e fecha antes do usuario conseguir escolher.
            if (DarkComboBox.OpenDropdowns > 0) return;
            tick++;
            try
            {
                host.Refresh();
                UpdateChips();
                UpdateSensorTree();
                UpdateSelectedSensor();
                bool critical = ApplyControl();
                CheckAlerts();
                foreach (ChannelUi ui in uis) UpdateRow(ui);

                foreach (FanChannel ch in channels)
                {
                    if (ch.Verified || ch.VerifyTick < 0 || ch.Tach == null) continue;
                    if (tick - ch.VerifyTick < 2) continue;
                    ch.Verified = true;
                    float after = ch.Tach.Value.HasValue ? ch.Tach.Value.Value : -1f;
                    if (ch.VerifyRpmBefore >= 0 && after >= 0 &&
                        Math.Abs(after - ch.VerifyRpmBefore) < 40f)
                    {
                        ch.Responsive = false;
                        ch.Mode = FanMode.Bios;
                        try { ch.Control.SetDefault(); } catch { }
                        ch.Applied = -1;
                        foreach (ChannelUi ui in uis)
                        {
                            if (ui.Channel == ch)
                            {
                                syncing = true;
                                ui.Mode.SelectedIndex = (int)FanMode.Bios;
                                syncing = false;
                                ui.Slider.Enabled = false;
                            }
                        }
                        SetStatus("Ventoinha sem resposta: " + ch.Title + " voltou ao BIOS.", true);
                    }
                }

                float? cpuH = cpuTempSensor != null ? cpuTempSensor.Value : null;
                float? gpuH = gpuTempSensor != null ? gpuTempSensor.Value : null;

                if (settings.CsvLogging && (tick % 5) == 0)
                {
                    string csv = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "MonitorVentoinhas", "historico.csv");
                    if (cpuH.HasValue) CsvLogger.Append(csv, "CPU Package", cpuH.Value, "C", "leitura");
                    if (gpuH.HasValue) CsvLogger.Append(csv, "GPU Core", gpuH.Value, "C", "leitura");
                    foreach (FanChannel ch in channels)
                    {
                        if (ch.Tach != null && ch.Tach.Value.HasValue)
                            CsvLogger.Append(csv, ch.Title, ch.Tach.Value.Value, "RPM", "leitura");
                    }
                }

                if (settings.HistoryEnabled && (DateTime.Now - lastHistoryWrite).TotalSeconds >= 60)
                {
                    float cpuV = cpuH.HasValue ? cpuH.Value : 0f;
                    float gpuV = gpuH.HasValue ? gpuH.Value : 0f;
                    float maxRpm = 0f;
                    foreach (FanChannel ch in channels)
                        if (ch.Tach != null && ch.Tach.Value.HasValue && ch.Tach.Value.Value > maxRpm) maxRpm = ch.Tach.Value.Value;
                    HistoryStore.Append(settings, cpuV, gpuV, maxRpm);
                    lastHistoryWrite = DateTime.Now;
                    if ((tick % 3600) == 0) HistoryStore.Prune(settings);
                }

                string tt = "Monitor de Ventoinhas";
                if (cpuH.HasValue) tt += "  CPU " + cpuH.Value.ToString("0") + " C";
                if (gpuH.HasValue) tt += "  GPU " + gpuH.Value.ToString("0") + " C";
                if (tt.Length > 63) tt = tt.Substring(0, 63);
                trayIcon.Text = tt;

                UpdateMarker();
                clockLabel.Text = DateTime.Now.ToString("HH:mm:ss");
                if (thermalLocked && settings.ThermalGuard)
                {
                    SetStatus("PROTECAO TERMICA: ventoinhas em 100% ate a temperatura cair.", true);
                }
                else
                {
                    SetStatus("Monitorando " + channels.Count.ToString() +
                              (channels.Count == 1 ? " ventoinha" : " ventoinhas") +
                              "  intervalo " + (timer.Interval / 1000.0).ToString("0.0") + " s", false);
                }

                bool alarming = false;
                foreach (bool a in alertActive.Values) { if (a) { alarming = true; break; } }
                if (alarming) SetStatePill("ALERTA", Theme.Hot);
                else if (thermalLocked && settings.ThermalGuard) SetStatePill("PROTEÇÃO TÉRMICA", Theme.Warn);
                else if (ReadOnlyEffective) SetStatePill("SOMENTE LEITURA", Theme.Accent);
                else SetStatePill("MONITORANDO", Theme.Good);
            }
            catch (Exception ex)
            {
                Program.LogError(ex);
                SetStatus("Erro na leitura: " + ex.Message, true);
            }
        }

        private void UpdateChips()
        {
            foreach (TempChip chip in chips)
            {
                if (chip.IsDisk)
                {
                    UpdateDiskChip(chip);
                    continue;
                }
                if (chip.Sensor == null) continue;
                float? v = chip.Sensor.Value;
                if (!v.HasValue)
                {
                    if (chip.Value.Text != "—") chip.Value.Text = "—";
                    continue;
                }
                string text;
                if (chip.IsMemoryUsage && chip.TotalMemoryMb > 0)
                {
                    double totalGb = chip.TotalMemoryMb / 1024.0;
                    double usedGb = totalGb * v.Value / 100.0;
                    text = usedGb.ToString("0.#") + "/" + totalGb.ToString("0.#") + " GB";
                }
                else
                {
                    text = v.Value.ToString(chip.Format) + " " + chip.Unit;
                }
                if (chip.Value.Text != text) chip.Value.Text = text;
                if (v.Value >= chip.Hot) chip.Value.ForeColor = Theme.Hot;
                else if (v.Value >= chip.Warn) chip.Value.ForeColor = Theme.Warn;
                else chip.Value.ForeColor = Theme.Good;
                chip.History.Add(v.Value);
                if (chip.History.Count > 60) chip.History.RemoveAt(0);
                if (chip.Spark != null) chip.Spark.Invalidate();
            }
        }

        private void UpdateDiskChip(TempChip chip)
        {
            try
            {
                DriveInfo d = new DriveInfo(chip.DriveRoot);
                if (!d.IsReady)
                {
                    if (chip.Value.Text != "—") chip.Value.Text = "—";
                    return;
                }
                double totalGb = d.TotalSize / (1024.0 * 1024.0 * 1024.0);
                double freeGb = d.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
                double usedGb = totalGb - freeGb;
                double usedPct = totalGb > 0 ? (usedGb / totalGb * 100.0) : 0;
                string text = "Total: " + totalGb.ToString("0.#") + " GB  |  Usado: " + usedGb.ToString("0.#") + " GB\nLivre: " + freeGb.ToString("0.#") + " GB";
                if (chip.Value.Text != text) chip.Value.Text = text;
                if (usedPct >= chip.Hot) chip.Value.ForeColor = Theme.Hot;
                else if (usedPct >= chip.Warn) chip.Value.ForeColor = Theme.Warn;
                else chip.Value.ForeColor = Theme.Good;
            }
            catch
            {
                if (chip.Value.Text != "—") chip.Value.Text = "—";
            }
        }

        private void AdjustHeaderHeight()
        {
            if (headerPanel == null || chipsFlow == null) return;
            int minH = isAdmin ? 84 : 112;
            int w = chipsFlow.ClientSize.Width;
            if (w <= 0) w = headerPanel.ClientSize.Width - headerPanel.Padding.Horizontal;
            if (w <= 0) return;
            int avail = Math.Max(150, w - chipsFlow.Padding.Left - chipsFlow.Padding.Right - 10);
            foreach (Control c in chipsFlow.Controls)
            {
                int desired = c.Height >= 74 ? 230 : 175;
                int cw = Math.Min(desired, avail);
                if (c.Width != cw) c.Width = cw;
                foreach (Control child in c.Controls)
                {
                    if (child is Label) { child.Width = Math.Max(60, cw - 20); }
                    else if (child is Panel) { child.Width = Math.Max(60, cw - 20); }
                }
            }
            int needed = chipsFlow.GetPreferredSize(new Size(w, 0)).Height;
            needed += headerPanel.Padding.Vertical + (adminWarning.Visible ? adminWarning.Height : 0);
            int h = Math.Max(minH, needed);
            if (split != null)
            {
                int panel1H = split.Panel1.ClientSize.Height;
                if (panel1H > 0)
                {
                    int maxH = Math.Max(minH, panel1H - 140);
                    h = Math.Min(h, maxH);
                }
            }
            if (headerPanel.Height != h) headerPanel.Height = h;
        }

        private void AddCompositeTempSources()
        {
            TempSource maxCpuGpu = new TempSource();
            maxCpuGpu.Id = "composite:max_cpu_gpu";
            maxCpuGpu.Text = "Composto: máx(CPU, GPU)";
            maxCpuGpu.Sensor = null;
            tempSources.Add(maxCpuGpu);

            TempSource maxAll = new TempSource();
            maxAll.Id = "composite:max_cpu_gpu_hotspot";
            maxAll.Text = "Composto: máx(CPU, GPU, Hotspot)";
            maxAll.Sensor = null;
            tempSources.Add(maxAll);
        }

        private float? TempValue(string id)
        {
            if (id == null) return null;
            if (id.StartsWith("composite:", StringComparison.OrdinalIgnoreCase))
            {
                float? cpu = cpuTempSensor != null ? cpuTempSensor.Value : null;
                float? gpu = gpuTempSensor != null ? gpuTempSensor.Value : null;
                float? hot = null;
                foreach (TempSource ts in tempSources)
                {
                    if (ts.Sensor != null && ts.Text != null && ts.Text.IndexOf("Hotspot", StringComparison.OrdinalIgnoreCase) >= 0)
                    { hot = ts.Sensor.Value; break; }
                }
                float? max = null;
                Action<float?> consider = delegate(float? v) { if (v.HasValue && (!max.HasValue || v.Value > max.Value)) max = v; };
                consider(cpu); consider(gpu);
                if (id.IndexOf("hotspot", StringComparison.OrdinalIgnoreCase) >= 0) consider(hot);
                return max;
            }
            foreach (TempSource ts in tempSources)
            {
                if (ts.Id == id) return ts.Sensor != null ? ts.Sensor.Value : (float?)null;
            }
            return null;
        }

        private bool ApplyControl()
        {
            if (ReadOnlyEffective) return false;
            float cpuLimit = settings.ThermalCpuLimit;
            float gpuLimit = settings.ThermalGpuLimit;
            bool critical = false;
            float? cpu = cpuTempSensor != null ? cpuTempSensor.Value : null;
            float? gpu = gpuTempSensor != null ? gpuTempSensor.Value : null;
            if (settings.ThermalGuard)
            {
                if (cpu.HasValue && cpu.Value >= cpuLimit) critical = true;
                if (gpu.HasValue && gpu.Value >= gpuLimit) critical = true;
            }

            if (thermalLocked)
            {
                bool cool = true;
                if (cpu.HasValue && cpu.Value >= cpuLimit - 5f) cool = false;
                if (gpu.HasValue && gpu.Value >= gpuLimit - 5f) cool = false;
                if (cool) thermalLocked = false;
            }
            if (critical) thermalLocked = true;

            bool heartbeat = (tick % 10) == 0;

            foreach (FanChannel ch in channels)
            {
                if (ch.Control == null) continue;
                if (ch.Mode == FanMode.Bios) continue;
                if (!ch.Responsive) continue;

                float target;
                if (thermalLocked)
                {
                    target = ch.MaxPct;
                }
                else if (ch.Mode == FanMode.Manual)
                {
                    target = ch.Manual;
                }
                else
                {
                    float? t = TempValue(ch.TempSourceId);
                    if (!t.HasValue) continue;
                    target = FanCurves.Evaluate(ch.Curve, t.Value);
                }

                float clamped = ch.Clamp(target);
                int rounded = (int)Math.Round(clamped);
                if (ch.Applied < 0 || Math.Abs(rounded - ch.Applied) >= 2 || heartbeat)
                {
                    bool first = ch.Applied < 0;
                    float rpmBefore = (ch.Tach != null && ch.Tach.Value.HasValue) ? ch.Tach.Value.Value : -1f;
                    if (ApplyValue(ch, clamped) && first && ch.Tach != null)
                    {
                        ch.VerifyTick = tick;
                        ch.VerifyRpmBefore = rpmBefore;
                    }
                }
            }
            return thermalLocked;
        }

        private bool ApplyValue(FanChannel ch, float percent)
        {
            try
            {
                float value = ch.Clamp(percent);
                ch.Control.SetSoftware(value);
                ch.Applied = (int)Math.Round(value);
                return true;
            }
            catch (Exception ex)
            {
                ch.Applied = -1;
                SetStatus("Falha ao controlar " + ch.Title + ": " + ex.Message, true);
                return false;
            }
        }

        private void UpdateRow(ChannelUi ui)
        {
            FanChannel ch = ui.Channel;
            if (ch.Tach == null && ch.Hw != null && ch.ControlSensor != null)
            {
                ch.Tach = FindTach(ch.Hw, ch.ControlSensor);
            }
            float? rpm = ch.Tach != null ? ch.Tach.Value : null;
            string rpmText;
            if (ch.Tach == null)
            {
                rpmText = "Sem tacômetro (PWM)";
            }
            else if (rpm.HasValue)
            {
                rpmText = rpm.Value <= 0 ? "0 RPM (parada)" : rpm.Value.ToString("0") + " RPM";
            }
            else
            {
                rpmText = "Não detectado";
            }
            if (ui.Rpm.Text != rpmText) ui.Rpm.Text = rpmText;

            bool canManual = (ch.Mode == FanMode.Manual && !ReadOnlyEffective);
            if (ui.Slider.Enabled != canManual) ui.Slider.Enabled = canManual;

            string pctText;
            Color pctColor;
            if (ch.Mode == FanMode.Bios)
            {
                pctText = "BIOS";
                pctColor = Theme.TextSecondary;
            }
            else
            {
                float value = ch.Applied >= 0
                    ? ch.Applied
                    : (ch.Control.ControlMode == ControlMode.Software ? ch.Control.SoftwareValue : 0f);
                pctText = value.ToString("0") + "%";
                pctColor = Theme.Accent;
            }
            if (ui.Pct.Text != pctText) ui.Pct.Text = pctText;
            if (ui.Pct.ForeColor != pctColor) ui.Pct.ForeColor = pctColor;

            if (ui.Name != null)
            {
                Color dot = !ch.Responsive ? Theme.Hot
                    : (ch.Mode == FanMode.Bios ? Theme.TextSecondary : Theme.Good);
                if (ui.Name.DotColor != dot) ui.Name.DotColor = dot;
            }
        }

        private void UpdateMarker()
        {
            if (editing == null)
            {
                curvePanel.MarkerTemp = null;
                curvePanel.MarkerSpeed = null;
                return;
            }
            float? t = TempValue(editing.TempSourceId);
            curvePanel.MarkerTemp = t;
            float? speed = null;
            if (t.HasValue) speed = FanCurves.Evaluate(editing.Curve, t.Value);
            curvePanel.MarkerSpeed = speed;
        }

        private void SetEditing(int index)
        {
            if (index < 0 || index >= channels.Count)
            {
                editing = null;
                curvePanel.Points = null;
                hintLabel.Text = "";
                return;
            }
            editing = channels[index];
            curvePanel.Points = editing.Curve;
            hintLabel.Text = "Arraste os pontos · Duplo clique adiciona · Botão direito remove";
            UpdateMarker();
        }

        private void ApplyModeChange(ChannelUi ui)
        {
            FanChannel ch = ui.Channel;
            ch.Mode = (FanMode)ui.Mode.SelectedIndex;

            if (ch.Mode == FanMode.Bios)
            {
                try { ch.Control.SetDefault(); }
                catch (Exception ex) { SetStatus("Falha ao devolver " + ch.Title + " ao BIOS: " + ex.Message, true); }
                ch.Applied = -1;
                ui.Slider.Enabled = false;
            }
            else
            {
                ui.Slider.Enabled = true;
                ch.Applied = -1;
                if (ch.Mode == FanMode.Manual)
                {
                    syncing = true;
                    ui.Slider.Value = (int)Math.Round(ch.Manual);
                    syncing = false;
                    ApplyValue(ch, ch.Manual);
                }
            }
            UpdateRow(ui);
            MarkDirty();
        }

        private void RestoreAllToBios()
        {
            foreach (FanChannel ch in channels)
            {
                try { ch.Control.SetDefault(); }
                catch { }
                ch.Applied = -1;
            }
            foreach (ChannelUi ui in uis)
            {
                syncing = true;
                ui.Mode.SelectedIndex = (int)FanMode.Bios;
                syncing = false;
                ui.Channel.Mode = FanMode.Bios;
                UpdateRow(ui);
            }
            MarkDirty();
            SetStatus("Todas as ventoinhas voltaram ao controle do BIOS.", false);
        }

        private void AddCurvePoint()
        {
            if (editing == null) return;
            List<CurvePoint> pts = editing.Curve;
            if (pts.Count >= 12) return;
            float bestGap = -1f;
            float bestTemp = 0f;
            float prev = CurvePanel.MinTemp;
            for (int i = 0; i <= pts.Count; i++)
            {
                float next = i < pts.Count ? pts[i].Temp : CurvePanel.MaxTemp;
                float gap = next - prev;
                if (gap > bestGap)
                {
                    bestGap = gap;
                    bestTemp = prev + gap / 2f;
                }
                if (i < pts.Count) prev = pts[i].Temp;
            }
            pts.Add(new CurvePoint((float)Math.Round(bestTemp), (float)Math.Round(FanCurves.Evaluate(pts, bestTemp))));
            FanCurves.Normalize(pts);
            curvePanel.Invalidate();
            MarkDirty();
        }

        private void RemoveLastCurvePoint()
        {
            if (editing == null || editing.Curve.Count <= 2) return;
            editing.Curve.RemoveAt(editing.Curve.Count - 1);
            curvePanel.Invalidate();
            MarkDirty();
        }

        private void ResetCurve()
        {
            if (editing == null) return;
            editing.Curve.Clear();
            editing.Curve.AddRange(FanCurves.Default());
            curvePanel.Invalidate();
            MarkDirty();
        }

        private void CopyCurveToAll()
        {
            if (editing == null) return;
            foreach (FanChannel ch in channels)
            {
                if (ch == editing) continue;
                ch.Curve.Clear();
                foreach (CurvePoint p in editing.Curve) ch.Curve.Add(p.Clone());
            }
            MarkDirty();
            SetStatus("Curva copiada para todas as ventoinhas.", false);
        }

        /// <summary>Seleciona o sensor clicado na arvore e mostra seu historico.</summary>
        private void SelectSensor(ISensor sensor)
        {
            selectedSensor = sensor;
            sensorChart.Clear();
            if (sensor == null)
            {
                sensorChart.Title = "Selecione um sensor";
                sensorChart.Unit = "";
                sensorChart.AlertLimit = null;
                alertTargetLabel.Text = "Sensor: nenhum";
                return;
            }

            string id = sensor.Identifier.ToString();
            sensorChart.Title = sensor.Name;
            sensorChart.Unit = UnitFor(sensor.SensorType);
            alertTargetLabel.Text = "Sensor: " + sensor.Name;

            AlertRule rule = FindAlert(id);
            sensorChart.AlertLimit = rule != null && rule.Enabled ? (double?)rule.Limit : null;
            double cap = (double)alertLimitBox.Maximum;
            double limit = rule != null ? rule.Limit : DefaultAlertLimit(sensor.SensorType);
            alertLimitBox.Value = (decimal)Math.Max(0, Math.Min(cap, limit));
            alertEnabledCheck.Checked = rule != null && rule.Enabled;
        }

        private double DefaultAlertLimit(SensorType type)
        {
            switch (type)
            {
                case SensorType.Temperature: return 80;
                case SensorType.Load: return 90;
                case SensorType.Fan: return 1500;
                case SensorType.Power: return 200;
                case SensorType.Voltage: return 13;
                default: return 100;
            }
        }

        private void UpdateSelectedSensor()
        {
            if (selectedSensor == null || !selectedSensor.Value.HasValue) return;
            sensorChart.Add(selectedSensor.Value.Value);
        }

        private AlertRule FindAlert(string sensorId)
        {
            if (settings.Alerts == null) return null;
            foreach (AlertRule rule in settings.Alerts)
            {
                if (rule != null && rule.SensorId == sensorId) return rule;
            }
            return null;
        }

        private void CheckAlerts()
        {
            if (settings.Alerts == null || settings.Alerts.Count == 0) return;
            AlertEngine.Check(settings.Alerts,
                delegate(string id)
                {
                    ISensor sensor = null;
                    sensorById.TryGetValue(id, out sensor);
                    return sensor;
                },
                alertActive,
                delegate(AlertRule rule, double value, string eventName)
                {
                    string label = string.IsNullOrEmpty(rule.Name) ? "Sensor" : rule.Name;
                    string msg = eventName == "ALTO"
                        ? "ALERTA: " + label + " atingiu " + value.ToString("0.#") + " " + rule.Unit + " (limite " + rule.Limit.ToString("0.#") + ")"
                        : "Normalizado: " + label + " voltou a " + value.ToString("0.#") + " " + rule.Unit;
                    SetStatus(msg, eventName == "ALTO");
                    if (settings.NotifyAlerts)
                    {
                        try
                        {
                            trayIcon.ShowBalloonTip(3500, "Monitor de Ventoinhas", msg,
                                eventName == "ALTO" ? ToolTipIcon.Warning : ToolTipIcon.Info);
                            if (eventName == "ALTO") System.Media.SystemSounds.Exclamation.Play();
                        }
                        catch { }
                    }
                    if (settings.CsvLogging)
                    {
                        string csv = Path.Combine(
                            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                            "MonitorVentoinhas", "historico.csv");
                        CsvLogger.Append(csv, label, value, rule.Unit, eventName);
                    }
                    if (eventName == "ALTO" && rule.Action != null && rule.Action != "notify")
                    {
                        try
                        {
                            if (rule.Action == "profile" && !string.IsNullOrEmpty(rule.ActionArg))
                            {
                                BeginInvoke((MethodInvoker)delegate { ApplyProfile(rule.ActionArg); profileCombo.SelectedItem = rule.ActionArg; SetStatus("Alerta acionou perfil " + rule.ActionArg + ".", true); });
                            }
                            else if (rule.Action == "fullfan")
                            {
                                BeginInvoke((MethodInvoker)delegate {
                                    foreach (FanChannel ch in channels) { ch.Mode = FanMode.Manual; ch.Manual = 100f; }
                                    foreach (ChannelUi ui in uis) { ui.Mode.SelectedIndex = (int)FanMode.Manual; ui.Slider.Value = 100; }
                                    SetStatus("Alerta acionou 100% em todas as ventoinhas.", true);
                                });
                            }
                            else if (rule.Action == "command" && !string.IsNullOrEmpty(rule.ActionArg))
                            {
                                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c " + rule.ActionArg) { CreateNoWindow = true, UseShellExecute = false });
                            }
                            AppLog.Event("alert_action", rule.Action, label);
                        }
                        catch (Exception ex) { AppLog.Error("AlertAction", ex); }
                    }
                });
        }

        private void ApplyAlert()
        {
            if (selectedSensor == null)
            {
                SetStatus("Selecione um sensor na árvore antes de criar um alerta.", true);
                return;
            }
            string id = selectedSensor.Identifier.ToString();
            AlertRule rule = FindAlert(id);
            if (rule == null)
            {
                rule = new AlertRule();
                rule.SensorId = id;
                settings.Alerts.Add(rule);
            }
            rule.Name = selectedSensor.Name;
            rule.Unit = UnitFor(selectedSensor.SensorType);
            rule.Limit = (double)alertLimitBox.Value;
            rule.Enabled = alertEnabledCheck.Checked;
            alertActive[id] = false;
            sensorChart.AlertLimit = rule.Enabled ? (double?)rule.Limit : null;
            SaveSettings();
            SetStatus(rule.Enabled ? "Alerta ativado para " + rule.Name + "." : "Alerta desativado para " + rule.Name + ".", false);
        }

        private void RemoveAlert()
        {
            if (selectedSensor == null) return;
            string id = selectedSensor.Identifier.ToString();
            AlertRule rule = FindAlert(id);
            if (rule != null) settings.Alerts.Remove(rule);
            alertActive[id] = false;
            alertEnabledCheck.Checked = false;
            sensorChart.AlertLimit = null;
            SaveSettings();
            SetStatus("Alerta removido.", false);
        }

        private void ExportProfile()
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "Perfil JSON (*.json)|*.json";
            dlg.FileName = (profileCombo.SelectedItem != null ? profileCombo.SelectedItem.ToString() : "perfil") + ".json";
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                ProfileIo.Export(dlg.FileName, profileCombo.SelectedItem != null ? profileCombo.SelectedItem.ToString() : "Balanceado", channels);
                SetStatus("Perfil exportado.", false);
            }
            catch (Exception ex) { SetStatus("Falha ao exportar: " + ex.Message, true); }
        }

        private void ImportProfile()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Perfil JSON (*.json)|*.json";
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            string name;
            if (!ProfileIo.Import(dlg.FileName, channels, out name))
            {
                SetStatus("Arquivo de perfil invalido.", true);
                return;
            }
            syncing = true;
            foreach (ChannelUi ui in uis)
            {
                ui.Mode.SelectedIndex = (int)ui.Channel.Mode;
                ui.Slider.Value = (int)Math.Round(ui.Channel.Manual);
                ui.Slider.Enabled = ui.Channel.Mode != FanMode.Bios && !ReadOnlyEffective;
                for (int i = 0; i < tempSources.Count; i++)
                {
                    if (tempSources[i].Id == ui.Channel.TempSourceId) { ui.Temp.SelectedIndex = i; break; }
                }
            }
            syncing = false;
            if (editing != null) curvePanel.Points = editing.Curve;
            MarkDirty();
            SetStatus("Perfil importado: " + name + ".", false);
        }

        private void ExportFullConfig()
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "Configuração JSON (*.json)|*.json";
            dlg.FileName = "MonitorVentoinhas-config.json";
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                SaveSettings();
                using (FileStream fs = new FileStream(dlg.FileName, FileMode.Create, FileAccess.Write))
                {
                    var ser = new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(AppSettings));
                    ser.WriteObject(fs, settings);
                }
                SetStatus("Configuração completa exportada.", false);
                AppLog.Event("config", "Exportação completa de configuração", dlg.FileName);
            }
            catch (Exception ex) { SetStatus("Falha ao exportar configuração: " + ex.Message, true); }
        }

        private void ImportFullConfig()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Configuração JSON (*.json)|*.json";
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                AppSettings loaded;
                using (FileStream fs = new FileStream(dlg.FileName, FileMode.Open, FileAccess.Read))
                {
                    var ser = new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(AppSettings));
                    loaded = ser.ReadObject(fs) as AppSettings;
                }
                if (loaded == null) { SetStatus("Arquivo de configuração inválido.", true); return; }
                settings = loaded;
                if (settings.Channels == null) settings.Channels = new System.Collections.Generic.List<ChannelDto>();
                if (settings.Alerts == null) settings.Alerts = new System.Collections.Generic.List<AlertRule>();
                if (settings.AppProfiles == null) settings.AppProfiles = new System.Collections.Generic.List<AppProfileRule>();
                settings.Save();
                LoadSettings();
                ApplyTheme();
                ToggleOsd();
                SetStatus("Configuração completa importada.", false);
                AppLog.Event("config", "Importação completa de configuração", dlg.FileName);
            }
            catch (Exception ex) { SetStatus("Falha ao importar configuração: " + ex.Message, true); }
        }

        private void CheckForUpdate()
        {
            CheckForUpdate(false);
        }

        private void CheckForUpdate(bool silent)
        {
            if (silent)
            {
                // Verificacao de inicializacao em segundo plano para nao travar a janela.
                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                {
                    UpdateInfo found = UpdateChecker.Check();
                    if (found == null || !UpdateChecker.IsNewer(found)) return;
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate { ShowUpdatePrompt(found); });
                    }
                    catch { }
                });
                return;
            }

            UpdateInfo info = UpdateChecker.Check();
            if (info == null)
            {
                SetStatus("Não foi possível consultar o GitHub. Verifique a conexão.", true);
                return;
            }
            if (!UpdateChecker.IsNewer(info))
            {
                SetStatus("Você já está na versão mais recente (" + UpdateChecker.AppVersion + ").", false);
                return;
            }
            ShowUpdatePrompt(info);
        }

        private void ShowUpdatePrompt(UpdateInfo info)
        {
            if (info == null || IsDisposed) return;

            if (string.IsNullOrEmpty(info.DownloadUrl))
            {
                string pageMsg = "Nova versão " + info.Version + " disponível no GitHub.\n"
                    + "Versão instalada: " + UpdateChecker.AppVersion + ".\n\n"
                    + "É recomendada a instalação da versão mais recente.\n\n"
                    + info.Notes + "\n\nAbrir a página da release?";
                if (MessageBox.Show(this, pageMsg, "Atualização recomendada", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes) return;
                try { System.Diagnostics.Process.Start(info.Url); }
                catch (Exception ex) { SetStatus("Falha ao abrir a página: " + ex.Message, true); }
                return;
            }

            string msg = "Nova versão " + info.Version + " disponível no GitHub.\n"
                + "Versão instalada: " + UpdateChecker.AppVersion + ".\n\n"
                + "É recomendada a instalação da versão mais recente.\n\n"
                + info.Notes + "\n\nDeseja baixar e instalar agora?";
            if (MessageBox.Show(this, msg, "Atualização recomendada", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes) return;

            if (UpdateChecker.DownloadAndInstall(info, this))
            {
                SetStatus("Instalador iniciado. O aplicativo será fechado.", false);
                Close();
            }
            else
            {
                SetStatus("Não foi possível baixar ou iniciar o instalador.", true);
            }
        }

        private void ToggleOsd()
        {
            try
            {
                if (settings.OsdEnabled)
                {
                    if (osdForm == null || osdForm.IsDisposed)
                    {
                        osdForm = new OsdForm(settings, delegate()
                        {
                            System.Text.StringBuilder sb = new System.Text.StringBuilder();
                            if (settings.OsdShowCpu)
                            {
                                float? cpuT = cpuTempSensor != null ? cpuTempSensor.Value : null;
                                float? cpuL = cpuLoadSensor != null ? cpuLoadSensor.Value : null;
                                sb.AppendLine("CPU: " + (cpuL.HasValue ? cpuL.Value.ToString("0") + "%" : "N/D") + "  " + (cpuT.HasValue ? cpuT.Value.ToString("0") + "C" : "N/D"));
                            }
                            if (settings.OsdShowGpu)
                            {
                                float? gpuT = gpuTempSensor != null ? gpuTempSensor.Value : null;
                                float? gpuL = gpuLoadSensor != null ? gpuLoadSensor.Value : null;
                                sb.AppendLine("GPU: " + (gpuL.HasValue ? gpuL.Value.ToString("0") + "%" : "N/D") + "  " + (gpuT.HasValue ? gpuT.Value.ToString("0") + "C" : "N/D"));
                            }
                            if (settings.OsdShowRpm)
                            {
                                float rpm = 0f;
                                foreach (FanChannel ch in channels) if (ch.Tach != null && ch.Tach.Value.HasValue && ch.Tach.Value.Value > rpm) rpm = ch.Tach.Value.Value;
                                sb.AppendLine("FAN: " + (rpm > 0 ? rpm.ToString("0") + " RPM" : "N/D"));
                            }
                            if (settings.OsdShowFps)
                            {
                                int fps = DisplayInfo.GetFps();
                                sb.AppendLine("FPS: " + (fps > 0 ? fps.ToString() : "N/D"));
                            }
                            if (settings.OsdShowHdr)
                            {
                                sb.AppendLine("HDR: " + DisplayInfo.GetHdrStatus());
                            }
                            string txt = sb.ToString().TrimEnd();
                            return string.IsNullOrEmpty(txt) ? "OSD ativo" : txt;
                        });
                    }
                    if (!osdForm.Visible) osdForm.Show();
                }
                else
                {
                    if (osdForm != null && !osdForm.IsDisposed) osdForm.Hide();
                }
            }
            catch { }
        }

        private void GenerateHealthReport()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("<html><head><meta charset='utf-8'><title>Relatório de Saúde</title>");
                sb.AppendLine("<style>body{font-family:Segoe UI,Arial;margin:24px;background:#111;color:#eee} .ok{color:#4caf50}.warn{color:#ff9800}.bad{color:#f44336} table{border-collapse:collapse;width:100%;margin:12px 0} td,th{border:1px solid #444;padding:6px;text-align:left}</style></head><body>");
                sb.AppendLine("<h1>Relatório de Saúde - Monitor de Ventoinhas</h1>");
                sb.AppendLine("<p>Gerado em " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " - Versão " + UpdateChecker.AppVersion + "</p>");
                sb.AppendLine("<h2>Temperaturas atuais</h2><table><tr><th>Sensor</th><th>Valor</th></tr>");
                if (cpuTempSensor != null && cpuTempSensor.Value.HasValue) sb.AppendLine("<tr><td>CPU</td><td>" + cpuTempSensor.Value.Value.ToString("0.#") + " °C</td></tr>");
                if (gpuTempSensor != null && gpuTempSensor.Value.HasValue) sb.AppendLine("<tr><td>GPU</td><td>" + gpuTempSensor.Value.Value.ToString("0.#") + " °C</td></tr>");
                sb.AppendLine("</table>");
                sb.AppendLine("<h2>Ventoinhas</h2><table><tr><th>Ventoinha</th><th>Modo</th><th>RPM</th><th>Status</th></tr>");
                foreach (FanChannel ch in channels)
                {
                    string rpm = (ch.Tach != null && ch.Tach.Value.HasValue) ? ch.Tach.Value.Value.ToString("0") + " RPM" : "n/d";
                    string st = ch.Responsive ? "OK" : "Sem resposta";
                    string cls = ch.Responsive ? "ok" : "warn";
                    sb.AppendLine("<tr><td>" + (ch.Title ?? "").Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;") + "</td><td>" + ch.Mode + "</td><td>" + rpm + "</td><td class='" + cls + "'>" + st + "</td></tr>");
                }
                sb.AppendLine("</table>");
                sb.AppendLine("<h2>Alertas configurados</h2><table><tr><th>Sensor</th><th>Limite</th><th>Ativo</th></tr>");
                if (settings.Alerts != null)
                foreach (AlertRule rule in settings.Alerts)
                {
                    if (rule == null) continue;
                    sb.AppendLine("<tr><td>" + (rule.Name ?? rule.SensorId ?? "").Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;") + "</td><td>" + rule.Limit.ToString("0.#") + " " + (rule.Unit ?? "") + "</td><td>" + (rule.Enabled ? "Sim" : "Não") + "</td></tr>");
                }
                sb.AppendLine("</table>");
                sb.AppendLine("<p><em>Para diagnóstico completo, use Diagnóstico &gt; Stress test / validação.</em></p>");
                sb.AppendLine("</body></html>");
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonitorVentoinhas");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "relatorio-saude.html");
                File.WriteAllText(file, sb.ToString(), Encoding.UTF8);
                System.Diagnostics.Process.Start(file);
                SetStatus("Relatório de saúde gerado.", false);
            }
            catch (Exception ex) { SetStatus("Falha ao gerar relatório: " + ex.Message, true); }
        }

        private string CaptureMaintenanceSnapshot()
        {
            float? cpu = cpuTempSensor != null ? cpuTempSensor.Value : null;
            float? gpu = gpuTempSensor != null ? gpuTempSensor.Value : null;
            float rpm = 0; int fans = 0;
            foreach (FanChannel ch in channels) { if (ch.Tach != null && ch.Tach.Value.HasValue) { rpm += ch.Tach.Value.Value; fans++; } }
            return DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " | CPU=" + (cpu.HasValue ? cpu.Value.ToString("0") + "C" : "n/d") + " GPU=" + (gpu.HasValue ? gpu.Value.ToString("0") + "C" : "n/d") + " RPMmed=" + (fans > 0 ? (rpm / fans).ToString("0") : "n/d");
        }

        private void ShowMaintenanceReminder(bool forceShow)
        {
            try
            {
                DateTime last = DateTime.MinValue;
                if (!string.IsNullOrEmpty(settings.LastMaintenanceDate))
                    DateTime.TryParse(settings.LastMaintenanceDate, out last);
                int days = Math.Max(1, settings.MaintenanceIntervalDays);
                bool due = (DateTime.Now - last).TotalDays >= days;
                if (!forceShow && (!settings.MaintenanceReminders || !due)) return;
                string before = string.IsNullOrEmpty(settings.BeforeMaintenanceSnapshot) ? "(nenhum)" : settings.BeforeMaintenanceSnapshot;
                string after = string.IsNullOrEmpty(settings.AfterMaintenanceSnapshot) ? "(nenhum)" : settings.AfterMaintenanceSnapshot;
                string msg = "Manutenção preventiva" + (due ? " recomendada" : "") + ".\n\n" +
                    "Última manutenção: " + (last == DateTime.MinValue ? "nunca registrada" : last.ToString("yyyy-MM-dd")) + "\n" +
                    "Intervalo: " + days + " dias\n\n" +
                    "Snapshot antes: " + before + "\nSnapshot depois: " + after + "\n\n" +
                    "Sugestões: limpar poeira/filtros, verificar airflow, revisar pasta térmica se temperaturas subirem, conferir cabos e fixação dos coolers.\n\n" +
                    "Sim = registrar manutenção realizada hoje\nNão = registrar snapshot antes\nCancelar = fechar";
                DialogResult dr = MessageBox.Show(this, msg, "Manutenção", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Information);
                if (dr == DialogResult.Yes)
                {
                    settings.LastMaintenanceDate = DateTime.Now.ToString("yyyy-MM-dd");
                    settings.AfterMaintenanceSnapshot = CaptureMaintenanceSnapshot();
                    settings.Save();
                    SetStatus("Manutenção registrada.", false);
                }
                else if (dr == DialogResult.No)
                {
                    settings.BeforeMaintenanceSnapshot = CaptureMaintenanceSnapshot();
                    settings.Save();
                    SetStatus("Snapshot antes da manutenção registrado.", false);
                }
            }
            catch { }
        }

        private void ShowManual()
        {
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string[] candidates = new string[] {
                    Path.Combine(exeDir, "docs", "manual.html"),
                    Path.Combine(exeDir, "manual.html"),
                    Path.Combine(exeDir, "..", "docs", "manual.html"),
                    Path.Combine(exeDir, "..", "..", "docs", "manual.html")
                };
                string found = null;
                foreach (string c in candidates)
                {
                    try { string f = Path.GetFullPath(c); if (File.Exists(f)) { found = f; break; } } catch { }
                }
                if (found == null)
                {
                    MessageBox.Show(this, "Manual não encontrado. Reinstale o aplicativo ou verifique a pasta docs.", "Manual", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                System.Diagnostics.Process.Start(found);
                AppLog.Event("help", "Manual aberto", found);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Não foi possível abrir o manual: " + ex.Message, "Manual", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowAbout()
        {
            string text = "Nome do software: Monitor de Ventoinhas\n"
                + "Versão: " + UpdateChecker.AppVersion + "\n"
                + "Data de publicação: " + UpdateChecker.AppDate + "\n"
                + "Autor: " + UpdateChecker.AppAuthor;
            MessageBox.Show(this, text, "Sobre - Monitor de Ventoinhas", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>Bloqueia todos os controles que alteram ventoinhas no modo somente leitura.</summary>
        private void ApplyReadOnly()
        {
            bool ro = ReadOnlyEffective;
            readOnlyCheck.Enabled = isAdmin;
            editChannelCombo.Enabled = !ro;
            profileCombo.Enabled = !ro;
            guardCheck.Enabled = !ro;
            cpuLimitBox.Enabled = !ro;
            gpuLimitBox.Enabled = !ro;
            curvePanel.Enabled = !ro;
            biosAllBtn.Enabled = !ro;
            biosAllItem.Enabled = !ro;
            importBtn.Enabled = !ro;
            importProfileItem.Enabled = !ro;
            addPtBtn.Enabled = !ro;
            removePtBtn.Enabled = !ro;
            resetPtBtn.Enabled = !ro;
            copyCurveBtn.Enabled = !ro;
            foreach (ChannelUi ui in uis)
            {
                ui.Mode.Enabled = !ro;
                ui.Temp.Enabled = !ro;
                ui.Slider.Enabled = !ro && ui.Channel.Mode != FanMode.Bios && ui.Channel.Responsive;
            }
        }

        private void MarkDirty()
        {
            if (loading) return;
            SaveSettings();
        }

        private void SetStatus(string text, bool error)
        {
            if (statusLabel.Text != text) statusLabel.Text = text;
            Color color = error ? Theme.Hot : Theme.TextSecondary;
            if (statusLabel.ForeColor != color) statusLabel.ForeColor = color;
        }

        private void SetStatePill(string text, Color color)
        {
            if (statePill.Text != text) statePill.Text = text;
            if (statePill.PillColor != color) statePill.PillColor = color;
        }

        private void CheckGameProfile()
        {
            if (ReadOnlyEffective || loading || syncing) return;

            bool autoGame = settings.AutoGameProfile != false;
            string foreground = GameWatcher.GetForegroundProcessName();
            string foregroundPath = "";
            try { if (!string.IsNullOrEmpty(foreground)) foreach (var p in System.Diagnostics.Process.GetProcessesByName(foreground)) { try { foregroundPath = p.MainModule.FileName ?? ""; } catch { } finally { p.Dispose(); } if (!string.IsNullOrEmpty(foregroundPath)) break; } } catch { }
            string matchedProfile = null;
            string matchedProcess = null;
            AppProfileRule matchedRule = ProfileService.MatchRule(settings.AppProfiles, foreground, foregroundPath);
            if (matchedRule != null)
            {
                matchedProfile = string.IsNullOrEmpty(matchedRule.Profile) ? "Desempenho" : matchedRule.Profile;
                matchedProcess = foreground ?? matchedRule.ProcessName;
            }

            bool fullscreenGame = false;
            string fullscreenProcess = null;
            if (matchedProfile == null && autoGame)
                fullscreenGame = GameWatcher.IsFullscreenForeground(out fullscreenProcess);

            bool shouldActivate = matchedProfile != null || fullscreenGame;
            string targetProfile = matchedProfile != null ? matchedProfile : "Desempenho";
            string reason = matchedProfile != null
                ? "Aplicativo detectado (" + matchedProcess + ")"
                : "Jogo detectado (" + fullscreenProcess + ")";

            if (shouldActivate && !gameProfileActive)
            {
                profileBeforeGame = profileCombo.SelectedItem != null
                    ? profileCombo.SelectedItem.ToString()
                    : settings.Profile;
                gameProfileActive = true;
                ApplyProfile(targetProfile);
                if (profileCombo.SelectedItem == null || profileCombo.SelectedItem.ToString() != targetProfile)
                    profileCombo.SelectedItem = targetProfile;
                SetStatus(reason + ": perfil " + targetProfile + " aplicado.", false);
            }
            else if (!shouldActivate && gameProfileActive)
            {
                gameProfileActive = false;
                string restore = string.IsNullOrEmpty(profileBeforeGame) ? "Balanceado" : profileBeforeGame;
                ApplyProfile(restore);
                if (profileCombo.SelectedItem == null || profileCombo.SelectedItem.ToString() != restore)
                    profileCombo.SelectedItem = restore;
                SetStatus("Perfil automático encerrado: perfil " + restore + " restaurado.", false);
            }
        }

        private void ApplyProfile(string name)
        {
            if (loading || syncing) return;
            if (name == null) name = "Balanceado";
            List<CurvePoint> template = FanProfiles.Para(name);
            foreach (FanChannel ch in channels)
            {
                ch.Curve.Clear();
                foreach (CurvePoint p in template) ch.Curve.Add(p.Clone());
            }
            settings.Profile = name;
            if (editing != null) curvePanel.Invalidate();
            MarkDirty();
        }

        private void ApplyAutostart(bool on)
        {
            string exe = Application.ExecutablePath;
            try
            {
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = "schtasks.exe";
                if (on)
                    psi.Arguments = "/create /tn \"MonitorVentoinhas\" /tr \"\\\"" + exe + "\\\"\" /sc onlogon /rl highest /f";
                else
                    psi.Arguments = "/delete /tn \"MonitorVentoinhas\" /f";
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
                System.Diagnostics.Process.Start(psi);
            }
            catch { }
        }

        private void ShowFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void LoadSettings()
        {
            loading = true;
            settings = AppSettings.Load();
            guardCheck.Checked = settings.ThermalGuard;
            cpuLimitBox.Value = (decimal)Math.Max(60, Math.Min(100, settings.ThermalCpuLimit));
            gpuLimitBox.Value = (decimal)Math.Max(60, Math.Min(100, settings.ThermalGpuLimit));
            autostartCheck.Checked = settings.StartWithWindows;
            Theme.Dark = settings.DarkMode;
            darkCheck.Checked = settings.DarkMode;
            readOnlyCheck.Checked = ReadOnlyEffective;
            csvCheck.Checked = settings.CsvLogging;
            autoGameItem.Checked = settings.AutoGameProfile != false;
            notifyAlertsItem.Checked = settings.NotifyAlerts;
            osdItem.Checked = settings.OsdEnabled;
            alertEnabledCheck.Checked = false;
            foreach (AlertRule rule in settings.Alerts)
            {
                if (rule == null || !rule.Enabled) continue;
                alertActive[rule.SensorId] = false;
                TreeNode node = null;
                if (sensorNodes.TryGetValue(rule.SensorId, out node) && node.Tag is ISensor)
                {
                    ISensor s = (ISensor)node.Tag;
                    if (selectedSensor == null)
                    {
                        selectedSensor = s;
                        sensorTree.SelectedNode = node;
                        SelectSensor(s);
                    }
                }
            }
            profileCombo.SelectedIndex = Math.Max(0, Array.IndexOf(FanProfiles.Nomes(), settings.Profile));
            if (profileCombo.SelectedIndex < 0) profileCombo.SelectedIndex = 1;
            foreach (FanChannel ch in channels)
            {
                ChannelDto dto = settings.Find(ch.Key);
                if (dto == null) continue;
                ch.Mode = (FanMode)dto.Mode;
                ch.Manual = dto.Manual;
                if (dto.TempSource != null) ch.TempSourceId = dto.TempSource;
                if (dto.Curve != null && dto.Curve.Count >= 2)
                {
                    ch.Curve.Clear();
                    foreach (CurveDto cd in dto.Curve) ch.Curve.Add(new CurvePoint(cd.T, cd.S));
                    FanCurves.Normalize(ch.Curve);
                }
            }

            foreach (ChannelUi ui in uis)
            {
                syncing = true;
                ui.Mode.SelectedIndex = (int)ui.Channel.Mode;
                ui.Slider.Value = (int)Math.Round(ui.Channel.Manual);
                ui.Slider.Enabled = ui.Channel.Mode != FanMode.Bios;
                for (int i = 0; i < tempSources.Count; i++)
                {
                    if (tempSources[i].Id == ui.Channel.TempSourceId)
                    {
                        ui.Temp.SelectedIndex = i;
                        break;
                    }
                }
                syncing = false;
            }

            loading = false;
            if (editing != null) curvePanel.Points = editing.Curve;
            ApplyReadOnly();
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            Theme.ApplyToForm(this);
            MenuTheme.Apply();
            foreach (Control c in Controls) Theme.ApplyToControl(c);
            headerPanel.BackColor = Theme.BgForm;
            chipsFlow.BackColor = Color.Transparent;
            if (configForm != null && !configForm.IsDisposed)
            {
                Theme.ApplyToForm(configForm);
                foreach (Control c in configForm.Controls) Theme.ApplyToControl(c);
                configForm.Invalidate();
            }
            statusLabel.ForeColor = Theme.TextPrimary;
            clockLabel.ForeColor = Theme.TextSecondary;
            if (trayMenu != null) trayMenu.Refresh();
        }

        private void ShowConfig()
        {
            if (configForm == null || configForm.IsDisposed) return;
            Theme.ApplyToForm(configForm);
            foreach (Control c in configForm.Controls) Theme.ApplyToControl(c);
            configForm.ShowDialog(this);
        }

        private void SaveSettings()
        {
            if (loading) return;
            settings.Channels.Clear();
            foreach (FanChannel ch in channels)
            {
                ChannelDto dto = new ChannelDto();
                dto.Id = ch.Key;
                dto.Mode = (int)ch.Mode;
                dto.Manual = ch.Manual;
                dto.TempSource = ch.TempSourceId;
                dto.Curve = new List<CurveDto>();
                foreach (CurvePoint p in ch.Curve)
                {
                    CurveDto cd = new CurveDto();
                    cd.T = p.Temp;
                    cd.S = p.Speed;
                    dto.Curve.Add(cd);
                }
                settings.Channels.Add(dto);
            }
            settings.IntervalMs = timer.Interval;
            settings.ThermalGuard = guardCheck.Checked;
            settings.ThermalCpuLimit = (float)cpuLimitBox.Value;
            settings.ThermalGpuLimit = (float)gpuLimitBox.Value;
            settings.StartWithWindows = autostartCheck.Checked;
            settings.DarkMode = darkCheck.Checked;
            if (isAdmin) settings.ReadOnlyMode = readOnlyCheck.Checked;
            settings.CsvLogging = csvCheck.Checked;
            if (settings.Alerts == null) settings.Alerts = new List<AlertRule>();
            settings.Profile = profileCombo.SelectedItem != null ? profileCombo.SelectedItem.ToString() : "Balanceado";
            settings.AutoGameProfile = autoGameItem.Checked;
            settings.Save();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try
            {
                timer.Stop();
                gameTimer.Stop();
                updateTimer.Stop();
                SaveSettings();
                foreach (FanChannel ch in channels)
                {
                    try { ch.Control.SetDefault(); }
                    catch { }
                }
                host.Dispose();
                try { if (osdForm != null && !osdForm.IsDisposed) osdForm.Close(); } catch { }
                trayIcon.Visible = false;
                trayIcon.Dispose();
            }
            catch { }
            base.OnFormClosing(e);
        }
    }
}