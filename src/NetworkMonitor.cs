using System;
using System.Net.NetworkInformation;
using System.Threading;
using Microsoft.Win32;

namespace AUSTFlow
{
    public enum ConnectionState
    {
        Unknown,
        Checking,
        Online,
        Authenticating,
        Offline,
        CredentialError
    }

    public sealed class MonitorSnapshot
    {
        public ConnectionState State { get; set; }
        public string StatusTitle { get; set; }
        public string StatusDetail { get; set; }
        public string ActiveUid { get; set; }
        public string IPv4 { get; set; }
        public int OnlineMinutes { get; set; }
        public DateTime LastCheckTime { get; set; }

        public MonitorSnapshot()
        {
            StatusTitle = "初始化中...";
            StatusDetail = string.Empty;
            ActiveUid = string.Empty;
            IPv4 = "-";
            LastCheckTime = DateTime.MinValue;
        }
    }

    /// <summary>
    /// 事件驱动 + 低耗保活的无感联网守护引擎
    /// </summary>
    public sealed class NetworkMonitor : IDisposable
    {
        private readonly GatewayClient _client = new GatewayClient();
        private readonly object _syncLock = new object();
        private readonly int[] _backoffSchedule = { 5, 15, 30, 60 };

        private AppConfig _config;
        private string _password;
        private Timer _pollTimer;
        private Timer _debounceTimer;
        private int _isCheckingFlag;
        private int _consecutiveFailures;
        private bool _credentialPaused;
        private bool _disposed;

        public event Action<MonitorSnapshot> StateChanged;
        public event Action<string> LogEmitted;
        public event Action<string, string> ReconnectNotified;

        public MonitorSnapshot CurrentSnapshot { get; private set; }

        public NetworkMonitor(AppConfig config, string password)
        {
            _config = config;
            _password = password;
            CurrentSnapshot = new MonitorSnapshot();
        }

        public void UpdateCredentials(AppConfig config, string password)
        {
            lock (_syncLock)
            {
                _config = config;
                _password = password;
                _credentialPaused = false;
                _consecutiveFailures = 0;
            }
        }

        public void Start()
        {
            CarrierProfile carrier = _config.Carrier;
            EmitLog(string.Format("后台守护已启动：{0}({1}) | 网关 {2} | 在线心跳 {3} 秒",
                carrier.DisplayName, carrier.Suffix, _config.AuthHost, _config.HeartbeatSeconds));
            EmitLog("安全模式：直连校园网网关执行状态查询与登录认证，绝不修改系统网络配置、绝不主动注销。");

            NetworkChange.NetworkAvailabilityChanged += OnNetworkChanged;
            NetworkChange.NetworkAddressChanged += OnNetworkChanged;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;

            _debounceTimer = new Timer(_ => TriggerCheck("网络/电源状态变化", false), null, Timeout.Infinite, Timeout.Infinite);
            _pollTimer = new Timer(_ => TriggerCheck("定时保活", false), null, Timeout.Infinite, Timeout.Infinite);

            ThreadPool.QueueUserWorkItem(_ => RunCheckCore("启动自检", false));
        }

        public void TriggerManualCheck()
        {
            lock (_syncLock)
            {
                _credentialPaused = false;
                _consecutiveFailures = 0;
            }
            ThreadPool.QueueUserWorkItem(_ => RunCheckCore("手动检测", true));
        }

        private void OnNetworkChanged(object sender, EventArgs e)
        {
            if (_disposed) return;
            try { if (_debounceTimer != null) _debounceTimer.Change(1500, Timeout.Infinite); } catch { }
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (_disposed) return;
            if (e.Mode == PowerModes.Resume)
            {
                EmitLog("检测到设备从休眠/睡眠唤醒，2 秒后自动检查校园网状态...");
                try { if (_debounceTimer != null) _debounceTimer.Change(2000, Timeout.Infinite); } catch { }
            }
        }

        private void TriggerCheck(string reason, bool isManual)
        {
            if (_disposed) return;
            ThreadPool.QueueUserWorkItem(_ => RunCheckCore(reason, isManual));
        }

