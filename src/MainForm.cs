using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace AUSTFlow
{
    /// <summary>
    /// AUST-Flow 全适配版主窗口（支持移动/电信/联通/教职工/访客，高 DPI 自适应可缩放）
    /// </summary>
    public sealed class MainForm : Form
    {
        private readonly AppConfig _config;
        private readonly NetworkMonitor _monitor;
        private bool _allowShowForm;
        private float _dpiScale = 1.0f;

        // 状态区控件
        private Panel _statusDot;
        private Label _lblStatusTitle;
        private Label _lblStatusDetail;
        private Label _lblMetaInfo;
        private Button _btnCheckNow;

        // 配置区控件
        private ComboBox _cmbCarrier;
        private Label _lblAccountTitle;
        private Label _lblPasswordTitle;
        private TextBox _txtAccount;
        private TextBox _txtPassword;
        private TextBox _txtGateway;
        private Label _lblSuffixBadge;
        private Label _lblPwdHint;
        private LinkLabel _lnkGuestPortal;
        private CheckBox _chkAutoStart;
        private CheckBox _chkQuietTray;
        private CheckBox _chkNotify;
        private Button _btnSave;

        // 日志控件
        private TextBox _txtLog;

        // 托盘控件
        private NotifyIcon _trayIcon;
        private ToolStripMenuItem _trayAutoStartItem;
        private bool _allowExit;

        private static readonly Color BgPage = Color.FromArgb(245, 247, 251);
        private static readonly Color BgCard = Color.White;
        private static readonly Color BorderSubtle = Color.FromArgb(226, 232, 240);
        private static readonly Color TextPrimary = Color.FromArgb(23, 33, 51);
        private static readonly Color TextSecondary = Color.FromArgb(100, 116, 139);
        private static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);
        private static readonly Color StatusGreen = Color.FromArgb(22, 163, 74);
        private static readonly Color StatusAmber = Color.FromArgb(217, 119, 6);
        private static readonly Color StatusRed = Color.FromArgb(220, 38, 38);

        public MainForm(bool startInBackground)
        {
            _allowShowForm = !startInBackground;
            _config = ConfigManager.LoadConfig();
            string password = ConfigManager.LoadPassword();

            using (Graphics g = CreateGraphics())
            {
                _dpiScale = Math.Max(1.0f, g.DpiX / 96.0f);
            }

            InitializeUi(password);
            InitializeTray();

            if (startInBackground)
            {
                ShowInTaskbar = false;
                WindowState = FormWindowState.Minimized;
            }

            _monitor = new NetworkMonitor(_config, password);
            _monitor.StateChanged += OnMonitorStateChanged;
            _monitor.LogEmitted += OnMonitorLogEmitted;
            _monitor.ReconnectNotified += OnReconnectNotified;
            _monitor.Start();
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _dpiScale);
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!_allowShowForm)
            {
                if (!IsHandleCreated) CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Program.ShowWindowMessage)
            {
                ShowAndActivate();
                return;
            }
            base.WndProc(ref m);
        }

        private void InitializeUi(string loadedPassword)
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = "AUST-Flow · 安徽理工大学校园网无感连网";
            ClientSize = new Size(S(640), S(700));
            MinimumSize = new Size(S(560), S(620));
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgPage;
            Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular);
            DoubleBuffered = true;

            Icon appIcon = LoadAppIcon();
            if (appIcon != null) Icon = appIcon;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(S(16), S(14), S(16), S(14)),
                BackColor = BgPage
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Controls.Add(root);

            root.Controls.Add(BuildStatusCard(), 0, 0);
            root.Controls.Add(BuildConfigCard(loadedPassword), 0, 1);
            root.Controls.Add(BuildLogCard(), 0, 2);

            FormClosing += OnMainFormClosing;
        }

        private Panel BuildStatusCard()
        {
            Panel card = CreateCard(new Padding(S(16), S(14), S(16), S(14)), new Padding(0, 0, 0, S(12)));

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 3,
                RowCount = 3,
                BackColor = BgCard
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(24)));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _statusDot = new Panel
            {
                Size = new Size(S(14), S(14)),
                Margin = new Padding(0, S(7), S(6), 0),
                BackColor = BgCard,
                Tag = StatusAmber
            };
            _statusDot.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color c = (_statusDot.Tag is Color) ? (Color)_statusDot.Tag : StatusAmber;
                using (var br = new SolidBrush(c))
                {
                    e.Graphics.FillEllipse(br, 0, 0, _statusDot.Width - 1, _statusDot.Height - 1);
                }
            };
            layout.Controls.Add(_statusDot, 0, 0);

            _lblStatusTitle = new Label
            {
                Text = "正在检测校园网状态...",
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold),
                ForeColor = TextPrimary,
                Margin = new Padding(0, 0, S(10), S(2))
            };
            layout.Controls.Add(_lblStatusTitle, 1, 0);

            _btnCheckNow = new Button
            {
                Text = "立即检测",
                Size = new Size(S(104), S(38)),
                BackColor = AccentBlue,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Margin = new Padding(S(8), S(2), 0, 0)
            };
            _btnCheckNow.FlatAppearance.BorderSize = 0;
            _btnCheckNow.Click += (s, e) => _monitor.TriggerManualCheck();
            layout.Controls.Add(_btnCheckNow, 2, 0);
            layout.SetRowSpan(_btnCheckNow, 2);

            _lblStatusDetail = new Label
            {
                Text = "网关 " + _config.AuthHost + " · " + _config.Carrier.DisplayName,
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 9F),
                ForeColor = TextSecondary,
                Margin = new Padding(0, S(2), S(10), S(10))
            };
            layout.Controls.Add(_lblStatusDetail, 1, 1);

            _lblMetaInfo = new Label
            {
                Text = "账号：-    IP：-    上次检测：-",
                Dock = DockStyle.Fill,
                AutoSize = false,
                Height = S(28),
                Font = new Font("Microsoft YaHei UI", 8.8F),
                ForeColor = Color.FromArgb(71, 85, 105),
                BackColor = Color.FromArgb(248, 250, 252),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(S(8), 0, S(8), 0),
                Margin = new Padding(0, S(2), 0, 0)
            };
            layout.Controls.Add(_lblMetaInfo, 0, 2);
            layout.SetColumnSpan(_lblMetaInfo, 3);

            card.Controls.Add(layout);
            return card;
        }

        private Panel BuildConfigCard(string loadedPassword)
        {
            Panel card = CreateCard(new Padding(S(16), S(14), S(16), S(14)), new Padding(0, 0, 0, S(12)));

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 3,
                RowCount = 7,
                BackColor = BgCard
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            for (int i = 0; i < 7; i++)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }

            var lblCfgTitle = new Label
            {
                Text = "认证配置（全适配：移动 / 电信 / 联通 / 教职工 / 访客）",
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 9.8F, FontStyle.Bold),
                ForeColor = TextPrimary,
                Margin = new Padding(0, 0, 0, S(12))
            };
            layout.Controls.Add(lblCfgTitle, 0, 0);
            layout.SetColumnSpan(lblCfgTitle, 3);

            // 1. 运营商/出口选择行
            var lblCarrier = new Label
            {
                Text = "认证出口",
                AutoSize = true,
                ForeColor = TextSecondary,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, S(4), S(10), S(10))
            };
            layout.Controls.Add(lblCarrier, 0, 1);

            _cmbCarrier = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Margin = new Padding(0, 0, S(8), S(10))
            };
            foreach (CarrierProfile p in CarrierProfile.All)
            {
                _cmbCarrier.Items.Add(p);
            }
            _cmbCarrier.SelectedItem = _config.Carrier;
            if (_cmbCarrier.SelectedIndex < 0) _cmbCarrier.SelectedIndex = 0;
            _cmbCarrier.SelectedIndexChanged += (s, e) => UpdateCarrierLabels();
            layout.Controls.Add(_cmbCarrier, 1, 1);

            _lnkGuestPortal = new LinkLabel
            {
                Text = "打开认证网页",
                AutoSize = true,
                LinkColor = AccentBlue,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, S(4), 0, S(10))
            };
            _lnkGuestPortal.Click += (s, e) =>
            {
                string host = string.IsNullOrWhiteSpace(_txtGateway.Text) ? AppConfig.DefaultGatewayHost : _txtGateway.Text.Trim();
                try { Process.Start("http://" + host + "/"); } catch { }
            };
            layout.Controls.Add(_lnkGuestPortal, 2, 1);

            // 2. 账号行
            _lblAccountTitle = new Label
            {
                Text = "学(工)号",
                AutoSize = true,
                ForeColor = TextSecondary,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, S(4), S(10), S(10))
            };
            layout.Controls.Add(_lblAccountTitle, 0, 2);

            _txtAccount = new TextBox
            {
                Dock = DockStyle.Fill,
                Text = _config.CleanAccount,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 0, S(8), S(10))
            };
            layout.Controls.Add(_txtAccount, 1, 2);

            _lblSuffixBadge = new Label
            {
                Text = _config.Carrier.Suffix,
                AutoSize = true,
                ForeColor = AccentBlue,
                BackColor = Color.FromArgb(239, 246, 255),
                Padding = new Padding(S(10), S(4), S(10), S(4)),
                Anchor = AnchorStyles.Left,
                Font = new Font("Microsoft YaHei UI", 8.8F, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, S(10))
            };
            layout.Controls.Add(_lblSuffixBadge, 2, 2);

            // 3. 密码行
            _lblPasswordTitle = new Label
            {
                Text = "密码",
                AutoSize = true,
                ForeColor = TextSecondary,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, S(4), S(10), S(10))
            };
            layout.Controls.Add(_lblPasswordTitle, 0, 3);

            _txtPassword = new TextBox
            {
                Dock = DockStyle.Fill,
                UseSystemPasswordChar = true,
                BorderStyle = BorderStyle.FixedSingle,
                Text = string.Empty,
                Margin = new Padding(0, 0, S(8), S(10))
            };
            layout.Controls.Add(_txtPassword, 1, 3);

            _lblPwdHint = new Label
            {
                Text = string.IsNullOrEmpty(loadedPassword) ? "请输入密码" : "已安全保存（留空不变）",
                AutoSize = true,
                ForeColor = string.IsNullOrEmpty(loadedPassword) ? StatusRed : StatusGreen,
                Font = new Font("Microsoft YaHei UI", 8.5F),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, S(4), 0, S(10))
            };
            layout.Controls.Add(_lblPwdHint, 2, 3);

            // 4. 网关地址行
            var lblGateway = new Label
            {
                Text = "认证网关",
                AutoSize = true,
                ForeColor = TextSecondary,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, S(4), S(10), S(10))
            };
            layout.Controls.Add(lblGateway, 0, 4);

            _txtGateway = new TextBox
            {
                Dock = DockStyle.Fill,
                Text = _config.AuthHost,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 0, S(8), S(10))
            };
            layout.Controls.Add(_txtGateway, 1, 4);

            var lblGatewayHint = new Label
            {
                Text = "默认 10.255.0.19",
                AutoSize = true,
                ForeColor = TextSecondary,
                Font = new Font("Microsoft YaHei UI", 8.5F),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, S(4), 0, S(10))
            };
            layout.Controls.Add(lblGatewayHint, 2, 4);

            // 5. 选项复选框行
            var optionsFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                WrapContents = true,
                BackColor = BgCard,
                Margin = new Padding(0, S(2), 0, S(10))
            };

            _chkAutoStart = new CheckBox
            {
                Text = "开机静默自启",
                AutoSize = true,
                Checked = ConfigManager.IsAutoStartEnabled(),
                ForeColor = TextPrimary,
                Margin = new Padding(0, 0, S(18), S(4))
            };
            _chkQuietTray = new CheckBox
            {
                Text = "托盘安静模式",
                AutoSize = true,
                Checked = _config.QuietTrayMode,
                ForeColor = TextPrimary,
                Margin = new Padding(0, 0, S(18), S(4))
            };
            _chkNotify = new CheckBox
            {
                Text = "重连成功通知",
                AutoSize = true,
                Checked = _config.NotifyOnReconnect,
                ForeColor = TextPrimary,
                Margin = new Padding(0, 0, 0, S(4))
            };
            optionsFlow.Controls.Add(_chkAutoStart);
            optionsFlow.Controls.Add(_chkQuietTray);
            optionsFlow.Controls.Add(_chkNotify);
            layout.Controls.Add(optionsFlow, 0, 5);
            layout.SetColumnSpan(optionsFlow, 3);

            // 6. 保存按钮行
            _btnSave = new Button
            {
                Text = "保存配置并立即检测",
                Dock = DockStyle.Fill,
                Height = S(38),
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold),
                Margin = new Padding(0, S(2), 0, 0)
            };
            _btnSave.FlatAppearance.BorderSize = 0;
            _btnSave.Click += (s, e) => SaveSettings();
            layout.Controls.Add(_btnSave, 0, 6);
            layout.SetColumnSpan(_btnSave, 3);

            UpdateCarrierLabels();
            card.Controls.Add(layout);
            return card;
        }

        private void UpdateCarrierLabels()
        {
            CarrierProfile p = (_cmbCarrier.SelectedItem as CarrierProfile) ?? CarrierProfile.All[0];
            _lblAccountTitle.Text = p.AccountLabel;
            _lblPasswordTitle.Text = p.PasswordLabel;
            _lblSuffixBadge.Text = p.Suffix;
            _lnkGuestPortal.Text = p.IsGuest ? "去网页获取短信密码" : "打开认证网页";
        }

        private Panel BuildLogCard()
        {
            Panel card = CreateCard(new Padding(S(16), S(12), S(16), S(14)), new Padding(0));
            card.Dock = DockStyle.Fill;
            card.AutoSize = false;

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = BgCard
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var lblLogTitle = new Label
            {
                Text = "实时运行日志",
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold),
                ForeColor = TextPrimary,
                Margin = new Padding(0, 0, 0, S(8))
            };
            layout.Controls.Add(lblLogTitle, 0, 0);

            var lnkOpenDir = new LinkLabel
            {
                Text = "打开数据目录",
                AutoSize = true,
                LinkColor = AccentBlue,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(S(8), S(1), 0, S(8))
            };
            lnkOpenDir.Click += (s, e) =>
            {
                try { Process.Start("explorer.exe", ConfigManager.DataDir); } catch { }
            };
            layout.Controls.Add(lnkOpenDir, 1, 0);

            _txtLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(51, 65, 85),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9F)
            };
            layout.Controls.Add(_txtLog, 0, 1);
            layout.SetColumnSpan(_txtLog, 2);

            card.Controls.Add(layout);
            return card;
        }

        private Panel CreateCard(Padding innerPadding, Padding outerMargin)
        {
            var p = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = innerPadding,
                Margin = outerMargin,
                BackColor = BgCard
            };
            p.Paint += (s, e) =>
            {
                using (var pen = new Pen(BorderSubtle, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
            };
            p.Resize += (s, e) => p.Invalidate();
            return p;
        }

        private void InitializeTray()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("打开主界面", null, (s, e) => ShowAndActivate());
            menu.Items.Add("立即检测并认证", null, (s, e) => _monitor.TriggerManualCheck());
            menu.Items.Add(new ToolStripSeparator());

            _trayAutoStartItem = new ToolStripMenuItem("开机静默自启")
            {
                Checked = ConfigManager.IsAutoStartEnabled(),
                CheckOnClick = true
            };
            _trayAutoStartItem.Click += (s, e) =>
            {
                try
                {
                    ConfigManager.SetAutoStart(_trayAutoStartItem.Checked, Application.ExecutablePath);
                    _chkAutoStart.Checked = _trayAutoStartItem.Checked;
                    ConfigManager.AppendLog(_trayAutoStartItem.Checked ? "已开启开机静默自启。" : "已关闭开机自启。");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("设置开机自启失败：" + ex.Message, "AUST-Flow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            menu.Items.Add(_trayAutoStartItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出 AUST-Flow", null, (s, e) => ExitApplication());

            _trayIcon = new NotifyIcon
            {
                Icon = LoadAppIcon() ?? SystemIcons.Application,
                Text = "AUST-Flow · 安徽理工大学校园网无感连网",
                ContextMenuStrip = menu,
                Visible = !_config.QuietTrayMode
            };
            _trayIcon.DoubleClick += (s, e) => ShowAndActivate();
        }

        private void SaveSettings()
        {
            CarrierProfile carrier = (_cmbCarrier.SelectedItem as CarrierProfile) ?? CarrierProfile.All[0];
            string account = (_txtAccount.Text ?? string.Empty).Trim();
            int atIdx = account.IndexOf('@');
            if (atIdx >= 0) account = account.Substring(0, atIdx).Trim();

            if (string.IsNullOrEmpty(account))
            {
                MessageBox.Show("请输入" + carrier.AccountLabel + "。", "AUST-Flow", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string gateway = (_txtGateway.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(gateway)) gateway = AppConfig.DefaultGatewayHost;

            _config.Account = account;
            _config.CarrierId = carrier.Id;
            _config.AuthHost = gateway;
            _config.QuietTrayMode = _chkQuietTray.Checked;
            _config.NotifyOnReconnect = _chkNotify.Checked;

            string passwordToUse = ConfigManager.LoadPassword();
            if (!string.IsNullOrEmpty(_txtPassword.Text))
            {
                passwordToUse = _txtPassword.Text;
                ConfigManager.SavePassword(passwordToUse);
                _txtPassword.Text = string.Empty;
            }

            if (string.IsNullOrEmpty(passwordToUse))
            {
                MessageBox.Show("首次配置请输入" + carrier.PasswordLabel + "。", "AUST-Flow", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                ConfigManager.SaveConfig(_config);
                ConfigManager.SetAutoStart(_chkAutoStart.Checked, Application.ExecutablePath);
                _trayAutoStartItem.Checked = _chkAutoStart.Checked;
                _trayIcon.Visible = !_config.QuietTrayMode || _monitor.CurrentSnapshot.State == ConnectionState.CredentialError;

                _lblPwdHint.Text = "已安全保存（留空不变）";
                _lblPwdHint.ForeColor = StatusGreen;

                _monitor.UpdateCredentials(_config, passwordToUse);
                OnMonitorLogEmitted(DateTime.Now.ToString("HH:mm:ss") + "  已保存配置（" + carrier.DisplayName + "），正在重新检测...");
                ConfigManager.AppendLog("已保存设置（出口=" + carrier.DisplayName + "，账号=" + _config.MaskedAccount + "，开机自启=" + _chkAutoStart.Checked + "）。");
                _monitor.TriggerManualCheck();
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存设置失败：" + ex.Message, "AUST-Flow", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnMonitorStateChanged(MonitorSnapshot snap)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<MonitorSnapshot>(OnMonitorStateChanged), snap); } catch { }
                return;
            }

            _lblStatusTitle.Text = snap.StatusTitle;
            _lblStatusDetail.Text = snap.StatusDetail;
            string checkTime = snap.LastCheckTime == DateTime.MinValue ? "-" : snap.LastCheckTime.ToString("HH:mm:ss");
            _lblMetaInfo.Text = string.Format("账号：{0}    IP：{1}    上次检测：{2}",
                string.IsNullOrEmpty(snap.ActiveUid) ? _config.FullLoginAccount : snap.ActiveUid,
                snap.IPv4,
                checkTime);

            Color dotColor = StatusAmber;
            switch (snap.State)
            {
                case ConnectionState.Online:
                    dotColor = StatusGreen;
                    break;
                case ConnectionState.Offline:
                case ConnectionState.CredentialError:
                    dotColor = StatusRed;
                    break;
                default:
                    dotColor = StatusAmber;
                    break;
            }
            _statusDot.Tag = dotColor;
            _statusDot.Invalidate();

            if (_trayIcon != null)
            {
                _trayIcon.Visible = !_config.QuietTrayMode || snap.State == ConnectionState.CredentialError;
                string tip = "AUST-Flow · " + snap.StatusTitle;
                _trayIcon.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
            }
        }

        private void OnMonitorLogEmitted(string line)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(OnMonitorLogEmitted), line); } catch { }
                return;
            }

            if (_txtLog.TextLength > 12000)
            {
                _txtLog.Text = _txtLog.Text.Substring(_txtLog.TextLength - 6000);
            }
            _txtLog.AppendText(line + Environment.NewLine);
        }

        private void OnReconnectNotified(string title, string text)
        {
            if (IsDisposed || _trayIcon == null) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string, string>(OnReconnectNotified), title, text); } catch { }
                return;
            }

            bool prevVisible = _trayIcon.Visible;
            _trayIcon.Visible = true;
            _trayIcon.ShowBalloonTip(3000, title, text, ToolTipIcon.Info);
            if (!prevVisible && _config.QuietTrayMode)
            {
                var hideTimer = new System.Windows.Forms.Timer { Interval = 4500 };
                hideTimer.Tick += (s, e) =>
                {
                    hideTimer.Stop();
                    hideTimer.Dispose();
                    if (_trayIcon != null && _config.QuietTrayMode)
                        _trayIcon.Visible = false;
                };
                hideTimer.Start();
            }
        }

        private void ShowAndActivate()
        {
            _allowShowForm = true;
            ShowInTaskbar = true;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void OnMainFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_allowExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            Cleanup();
        }

        private void ExitApplication()
        {
            _allowExit = true;
            Cleanup();
            Application.Exit();
        }

        private void Cleanup()
        {
            try { if (_monitor != null) _monitor.Dispose(); } catch { }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "austflow.ico");
                if (File.Exists(icoPath)) return new Icon(icoPath);
                return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                return null;
            }
        }
    }
}
