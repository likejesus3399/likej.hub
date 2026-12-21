using System.ComponentModel;
using System.Windows.Media;
using Likej.Hub.Core.Models;

namespace Likej.Hub;

/// <summary>
/// 裝置清單的一列。刻意做成可更新（而非每次刷新重建）：背景每 3 秒輪詢一次速率，
/// 若每次都換成新物件，已開啟的裝置詳細視窗會抓著舊物件、顯示永遠不變的狀態。
/// </summary>
public sealed class ClientRowVm : INotifyPropertyChanged
{
    private RouterClient _client;
    private string _selfIp;
    private bool _blocked;
    private string _reservedIp;
    private string _netNote;
    private bool? _lastWifi;
    private string _rateText;

    public event PropertyChangedEventHandler? PropertyChanged;

    public RouterClient Client => _client;
    public string DisplayName { get; private set; } = "";

    /// <summary>連線方式；離線時顯示最後一次已知的介面，沒有紀錄時顯示未知。</summary>
    public string ConnectionKind { get; private set; } = "";

    /// <summary>詳細資料視窗用：連線方式加上 SSID、頻段與 Wi-Fi 世代。</summary>
    public string ConnectionDetail { get; private set; } = "";

    /// <summary>詳細資料視窗用：連線方式另外一列顯示，這裡就不再重複。</summary>
    public string HeaderDetail { get; private set; } = "";
    public string Detail { get; private set; } = "";
    public string StatusText { get; private set; } = "";
    public string SpeedText { get; private set; } = "";
    public string WifiSummary { get; private set; } = "";

    /// <summary>累計流量（下載／上傳位元組）；路由器沒有提供時 HasTraffic 為 false。</summary>
    public string TrafficText { get; private set; } = "";
    public bool HasTraffic { get; private set; }

    /// <summary>目前流量（下載／上傳速率）；沒有即時統計時 HasRate 為 false。</summary>
    public string RateText => _rateText;
    public bool HasRate => _client.Online && _rateText.Length > 0;
    public Brush Accent { get; private set; } = UiTheme.TextDim;
    public Brush NameBrush { get; private set; } = UiTheme.TextMain;
    public Brush StatusBrush { get; private set; } = UiTheme.TextDim;
    public bool ShowSelf { get; private set; }
    public bool IsBlocked => _blocked;
    public bool CanDelete => !_client.Online && !ShowSelf;
    /// <summary>路由器已不再回報、只靠本機歷史保留的離線裝置。</summary>
    public bool ShowHistoricalBadge => _client.HistoricalOnly;
    public bool IsReserved => _reservedIp.Length > 0;
    public string ReservedIp => _reservedIp;
    public bool ShowType { get; private set; }
    public bool IsRandomMac { get; private set; }
    public string TypeText { get; private set; } = "";
    public Brush TypeBrush { get; private set; } = UiTheme.TextDim;
    public Brush TypeBg { get; private set; } = UiTheme.TextDim;
    public string Tooltip { get; private set; } = "";

    /// <summary>離線裝置才有：上次上線／上次離線。</summary>
    public string LastSeenText { get; private set; } = "";
    public bool ShowLastSeen { get; private set; }

    /// <param name="netNote">syslog 推算出的最近連線資訊，沒有就留空。</param>
    public ClientRowVm(
        RouterClient c, string selfIp, bool blocked = false, string reservedIp = "", string netNote = "",
        bool? lastWifi = null, string rateText = "")
    {
        _client = c;
        _selfIp = selfIp ?? "";
        _blocked = blocked;
        _reservedIp = reservedIp ?? "";
        _netNote = netNote ?? "";
        _lastWifi = lastWifi;
        _rateText = rateText ?? "";
        Recompute();
    }

