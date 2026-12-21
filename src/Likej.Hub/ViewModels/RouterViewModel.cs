using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Likej.Hub.Core;
using Likej.Hub.Core.Models;
using Likej.Hub.Core.Net;
using Likej.Hub.Core.Routers;

namespace Likej.Hub.ViewModels;

public sealed class RouterViewModel : INotifyPropertyChanged
{
    /// <summary>路由器 syslog 的接收與「網路紀錄」分頁狀態。</summary>
    public NetworkLogViewModel NetLog { get; }

    private RouterInfo? _info;
    private RouterStatus? _status;
    private HashSet<string> _prevMacs = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _prevNames = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<string> _removedOffline = new(StringComparer.OrdinalIgnoreCase);

    private bool _isLoading;
    private bool _hasData;
    private bool _hasError;
    private bool _hasRecentEvents;
    private string _errorText = "";
    private string _subtitle = "";
    private string _lastUpdated = "";
    private string _clientSummary = "0 台裝置";
    private string _wifiClientSummary = "0 台無線裝置";
    private string _overviewDeviceCount = "--";
    private string _ssidLine = "--";
    private string _lanTraffic = "--";
    private string _wlanTraffic = "--";
    private string _initialTitle = "讀取中…";
    private bool _isRenewingWan;
    private bool _showRenewConfirm;
    private string _wanRenewStatus = "";
    private Brush _wanRenewBrush = UiTheme.TextDim;
    private bool _isRedialing;
    private bool _showRedialConfirm;
    private string _redialStatus = "";
    private Brush _redialBrush = UiTheme.TextDim;

    private readonly Dictionary<string, TrafficSample> _traffic = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, TrafficSample> _clientTraffic = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _clientRates = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _clientTrafficLive = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, TrafficSample> _wiredTraffic = new(StringComparer.OrdinalIgnoreCase);
    private DateTime _lastWiredPoll = DateTime.MinValue;
    private int _polling;
    private int _refreshing;
    private IRouterProvider _provider;
    private WifiSettings? _wifiSettings;
    private int _wifiQrEpoch;
    private bool _wifiQrAttempted;
    private string _wanTraffic = "--";
    private string _wanRate = "--";
    private string _lanRate = "--";
    private string _wlanRate = "--";

    private LinkMonitor? _monitor;
    private string _monitorGateway = "";
    private int _linkIntervalSeconds = 20;
    private string _linkStateText = "偵測中…";
    private Brush _linkStateBrush = UiTheme.TextDim;
    private string _latencyText = "--";

    private readonly record struct TrafficSample(long Sent, long Received, DateTime At);

    /// <summary>總覽用的一列：介面、當下速率、開機以來累計。</summary>
    public sealed record TrafficRow(string Name, string Rate, string Total);

    /// <summary>Wi-Fi 卡片的一個頻段：標題列顯示頻段／SSID／功率，細節另外一行。</summary>
    public sealed record WifiBandVm(string Band, string Ssid, string Detail, string PowerText, bool Enabled)
    {
        public string DisplaySsid => string.IsNullOrWhiteSpace(Ssid) ? "未設定 SSID" : Ssid;

        public string PowerLabel
        {
            get
            {
                var power = (PowerText ?? "").Trim();
                if (power.Length == 0) return "";
                // 路由器回報的是 dBm（例如 "26 dBm"），只有純數字才需要補百分比。
                var hasUnit = power.EndsWith("%", StringComparison.Ordinal) ||
                              power.Contains("dBm", StringComparison.OrdinalIgnoreCase) ||
                              power.Contains("mW", StringComparison.OrdinalIgnoreCase);
                return "功率 " + (hasUnit ? power : power + "%");
            }
        }

        public bool ShowPower => Enabled && !string.IsNullOrWhiteSpace(PowerText);
        public bool ShowDisabled => !Enabled;
    }

    /// <summary>Wi-Fi 分頁的掃碼連線卡片：一個頻段一張 QR Code。</summary>
    public sealed record WifiQrVm(
        string Band, string Ssid, string Message, ImageSource? Image,
        string BadgeText, Brush BadgeBrush, Brush BadgeBg)
    {
        public string BandLabel =>
            Band.Contains("5", StringComparison.Ordinal) ? "5 GHz" :
            Band.Contains("2", StringComparison.Ordinal) ? "2.4 GHz" : Band;

        public string DisplaySsid => string.IsNullOrWhiteSpace(Ssid) ? "未設定 SSID" : Ssid;
        public bool HasImage => Image != null;
        public bool ShowMessage => Image == null;
    }

    public RouterViewModel(RouterConfig config, SyslogHub hub)
    {
        Config = config;
        ReloadRemovedDevices();
        NetLog = new NetworkLogViewModel(config, hub);
        _provider = RouterProviders.Resolve(config);
        _linkIntervalSeconds = AppSettingsStore.Load().LinkPingSeconds;
        ReloadAudit();

        // 網路紀錄的「自動記錄」開關同時決定路由器要不要把 syslog 送到這台電腦，
        // 否則使用者開了開關卻什麼都收不到（路由器預設沒有開遠端 syslog）。
        NetLog.AutoRecordChanged += on => _ = ApplySyslogAsync(on);
    }

    public RouterConfig Config { get; private set; }

    /// <summary>本程式對路由器做過的設定變更（封鎖、暫停、LAN、QoS…），由 RouterAudit 存檔。</summary>
    public ObservableCollection<AuditRow> AuditRows { get; } = new();

    public sealed record AuditRow(string Time, string Action, string Detail);

    private bool _hasAudit;
    public bool HasAudit
    {
        get => _hasAudit;
        private set
        {
            if (_hasAudit == value) return;
            _hasAudit = value;
            OnPropertyChanged(nameof(HasAudit));
        }
    }

    /// <summary>紀錄檔位置，顯示在「網路紀錄」分頁，方便直接打開查找。</summary>
    public string AuditPathText => RouterAudit.FilePath;

    private void ReloadAudit()
    {
        AuditRows.Clear();
        foreach (var entry in RouterAudit.Recent(Config.Id, 60))
        {
            var detail = entry.Detail;
            if (entry.Result.Length > 0) detail += "（" + entry.Result + "）";
            AuditRows.Add(new AuditRow(entry.At.ToString("MM/dd HH:mm:ss"), entry.Action, detail));
        }

        HasAudit = AuditRows.Count > 0;
    }

    /// <summary>寫一筆稽核紀錄並更新畫面。失敗也記，才看得出「按了但沒成功」。</summary>
    /// <summary>
    /// 「自動記錄」開關連動路由器：開啟時把 syslog 導到這台電腦（UDP 514），關閉時取消遠端 syslog。
    /// 只有 OpenWrt 能直接改；其他機種仍可在設定視窗手動指定。
    /// </summary>
    private async Task ApplySyslogAsync(bool on)
    {
        if (_provider is not OpenWrtProvider provider) return;

        var ip = on ? SyslogHub.LocalIpFor(Config.Url) : "";
        if (on && ip.Length == 0)
        {
            Audit("開啟 syslog", "找不到這台電腦的區網 IPv4，沒有寫入路由器", "請在設定視窗手動輸入位址。");
            return;
        }

        try
        {
            var error = await provider.SetSyslogAsync(Config, ip);
            Audit(on ? "開啟 syslog" : "關閉 syslog",
                on ? "路由器 → " + ip + "（UDP 514）" : "已取消遠端 syslog", error);
        }
        catch (Exception ex)
        {
            Audit(on ? "開啟 syslog" : "關閉 syslog", "寫入路由器失敗", ex.Message);
        }
    }

    private void Audit(string action, string detail, string? error = null)
    {
        RouterAudit.Log(Config.Id, action, detail, error is null ? "" : "失敗：" + error);
        ReloadAudit();
    }

    /// <summary>被封鎖（MAC 過濾封鎖清單）的裝置 MAC，小寫。白名單模式下不列。</summary>
    private HashSet<string> _blocked = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>DHCP 保留位址：MAC → IP。</summary>
    private Dictionary<string, string> _reserved = new(StringComparer.OrdinalIgnoreCase);
    private string _filterStatus = "";
    private Brush _filterStatusBrush = UiTheme.TextDim;
    private string _portStatus = "";
    private Brush _portStatusBrush = UiTheme.TextDim;
    private string _newPortDescription = "";
    private string _newPortProtocol = "TCP";
    private string _newPortExternal = "";
    private string _newPortInternal = "";
    private string _newPortIp = "";
    private string _webFilterStatus = "";
    private Brush _webFilterStatusBrush = UiTheme.TextDim;
    private string _newWebFilter = "";
    private string _rebootState = "";
    private string _rebootHour = "4";
    private string _rebootMinute = "0";
    private string _rebootStatus = "";
    private Brush _rebootStatusBrush = UiTheme.TextDim;

    public ObservableCollection<ClientRowVm> Clients { get; } = new();

    /// <summary>裝置分頁用：同名裝置群組，一台時直接顯示裝置列。</summary>
    public ObservableCollection<ClientGroupVm> ClientGroups { get; } = new();

    /// <summary>Wi-Fi 頁的裝置列；和「裝置」頁用同一種資料列，點下去也能開詳細資料。</summary>
    public ObservableCollection<ClientRowVm> WifiClients { get; } = new();
    public ObservableCollection<string> RecentEvents { get; } = new();
    public ObservableCollection<KvItem> ConnectionItems { get; } = new();
    public ObservableCollection<KvItem> RouterItems { get; } = new();
    public ObservableCollection<KvItem> LanItems { get; } = new();
    public ObservableCollection<KvItem> TrafficItems { get; } = new();
    public ObservableCollection<KvItem> WanItems { get; } = new();
    public ObservableCollection<KvItem> LanDetailItems { get; } = new();
    public ObservableCollection<WifiBandVm> WifiBands { get; } = new();
    public ObservableCollection<WifiQrVm> WifiQrs { get; } = new();
    public bool HasWifiQrs => WifiQrs.Count > 0;
    public ObservableCollection<KvItem> FilterItems { get; } = new();
    public ObservableCollection<KvItem> RateItems { get; } = new();
    public ObservableCollection<TrafficRow> TrafficRows { get; } = new();
    public ObservableCollection<KvItem> WanTrafficItems { get; } = new();
    public ObservableCollection<KvItem> MonitorItems { get; } = new();

    /// <summary>MAC 過濾清單中的每一筆，可個別解除。</summary>
    public ObservableCollection<BlockRowVm> BlockRows { get; } = new();

    /// <summary>網站過濾清單（這台韌體只比對 HTTP）。</summary>
    public ObservableCollection<string> WebFilterRows { get; } = new();

    public sealed record BlockRowVm(string Mac, string Label, string Detail);

    /// <summary>一筆埠轉發規則（虛擬伺服器）。</summary>
    public sealed record PortRowVm(PortRule Rule)
    {
        public string Title => string.IsNullOrWhiteSpace(Rule.Description) ? "未命名規則" : Rule.Description;
        public string Route => Rule.Protocol + "  " +
                               Rule.ExternalPort + " → " + Rule.LocalIp + ":" + Rule.InternalPort;
    }

    public ObservableCollection<PortRowVm> PortRows { get; } = new();

    /// <summary>限時暫停上網的排程（存在路由器的 firewall 規則）。</summary>
    public ObservableCollection<PauseRowVm> PauseRows { get; } = new();

    public sealed record PauseRowVm(string Mac, string Label, string Detail)
    {
        public string Window => Detail;
    }

    public bool HasPauseRows => PauseRows.Count > 0;
    public string PauseCountText => PauseRows.Count == 0 ? "目前沒有排程" : PauseRows.Count + " 筆排程";

    /// <summary>裝置上線／離線時通知（裝置名稱, 是否上線）。</summary>
    public event Action<string, bool>? DeviceChanged;

    /// <summary>新裝置連上網路時是否發通知（裝置分頁的開關）。</summary>
    public bool NotifyNewDevice
    {
        get => App.Settings.NotifyNewDevice;
        set
        {
            if (App.Settings.NotifyNewDevice == value) return;
            App.Settings.NotifyNewDevice = value;
            AppSettingsStore.Save(App.Settings);
            OnPropertyChanged(nameof(NotifyNewDevice));
        }
    }

    /// <summary>裝置離線時是否發通知（裝置分頁的開關）。</summary>
    public bool NotifyDeviceOffline
    {
        get => App.Settings.NotifyDeviceOffline;
        set
        {
            if (App.Settings.NotifyDeviceOffline == value) return;
            App.Settings.NotifyDeviceOffline = value;
            AppSettingsStore.Save(App.Settings);
            OnPropertyChanged(nameof(NotifyDeviceOffline));
        }
    }

    /// <summary>設定視窗改過通知選項後，讓裝置分頁的開關跟著更新。</summary>
    public void RefreshNotifySettings()
    {
        OnPropertyChanged(nameof(NotifyNewDevice));
        OnPropertyChanged(nameof(NotifyDeviceOffline));
    }

    /// <summary>判定外網中斷。</summary>
    public event Action<DateTimeOffset>? LinkDown;

    /// <summary>外網恢復，附上整段中斷紀錄。</summary>
    public event Action<OutageRecord>? LinkRestored;

    public string ProviderName => _provider.DisplayName;
    public string ProviderFeatureText => FeatureText(_provider.Features);
    public bool ShowRestartCard => _provider.Features.HasFlag(RouterFeature.Restart);
    public bool SupportsClientTraffic => _provider.Features.HasFlag(RouterFeature.ClientTraffic);
    public bool ShowClientTrafficNote => !SupportsClientTraffic;
    public string ClientTrafficNote => SupportsClientTraffic ? "" : "這台路由器不提供個別裝置的流量統計，只看得到連線速率與訊號。";

