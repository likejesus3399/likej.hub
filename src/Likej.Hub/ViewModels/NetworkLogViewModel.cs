using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Windows.Media;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows.Threading;
using Likej.Hub.Core;
using Likej.Hub.Core.Models;
using Likej.Hub.Core.Net;

namespace Likej.Hub.ViewModels;

/// <summary>
/// 路由器 syslog 的接收與畫面狀態。接收在背景執行緒，畫面每 700 毫秒批次更新一次，
/// 清單長度固定上限，避免量大時拖慢介面。
/// </summary>
public sealed class NetworkLogViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        return true;
    }

    private void OnPropertyChanged(string? name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private const int MaxRows = 200;
    private const int MaxDevices = 40;
    private const int MaxDestinations = 12;

    private readonly SyslogHub _hub;
    private readonly string _routerId;
    private readonly NetworkLog _log;
    private readonly DispatcherTimer _timer;
    private long _received;
    private readonly Dictionary<string, string> _roster = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _macForIp = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _ipForMac = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _knownClients = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _onlineClients = new(StringComparer.OrdinalIgnoreCase);

    private bool _autoRecord = App.Settings.AutoRecordNetworkLog;
    private bool _dirty;
    private string _filter = "all";
    private string _listenerStatus;
    private Brush _listenerBrush;
    private string _packetsText = "0";
    private string _eventsText = "0";
    private string _fileText = "--";
    private string _lastEventText = "--";
    private string _periodText = "--";

    public NetworkLogViewModel(RouterConfig config, SyslogHub hub)
    {
        _hub = hub;
        _routerId = config.Id;
        _log = new NetworkLog(RouterPaths.NetworkLogDir(config.Id));
        _listenerStatus = hub.Status;
        _listenerBrush = UiTheme.TextDim;
        hub.Register(config.Id, SyslogHub.SourceOf(config), OnLine);

        // 把上次的統計與最近事件載回來，重開程式不會變成空白。
        _log.Restore();
        _dirty = true;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        _timer.Tick += (_, _) => Flush();
    }

    public ObservableCollection<NetRow> Events { get; } = new();
    public ObservableCollection<NetDeviceRow> Devices { get; } = new();
    public ObservableCollection<DestRow> Destinations { get; } = new();

    public string ListenerStatus
    {
        get => _listenerStatus;
        private set => Set(ref _listenerStatus, value);
    }

    public Brush ListenerBrush
    {
        get => _listenerBrush;
        private set => Set(ref _listenerBrush, value);
    }

    public string PacketsText
    {
        get => _packetsText;
        private set => Set(ref _packetsText, value);
    }

    public string EventsText
    {
        get => _eventsText;
        private set => Set(ref _eventsText, value);
    }

    public string FileText
    {
        get => _fileText;
        private set => Set(ref _fileText, value);
    }

    public string LastEventText
    {
        get => _lastEventText;
        private set => Set(ref _lastEventText, value);
    }

    /// <summary>目前紀錄是從什麼時候開始的（含上次執行留下的資料）。</summary>
    public string PeriodText
    {
        get => _periodText;
        private set => Set(ref _periodText, value);
    }

    private bool _hasEvents;
    private bool _hasDevices;
    private bool _hasDestinations;

    public bool HasEvents
    {
        get => _hasEvents;
        private set => Set(ref _hasEvents, value);
    }

    public bool HasDevices
    {
        get => _hasDevices;
        private set => Set(ref _hasDevices, value);
    }

    public bool HasDestinations
    {
        get => _hasDestinations;
        private set => Set(ref _hasDestinations, value);
    }

    public bool IsAll => _filter == "all";
    public bool IsDrop => _filter == "drop";
    public bool IsAssociation => _filter == "assoc";
    public bool IsDhcp => _filter == "dhcp";

    /// <summary>「自動記錄」開關：記憶在程式設定裡，關閉後立刻停止接收，已記錄的資料保留。</summary>
    public bool AutoRecord
    {
        get => _autoRecord;
        set
        {
            if (!Set(ref _autoRecord, value)) return;

            App.Settings.AutoRecordNetworkLog = value;
            AppSettingsStore.Save(App.Settings);

            if (value) Start();
            else StopListening();

            // 讓路由器端的導向設定跟著這個開關走（由 RouterViewModel 負責實際寫入）。
            AutoRecordChanged?.Invoke(value);
        }
    }

    /// <summary>「自動記錄」被切換時通知外層；RouterViewModel 用它在路由器開啟／關閉 syslog 導向。</summary>
    public event Action<bool>? AutoRecordChanged;

    /// <summary>設定視窗改到同一個開關時呼叫。</summary>
    public void ApplySettings() => AutoRecord = App.Settings.AutoRecordNetworkLog;

    public void Start()
    {
        // 就算沒有在接收，也要把上次載回的紀錄畫出來，並讓「已連線多久」持續更新。
        if (!_timer.IsEnabled) _timer.Start();

        if (!_autoRecord)
        {
            ListenerStatus = "已停止接收";
            ListenerBrush = UiTheme.TextDim;
            Flush();
            return;
        }

        if (!_hub.Start())
        {
            ListenerStatus = _hub.Status;
            ListenerBrush = UiTheme.Red;
            Flush();
            return;
        }

        ListenerStatus = _hub.Status;
        ListenerBrush = UiTheme.Green;
        Flush();
    }

    /// <summary>停止接收但保留統計與畫面（自動記錄關閉時使用）。</summary>
    public void StopListening()
    {
        _timer.Stop();
        _hub.Stop();
        _log.Maintenance();
        ListenerStatus = "已停止接收";
        ListenerBrush = UiTheme.TextDim;
    }

    public void Stop()
    {
        _timer.Stop();
        _hub.Unregister(_routerId);
        _log.Dispose();
        ListenerStatus = _hub.Status;
        ListenerBrush = UiTheme.TextDim;
    }

    private bool _active = true;

    /// <summary>畫面是否看得到這個分頁；看不到時只保留接收與統計，不做介面更新。</summary>
    public void SetActive(bool active)
    {
        if (_active == active) return;
        _active = active;

        // 看不到的分頁連 0.7 秒的整理都不用做，切回來再補畫。
        if (active)
        {
            if (!_timer.IsEnabled) _timer.Start();
            Flush();
        }
        else
        {
            _timer.Stop();
        }
    }

    /// <summary>路由器網址或 syslog 來源改過時，更新事件的分流對應。</summary>
    public void SetSource(string source) => _hub.SetSource(_routerId, source);

    public void SetFilter(string filter)
    {
        if (_filter == filter) return;
        _filter = filter;
        _dirty = true;
        OnPropertyChanged(nameof(IsAll));
        OnPropertyChanged(nameof(IsDrop));
        OnPropertyChanged(nameof(IsAssociation));
        OnPropertyChanged(nameof(IsDhcp));
        Flush();
    }

    /// <summary>由路由器快照更新「MAC／IP → 名稱」對照，讓紀錄直接顯示裝置名稱。</summary>
    public void UpdateRoster(IReadOnlyList<RouterClient> clients)
    {
        Dictionary<string, string> ipToMac;
        lock (_roster)
        {
            _roster.Clear();
            _macForIp.Clear();
            _ipForMac.Clear();

            _knownClients.Clear();
            _onlineClients.Clear();

            foreach (var client in clients)
            {
                var mac = client.Mac.Trim().ToLowerInvariant();
                var ip = client.Ip.Trim();
                var name = client.BestName;

                if (mac.Length > 0 && ip.Length > 0)
                {
                    _macForIp[ip] = mac;
                    _ipForMac[mac] = ip;
                }

                if (mac.Length > 0)
                {
                    _knownClients.Add(mac);
                    if (client.Online) _onlineClients.Add(mac);
                }

                if (ip.Length > 0)
                {
                    _knownClients.Add(ip);
                    if (client.Online) _onlineClients.Add(ip);
                }

                if (string.IsNullOrWhiteSpace(name)) continue;
                if (mac.Length > 0) _roster[mac] = name;
                if (ip.Length > 0) _roster[ip] = name;
            }

            // 先複製對照表再離開鎖，避免和接收執行緒的統計鎖互相等待。
            ipToMac = new Dictionary<string, string>(_macForIp, StringComparer.OrdinalIgnoreCase);
        }

        _log.MergeByIp(ipToMac);
    }

    /// <summary>路由器目前的回報：true 在線、false 離線、null 這台裝置不在清單裡。</summary>
    private bool? RouterOnline(string mac, string ip)
    {
        mac = mac.Trim().ToLowerInvariant();
        ip = ip.Trim();
        lock (_roster)
        {
            if ((mac.Length > 0 && _onlineClients.Contains(mac)) ||
                (ip.Length > 0 && _onlineClients.Contains(ip)))
                return true;

            if ((mac.Length > 0 && _knownClients.Contains(mac)) ||
                (ip.Length > 0 && _knownClients.Contains(ip)))
                return false;
        }

        return null;
    }

    private void OnLine(DateTimeOffset at, string source, string raw)
    {
        Interlocked.Increment(ref _received);
        var ev = NetworkLog.Parse(at, raw, source);
        if (ev is null)
        {
            Interlocked.Increment(ref _parseFailures);
            return;
        }

        // 路由器有些事件只有 IP（例如 DHCP、被攔截的封包），用裝置清單把 MAC 補上，
        // 這樣同一台裝置的連線與攔截才會算在一起，而不是變成兩台。
        if (ev.Mac.Length == 0)
        {
            var mac = MacFor(ev.SrcIp.Length > 0 ? ev.SrcIp : ev.DstIp);
            if (mac.Length > 0) ev = ev with { Mac = mac };
        }

        _log.Append(ev);
        _dirty = true;
    }

    private string MacFor(string ip)
    {
        if (ip.Length == 0) return "";
        lock (_roster)
        {
            return _macForIp.TryGetValue(ip, out var mac) ? mac : "";
        }
    }

    private long _parseFailures;

    private void Flush()
    {
        _log.Maintenance();

        PacketsText = Interlocked.Read(ref _received).ToString("N0");
        EventsText = _log.TotalEvents.ToString("N0");
        LastEventText = _log.LastEventAt is { } last ? last.ToLocalTime().ToString("HH:mm:ss") : "--";
        FileText = _log.CurrentFile.Length == 0 ? "--" : UiFormat.Human(_log.CurrentFileSize);
        PeriodText = _log.FirstEventAt is { } first ? Stamp(first) + " 起" : "--";

        if (_dirty && _active)
        {
            _dirty = false;
            RebuildEvents();
        }

        // 分頁不在畫面上時不重畫清單，只維持統計與通知；切回來時再補畫。
        if (!_active) return;

        // 「已連線 3 小時」這類文字會隨時間變，所以每次更新都重算；內容沒變時不會重畫。
        RebuildDevices();
        RebuildDestinations();
    }

    // 畫面上目前顯示的事件（與 Events 同順序），用來做增量比對。
    private readonly List<NetEvent> _shown = new();

    private void RebuildEvents()
    {
        var recent = _log.Recent(MaxRows * 2);
        var desired = new List<NetEvent>(MaxRows);
        for (var i = recent.Count - 1; i >= 0 && desired.Count < MaxRows; i--)
        {
            var ev = recent[i];
            if (MatchFilter(ev)) desired.Add(ev);
        }

        HasEvents = desired.Count > 0;

        // 只插入新的列、移除過期的列，不把整個清單清掉重畫。
        var wanted = new HashSet<NetEvent>(desired, ReferenceEqualityComparer.Instance);
        for (var i = _shown.Count - 1; i >= 0; i--)
        {
            if (wanted.Contains(_shown[i])) continue;
            _shown.RemoveAt(i);
            Events.RemoveAt(i);
        }

        var at = 0;
        foreach (var ev in desired)
        {
            if (at < _shown.Count && ReferenceEquals(_shown[at], ev))
            {
                at++;
                continue;
            }

            _shown.Insert(at, ev);
            Events.Insert(at, ToRow(ev));
            at++;
        }

        while (Events.Count > MaxRows)
        {
            Events.RemoveAt(Events.Count - 1);
            _shown.RemoveAt(_shown.Count - 1);
        }
    }

    private NetRow ToRow(NetEvent ev) => new(
        ev.TimeText,
        ev.KindText,
        KindBg(ev.Kind),
        KindBrush(ev.Kind),
        NameOf(ev),
        Shorten(Describe(ev), 110));

    private bool MatchFilter(NetEvent ev) => _filter switch
    {
        "drop" => ev.Kind == NetEventKind.Drop,
        "assoc" => ev.Kind == NetEventKind.Association,
        "dhcp" => ev.Kind == NetEventKind.Dhcp,
        _ => true,
    };

    // 筆刷只建立一次，避免每列都配置新的 SolidColorBrush。
    private static readonly Brush DropBrush = UiTheme.Red;
    private static readonly Brush AssocBrush = UiTheme.Cyan;
    private static readonly Brush DhcpBrush = UiTheme.Green;
    private static readonly Brush SystemBrush = UiTheme.Amber;
    private static readonly Brush OtherBrush = UiTheme.TextDim;
    private static readonly Brush DropBg = UiTheme.WithAlpha(DropBrush, 0.14);
    private static readonly Brush AssocBg = UiTheme.WithAlpha(AssocBrush, 0.14);
    private static readonly Brush DhcpBg = UiTheme.WithAlpha(DhcpBrush, 0.14);
    private static readonly Brush SystemBg = UiTheme.WithAlpha(SystemBrush, 0.14);
    private static readonly Brush OtherBg = UiTheme.WithAlpha(OtherBrush, 0.14);

    private static Brush KindBrush(NetEventKind kind) => kind switch
    {
        NetEventKind.Drop => DropBrush,
        NetEventKind.Association => AssocBrush,
        NetEventKind.Dhcp => DhcpBrush,
        NetEventKind.System => SystemBrush,
        _ => OtherBrush,
    };

    private static Brush KindBg(NetEventKind kind) => kind switch
    {
        NetEventKind.Drop => DropBg,
        NetEventKind.Association => AssocBg,
        NetEventKind.Dhcp => DhcpBg,
        NetEventKind.System => SystemBg,
        _ => OtherBg,
    };

    private static readonly Regex AssocFrom = new(@"associated from\s+(\S+)", RegexOptions.IgnoreCase);
    private static readonly Regex AssocBand = new(@"\(([^)]*(?:Ghz|MHz)[^)]*)\)", RegexOptions.IgnoreCase);
    private static readonly Regex AssocSsid = new(@"SSID[:=]?\s*([^\s,;]+)", RegexOptions.IgnoreCase);

    /// <summary>把事件內容翻成一眼看得懂的句子。</summary>
    private static string Describe(NetEvent ev) => ev.Kind switch
    {
        NetEventKind.Drop =>
            (ev.Proto.Length > 0 ? ev.Proto + " " : "") +
            (ev.Target.Length > 0 ? "→ " + ev.Target : "") +
            (ev.Reason.Length > 0 ? " · " + ReasonText(ev.Reason) : ""),

        NetEventKind.Dhcp =>
            ((ev.DstIp.Length > 0 ? ev.DstIp : ev.SrcIp) is { Length: > 0 } ip ? "配發 " + ip : "配發") +
            (ev.Reason.Length > 0 ? " · " + ev.Reason : ""),

        NetEventKind.Association => AssocText(ev),

        _ => ev.Message,
    };

    private static string AssocText(NetEvent ev)
    {
        var leave = NetworkLog.IsLeave(ev.Message);
        var ssid = AssocFrom.Match(ev.Message);
        var named = AssocSsid.Match(ev.Message);
        var band = AssocBand.Match(ev.Message);

        var where = ssid.Success ? ssid.Groups[1].Value
            : named.Success ? named.Groups[1].Value
            : "";
        var extra = band.Success ? " · " + band.Groups[1].Value : "";

        if (leave)
            return (where.Length > 0 ? "中斷 " + where : "中斷連線") + extra;

        return (where.Length > 0 ? "連上 " + where : "連上 Wi-Fi") + extra;
    }

    private static string ReasonText(string reason)
    {
        if (reason.Contains("MAC filtering", StringComparison.OrdinalIgnoreCase)) return "MAC 過濾阻擋";
        if (reason.Contains("SPI", StringComparison.OrdinalIgnoreCase)) return "防火牆規則";
        return reason.Trim();
    }

    /// <summary>單一裝置的完整紀錄，給「裝置紀錄」視窗使用。</summary>
    public NetDeviceDetail? DeviceDetail(string key)
    {
        if (key.Length == 0) return null;

        var d = _log.Devices(MaxDevices).FirstOrDefault(x =>
            string.Equals(KeyOf(x), key, StringComparison.OrdinalIgnoreCase));
        if (d is null) return null;

        var name = NameOf(d.Mac.Length > 0 ? d.Mac : d.Ip);
        var (state, stateBrush) = LinkState(d, DateTimeOffset.Now);
        return new NetDeviceDetail(
            name,
            AddressOf(d, name),
            state,
            stateBrush,
            UiTheme.WithAlpha(stateBrush, 0.14),
            state.StartsWith("已連線", StringComparison.Ordinal) ? UiTheme.Green
                : d.Drops > 0 ? UiTheme.Red : UiTheme.Cyan,
            LinkLine(d),
            d.TopDestination.Length > 0
                ? "最常被擋 → " + d.TopDestination + "（" + d.TopDestinationCount.ToString("N0") + " 次）"
                : "沒有被防火牆攔截的紀錄",
            d.Drops.ToString("N0"),
            d.Associates.ToString("N0"),
            d.Dhcp.ToString("N0"),
            Stamp(d.Last),
            BuildTimeline(d, 200));
    }

    private string KeyOf(NetDeviceStat d)
    {
        if (d.Ip.Length == 0) d.Ip = IpFor(d.Mac);
        if (d.Mac.Length == 0) d.Mac = MacFor(d.Ip);
        if (d.Mac.Length > 0) return d.Mac.ToLowerInvariant();
        if (d.Ip.Length > 0) return d.Ip;
        return NameOf(d.Ip);
    }

    private static string AddressOf(NetDeviceStat d, string name)
    {
        var address = string.Join(" · ", new[]
        {
            d.Ip.Length > 0 ? d.Ip : "",
            d.Mac.Length > 0 ? d.Mac.ToUpperInvariant() : "",
        }.Where(s => s.Length > 0));

        // 名稱就是位址時（還沒有名稱可查）不再重複顯示同一行。
        return address == name ? "" : address;
    }

    private void RebuildDevices()
    {
        var list = _log.Devices(MaxDevices);
        var rows = new List<NetDeviceRow>(list.Count);
        var now = DateTimeOffset.Now;

        foreach (var d in list)
        {
            var name = NameOf(d.Mac.Length > 0 ? d.Mac : d.Ip);
            var (state, stateBrush) = LinkState(d, now);
            var connected = state.StartsWith("已連線", StringComparison.Ordinal);

            rows.Add(new NetDeviceRow(
                name,
                AddressOf(d, name),
                state,
                stateBrush,
                UiTheme.WithAlpha(stateBrush, 0.14),
                LinkLine(d),
                "最近活動 " + d.Last.ToLocalTime().ToString("HH:mm:ss") +
                " · 攔截 " + d.Drops.ToString("N0") +
                " · 連線 " + d.Associates.ToString("N0") +
                " · 配發 " + d.Dhcp.ToString("N0"),
                d.TopDestination.Length > 0
                    ? "最常被擋 → " + d.TopDestination + "（" + d.TopDestinationCount.ToString("N0") + " 次）"
                    : "沒有被防火牆攔截的紀錄",
                connected ? UiTheme.Green : d.Drops > 0 ? UiTheme.Red : UiTheme.Cyan,
                KeyOf(d)));
        }

        HasDevices = rows.Count > 0;
        Sync(Devices, rows);
    }

    private static readonly Brush DetectBrush = UiTheme.Cyan;
    private static readonly Brush DetectBg = UiTheme.WithAlpha(DetectBrush, 0.14);
    private static readonly Brush SyslogBrush = UiTheme.Amber;
    private static readonly Brush SyslogBg = UiTheme.WithAlpha(SyslogBrush, 0.14);

    /// <summary>把 syslog 的關聯／斷線事件與路由器取樣到的上線／離線紀錄合併成時間軸。</summary>
    private IReadOnlyList<NetTimelineRow> BuildTimeline(NetDeviceStat d, int take)
    {
        var items = new List<(DateTimeOffset At, string Source, Brush SourceBrush, Brush SourceBg, string Text)>();

        if (d.Mac.Length > 0 && DeviceHistory.Of(d.Mac, _routerId) is { } presence)
        {
            foreach (var e in presence.Events)
            {
                items.Add((
                    DateTimeOffset.FromUnixTimeMilliseconds(e.Time),
                    "偵測",
                    DetectBrush,
                    DetectBg,
                    e.First
                        ? "開始記錄（" + (e.Online ? "上線" : "離線") + "）"
                        : e.Online ? "上線" : "離線"));
            }
        }

        foreach (var ev in _log.Recent(600))
        {
            if (ev.Kind != NetEventKind.Association) continue;
            var sameMac = d.Mac.Length > 0 && string.Equals(ev.Mac, d.Mac, StringComparison.OrdinalIgnoreCase);
            var sameIp = d.Ip.Length > 0 &&
                         (string.Equals(ev.SrcIp, d.Ip, StringComparison.Ordinal) ||
                          string.Equals(ev.DstIp, d.Ip, StringComparison.Ordinal));
            if (!sameMac && !sameIp) continue;
            items.Add((ev.At, "syslog", SyslogBrush, SyslogBg, AssocText(ev)));
        }

        return items
            .OrderByDescending(x => x.At)
            .Take(take)
            .Select(x => new NetTimelineRow(
                Stamp(x.At),
                x.Source,
                x.SourceBrush,
                x.SourceBg,
                x.Text))
            .ToList();
    }

    /// <summary>依 Wi-Fi 事件與路由器回報的裝置清單推算目前狀態；兩邊互相補充。</summary>
    private (string Text, Brush Brush) LinkState(NetDeviceStat d, DateTimeOffset now)
    {
        var router = RouterOnline(d.Mac, d.Ip);

        if (router == true)
        {
            if (d.AssocAt is { } onlineAssoc && (d.LeaveAt is null || onlineAssoc > d.LeaveAt))
                return ("已連線 " + Duration(now - onlineAssoc), UiTheme.Green);

            return ("已連線（路由器回報）", UiTheme.Green);
        }

        if (router == false)
        {
            if (d.LeaveAt is { } leave && (d.AssocAt is null || leave > d.AssocAt))
                return ("已離線 " + Duration(now - leave), UiTheme.Amber);

            return ("已離線（路由器回報）", UiTheme.Amber);
        }

        if (d.AssocAt is { } assoc && (d.LeaveAt is null || assoc > d.LeaveAt))
            return ("已連線 " + Duration(now - assoc), UiTheme.Green);

        if (d.LeaveAt is { } leaveOld)
            return ("已離線 " + Duration(now - leaveOld), UiTheme.Amber);

        return ("", UiTheme.TextDim);
    }

    /// <summary>最近連線／斷線／配發的實際時間。</summary>
    private static string LinkLine(NetDeviceStat d)
    {
        var parts = new List<string>(3);
        if (d.AssocAt is { } assoc)
            parts.Add("最近連線 " + Stamp(assoc) + AssocWhere(d.AssocMessage));

        if (d.LeaveAt is { } leave)
            parts.Add("最近斷線 " + Stamp(leave));

        if (parts.Count == 0)
        {
            if (d.DhcpAt is { } dhcp) parts.Add("最近配發 " + Stamp(dhcp));
            else return "沒有 Wi-Fi 連線事件";
        }

        return string.Join(" · ", parts);
    }

    private static string AssocWhere(string message)
    {
        if (message.Length == 0) return "";
        var band = AssocBand.Match(message);
        return band.Success ? "（" + band.Groups[1].Value + "）" : "";
    }

    /// <summary>今天的時間顯示成「今天 12:03」，跨天才加日期。</summary>
    private static string Stamp(DateTimeOffset at)
    {
        var local = at.ToLocalTime();
        var today = DateTime.Today;
        return local.Date == today
            ? "今天 " + local.ToString("HH:mm")
            : local.Date == today.AddDays(-1)
                ? "昨天 " + local.ToString("HH:mm")
                : local.ToString("MM/dd HH:mm");
    }

    private static string Duration(TimeSpan span)
    {
        if (span < TimeSpan.Zero) span = TimeSpan.Zero;
        if (span.TotalMinutes < 1) return "不到 1 分鐘";
        if (span.TotalHours < 1) return (int)span.TotalMinutes + " 分鐘";
        if (span.TotalDays < 1) return (int)span.TotalHours + " 小時 " + span.Minutes + " 分";
        return (int)span.TotalDays + " 天 " + span.Hours + " 小時";
    }

    /// <summary>syslog 有 Wi-Fi 關聯紀錄時，離線裝置仍可顯示最後使用的介面。</summary>
    public bool? WasWifiFor(string mac, string ip)
    {
        var d = _log.Find(mac);
        if (d is null && ip.Length > 0) d = _log.Find(ip);
        if (d is null) return null;
        return d.Associates > 0 || d.AssocAt is not null ? true : null;
    }

    /// <summary>給「裝置」分頁的提示文字用：某台裝置最近的連線時間。</summary>
    public string LinkNoteFor(string mac, string ip)
    {
        var d = _log.Find(mac);
        if (d is null && ip.Length > 0) d = _log.Find(ip);
        if (d is null) return "";

        var (state, _) = LinkState(d, DateTimeOffset.Now);
        var line = LinkLine(d);
        if (state.Length > 0) line = line + " · " + state;
        return line;
    }

    private void RebuildDestinations()
    {
        var list = _log.TopDestinations(MaxDestinations);
        var max = list.Count > 0 ? list[0].Count : 1;
        var rows = new List<DestRow>(list.Count);
        foreach (var (target, count) in list)
        {
            rows.Add(new DestRow(target, count.ToString("N0"), Math.Max(6, 120.0 * count / max)));
        }

        HasDestinations = rows.Count > 0;
        Sync(Destinations, rows);
    }

    private string NameOf(NetEvent ev) =>
        NameOf(ev.Mac.Length > 0 ? ev.Mac : ev.SrcIp.Length > 0 ? ev.SrcIp : ev.DstIp);

    private string IpFor(string mac)
    {
        if (mac.Length == 0) return "";
        lock (_roster)
        {
            return _ipForMac.TryGetValue(mac, out var ip) ? ip : "";
        }
    }

    private string NameOf(string key)
    {
        if (key.Length == 0) return "路由器";
        lock (_roster)
        {
            if (_roster.TryGetValue(key, out var name)) return name;
        }

        // 裝置清單裡沒有這台（例如路由器不回報 IP 的裝置）就直接顯示 MAC／IP，至少看得出是誰。
        return key.Contains(':') ? key.ToUpperInvariant() : key;
    }

    private static string DescribeFile(string path)
    {
        if (string.IsNullOrEmpty(path)) return "--";
        try
        {
            var info = new FileInfo(path);
            return info.Exists ? UiFormat.Human(info.Length) : "0 B";
        }
        catch
        {
            return "--";
        }
    }

    private static string Shorten(string text, int max) =>
        text.Length <= max ? text : text[..(max - 1)] + "…";

    private static void Sync<T>(ObservableCollection<T> target, List<T> wanted)
    {
        // 只有內容真的變了才重建，避免每 700 毫秒閃動。
        if (target.Count == wanted.Count)
        {
            var same = true;
            for (var i = 0; i < wanted.Count; i++)
            {
                if (!EqualityComparer<T>.Default.Equals(target[i], wanted[i])) { same = false; break; }
            }
            if (same) return;
        }

        target.Clear();
        foreach (var item in wanted) target.Add(item);
    }
}

public sealed record NetRow(string Time, string Kind, Brush KindBg, Brush KindBrush, string Device, string Detail);

public sealed record NetDeviceRow(
    string Name,
    string Address,
    string State,
    Brush StateBrush,
    Brush StateBg,
    string Link,
    string Activity,
    string Top,
    Brush Accent,
    string Key)
{
    /// <summary>有沒有連線狀態可以顯示（沒有 Wi-Fi 事件時不顯示狀態標籤）。</summary>
    public bool HasState => State.Length > 0;
}

public sealed record NetDeviceDetail(
    string Name,
    string Address,
    string State,
    Brush StateBrush,
    Brush StateBg,
    Brush Accent,
    string Link,
    string Top,
    string DropsText,
    string AssocText,
    string DhcpText,
    string LastText,
    IReadOnlyList<NetTimelineRow> Timeline)
{
    public bool HasState => State.Length > 0;
    public bool HasTimeline => Timeline.Count > 0;
}

public sealed record NetTimelineRow(
    string Time,
    string Source,
    Brush SourceBrush,
    Brush SourceBg,
    string Text);

public sealed record DestRow(string Target, string Count, double BarWidth);
