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
        RouterFeature.ScheduledReboot;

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