    /// <summary>這台路由器是否支援由程式修改 MAC 過濾。</summary>
    public bool CanManageFilters => _provider.Features.HasFlag(RouterFeature.MacFilterWrite);

    /// <summary>只有封鎖清單模式才能安全地增減名單；白名單模式動一個就等於封鎖其他人。</summary>
    public bool FilterManageable =>
        CanManageFilters && _info is { } info && !(info.FilterEnabled && info.AllowList);

    public bool HasBlockRows => BlockRows.Count > 0;
    public string BlockListCountText => BlockRows.Count + " 筆";

    /// <summary>這台路由器是否支援由程式讀寫埠轉發。</summary>
    public bool CanManagePorts => _provider.Features.HasFlag(RouterFeature.PortForwarding);

    public bool CanManageDhcp => _provider.Features.HasFlag(RouterFeature.DhcpReservation);

    public bool CanManageWebFilter => _provider.Features.HasFlag(RouterFeature.WebFilter);
    public bool CanManageSchedule => _provider.Features.HasFlag(RouterFeature.ScheduledReboot);

    /// <summary>由程式修改 Wi-Fi 設定（OpenWrt 走 uci wireless）。</summary>
    public bool CanManageWifi => _provider.Features.HasFlag(RouterFeature.WifiWrite);

    /// <summary>由程式修改 LAN IP／DHCP 範圍。</summary>
    public bool CanManageLan => _provider.Features.HasFlag(RouterFeature.LanWrite);

    private RouterModeInfo? _modeInfo;

    /// <summary>LikeJ 韌體目前的運作模式狀態（路由器／橋接 AP）。</summary>
    public RouterModeInfo? ModeInfo
    {
        get => _modeInfo;
        private set
        {
            if (!Set(ref _modeInfo, value)) return;
            OnPropertyChanged(nameof(CanSwitchMode));
            OnPropertyChanged(nameof(IsBridgeMode));
            OnPropertyChanged(nameof(ModeSwitchButtonText));
            UpdateLanModeRow();
        }
    }

    public bool ShowModeSwitch => _provider.Features.HasFlag(RouterFeature.ModeSwitch);
    public bool CanSwitchMode => ShowModeSwitch && _modeInfo is { SwitchReady: true };
    public bool IsBridgeMode => _modeInfo?.IsBridge == true;
    public string ModeSwitchButtonText =>
        _modeInfo is null ? "切換模式" : (_modeInfo.IsBridge ? "切換為路由器模式" : "切換為橋接模式");

    /// <summary>流量整形（總頻寬、Wi-Fi／有線優先權、個別裝置限速）。</summary>
    public bool CanManageQos => _provider.Features.HasFlag(RouterFeature.Qos);

    /// <summary>限時暫停上網（時段規則）。</summary>
    public bool CanManagePause => _provider.Features.HasFlag(RouterFeature.Pause);

    /// <summary>WPS 按鈕配對（PBC）。</summary>
    public bool CanManageWps => _provider.Features.HasFlag(RouterFeature.Wps);

    /// <summary>強制單一台 Wi-Fi 裝置斷線重連（OpenWrt hostapd deauth）。</summary>
    public bool CanReconnect => _provider.Features.HasFlag(RouterFeature.Reconnect);

