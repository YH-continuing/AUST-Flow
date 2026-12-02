using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Microsoft.Win32;

namespace AUSTFlow
{
    /// <summary>
    /// 应用程序配置模型（安徽理工大学全出口通用版）
    /// </summary>
    public sealed class AppConfig
    {
        public const string DefaultGatewayHost = "10.255.0.19";

        public string AuthHost { get; set; }
        public string Account { get; set; }
        public string CarrierId { get; set; }
        public int HeartbeatSeconds { get; set; }
        public int RetrySeconds { get; set; }
        public bool QuietTrayMode { get; set; }
        public bool NotifyOnReconnect { get; set; }
        public string ProbeOffline { get; set; }
        public string ExpectOffline { get; set; }
        public string ProbeOnline { get; set; }

        public AppConfig()
        {
            AuthHost = DefaultGatewayHost;
            Account = string.Empty;
            CarrierId = "cmcc";
            HeartbeatSeconds = 30;
            RetrySeconds = 60;
            QuietTrayMode = false;
            NotifyOnReconnect = true;
            ProbeOffline = "http://www.msftconnecttest.com/connecttest.txt";
            ExpectOffline = "Microsoft Connect Test";
            ProbeOnline = "http://www.baidu.com/";
        }

        /// <summary>
        /// 获取当前选中的运营商/身份配置
        /// </summary>
        public CarrierProfile Carrier
        {
            get { return CarrierProfile.FindByIdOrSuffix(CarrierId); }
        }

        /// <summary>
        /// 获取剥离后缀后的纯净学(工)号 / 手机号
        /// </summary>
        public string CleanAccount
        {
            get
            {
                string raw = (Account ?? string.Empty).Trim();
                int idx = raw.IndexOf('@');
                return idx >= 0 ? raw.Substring(0, idx).Trim() : raw;
            }
        }

        /// <summary>
        /// 获取附带当前所选出口后缀的完整登录账号
        /// </summary>
        public string FullLoginAccount
        {
            get
            {
                string clean = CleanAccount;
                if (string.IsNullOrEmpty(clean)) return string.Empty;
                return clean + Carrier.Suffix;
            }
        }

        /// <summary>
        /// 脱敏账号用于日志记录
        /// </summary>
        public string MaskedAccount
        {
            get
            {
                string clean = CleanAccount;
                if (clean.Length <= 5) return clean;
                return clean.Substring(0, 3) + new string('*', clean.Length - 5) + clean.Substring(clean.Length - 2);
            }
        }
    }

    /// <summary>
    /// 负责配置文件、DPAPI 本地加密密码、开机自启与日志文件的持久化管理
    /// </summary>
    public static class ConfigManager
    {
        private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "AUSTFlow";
        private static readonly object LogLock = new object();

