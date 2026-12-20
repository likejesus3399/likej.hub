using Likej.Hub.Core.Models;
using Likej.Hub.Core.Net;

namespace Likej.Hub.Core.Routers;

public sealed record RouterSnapshot(
    RouterInfo Info,
    IReadOnlyList<TrafficStat> Traffic,
    DateTimeOffset At);

/// <summary>
/// 一種路由器的資料來源。換分享器時只要新增一個實作並註冊到 <see cref="RouterProviders"/>，
/// 介面不用改。
/// </summary>
public interface IRouterProvider
{
    string Id { get; }
    string DisplayName { get; }
    RouterFeature Features { get; }

    Task<RouterSnapshot> LoadAsync(RouterConfig config, CancellationToken ct = default);

    // ---------------------------------------------------------------- 進階設定
    // 下面這些都有預設實作，不支援的型號（例如舊的 DIR-822）不用改任何程式碼。

    /// <summary>讀取 Wi-Fi 設定；不支援時回傳 null。</summary>
    Task<WifiSettings?> LoadWifiSettingsAsync(RouterConfig config, CancellationToken ct = default) =>
        Task.FromResult<WifiSettings?>(null);

    /// <summary>套用 Wi-Fi 設定；成功回傳 null。</summary>
    Task<string?> ApplyWifiSettingsAsync(
        RouterConfig config, WifiSettings settings, CancellationToken ct = default) =>
        Task.FromResult<string?>("這台路由器不支援由程式修改 Wi-Fi 設定。");

    /// <summary>讀取 LAN／DHCP 設定；不支援時回傳 null。</summary>
    Task<LanSettings?> LoadLanSettingsAsync(RouterConfig config, CancellationToken ct = default) =>
        Task.FromResult<LanSettings?>(null);

    /// <summary>套用 LAN／DHCP 設定；成功回傳 null。</summary>
    Task<string?> ApplyLanSettingsAsync(
        RouterConfig config, LanSettings settings, CancellationToken ct = default) =>
        Task.FromResult<string?>("這台路由器不支援由程式修改 LAN 設定。");