        private void RunCheckCore(string reason, bool isManual)
        {
            if (_disposed) return;
            if (Interlocked.CompareExchange(ref _isCheckingFlag, 1, 0) != 0)
                return;

            try
            {
                AppConfig cfg;
                string pwd;
                bool credPaused;
                lock (_syncLock)
                {
                    cfg = _config;
                    pwd = _password;
                    credPaused = _credentialPaused;
                }

                if (credPaused && !isManual)
                {
                    ScheduleNext(cfg.RetrySeconds);
                    return;
                }

                if (isManual)
                {
                    PublishState(ConnectionState.Checking, "正在检测校园网状态...", "直连网关 " + cfg.AuthHost, CurrentSnapshot.ActiveUid, CurrentSnapshot.IPv4, CurrentSnapshot.OnlineMinutes);
                }

                GatewayStatus gw = _client.QueryStatus(cfg.AuthHost);
                if (gw.GatewayReachable && gw.IsOnline)
                {
                    _consecutiveFailures = 0;
                    string uid = string.IsNullOrEmpty(gw.Uid) ? cfg.FullLoginAccount : gw.Uid;
                    string detail = string.Format("网关确认在线 · IP {0} · 已在线 {1} 分钟",
                        string.IsNullOrEmpty(gw.IPv4) ? "-" : gw.IPv4, gw.OnlineMinutes);

                    bool wasOffline = CurrentSnapshot.State != ConnectionState.Online;
                    PublishState(ConnectionState.Online, "校园网已在线", detail, uid, gw.IPv4, gw.OnlineMinutes);
                    if (wasOffline || isManual)
                    {
                        EmitLog(string.Format("{0}：网关确认在线（账号 {1}，IP {2}），无需登录。", reason, uid, gw.IPv4));
                    }
                    ScheduleNext(cfg.HeartbeatSeconds);
                    return;
                }

                if (!gw.GatewayReachable)
                {
                    if (_client.CheckInternetReachable(cfg))
                    {
                        _consecutiveFailures = 0;
                        bool wasOffline = CurrentSnapshot.State != ConnectionState.Online;
                        PublishState(ConnectionState.Online, "外网已连通（非校园网环境）", "当前未处于校园网认证网关内，外网访问正常", cfg.FullLoginAccount, "-", 0);
                        if (wasOffline || isManual)
                        {
                            EmitLog(reason + "：未检测到校园网网关，但外网可正常访问，无需认证。");
                        }
                        ScheduleNext(cfg.HeartbeatSeconds);
                        return;
                    }

                    _consecutiveFailures++;
                    int nextSec = GetRetryDelaySeconds(cfg.RetrySeconds);
                    PublishState(ConnectionState.Offline, "等待接入校园网...", string.Format("暂时无法连接网关 {0}，{1} 秒后重试", cfg.AuthHost, nextSec), cfg.FullLoginAccount, "-", 0);
                    if (_consecutiveFailures == 1 || isManual)
                    {
                        EmitLog(string.Format("{0}：无法连接网关 {1}（{2}），{3} 秒后自动重试。", reason, cfg.AuthHost, gw.ErrorMessage, nextSec));
                    }
                    ScheduleNext(nextSec);
                    return;
                }

                if (string.IsNullOrEmpty(cfg.CleanAccount) || string.IsNullOrEmpty(pwd))
                {
                    PublishState(ConnectionState.Offline, "待配置校园网账号", "请先选择出口并填写账号密码保存", string.Empty, gw.IPv4, 0);
                    EmitLog(reason + "：检测到校园网未认证，但尚未配置完整账号或密码。");
                    ScheduleNext(cfg.RetrySeconds);
                    return;
                }

                CarrierProfile carrier = cfg.Carrier;
                PublishState(ConnectionState.Authenticating, "正在自动认证 " + carrier.DisplayName + "...", "账号 " + cfg.FullLoginAccount, cfg.FullLoginAccount, gw.IPv4, 0);
                EmitLog(string.Format("{0}：检测到网关未登录，正在通过 {1}({2}) 自动认证...", reason, carrier.DisplayName, cfg.FullLoginAccount));

                LoginResult login = _client.Login(cfg, pwd, gw.IPv6);
                if (login.Success)
                {
                    _consecutiveFailures = 0;
                    GatewayStatus after = _client.QueryStatus(cfg.AuthHost);
                    string ip = !string.IsNullOrEmpty(after.IPv4) ? after.IPv4 : gw.IPv4;
                    string uid = !string.IsNullOrEmpty(after.Uid) ? after.Uid : cfg.FullLoginAccount;
                    PublishState(ConnectionState.Online, "校园网已在线", string.Format("自动认证成功 · IP {0}", string.IsNullOrEmpty(ip) ? "-" : ip), uid, ip, after.OnlineMinutes);
                    EmitLog("认证成功：网络已恢复在线（账号 " + uid + "）。");

                    if (cfg.NotifyOnReconnect)
                    {
                        var notifyHandler = ReconnectNotified;
                        if (notifyHandler != null) notifyHandler("AUST-Flow 已自动连网", carrier.DisplayName + "认证成功，网络已恢复。");
                    }
                    ScheduleNext(cfg.HeartbeatSeconds);
                    return;
                }

                if (login.IsCredentialError)
                {
                    lock (_syncLock) { _credentialPaused = true; }
                    PublishState(ConnectionState.CredentialError, "账号、密码或出口有误", login.Message, cfg.FullLoginAccount, gw.IPv4, 0);
                    EmitLog("认证失败（已暂停自动重试以防锁号）：" + login.Message);
                    ScheduleNext(cfg.RetrySeconds);
                    return;
                }

                _consecutiveFailures++;
                int delay = GetRetryDelaySeconds(cfg.RetrySeconds);
                PublishState(ConnectionState.Offline, "认证未成功，等待重试", login.Message + string.Format("（{0} 秒后重试）", delay), cfg.FullLoginAccount, gw.IPv4, 0);
                EmitLog(string.Format("认证未成功：{0}（{1} 秒后重试）", login.Message, delay));
                ScheduleNext(delay);
            }
            catch (Exception ex)
            {
                _consecutiveFailures++;
                EmitLog("检测循环异常：" + ex.Message);
                ScheduleNext(15);
            }
            finally
            {
                Interlocked.Exchange(ref _isCheckingFlag, 0);
            }
        }

