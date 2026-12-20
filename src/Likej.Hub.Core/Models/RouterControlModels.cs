namespace Likej.Hub.Core.Models;

/// <summary>單一無線電的可編輯設定。</summary>
public sealed record WifiBandConfig(
    string Band,
    bool Enabled,
    string Ssid,
    string Password,
    bool Hidden,
    int Channel,
    string HtMode,
    int TxPower,
    string Security)
{
    public string ChannelText => Channel <= 0 ? "自動" : Channel.ToString();
}

/// <summary>可套用的無線設定（2.4G／5G 各一）。</summary>
public sealed record WifiSettings(IReadOnlyList<WifiBandConfig> Bands);

/// <summary>LAN 與 DHCP 設定。</summary>
public sealed record LanSettings(
    string Ip,
    string Mask,
    bool DhcpEnabled,
    int DhcpStart,
    int DhcpLimit,
    string LeaseTime);

/// <summary>限時暫停上網規則。時間是路由器本地時間（HH:mm），Weekdays 用 fw4 的英文縮寫。</summary>
public sealed record PauseRule(
    string Mac,
    string Name,
    string StartTime,
    string StopTime,
    string Weekdays,
    bool Enabled)
{
    public string WindowText => StartTime + " – " + StopTime;
}

/// <summary>
/// 全體流量整形設定。UpKbps／DownKbps 是 PPPoE 的總頻寬上限（0 = 不整形）；
/// WifiPriority／LanPriority 是 Wi-Fi 與有線兩個優先權池（0 最高、3 最低）。
/// </summary>
public sealed record QosSettings(
    bool Enabled,
    int UpKbps,
    int DownKbps,
    int WifiPriority,
    int LanPriority)
{
    public static readonly QosSettings Off = new(false, 0, 0, 1, 2);
}

/// <summary>
/// 路由器的系統健康狀態（唯讀）。數值由路由器直接回報，缺少的欄位留 0。
/// </summary>
public sealed record RouterStatus(
    string Version,
    long UptimeSeconds,
    double Load1,
    double Load5,
    double Load15,
    long MemoryTotal,
    long MemoryAvailable,
    long StorageTotal,
    long StorageFree)
{
    public string UptimeText
    {
        get
        {
            if (UptimeSeconds <= 0) return "--";
            var span = TimeSpan.FromSeconds(UptimeSeconds);
            if (span.TotalDays >= 1)
                return (int)span.TotalDays + " 天 " + span.Hours + " 小時";
            if (span.TotalHours >= 1)
                return (int)span.TotalHours + " 小時 " + span.Minutes + " 分";
            return Math.Max(1, (int)span.TotalMinutes) + " 分鐘";
        }
    }

    /// <summary>三個時間的平均負載，例如「0.39 / 0.13 / 0.04」。</summary>
    public string LoadText =>
        Load1.ToString("0.00") + " / " + Load5.ToString("0.00") + " / " + Load15.ToString("0.00");

    /// <summary>可用記憶體與總量，例如「130 MB / 233 MB」。</summary>
    public string MemoryText => MemoryTotal <= 0
        ? "--"
        : Human(MemoryAvailable) + " / " + Human(MemoryTotal) + " 可用";

    /// <summary>可用儲存空間與總量。</summary>
    public string StorageText => StorageTotal <= 0
        ? "--"
        : Human(StorageFree) + " / " + Human(StorageTotal) + " 可用";

    private static string Human(long bytes)
    {
        double value = bytes;
        string[] units = { "B", "KB", "MB", "GB" };
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return value.ToString(unit == 0 ? "0" : "0.0") + " " + units[unit];
    }
}

/// <summary>個別裝置的限速與優先權。Priority 0 最高、3 最低。</summary>
public sealed record DeviceLimit(
    string Mac,
    string Name,
    int DownloadKbps,
    int UploadKbps,
    int Priority)
{
    public bool Limited => DownloadKbps > 0 || UploadKbps > 0;
}

/// <summary>LikeJ 韌體的運作模式狀態（路由器／橋接 AP）。</summary>
public sealed record RouterModeInfo(
    string Mode,
    string RuntimeLayout,
    string WirelessMode,
    bool NatDisabled,
    string Ip,
    string Mask,
    int Prefix,
    string RouterIp,
    string BridgeIp,
    string RecoveryIp,
    string NextMode,
    bool SwitchReady,
    string Reason)
{
    public bool IsBridge => string.Equals(Mode, "bridge", StringComparison.OrdinalIgnoreCase);

    public string ModeLabel => IsBridge ? "橋接／AP 模式" : "路由器模式";

    public string NextModeLabel =>
        string.Equals(NextMode, "router", StringComparison.OrdinalIgnoreCase)
            ? "路由器模式" : "橋接／AP 模式";
}

/// <summary>切換運作模式的結果。Scheduled 表示指令已排入路由器背景佇列。</summary>
public sealed record RouterModeSwitchResult(
    bool Ok,
    string Error,
    bool Scheduled,
    bool RebootRequired,
    string Mode,
    string NewIp,
    string RecoveryIp,
    string Reason);
