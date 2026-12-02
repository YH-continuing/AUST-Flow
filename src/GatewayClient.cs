using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace AUSTFlow
{
    /// <summary>
    /// 校园网网关在线状态快照
    /// </summary>
    public sealed class GatewayStatus
    {
        public bool GatewayReachable { get; set; }
        public bool IsOnline { get; set; }
        public string Uid { get; set; }
        public string IPv4 { get; set; }
        public string IPv6 { get; set; }
        public string Mac { get; set; }
        public int OnlineMinutes { get; set; }
        public string ErrorMessage { get; set; }

        public GatewayStatus()
        {
            Uid = string.Empty;
            IPv4 = string.Empty;
            IPv6 = string.Empty;
            Mac = string.Empty;
            ErrorMessage = string.Empty;
        }
    }

    /// <summary>
    /// 登录认证提交结果
    /// </summary>
    public sealed class LoginResult
    {
        public bool Success { get; set; }
        public bool IsCredentialError { get; set; }
        public string Message { get; set; }
        public string RawResponse { get; set; }

        public LoginResult()
        {
            Message = string.Empty;
            RawResponse = string.Empty;
        }
    }

    /// <summary>
    /// 安徽理工大学 10.255.0.19 新版 Dr.COM 4.3 全出口直连客户端
    /// 支持学生移动(@cmcc)、学生电信(@aust)、学生联通(@unicom)、教职工(@jzg)及访客(@guest)。
    /// 所有网关请求均强制绕过系统代理直连，绝不主动执行任何注销操作。
    /// </summary>
    public sealed class GatewayClient
    {
        private const string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

        static GatewayClient()
        {
            ServicePointManager.Expect100Continue = false;
            ServicePointManager.DefaultConnectionLimit = 8;
        }

        public GatewayStatus QueryStatus(string host)
        {
            var status = new GatewayStatus();
            string targetHost = string.IsNullOrWhiteSpace(host) ? AppConfig.DefaultGatewayHost : host.Trim();
            string url = "http://" + targetHost + "/drcom/chkstatus?callback=dr1002&jsVersion=4.2.1&v=" + GenerateRand();

            try
            {
                string body = HttpGetDirect(url, 3500);
                status.GatewayReachable = true;

                int result = ExtractJsonInt(body, "result", -1);
                status.Uid = ExtractJsonString(body, "uid");
                status.IPv4 = FirstNonEmpty(
                    ExtractJsonString(body, "v4ip"),
                    ExtractJsonString(body, "v46ip"),
                    ExtractJsonString(body, "ss5"));
                status.IPv6 = ExtractJsonString(body, "v6ip");
                status.Mac = ExtractJsonString(body, "olmac");
                status.OnlineMinutes = ExtractJsonInt(body, "time", 0);
                status.IsOnline = (result == 1);
            }
            catch (Exception ex)
            {
                status.GatewayReachable = false;
                status.IsOnline = false;
                status.ErrorMessage = ex.Message;
            }

            return status;
        }

        public bool CheckInternetReachable(AppConfig cfg)
        {
            if (ProbeUrl(cfg.ProbeOffline, cfg.ExpectOffline, 3000))
                return true;
            if (!string.IsNullOrWhiteSpace(cfg.ProbeOnline) && ProbeUrl(cfg.ProbeOnline, null, 3000))
                return true;
            return false;
        }

        /// <summary>
        /// 构造新版 10.255.0.19 网关（a40.js default_login -> portal_login）登录 URL
        /// </summary>
        public static string BuildLoginUrl(string host, string fullAccount, string password, string ipv6, int businessType)
        {
            string targetHost = string.IsNullOrWhiteSpace(host) ? AppConfig.DefaultGatewayHost : host.Trim();
            string encodedUser = Uri.EscapeDataString(fullAccount ?? string.Empty);
            string encodedPass = Uri.EscapeDataString(password ?? string.Empty);
            string encodedV6 = Uri.EscapeDataString(ipv6 ?? string.Empty);

            return "http://" + targetHost + "/drcom/login"
                + "?callback=dr1003"
                + "&DDDDD=" + encodedUser
                + "&upass=" + encodedPass
                + "&0MKKey=123456"
                + "&R1=0"
                + "&R2="
                + "&R3=0"
                + "&R6=0"
                + "&R7=0"
                + "&para=00"
                + "&v6ip=" + encodedV6
                + "&terminal_type=1"
                + "&business_type=" + businessType
                + "&lang=zh-cn"
                + "&jsVersion=4.2.1"
                + "&v=" + GenerateRand();
        }

        public LoginResult Login(AppConfig cfg, string password, string currentIpv6)
        {
            var res = new LoginResult();
            CarrierProfile carrier = cfg.Carrier;
            string fullAccount = cfg.FullLoginAccount;

            if (string.IsNullOrEmpty(fullAccount))
            {
                res.Message = "请先填写" + carrier.AccountLabel + "。";
                return res;
            }
            if (string.IsNullOrEmpty(password))
            {
                res.Message = "请先填写" + carrier.PasswordLabel + "。";
                return res;
            }

            string url = BuildLoginUrl(cfg.AuthHost, fullAccount, password, currentIpv6, carrier.BusinessType);
            try
            {
                string body = HttpGetDirect(url, 6000);
                res.RawResponse = body;
                return ParseLoginResponse(body, carrier.DisplayName);
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.Message = "连接认证网关失败：" + ex.Message;
                return res;
            }
        }

        public static LoginResult ParseLoginResponse(string body, string carrierName)
        {
            var res = new LoginResult { RawResponse = body ?? string.Empty };
            if (string.IsNullOrWhiteSpace(body))
            {
                res.Success = false;
                res.Message = "网关返回内容为空。";
                return res;
            }

            int result = ExtractJsonInt(body, "result", -1);
            if (result == 1 || body.IndexOf("\"result\":\"ok\"", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                res.Success = true;
                res.Message = (string.IsNullOrEmpty(carrierName) ? "校园网" : carrierName) + "认证成功，网络已恢复。";
                return res;
            }

            int msga = ExtractJsonInt(body, "msga", -1);
            string msgaStr = ExtractJsonString(body, "msga");
            string msg = ExtractJsonString(body, "msg");
            int retCode = ExtractJsonInt(body, "ret_code", -1);

            if (msga == 1 || string.Equals(msgaStr, "error1", StringComparison.OrdinalIgnoreCase)
                || body.IndexOf("ldap auth error", StringComparison.OrdinalIgnoreCase) >= 0
                || body.IndexOf("password", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                res.IsCredentialError = true;
                res.Message = "账号、密码或所选运营商出口不匹配，请核对后重试。";
                return res;
            }

            if (msga == 2 || string.Equals(msgaStr, "error2", StringComparison.OrdinalIgnoreCase))
            {
                res.Message = "该账号已在其他设备登录或达到在线终端上限。";
                return res;
            }

            if (msga == 3 || string.Equals(msgaStr, "error3", StringComparison.OrdinalIgnoreCase))
            {
                res.Message = "账号已停机、欠费或不在允许上网时段。";
                return res;
            }

            if (!string.IsNullOrEmpty(msg))
            {
                res.Message = "网关拒绝登录：" + msg;
                return res;
            }

            res.Message = string.Format("认证未通过（result={0}, ret_code={1}, msga={2}）。",
                result, retCode, string.IsNullOrEmpty(msgaStr) ? msga.ToString() : msgaStr);
            return res;
        }

        private static string HttpGetDirect(string url, int timeoutMs)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.Proxy = null;
            req.AllowAutoRedirect = false;
            req.UserAgent = UserAgent;
            req.KeepAlive = false;

            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var stream = resp.GetResponseStream())
            {
                if (stream == null) return string.Empty;
                Encoding enc = DetectEncoding(resp.CharacterSet);
                using (var reader = new StreamReader(stream, enc))
                {
                    return reader.ReadToEnd();
                }
            }
        }

        private static bool ProbeUrl(string url, string expectedSubstring, int timeoutMs)
        {
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "GET";
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                req.Proxy = null;
                req.AllowAutoRedirect = false;
                req.UserAgent = UserAgent;
                req.KeepAlive = false;

                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    if ((int)resp.StatusCode < 200 || (int)resp.StatusCode >= 300)
                        return false;

                    if (string.IsNullOrEmpty(expectedSubstring))
                        return true;

                    using (var stream = resp.GetResponseStream())
                    {
                        if (stream == null) return false;
                        using (var reader = new StreamReader(stream, Encoding.UTF8))
                        {
                            string content = reader.ReadToEnd();
                            return content.IndexOf(expectedSubstring, StringComparison.OrdinalIgnoreCase) >= 0;
                        }
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        private static Encoding DetectEncoding(string charset)
        {
            if (!string.IsNullOrWhiteSpace(charset))
            {
                try { return Encoding.GetEncoding(charset.Trim()); }
                catch { }
            }
            try { return Encoding.GetEncoding("gbk"); }
            catch { return Encoding.UTF8; }
        }

        private static string GenerateRand()
        {
            return new Random(Guid.NewGuid().GetHashCode()).Next(1000, 9999).ToString();
        }

        public static string ExtractJsonString(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return string.Empty;
            var m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value.Trim() : string.Empty;
        }

        public static int ExtractJsonInt(string json, string key, int fallback)
        {
            if (string.IsNullOrEmpty(json)) return fallback;
            var m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"?(-?\\d+)\"?");
            int val;
            return m.Success && int.TryParse(m.Groups[1].Value, out val) ? val : fallback;
        }

        private static string FirstNonEmpty(params string[] values)
        {
            foreach (string v in values)
            {
                if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
            }
            return string.Empty;
        }
    }
}
