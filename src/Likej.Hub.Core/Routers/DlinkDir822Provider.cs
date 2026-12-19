using Likej.Hub.Core.Models;
using Likej.Hub.Core.Net;

namespace Likej.Hub.Core.Routers;

/// <summary>D-Link DIR-822 C1（HNAP／SOAP）實作。</summary>
public sealed class DlinkDir822Provider : IRouterProvider
{
    public string Id => RouterProviders.DefaultId;

    public string DisplayName => "D-Link DIR-822";

    public RouterFeature Features =>
        RouterFeature.Wan | RouterFeature.Lan | RouterFeature.Wifi | RouterFeature.Clients |
        RouterFeature.Traffic | RouterFeature.ClientLinkStats | RouterFeature.MacFilters |
        RouterFeature.MacFilterWrite | RouterFeature.Restart | RouterFeature.WanRedial |
        RouterFeature.PortForwarding | RouterFeature.DhcpReservation |
        RouterFeature.ScheduledReboot | RouterFeature.Qos | RouterFeature.Wps |
        RouterFeature.Pause;

    /// <summary>
    /// 讀取 Wi-Fi 設定（密碼解密後僅供顯示 QR Code；不支援寫入密碼）。
    /// </summary>
    public async Task<WifiSettings?> LoadWifiSettingsAsync(RouterConfig config, CancellationToken ct = default)
    {
        var bands = await WifiAdmin.ReadAsync(config, ct);
        if (bands.Count == 0) return null;
        return new WifiSettings(bands.Select(b => new WifiBandConfig(
            b.Band, b.Enabled, b.Ssid, b.Password, !b.Broadcast,
            b.Channel, b.Mode, b.TxPower, b.Security)).ToList());
    }

    public async Task<RouterSnapshot> LoadAsync(RouterConfig config, CancellationToken ct = default)
    {
        var info = await RouterData.LoadAsync(config, ct);
        return new RouterSnapshot(info, info.Traffic, DateTimeOffset.Now);
    }

    public Task<IReadOnlyList<TrafficStat>> ReadTrafficAsync(RouterConfig config, CancellationToken ct = default) =>
        RouterTraffic.ReadAsync(config, ct);

    public async Task<IReadOnlyList<string>> ReadBlocklistAsync(
        RouterConfig config, CancellationToken ct = default) =>
        (await MacFilterAdmin.ReadAsync(config, ct)).Macs;

    public Task<string?> WriteBlocklistAsync(
        RouterConfig config, IReadOnlyList<string> macs, CancellationToken ct = default) =>
        MacFilterAdmin.SetBlocklistAsync(config, macs, ct);

    public Task<IReadOnlyList<PortRule>> LoadPortRulesAsync(
        RouterConfig config, CancellationToken ct = default) =>
        PortForwardAdmin.ReadAsync(config, ct);

    public Task<string?> AddPortRuleAsync(
        RouterConfig config,
        string description,
        string protocol,
        int externalPort,
        int internalPort,
        string localIp,
        CancellationToken ct = default) =>
        PortForwardAdmin.AddAsync(config, description, protocol, externalPort, internalPort, localIp, ct);

    public Task<string?> DeletePortRuleAsync(
        RouterConfig config, PortRule rule, CancellationToken ct = default) =>
        PortForwardAdmin.DeleteAsync(config, rule, ct);

    public Task<IReadOnlyList<DhcpClient>> LoadDhcpClientsAsync(
        RouterConfig config, CancellationToken ct = default) =>
        DhcpAdmin.ReadAsync(config, ct);

    public Task<string?> SetReservationAsync(
        RouterConfig config, string mac, string ip, string name, CancellationToken ct = default) =>
        DhcpAdmin.SetAsync(config, mac, ip, name, ct);

    public Task<string?> ClearReservationAsync(
        RouterConfig config, string mac, string name, CancellationToken ct = default) =>
        DhcpAdmin.ClearAsync(config, mac, name, ct);

    public Task<string?> RenameClientAsync(
        RouterConfig config, string mac, string name, CancellationToken ct = default) =>
        DhcpAdmin.RenameAsync(config, mac, name, ct);

    public Task<Net.SyslogSettings> LoadSyslogAsync(
        RouterConfig config, CancellationToken ct = default) =>
        Net.SyslogAdmin.ReadAsync(config, ct);

    public Task<string?> SetSyslogAsync(
        RouterConfig config, string ip, CancellationToken ct = default) =>
        Net.SyslogAdmin.SetAsync(config, ip, ct);

    public Task<IReadOnlyList<string>> LoadWebFilterAsync(
        RouterConfig config, CancellationToken ct = default) =>
        WebFilterAdmin.ReadUrlsAsync(config, ct);

    public Task<string?> ApplyWebFilterAsync(
        RouterConfig config, IReadOnlyList<string> urls, CancellationToken ct = default) =>
        WebFilterAdmin.ApplyAsync(config, urls, ct);

    public Task<string?> DisableWebFilterAsync(RouterConfig config, CancellationToken ct = default) =>
        WebFilterAdmin.DisableAsync(config, ct);

    public Task<RebootScheduleAdmin.State> LoadRebootScheduleAsync(
        RouterConfig config, CancellationToken ct = default) =>
        RebootScheduleAdmin.ReadAsync(config, ct);

    public Task<string?> SetRebootScheduleAsync(
        RouterConfig config, int day, int hour, int minute, CancellationToken ct = default) =>
        RebootScheduleAdmin.SetAsync(config, day, hour, minute, ct);