    /// <summary>就地把這一列換成新的資料，保留物件身分（詳細視窗的參照才不會失效）。</summary>
    public void Update(
        RouterClient c, string selfIp, bool blocked, string reservedIp, string netNote,
        bool? lastWifi, string rateText)
    {
        // RouterClient 是 record，值相同就算沒變：輪詢時常見「什麼都沒動」，
        // 這時整列不必重算（避免每 3 秒為每台裝置重建一堆字串與筆刷）。
        var same =
            _client == c &&
            _selfIp == (selfIp ?? "") &&
            _blocked == blocked &&
            _reservedIp == (reservedIp ?? "") &&
            _netNote == (netNote ?? "") &&
            _lastWifi == lastWifi &&
            _rateText == (rateText ?? "");

        _client = c;
        _selfIp = selfIp ?? "";
        _blocked = blocked;
        _reservedIp = reservedIp ?? "";
        _netNote = netNote ?? "";
        _lastWifi = lastWifi;
        _rateText = rateText ?? "";
        if (same) return;

        Recompute();
        // 計算屬性太多，逐一通知不如整列刷新；空字串代表「所有屬性都可能變更」。
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }

    private void Recompute()
    {
        var c = _client;
        IsRandomMac = IsLocallyAdministered(c.Mac);
        DisplayName = c.BestName;
        var ipText = !string.IsNullOrWhiteSpace(c.Ip)
            ? c.Ip
            : !string.IsNullOrWhiteSpace(c.LastIp) ? "上次 IP " + c.LastIp : "IP ?";
        var wasWifi = c.Online ? c.Wireless : c.LastWireless ?? _lastWifi;
        // 在線但這一輪沒有無線站位資料（剛重連、隨機 MAC 換過、掃描空窗）不代表有線：
        // 只要以前確認過是 Wi-Fi 就還算 Wi-Fi，不能標成有線。
        var looksWifi = c.Wireless || c.LastWireless == true || _lastWifi == true;
        // 離線時路由器通常不再回報 SSID／頻段，改用裝置歷程記下的最後一次 Wi-Fi 資訊。
        var lastBand = c.LastBand.Length > 0 ? c.LastBand : c.Band;
        var lastSsid = c.LastSsid.Length > 0 ? c.LastSsid : c.Ssid;
        var lastGen = c.LastWifiGen.Length > 0 ? c.LastWifiGen : c.WifiGen;
        ConnectionKind = c.Online
            ? looksWifi
                ? "Wi-Fi" + (c.Wireless && c.Band.Length > 0 ? " " + c.Band : "")
                : "有線"
            : wasWifi switch
            {
                true => lastBand.Length > 0 ? "上次 Wi-Fi " + lastBand : "上次 Wi-Fi",
                false => "上次有線",
                _ => "未知",
            };
        // 把 SSID、頻段與世代講清楚；線上只看路由器這輪確認的資料，
        // 離線則顯示最後一次在線上確認過的連線資訊。
        if (!c.Online)
        {
            if (wasWifi == true)
            {
                var bits = new List<string> { "上次 Wi-Fi" };
                if (lastBand.Length > 0) bits.Add(BandLabel(lastBand));
                if (lastSsid.Length > 0) bits.Add(lastSsid);
                if (lastGen.Length > 0) bits.Add(lastGen);
                ConnectionDetail = string.Join(" · ", bits);
            }
            else ConnectionDetail = ConnectionKind;
        }
        else if (!c.Wireless) ConnectionDetail = ConnectionKind;
        else
        {
            var bits = new List<string> { "Wi-Fi" };
            if (c.Band.Length > 0) bits.Add(BandLabel(c.Band));
            if (c.Ssid.Length > 0) bits.Add(c.Ssid);
            if (c.WifiGen.Length > 0) bits.Add(c.WifiGen);
            ConnectionDetail = string.Join(" · ", bits);
        }
        // 沒有把握的推測（Sure=false）一律不顯示，寧可空白也不要誤標。
        var osText = c.Sure ? c.Os : "";
        var tail = (string.IsNullOrWhiteSpace(osText) ? "" : " · " + osText) +
                   (IsReserved ? " · 固定 " + _reservedIp : "");
        HeaderDetail = ipText + " · " + c.Mac + tail;
        var kindSummary = !c.Online && wasWifi == true ? ConnectionDetail : ConnectionKind;
        Detail = ipText + " · " + c.Mac + " · " + kindSummary + tail;
        StatusText = _blocked
            ? "已封鎖"
            : !c.Online
            ? "離線"
            : c.Wireless
            ? "訊號 " + c.Signal + "%"
            : looksWifi ? "連線中…" : "有線";
        SpeedText = !c.Online ? "--" : UiFormat.Speed(c.LinkIn) + " / " + UiFormat.Speed(c.LinkOut);
        HasTraffic = c.TrafficIn > 0 || c.TrafficOut > 0;
        TrafficText = "總量 ↓ " + UiFormat.Human(c.TrafficIn) + " · ↑ " + UiFormat.Human(c.TrafficOut);
        WifiSummary = c.Signal + "% · " + UiFormat.Speed(c.LinkIn) +
                      (string.IsNullOrWhiteSpace(osText) ? "" : " · " + osText) +
                      (IsRandomMac ? " · 隨機 MAC" : "");

        Accent = _blocked ? UiTheme.Red : !c.Online ? UiTheme.TextDim : looksWifi ? UiTheme.Cyan : UiTheme.Green;
        NameBrush = c.Online ? UiTheme.TextMain : UiTheme.TextDim;
        StatusBrush = _blocked
            ? UiTheme.Red
            : !c.Online
            ? UiTheme.TextDim
            : !c.Wireless
                ? UiTheme.Green
                : c.Signal >= 60 ? UiTheme.Green : c.Signal >= 35 ? UiTheme.Amber : UiTheme.Red;

        ShowSelf = !string.IsNullOrWhiteSpace(_selfIp) && c.Ip == _selfIp;
        ShowType = !string.IsNullOrWhiteSpace(c.Type) && c.Sure;
        TypeText = c.Type;
        TypeBrush = !c.Online
            ? UiTheme.TextDim
            : c.Type.StartsWith("手機") || c.Type.StartsWith("平板")
                ? UiTheme.Cyan
                : c.Type == "電腦"
                    ? UiTheme.Green
                    : c.Type == "電視"
                        ? UiTheme.Amber
                        : UiTheme.TextDim;
        TypeBg = UiTheme.WithAlpha(TypeBrush, 0.12);

        var seen = new List<string>();
        if (c.LastOnline > 0) seen.Add("上次上線 " + When(c.LastOnline));
        if (c.LastOffline > 0) seen.Add("上次離線 " + When(c.LastOffline));
        LastSeenText = string.Join(" · ", seen);
        ShowLastSeen = !c.Online && LastSeenText.Length > 0;

        Tooltip = DisplayName + Environment.NewLine + Detail +
                  (ShowLastSeen ? Environment.NewLine + LastSeenText : "") +
                  (HasRate ? Environment.NewLine + "目前流量 " + _rateText : "") +
                  (HasTraffic ? Environment.NewLine + TrafficText : "") +
                  (IsReserved ? Environment.NewLine + "已設定固定 IP：" + _reservedIp : "") +
                  (ShowHistoricalBadge ? Environment.NewLine + "路由器已不再回報此裝置，僅保留本機歷史紀錄。" : "") +
                  (IsRandomMac ? Environment.NewLine + "使用隨機（私人）MAC 位址，品牌與裝置類型通常無法從 MAC 判斷。" : "") +
                  (_blocked ? Environment.NewLine + "已被 MAC 過濾封鎖，無法連上外網。" : "") +
                  (string.IsNullOrWhiteSpace(_netNote) ? "" : Environment.NewLine + _netNote);
    }

    private static string When(long ms)
    {
        var local = DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime();
        var today = DateTime.Today;
        return local.Date == today
            ? "今天 " + local.ToString("HH:mm")
            : local.Date == today.AddDays(-1)
                ? "昨天 " + local.ToString("HH:mm")
                : local.ToString("MM/dd HH:mm");
    }

    private static string BandLabel(string band) =>
        band.Equals("5G", StringComparison.OrdinalIgnoreCase) ? "5 GHz" :
        band.Equals("2.4G", StringComparison.OrdinalIgnoreCase) ? "2.4 GHz" : band;

    /// <summary>MAC 第一個位元組的 bit 1 代表「本機管理」（隨機／私人位址）。</summary>
    private static bool IsLocallyAdministered(string mac)
    {
        var digits = new string(mac.Where(Uri.IsHexDigit).ToArray());
        if (digits.Length < 2) return false;
        return (Convert.ToInt32(digits[..2], 16) & 0x02) != 0;
    }
}