        private int GetRetryDelaySeconds(int maxRetrySeconds)
        {
            int idx = Math.Min(Math.Max(_consecutiveFailures - 1, 0), _backoffSchedule.Length - 1);
            int step = _backoffSchedule[idx];
            return Math.Min(step, Math.Max(maxRetrySeconds, 10));
        }

        private void ScheduleNext(int seconds)
        {
            if (_disposed) return;
            try
            {
                if (_pollTimer != null) _pollTimer.Change(seconds * 1000, Timeout.Infinite);
            }
            catch { }
        }

        private void PublishState(ConnectionState state, string title, string detail, string uid, string ipv4, int onlineMinutes)
        {
            var snap = new MonitorSnapshot
            {
                State = state,
                StatusTitle = title,
                StatusDetail = detail,
                ActiveUid = uid ?? string.Empty,
                IPv4 = string.IsNullOrEmpty(ipv4) ? "-" : ipv4,
                OnlineMinutes = onlineMinutes,
                LastCheckTime = DateTime.Now
            };
            CurrentSnapshot = snap;
            var stateHandler = StateChanged;
            if (stateHandler != null) stateHandler(snap);
        }

        private void EmitLog(string message)
        {
            ConfigManager.AppendLog(message);
            var logHandler = LogEmitted;
            if (logHandler != null) logHandler(DateTime.Now.ToString("HH:mm:ss") + "  " + message);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            NetworkChange.NetworkAvailabilityChanged -= OnNetworkChanged;
            NetworkChange.NetworkAddressChanged -= OnNetworkChanged;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            try { if (_pollTimer != null) _pollTimer.Dispose(); } catch { }
            try { if (_debounceTimer != null) _debounceTimer.Dispose(); } catch { }
        }
    }
}