    public Task<string?> ClearRebootScheduleAsync(RouterConfig config, CancellationToken ct = default) =>
        RebootScheduleAdmin.ClearAsync(config, ct);

    // ------------------------------------------------------------------ QoS

    public async Task<QosSettings?> LoadQosSettingsAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            var state = await QosAdmin.ReadAsync(config, ct);
            return new QosSettings(
                state.Enabled, state.UpKbps, state.DownKbps,
                state.WifiPriority, state.LanPriority);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null;
        }
    }

    public async Task<string?> ApplyQosSettingsAsync(
        RouterConfig config, QosSettings settings, CancellationToken ct = default)
    {
        if (settings.UpKbps is < 0 or > 10_000_000 || settings.DownKbps is < 0 or > 10_000_000)
            return "頻寬值不合理（請填 0 或 1～10000 Mbps）。";
        if (settings.WifiPriority is < 0 or > 3 || settings.LanPriority is < 0 or > 3)
            return "優先權需在 0 到 3 之間。";
        if (settings.Enabled && (settings.UpKbps <= 0 || settings.DownKbps <= 0))
            return "啟用流量整形時，上傳與下載頻寬都必須大於 0。";

        try
        {
            var target = "settings|" + (settings.Enabled ? "1" : "0") + "|" +
                         settings.UpKbps + "|" + settings.DownKbps + "|" +
                         settings.WifiPriority + "|" + settings.LanPriority;
            var response = await QosAdmin.SendAsync(config, target, ct);
            if (!QosAdmin.IsOk(response))
                return "套用流量設定失敗：" + QosAdmin.DescribeError(response);
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return "套用流量設定失敗：" + ex.Message;
        }
    }

    public async Task<IReadOnlyList<DeviceLimit>> LoadDeviceLimitsAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            var state = await QosAdmin.ReadAsync(config, ct);
            return state.Devices.Select(d => new DeviceLimit(
                d.Mac, d.Name, d.DownKbps, d.UpKbps, d.Priority)).ToList();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Array.Empty<DeviceLimit>();
        }
    }

    public async Task<string?> SetDeviceLimitAsync(
        RouterConfig config, DeviceLimit limit, CancellationToken ct = default)
    {
        var mac = QosAdmin.NormalizeMac(limit.Mac);
        if (mac.Length == 0) return "MAC 位址格式不正確。";
        if (limit.DownloadKbps is < 0 or > 1_000_000 ||
            limit.UploadKbps is < 0 or > 1_000_000)
            return "限速值不合理（請填 0 或 1～1000 Mbps）。";
        if (limit.Priority is < 0 or > 3) return "優先權需在 0 到 3 之間。";

        try
        {
            var name = QosAdmin.EncodeName(limit.Name, mac);
            var target = "device|" + mac + "|" + name + "|" +
                         limit.DownloadKbps + "|" + limit.UploadKbps + "|" + limit.Priority;
            var response = await QosAdmin.SendAsync(config, target, ct);
            if (!QosAdmin.IsOk(response))
                return "設定限速失敗：" + QosAdmin.DescribeError(response);
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return "設定限速失敗：" + ex.Message;
        }
    }

    // ------------------------------------------------------------------ 限時暫停上網

    public async Task<IReadOnlyList<PauseRule>> LoadPauseRulesAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            return await DlinkPauseAdmin.LoadAsync(config, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Array.Empty<PauseRule>();
        }
    }

    public async Task<string?> SetPauseRuleAsync(
        RouterConfig config, PauseRule rule, CancellationToken ct = default)
    {
        try
        {
            return await DlinkPauseAdmin.SetPauseRuleAsync(config, rule, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return "設定限時暫停失敗：" + ex.Message;
        }
    }

    public async Task<string?> ClearPauseRuleAsync(
        RouterConfig config, string mac, CancellationToken ct = default)
    {
        try
        {
            return await DlinkPauseAdmin.ClearPauseRuleAsync(config, mac, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return "刪除限時暫停失敗：" + ex.Message;
        }
    }

    public async Task<string?> SetPauseOnceAsync(
        RouterConfig config, string mac, string name, int minutes, CancellationToken ct = default)
    {
        try
        {
            return await DlinkPauseAdmin.SetPauseOnceAsync(config, mac, name, minutes, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return "暫停失敗：" + ex.Message;
        }
    }

    public Task<IWpsPairingSession?> StartWpsPbcAsync(
        RouterConfig config, CancellationToken ct = default) =>
        StartWpsPbcCoreAsync(config, ct);

    private static async Task<IWpsPairingSession?> StartWpsPbcCoreAsync(
        RouterConfig config, CancellationToken ct)
    {
        return await WpsAdmin.StartPbcAsync(config, ct);
    }

    public Task RestartAsync(RouterConfig config, CancellationToken ct = default) =>
        RouterAdmin.RebootAsync(config, ct);

    public Task RedialWanAsync(RouterConfig config, Action<string>? report = null, CancellationToken ct = default) =>
        RouterAdmin.RedialPppoeAsync(config, report, ct);

    public Task<bool> WaitUntilWanUpAsync(
        RouterConfig config,
        TimeSpan timeout,
        Action<string>? report = null,
        CancellationToken ct = default) =>
        RouterAdmin.WaitUntilWanUpAsync(config, timeout, report, ct);

    public Task<bool> WaitUntilOnlineAsync(
        RouterConfig config,
        TimeSpan timeout,
        Action<string>? report = null,
        CancellationToken ct = default) =>
        RouterAdmin.WaitUntilOnlineAsync(config, timeout, report, ct);
}
