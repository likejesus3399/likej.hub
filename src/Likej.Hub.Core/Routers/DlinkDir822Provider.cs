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
        RouterFeature.Pause | RouterFeature.ModeSwitch;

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

    // ------------------------------------------------------------------ 運作模式（LikeJ 韌體）

    public async Task<RouterModeInfo?> LoadModeAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
            var raw = await DlinkHnap.LikeJApiGetAsync(config.Url, session, "action=mode", ct);
            var map = ParseKeyValues(raw);
            if (Kv(map, "ok") != "1" && Kv(map, "error") == "status_pending")
            {
                await Task.Delay(400, ct);
                raw = await DlinkHnap.LikeJApiGetAsync(config.Url, session, "action=mode", ct);
                map = ParseKeyValues(raw);
            }
            if (Kv(map, "ok") != "1") return null;

            var mode = Kv(map, "mode");
            if (mode.Length == 0) return null;
            var prefix = int.TryParse(Kv(map, "prefix"), out var parsedPrefix) ? parsedPrefix : 24;
            return new RouterModeInfo(
                mode,
                Kv(map, "runtime_layout"),
                Kv(map, "wirelessmode"),
                Kv(map, "nat_disabled") == "1",
                Kv(map, "ip"),
                Kv(map, "mask"),
                prefix,
                Kv(map, "router_ip"),
                Kv(map, "bridge_ip"),
                Kv(map, "recovery_ip"),
                Kv(map, "next_mode"),
                Kv(map, "switch_ready") == "1",
                Kv(map, "reason"));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null;
        }
    }

    public async Task<RouterModeSwitchResult> SwitchModeAsync(
        RouterConfig config, string targetMode, CancellationToken ct = default)
    {
        if (targetMode != "router" && targetMode != "bridge")
            return new RouterModeSwitchResult(false, "無效的運作模式。", false, false, "", "", "", "");

        try
        {
            var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
            var raw = await DlinkHnap.LikeJApiGetAsync(
                config.Url, session, "action=mode_set&target=" + Uri.EscapeDataString(targetMode), ct);
            var map = ParseKeyValues(raw);
            if (Kv(map, "scheduled") != "1")
                return new RouterModeSwitchResult(
                    false, DescribeModeError(map), false, false, "", "", "", Kv(map, "reason"));

            for (var i = 0; i < 40; i++)
            {
                await Task.Delay(250, ct);
                var resultText = await DlinkHnap.LikeJApiGetAsync(
                    config.Url, session, "action=mode_result", ct);
                var result = ParseKeyValues(resultText);
                if (!result.TryGetValue("ok", out var ok)) continue;

                if (ok == "1")
                {
                    return new RouterModeSwitchResult(
                        true, "", true, Kv(result, "reboot") == "1",
                        Kv(result, "mode"), Kv(result, "new_ip"), Kv(result, "recovery_ip"), "");
                }
                return new RouterModeSwitchResult(
                    false, DescribeModeError(result), true, false, "", "", "", Kv(result, "reason"));
            }
            return new RouterModeSwitchResult(
                false, "切換指令已送出，但路由器尚未回覆結果；請稍後重新整理確認。",
                true, false, targetMode, "", "", "");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new RouterModeSwitchResult(false, "切換模式失敗：" + ex.Message, false, false, "", "", "", "");
        }
    }

    private static Dictionary<string, string> ParseKeyValues(string text)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();
            var eq = line.IndexOf('=');
            if (eq <= 0) continue;
            map[line[..eq].Trim()] = line[(eq + 1)..].Trim();
        }
        return map;
    }

    private static string Kv(Dictionary<string, string> map, string key) =>
        map.TryGetValue(key, out var value) ? value : "";

    private static string DescribeModeError(Dictionary<string, string> map)
    {
        var error = Kv(map, "error");
        var reason = Kv(map, "reason");
        var suffix = reason.Length > 0 ? "（" + reason + "）" : "";
        return error switch
        {
            "validation_failed" => "路由器組態不完整，無法安全切換模式" + suffix,
            "dbsave_failed" => "寫入設定失敗，請確認路由器狀態後再試。",
            "invalid_mode" => "無效的運作模式。",
            "status_pending" => "路由器正在準備狀態，請稍後再試。",
            _ => error.Length > 0
                ? "切換模式失敗：" + error + suffix
                : "路由器拒絕切換運作模式。",
        };
    }
}