    public async Task<(IWpsPairingSession? Session, string? Error)> StartWpsPbcAsync()
    {
        if (!CanManageWps) return (null, "這台路由器不支援 WPS 快速配對。");
        try
        {
            var session = await _provider.StartWpsPbcAsync(Config);
            if (session is null) return (null, "這台路由器不支援 WPS 快速配對。");
            Audit("WPS 快速配對", "已啟動按鈕配對（PBC，約 2 分鐘）");
            return (session, null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Audit("WPS 快速配對", "啟動按鈕配對（PBC）", ex.Message);
            return (null, "啟動 WPS 配對失敗：" + ex.Message);
        }
    }

    public Task<WifiSettings?> LoadWifiSettingsAsync() => _provider.LoadWifiSettingsAsync(Config);

    public Task<string?> ApplyWifiSettingsAsync(WifiSettings settings) =>
        _provider.ApplyWifiSettingsAsync(Config, settings);

    public Task<LanSettings?> LoadLanSettingsAsync() => _provider.LoadLanSettingsAsync(Config);

    public async Task<string?> ApplyLanSettingsAsync(LanSettings settings)
    {
        var error = await _provider.ApplyLanSettingsAsync(Config, settings);
        Audit("LAN 設定",
            settings.Ip + "/" + settings.Mask + "　DHCP " + settings.DhcpStart + "+" + settings.DhcpLimit +
            "　租約 " + settings.LeaseTime, error);
        return error;
    }

    public async Task LoadModeAsync()
    {
        if (!ShowModeSwitch)
        {
            ModeInfo = null;
            return;
        }
        try
        {
            ModeInfo = await _provider.LoadModeAsync(Config);
        }
        catch
        {
            // 模式狀態查詢失敗不影響主畫面
        }
    }

    public async Task<RouterModeSwitchResult> SwitchModeAsync(string targetMode)
    {
        if (!ShowModeSwitch)
            return new RouterModeSwitchResult(false, "這台路由器不支援由程式切換運作模式。", false, false, "", "", "", "");
        var result = await _provider.SwitchModeAsync(Config, targetMode);
        var targetLabel = targetMode == "bridge" ? "橋接／AP 模式" : "路由器模式";
        Audit("切換運作模式", "切換為" + targetLabel,
            result.Ok ? null : (string.IsNullOrWhiteSpace(result.Error) ? "切換失敗" : result.Error));
        return result;
    }

    public Task<QosSettings?> LoadQosSettingsAsync() => _provider.LoadQosSettingsAsync(Config);

    public async Task<string?> ApplyQosSettingsAsync(QosSettings settings)
    {
        var error = await _provider.ApplyQosSettingsAsync(Config, settings);
        Audit("流量整形",
            (settings.Enabled ? "啟用" : "停用") + "　上傳 " + settings.UpKbps + " kbps　下載 " + settings.DownKbps +
            " kbps　優先權 Wi-Fi " + settings.WifiPriority + "／有線 " + settings.LanPriority, error);
        return error;
    }

    public Task<IReadOnlyList<DeviceLimit>> LoadDeviceLimitsAsync() =>
        _provider.LoadDeviceLimitsAsync(Config);

    public async Task<string?> SetDeviceLimitAsync(DeviceLimit limit)
    {
        var error = await _provider.SetDeviceLimitAsync(Config, limit);
        Audit("裝置限速",
            (string.IsNullOrWhiteSpace(limit.Name) ? limit.Mac : limit.Name + "（" + limit.Mac + "）") +
            "　下載 " + limit.DownloadKbps + "／上傳 " + limit.UploadKbps + " kbps　優先權 " + limit.Priority, error);
        return error;
    }

    public Task<IReadOnlyList<PauseRule>> LoadPauseRulesAsync() =>
        _provider.LoadPauseRulesAsync(Config);

    public async Task<string?> SetPauseRuleAsync(PauseRule rule)
    {
        var error = await _provider.SetPauseRuleAsync(Config, rule);
        Audit("暫停排程",
            (string.IsNullOrWhiteSpace(rule.Name) ? rule.Mac : rule.Name + "（" + rule.Mac + "）") +
            "　" + rule.WindowText + "　" + rule.Weekdays + (rule.Enabled ? "" : "　（停用）"), error);
        return error;
    }

    public async Task<string?> ClearPauseRuleAsync(string mac)
    {
        var error = await _provider.ClearPauseRuleAsync(Config, mac);
        Audit("取消暫停排程", mac, error);
        return error;
    }

    public async Task<string?> SetPauseOnceAsync(string mac, string name, int minutes)
    {
        var error = await _provider.SetPauseOnceAsync(Config, mac, name, minutes);
        Audit("暫停上網",
            (string.IsNullOrWhiteSpace(name) ? mac : name + "（" + mac + "）") + "　" + minutes + " 分鐘", error);
        return error;
    }

    /// <summary>
    /// 讓一台 Wi-Fi 裝置強制斷線重連（路由器送出 deauth）。只影響這一台，
    /// 其他裝置與 WAN 完全不受影響；裝置通常幾秒內自己連回來。
    /// </summary>
    public async Task<string?> ReconnectAsync(string mac, string name)
    {
        if (string.IsNullOrWhiteSpace(mac)) return "這台裝置沒有 MAC 位址。";

        string? error;
        try
        {
            error = await _provider.ReconnectAsync(Config, mac);
        }
        catch (Exception ex)
        {
            error = "強制重連失敗：" + ex.Message;
        }

        // 不在這裡先把畫面標成離線：手機常常一兩秒就重連回來，先標離線反而會
        // 出現「明明已連上卻顯示斷線」。讓下一次 30 秒刷新依路由器的實際狀態更新。
        Audit("強制重連",
            string.IsNullOrWhiteSpace(name) ? name ?? mac : name + "（" + mac + "）", error);
        return error;
    }

    /// <summary>
    /// 送 Wake-on-LAN 魔術封包喚醒已關機／休眠的裝置。只從這台電腦往區網廣播，
    /// 不經過路由器、不改任何設定，所以對現在正在使用的網路沒有影響。
    /// </summary>
    public async Task<string?> WakeAsync(string mac, string lastIp = "")
    {
        if (string.IsNullOrWhiteSpace(mac)) return "這台裝置沒有 MAC 位址，無法喚醒。";

        var broadcast = Likej.Hub.Core.Net.WakeOnLan.BroadcastFor(_info?.LanIp ?? "");
        try
        {
            var sent = await Likej.Hub.Core.Net.WakeOnLan.SendAsync(mac, lastIp, broadcast);
            return sent ? null : "魔術封包送不出去，請確認這台電腦與裝置在同一個區網。";
        }
        catch (Exception ex)
        {
            return "喚醒失敗：" + ex.Message;
        }
    }

    /// <summary>路由器的系統健康狀態；讀不到時為 null，總覽頁的卡片就不顯示。</summary>
    public RouterStatus? Status
    {
        get => _status;
        private set
        {
            if (!Set(ref _status, value)) return;
            OnPropertyChanged(nameof(HasStatus));
        }
    }

    public bool HasStatus => _status is not null;

    /// <summary>重新讀取路由器狀態（開機時間、負載、記憶體、儲存空間）。</summary>
    public async Task LoadStatusAsync()
    {
        try
        {
            Status = await _provider.LoadStatusAsync(Config);
        }
        catch
        {
            // 狀態只是附加資訊，讀不到不影響主要畫面。
            Status = null;
        }
    }

    /// <summary>重新讀取限時暫停排程並更新「排程」頁的清單。</summary>
    public async Task LoadPauseRowsAsync()
    {
        try
        {
            var rules = await _provider.LoadPauseRulesAsync(Config);
            var known = (_info?.Clients ?? Array.Empty<RouterClient>())
                .GroupBy(c => c.Mac.Trim().ToLowerInvariant(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            PauseRows.Clear();
            foreach (var rule in rules.OrderBy(r => r.Mac, StringComparer.OrdinalIgnoreCase))
            {
                var mac = rule.Mac.Trim().ToLowerInvariant();
                var label = string.IsNullOrWhiteSpace(rule.Name) ? mac : rule.Name;
                if (known.TryGetValue(mac, out var client))
                    label = client.BestName;

                var days = DaysLabel(rule.Weekdays);
                var detail = rule.WindowText + (days.Length > 0 ? " · " + days : "") +
                             (rule.Enabled ? "" : " · 已停用");
                PauseRows.Add(new PauseRowVm(mac, label, detail));
            }

            OnPropertyChanged(nameof(HasPauseRows));
            OnPropertyChanged(nameof(PauseCountText));
        }
        catch
        {
            // 讀不到排程不影響其他資訊。
        }
    }

    private static string DaysLabel(string weekdays)
    {
        var text = (weekdays ?? "").Trim();
        if (text.Length == 0) return "";
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 7) return "每天";
        if (parts.Length == 2 &&
            parts.Contains("Sat", StringComparer.OrdinalIgnoreCase) &&
            parts.Contains("Sun", StringComparer.OrdinalIgnoreCase)) return "週末";
        if (parts.Length == 5 &&
            parts.Contains("Mon", StringComparer.OrdinalIgnoreCase) &&
            parts.Contains("Fri", StringComparer.OrdinalIgnoreCase)) return "平日";
        return text;
    }
    public bool HasWebFilterRows => WebFilterRows.Count > 0;
    public string WebFilterCountText => WebFilterRows.Count + " 個網站";
    public bool HasPortRows => PortRows.Count > 0;
    public string PortCountText => PortRows.Count + " 筆";
    public string ExternalAddress => string.IsNullOrWhiteSpace(_info?.WanIp) ? "--" : _info!.WanIp;
    public ObservableCollection<string> DeviceIps { get; } = new();

    /// <summary>目前裝置的 IP，讓使用者知道可以填哪些。</summary>
    public string DeviceIpHint => DeviceIps.Count == 0
        ? "目前沒有可用的裝置 IP。"
        : "目前裝置：" + string.Join("、", DeviceIps.Take(8)) + (DeviceIps.Count > 8 ? " …" : "");

    public string NewPortDescription
    {
        get => _newPortDescription;
        set => Set(ref _newPortDescription, value);
    }

    public string NewPortProtocol
    {
        get => _newPortProtocol;
        set => Set(ref _newPortProtocol, value);
    }

    public string NewPortExternal
    {
        get => _newPortExternal;
        set => Set(ref _newPortExternal, value);
    }

    public string NewPortInternal
    {
        get => _newPortInternal;
        set => Set(ref _newPortInternal, value);
    }

    public string NewPortIp
    {
        get => _newPortIp;
        set => Set(ref _newPortIp, value);
    }

    public string PortStatus
    {
        get => _portStatus;
        private set
        {
            if (Set(ref _portStatus, value)) OnPropertyChanged(nameof(HasPortStatus));
        }
    }

    public bool HasPortStatus => PortStatus.Length > 0;

    public Brush PortStatusBrush
    {
        get => _portStatusBrush;
        private set => Set(ref _portStatusBrush, value);
    }

    public string NewWebFilter
    {
        get => _newWebFilter;
        set => Set(ref _newWebFilter, value);
    }

    public string WebFilterStatus
    {
        get => _webFilterStatus;
        private set
        {
            if (Set(ref _webFilterStatus, value)) OnPropertyChanged(nameof(HasWebFilterStatus));
        }
    }

    public bool HasWebFilterStatus => WebFilterStatus.Length > 0;

    public Brush WebFilterStatusBrush
    {
        get => _webFilterStatusBrush;
        private set => Set(ref _webFilterStatusBrush, value);
    }

    public string RebootState
    {
        get => _rebootState;
        private set => Set(ref _rebootState, value);
    }

    public string RebootHour
    {
        get => _rebootHour;
        set => Set(ref _rebootHour, value);
    }

    public string RebootMinute
    {
        get => _rebootMinute;
        set => Set(ref _rebootMinute, value);
    }

    public string RebootStatus
    {
        get => _rebootStatus;
        private set
        {
            if (Set(ref _rebootStatus, value)) OnPropertyChanged(nameof(HasRebootStatus));
        }
    }

    public bool HasRebootStatus => RebootStatus.Length > 0;

    public Brush RebootStatusBrush
    {
        get => _rebootStatusBrush;
        private set => Set(ref _rebootStatusBrush, value);
    }

    public string FilterStatus
    {
        get => _filterStatus;
        private set
        {
            if (Set(ref _filterStatus, value)) OnPropertyChanged(nameof(HasFilterStatus));
        }
    }

    public Brush FilterStatusBrush
    {
        get => _filterStatusBrush;
        private set => Set(ref _filterStatusBrush, value);
    }

    public bool HasFilterStatus => FilterStatus.Length > 0;

    private void SetFilterStatus(string text, Brush brush)
    {
        FilterStatusBrush = brush;
        FilterStatus = text;
    }

    public bool IsLoading { get => _isLoading; private set { if (Set(ref _isLoading, value)) { OnPropertyChanged(nameof(CanRefresh)); OnPropertyChanged(nameof(CanRenewWan)); OnPropertyChanged(nameof(CanRedial)); OnPropertyChanged(nameof(InitialTitle)); NotifyStatus(); UpdateSubtitle(); } } }
    public bool HasData { get => _hasData; private set { if (Set(ref _hasData, value)) { OnPropertyChanged(nameof(ShowInitial)); OnPropertyChanged(nameof(CanRenewWan)); OnPropertyChanged(nameof(CanRedial)); NotifyStatus(); } } }
    public bool ShowInitial => !HasData;
    public bool CanRefresh => !IsLoading && !IsRenewingWan && !IsRedialing;
    public bool HasError { get => _hasError; private set { if (Set(ref _hasError, value)) NotifyStatus(); } }
    public bool IsRenewingWan
    {
        get => _isRenewingWan;
        private set
        {
            if (!Set(ref _isRenewingWan, value)) return;
            OnPropertyChanged(nameof(CanRefresh));
            OnPropertyChanged(nameof(CanRenewWan));
            OnPropertyChanged(nameof(CanRedial));
            OnPropertyChanged(nameof(ShowRenewIdle));
            OnPropertyChanged(nameof(HasWanRenewStatus));
            NotifyStatus();
            UpdateSubtitle();
        }
    }

    public bool ShowRenewConfirm
    {
        get => _showRenewConfirm;
        private set
        {
            if (!Set(ref _showRenewConfirm, value)) return;
            OnPropertyChanged(nameof(ShowRenewIdle));
        }
    }

    public bool ShowRenewIdle => !ShowRenewConfirm && !IsRenewingWan;
    public bool CanRenewWan => HasData && !IsLoading && !IsRenewingWan && !IsRedialing;
    public bool HasWanRenewStatus => !IsRenewingWan && WanRenewStatus.Length > 0;

    public string WanRenewStatus
    {
        get => _wanRenewStatus;
        private set
        {
            if (!Set(ref _wanRenewStatus, value)) return;
            OnPropertyChanged(nameof(HasWanRenewStatus));
        }
    }

    public Brush WanRenewBrush { get => _wanRenewBrush; private set => Set(ref _wanRenewBrush, value); }

    public bool IsRedialing
    {
        get => _isRedialing;
        private set
        {
            if (!Set(ref _isRedialing, value)) return;
            OnPropertyChanged(nameof(CanRefresh));
            OnPropertyChanged(nameof(CanRedial));
            OnPropertyChanged(nameof(CanRenewWan));
            OnPropertyChanged(nameof(ShowRedialIdle));
            OnPropertyChanged(nameof(HasRedialStatus));
            NotifyStatus();
            UpdateSubtitle();
        }
    }

    public bool ShowRedialConfirm
    {
        get => _showRedialConfirm;
        private set
        {
            if (!Set(ref _showRedialConfirm, value)) return;
            OnPropertyChanged(nameof(ShowRedialIdle));
        }
    }

    public bool ShowRedialIdle => !ShowRedialConfirm && !IsRedialing;
    public bool CanRedial => HasData && !IsLoading && !IsRenewingWan && !IsRedialing;
    public bool HasRedialStatus => !IsRedialing && RedialStatus.Length > 0;

    public string RedialStatus
    {
        get => _redialStatus;
        private set
        {
            if (!Set(ref _redialStatus, value)) return;
            OnPropertyChanged(nameof(HasRedialStatus));
        }
    }

    public Brush RedialBrush { get => _redialBrush; private set => Set(ref _redialBrush, value); }

    public bool HasRecentEvents { get => _hasRecentEvents; private set => Set(ref _hasRecentEvents, value); }
    public string ErrorText { get => _errorText; private set => Set(ref _errorText, value); }
    public string Subtitle { get => _subtitle; private set => Set(ref _subtitle, value); }
    public string LastUpdated { get => _lastUpdated; private set => Set(ref _lastUpdated, value); }
    public string ClientSummary { get => _clientSummary; private set => Set(ref _clientSummary, value); }
    public string WifiClientSummary { get => _wifiClientSummary; private set => Set(ref _wifiClientSummary, value); }
    public string OverviewDeviceCount { get => _overviewDeviceCount; private set => Set(ref _overviewDeviceCount, value); }
    public string SsidLine { get => _ssidLine; private set => Set(ref _ssidLine, value); }
    public string LanTraffic { get => _lanTraffic; private set => Set(ref _lanTraffic, value); }
    public string WlanTraffic { get => _wlanTraffic; private set => Set(ref _wlanTraffic, value); }
    public string WanTraffic { get => _wanTraffic; private set => Set(ref _wanTraffic, value); }
    public string WanRate { get => _wanRate; private set => Set(ref _wanRate, value); }
    public string LanRate { get => _lanRate; private set => Set(ref _lanRate, value); }
    public string WlanRate { get => _wlanRate; private set => Set(ref _wlanRate, value); }
    public string InitialTitle { get => _initialTitle; private set => Set(ref _initialTitle, value); }

    public string LinkStateText { get => _linkStateText; private set => Set(ref _linkStateText, value); }

    public Brush LinkStateBrush
    {
        get => _linkStateBrush;
        private set
        {
            if (Set(ref _linkStateBrush, value)) OnPropertyChanged(nameof(LinkStateBg));
        }
    }

    public Brush LinkStateBg => UiTheme.WithAlpha(LinkStateBrush, 0.12);
    public string LatencyText { get => _latencyText; private set => Set(ref _latencyText, value); }
    public bool LinkMonitoring => _monitor?.Running == true;

    public string OnlineCountText => _info == null ? "--" : _info.Clients.Count(c => c.Online).ToString();
    public string WifiCountText => _info == null ? "--" : _info.Clients.Count(c => c.Wireless).ToString();
    public string WiredCountText => _info == null ? "--" : _info.Clients.Count(c => c.Online && !c.Wireless).ToString();
    public string OfflineCountText => _info == null ? "--" : _info.Clients.Count(c => !c.Online).ToString();

    public string StatusText =>
        IsRenewingWan ? "重新啟動中"
        : IsRedialing ? "重新撥號中"
        : IsLoading ? "更新中" : HasError ? "離線" : HasData ? "已連線" : "待連線";

    public Brush StatusBrush =>
        IsRenewingWan || IsRedialing ? UiTheme.Amber
        : IsLoading ? UiTheme.Amber
        : HasError ? UiTheme.Red
        : HasData ? UiTheme.Green
        : UiTheme.TextDim;

    public Brush StatusBg => UiTheme.WithAlpha(StatusBrush, 0.12);

    public void SetConfig(RouterConfig config)
    {
        Config = config;
        ReloadRemovedDevices();
        _wifiQrEpoch++;
        _wifiSettings = null;
        _wifiQrAttempted = false;
        WifiQrs.Clear();
        OnPropertyChanged(nameof(HasWifiQrs));
        ModeInfo = null;
        NetLog.SetSource(SyslogHub.SourceOf(config));
        var provider = RouterProviders.Resolve(config);
        if (!ReferenceEquals(provider, _provider))
        {
            _provider = provider;
            _traffic.Clear();
            _clientTraffic.Clear();
            _clientRates.Clear();
            _clientTrafficLive.Clear();
            _wiredTraffic.Clear();
            _lastWiredPoll = DateTime.MinValue;
            OnPropertyChanged(nameof(ProviderName));
            OnPropertyChanged(nameof(ProviderFeatureText));
            OnPropertyChanged(nameof(ShowRestartCard));
            OnPropertyChanged(nameof(SupportsClientTraffic));
            OnPropertyChanged(nameof(ShowClientTrafficNote));
            OnPropertyChanged(nameof(ClientTrafficNote));
            OnPropertyChanged(nameof(CanManageWifi));
            OnPropertyChanged(nameof(CanManageLan));
            OnPropertyChanged(nameof(ShowModeSwitch));
            OnPropertyChanged(nameof(CanSwitchMode));
            OnPropertyChanged(nameof(CanManageQos));
            OnPropertyChanged(nameof(CanManagePause));
            OnPropertyChanged(nameof(CanManageWps));
            OnPropertyChanged(nameof(CanReconnect));
        }
        UpdateSubtitle();
    }

    /// <summary>
    /// 輕量更新：只讀介面累計值並重算速率。給短週期計時器呼叫；失敗就維持原畫面，下一輪再試。
    /// </summary>
    public async Task PollTrafficAsync()
    {
        if (!HasData || IsLoading || IsRenewingWan || IsRedialing) return;
        // 完整刷新在跑時不要同時打路由器：兩邊都會重設 _traffic 基準點，速率會抖動。
        if (Volatile.Read(ref _refreshing) == 1) return;
        if (Interlocked.Exchange(ref _polling, 1) == 1) return;

        try
        {
            var stats = await _provider.ReadTrafficAsync(Config);
            if (stats.Count > 0) UpdateRates(stats);
            await UpdateClientRatesAsync();
            await UpdateWiredRatesAsync();
        }
        catch
        {
            // 背景更新失敗不影響畫面
        }
        finally
        {
            Interlocked.Exchange(ref _polling, 0);
        }
    }

    public async Task RefreshAsync()
    {
        if (IsLoading || IsRenewingWan || IsRedialing) return;
        Interlocked.Exchange(ref _refreshing, 1);
        IsLoading = true;
        HasError = false;
        ErrorText = "";
        UpdateSubtitle();
        // 短週期輪詢可能已經在打路由器：等它結束再開始（最多 6 秒）。
        // 兩邊同時跑會各自重設速率基準點，畫面上的速率會瞬間爆衝或歸零，
        // 而且會讓路由器多一倍負載。IsLoading 已設 true，新的輪詢不會再進來。
        for (var i = 0; i < 60 && Volatile.Read(ref _polling) == 1; i++)
            await Task.Delay(100);
        var applied = false;
        try
        {
            // 路由器卡住時不要讓畫面停在「更新中」好幾分鐘：45 秒就放棄並顯示錯誤。
            // 逾時要涵蓋整段刷新（含保留位址與附屬查詢），否則主畫面讀完後
            // 後面的查詢仍可能各自卡住，IsLoading 就一直不會歸零。
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            var token = timeout.Token;
            var snapshot = await _provider.LoadAsync(Config, token);
            await LoadReservationsAsync(token);
            Apply(snapshot);
            applied = true;
            LastUpdated = DateTime.Now.ToString("HH:mm:ss");
            HasData = true;
            EnsureMonitoring();
            UpdateSubtitle();

            // 這些查詢彼此獨立，並行讀取；單獨失敗不影響主要畫面。
            // 但它們沒有取消權杖，所以要自己跟逾時賽跑，否則某個查詢卡住時
            // IsLoading 會一直掛著，整個畫面看起來像當掉。
            var extras = new List<Task> { LoadStatusAsync() };
            if (ShowModeSwitch) extras.Add(LoadModeAsync());
            if (CanManagePorts) extras.Add(LoadPortRulesAsync());
            if (CanManageWebFilter) extras.Add(LoadWebFilterAsync());
            if (CanManageSchedule) extras.Add(LoadRebootScheduleAsync());
            if (CanManagePause) extras.Add(LoadPauseRowsAsync());
            if (_provider.Features.HasFlag(RouterFeature.Wifi)) extras.Add(LoadWifiQrAsync());
            if (extras.Count > 0)
            {
                var all = Task.WhenAll(extras);
                var finished = await Task.WhenAny(all, Task.Delay(Timeout.Infinite, token));
                if (finished != all) throw new OperationCanceledException(token);
                await all;
            }
        }
        catch (OperationCanceledException) when (applied)
        {
            // 主要資料已經更新，只有附屬資訊（系統狀態、排程…）逾時：低調跳過，
            // 下一輪重新整理會再補上，不要為了附加資訊把整個畫面標成失敗。
        }
        catch (OperationCanceledException)
        {
            // 這裡唯一的取消來源就是上面那個 45 秒逾時，連主要資料都沒讀到。
            HasError = true;
            ErrorText = "路由器回應逾時（45 秒），請確認它還在同一網段。";
            InitialTitle = HasData ? "更新逾時" : "讀不到路由器";
            UpdateSubtitle();
        }
        catch (Exception ex)
        {
            HasError = true;
            ErrorText = ex.Message;
            InitialTitle = HasData ? "更新失敗" : "讀不到路由器";
            UpdateSubtitle();
        }
        finally
        {
            IsLoading = false;
            Interlocked.Exchange(ref _refreshing, 0);
            if (!HasData && !HasError) InitialTitle = "讀取中…";
            UpdateSubtitle();
        }
    }

    public void AskRenewWan()
    {
        if (!CanRenewWan) return;
        WanRenewStatus = "";
        ShowRenewConfirm = true;
    }

    public void CancelRenewWan()
    {
        ShowRenewConfirm = false;
        WanRenewStatus = "";
        WanRenewBrush = UiTheme.TextDim;
    }

    /// <summary>
    /// 重新啟動路由器，等它回來後再讀一次 WAN 資訊。
    /// 這台韌體不支援 RenewWanConnection，ISP 短期內也不會換 IP，
    /// 所以這裡只提供「重新啟動」，不假裝能更換外部 IP。
    /// </summary>
    public async Task RenewWanAsync()
    {
        if (IsRenewingWan || IsLoading) return;

        ShowRenewConfirm = false;
        IsRenewingWan = true;
        // 路由器重開一定會斷線，這段時間不要記成線路故障。
        StopMonitoring();
        var before = _info?.WanIp ?? "";

        try
        {
            WanRenewBrush = UiTheme.Amber;
            WanRenewStatus = "正在送出重新啟動指令…";

            await _provider.RestartAsync(Config);

            WanRenewStatus = "路由器重新啟動中，約需 1～2 分鐘…";
            var back = await _provider.WaitUntilOnlineAsync(
                Config,
                TimeSpan.FromMinutes(3),
                text => WanRenewStatus = text);

            if (!back)
            {
                WanRenewBrush = UiTheme.Red;
                WanRenewStatus = "路由器沒有在時間內回來，請稍後按重新整理。";
                return;
            }

            WanRenewStatus = "路由器已回來，正在讀取新的連線資訊…";

            // 剛開機時 WAN 可能還沒撥號完成，重試幾次再判定。
            RouterSnapshot? after = null;
            for (var i = 0; i < 10 && after == null; i++)
            {
                await Task.Delay(TimeSpan.FromSeconds(5));
                var loaded = await TryLoadAsync();
                if (loaded != null && !string.IsNullOrWhiteSpace(loaded.Info.WanIp)) after = loaded;
            }

            if (after == null)
            {
                WanRenewBrush = UiTheme.Red;
                WanRenewStatus = "路由器已回來，但還讀不到 WAN 資訊，請稍後按重新整理。";
                return;
            }

            CompleteRenew(before, after);
        }
        catch (OperationCanceledException)
        {
            WanRenewBrush = UiTheme.Red;
            WanRenewStatus = "等待路由器時逾時；請稍後按重新整理確認結果。";
        }
        catch (Exception ex)
        {
            WanRenewBrush = UiTheme.Red;
            WanRenewStatus = "重新啟動失敗：" + ex.Message;
        }
        finally
        {
            IsRenewingWan = false;
            EnsureMonitoring();
        }
    }

    /// <summary>讀取失敗（含 HttpClient 逾時）一律當成「還讀不到」，不要當成使用者取消。</summary>
    private async Task<RouterSnapshot?> TryLoadAsync()
    {
        try
        {
            return await _provider.LoadAsync(Config);
        }
        catch
        {
            return null;
        }
    }

    private void CompleteRenew(string before, RouterSnapshot snapshot)
    {
        var info = snapshot.Info;
        Apply(snapshot);
        HasData = true;
        LastUpdated = DateTime.Now.ToString("HH:mm:ss");
        UpdateSubtitle();

        var after = info.WanIp;
        if (!string.IsNullOrWhiteSpace(after) &&
            !string.Equals(after, before, StringComparison.OrdinalIgnoreCase))
        {
            WanRenewBrush = UiTheme.Green;
            WanRenewStatus = "路由器已重新啟動，外部 IP 已變更：" +
                             (string.IsNullOrWhiteSpace(before) ? "--" : before) + " → " + after;
        }
        else
        {
            WanRenewBrush = UiTheme.TextDim;
            WanRenewStatus = "路由器已重新啟動，外部 IP 不變（" +
                             (string.IsNullOrWhiteSpace(after) ? "--" : after) + "）。";
        }
    }

    public void AskRedial()
    {
        if (!CanRedial) return;
        RedialStatus = "";
        ShowRedialConfirm = true;
    }

    public void CancelRedial()
    {
        ShowRedialConfirm = false;
        RedialStatus = "";
        RedialBrush = UiTheme.TextDim;
    }

    /// <summary>
    /// PPPoE 重新撥號：掛斷後重新撥號，只重連 WAN，不改寫任何設定。
    /// 斷線期間同樣先暫停線路監控，避免被記成線路故障。
    /// </summary>
    public async Task RedialWanAsync()
    {
        if (IsRedialing || IsLoading || IsRenewingWan) return;

        if (!(_info?.WanType ?? "").Contains("PPPoE", StringComparison.OrdinalIgnoreCase))
        {
            RedialBrush = UiTheme.Red;
            RedialStatus = "目前的 WAN 不是 PPPoE，無法使用重新撥號。";
            return;
        }

        ShowRedialConfirm = false;
        IsRedialing = true;
        StopMonitoring();
        var before = _info?.WanIp ?? "";

        try
        {
            RedialBrush = UiTheme.Amber;
            RedialStatus = "正在送出斷線指令…";

            await _provider.RedialWanAsync(Config, text => RedialStatus = text);

            RedialStatus = "PPPoE 重新撥號中，約需 30～60 秒…";
            var up = await _provider.WaitUntilWanUpAsync(
                Config,
                TimeSpan.FromMinutes(3),
                text => RedialStatus = text);

            if (!up)
            {
                RedialBrush = UiTheme.Red;
                RedialStatus = "沒有在時間內重新連上，請稍後按重新整理確認。";
                return;
            }

            RedialStatus = "已重新連上，正在讀取新的連線資訊…";

            RouterSnapshot? after = null;
            for (var i = 0; i < 6; i++)
            {
                await Task.Delay(TimeSpan.FromSeconds(4));
                var loaded = await TryLoadAsync();
                if (loaded != null && !string.IsNullOrWhiteSpace(loaded.Info.WanIp))
                {
                    after = loaded;
                    break;
                }
            }

            if (after == null)
            {
                RedialBrush = UiTheme.Red;
                RedialStatus = "已重新連上，但還讀不到 WAN 資訊，請稍後按重新整理。";
                return;
            }

            CompleteRedial(before, after);
        }
        catch (OperationCanceledException)
        {
            RedialBrush = UiTheme.Red;
            RedialStatus = "等待重新撥號時逾時；請稍後按重新整理確認結果。";
        }
        catch (Exception ex)
        {
            RedialBrush = UiTheme.Red;
            RedialStatus = "重新撥號失敗：" + ex.Message;
        }
        finally
        {
            IsRedialing = false;
            EnsureMonitoring();
        }
    }

    private void CompleteRedial(string before, RouterSnapshot snapshot)
    {
        var info = snapshot.Info;
        Apply(snapshot);
        HasData = true;
        LastUpdated = DateTime.Now.ToString("HH:mm:ss");
        UpdateSubtitle();

        var after = info.WanIp;
        if (!string.IsNullOrWhiteSpace(after) &&
            !string.Equals(after, before, StringComparison.OrdinalIgnoreCase))
        {
            RedialBrush = UiTheme.Green;
            RedialStatus = "PPPoE 已重新撥號，外部 IP 已變更：" +
                           (string.IsNullOrWhiteSpace(before) ? "--" : before) + " → " + after;
        }
        else
        {
            RedialBrush = UiTheme.TextDim;
            RedialStatus = "PPPoE 已重新撥號，外部 IP 不變（" +
                           (string.IsNullOrWhiteSpace(after) ? "--" : after) + "）。";
        }
    }

    /// <summary>重新讀取 Wi-Fi 設定（含密碼）並更新 QR Code；只在記憶體中處理，失敗不影響主畫面。</summary>
    public async Task LoadWifiQrAsync()
    {
        var epoch = _wifiQrEpoch;
        var provider = _provider;
        try
        {
            var settings = provider.Features.HasFlag(RouterFeature.Wifi)
                ? await provider.LoadWifiSettingsAsync(Config)
                : null;
            if (epoch != _wifiQrEpoch || !ReferenceEquals(provider, _provider)) return;
            _wifiSettings = settings;
        }
        catch
        {
            if (epoch != _wifiQrEpoch || !ReferenceEquals(provider, _provider)) return;
            _wifiSettings = null;
        }
        _wifiQrAttempted = true;
        RebuildWifiQrs();
    }

    private void RebuildWifiQrs()
    {
        var info = _info;
        var rows = new List<WifiQrVm>();
        var haveSettings = _wifiSettings is { Bands.Count: > 0 };
        if (haveSettings)
        {
            foreach (var band in _wifiSettings!.Bands)
            {
                var radio = info?.Radios.FirstOrDefault(r => string.Equals(r.Band, band.Band, StringComparison.OrdinalIgnoreCase));
                var ssid = string.IsNullOrWhiteSpace(band.Ssid) ? radio?.Ssid ?? "" : band.Ssid;
                var security = string.IsNullOrWhiteSpace(band.Security) ? radio?.Security ?? "" : band.Security;
                rows.Add(BuildWifiQr(band.Band, band.Enabled, ssid, band.Password, security,
                    haveSettings: true, loading: false));
            }
        }
        else if (info != null && info.Radios.Count > 0)
        {
            foreach (var radio in info.Radios)
                rows.Add(BuildWifiQr(radio.Band, radio.Enabled, radio.Ssid, "", radio.Security,
                    haveSettings: false, loading: !_wifiQrAttempted));
        }
        else if (info != null && !string.IsNullOrWhiteSpace(info.Ssid))
        {
            rows.Add(BuildWifiQr("Wi-Fi", true, info.Ssid, "", "", haveSettings: false, loading: !_wifiQrAttempted));
        }

        WifiQrs.Clear();
        foreach (var row in rows) WifiQrs.Add(row);
        OnPropertyChanged(nameof(HasWifiQrs));
    }

    private static WifiQrVm BuildWifiQr(
        string band, bool enabled, string ssid, string password, string security,
        bool haveSettings, bool loading)
    {
        var open = WifiQr.IsOpenSecurity(security);
        string badge;
        Brush badgeBrush, badgeBg;
        if (!enabled)
        {
            badge = "已停用";
            badgeBrush = UiTheme.Amber;
            badgeBg = UiTheme.WithAlpha(UiTheme.Amber, 0.12);
        }
        else if (open)
        {
            badge = "開放網路";
            badgeBrush = UiTheme.Amber;
            badgeBg = UiTheme.WithAlpha(UiTheme.Amber, 0.12);
        }
        else
        {
            badge = "加密網路";
            badgeBrush = UiTheme.Green;
            badgeBg = UiTheme.WithAlpha(UiTheme.Green, 0.12);
        }

        string message = "";
        ImageSource? image = null;
        if (!enabled)
        {
            message = "此頻段目前未啟用";
        }
        else if (string.IsNullOrWhiteSpace(ssid))
        {
            message = "尚未設定 SSID";
        }
        else if (!haveSettings)
        {
            message = loading ? "正在讀取 Wi-Fi 密碼…" : "讀不到 Wi-Fi 設定，無法產生 QR Code";
        }
        else
        {
            var payload = WifiQr.BuildPayload(ssid, password, enabled, security);
            if (payload.Length == 0)
            {
                message = "尚未設定 Wi-Fi 密碼";
            }
            else
            {
                var matrix = WifiQr.BuildMatrix(payload);
                if (matrix == null)
                {
                    message = "無法產生 QR Code";
                }
                else
                {
                    image = BuildQrImage(matrix);
                }
            }
        }

        return new WifiQrVm(band ?? "", ssid ?? "", message, image, badge, badgeBrush, badgeBg);
    }

    /// <summary>把 QR 模組畫成向量圖，任何 DPI／縮放大小下每個模組都均勻清晰。</summary>
    private static ImageSource BuildQrImage(bool[,] modules)
    {
        var width = modules.GetLength(0);
        var height = modules.GetLength(1);
        var geometry = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var ctx = geometry.Open())
        {
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    if (!modules[x, y]) continue;
                    ctx.BeginFigure(new Point(x, y), isFilled: true, isClosed: true);
                    ctx.PolyLineTo(new[]
                    {
                        new Point(x + 1, y), new Point(x + 1, y + 1), new Point(x, y + 1)
                    }, isStroked: false, isSmoothJoin: false);
                }
            }
        }
        geometry.Freeze();

        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.White, null,
            new RectangleGeometry(new Rect(0, 0, width, height))));
        group.Children.Add(new GeometryDrawing(Brushes.Black, null, geometry));
        group.Freeze();

        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }

    private void ReloadRemovedDevices() => _removedOffline = RemovedDevices.All(Config.Id);

    private void SaveRemovedDevices() => RemovedDevices.Save(Config.Id, _removedOffline);

    /// <summary>
    /// 路由器租約過期後就不再回報離線裝置；用本機 DeviceHistory 把曾經看過的裝置
    /// 補回成離線列，讓它們一直留在清單裡，直到使用者手動刪除。
    /// </summary>
    private void MergeHistoricalClients(RouterInfo info)
    {
        var known = new HashSet<string>(
            info.Clients.Select(c => (c.Mac ?? "").Trim()).Where(m => m.Length > 0),
            StringComparer.OrdinalIgnoreCase);
        var missing = new List<(string Mac, DevicePresence Presence)>();
        foreach (var item in DeviceHistory.All(Config.Id))
        {
            var mac = (item.Mac ?? "").Trim();
            if (mac.Length == 0 || known.Contains(mac)) continue;
            if (_removedOffline.Contains(mac.ToLowerInvariant())) continue;
            known.Add(mac);
            missing.Add((mac, item.Presence));
        }
        if (missing.Count == 0) return;

        // 路由器已經不認得這台了，歷史裡的 Online 若還停在 true，順手記一次離線。
        DeviceHistory.Observe(
            missing.ToDictionary(m => m.Mac, _ => false, StringComparer.OrdinalIgnoreCase),
            missing.Where(m => m.Presence.LastIp.Length > 0)
                .ToDictionary(m => m.Mac, m => m.Presence.LastIp, StringComparer.OrdinalIgnoreCase),
            routerId: Config.Id,
            names: missing.Where(m => m.Presence.LastName.Length > 0)
                .ToDictionary(m => m.Mac, m => m.Presence.LastName, StringComparer.OrdinalIgnoreCase));

        var merged = new List<RouterClient>(info.Clients.Count + missing.Count);
        merged.AddRange(info.Clients);
        foreach (var (mac, old) in missing)
        {
            var p = DeviceHistory.Of(mac, Config.Id) ?? old;
            var wasWifi = p.LastWireless ?? (p.EverWireless ? true : null);
            merged.Add(new RouterClient(
                Name: p.LastName,
                Mac: mac,
                Ip: "",
                Wireless: false,
                Online: false,
                LinkIn: 0,
                LinkOut: 0,
                Signal: 0,
                LastIp: p.LastIp,
                LastOnline: p.LastOnline,
                LastOffline: p.LastOffline,
                LastWireless: wasWifi,
                LastSsid: p.LastSsid,
                LastBand: p.LastBand,
                LastWifiGen: p.LastWifiGen,
                HistoricalOnly: true));
        }
        info.Clients = merged;
    }

    /// <summary>
    /// 把使用者刪除過的離線裝置從清單過濾掉；同一台之後重新上線就自動解除隱藏。
    /// 只影響本機清單，路由器上的租約與設定完全不動。
    /// </summary>
    private void FilterRemovedClients(RouterInfo info)
    {
        if (_removedOffline.Count == 0) return;
        var all = info.Clients;
        var kept = new List<RouterClient>(all.Count);
        var listChanged = false;
        var setChanged = false;
        foreach (var client in all)
        {
            var mac = (client.Mac ?? "").Trim().ToLowerInvariant();
            if (mac.Length > 0 && _removedOffline.Contains(mac))
            {
                if (!client.Online)
                {
                    listChanged = true;
                    continue;
                }
                _removedOffline.Remove(mac);
                setChanged = true;
            }
            kept.Add(client);
        }
        if (listChanged) info.Clients = kept;
        if (setChanged) SaveRemovedDevices();
    }

    private void ApplyClientState(RouterInfo info)
    {
        DeviceIps.Clear();
        foreach (var client in info.Clients
                     .Where(c => !string.IsNullOrWhiteSpace(c.Ip))
                     .OrderByDescending(c => c.Online)
                     .ThenBy(c => c.Ip, StringComparer.OrdinalIgnoreCase))
            DeviceIps.Add(client.Ip);
        if (string.IsNullOrWhiteSpace(NewPortIp) && DeviceIps.Count > 0) NewPortIp = DeviceIps[0];
        OnPropertyChanged(nameof(ExternalAddress));
        OnPropertyChanged(nameof(DeviceIpHint));

        OnPropertyChanged(nameof(OnlineCountText));
        OnPropertyChanged(nameof(WifiCountText));
        OnPropertyChanged(nameof(WiredCountText));
        OnPropertyChanged(nameof(OfflineCountText));
        var wifi = info.Clients.Count(c => c.Wireless);
        var wired = info.Clients.Count(c => c.Online && !c.Wireless);
        var offline = info.Clients.Count(c => !c.Online);
        var online = info.Clients.Count(c => c.Online);

        ClientSummary = info.Clients.Count + " 台裝置 · Wi-Fi " + wifi + " · 有線 " + wired +
                        (offline > 0 ? " · 離線 " + offline : "");
        OverviewDeviceCount = info.Clients.Count + " 台（上線 " + online + "）";
        UpdateClients(info);
        SyncWifiRows(info.Clients);
        NetLog.UpdateRoster(info.Clients);
        UpdateRecentEvents(info);
    }

    private void Apply(RouterSnapshot snapshot)
    {
        var info = snapshot.Info;
        MergeHistoricalClients(info);
        FilterRemovedClients(info);
        _info = info;

        var ssids = info.Radios.Select(r => r.Ssid).Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
        SsidLine = ssids.Length > 0
            ? string.Join(" · ", ssids)
            : (string.IsNullOrWhiteSpace(info.Ssid) ? "--" : info.Ssid);
        UpdateTraffic(snapshot);

        _blocked = info.FilterEnabled && !info.AllowList
            ? info.MacFilters.Select(m => m.Trim().ToLowerInvariant()).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        UpdateWiredClientRates(info);
        ApplyClientState(info);
        Fill(ConnectionItems,
            ("WAN", info.WanIp),
            ("狀態", StateText(info.WanState)),
            ("類型", info.WanType),
            ("閘道", info.Gateway),
            ("DNS", info.Dns));
        Fill(RouterItems,
            ("型號", ProviderName),
            ("主機名", info.HostName),
            ("MAC", info.RouterMac),
            ("子網路遮罩", info.Mask),
            ("DHCP", info.Dhcp ? "開啟" : "關閉"));
        Fill(LanItems,
            ("路由器", info.LanIp),
            ("本機 IP", info.SelfIp),
            ("DHCP", info.Dhcp ? "開啟" : "關閉"),
            ("裝置數", OverviewDeviceCount),
            ("Wi-Fi", SsidLine));
        Fill(WanItems,
            ("IP", info.WanIp),
            ("狀態", StateText(info.WanState)),
            ("類型", info.WanType),
            ("閘道", info.Gateway),
            ("DNS", info.Dns),
            ("主機名", info.HostName));
        Fill(LanDetailItems,
            ("IP", info.LanIp),
            ("子網路遮罩", info.Mask),
            ("DHCP", info.Dhcp ? "開啟" : "關閉"),
            ("MAC", info.RouterMac));
        UpdateLanModeRow();
        WifiBands.Clear();
        if (info.Radios.Count == 0)
        {
            var legacy = new List<string>();
            if (!string.IsNullOrWhiteSpace(info.WifiMode)) legacy.Add(info.WifiMode);
            if (!string.IsNullOrWhiteSpace(info.Channel)) legacy.Add("ch " + info.Channel);
            WifiBands.Add(new WifiBandVm("Wi-Fi", info.Ssid, string.Join(" · ", legacy),
                info.TxPower, true));
        }
        else
        {
            foreach (var radio in info.Radios)
            {
                var parts = new List<string>();
                if (!string.IsNullOrWhiteSpace(radio.Mode)) parts.Add(radio.Mode);
                if (!string.IsNullOrWhiteSpace(radio.Channel)) parts.Add("ch " + radio.Channel);
                if (!string.IsNullOrWhiteSpace(radio.Security)) parts.Add(radio.Security);
                if (!radio.Broadcast) parts.Add("未廣播 SSID");
                WifiBands.Add(new WifiBandVm(radio.Band, radio.Ssid, string.Join(" · ", parts),
                    radio.TxPower, radio.Enabled));
            }
        }

        RebuildWifiQrs();

        FilterItems.Clear();
        FilterItems.Add(new KvItem("狀態", info.FilterEnabled ? "開啟" : "關閉"));
        FilterItems.Add(new KvItem("模式", !info.FilterEnabled ? "—" : info.AllowList ? "僅允許清單" : "封鎖清單"));
        FilterItems.Add(new KvItem("筆數", info.MacFilters.Count == 0 ? "0 筆" : info.MacFilters.Count + " 筆"));
        if (!string.IsNullOrWhiteSpace(info.FilterWarning))
            FilterItems.Add(new KvItem("警告", info.FilterWarning));

        var known = info.Clients
            .GroupBy(c => c.Mac.Trim().ToLowerInvariant(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        BlockRows.Clear();
        foreach (var raw in info.MacFilters)
        {
            var mac = raw.Trim().ToLowerInvariant();
            var action = info.AllowList ? "允許" : "封鎖";
            var label = mac;
            var detail = action + " · 目前未連線";
            if (known.TryGetValue(mac, out var client))
            {
                label = client.BestName;
                detail = action + " · " + (string.IsNullOrWhiteSpace(client.Ip) ? "IP ?" : client.Ip);
            }

            BlockRows.Add(new BlockRowVm(mac, label, detail));
        }

        OnPropertyChanged(nameof(HasBlockRows));
        OnPropertyChanged(nameof(BlockListCountText));
    }

    /// <summary>
    /// 暫停／恢復某台裝置的上網。成功回傳 null，失敗回傳可直接顯示的訊息。
    /// 名單是整份覆寫，所以會保留清單裡其他裝置的設定。
    /// </summary>
    public async Task<string?> SetBlockedAsync(string mac, bool blocked, string? name = null)
    {
        if (!CanManageFilters) return "這台路由器不支援由程式修改 MAC 過濾。";

        mac = mac.Trim().ToLowerInvariant();
        if (blocked && string.Equals(mac, SelfMac(), StringComparison.OrdinalIgnoreCase))
            return "不能封鎖正在執行這個程式的電腦。";

        var list = _blocked.OrderBy(m => m, StringComparer.OrdinalIgnoreCase).ToList();
        try
        {
            // 一律以路由器上的即時清單為基準，避免拿舊快照把別筆封鎖蓋掉。
            var live = await _provider.ReadBlocklistAsync(Config);
            list = live
                .Select(m => m.Trim().ToLowerInvariant())
                .Where(m => m.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(m => m, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch
        {
            // 讀不到即時清單時，退回畫面上目前的清單。
        }

        var who = string.IsNullOrWhiteSpace(name) ? "裝置" : name;
        var previous = string.Join(" ", list);
        if (blocked)
        {
            if (!list.Contains(mac, StringComparer.OrdinalIgnoreCase)) list.Add(mac);
        }
        else
        {
            list.RemoveAll(m => string.Equals(m, mac, StringComparison.OrdinalIgnoreCase));
        }

        var detail = who + "（" + mac + "）｜清單：" +
                     (previous.Length == 0 ? "空" : previous) + " → " +
                     (list.Count == 0 ? "空（規則已刪除）" : string.Join(" ", list));

        SetFilterStatus("正在套用…", UiTheme.TextDim);
        try
        {
            var error = await _provider.WriteBlocklistAsync(Config, list);
            if (error is not null)
            {
                Audit(blocked ? "封鎖裝置" : "解除封鎖", detail, error);
                SetFilterStatus(error, UiTheme.Red);
                return error;
            }
        }
        catch (Exception ex)
        {
            var message = "變更失敗：" + ex.Message;
            Audit(blocked ? "封鎖裝置" : "解除封鎖", detail, message);
            SetFilterStatus(message, UiTheme.Red);
            return message;
        }

        Audit(blocked ? "封鎖裝置" : "解除封鎖", detail);
        SetFilterStatus(blocked ? "已暫停 " + who + " 的上網。" : "已恢復 " + who + " 的上網。", UiTheme.Green);

        // 先用剛寫入的名單更新畫面，即使背景刷新正在進行也不會停在舊狀態。
        _blocked = list.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (_info is not null) UpdateClients(_info);

        // RefreshAsync 在背景刷新中會直接跳過；等它跑完再讀一次，
        // 才不會把變更前的舊快照套回畫面。
        for (var i = 0; i < 50 && IsLoading; i++) await Task.Delay(100);
        await RefreshAsync();
        return null;
    }

    /// <summary>重新讀取路由器上的埠轉發清單。</summary>
    public async Task LoadPortRulesAsync()
    {
        if (!CanManagePorts) return;

        try
        {
            var rules = await _provider.LoadPortRulesAsync(Config);
            PortRows.Clear();
            foreach (var rule in rules) PortRows.Add(new PortRowVm(rule));
            OnPropertyChanged(nameof(HasPortRows));
            OnPropertyChanged(nameof(PortCountText));
        }
        catch (Exception ex)
        {
            SetPortStatus("讀取埠轉發失敗：" + ex.Message, UiTheme.Red);
        }
    }

    /// <summary>新增一筆埠轉發。成功回傳 null，失敗回傳可直接顯示的訊息。</summary>
    public async Task<string?> AddPortRuleAsync()
    {
        if (!CanManagePorts) return "這台路由器不支援由程式修改埠轉發。";

        if (!int.TryParse(NewPortExternal.Trim(), out var external) || external is < 1 or > 65535)
            return ReportPort("外部埠必須是 1～65535 的數字。");
        if (!int.TryParse(NewPortInternal.Trim(), out var inner) || inner is < 1 or > 65535)
            return ReportPort("內部埠必須是 1～65535 的數字。");

        var ip = NewPortIp.Trim();
        if (ip.Length == 0) return ReportPort("請填寫要轉發到的內部 IP。");

        var description = NewPortDescription.Trim();
        if (description.Length == 0) description = NewPortProtocol + " " + external;

        SetPortStatus("正在套用…", UiTheme.TextDim);
        try
        {
            var error = await _provider.AddPortRuleAsync(
                Config, description, NewPortProtocol, external, inner, ip);
            if (error is not null) return ReportPort(error);
        }
        catch (Exception ex)
        {
            return ReportPort("新增失敗：" + ex.Message);
        }

        NewPortDescription = "";
        NewPortExternal = "";
        NewPortInternal = "";
        SetPortStatus("已新增「" + description + "」：外部 " + external + " → " + ip + ":" + inner + "。", UiTheme.Green);
        await LoadPortRulesAsync();
        return null;
    }

    /// <summary>刪除一筆埠轉發。成功回傳 null。</summary>
    public async Task<string?> DeletePortRuleAsync(PortRowVm row)
    {
        if (!CanManagePorts) return "這台路由器不支援由程式修改埠轉發。";

        SetPortStatus("正在套用…", UiTheme.TextDim);
        try
        {
            var error = await _provider.DeletePortRuleAsync(Config, row.Rule);
            if (error is not null) return ReportPort(error);
        }
        catch (Exception ex)
        {
            return ReportPort("刪除失敗：" + ex.Message);
        }

        SetPortStatus("已刪除「" + row.Title + "」。", UiTheme.Green);
        await LoadPortRulesAsync();
        return null;
    }

    private string ReportPort(string message)
    {
        SetPortStatus(message, UiTheme.Red);
        return message;
    }

    private void SetPortStatus(string message, Brush brush)
    {
        PortStatus = message;
        PortStatusBrush = brush;
    }

    /// <summary>重新讀取路由器上的網站過濾清單。</summary>
    public async Task LoadWebFilterAsync()
    {
        if (!CanManageWebFilter) return;

        try
        {
            var urls = await _provider.LoadWebFilterAsync(Config);
            WebFilterRows.Clear();
            foreach (var url in urls) WebFilterRows.Add(url);
            OnPropertyChanged(nameof(HasWebFilterRows));
            OnPropertyChanged(nameof(WebFilterCountText));
        }
        catch (Exception ex)
        {
            SetWebFilterStatus("讀取網站過濾失敗：" + ex.Message, UiTheme.Red);
        }
    }

    /// <summary>新增一個要封鎖的網站。成功回傳 null。</summary>
    public async Task<string?> AddWebFilterAsync()
    {
        if (!CanManageWebFilter) return "這台路由器不支援由程式修改網站過濾。";

        var url = NewWebFilter.Trim();
        if (url.Length == 0) return ReportWebFilter("請輸入要封鎖的網站，例如 facebook.com。");

        SetWebFilterStatus("正在套用…", UiTheme.TextDim);
        try
        {
            var urls = await _provider.LoadWebFilterAsync(Config);
            if (urls.Any(u => string.Equals(u, url, StringComparison.OrdinalIgnoreCase)))
                return ReportWebFilter("這個網站已經在清單中。");

            var error = await _provider.ApplyWebFilterAsync(Config, urls.Append(url).ToList());
            if (error is not null) return ReportWebFilter(error);
        }
        catch (Exception ex)
        {
            return ReportWebFilter("新增失敗：" + ex.Message);
        }

        NewWebFilter = "";
        SetWebFilterStatus("已加入「" + url + "」。", UiTheme.Green);
        await LoadWebFilterAsync();
        return null;
    }

    /// <summary>移除一個網站。成功回傳 null。</summary>
    public async Task<string?> RemoveWebFilterAsync(string url)
    {
        if (!CanManageWebFilter) return "這台路由器不支援由程式修改網站過濾。";

        SetWebFilterStatus("正在套用…", UiTheme.TextDim);
        try
        {
            var urls = await _provider.LoadWebFilterAsync(Config);
            var wanted = urls.Where(u => !string.Equals(u, url, StringComparison.OrdinalIgnoreCase)).ToList();
            var error = wanted.Count == 0
                ? await _provider.DisableWebFilterAsync(Config)
                : await _provider.ApplyWebFilterAsync(Config, wanted);
            if (error is not null) return ReportWebFilter(error);
        }
        catch (Exception ex)
        {
            return ReportWebFilter("移除失敗：" + ex.Message);
        }

        SetWebFilterStatus("已移除「" + url + "」。", UiTheme.Green);
        await LoadWebFilterAsync();
        return null;
    }

    /// <summary>關閉網站過濾（保留清單，只停用）。</summary>
    public async Task<string?> DisableWebFilterAsync()
    {
        if (!CanManageWebFilter) return "這台路由器不支援由程式修改網站過濾。";

        SetWebFilterStatus("正在套用…", UiTheme.TextDim);
        try
        {
            var error = await _provider.DisableWebFilterAsync(Config);
            if (error is not null) return ReportWebFilter(error);
        }
        catch (Exception ex)
        {
            return ReportWebFilter("關閉失敗：" + ex.Message);
        }

        SetWebFilterStatus("已關閉網站過濾。", UiTheme.Green);
        await LoadWebFilterAsync();
        return null;
    }

    private string ReportWebFilter(string message)
    {
        SetWebFilterStatus(message, UiTheme.Red);
        return message;
    }

    private void SetWebFilterStatus(string message, Brush brush)
    {
        WebFilterStatus = message;
        WebFilterStatusBrush = brush;
    }

    /// <summary>讀取路由器上的定時重啟設定。</summary>
    public async Task LoadRebootScheduleAsync()
    {
        if (!CanManageSchedule) return;

        try
        {
            var state = await _provider.LoadRebootScheduleAsync(Config);
            RebootState = state.Describe;
            if (state.Enabled)
            {
                RebootHour = state.Hour.ToString();
                RebootMinute = state.Minute.ToString("00");
            }
        }
        catch (Exception ex)
        {
            SetRebootStatus("讀取定時重啟失敗：" + ex.Message, UiTheme.Red);
        }
    }

    /// <summary>設定每天固定時間重新啟動。</summary>
    public async Task<string?> SaveRebootScheduleAsync()
    {
        if (!CanManageSchedule) return "這台路由器不支援由程式設定定時重啟。";

        if (!int.TryParse(RebootHour.Trim(), out var hour) || hour is < 0 or > 23)
            return ReportReboot("小時必須是 0～23。");
        if (!int.TryParse(RebootMinute.Trim(), out var minute) || minute is < 0 or > 59)
            return ReportReboot("分鐘必須是 0～59。");

        SetRebootStatus("正在套用…", UiTheme.TextDim);
        try
        {
            var error = await _provider.SetRebootScheduleAsync(Config, 0, hour, minute);
            if (error is not null)
            {
                Audit("定時重啟", hour.ToString("00") + ":" + minute.ToString("00"), error);
                return ReportReboot(error);
            }
        }
        catch (Exception ex)
        {
            Audit("定時重啟", hour.ToString("00") + ":" + minute.ToString("00"), ex.Message);
            return ReportReboot("設定失敗：" + ex.Message);
        }

        Audit("定時重啟", "每天 " + hour.ToString("00") + ":" + minute.ToString("00"));
        SetRebootStatus("已設定每天 " + hour.ToString("00") + ":" + minute.ToString("00") + " 重新啟動。",
            UiTheme.Green);
        await LoadRebootScheduleAsync();
        return null;
    }

    /// <summary>取消定時重啟。</summary>
    public async Task<string?> ClearRebootScheduleAsync()
    {
        if (!CanManageSchedule) return "這台路由器不支援由程式設定定時重啟。";

        SetRebootStatus("正在套用…", UiTheme.TextDim);
        try
        {
            var error = await _provider.ClearRebootScheduleAsync(Config);
            if (error is not null)
            {
                Audit("取消定時重啟", "每天固定時間", error);
                return ReportReboot(error);
            }
        }
        catch (Exception ex)
        {
            Audit("取消定時重啟", "每天固定時間", ex.Message);
            return ReportReboot("取消失敗：" + ex.Message);
        }

        Audit("取消定時重啟", "已移除");
        SetRebootStatus("已取消定時重啟。", UiTheme.Green);
        await LoadRebootScheduleAsync();
        return null;
    }

    private string ReportReboot(string message)
    {
        SetRebootStatus(message, UiTheme.Red);
        return message;
    }

    private void SetRebootStatus(string message, Brush brush)
    {
        RebootStatus = message;
        RebootStatusBrush = brush;
    }

    private string SelfMac()
    {
        if (_info is null || string.IsNullOrWhiteSpace(_info.SelfIp)) return "";
        var self = _info.Clients.FirstOrDefault(c => c.Ip == _info.SelfIp);
        return self?.Mac.Trim().ToLowerInvariant() ?? "";
    }

    private static string Total(long received, long sent) =>
        "↓ " + UiFormat.Human(received) + "   ↑ " + UiFormat.Human(sent);

    /// <summary>
    /// 介面統計是累計值，兩次取樣相減才會有「目前速率」。第一次或路由器重開後沒有基準，顯示 --。
    /// </summary>
    private void UpdateTraffic(RouterSnapshot snapshot)
    {
        RouterInfo info = snapshot.Info;
        LanTraffic = Total(info.LanRx, info.LanTx);
        WlanTraffic = Total(info.WlanRx, info.WlanTx);
        UpdateRates(snapshot.Traffic);
    }

    private void UpdateRates(IReadOnlyList<TrafficStat> stats)
    {
        DateTime now = DateTime.Now;
        Dictionary<string, (double, double)> dictionary = new Dictionary<string, (double, double)>(StringComparer.OrdinalIgnoreCase);
        foreach (TrafficStat stat in stats)
        {
            if (_traffic.TryGetValue(stat.Interface, out var value))
            {
                double totalSeconds = (now - value.At).TotalSeconds;
                long num = stat.Received - value.Received;
                long num2 = stat.Sent - value.Sent;
                if (totalSeconds >= 1.0 && num >= 0 && num2 >= 0)
                {
                    dictionary[stat.Interface] = ((double)num / totalSeconds, (double)num2 / totalSeconds);
                }
                // 間隔太短（輪詢與完整刷新撞在一起）時保留舊基準點，
                // 否則速率會找不到對照而閃成「--」。
                if (totalSeconds < 1.0) continue;
            }
            _traffic[stat.Interface] = new TrafficSample(stat.Sent, stat.Received, now);
        }
        var trafficStat = stats.FirstOrDefault((TrafficStat t) => string.Equals(t.Interface, "WAN", StringComparison.OrdinalIgnoreCase));
        WanRate = RateOf(dictionary, "WAN");
        LanRate = RateOf(dictionary, "LAN");
        WlanRate = RateOfSum(dictionary, "WLAN");
        if (trafficStat is not null)
        {
            WanTraffic = Total(trafficStat.Received, trafficStat.Sent);
            Fill(WanTrafficItems, ("目前速率", WanRate), ("累計流量", WanTraffic), ("工作階段", trafficStat.Session.ToString()), ("錯誤", trafficStat.Errors.ToString()));
        }
        var trafficStat2 = stats.FirstOrDefault((TrafficStat t) => string.Equals(t.Interface, "WLAN2.4G", StringComparison.OrdinalIgnoreCase));
        var trafficStat3 = stats.FirstOrDefault((TrafficStat t) => string.Equals(t.Interface, "WLAN5G", StringComparison.OrdinalIgnoreCase));
        List<(string, string)> list = new List<(string, string)>
        {
            ("WAN", WanRate),
            ("LAN", LanRate)
        };
        List<(string, string)> list2 = new List<(string, string)>
        {
            ("WAN", WanTraffic),
            ("LAN", LanTraffic)
        };
        List<TrafficRow> list3 = new List<TrafficRow>
        {
            new TrafficRow("WAN", WanRate, WanTraffic),
            new TrafficRow("LAN", LanRate, LanTraffic)
        };
        if (trafficStat2 is not null || trafficStat3 is not null)
        {
            if (trafficStat2 is not null)
            {
                string text = RateOf(dictionary, "WLAN2.4G");
                string text2 = Total(trafficStat2.Received, trafficStat2.Sent);
                list.Add(("Wi-Fi 2.4G", text));
                list2.Add(("Wi-Fi 2.4G", text2));
                list3.Add(new TrafficRow("Wi-Fi 2.4G", text, text2));
            }
            if (trafficStat3 is not null)
            {
                string text3 = RateOf(dictionary, "WLAN5G");
                string text4 = Total(trafficStat3.Received, trafficStat3.Sent);
                list.Add(("Wi-Fi 5G", text3));
                list2.Add(("Wi-Fi 5G", text4));
                list3.Add(new TrafficRow("Wi-Fi 5G", text3, text4));
            }
        }
        else
        {
            list.Add(("Wi-Fi", WlanRate));
            list2.Add(("Wi-Fi", WlanTraffic));
            list3.Add(new TrafficRow("Wi-Fi", WlanRate, WlanTraffic));
        }
        Fill(RateItems, list.ToArray());
        Fill(TrafficItems, list2.ToArray());
        TrafficRows.Clear();
        foreach (TrafficRow item in list3)
        {
            TrafficRows.Add(item);
        }
        static string PerSecond(double bytes)
        {
            return UiFormat.Human((long)bytes) + "/s";
        }
        static string RateOf(Dictionary<string, (double Down, double Up)> map, string key)
        {
            (double, double) value2;
            return map.TryGetValue(key, out value2) ? ("↓ " + PerSecond(value2.Item1) + "   ↑ " + PerSecond(value2.Item2)) : "--";
        }
        static string RateOfSum(Dictionary<string, (double Down, double Up)> map, string prefix)
        {
            double num3 = 0.0;
            double num4 = 0.0;
            bool flag = false;
            foreach (var (text6, tuple2) in map)
            {
                if (text6.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    num3 += tuple2.Item1;
                    num4 += tuple2.Item2;
                    flag = true;
                }
            }
            return flag ? ("↓ " + PerSecond(num3) + "   ↑ " + PerSecond(num4)) : "--";
        }
    }

    /// <summary>
    /// 個別裝置的「目前流量」：路由器直接回報每個裝置的累計位元組，兩次取樣相減就是速率。
    /// 只有支援 ClientTraffic 的型號才有；失敗就維持上一次的數字。
    /// </summary>
    private async Task UpdateClientRatesAsync()
    {
        if (_info is null || !SupportsClientTraffic) return;

        IReadOnlyList<ClientTrafficStat> stats;
        try
        {
            stats = await _provider.ReadClientTrafficAsync(Config);
        }
        catch
        {
            return;
        }
        if (stats.Count == 0) return;

        DateTime now = DateTime.Now;
        HashSet<string> live = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (ClientTrafficStat stat in stats)
        {
            string mac = stat.Mac.Trim().ToLowerInvariant();
            if (mac.Length == 0) continue;
            live.Add(mac);

            if (_clientTraffic.TryGetValue(mac, out TrafficSample prev))
            {
                double seconds = (now - prev.At).TotalSeconds;
                long down = stat.Download - prev.Sent;
                long up = stat.Upload - prev.Received;
                // 計數器歸零（重開機、裝置重連）時差值會是負的，先當作沒有速率。
                if (seconds >= 1.0 && down >= 0 && up >= 0)
                {
                    double downRate = down / seconds;
                    double upRate = up / seconds;
                    // 幾乎沒在動的裝置不要一直顯示 0.0 B/s，讀起來比較清爽。
                    _clientRates[mac] = downRate < 16 && upRate < 16
                        ? "閒置"
                        : "↓ " + PerSecondBytes(downRate) + "   ↑ " + PerSecondBytes(upRate);
                }
            }
            _clientTraffic[mac] = new TrafficSample(stat.Download, stat.Upload, now);
        }

        // 已經不在清單裡的裝置不要留下舊速率。
        foreach (string mac in _clientTraffic.Keys.Where(m => !live.Contains(m)).ToList())
        {
            _clientTraffic.Remove(mac);
            _clientRates.Remove(mac);
        }

        // 記住哪些裝置有 Wi-Fi 站位計數器，有線裝置的估算不要蓋掉它們。
        _clientTrafficLive.Clear();
        foreach (string mac in live) _clientTrafficLive.Add(mac);

        if (_info is not null) UpdateClients(_info);
    }

    /// <summary>
    /// 有線裝置的速率：nlbwmon 大約每 5 秒刷新一次，跟主計時器的 3 秒輪詢搭配
    /// 可約 5～6 秒更新一次。節流門檻用 2.5 秒（略小於 3 秒）避免計時器抖動時
    /// 剛好 2.99 秒被跳過、拖成 6 秒才問一次。失敗就維持畫面上原本的數字。
    /// </summary>
    private async Task UpdateWiredRatesAsync()
    {
        if (_info is null || !SupportsClientTraffic) return;
        DateTime now = DateTime.Now;
        if ((now - _lastWiredPoll).TotalSeconds < 2.5) return;
        _lastWiredPoll = now;

        IReadOnlyList<ClientTrafficStat> stats;
        try
        {
            // 只有 OpenWrt 有 nlbwmon 這種主機層級的累計來源。
            if (_provider is not OpenWrtProvider openWrt) return;
            stats = await openWrt.ReadHostTrafficAsync(Config);
        }
        catch
        {
            return;
        }
        if (stats.Count == 0) return;

        ApplyWiredRates(stats.Select(s => (s.Mac, s.Download, s.Upload)), now);
    }

    /// <summary>
    /// 有線裝置沒有 Wi-Fi 站位計數器可用，用兩次 nlbwmon 累計值相減算速率。
    /// 基準點只在「真的算出新速率」或「超過 90 秒完全沒增加」時才更新：
    /// 若每次取樣都重設，nlbwmon 還沒更新的那幾秒會把區間洗掉，速率永遠算不出來。
    /// </summary>
    private void ApplyWiredRates(
        IEnumerable<(string Mac, long Down, long Up)> samples, DateTime now)
    {
        bool touched = false;
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach ((string rawMac, long down, long up) in samples)
        {
            string mac = rawMac.Trim().ToLowerInvariant();
            if (mac.Length == 0 || _clientTrafficLive.Contains(mac)) continue;
            if (down <= 0 && up <= 0) continue; // nlbwmon 還沒看到這台
            seen.Add(mac);

            if (!_wiredTraffic.TryGetValue(mac, out TrafficSample prev))
            {
                _wiredTraffic[mac] = new TrafficSample(down, up, now);
                continue;
            }

            double seconds = (now - prev.At).TotalSeconds;
            long deltaDown = down - prev.Sent;
            long deltaUp = up - prev.Received;
            // 計數器歸零（統計週期重置、裝置重連）時差值會是負的，重新建立基準點。
            if (seconds < 1.0 || deltaDown < 0 || deltaUp < 0)
            {
                _wiredTraffic[mac] = new TrafficSample(down, up, now);
                continue;
            }

            if (deltaDown + deltaUp > 0 && seconds >= 2.5)
            {
                double downRate = deltaDown / seconds;
                double upRate = deltaUp / seconds;
                _clientRates[mac] = downRate < 16 && upRate < 16
                    ? "閒置"
                    : "↓ " + PerSecondBytes(downRate) + "   ↑ " + PerSecondBytes(upRate);
                _wiredTraffic[mac] = new TrafficSample(down, up, now);
                touched = true;
            }
            else if (seconds >= 90.0)
            {
                // 一分半完全沒有新位元組：當成閒置，把可能很舊的速率字串換掉。
                _wiredTraffic[mac] = new TrafficSample(down, up, now);
                if (!_clientRates.TryGetValue(mac, out string? old) || old != "閒置")
                {
                    _clientRates[mac] = "閒置";
                    touched = true;
                }
            }
        }

        foreach (string mac in _wiredTraffic.Keys.Where(m => !seen.Contains(m)).ToList())
        {
            _wiredTraffic.Remove(mac);
            // 有線裝置的速率字串只有這裡會寫，也必須在這裡清；
            // 否則裝置離線後再上線，第二次取樣前會顯示上一次的舊速率。
            if (!_clientTrafficLive.Contains(mac)) _clientRates.Remove(mac);
        }

        if (touched && _info is not null) UpdateClients(_info);
    }

    /// <summary>
    /// 完整刷新時也走同一套計算：這時 nlbwmon 的值就在 info.Clients 裡，
    /// 不必再多打一次路由器。
    /// </summary>
    private void UpdateWiredClientRates(RouterInfo info)
    {
        ApplyWiredRates(
            info.Clients
                .Where(c => c.Online && !c.Wireless)
                .Select(c => (c.Mac ?? "", c.TrafficIn, c.TrafficOut)),
            DateTime.Now);
    }

    private static string PerSecondBytes(double bytes) =>
        UiFormat.Human((long)bytes) + "/s";

    private string RateFor(string mac) =>
        _clientRates.TryGetValue(mac.Trim().ToLowerInvariant(), out var text) ? text : "";

    /// <summary>
    /// 把最新的裝置資料套進清單。同一台裝置沿用既有資料列（ClientRowVm.Update），
    /// 不重新建立物件：已開啟的裝置詳細視窗抓著的是同一個物件，
    /// 才會跟著每 3 秒的輪詢更新，而不是停在開啟那一刻的狀態。
    /// </summary>
    private void UpdateClients(RouterInfo info)
    {
        SyncRows(Clients, info.Clients, info.SelfIp);
        SyncClientGroups();
    }

    /// <summary>
    /// 依顯示名稱（忽略大小寫與前後空白）把裝置分組；沿用既有群組與列物件，
    /// 只在順序或成員真的變動時才操作集合，避免每次輪詢都讓畫面閃動。
    /// </summary>
    private void SyncClientGroups()
    {
        var wanted = new List<(string Key, string Title, List<ClientRowVm> Rows)>();
        var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in Clients)
        {
            var title = (row.DisplayName ?? "").Trim();
            if (title.Length == 0) title = "未命名裝置";
            var key = title.ToLowerInvariant();
            if (!index.TryGetValue(key, out var at))
            {
                at = wanted.Count;
                index[key] = at;
                wanted.Add((key, title, new List<ClientRowVm>()));
            }
            wanted[at].Rows.Add(row);
        }

        var existing = new Dictionary<string, ClientGroupVm>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in ClientGroups) existing.TryAdd(group.Key, group);
        var keep = wanted.Select(w => w.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var i = ClientGroups.Count - 1; i >= 0; i--)
        {
            if (!keep.Contains(ClientGroups[i].Key)) ClientGroups.RemoveAt(i);
        }

        for (var i = 0; i < wanted.Count; i++)
        {
            var (key, title, rows) = wanted[i];
            if (!existing.TryGetValue(key, out var group))
            {
                group = new ClientGroupVm(key, title);
                existing[key] = group;
            }
            group.SetRows(rows, title);
            var at = ClientGroups.IndexOf(group);
            if (at < 0) ClientGroups.Insert(Math.Min(i, ClientGroups.Count), group);
            else if (at != i) ClientGroups.Move(at, i);
        }
    }

    /// <summary>
    /// 從本機裝置清單刪除一台離線裝置：記住 MAC 不再顯示，清除本機歷史與辨識快取。
    /// 路由器設定不動；若之後重新上線會自動解除並再次出現。成功回傳 null。
    /// </summary>
    public async Task<string?> DeleteOfflineDeviceAsync(string mac)
    {
        if (_info is null) return "尚無裝置資料。";
        var key = (mac ?? "").Trim().ToLowerInvariant();
        if (key.Length == 0) return "找不到這台裝置。";
        var client = _info.Clients.FirstOrDefault(c =>
            string.Equals((c.Mac ?? "").Trim(), key, StringComparison.OrdinalIgnoreCase));
        if (client is null) return "找不到這台裝置。";
        if (client.Online) return "裝置目前在線，請等待離線後再刪除。";
        if (!string.IsNullOrWhiteSpace(_info.SelfIp) &&
            string.Equals(client.Ip, _info.SelfIp, StringComparison.OrdinalIgnoreCase))
            return "不能刪除本機。";

        _removedOffline.Add(key);
        SaveRemovedDevices();
        DeviceHistory.Forget(key, Config.Id);
        _clientTraffic.Remove(key);
        _clientRates.Remove(key);
        _clientTrafficLive.Remove(key);
        _wiredTraffic.Remove(key);
        _info.Clients = _info.Clients
            .Where(c => !string.Equals((c.Mac ?? "").Trim(), key, StringComparison.OrdinalIgnoreCase))
            .ToList();
        ApplyClientState(_info);
        await DeviceHints.ForgetAsync(key);
        return null;
    }

    /// <summary>
    /// Wi-Fi 清單是「裝置清單的無線子集」。這裡刻意共用同一批資料列物件，
    /// 不另建一份：兩份各自更新一定會不同步，而且多一倍通知成本。
    /// </summary>
    private void SyncWifiRows(IReadOnlyList<RouterClient> clients)
    {
        var wifi = clients.Where(c => c.Wireless).ToList();
        WifiClientSummary = wifi.Count == 0 ? "目前沒有無線裝置" : wifi.Count + " 台無線裝置";

        var wanted = new List<ClientRowVm>(wifi.Count);
        foreach (var client in wifi)
        {
            var mac = (client.Mac ?? "").Trim();
            if (mac.Length == 0) continue;
            var row = Clients.FirstOrDefault(r =>
                string.Equals((r.Client.Mac ?? "").Trim(), mac, StringComparison.OrdinalIgnoreCase));
            if (row is not null) wanted.Add(row);
        }

        // 順序與內容都一樣就不要動集合，避免每 3 秒重建整份 ItemsControl。
        if (WifiClients.Count == wanted.Count)
        {
            var same = true;
            for (var i = 0; i < wanted.Count; i++)
            {
                if (!ReferenceEquals(WifiClients[i], wanted[i])) { same = false; break; }
            }
            if (same) return;
        }

        WifiClients.Clear();
        foreach (var row in wanted) WifiClients.Add(row);
    }

    private void SyncRows(ObservableCollection<ClientRowVm> rows, IReadOnlyList<RouterClient> clients, string selfIp)
    {
        // 以 MAC 為鍵比對；順序不同（例如剛上線的裝置排到前面）時也能沿用舊資料列。
        var existing = new Dictionary<string, ClientRowVm>(rows.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            var mac = (row.Client.Mac ?? "").Trim();
            if (mac.Length > 0) existing[mac] = row;
        }

        var wanted = new List<(string Mac, RouterClient Client)>(clients.Count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var client in clients)
        {
            var mac = (client.Mac ?? "").Trim();
            if (mac.Length == 0) continue;
            // 同一個 MAC 只留一筆，避免畫面出現重複的裝置。
            if (!seen.Add(mac)) continue;
            wanted.Add((mac, client));
        }

        // 先把不再存在的資料列移除，再依新順序搬移或補上。
        var keep = new HashSet<string>(wanted.Select(w => w.Mac), StringComparer.OrdinalIgnoreCase);
        for (var i = rows.Count - 1; i >= 0; i--)
        {
            var mac = (rows[i].Client.Mac ?? "").Trim();
            if (mac.Length == 0 || !keep.Contains(mac)) rows.RemoveAt(i);
        }

        for (var i = 0; i < wanted.Count; i++)
        {
            var (mac, client) = wanted[i];
            var blocked = _blocked.Contains(mac.ToLowerInvariant());
            var reserved = ReservedIpFor(client.Mac);
            var note = NetLog.LinkNoteFor(client.Mac, client.Ip);
            var lastWifi = NetLog.WasWifiFor(client.Mac, client.Ip);
            var rate = RateFor(client.Mac);

            if (existing.TryGetValue(mac, out var row))
            {
                row.Update(client, selfIp, blocked, reserved, note, lastWifi, rate);
                if (i < rows.Count && ReferenceEquals(rows[i], row)) continue;
                var at = rows.IndexOf(row);
                if (at < 0) rows.Insert(Math.Min(i, rows.Count), row);
                else if (i < rows.Count) rows.Move(at, i);
                else
                {
                    rows.RemoveAt(at);
                    rows.Add(row);
                }
                continue;
            }

            rows.Insert(Math.Min(i, rows.Count), new ClientRowVm(client, selfIp, blocked, reserved, note, lastWifi, rate));
        }
    }

    private void UpdateRecentEvents(RouterInfo info)
    {
        HashSet<string> hashSet = (from c in info.Clients
            where c.Online
            select c.Mac.ToLowerInvariant()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, string> dictionary = info.Clients.ToDictionary((RouterClient c) => c.Mac.ToLowerInvariant(), (RouterClient c) => c.BestName, StringComparer.OrdinalIgnoreCase);
        if (_prevMacs.Count > 0)
        {
            string text = DateTime.Now.ToString("HH:mm");
            foreach (string item in hashSet.Except(_prevMacs))
            {
                string valueOrDefault = dictionary.GetValueOrDefault(item, (item.Length >= 8) ? (item.Substring(0, 8) + "…") : item);
                AddEvent(text + " 加入 " + valueOrDefault);
                DeviceChanged?.Invoke(valueOrDefault, arg2: true);
            }
            foreach (string item2 in _prevMacs.Except(hashSet))
            {
                string valueOrDefault2 = dictionary.GetValueOrDefault(item2, _prevNames.GetValueOrDefault(item2, (item2.Length >= 8) ? (item2.Substring(0, 8) + "…") : item2));
                AddEvent(text + " 離開 " + valueOrDefault2);
                DeviceChanged?.Invoke(valueOrDefault2, arg2: false);
            }
        }
        _prevMacs = hashSet;
        _prevNames = dictionary;
    }

    private void AddEvent(string text)
    {
        RecentEvents.Insert(0, text);
        while (RecentEvents.Count > 10)
        {
            RecentEvents.RemoveAt(RecentEvents.Count - 1);
        }
        HasRecentEvents = RecentEvents.Count > 0;
    }

    public void SetLinkInterval(int seconds)
    {
        seconds = Math.Clamp(seconds, 5, 300);
        if (seconds != _linkIntervalSeconds)
        {
            _linkIntervalSeconds = seconds;
            RefreshMonitorItems();
            var monitor = _monitor;
            if (monitor != null && monitor.Running && _monitorGateway.Length > 0)
            {
                StartMonitoring(_monitorGateway);
            }
        }
    }

    public void EnsureMonitoring()
    {
        var text = _info?.Gateway;
        if (!string.IsNullOrWhiteSpace(text))
        {
            var monitor = _monitor;
            if (monitor == null || !monitor.Running || !string.Equals(_monitorGateway, text, StringComparison.OrdinalIgnoreCase))
            {
                StartMonitoring(text);
            }
        }
    }

    public void StartMonitoring(string gateway)
    {
        StopMonitoring();
        _monitorGateway = gateway;
        LinkMonitor linkMonitor = new LinkMonitor(gateway, TimeSpan.FromSeconds(_linkIntervalSeconds), Config.Id);
        linkMonitor.Sampled += OnLinkSampled;
        linkMonitor.OutageStarted += OnLinkOutageStarted;
        linkMonitor.OutageEnded += OnLinkOutageEnded;
        _monitor = linkMonitor;
        linkMonitor.Start();
        OnPropertyChanged("LinkMonitoring");
        RefreshMonitorItems();
    }

    public void StopMonitoring()
    {
        if (_monitor != null)
        {
            _monitor.Sampled -= OnLinkSampled;
            _monitor.OutageStarted -= OnLinkOutageStarted;
            _monitor.OutageEnded -= OnLinkOutageEnded;
            _monitor.Dispose();
            _monitor = null;
            OnPropertyChanged("LinkMonitoring");
        }
    }

    private void OnLinkSampled(LinkSample sample)
    {
        Post(() =>
        {
            LatencyText = "閘道 " + Latency(sample.GatewayMs) + " · 外網 " + Latency(sample.InternetMs);
            RouterViewModel routerViewModel = this;
            string linkStateText = ((!sample.InternetUp) ? "外網不通" : ((!sample.GatewayUp) ? "外網異常" : "穩定"));
            routerViewModel.LinkStateText = linkStateText;
            LinkStateBrush = (sample.InternetUp ? UiTheme.Green : UiTheme.Red);
            RefreshMonitorItems();
        });
    }

    private void OnLinkOutageStarted(DateTimeOffset at)
    {
        Post(() =>
        {
            LinkStateText = "外網不通";
            LinkStateBrush = UiTheme.Red;
            RefreshMonitorItems();
            LinkDown?.Invoke(at);
        });
    }

    private void OnLinkOutageEnded(OutageRecord record)
    {
        Post(() =>
        {
            LinkStateText = "穩定";
            LinkStateBrush = UiTheme.Green;
            RefreshMonitorItems();
            LinkRestored?.Invoke(record);
        });
    }

    private void RefreshMonitorItems()
    {
        (int Count, TimeSpan Total) tuple = OutageLog.Recent(TimeSpan.FromHours(24), Config.Id);
        int item = tuple.Count;
        TimeSpan item2 = tuple.Total;
        var outageRecord = OutageLog.Last(Config.Id);
        Fill(MonitorItems, ("目前狀態", LinkStateText), ("延遲", LatencyText), ("最近 24 小時", (item == 0) ? "沒有斷線" : (item + " 次 · 共 " + HumanSpan(item2))), ("最近一次中斷", (outageRecord is null) ? "尚無紀錄" : (outageRecord.Start.LocalDateTime.ToString("MM/dd HH:mm") + " · " + HumanSpan(outageRecord.Duration))), ("取樣間隔", _linkIntervalSeconds + " 秒"));
    }

    private static string Latency(int ms)
    {
        return (ms < 0) ? "--" : (ms + " ms");
    }

    private static string HumanSpan(TimeSpan span)
    {
        int num = (int)Math.Round(span.TotalSeconds);
        if (num < 60)
        {
            return Math.Max(num, 0) + " 秒";
        }
        if (num < 3600)
        {
            return num / 60 + " 分 " + num % 60 + " 秒";
        }
        return num / 3600 + " 小時 " + num % 3600 / 60 + " 分";
    }

    private static void Post(Action action)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
            action();
        else
            dispatcher.InvokeAsync(action);
    }

    private static void Fill(ObservableCollection<KvItem> target, params (string Label, string Value)[] rows)
    {
        target.Clear();
        for (int i = 0; i < rows.Length; i++)
        {
            var (label, value) = rows[i];
            target.Add(new KvItem(label, value));
        }
    }

    private void UpdateLanModeRow()
    {
        for (int i = LanDetailItems.Count - 1; i >= 0; i--)
        {
            if (LanDetailItems[i].Label == "運作模式") LanDetailItems.RemoveAt(i);
        }
        if (_modeInfo is not { } info) return;
        var value = info.ModeLabel;
        if (!string.IsNullOrWhiteSpace(info.Ip))
            value += "　" + info.Ip + "/" + info.Prefix;
        if (info.IsBridge && !string.IsNullOrWhiteSpace(info.RecoveryIp))
            value += "　復原 " + info.RecoveryIp;
        LanDetailItems.Add(new KvItem("運作模式", value));
    }

    public string ReservedIpFor(string mac)
    {
        return (!string.IsNullOrWhiteSpace(mac) && _reserved.TryGetValue(mac, out var value)) ? value ?? "" : "";
    }

    private async Task LoadReservationsAsync(CancellationToken ct = default)
    {
        if (!CanManageDhcp)
        {
            return;
        }
        try
        {
            // 這裡要跟著刷新的逾時一起取消：它自己會連發好幾個 ubus 呼叫，
            // 若不受逾時管，主資料讀完後畫面還會多卡一分鐘。
            _reserved = (await _provider.LoadDhcpClientsAsync(Config, ct)).Where((DhcpClient c) => !string.IsNullOrWhiteSpace(c.ReservedIp)).ToDictionary((DhcpClient c) => c.Mac, (DhcpClient c) => c.ReservedIp, StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
        }
    }

    public async Task<string?> SetReservedIpAsync(string mac, string ip, string name)
    {
        if (!CanManageDhcp)
        {
            return "這台路由器不支援固定 IP。";
        }
        try
        {
            var error = await _provider.SetReservationAsync(Config, mac, ip, name);
            if (error == null)
            {
                await RefreshAsync();
            }
            return error;
        }
        catch (Exception ex)
        {
            return "固定 IP 失敗：" + ex.Message;
        }
    }

    public async Task<string?> ClearReservedIpAsync(string mac, string name)
    {
        if (!CanManageDhcp)
        {
            return "這台路由器不支援固定 IP。";
        }
        try
        {
            var error = await _provider.ClearReservationAsync(Config, mac, name);
            if (error == null)
            {
                await RefreshAsync();
            }
            return error;
        }
        catch (Exception ex)
        {
            return "取消固定失敗：" + ex.Message;
        }
    }

    public async Task<string?> RenameClientAsync(string mac, string name)
    {
        if (!CanManageDhcp)
        {
            return "這台路由器不支援修改裝置名稱。";
        }
        try
        {
            var error = await _provider.RenameClientAsync(Config, mac, name);
            if (error == null)
            {
                await RefreshAsync();
            }
            return error;
        }
        catch (Exception ex)
        {
            return "修改名稱失敗：" + ex.Message;
        }
    }

    private static string FeatureText(RouterFeature features)
    {
        List<string> list = new List<string>();
        if (features.HasFlag(RouterFeature.Wan))
        {
            list.Add("WAN");
        }
        if (features.HasFlag(RouterFeature.Lan))
        {
            list.Add("LAN");
        }
        if (features.HasFlag(RouterFeature.Wifi))
        {
            list.Add("Wi-Fi");
        }
        if (features.HasFlag(RouterFeature.Clients))
        {
            list.Add("裝置清單");
        }
        if (features.HasFlag(RouterFeature.Traffic))
        {
            list.Add("介面流量");
        }
        if (features.HasFlag(RouterFeature.ClientLinkStats))
        {
            list.Add("連線速率");
        }
        if (features.HasFlag(RouterFeature.ClientTraffic))
        {
            list.Add("裝置流量");
        }
        if (features.HasFlag(RouterFeature.MacFilters))
        {
            list.Add("MAC 過濾");
        }
        if (features.HasFlag(RouterFeature.PortForwarding))
        {
            list.Add("埠轉發");
        }
        if (features.HasFlag(RouterFeature.Restart))
        {
            list.Add("重新啟動");
        }
        if (features.HasFlag(RouterFeature.WanRenew))
        {
            list.Add("WAN 重撥");
        }
        if (features.HasFlag(RouterFeature.WanRedial))
        {
            list.Add("PPPoE 重新撥號");
        }
        if (features.HasFlag(RouterFeature.WebFilter))
        {
            list.Add("網站過濾");
        }
        if (features.HasFlag(RouterFeature.ScheduledReboot))
        {
            list.Add("定時重啟");
        }
        if (features.HasFlag(RouterFeature.ModeSwitch))
        {
            list.Add("運作模式切換");
        }
        return string.Join(" · ", list);
    }

    private static string StateText(string state)
    {
        string result;
        if (string.Equals(state, "CONNECTED", StringComparison.OrdinalIgnoreCase))
        {
            result = "已連線";
        }
        else
        {
            result = (string.IsNullOrWhiteSpace(state) ? "--" : state);
        }
        return result;
    }

    private void UpdateSubtitle()
    {
        var text = _info?.LanIp;
        string item = ((text != null && text.Length > 0) ? text : Config.Url);
        List<string> list = new List<string> { item };
        if (LastUpdated.Length > 0)
        {
            list.Add(LastUpdated);
        }
        if (IsRenewingWan)
        {
            list.Add("重新啟動中");
        }
        else if (IsRedialing)
        {
            list.Add("重新撥號中");
        }
        else if (IsLoading)
        {
            list.Add("更新中");
        }
        if (HasError)
        {
            list.Add("更新失敗");
        }
        Subtitle = string.Join(" · ", list);
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    private void NotifyStatus()
    {
        OnPropertyChanged("StatusText");
        OnPropertyChanged("StatusBrush");
        OnPropertyChanged("StatusBg");
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(string? name)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