        public static string DataDir
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "AUST-Flow");
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                return dir;
            }
        }

        public static string ConfigPath { get { return Path.Combine(DataDir, "config.xml"); } }
        public static string SecretPath { get { return Path.Combine(DataDir, "secret.dat"); } }
        public static string LogPath { get { return Path.Combine(DataDir, "austflow.log"); } }
        public static string LogBackupPath { get { return Path.Combine(DataDir, "austflow.log.bak"); } }

        public static AppConfig LoadConfig()
        {
            var cfg = new AppConfig();
            try
            {
                if (!File.Exists(ConfigPath)) return cfg;
                XDocument doc = XDocument.Load(ConfigPath);
                XElement root = doc.Root;
                if (root == null) return cfg;

                cfg.AuthHost = ReadString(root, "AuthHost", AppConfig.DefaultGatewayHost);
                if (string.IsNullOrWhiteSpace(cfg.AuthHost))
                    cfg.AuthHost = AppConfig.DefaultGatewayHost;

                cfg.Account = ReadString(root, "Account", string.Empty);

                string carrierId = ReadString(root, "CarrierId", string.Empty);
                string suffix = ReadString(root, "Suffix", string.Empty);
                CarrierProfile resolved = CarrierProfile.FindByIdOrSuffix(
                    !string.IsNullOrEmpty(carrierId) ? carrierId : suffix);
                cfg.CarrierId = resolved.Id;

                cfg.HeartbeatSeconds = Clamp(ReadInt(root, "HeartbeatSeconds", 30), 10, 300);
                cfg.RetrySeconds = Clamp(ReadInt(root, "RetrySeconds", 60), 10, 300);
                cfg.QuietTrayMode = ReadBool(root, "QuietTrayMode", false);
                cfg.NotifyOnReconnect = ReadBool(root, "NotifyOnReconnect", true);
                cfg.ProbeOffline = ReadString(root, "ProbeOffline", cfg.ProbeOffline);
                cfg.ExpectOffline = ReadString(root, "ExpectOffline", cfg.ExpectOffline);
                cfg.ProbeOnline = ReadString(root, "ProbeOnline", cfg.ProbeOnline);
            }
            catch
            {
            }
            return cfg;
        }

        public static void SaveConfig(AppConfig cfg)
        {
            CarrierProfile carrier = cfg.Carrier;
            string host = string.IsNullOrWhiteSpace(cfg.AuthHost) ? AppConfig.DefaultGatewayHost : cfg.AuthHost.Trim();

            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement("AUSTFlow",
                    new XElement("AuthHost", host),
                    new XElement("AuthPort", 80),
                    new XElement("PortalUrl", "http://" + host + "/"),
                    new XElement("Account", cfg.CleanAccount),
                    new XElement("CarrierId", carrier.Id),
                    new XElement("Suffix", carrier.Suffix),
                    new XElement("HeartbeatSeconds", Clamp(cfg.HeartbeatSeconds, 10, 300)),
                    new XElement("RetrySeconds", Clamp(cfg.RetrySeconds, 10, 300)),
                    new XElement("QuietTrayMode", cfg.QuietTrayMode),
                    new XElement("NotifyOnReconnect", cfg.NotifyOnReconnect),
                    new XElement("ProbeOffline", cfg.ProbeOffline),
                    new XElement("ExpectOffline", cfg.ExpectOffline),
                    new XElement("ProbeOnline", cfg.ProbeOnline)
                )
            );
            doc.Save(ConfigPath);
        }

        public static string LoadPassword()
        {
            try
            {
                if (!File.Exists(SecretPath)) return string.Empty;
                byte[] encrypted = File.ReadAllBytes(SecretPath);
                if (encrypted.Length == 0) return string.Empty;
                byte[] plain = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(plain);
            }
            catch
            {
                return string.Empty;
            }
        }

        public static void SavePassword(string password)
        {
            byte[] plain = Encoding.UTF8.GetBytes(password ?? string.Empty);
            byte[] encrypted = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(SecretPath, encrypted);
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(RunValueName);
                    return val != null && !string.IsNullOrWhiteSpace(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetAutoStart(bool enable, string exePath)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true)
                ?? Registry.CurrentUser.CreateSubKey(RunRegistryPath))
            {
                if (key == null) return;
                if (enable)
                {
                    key.SetValue(RunValueName, "\"" + exePath + "\" --background");
                }
                else
                {
                    key.DeleteValue(RunValueName, false);
                }
            }
        }

        public static void AppendLog(string message)
        {
            string line = DateTime.Now.ToString("MM-dd HH:mm:ss") + "  " + message;
            lock (LogLock)
            {
                try
                {
                    if (File.Exists(LogPath) && new FileInfo(LogPath).Length > 512 * 1024)
                    {
                        if (File.Exists(LogBackupPath)) File.Delete(LogBackupPath);
                        File.Move(LogPath, LogBackupPath);
                    }
                    File.AppendAllText(LogPath, line + Environment.NewLine, Encoding.UTF8);
                }
                catch
                {
                }
            }
        }

        private static string ReadString(XElement root, string name, string fallback)
        {
            XElement el = root.Element(name);
            return el != null ? el.Value.Trim() : fallback;
        }

        private static int ReadInt(XElement root, string name, int fallback)
        {
            XElement el = root.Element(name);
            int val;
            return el != null && int.TryParse(el.Value.Trim(), out val) ? val : fallback;
        }

        private static bool ReadBool(XElement root, string name, bool fallback)
        {
            XElement el = root.Element(name);
            bool val;
            return el != null && bool.TryParse(el.Value.Trim(), out val) ? val : fallback;
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
