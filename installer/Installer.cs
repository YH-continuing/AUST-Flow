using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AUSTFlowInstaller
{
    internal static class Program
    {
        public const string AppName = "AUST-Flow";
        public const string AppVersion = "2.1.0";
        public const string Publisher = "AUST-Flow Open Source";
        public const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AUST-Flow";
        public const string RunRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool isUninstall = false;
            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (string.Equals(arg, "--uninstall", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(arg, "/uninstall", StringComparison.OrdinalIgnoreCase))
                    {
                        isUninstall = true;
                        break;
                    }
                }
            }

            if (isUninstall)
            {
                RunUninstall();
                return;
            }

            Application.Run(new SetupForm());
        }

        private static void RunUninstall()
        {
            DialogResult confirm = MessageBox.Show(
                "确定要卸载 AUST-Flow 吗？\n\n这将会移除程序文件、桌面与开始菜单快捷方式以及开机自启项。\n（您的校园网账号配置文件默认保留在 %LocalAppData%\\AUST-Flow）",
                "卸载 AUST-Flow",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            try
            {
                StopRunningAUSTFlow();

                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "AUST-Flow.lnk");
                TryDeleteFile(desktopLnk);

                string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "AUST-Flow");
                TryDeleteDirectory(startMenuDir);

                using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunRegKey, true))
                {
                    if (runKey != null) runKey.DeleteValue("AUSTFlow", false);
                }

                Registry.CurrentUser.DeleteSubKeyTree(UninstallRegKey, false);

                string installDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
                string exePath = Path.Combine(installDir, "AUSTFlow.exe");
                string icoPath = Path.Combine(installDir, "austflow.ico");
                TryDeleteFile(exePath);
                TryDeleteFile(icoPath);

                MessageBox.Show("AUST-Flow 已成功卸载。", "卸载完成", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // 延迟自删除卸载程序与安装目录
                string cmd = "/C choice /C Y /N /D Y /T 2 >NUL & rmdir /S /Q \"" + installDir + "\"";
                Process.Start(new ProcessStartInfo("cmd.exe", cmd)
                {
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("卸载过程中出现异常：" + ex.Message, "卸载失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public static void StopRunningAUSTFlow()
        {
            try
            {
                Process[] procs = Process.GetProcessesByName("AUSTFlow");
                foreach (Process p in procs)
                {
                    try
                    {
                        p.Kill();
                        p.WaitForExit(3000);
                    }
                    catch { }
                }
                Thread.Sleep(300);
            }
            catch { }
        }

        public static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string iconPath, string description)
        {
            string dir = Path.GetDirectoryName(shortcutPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = Activator.CreateInstance(shellType);
            try
            {
                object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
                if (File.Exists(iconPath))
                {
                    scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { iconPath + ",0" });
                }
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                Marshal.ReleaseComObject(shortcut);
            }
            finally
            {
                Marshal.ReleaseComObject(shell);
            }
        }

        private static void TryDeleteFile(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        private static void TryDeleteDirectory(string path)
        {
            try { if (Directory.Exists(path)) Directory.Delete(path, true); } catch { }
        }
    }

    internal sealed class SetupForm : Form
    {
        private float _dpiScale = 1.0f;
        private TextBox _txtPath;
        private CheckBox _chkDesktop;
        private CheckBox _chkStartMenu;
        private CheckBox _chkAutoStart;
        private CheckBox _chkLaunchNow;
        private Button _btnInstall;
        private Label _lblStatus;

        public SetupForm()
        {
            using (Graphics g = CreateGraphics())
            {
                _dpiScale = Math.Max(1.0f, g.DpiX / 96.0f);
            }
            InitializeUi();
        }

        private int S(int px) { return (int)Math.Round(px * _dpiScale); }

        private void InitializeUi()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = "安装 AUST-Flow v" + Program.AppVersion;
            ClientSize = new Size(S(560), S(450));
            MinimumSize = new Size(S(520), S(430));
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(245, 247, 251);
            Font = new Font("Microsoft YaHei UI", 9.5F);

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Color.FromArgb(245, 247, 251)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(root);

            // 顶部品牌横幅
            var header = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(S(24), S(20), S(24), S(20))
            };
            var headerLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.FromArgb(15, 23, 42)
            };
            headerLayout.Controls.Add(new Label
            {
                Text = "AUST-Flow  v" + Program.AppVersion,
                AutoSize = true,
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei UI", 14.5F, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, S(4))
            }, 0, 0);
            headerLayout.Controls.Add(new Label
            {
                Text = "安徽理工大学校园网全出口无感连网工具（移动 / 电信 / 联通 / 教职工 / 访客）",
                AutoSize = true,
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Microsoft YaHei UI", 9F)
            }, 0, 1);
            header.Controls.Add(headerLayout);
            root.Controls.Add(header, 0, 0);

            // 中部配置区
            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(S(24), S(18), S(24), S(12)),
                ColumnCount = 2,
                RowCount = 6,
                BackColor = Color.FromArgb(245, 247, 251)
            };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            for (int i = 0; i < 6; i++) body.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            body.Controls.Add(new Label
            {
                Text = "安装目录（默认安装到当前用户目录，无需管理员权限）：",
                AutoSize = true,
                ForeColor = Color.FromArgb(51, 65, 85),
                Margin = new Padding(0, 0, 0, S(6))
            }, 0, 0);
            body.SetColumnSpan(body.GetControlFromPosition(0, 0), 2);

            string defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "AUST-Flow");

            _txtPath = new TextBox
            {
                Dock = DockStyle.Fill,
                Text = defaultDir,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, S(2), S(8), S(14))
            };
            body.Controls.Add(_txtPath, 0, 1);

            var btnBrowse = new Button
            {
                Text = "浏览...",
                Size = new Size(S(84), S(30)),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(30, 41, 59),
                Margin = new Padding(0, 0, 0, S(14))
            };
            btnBrowse.Click += (s, e) =>
            {
                using (var dlg = new FolderBrowserDialog { SelectedPath = _txtPath.Text, Description = "选择 AUST-Flow 安装目录" })
                {
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        _txtPath.Text = Path.Combine(dlg.SelectedPath, "AUST-Flow");
                    }
                }
            };
            body.Controls.Add(btnBrowse, 1, 1);

            _chkDesktop = new CheckBox { Text = "创建桌面快捷方式", AutoSize = true, Checked = true, Margin = new Padding(0, 0, 0, S(8)) };
            _chkStartMenu = new CheckBox { Text = "创建开始菜单快捷方式（含卸载入口）", AutoSize = true, Checked = true, Margin = new Padding(0, 0, 0, S(8)) };
            _chkAutoStart = new CheckBox { Text = "开启开机静默自启（推荐，开机无感秒连校园网）", AutoSize = true, Checked = true, Margin = new Padding(0, 0, 0, S(8)) };
            _chkLaunchNow = new CheckBox { Text = "安装完成后立即打开 AUST-Flow", AutoSize = true, Checked = true, Margin = new Padding(0, 0, 0, S(8)) };

            body.Controls.Add(_chkDesktop, 0, 2); body.SetColumnSpan(_chkDesktop, 2);
            body.Controls.Add(_chkStartMenu, 0, 3); body.SetColumnSpan(_chkStartMenu, 2);
            body.Controls.Add(_chkAutoStart, 0, 4); body.SetColumnSpan(_chkAutoStart, 2);
            body.Controls.Add(_chkLaunchNow, 0, 5); body.SetColumnSpan(_chkLaunchNow, 2);
            root.Controls.Add(body, 0, 1);

            // 底部按钮栏
            var footer = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                ColumnCount = 2,
                Padding = new Padding(S(24), S(12), S(24), S(18)),
                BackColor = Color.White
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _lblStatus = new Label
            {
                Text = "准备就绪 · 开源纯净 · 零第三方依赖",
                AutoSize = true,
                ForeColor = Color.FromArgb(100, 116, 139),
                Anchor = AnchorStyles.Left
            };
            footer.Controls.Add(_lblStatus, 0, 0);

            _btnInstall = new Button
            {
                Text = "立即安装",
                Size = new Size(S(136), S(38)),
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Microsoft YaHei UI", 9.8F, FontStyle.Bold)
            };
            _btnInstall.FlatAppearance.BorderSize = 0;
            _btnInstall.Click += (s, e) => DoInstall();
            footer.Controls.Add(_btnInstall, 1, 0);
            root.Controls.Add(footer, 0, 2);
        }

        private void DoInstall()
        {
            string targetDir = (_txtPath.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(targetDir))
            {
                MessageBox.Show("请选择有效的安装目录。", "AUST-Flow 安装", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _btnInstall.Enabled = false;
            _lblStatus.Text = "正在安装文件...";
            Application.DoEvents();

            try
            {
                Program.StopRunningAUSTFlow();
                Directory.CreateDirectory(targetDir);

                string exePath = Path.Combine(targetDir, "AUSTFlow.exe");
                string icoPath = Path.Combine(targetDir, "austflow.ico");
                string uninstPath = Path.Combine(targetDir, "Uninstall.exe");

                ExtractEmbeddedResource("AUSTFlow.exe", exePath);
                ExtractEmbeddedResource("austflow.ico", icoPath);

                // 复制自身作为标准卸载程序
                if (!string.Equals(Application.ExecutablePath, uninstPath, StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(Application.ExecutablePath, uninstPath, true);
                }

                // 创建快捷方式
                if (_chkDesktop.Checked)
                {
                    string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "AUST-Flow.lnk");
                    Program.CreateShortcut(desktopLnk, exePath, targetDir, icoPath, "安徽理工大学校园网无感连网工具");
                }

                if (_chkStartMenu.Checked)
                {
                    string smDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "AUST-Flow");
                    Program.CreateShortcut(Path.Combine(smDir, "AUST-Flow.lnk"), exePath, targetDir, icoPath, "安徽理工大学校园网无感连网工具");
                    Program.CreateShortcut(Path.Combine(smDir, "卸载 AUST-Flow.lnk"), uninstPath, targetDir, icoPath, "卸载 AUST-Flow");
                }

                // 开机自启
                if (_chkAutoStart.Checked)
                {
                    using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(Program.RunRegKey, true)
                        ?? Registry.CurrentUser.CreateSubKey(Program.RunRegKey))
                    {
                        if (runKey != null) runKey.SetValue("AUSTFlow", "\"" + exePath + "\" --background");
                    }
                }

                // 注册 Windows「应用和功能」卸载信息
                using (RegistryKey uKey = Registry.CurrentUser.CreateSubKey(Program.UninstallRegKey))
                {
                    if (uKey != null)
                    {
                        uKey.SetValue("DisplayName", Program.AppName + " (安徽理工大学校园网无感连网)");
                        uKey.SetValue("DisplayVersion", Program.AppVersion);
                        uKey.SetValue("Publisher", Program.Publisher);
                        uKey.SetValue("InstallLocation", targetDir);
                        uKey.SetValue("DisplayIcon", icoPath);
                        uKey.SetValue("UninstallString", "\"" + uninstPath + "\" --uninstall");
                        uKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        uKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    }
                }

                _lblStatus.Text = "安装成功！";
                if (_chkLaunchNow.Checked)
                {
                    Process.Start(new ProcessStartInfo(exePath) { WorkingDirectory = targetDir });
                }

                MessageBox.Show("AUST-Flow 已安装完成！\n安装位置：" + targetDir, "安装成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                _btnInstall.Enabled = true;
                _lblStatus.Text = "安装失败";
                MessageBox.Show("安装失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void ExtractEmbeddedResource(string resourceName, string outputPath)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(resourceName))
            {
                if (s == null)
                    throw new InvalidOperationException("缺少内嵌资源：" + resourceName);
                using (FileStream fs = File.Create(outputPath))
                {
                    s.CopyTo(fs);
                }
            }
        }
    }
}
