using System.Text.Json.Serialization;

namespace Likej.Hub.Core.Models;

public sealed record RouterClient(
    string Name,
    string Mac,
    string Ip,
    bool Wireless,
    bool Online,
    double LinkIn,
    double LinkOut,
    int Signal,
    string Alias = "",
    string Type = "",
    string Os = "",
    bool Sure = true,
    string LastIp = "",
    long LastOnline = 0,
    long LastOffline = 0,
    bool? LastWireless = null,
    long TrafficIn = 0,
    long TrafficOut = 0,
    string DhcpVendor = "",
    string DhcpOptions = "",
    string Ssid = "",
    string Band = "",
    string WifiGen = "",
    string LastSsid = "",
    string LastBand = "",
    string LastWifiGen = "",
    bool HistoricalOnly = false)
{
    public string BestName =>
        !string.IsNullOrWhiteSpace(Name) ? Name :
        !string.IsNullOrWhiteSpace(Alias) ? Alias :
        Mac.Length >= 8 ? Mac[..8] + "…" : "未知裝置";

    // 有線只是「沒有無線站位」的預設值；已經看過它是 Wi-Fi 的就不要回頭冒充有線。
    public string Kind => !Online ? "離線" : Wireless || LastWireless == true ? "Wi-Fi" : "有線";
}

/// <summary>裝置在 DHCP 時自報的識別（option 60 vendor class、option 55 參數清單）。</summary>
public sealed record DhcpFingerprint(string Vendor = "", string Options = "");

/// <summary>路由器的單一無線電（2.4G／5G），各自有 SSID 與加密方式。</summary>
public sealed record RouterRadio(
    string Band,
    string Ssid,
    string Mode,
    string Channel,
    string TxPower,
    bool Enabled,
    string Security,
    bool Broadcast = true);

public sealed class RouterInfo
{
    public string WanIp { get; init; } = "";
    public string WanState { get; init; } = "";
    public string WanType { get; init; } = "";
    public string Gateway { get; init; } = "";
    public string Dns { get; init; } = "";
    public string HostName { get; init; } = "";
    public string LanIp { get; init; } = "";
    public string Mask { get; init; } = "";
    public bool Dhcp { get; init; }
    public string RouterMac { get; init; } = "";
    public string Ssid { get; init; } = "";
    public string WifiMode { get; init; } = "";
    public string Channel { get; init; } = "";
    public string TxPower { get; init; } = "";
    public IReadOnlyList<RouterRadio> Radios { get; init; } = Array.Empty<RouterRadio>();
    public long LanRx { get; init; }
    public long LanTx { get; init; }
    public long WlanRx { get; init; }
    public long WlanTx { get; init; }
    // 強制重連後要在畫面上先標成離線（不等 30 秒刷新），所以允許換掉整份清單。
    public IReadOnlyList<RouterClient> Clients { get; set; } = Array.Empty<RouterClient>();
    public bool FilterEnabled { get; init; }
    public bool AllowList { get; init; }
    public IReadOnlyList<string> MacFilters { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 路由器上有「已啟用、但沒指定 MAC」的封鎖規則時的警告文字。
    /// 這種規則在 fw4 會變成封鎖全部流量，不是封鎖某台裝置。
    /// </summary>
    public string FilterWarning { get; init; } = "";
    public string SelfIp { get; init; } = "";
    public IReadOnlyList<TrafficStat> Traffic { get; init; } = Array.Empty<TrafficStat>();
}

/// <summary>
/// 單一介面的累計流量。Sent／Received 是位元組，Tx／Rx 是封包數。
/// 不同型號的路由器能提供的欄位不一樣，缺的就留 0。
/// </summary>
public sealed record TrafficStat(
    string Interface,
    long Sent,
    long Received,
    long TxPackets = 0,
    long RxPackets = 0,
    long TxDropped = 0,
    long RxDropped = 0,
    long Session = 0,
    long Errors = 0);

public sealed class RouterConfig
{
    /// <summary>設定檔識別碼；第一台沿用 "default"，其他是隨機字串。</summary>
    public string Id { get; set; } = "";

    /// <summary>畫面上顯示的名稱；留空時用網址主機。</summary>
    public string Name { get; set; } = "";

    public string Provider { get; set; } = Routers.RouterProviders.DefaultId;
    public string Url { get; set; } = "http://192.168.1.1";
    public string User { get; set; } = "Admin";
    public string Password { get; set; } = "";

    /// <summary>syslog 來源 IP；留空時用網址的主機。多台路由器時用來分辨事件來源。</summary>
    public string SyslogSource { get; set; } = "";

    [JsonIgnore]
    public string DisplayName => !string.IsNullOrWhiteSpace(Name) ? Name.Trim() : HostLabel;

    [JsonIgnore]
    public string HostLabel
    {
        get
        {
            try
            {
                var host = new Uri(Url).Host;
                return string.IsNullOrWhiteSpace(host) ? "路由器" : host;
            }
            catch
            {
                return "路由器";
            }
        }
    }
}

/// <summary>
/// 單一裝置的即時累計位元組數。路由器若能直接回報個別裝置流量就用這個；
/// 數值是「自裝置連上（或統計週期開始）以來」的累計量，速率由畫面端兩次取樣相減得出。
/// Download 是裝置下載量、Upload 是裝置上傳量（都以裝置的角度命名）。
/// </summary>
public sealed record ClientTrafficStat(
    string Mac,
    long Download,
    long Upload);

public sealed record KvItem(string Label, string Value);

public sealed record DeviceHint(string Type = "", string Os = "", string Alias = "", bool Sure = true, long Checked = 0);

public sealed record PresenceEvent(long Time, bool Online, bool First = false);

public sealed record DevicePresence(
    bool Online, long Since, IReadOnlyList<PresenceEvent> Events, bool Baseline, string LastIp = "",
    bool? LastWireless = null,
    bool EverWireless = false,
    string LastName = "",
    string LastSsid = "",
    string LastBand = "",
    string LastWifiGen = "")
{
    /// <summary>最後一次被觀察到上線的時間（毫秒）。</summary>
    public long LastOnline => Events.Where(x => x.Online).Select(x => x.Time).DefaultIfEmpty(0).Max();

    /// <summary>最後一次被觀察到離線的時間（毫秒）。</summary>
    public long LastOffline => Events.Where(x => !x.Online).Select(x => x.Time).DefaultIfEmpty(0).Max();
}