    /// <summary>讀取個別裝置的限速與優先權設定。</summary>
    Task<IReadOnlyList<DeviceLimit>> LoadDeviceLimitsAsync(
        RouterConfig config, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DeviceLimit>>(Array.Empty<DeviceLimit>());

    /// <summary>設定（或清除）單一裝置的限速與優先權；成功回傳 null。</summary>
    Task<string?> SetDeviceLimitAsync(
        RouterConfig config, DeviceLimit limit, CancellationToken ct = default) =>
        Task.FromResult<string?>("這台路由器不支援裝置限速。");

    /// <summary>讀取全體流量整形設定；不支援時回傳 null。</summary>
    Task<QosSettings?> LoadQosSettingsAsync(RouterConfig config, CancellationToken ct = default) =>
        Task.FromResult<QosSettings?>(null);

    /// <summary>套用全體流量整形設定；成功回傳 null。</summary>
    Task<string?> ApplyQosSettingsAsync(
        RouterConfig config, QosSettings settings, CancellationToken ct = default) =>
        Task.FromResult<string?>("這台路由器不支援流量整形。");

    /// <summary>
    /// 啟動 WPS 按鈕配對（PBC）。不支援時回傳 null；失敗會丟出例外，
    /// 例外訊息可直接顯示給使用者。
    /// </summary>
    Task<IWpsPairingSession?> StartWpsPbcAsync(
        RouterConfig config, CancellationToken ct = default) =>
        Task.FromResult<IWpsPairingSession?>(null);

    /// <summary>讀取限時暫停上網的規則。</summary>
    Task<IReadOnlyList<PauseRule>> LoadPauseRulesAsync(
        RouterConfig config, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<PauseRule>>(Array.Empty<PauseRule>());

    /// <summary>新增或更新一筆限時暫停規則；成功回傳 null。</summary>
    Task<string?> SetPauseRuleAsync(
        RouterConfig config, PauseRule rule, CancellationToken ct = default) =>
        Task.FromResult<string?>("這台路由器不支援限時暫停上網。");

    /// <summary>刪除限時暫停規則；成功回傳 null。</summary>
    Task<string?> ClearPauseRuleAsync(
        RouterConfig config, string mac, CancellationToken ct = default) =>
        Task.FromResult<string?>("這台路由器不支援限時暫停上網。");

    /// <summary>一次性暫停：從現在起暫停指定分鐘數，時間到自動恢復；成功回傳 null。</summary>
    Task<string?> SetPauseOnceAsync(
        RouterConfig config, string mac, string name, int minutes, CancellationToken ct = default) =>
        Task.FromResult<string?>("這台路由器不支援限時暫停上網。");

    /// <summary>
    /// 讓一台 Wi-Fi 裝置強制斷線、重新連線（hostapd deauth）。裝置通常幾秒內
    /// 自己連回來並重新要 IP；有線裝置沒有對等做法，支援的型號會回錯誤訊息。
    /// 成功回傳 null。
    /// </summary>
    Task<string?> ReconnectAsync(RouterConfig config, string mac, CancellationToken ct = default) =>
        Task.FromResult<string?>("這台路由器不支援強制重連。");

    /// <summary>只讀介面累計流量，供畫面做短週期的速率更新；不做裝置掃描。</summary>
    Task<IReadOnlyList<TrafficStat>> ReadTrafficAsync(RouterConfig config, CancellationToken ct = default);

    /// <summary>
    /// 個別裝置的即時累計流量（下載／上傳位元組）。支援的型號會直接回報；
    /// 不支援時回傳空清單，畫面就只顯示連線速率。
    /// </summary>
    Task<IReadOnlyList<ClientTrafficStat>> ReadClientTrafficAsync(
        RouterConfig config, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ClientTrafficStat>>(Array.Empty<ClientTrafficStat>());

    /// <summary>讀取路由器上目前的封鎖名單（即時值，不依賴畫面快照）。</summary>
    Task<IReadOnlyList<string>> ReadBlocklistAsync(RouterConfig config, CancellationToken ct = default);

    /// <summary>把 MAC 過濾清單換成封鎖清單模式；成功回傳 null，否則為可顯示的錯誤訊息。</summary>
    Task<string?> WriteBlocklistAsync(
        RouterConfig config, IReadOnlyList<string> macs, CancellationToken ct = default);

    /// <summary>讀取埠轉發（虛擬伺服器）清單。</summary>
    Task<IReadOnlyList<PortRule>> LoadPortRulesAsync(RouterConfig config, CancellationToken ct = default);

    /// <summary>新增一筆埠轉發；成功回傳 null，否則為可顯示的錯誤訊息。</summary>
    Task<string?> AddPortRuleAsync(
        RouterConfig config,
        string description,
        string protocol,
        int externalPort,
        int internalPort,
        string localIp,
        CancellationToken ct = default);

    /// <summary>刪除一筆埠轉發；成功回傳 null。</summary>
    Task<string?> DeletePortRuleAsync(
        RouterConfig config, PortRule rule, CancellationToken ct = default);

    /// <summary>讀取用戶端清單（含 DHCP 保留狀態）。</summary>
    Task<IReadOnlyList<DhcpClient>> LoadDhcpClientsAsync(RouterConfig config, CancellationToken ct = default);

    /// <summary>把裝置固定到指定 IP；成功回傳 null。</summary>
    Task<string?> SetReservationAsync(
        RouterConfig config, string mac, string ip, string name, CancellationToken ct = default);

    /// <summary>取消固定 IP；成功回傳 null。</summary>
    Task<string?> ClearReservationAsync(
        RouterConfig config, string mac, string name, CancellationToken ct = default);

    /// <summary>修改路由器上顯示的裝置名稱；成功回傳 null。</summary>
    Task<string?> RenameClientAsync(
        RouterConfig config, string mac, string name, CancellationToken ct = default);

    /// <summary>讀取路由器側的 syslog 導向設定。</summary>
    Task<Net.SyslogSettings> LoadSyslogAsync(RouterConfig config, CancellationToken ct = default);

    /// <summary>設定路由器 syslog 導向的 IPv4；成功回傳 null。</summary>
    Task<string?> SetSyslogAsync(RouterConfig config, string ip, CancellationToken ct = default);

    /// <summary>讀取網站過濾清單。</summary>
    Task<IReadOnlyList<string>> LoadWebFilterAsync(RouterConfig config, CancellationToken ct = default);

    /// <summary>整份換掉網站過濾清單；成功回傳 null。</summary>
    Task<string?> ApplyWebFilterAsync(
        RouterConfig config, IReadOnlyList<string> urls, CancellationToken ct = default);

    /// <summary>關閉網站過濾（保留清單）。</summary>
    Task<string?> DisableWebFilterAsync(RouterConfig config, CancellationToken ct = default);

    /// <summary>
    /// 讀取路由器的系統健康狀態（版本、開機時間、負載、記憶體、儲存空間）。
    /// 不支援的型號回傳 null，畫面就不顯示這張卡。
    /// </summary>
    Task<RouterStatus?> LoadStatusAsync(RouterConfig config, CancellationToken ct = default) =>
        Task.FromResult<RouterStatus?>(null);

    /// <summary>讀取定時重啟排程。</summary>
    Task<RebootScheduleAdmin.State> LoadRebootScheduleAsync(
        RouterConfig config, CancellationToken ct = default);

    /// <summary>設定定時重啟（day 0 = 每天、1～7 = 週一到週日）。</summary>
    Task<string?> SetRebootScheduleAsync(
        RouterConfig config, int day, int hour, int minute, CancellationToken ct = default);

    /// <summary>取消定時重啟。</summary>
    Task<string?> ClearRebootScheduleAsync(RouterConfig config, CancellationToken ct = default);

    Task RestartAsync(RouterConfig config, CancellationToken ct = default);

    /// <summary>PPPoE 掛斷後重新撥號；失敗時丟出例外。</summary>
    Task RedialWanAsync(RouterConfig config, Action<string>? report = null, CancellationToken ct = default);

    /// <summary>等 WAN 重新連上（狀態回到 CONNECTED）。</summary>
    Task<bool> WaitUntilWanUpAsync(
        RouterConfig config,
        TimeSpan timeout,
        Action<string>? report = null,
        CancellationToken ct = default);

    Task<bool> WaitUntilOnlineAsync(
        RouterConfig config,
        TimeSpan timeout,
        Action<string>? report = null,
        CancellationToken ct = default);

    /// <summary>讀取 LikeJ 韌體的運作模式狀態；不支援時回傳 null。</summary>
    Task<RouterModeInfo?> LoadModeAsync(RouterConfig config, CancellationToken ct = default) =>
        Task.FromResult<RouterModeInfo?>(null);

    /// <summary>切換 LikeJ 韌體的運作模式（router／bridge）；成功時路由器會重新啟動。</summary>
    Task<RouterModeSwitchResult> SwitchModeAsync(
        RouterConfig config, string targetMode, CancellationToken ct = default) =>
        Task.FromResult(new RouterModeSwitchResult(
            false, "這台路由器不支援由程式切換運作模式。", false, false, "", "", "", ""));
}
