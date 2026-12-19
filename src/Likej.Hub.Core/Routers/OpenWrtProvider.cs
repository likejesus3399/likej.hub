using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Likej.Hub.Core.Models;
using Likej.Hub.Core.Net;

namespace Likej.Hub.Core.Routers;

/// <summary>
/// OpenWrt（以 ubus／LuCI 為介面）的實作。目前針對小米 AX3000T + OpenWrt 25.x 驗證。
/// 走 HTTP 的 /ubus，不需要開 SSH。
/// 個別裝置的即時流量來自 `iw … station dump`（只涵蓋 Wi-Fi），累計量來自 nlbwmon；
/// 有線裝置的即時速率由畫面端對兩次累計量相減估算。
/// </summary>
public sealed class OpenWrtProvider : IRouterProvider
{
    public const string ProviderId = "openwrt";
    private const string BlockSection = "likej_blocklist";
    private const string CrontabPath = "/etc/crontabs/root";
    private const string RebootMarker = "# likej-reboot";

    public string Id => ProviderId;

    public string DisplayName => "OpenWrt";

    public RouterFeature Features =>
        RouterFeature.Wan | RouterFeature.Lan | RouterFeature.Wifi | RouterFeature.Clients |
        RouterFeature.Traffic | RouterFeature.ClientLinkStats | RouterFeature.ClientTraffic |
        RouterFeature.MacFilters | RouterFeature.MacFilterWrite | RouterFeature.Restart |
        RouterFeature.WanRedial | RouterFeature.PortForwarding | RouterFeature.DhcpReservation |
        RouterFeature.ScheduledReboot | RouterFeature.WifiWrite | RouterFeature.LanWrite |
        RouterFeature.Qos | RouterFeature.Pause | RouterFeature.Wps;

    // ------------------------------------------------------------------ 讀取

    public async Task<RouterSnapshot> LoadAsync(RouterConfig config, CancellationToken ct = default)
    {
        var ubus = new OpenWrtUbus(config);

        // 這八個查詢彼此獨立，並行送出可以把一次完整讀取的延遲從 8 個往返降到 1 個。
        var boardTask = ubus.CallAsync("system", "board", null, ct);
        var dumpTask = ubus.CallAsync("network.interface", "dump", null, ct);
        var dhcpTask = UciGetAsync(ubus, "dhcp", ct);
        var firewallTask = UciGetAsync(ubus, "firewall", ct);
        var devicesTask = ubus.CallAsync("luci-rpc", "getNetworkDevices", null, ct);
        var wdevTask = ubus.CallAsync("luci-rpc", "getWirelessDevices", null, ct);
        var hostsTask = ubus.CallAsync("luci-rpc", "getHostHints", null, ct);
        var leasesTask = ubus.CallAsync("luci-rpc", "getDHCPLeases", null, ct);
        await Task.WhenAll(boardTask, dumpTask, dhcpTask, firewallTask,
            devicesTask, wdevTask, hostsTask, leasesTask);

        var board = await boardTask as JsonObject;
        var dump = await dumpTask as JsonObject;
        var interfaces = dump?["interface"] as JsonArray ?? new JsonArray();
        var dhcp = await dhcpTask;
        var firewall = await firewallTask;
        var devices = await devicesTask as JsonObject;
        var wdev = await wdevTask as JsonObject;
        var hosts = await hostsTask as JsonObject;
        var leases = await leasesTask as JsonObject;

        var lan = FindInterface(interfaces, "lan");
        var wan = FindInterface(interfaces, "wan");
        var lanIp = FirstAddress(lan);
        var lanPrefix = PrefixOf(lan);
        var wanUp = Bool(wan?["up"]);
        var wanIp = FirstAddress(wan);
        var radios = BuildRadios(wdev, out var wifi2g, out var wifi5g);
        var blocked = ReadBlocked(firewall);

        var gateway = "";
        if (wan?["route"] is JsonArray routes)
        {
            var def = routes.OfType<JsonObject>().FirstOrDefault(
                r => Str(r["target"]) is "0.0.0.0" or "default" or "0.0.0.0/0" or "::/0");
            gateway = Str(def?["nexthop"]);
        }
        var dns = string.Join(", ", (wan?["dns-server"] as JsonArray ?? new JsonArray())
            .Select(n => Str(n)).Where(s => s.Length > 0));

        var dhcpOn = false;
        if (dhcp["lan"] is JsonObject lanDhcp)
        {
            dhcpOn = Str(lanDhcp["ignore"]) != "1" &&
                     !Str(lanDhcp["dhcpv4"]).Equals("disabled", StringComparison.OrdinalIgnoreCase);
        }

        var lanDev = devices?["br-lan"] as JsonObject ?? devices?[Str(lan?["l3_device"])] as JsonObject;

        var traffic = new List<TrafficStat>
        {
            TrafficOf("WAN", devices?["wan"] as JsonObject),
            TrafficOf("LAN", lanDev),
        };
        if (wifi2g.Length > 0) traffic.Add(TrafficOf("WLAN2.4G", devices?[wifi2g] as JsonObject, wifi: true));
        if (wifi5g.Length > 0) traffic.Add(TrafficOf("WLAN5G", devices?[wifi5g] as JsonObject, wifi: true));

        // vendor class 要在建清單前就讀：ARP 的 STALE 項目會讓「已離開 Wi-Fi 的手機」
        // 看起來像有線，得靠它（Android 一定是無線）先判成離線。
        var vendors = await ReadDhcpVendorsAsync(ubus, ct);
        var clients = await BuildClientsAsync(
            ubus, devices, hosts, leases, dhcp, wdev, lanIp, lanPrefix, config.Id, vendors, ct);

        // 裝置類型（手機／電腦／電視…）沿用既有的辨識快取：DHCP vendor class、主機名、
        // TTL、常見服務埠，依 MAC 快取，只有新裝置才會實際探測。
        try
        {
            var hints = await DeviceHints.HintsForAsync(clients, ct,
                vendors.ToDictionary(kv => kv.Key, kv => kv.Value.Vendor, StringComparer.OrdinalIgnoreCase));
            if (hints.Count > 0)
            {
                clients = clients.Select(c =>
                {
                    if (!hints.TryGetValue(c.Mac.ToLowerInvariant(), out var h)) return c;
                    return c with { Alias = h.Alias, Type = h.Type, Os = h.Os, Sure = h.Sure };
                }).ToList();
            }

            // vendor class 不需要探測，也不必等快取過期，而且一定蓋過快取：
            // 快取可能是還沒收到 vendor class 時寫的空白結果（要留 7 天）。
            if (vendors.Count > 0)
            {
                clients = clients.Select(c =>
                {
                    if (!vendors.TryGetValue(c.Mac.ToLowerInvariant(), out var vendor)) return c;
                    var vh = DeviceHints.VendorHint(vendor.Vendor, c.Alias);
                    if (vh.Os.Length == 0 && vh.Type.Length == 0) return c;
                    return c with
                    {
                        Type = vh.Type.Length > 0 ? vh.Type : c.Type,
                        Os = vh.Os.Length > 0 ? vh.Os : c.Os,
                        Sure = true,
                    };
                }).ToList();
            }
        }
        catch
        {
            // 型別辨識失敗不影響裝置清單。
        }

        var selfIp = LocalIp(lanIp);
        foreach (var client in clients)
        {
            if (!string.IsNullOrWhiteSpace(selfIp) && client.Ip == selfIp)
            {
                selfIp = client.Ip;
                break;
            }
        }

        var firstRadio = radios.FirstOrDefault();
        var info = new RouterInfo
        {
            WanIp = wanUp ? wanIp : "",
            WanState = wanUp ? "CONNECTED" : "DISCONNECTED",
            WanType = ProtoText(Str(wan?["proto"])),
            Gateway = gateway,
            Dns = dns,
            HostName = Str(board?["hostname"]),
            LanIp = lanIp,
            Mask = MaskFromPrefix(PrefixOf(lan)),
            Dhcp = dhcpOn,
            RouterMac = Str(lanDev?["mac"]),
            Ssid = firstRadio?.Ssid ?? "",
            WifiMode = firstRadio?.Mode ?? "",
            Channel = firstRadio?.Channel ?? "",
            TxPower = firstRadio?.TxPower ?? "",
            Radios = radios,
            LanRx = Long((lanDev?["stats"] as JsonObject)?["rx_bytes"]),
            LanTx = Long((lanDev?["stats"] as JsonObject)?["tx_bytes"]),
            WlanRx = traffic.Where(t => t.Interface.StartsWith("WLAN", StringComparison.OrdinalIgnoreCase)).Sum(t => t.Received),
            WlanTx = traffic.Where(t => t.Interface.StartsWith("WLAN", StringComparison.OrdinalIgnoreCase)).Sum(t => t.Sent),
            Clients = clients,
            FilterEnabled = blocked.Count > 0,
            AllowList = false,
            MacFilters = blocked,
            FilterWarning = DangerousFilterWarning(firewall),
            SelfIp = selfIp,
            Traffic = traffic,
        };

        return new RouterSnapshot(info, traffic, DateTimeOffset.Now);
    }

    /// <summary>
    /// 找出「已啟用、dest=wan、目標是封鎖，但 src_mac 是空的」規則。
    /// fw4 對空白的 src_mac 不是「不成立」，而是把整個 MAC 條件省略：
    /// 規則會變成封鎖所有 TCP/UDP 到 WAN（dest=wan 時連路由器的 DNS 也斷，
    /// 內網 ping 卻還通），2026-12-06 的全網斷線就是這個樣子。
    /// </summary>
    private static string DangerousFilterWarning(JsonObject firewall)
    {
        foreach (var pair in firewall)
        {
            if (pair.Value is not JsonObject section) continue;
            if (!Str(section[".type"]).Equals("rule", StringComparison.OrdinalIgnoreCase)) continue;
            if (Str(section["enabled"]) == "0") continue;
            var target = Str(section["target"]).ToUpperInvariant();
            if (target is not ("REJECT" or "DROP")) continue;
            if (!Str(section["dest"]).Equals("wan", StringComparison.OrdinalIgnoreCase)) continue;
            if (MacText(section["src_mac"]).Trim().Length > 0) continue;

            var name = Str(section["name"]);
            if (name.Length == 0) name = Str(section[".name"]);
            return "規則「" + name + "」沒有指定 MAC，等於封鎖所有裝置（連 DNS 都會被擋）。請補上 MAC 或停用這條規則。";
        }

        return "";
    }

    public async Task<IReadOnlyList<TrafficStat>> ReadTrafficAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        var ubus = new OpenWrtUbus(config);
        var devicesTask = ubus.CallAsync("luci-rpc", "getNetworkDevices", null, ct);
        var wdevTask = ubus.CallAsync("luci-rpc", "getWirelessDevices", null, ct);
        await Task.WhenAll(devicesTask, wdevTask);
        var devices = await devicesTask as JsonObject;
        var wdev = await wdevTask as JsonObject;
        BuildRadios(wdev, out var wifi2g, out var wifi5g);

        var stats = new List<TrafficStat>
        {
            TrafficOf("WAN", devices?["wan"] as JsonObject),
            TrafficOf("LAN", devices?["br-lan"] as JsonObject),
        };
        if (wifi2g.Length > 0) stats.Add(TrafficOf("WLAN2.4G", devices?[wifi2g] as JsonObject, wifi: true));
        if (wifi5g.Length > 0) stats.Add(TrafficOf("WLAN5G", devices?[wifi5g] as JsonObject, wifi: true));
        return stats;
    }

    // ------------------------------------------------------------------ 封鎖名單

    public async Task<IReadOnlyList<string>> ReadBlocklistAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        var ubus = new OpenWrtUbus(config);
        var firewall = await UciGetAsync(ubus, "firewall", ct);
        return ReadBlocked(firewall);
    }

    public async Task<string?> WriteBlocklistAsync(
        RouterConfig config, IReadOnlyList<string> macs, CancellationToken ct = default)
    {
        // 逐筆驗證原始輸入：不合法的 MAC 要明確報錯，
        // 不能讓 NormalizeMac 把它變成空字串後靜靜消失（那會讓呼叫端以為成功、
        // 卻把清單裡的其他裝置解鎖）。
        var list = new List<string>();
        foreach (var raw in macs)
        {
            var text = (raw ?? "").Trim();
            if (text.Length == 0) continue;
            var mac = NormalizeMac(text);
            if (!IsMacAddress(mac))
                return "MAC 位址格式不正確，已取消寫入：" + text;
            list.Add(mac);
        }
        list = list.Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(m => m, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // 上面的驗證一定要在第一次 uci 寫入之前完成：uci 的修改是先進 staging，
        // 即使中途 return，之後任何一次 uci commit firewall（暫停、埠轉發）都會把半套變更一起帶進去。
        try
        {
            var ubus = new OpenWrtUbus(config);
            var firewall = await UciGetAsync(ubus, "firewall", ct);
            var wanted = list.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var changed = false;
            // 這次寫入前就已經在封鎖名單裡的 MAC；用來決定哪些裝置需要真的被踢下線。
            var before = new HashSet<string>(ReadBlocked(firewall), StringComparer.OrdinalIgnoreCase);

            // 先把清單裡已有的 MAC 從「別人的」規則（例如手動加的 block-camera）拿掉或整條刪掉，
            // 讓畫面按下的解除封鎖真的生效；不在畫面上的 MAC 會原封不動留著。
            foreach (var foreign in BlockSections(firewall)
                         .Where(s => !Str(s["name"]).Equals(BlockSection, StringComparison.OrdinalIgnoreCase))
                         .ToList())
            {
                var owned = MacsOf(foreign);
                var keep = owned.Where(wanted.Contains).ToList();
                if (keep.Count == 0)
                {
                    await ubus.CallAsync("uci", "delete", Args(
                        ("config", "firewall"), ("section", Str(foreign[".name"]))), ct);
                    changed = true;
                }
                else if (keep.Count != owned.Count)
                {
                    var patch = new Dictionary<string, object?> { ["src_mac"] = string.Join(" ", keep) };
                    // 沒有 src 的規則會被 fw4 放進 output_wan（路由器自己發出的流量），
                    // 對內網轉發完全不生效。既然要保留這條規則，就順手補上 src。
                    if (Str(foreign["src"]).Length == 0) patch["src"] = "lan";
                    await ubus.CallAsync("uci", "set", Args(
                        ("config", "firewall"), ("section", Str(foreign[".name"])), ("values", patch)), ct);
                    changed = true;
                }
            }

            // 其餘的 MAC 放進本程式自己維護的 likej_blocklist 規則。
            var after = await UciGetAsync(ubus, "firewall", ct);
            var covered = BlockSections(after)
                .Where(s => !Str(s["name"]).Equals(BlockSection, StringComparison.OrdinalIgnoreCase))
                .ToList();
            var rest = list.Where(m => !covered.Any(s => ContainsMac(s, m))).ToList();
            var section = FindSection(after, BlockSection, "rule");

            if (rest.Count == 0)
            {
                if (section is not null)
                {
                    await ubus.CallAsync("uci", "delete", Args(
                        ("config", "firewall"), ("section", Str(section[".name"]))), ct);
                    changed = true;
                }
            }
            else
            {
                var values = new Dictionary<string, object?>
                {
                    ["name"] = BlockSection,
                    ["src_mac"] = string.Join(" ", rest),
                    // src 一定要寫：少了它 fw4 會把規則放進 output_wan（路由器自己發出的流量），
                    // 內網→WAN 的轉發根本不會經過，封鎖形同無效（實測 counter 永遠 0）。
                    ["src"] = "lan",
                    ["dest"] = "wan",
                    ["target"] = "REJECT",
                    ["proto"] = "all",
                    ["enabled"] = "1",
                };

                if (section is null)
                {
                    await ubus.CallAsync("uci", "add", Args(
                        ("config", "firewall"), ("type", "rule"), ("name", BlockSection), ("values", values)), ct);
                }
                else
                {
                    await ubus.CallAsync("uci", "set", Args(
                        ("config", "firewall"), ("section", Str(section[".name"])), ("values", values)), ct);
                }
                changed = true;
            }

            if (changed)
            {
                await CommitAsync(ubus, "firewall", ct);
                await ReloadAsync(ubus, "firewall", "reload", ct);
            }

            // 已經連上 Wi-Fi 的裝置立刻踢掉，讓使用者馬上看到效果。
            // 只踢「這次新封鎖」的：原本就封鎖的再踢一次只會讓它重連、白斷一次線；
            // 解除封鎖的不必踢（fw4 規則拿掉後流量就通了）。
            var toKick = list.Where(m => !before.Contains(m)).ToList();
            var wdev = await ubus.CallAsync("luci-rpc", "getWirelessDevices", null, ct) as JsonObject;
            BuildRadios(wdev, out var wifi2g, out var wifi5g);
            foreach (var device in new[] { wifi2g, wifi5g })
            {
                if (device.Length == 0) continue;
                foreach (var mac in toKick)
                {
                    try
                    {
                        await ubus.CallAsync("hostapd." + device, "del_client", Args(
                            ("addr", mac), ("deauth", true), ("reason", 5), ("ban_time", 0)), ct);
                    }
                    catch
                    {
                        // 不在線上的裝置踢不到是正常的。
                    }
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            return "封鎖清單套用失敗：" + ex.Message;
        }
    }

    // ------------------------------------------------------------------ 埠轉發

    public async Task<IReadOnlyList<PortRule>> LoadPortRulesAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        var ubus = new OpenWrtUbus(config);
        var firewall = await UciGetAsync(ubus, "firewall", ct);
        var rules = new List<PortRule>();
        foreach (var pair in firewall)
        {
            if (pair.Value is not JsonObject section) continue;
            if (!Str(section[".type"]).Equals("redirect", StringComparison.OrdinalIgnoreCase)) continue;
            rules.Add(new PortRule(
                Enabled: Str(section["enabled"]) != "0",
                Description: Str(section["name"]),
                Protocol: ProtocolText(Str(section["proto"])),
                LocalIp: Str(section["dest_ip"]),
                ExternalPort: Int(section["src_dport"]),
                InternalPort: Int(section["dest_port"])));
        }
        return rules;
    }

    public async Task<string?> AddPortRuleAsync(
        RouterConfig config,
        string description,
        string protocol,
        int externalPort,
        int internalPort,
        string localIp,
        CancellationToken ct = default)
    {
        if (externalPort is < 1 or > 65535 || internalPort is < 1 or > 65535)
            return "連接埠必須介於 1 到 65535。";
        if (string.IsNullOrWhiteSpace(localIp) || !IPAddress.TryParse(localIp.Trim(), out _))
            return "請輸入有效的內部 IP。";

        try
        {
            var ubus = new OpenWrtUbus(config);
            var values = new Dictionary<string, object?>
            {
                ["name"] = string.IsNullOrWhiteSpace(description) ? "likej-" + externalPort : description.Trim(),
                ["target"] = "DNAT",
                ["src"] = "wan",
                ["src_dport"] = externalPort.ToString(),
                ["dest"] = "lan",
                ["dest_ip"] = localIp.Trim(),
                ["dest_port"] = internalPort.ToString(),
                ["proto"] = ProtocolUci(protocol),
            };
            await ubus.CallAsync("uci", "add", Args(
                ("config", "firewall"), ("type", "redirect"), ("values", values)), ct);
            await CommitAsync(ubus, "firewall", ct);
            await ReloadAsync(ubus, "firewall", "reload", ct);
            return null;
        }
        catch (Exception ex)
        {
            return "新增埠轉發失敗：" + ex.Message;
        }
    }

    public async Task<string?> DeletePortRuleAsync(
        RouterConfig config, PortRule rule, CancellationToken ct = default)
    {
        try
        {
            var ubus = new OpenWrtUbus(config);
            var firewall = await UciGetAsync(ubus, "firewall", ct);
            JsonObject? target = null;
            foreach (var pair in firewall)
            {
                if (pair.Value is not JsonObject section) continue;
                if (!Str(section[".type"]).Equals("redirect", StringComparison.OrdinalIgnoreCase)) continue;
                if (Int(section["src_dport"]) != rule.ExternalPort) continue;
                if (Int(section["dest_port"]) != rule.InternalPort) continue;
                if (!Str(section["dest_ip"]).Equals(rule.LocalIp, StringComparison.OrdinalIgnoreCase)) continue;
                target = section;
                break;
            }
            if (target is null) return "找不到這筆埠轉發規則。";

            await ubus.CallAsync("uci", "delete", Args(
                ("config", "firewall"), ("section", Str(target[".name"]))), ct);
            await CommitAsync(ubus, "firewall", ct);
            await ReloadAsync(ubus, "firewall", "reload", ct);
            return null;
        }
        catch (Exception ex)
        {
            return "刪除埠轉發失敗：" + ex.Message;
        }
    }

    // ------------------------------------------------------------------ DHCP 保留

    public async Task<IReadOnlyList<DhcpClient>> LoadDhcpClientsAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        var ubus = new OpenWrtUbus(config);
        var dhcp = await UciGetAsync(ubus, "dhcp", ct);
        var hosts = await ubus.CallAsync("luci-rpc", "getHostHints", null, ct) as JsonObject;
        var leases = await ubus.CallAsync("luci-rpc", "getDHCPLeases", null, ct) as JsonObject;

        var map = new Dictionary<string, DhcpClient>(StringComparer.OrdinalIgnoreCase);

        foreach (var pair in dhcp)
        {
            if (pair.Value is not JsonObject section) continue;
            if (!Str(section[".type"]).Equals("host", StringComparison.OrdinalIgnoreCase)) continue;
            var mac = NormalizeMac(Str(section["mac"]));
            if (mac.Length == 0) continue;
            var ip = Str(section["ip"]);
            var name = Str(section["name"]);
            map[mac] = new DhcpClient(mac, ip, "OFFLINE", name, name, ip);
        }

        if (leases?["dhcp_leases"] is JsonArray rows)
        {
            foreach (var row in rows.OfType<JsonObject>())
            {
                var mac = NormalizeMac(Str(row["macaddr"]));
                if (mac.Length == 0) continue;
                var ip = Str(row["ipaddr"]);
                var name = CleanName(Str(row["hostname"]));
                map.TryGetValue(mac, out var existing);
                map[mac] = new DhcpClient(
                    mac, ip, "DHCP", name,
                    existing is null ? "" : existing.NickName,
                    existing is null ? "" : existing.ReservedIp);
            }
        }

        if (hosts is not null)
        {
            foreach (var pair in hosts)
            {
                var mac = NormalizeMac(pair.Key);
                if (mac.Length == 0) continue;
                var hint = pair.Value as JsonObject;
                var name = CleanName(Str(hint?["name"]));
                var ip = (hint?["ipaddrs"] as JsonArray)?
                    .Select(n => Str(n)).FirstOrDefault(s => s.Length > 0) ?? "";

                if (map.TryGetValue(mac, out var existing))
                {
                    var fixedName = string.IsNullOrWhiteSpace(existing.DeviceName) ? name : existing.DeviceName;
                    var fixedIp = string.IsNullOrWhiteSpace(existing.Ip) ? ip : existing.Ip;
                    map[mac] = existing with { DeviceName = fixedName, Ip = fixedIp };
                }
                else
                {
                    map[mac] = new DhcpClient(mac, ip, "HINT", name, "", "");
                }
            }
        }

        return map.Values
            .OrderByDescending(c => c.Online)
            .ThenBy(c => c.Mac, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<string?> SetReservationAsync(
        RouterConfig config, string mac, string ip, string name, CancellationToken ct = default)
    {
        mac = NormalizeMac(mac);
        if (mac.Length == 0) return "MAC 位址格式不正確。";
        var cleanIp = (ip ?? "").Trim();
        if (!IPAddress.TryParse(cleanIp, out _)) return "請輸入有效的 IP。";

        try
        {
            var ubus = new OpenWrtUbus(config);
            var dhcp = await UciGetAsync(ubus, "dhcp", ct);
            var section = FindHostSection(dhcp, mac);
            var values = new Dictionary<string, object?>
            {
                ["mac"] = mac,
                ["ip"] = cleanIp,
            };
            if (!string.IsNullOrWhiteSpace(name))
            {
                // dnsmasq 的 dhcp-host 名稱只能含英數與減號；含空白或中文會讓
                // dnsmasq 直接啟動失敗（整個 LAN 都拿不到 IP）。
                var safe = SanitizeHostName(name);
                if (safe.Length == 0)
                    return "名稱需包含英文字母或數字（路由器的主機名稱不支援中文或符號）。";
                values["name"] = safe;
            }

            if (section is null)
            {
                await ubus.CallAsync("uci", "add", Args(
                    ("config", "dhcp"), ("type", "host"), ("values", values)), ct);
            }
            else
            {
                await ubus.CallAsync("uci", "set", Args(
                    ("config", "dhcp"), ("section", Str(section[".name"])), ("values", values)), ct);
            }

            await CommitAsync(ubus, "dhcp", ct);
            await ReloadAsync(ubus, "dnsmasq", "restart", ct);
            if (!await DnsmasqAliveAsync(ubus, ct))
                return "固定 IP 已寫入，但 dnsmasq 沒有啟動成功；請重新啟動路由器或檢查 dhcp 設定。";
            return null;
        }
        catch (Exception ex)
        {
            return "設定固定 IP 失敗：" + ex.Message;
        }
    }

    public async Task<string?> ClearReservationAsync(
        RouterConfig config, string mac, string name, CancellationToken ct = default)
    {
        mac = NormalizeMac(mac);
        if (mac.Length == 0) return "MAC 位址格式不正確。";

        try
        {
            var ubus = new OpenWrtUbus(config);
            var dhcp = await UciGetAsync(ubus, "dhcp", ct);
            var section = FindHostSection(dhcp, mac);
            if (section is null) return null;

            await ubus.CallAsync("uci", "delete", Args(
                ("config", "dhcp"), ("section", Str(section[".name"]))), ct);
            await CommitAsync(ubus, "dhcp", ct);
            await ReloadAsync(ubus, "dnsmasq", "restart", ct);
            return null;
        }
        catch (Exception ex)
        {
            return "取消固定 IP 失敗：" + ex.Message;
        }
    }

    public async Task<string?> RenameClientAsync(
        RouterConfig config, string mac, string name, CancellationToken ct = default)
    {
        mac = NormalizeMac(mac);
        if (mac.Length == 0) return "MAC 位址格式不正確。";

        // 清空名稱：把 dhcp host 的 name 選項刪掉；如果這筆 host 只是為了名稱
        // 而建立、沒有固定 IP，就整筆刪除，讓畫面回到裝置自己的主機名。
        if (string.IsNullOrWhiteSpace(name))
        {
            try
            {
                var ubus = new OpenWrtUbus(config);
                var dhcp = await UciGetAsync(ubus, "dhcp", ct);
                var section = FindHostSection(dhcp, mac);
                if (section is null) return null;

                var sectionName = Str(section[".name"]);
                if (string.IsNullOrWhiteSpace(Str(section["ip"])))
                {
                    await ubus.CallAsync("uci", "delete", Args(
                        ("config", "dhcp"), ("section", sectionName)), ct);
                }
                else
                {
                    await ubus.CallAsync("uci", "delete", Args(
                        ("config", "dhcp"), ("section", sectionName),
                        ("option", "name")), ct);
                }

                await CommitAsync(ubus, "dhcp", ct);
                await ReloadAsync(ubus, "dnsmasq", "restart", ct);
                if (!await DnsmasqAliveAsync(ubus, ct))
                    return "已清除名稱，但 dnsmasq 沒有啟動成功；請重新啟動路由器或檢查 dhcp 設定。";
                return null;
            }
            catch (Exception ex)
            {
                return "清除名稱失敗：" + ex.Message;
            }
        }

        var safeName = SanitizeHostName(name);
        if (safeName.Length == 0)
            return "名稱需包含英文字母或數字（路由器的主機名稱不支援中文或符號）。";

        try
        {
            var ubus = new OpenWrtUbus(config);
            var dhcp = await UciGetAsync(ubus, "dhcp", ct);
            var section = FindHostSection(dhcp, mac);
            var values = new Dictionary<string, object?>
            {
                ["mac"] = mac,
                ["name"] = safeName,
            };
            if (section is null)
            {
                await ubus.CallAsync("uci", "add", Args(
                    ("config", "dhcp"), ("type", "host"), ("values", values)), ct);
            }
            else
            {
                await ubus.CallAsync("uci", "set", Args(
                    ("config", "dhcp"), ("section", Str(section[".name"])), ("values", values)), ct);
            }
            await CommitAsync(ubus, "dhcp", ct);
            await ReloadAsync(ubus, "dnsmasq", "restart", ct);
            if (!await DnsmasqAliveAsync(ubus, ct))
            {
                // 名稱雖然已合法化，但保險起見把它移掉，避免整網 DHCP 掛掉。
                var restore = await UciGetAsync(ubus, "dhcp", ct);
                var broken = FindHostSection(restore, mac);
                if (broken is not null)
                {
                    var sectionName = Str(broken[".name"]);
                    if (string.IsNullOrWhiteSpace(Str(broken["ip"])))
                    {
                        await ubus.CallAsync("uci", "delete", Args(
                            ("config", "dhcp"), ("section", sectionName)), ct);
                    }
                    else
                    {
                        await ubus.CallAsync("uci", "delete", Args(
                            ("config", "dhcp"), ("section", sectionName),
                            ("option", "name")), ct);
                    }
                    await CommitAsync(ubus, "dhcp", ct);
                    await ReloadAsync(ubus, "dnsmasq", "restart", ct);
                }
                return "名稱無法套用（dnsmasq 拒絕），已還原原設定。";
            }
            return null;
        }
        catch (Exception ex)
        {
            return "修改名稱失敗：" + ex.Message;
        }
    }

    // ------------------------------------------------------------------ syslog

    public async Task<SyslogSettings> LoadSyslogAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        var ubus = new OpenWrtUbus(config);
        var system = await UciGetAsync(ubus, "system", ct);
        var section = FindType(system, "system");
        var ip = Str(section?["log_ip"]);
        var enabled = Str(section?["log_remote"]) == "1" && ip.Length > 0;
        return new SyslogSettings(enabled, ip);
    }

    public async Task<string?> SetSyslogAsync(
        RouterConfig config, string ip, CancellationToken ct = default)
    {
        try
        {
            var ubus = new OpenWrtUbus(config);
            var system = await UciGetAsync(ubus, "system", ct);
            var section = FindType(system, "system");
            if (section is null) return "找不到系統設定。";

            Dictionary<string, object?> values = string.IsNullOrWhiteSpace(ip)
                ? new Dictionary<string, object?> { ["log_remote"] = "0" }
                : new Dictionary<string, object?>
                {
                    ["log_ip"] = ip.Trim(),
                    ["log_remote"] = "1",
                    ["log_port"] = "514",
                    ["log_proto"] = "udp",
                };

            await ubus.CallAsync("uci", "set", Args(
                ("config", "system"), ("section", Str(section[".name"])), ("values", values)), ct);
            await CommitAsync(ubus, "system", ct);
            await ReloadAsync(ubus, "log", "restart", ct);
            return null;
        }
        catch (Exception ex)
        {
            return "設定 syslog 失敗：" + ex.Message;
        }
    }

    // ------------------------------------------------------------------ 系統狀態（唯讀）

    public async Task<RouterStatus?> LoadStatusAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            var ubus = new OpenWrtUbus(config);
            var boardTask = ubus.CallAsync("system", "board", null, ct);
            var infoTask = ubus.CallAsync("system", "info", null, ct);
            await Task.WhenAll(boardTask, infoTask);

            var board = await boardTask as JsonObject;
            var info = await infoTask as JsonObject;

            var release = board?["release"] as JsonObject;
            var version = release is null
                ? Str(board?["kernel"])
                : Str(release["distribution"]) + " " + Str(release["version"]);

            // system info 的 load 是「最近 1／5／15 分鐘的平均負載 × 65536」。
            var load = info?["load"] as JsonArray;
            double Load(int index) =>
                load is not null && index < load.Count ? Math.Max(0, Int(load[index]) / 65536.0) : 0;

            var memory = info?["memory"] as JsonObject;
            var root = info?["root"] as JsonObject;

            return new RouterStatus(
                Version: version.Trim(),
                UptimeSeconds: Long(info?["uptime"]),
                Load1: Load(0),
                Load5: Load(1),
                Load15: Load(2),
                MemoryTotal: Long(memory?["total"]),
                MemoryAvailable: Long(memory?["available"]),
                StorageTotal: Long(root?["total"]) * 1024,
                StorageFree: Long(root?["avail"]) * 1024);
        }
        catch
        {
            // 讀不到就當作不支援，不要讓整張總覽因此失敗。
            return null;
        }
    }

    // ------------------------------------------------------------------ 網站過濾（未支援）

    public Task<IReadOnlyList<string>> LoadWebFilterAsync(
        RouterConfig config, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());

    public Task<string?> ApplyWebFilterAsync(
        RouterConfig config, IReadOnlyList<string> urls, CancellationToken ct = default) =>
        Task.FromResult<string?>("OpenWrt 版本尚未支援網站過濾。");

    public Task<string?> DisableWebFilterAsync(RouterConfig config, CancellationToken ct = default) =>
        Task.FromResult<string?>("OpenWrt 版本尚未支援網站過濾。");

    // ------------------------------------------------------------------ 定時重啟（cron）

    public async Task<RebootScheduleAdmin.State> LoadRebootScheduleAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            var ubus = new OpenWrtUbus(config);
            var lines = (await ReadCrontabAsync(ubus, ct)).Replace("\r", "").Split('\n').ToList();
            var index = lines.FindIndex(l => l.Trim() == RebootMarker);
            if (index < 0 || index + 1 >= lines.Count)
                return new RebootScheduleAdmin.State(false, 0, 0, 0);

            var fields = lines[index + 1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length < 2 ||
                !int.TryParse(fields[0], out var minute) ||
                !int.TryParse(fields[1], out var hour))
                return new RebootScheduleAdmin.State(false, 0, 0, 0);

            var day = 0;
            if (fields.Length >= 3 && fields[2] != "*" && int.TryParse(fields[2], out var parsed)) day = parsed;
            return new RebootScheduleAdmin.State(true, day, hour, minute);
        }
        catch
        {
            return new RebootScheduleAdmin.State(false, 0, 0, 0);
        }
    }

    public async Task<string?> SetRebootScheduleAsync(
        RouterConfig config, int day, int hour, int minute, CancellationToken ct = default)
    {
        if (day is < 0 or > 7) return "請選擇重啟的頻率。";
        if (hour is < 0 or > 23 || minute is < 0 or > 59) return "時間格式不正確。";

        try
        {
            var ubus = new OpenWrtUbus(config);
            var lines = StripReboot(await ReadCrontabAsync(ubus, ct));
            var dayField = day == 0 ? "*" : day.ToString();
            lines.Add(RebootMarker);
            lines.Add(minute + " " + hour + " " + dayField + " * * /sbin/reboot");
            await WriteCrontabAsync(ubus, string.Join("\n", lines) + "\n", ct);
            return null;
        }
        catch (Exception ex)
        {
            return "設定定時重啟失敗：" + ex.Message;
        }
    }

    public async Task<string?> ClearRebootScheduleAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            var ubus = new OpenWrtUbus(config);
            var lines = StripReboot(await ReadCrontabAsync(ubus, ct));
            await WriteCrontabAsync(ubus, string.Join("\n", lines) + "\n", ct);
            return null;
        }
        catch (Exception ex)
        {
            return "取消定時重啟失敗：" + ex.Message;
        }
    }

    // ------------------------------------------------------------------ 重開／重撥／等待

    public async Task<IWpsPairingSession?> StartWpsPbcAsync(
        RouterConfig config, CancellationToken ct = default) =>
        await OpenWrtWps.StartPbcAsync(config, ct);

    public async Task RestartAsync(RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            await new OpenWrtUbus(config).CallAsync("system", "reboot", null, ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            // 路由器已開始重開，HTTP 連線中斷是正常的。
        }
    }

    public async Task RedialWanAsync(
        RouterConfig config, Action<string>? report = null, CancellationToken ct = default)
    {
        report?.Invoke("正在重新啟動網路服務（PPPoE 重撥）…");
        var ubus = new OpenWrtUbus(config);
        try
        {
            await ubus.CallAsync("rc", "init", Args(("name", "network"), ("action", "restart")), ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            // 介面重啟時 HTTP 連線會中斷，這是正常的。
        }
    }

    public async Task<bool> WaitUntilWanUpAsync(
        RouterConfig config,
        TimeSpan timeout,
        Action<string>? report = null,
        CancellationToken ct = default)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            try
            {
                var ubus = new OpenWrtUbus(config);
                var dump = await ubus.CallAsync("network.interface", "dump", null, ct) as JsonObject;
                var wan = FindInterface(dump?["interface"] as JsonArray ?? new JsonArray(), "wan");
                if (Bool(wan?["up"]) && FirstAddress(wan).Length > 0) return true;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                // 還在重撥。
            }

            report?.Invoke("等待 WAN 重新連線…");
            await Task.Delay(TimeSpan.FromSeconds(2), ct);
        }
        return false;
    }

    public async Task<bool> WaitUntilOnlineAsync(
        RouterConfig config,
        TimeSpan timeout,
        Action<string>? report = null,
        CancellationToken ct = default)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            try
            {
                var ubus = new OpenWrtUbus(config);
                await ubus.CallAsync("system", "board", null, ct);
                return true;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                // 還在重開。
            }

            report?.Invoke("等待路由器重新上線…");
            await Task.Delay(TimeSpan.FromSeconds(3), ct);
        }
        return false;
    }

    // ------------------------------------------------------------------ 裝置

    /// <summary>
    /// 目前真正在 ARP 表裡（Flags 0x2）的 MAC。LuCI 的 getHostHints 會把 DHCP 租約
    /// 也當成主機，手機關機後仍會回報；只有 ARP 的完整項目才代表裝置現在有回應。
    /// 讀不到時回 null，呼叫端就退回 hints 的判斷（不要因此把所有裝置畫成離線）。
    /// </summary>
    private static async Task<HashSet<string>?> ReadArpAsync(
        OpenWrtUbus ubus, string lanIp, int lanPrefix, CancellationToken ct)
    {
        try
        {
            // rpcd 的 file.read 對 /proc 一律拒絕（不是 ACL 問題），改用 exec：
            // ACL 內有 "/bin/cat /proc/net/arp":["exec"] 的完整指令白名單。
            var node = await ubus.CallAsync("file", "exec",
                new Dictionary<string, object?>
                {
                    ["command"] = "/bin/cat",
                    ["params"] = new[] { "/proc/net/arp" },
                }, ct);
            var text = Str(node?["stdout"]);
            if (text.Length == 0) return null;

            var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in text.Split('\n').Skip(1))
            {
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 4) continue;
                if (!parts[2].Equals("0x2", StringComparison.OrdinalIgnoreCase)) continue;
                // /proc/net/arp 的 Flags 0x2 只代表核心有這筆 ARP 快取（可能已是 STALE，
                // 或像 192.168.0.1 這種舊網段殘留）；不是 AX3000T LAN 網段的位址不能算在線。
                if (lanIp.Length > 0 && !InLanSubnet(parts[0], lanIp, lanPrefix)) continue;
                var mac = NormalizeMac(parts[3]);
                if (mac.Length == 0) continue;
                present.Add(mac);
            }
            return present;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// dnsmasq 記錄的 DHCP vendor class（option 60）。dnsmasq 在 ujail 裡執行，
    /// 只有 /var/run/dnsmasq 可寫，所以腳本把 TSV 寫在那裡：
    /// MAC<TAB>IP<TAB>主機名<TAB>vendor<TAB>option55。
    /// 同一 MAC 取最後一筆有 vendor 的；讀不到就回空字典，辨識退回埠／服務那條路。
    /// </summary>
    private static async Task<Dictionary<string, DhcpFingerprint>> ReadDhcpVendorsAsync(
        OpenWrtUbus ubus, CancellationToken ct)
    {
        var map = new Dictionary<string, DhcpFingerprint>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var node = await ubus.CallAsync("file", "exec",
                new Dictionary<string, object?>
                {
                    ["command"] = "/bin/cat",
                    ["params"] = new[] { "/var/run/dnsmasq/likej-dhcp-hints.tsv" },
                }, ct);
            if (Int(node?["code"] ?? 1) != 0) return map;
            foreach (var line in Str(node?["stdout"]).Split('\n'))
            {
                var parts = line.Split('\t');
                if (parts.Length < 4) continue;
                var mac = NormalizeMac(parts[0]);
                var vendor = parts[3].Trim();
                if (mac.Length == 0) continue;
                // 同一台可能有多筆（每次續租一筆）：優先用有 vendor 的那筆，
                // option 55 則保留最近一次非空的清單。
                var options = parts.Length > 4 ? parts[4].Trim() : "";
                if (vendor.Length == 0 && map.ContainsKey(mac)) continue;
                map[mac] = new DhcpFingerprint(
                    vendor.Length > 0 ? vendor : map.GetValueOrDefault(mac)?.Vendor ?? "",
                    options.Length > 0 ? options : map.GetValueOrDefault(mac)?.Options ?? "");
            }
        }
        catch
        {
            // 舊韌體或 ACL 沒開：沒有這份資料也能正常辨識
        }
        return map;
    }

    private sealed class ClientSeed
    {
        public string Mac { get; init; } = "";
        public string Ip { get; set; } = "";
        public string Name { get; set; } = "";
        public bool Wireless { get; set; }
        public bool Online { get; set; }
        public int Signal { get; set; }
        public double LinkIn { get; set; }
        public string ReservedIp { get; set; } = "";
        public string DhcpVendor { get; set; } = "";
        public string DhcpOptions { get; set; } = "";
        public string Ssid { get; set; } = "";
        public string Band { get; set; } = "";
        public string WifiGen { get; set; } = "";
    }

    private static async Task<List<RouterClient>> BuildClientsAsync(
        OpenWrtUbus ubus,
        JsonObject? devices,
        JsonObject? hosts,
        JsonObject? leases,
        JsonObject dhcp,
        JsonObject? wdev,
        string lanIp,
        int lanPrefix,
        string routerId,
        IReadOnlyDictionary<string, DhcpFingerprint> vendors,
        CancellationToken ct)
    {
        var seeds = new Dictionary<string, ClientSeed>(StringComparer.OrdinalIgnoreCase);
        var ownMacs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // getHostHints 會把 DHCP 租約也當成主機（手機關機後還在），
        // 真正「現在在線」要看 ARP 表：Flags 0x2 才是有回應的位址。
        var arp = await ReadArpAsync(ubus, lanIp, lanPrefix, ct);
        if (devices is not null)
        {
            foreach (var pair in devices)
            {
                var own = NormalizeMac(Str((pair.Value as JsonObject)?["mac"]));
                if (own.Length > 0) ownMacs.Add(own);
            }
        }

        ClientSeed Seed(string mac)
        {
            if (seeds.TryGetValue(mac, out var existing)) return existing;
            var seed = new ClientSeed { Mac = mac };
            seeds[mac] = seed;
            return seed;
        }

        // 靜態保留先建立，離線時也看得到。
        foreach (var pair in dhcp)
        {
            if (pair.Value is not JsonObject section) continue;
            if (!Str(section[".type"]).Equals("host", StringComparison.OrdinalIgnoreCase)) continue;
            var mac = NormalizeMac(Str(section["mac"]));
            if (mac.Length == 0) continue;
            var seed = Seed(mac);
            seed.ReservedIp = Str(section["ip"]);
            seed.Ip = seed.ReservedIp;
            seed.Name = Str(section["name"]);
        }

        if (hosts is not null)
        {
            foreach (var pair in hosts)
            {
                var mac = NormalizeMac(pair.Key);
                if (mac.Length == 0) continue;
                var hint = pair.Value as JsonObject;
                var ip = (hint?["ipaddrs"] as JsonArray)?
                    .Select(n => Str(n)).FirstOrDefault(s => s.Length > 0) ?? "";
                if (ip.Length == 0) continue; // 沒有 IP 的多半是路由器自己的介面
                // LuCI hints 會把舊 ARP 殘留（例如已拔除 D-Link 的 192.168.0.1）列進來；
                // 不在目前 LAN 網段的位址不該變成一台不存在的裝置。
                if (lanIp.Length > 0 && !InLanSubnet(ip, lanIp, lanPrefix)) continue;
                var seed = Seed(mac);
                if (string.IsNullOrWhiteSpace(seed.Name)) seed.Name = CleanName(Str(hint?["name"]));
                if (string.IsNullOrWhiteSpace(seed.Ip)) seed.Ip = ip;
                seed.Online = arp is null || arp.Contains(mac); // hints 含租約，要用 ARP 表過濾

            }
        }

        if (leases?["dhcp_leases"] is JsonArray rows)
        {
            foreach (var row in rows.OfType<JsonObject>())
            {
                var mac = NormalizeMac(Str(row["macaddr"]));
                if (mac.Length == 0) continue;
                var leaseIp = Str(row["ipaddr"]);
                if (lanIp.Length > 0 && leaseIp.Length > 0 &&
                    !InLanSubnet(leaseIp, lanIp, lanPrefix)) continue;
                var seed = Seed(mac);
                seed.Ip = leaseIp;
                // 租約只代表「這個位址配給過」，不代表裝置現在還在線：
                // 手機關機後租約仍會留 12 小時，標成上線會讓整份清單永遠全綠。
                if (string.IsNullOrWhiteSpace(seed.Name)) seed.Name = CleanName(Str(row["hostname"]));
            }
        }

        // 無線關聯清單：訊號與連線速率。
        // 同時記下這台是連到哪個 SSID／頻段：同一台裝置只會出現在其中一個介面的
        // 關聯清單，所以看到它的那個介面就是它現在的連線方式。
        var radios = BuildRadios(wdev, out var wifi2g, out var wifi5g);
        var ssidOf = radios
            .GroupBy(r => r.Band, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Ssid, StringComparer.OrdinalIgnoreCase);
        foreach (var device in new[] { wifi2g, wifi5g })
        {
            if (device.Length == 0) continue;
            JsonNode? node;
            try
            {
                node = await ubus.CallAsync("iwinfo", "assoclist",
                    new Dictionary<string, object?> { ["device"] = device }, ct);
            }
            catch
            {
                continue;
            }

            if (node?["results"] is not JsonArray stations) continue;
            foreach (var station in stations.OfType<JsonObject>())
            {
                var mac = NormalizeMac(Str(station["mac"]));
                if (mac.Length == 0) continue;
                var seed = Seed(mac);
                seed.Wireless = true;
                seed.Online = true;
                var band = device == wifi5g && wifi5g.Length > 0 ? "5G" : "2.4G";
                seed.Band = band;
                seed.Ssid = ssidOf.GetValueOrDefault(band) ?? "";
                var dbm = Int(station["signal"]);
                seed.Signal = Math.Clamp(2 * (dbm + 100), 0, 100);
                // iwinfo 的 thr 是 bits/sec；RouterClient.LinkIn 的單位是 Mbps。
                var bitrate = Long(station["thr"]);
                if (bitrate > 0) seed.LinkIn = bitrate / 1_000_000.0;
            }
        }

        // ARP 的 STALE 項目仍保留 Flags 0x2：手機被踢出 Wi-Fi 或休眠後，ARP 還沒過期，
        // 就會被判成「在線但不無線」→ 畫面顯示綠色「有線」。真正有線的電腦從不出現在
        // assoclist，所以「曾經連過 Wi-Fi」或「vendor class 是 Android」的裝置只要不在
        // 關聯清單裡，就當成離線；它自己連回來時下一次刷新就會恢復。
        foreach (var seed in seeds.Values)
        {
            if (!seed.Online || seed.Wireless) continue;
            var vendor = vendors.GetValueOrDefault(seed.Mac)?.Vendor ?? "";
            if (DeviceHistory.Of(seed.Mac, routerId)?.EverWireless == true ||
                vendor.Contains("android", StringComparison.OrdinalIgnoreCase))
                seed.Online = false;
        }

        // 無線裝置用 iw 的即時計數器；有線裝置退回 nlbwmon 的統計。
        var live = await ReadStationsAsync(ubus, new[] { wifi2g, wifi5g }, ct);
        var traffic = MergeTraffic(await ReadNlbwmonAsync(ubus, ct), live);

        var clients = seeds.Values
            .Where(s => !ownMacs.Contains(s.Mac))
            .OrderByDescending(s => s.Online)
            .ThenByDescending(s => s.Wireless)
            .ThenBy(s => s.Ip, StringComparer.OrdinalIgnoreCase)
            .Select(seed =>
            {
                vendors.TryGetValue(seed.Mac, out var fingerprint);
                seed.DhcpVendor = fingerprint?.Vendor ?? "";
                seed.DhcpOptions = fingerprint?.Options ?? "";
                traffic.TryGetValue(seed.Mac, out var bytes);
                if (live.TryGetValue(seed.Mac, out var stat))
                {
                    // iw 的即時值比 nlbwmon 新，訊號也可以順便補上。
                    if (stat.Signal < 0) seed.Signal = Math.Clamp(2 * (int)(stat.Signal + 100), 0, 100);
                    if (stat.TxRate > 0) seed.LinkIn = stat.TxRate;
                    if (seed.WifiGen.Length == 0) seed.WifiGen = stat.Gen;
                }
                return new RouterClient(
                    Name: seed.Name,
                    Mac: seed.Mac,
                    Ip: seed.Online ? seed.Ip : "",
                    Wireless: seed.Wireless,
                    Online: seed.Online,
                    LinkIn: seed.Online ? seed.LinkIn : 0,
                    LinkOut: 0,
                    Signal: seed.Online && seed.Wireless ? seed.Signal : 0,
                    LastIp: seed.Online ? "" : seed.Ip,
                    LastWireless: seed.Wireless ? true : null,
                    TrafficIn: bytes.Rx,
                    TrafficOut: bytes.Tx,
                    DhcpVendor: seed.DhcpVendor,
                    DhcpOptions: seed.DhcpOptions,
                    Ssid: seed.Ssid,
                    Band: seed.Band,
                    WifiGen: seed.WifiGen);
            })
            .ToList();

        // 上／離線歷史另外記（路由器不提供），離線時用來顯示上次 Wi-Fi／有線與時間。
        // 這裡只記錄、不改變 Online 的判定；Online 只採 ARP 表與 Wi-Fi 關聯清單。
        DeviceHistory.Observe(
            clients.ToDictionary(c => c.Mac.ToLowerInvariant(), c => c.Online),
            clients
                .Where(c => c.Ip.Length > 0 || c.LastIp.Length > 0)
                .GroupBy(c => c.Mac.ToLowerInvariant())
                .ToDictionary(g => g.Key, g => g.First().Ip.Length > 0 ? g.First().Ip : g.First().LastIp),
            routerId,
            clients
                .GroupBy(c => c.Mac.ToLowerInvariant())
                .ToDictionary(g => g.Key, g => g.First().Wireless),
            clients.ToDictionary(
                c => c.Mac.ToLowerInvariant(), c => c.Name, StringComparer.OrdinalIgnoreCase));

        var presences = clients.ToDictionary(
            c => c.Mac, c => DeviceHistory.Of(c.Mac, routerId), StringComparer.OrdinalIgnoreCase);

        // 隨機 MAC 是「每個 SSID 各一組」：手機從 5G 漫遊到 2.4G 時會用另一個位址重新
        // 連上，舊位址那一列就永遠停在「離線」，看起來像明明連著卻顯示斷線。
        // 名稱相同的在線 Wi-Fi 裝置存在時，把離線的舊位址收起來；舊列自己的租約名稱
        // 常已被路由器清掉，所以名稱先用歷史補。
        clients = clients.Select(c =>
        {
            if (c.Online || c.Name.Length > 0) return c;
            var last = presences[c.Mac]?.LastName ?? "";
            return last.Length > 0 ? c with { Name = last } : c;
        }).ToList();

        // 不同 MAC 就是不同台：不再用名稱把離線列收起來。名稱可能重複（兩支都叫
        // iPhone），任何「同名就合併」的規則都會把另一台真的離線的裝置藏掉；
        // 手機換隨機 MAC 時寧可多留一列舊的（顯示上次上線時間與 MAC），也不要猜錯。
        // 舊列會隨租約過期自然消失。

        return clients.Select(c =>
        {
            var presence = presences.GetValueOrDefault(c.Mac);
            return c with
            {
                LastIp = c.Ip.Length > 0 ? c.Ip : c.LastIp.Length > 0 ? c.LastIp : presence?.LastIp ?? "",
                LastOnline = presence?.LastOnline ?? 0,
                LastOffline = presence?.LastOffline ?? 0,
                // 在線但沒有無線站位不代表有線：手機重連、換頻段時 ARP 還在、
                // assoclist 還沒回來，以前這裡會寫成 false，之後一直顯示「有線」。
                LastWireless = c.Wireless ? true : presence?.LastWireless,
            };
        }).ToList();
    }

    private static async Task<Dictionary<string, (long Rx, long Tx)>> ReadNlbwmonAsync(
        OpenWrtUbus ubus, CancellationToken ct)
    {
        var map = new Dictionary<string, (long Rx, long Tx)>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var node = await ubus.CallAsync("file", "exec", new Dictionary<string, object?>
            {
                ["command"] = "/usr/libexec/nlbwmon-action",
                ["params"] = new[] { "download", "-f", "json", "-g", "mac" },
            }, ct);

            var stdout = Str(node?["stdout"]);
            if (stdout.Length == 0) return map;

            var doc = JsonNode.Parse(stdout) as JsonObject;
            var columns = (doc?["columns"] as JsonArray)?
                .Select(n => Str(n)).ToList() ?? new List<string>();
            if (doc?["data"] is not JsonArray rows) return map;

            var macIndex = columns.IndexOf("mac");
            var rxIndex = columns.IndexOf("rx_bytes");
            var txIndex = columns.IndexOf("tx_bytes");
            if (macIndex < 0 || rxIndex < 0 || txIndex < 0) return map;

            foreach (var row in rows.OfType<JsonArray>())
            {
                if (row.Count <= Math.Max(macIndex, Math.Max(rxIndex, txIndex))) continue;
                var mac = NormalizeMac(Str(row[macIndex]));
                if (mac.Length == 0) continue;
                map[mac] = (Long(row[rxIndex]), Long(row[txIndex]));
            }
        }
        catch
        {
            // nlbwmon 沒安裝或忙碌時，個別裝置流量留空。
        }
        return map;
    }

    /// <summary>單一無線裝置的即時統計（由 iw station dump 取得）。</summary>
    private readonly record struct StationStat(
        long RxBytes, long TxBytes, long Signal, double TxRate, double RxRate,
        string Gen);

    /// <summary>
    /// 個別裝置的即時累計流量。走 <c>iw dev &lt;phy&gt;-ap0 station dump</c>：這是核心
    /// 的即時計數器（不像 nlbwmon 要等 commit），而且在 AP 的觀點下 station 的
    /// tx bytes 就是裝置下載、rx bytes 就是裝置上傳。
    /// </summary>
    public async Task<IReadOnlyList<ClientTrafficStat>> ReadClientTrafficAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        var ubus = new OpenWrtUbus(config);
        // 介面名稱不寫死：一律從 getWirelessDevices 取得，改名或換韌體時才不會靜默失效。
        var live = await ReadStationsAsync(ubus, await WirelessIfnamesAsync(ubus, ct), ct);
        return live
            .Select(pair => new ClientTrafficStat(pair.Key, pair.Value.TxBytes, pair.Value.RxBytes))
            .ToList();
    }

    /// <summary>
    /// 每個主機的累計流量（nlbwmon，依 MAC；rx 是下載、tx 是上傳）。
    /// 有線裝置沒有站位計數器，短週期輪詢靠這個來源更新速率。
    /// </summary>
    public async Task<IReadOnlyList<ClientTrafficStat>> ReadHostTrafficAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        var ubus = new OpenWrtUbus(config);
        var map = await ReadNlbwmonAsync(ubus, ct);
        return map
            .Select(pair => new ClientTrafficStat(pair.Key, pair.Value.Rx, pair.Value.Tx))
            .ToList();
    }

    /// <summary>把 nlbwmon（含線路裝置）與 iw（即時、涵蓋無線）兩個來源合併，iw 優先。</summary>
    private static Dictionary<string, (long Rx, long Tx)> MergeTraffic(
        Dictionary<string, (long Rx, long Tx)> persisted,
        Dictionary<string, StationStat> live)
    {
        foreach (var pair in live)
        {
            // iw 的 tx bytes 是裝置下載、rx bytes 是裝置上傳。
            persisted[pair.Key] = (pair.Value.TxBytes, pair.Value.RxBytes);
        }
        return persisted;
    }

    /// <summary>介面名稱幾乎不會變，快取起來免得 3 秒一次的輪詢每次都多問一次。</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<
        string, (string[] Names, DateTimeOffset Expires)> IfnameCache = new();

    /// <summary>
    /// 取得兩個無線介面的名稱（2.4G／5G）。名稱改名或換韌體時要能自動適應，
    /// 所以會定期重新問路由器（10 分鐘），其餘時間用快取。
    /// 失敗時退回 OpenWrt 預設的 phy0-ap0／phy1-ap0，但只短暫快取，下一輪會再試。
    /// </summary>
    private static async Task<string[]> WirelessIfnamesAsync(OpenWrtUbus ubus, CancellationToken ct)
    {
        if (IfnameCache.TryGetValue(ubus.Endpoint, out var cached) && cached.Expires > DateTimeOffset.UtcNow)
            return cached.Names;

        try
        {
            var wdev = await ubus.CallAsync("luci-rpc", "getWirelessDevices", null, ct) as JsonObject;
            BuildRadios(wdev, out var wifi2g, out var wifi5g);
            if (wifi2g.Length > 0 || wifi5g.Length > 0)
            {
                var found = new[] { wifi2g, wifi5g };
                IfnameCache[ubus.Endpoint] = (found, DateTimeOffset.UtcNow.AddMinutes(10));
                return found;
            }
        }
        catch
        {
            // 讀不到就退回預設名稱。
        }

        var fallback = new[] { "phy0-ap0", "phy1-ap0" };
        IfnameCache[ubus.Endpoint] = (fallback, DateTimeOffset.UtcNow.AddMinutes(1));
        return fallback;
    }

    /// <summary>讀指定無線介面的即時統計（2.4G 與 5G 兩個介面合併）。</summary>
    private static async Task<Dictionary<string, StationStat>> ReadStationsAsync(
        OpenWrtUbus ubus, IEnumerable<string> devices, CancellationToken ct)
    {
        var map = new Dictionary<string, StationStat>(StringComparer.OrdinalIgnoreCase);
        foreach (var device in devices)
        {
            if (device.Length == 0) continue;
            string stdout;
            try
            {
                var node = await ubus.CallAsync("file", "exec", new Dictionary<string, object?>
                {
                    ["command"] = "/usr/sbin/iw",
                    ["params"] = new[] { "dev", device, "station", "dump" },
                }, ct);
                stdout = Str(node?["stdout"]);
            }
            catch
            {
                // 這個介面沒有開或 ACL 沒授權，換下一個。
                continue;
            }

            ParseStations(stdout, map);
        }
        return map;
    }

    /// <summary>解析 iw station dump 的純文字輸出。</summary>
    private static void ParseStations(string text, Dictionary<string, StationStat> map)
    {
        if (text.Length == 0) return;

        string? current = null;
        long rxBytes = 0, txBytes = 0, signal = 0;
        double txRate = 0, rxRate = 0;
        string txGen = "", rxGen = "";

        void Flush()
        {
            if (current is null) return;
            map[current] = new StationStat(rxBytes, txBytes, signal, txRate, rxRate,
                txGen.Length > 0 ? txGen : rxGen);
            current = null;
            rxBytes = txBytes = signal = 0;
            txRate = rxRate = 0;
            txGen = rxGen = "";
        }

        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0) continue;

            if (line.StartsWith("Station ", StringComparison.Ordinal))
            {
                Flush();
                var mac = line.Split(' ')[1];
                current = NormalizeMac(mac);
                continue;
            }
            if (current is null) continue;

            var parts = line.Split(':', 2);
            if (parts.Length < 2) continue;
            var key = parts[0].Trim();
            var value = parts[1].Trim();

            switch (key)
            {
                case "rx bytes":
                    rxBytes = ParseNumber(value);
                    break;
                case "tx bytes":
                    txBytes = ParseNumber(value);
                    break;
                case "signal":
                    signal = ParseNumber(value); // 形如 -67 [-69, -70] dBm
                    break;
                case "tx bitrate":
                    txRate = ParseRate(value);
                    // 例："866.7 MBit/s HE-MCS 8 HE-NSS 2" → Wi-Fi 6。
                    txGen = ParseWifiGen(value);
                    break;
                case "rx bitrate":
                    rxRate = ParseRate(value);
                    rxGen = ParseWifiGen(value);
                    break;
            }
        }
        Flush();
    }

    /// <summary>取字串開頭的數字，例如 "-67 [-69, -70] dBm" → -67。</summary>
    private static long ParseNumber(string text)
    {
        var end = 0;
        while (end < text.Length && (char.IsDigit(text[end]) ||
                                     (end == 0 && (text[end] == '-' || text[end] == '+'))))
            end++;
        return end == 0 ? 0 : long.TryParse(text[..end], out var value) ? value : 0;
    }

    /// <summary>
    /// 從 iw 的速率字串判斷協商的 Wi-Fi 世代：EHT=7、HE=6、VHT=5、HT/MCS=4。
    /// 只有傳統速率（沒有 MCS）時無法判斷，回空字串。
    /// </summary>
    private static string ParseWifiGen(string rate)
    {
        if (rate.Contains("EHT", StringComparison.OrdinalIgnoreCase)) return "Wi-Fi 7";
        if (rate.Contains("HE-", StringComparison.OrdinalIgnoreCase) ||
            rate.Contains("HE ", StringComparison.OrdinalIgnoreCase)) return "Wi-Fi 6";
        if (rate.Contains("VHT", StringComparison.OrdinalIgnoreCase)) return "Wi-Fi 5";
        if (rate.Contains("MCS", StringComparison.OrdinalIgnoreCase)) return "Wi-Fi 4";
        return "";
    }

    /// <summary>取字串開頭的速率（Mbps），例如 "130.0 MBit/s MCS 15" → 130.0。</summary>
    private static double ParseRate(string text)
    {
        var end = 0;
        while (end < text.Length && (char.IsDigit(text[end]) || text[end] == '.')) end++;
        return end == 0 ? 0 : double.TryParse(text[..end], out var value) ? value : 0;
    }

    // ------------------------------------------------------------------ 無線電

    // Wi-Fi 介面的 rx/tx 是「AP 收到／送出」，和對外的上下傳相反，所以要交換。
    private static TrafficStat TrafficOf(string label, JsonObject? device, bool wifi = false)
    {
        var stats = device?["stats"] as JsonObject;
        var rx = Long(stats?["rx_bytes"]);
        var tx = Long(stats?["tx_bytes"]);
        return new TrafficStat(
            Interface: label,
            Sent: wifi ? rx : tx,
            Received: wifi ? tx : rx,
            TxPackets: wifi ? Long(stats?["rx_packets"]) : Long(stats?["tx_packets"]),
            RxPackets: wifi ? Long(stats?["tx_packets"]) : Long(stats?["rx_packets"]),
            TxDropped: wifi ? Long(stats?["rx_dropped"]) : Long(stats?["tx_dropped"]),
            RxDropped: wifi ? Long(stats?["tx_dropped"]) : Long(stats?["rx_dropped"]),
            Errors: Long(stats?["tx_errors"]) + Long(stats?["rx_errors"]));
    }

    private static List<RouterRadio> BuildRadios(JsonObject? wdev, out string wifi2g, out string wifi5g)
    {
        wifi2g = "";
        wifi5g = "";
        var radios = new List<RouterRadio>();
        if (wdev is null) return radios;

        foreach (var pair in wdev)
        {
            if (pair.Value is not JsonObject radio) continue;
            var config = radio["config"] as JsonObject;
            var band = Str(config?["band"]).Equals("5g", StringComparison.OrdinalIgnoreCase) ? "5G" : "2.4G";
            var iface = (radio["interfaces"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault();
            var ifcfg = iface?["config"] as JsonObject;
            var iwinfo = (iface?["iwinfo"] as JsonObject) ?? (radio["iwinfo"] as JsonObject);
            var ifname = Str(iface?["ifname"]);
            if (band == "2.4G") wifi2g = ifname;
            else wifi5g = ifname;

            var ssid = Str(ifcfg?["ssid"]);
            var enabled = Bool(radio["up"]) && !Bool(ifcfg?["disabled"]);
            var channel = Str(iwinfo?["channel"]);
            var txpower = Str(iwinfo?["txpower"]);
            var mode = Str(config?["htmode"]);
            var security = SecurityText(iwinfo?["encryption"] as JsonObject, Str(ifcfg?["encryption"]));
            radios.Add(new RouterRadio(
                Band: band,
                Ssid: ssid,
                Mode: mode,
                Channel: channel,
                TxPower: txpower.Length > 0 ? txpower + " dBm" : "",
                Enabled: enabled,
                Security: security,
                Broadcast: true));
        }

        return radios.OrderBy(r => r.Band == "2.4G" ? 0 : 1).ToList();
    }

    private static string SecurityText(JsonObject? encryption, string fallback)
    {
        var parts = new List<string>();
        var wpa = encryption?["wpa"] as JsonArray;
        if (wpa is { Count: > 0 })
        {
            var versions = wpa.Select(n => Int(n)).Where(n => n > 0).Distinct().OrderBy(n => n).ToList();
            if (versions.Contains(3)) parts.Add("WPA3");
            else if (versions.Contains(2)) parts.Add("WPA2");
            else parts.Add("WPA");
        }

        var auth = encryption?["authentication"] as JsonArray;
        if (auth is { Count: > 0 })
        {
            var first = Str(auth[0]).ToLowerInvariant();
            if (first == "psk") parts.Add("PSK");
            else if (first == "sae") parts.Add("SAE");
            else if (first.Length > 0) parts.Add(first.ToUpperInvariant());
        }

        var ciphers = encryption?["ciphers"] as JsonArray;
        if (ciphers is { Count: > 0 })
        {
            var text = string.Join("/", ciphers.Select(n => Str(n).ToUpperInvariant()).Where(s => s.Length > 0));
            if (text.Length > 0) parts.Add(text);
        }

        if (parts.Count > 0) return string.Join(" ", parts);
        return string.IsNullOrWhiteSpace(fallback) ? "" : fallback.ToUpperInvariant();
    }

    // ------------------------------------------------------------------ Wi-Fi 設定

    public async Task<WifiSettings?> LoadWifiSettingsAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            var ubus = new OpenWrtUbus(config);
            var wireless = await UciGetAsync(ubus, "wireless", ct);
            var bands = new List<WifiBandConfig>();

            foreach (var pair in wireless)
            {
                if (pair.Value is not JsonObject radio) continue;
                if (!Str(radio[".type"]).Equals("wifi-device", StringComparison.OrdinalIgnoreCase)) continue;

                var radioName = Str(radio[".name"]);
                var band = BandOf(radio, radioName);
                var iface = FindIfaceForRadio(wireless, radioName);

                var channelText = Str(radio["channel"]);
                var channel = int.TryParse(channelText, out var ch) ? ch : 0;
                var encryption = Str(iface?["encryption"]);

                bands.Add(new WifiBandConfig(
                    Band: band,
                    Enabled: Str(radio["disabled"]) != "1" && Str(iface?["disabled"]) != "1",
                    Ssid: Str(iface?["ssid"]),
                    Password: Str(iface?["key"]),
                    Hidden: Str(iface?["hidden"]) == "1",
                    Channel: channel,
                    HtMode: Str(radio["htmode"]),
                    TxPower: int.TryParse(Str(radio["txpower"]), out var tp) ? tp : 0,
                    Security: WifiSecurityText(encryption)));
            }

            return bands.Count == 0 ? null : new WifiSettings(bands);
        }
        catch
        {
            return null;
        }
    }

    public async Task<string?> ApplyWifiSettingsAsync(
        RouterConfig config, WifiSettings settings, CancellationToken ct = default)
    {
        if (settings.Bands.Count == 0) return "沒有可套用的無線設定。";

        try
        {
            var ubus = new OpenWrtUbus(config);
            var wireless = await UciGetAsync(ubus, "wireless", ct);

            foreach (var wanted in settings.Bands)
            {
                var radio = FindRadioForBand(wireless, wanted.Band);
                if (radio is null) continue;

                var radioName = Str(radio[".name"]);
                var iface = FindIfaceForRadio(wireless, radioName);
                if (iface is null) continue;

                var ssid = (wanted.Ssid ?? "").Trim();
                if (ssid.Length == 0) return "SSID 不能空白。";
                if (ssid.Length > 32) return "SSID 最多 32 個字元。";

                var values = new Dictionary<string, object?>
                {
                    ["ssid"] = ssid,
                    ["disabled"] = wanted.Enabled ? "0" : "1",
                    ["hidden"] = wanted.Hidden ? "1" : "0",
                };

                // 只有真的有填密碼才覆寫，避免把原本的密碼洗掉。
                var key = (wanted.Password ?? "").Trim();
                if (key.Length > 0)
                {
                    if (key.Length < 8) return "Wi-Fi 密碼至少要 8 個字元。";
                    values["key"] = key;
                    values["encryption"] = string.IsNullOrWhiteSpace(wanted.Security) ||
                                           wanted.Security.Contains("open", StringComparison.OrdinalIgnoreCase)
                        ? "none"
                        : "psk2+ccmp";
                }
                else if (!string.IsNullOrWhiteSpace(wanted.Security) &&
                         wanted.Security.Contains("open", StringComparison.OrdinalIgnoreCase))
                {
                    values["encryption"] = "none";
                }

                await ubus.CallAsync("uci", "set", Args(
                    ("config", "wireless"), ("section", Str(iface[".name"])),
                    ("values", values)), ct);

                // 「啟用這個無線電」要同時寫入 wifi-device 的 disabled；
                // 舊版 UI 曾把 disabled 寫在 wifi-iface，這裡一併覆寫以免殘留造成停用狀態不一致。
                var radioValues = new Dictionary<string, object?>
                {
                    ["disabled"] = wanted.Enabled ? "0" : "1",
                };
                if (wanted.Channel > 0) radioValues["channel"] = wanted.Channel.ToString();
                if (!string.IsNullOrWhiteSpace(wanted.HtMode)) radioValues["htmode"] = wanted.HtMode;
                if (wanted.TxPower > 0) radioValues["txpower"] = wanted.TxPower.ToString();
                if (radioValues.Count > 0)
                {
                    await ubus.CallAsync("uci", "set", Args(
                        ("config", "wireless"), ("section", radioName),
                        ("values", radioValues)), ct);
                }
            }

            await CommitAsync(ubus, "wireless", ct);
            await ReloadAsync(ubus, "wifi", "reload", ct);
            return null;
        }
        catch (Exception ex)
        {
            return "套用 Wi-Fi 設定失敗：" + ex.Message;
        }
    }

    private static string BandOf(JsonObject radio, string radioName)
    {
        var band = Str(radio["band"]);
        if (band.StartsWith("5", StringComparison.OrdinalIgnoreCase)) return "5G";
        if (band.StartsWith("2", StringComparison.OrdinalIgnoreCase)) return "2.4G";
        return radioName.Contains('1') ? "5G" : "2.4G";
    }

    private static JsonObject? FindRadioForBand(JsonObject wireless, string band)
    {
        foreach (var pair in wireless)
        {
            if (pair.Value is not JsonObject radio) continue;
            if (!Str(radio[".type"]).Equals("wifi-device", StringComparison.OrdinalIgnoreCase)) continue;
            if (BandOf(radio, Str(radio[".name"])) == band) return radio;
        }
        return null;
    }

    private static JsonObject? FindIfaceForRadio(JsonObject wireless, string radioName)
    {
        foreach (var pair in wireless)
        {
            if (pair.Value is not JsonObject iface) continue;
            if (!Str(iface[".type"]).Equals("wifi-iface", StringComparison.OrdinalIgnoreCase)) continue;
            if (Str(iface["device"]).Equals(radioName, StringComparison.OrdinalIgnoreCase)) return iface;
        }
        return null;
    }

    private static string WifiSecurityText(string encryption)
    {
        if (string.IsNullOrWhiteSpace(encryption) ||
            encryption.Equals("none", StringComparison.OrdinalIgnoreCase)) return "開放（無密碼）";
        return encryption.Replace("+", " + ").ToUpperInvariant();
    }

    // ------------------------------------------------------------------ LAN／DHCP

    public async Task<LanSettings?> LoadLanSettingsAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            var ubus = new OpenWrtUbus(config);
            var network = await UciGetAsync(ubus, "network", ct);
            var lan = FindSection(network, "lan", "interface");
            if (lan is null) return null;

            var dhcp = await UciGetAsync(ubus, "dhcp", ct);
            var pool = FindSection(dhcp, "lan", "dhcp");

            // 這個版本的 OpenWrt 把遮罩寫在同一個欄位（192.168.1.1/24），
            // 舊格式才是分開的 ipaddr + netmask。
            // uci 的「清單」型選項在 ubus 會是陣列，單值也可能被包成陣列。
            var ipText = FirstValue(lan["ipaddr"]);
            var maskText = FirstValue(lan["netmask"]);
            var slash = ipText.IndexOf('/');
            if (slash > 0)
            {
                if (maskText.Length == 0 &&
                    int.TryParse(ipText[(slash + 1)..], out var prefix) &&
                    prefix is >= 0 and <= 32)
                    maskText = MaskFromPrefix(prefix);
                ipText = ipText[..slash];
            }

            return new LanSettings(
                Ip: ipText,
                Mask: maskText,
                DhcpEnabled: Str(pool?["ignore"]) != "1",
                DhcpStart: int.TryParse(Str(pool?["start"]), out var start) ? start : 100,
                DhcpLimit: int.TryParse(Str(pool?["limit"]), out var limit) ? limit : 150,
                LeaseTime: string.IsNullOrWhiteSpace(Str(pool?["leasetime"]))
                    ? "12h"
                    : Str(pool?["leasetime"]));
        }
        catch
        {
            return null;
        }
    }

    public async Task<string?> ApplyLanSettingsAsync(
        RouterConfig config, LanSettings settings, CancellationToken ct = default)
    {
        var ipText = (settings.Ip ?? "").Trim();
        var maskText = (settings.Mask ?? "").Trim();
        if (!IPAddress.TryParse(ipText, out var addr) ||
            addr.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            return "請輸入有效的 IPv4 位址。";
        if (!IPAddress.TryParse(maskText, out var mask) ||
            mask.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            return "請輸入有效的子網路遮罩。";

        // 用 /32 當遮罩會讓所有用戶端都連不上，一定要擋掉。
        var prefix = PrefixFromMask(maskText);
        if (prefix is < 8 or > 30)
            return "子網路遮罩的範圍不合理（請用 255.255.255.0 這類遮罩）。";

        // 遮罩必須是連續的 1。像 255.0.255.0 這種打錯的遮罩，
        // PrefixFromMask 只會數到第一個 0（回 8），照寫下去會變成
        // 一個完全不同、甚至不存在的網段，使用者卻不會看到任何警告。
        var maskBits = uint.MaxValue << (32 - prefix);
        var ipValue = ToUInt32(addr);
        var maskValue = ToUInt32(mask);
        if (maskValue != maskBits)
            return "子網路遮罩必須是連續的（例如 255.255.255.0、255.255.255.128）。";

        if (settings.DhcpLimit is < 1 or > 4096)
            return "DHCP 可發放的位址數量需在 1 到 4096 之間。";

        // 租約時間會原樣變成 dnsmasq 的設定；格式不對 dnsmasq 就起不來，
        // 全網（含 Wi-Fi）都會拿不到 IP。只接受 12h / 30m / 3600 這種寫法。
        var lease = (settings.LeaseTime ?? "").Trim().ToLowerInvariant();
        if (lease.Length == 0) lease = "12h";
        if (!Regex.IsMatch(lease, @"^[0-9]{1,6}[smhd]?$"))
            return "租約時間格式不正確（例如 12h、30m、3600）。";

        // DHCP 的 start 是「從網路位址起算的位移」，不是最後一段。
        // 用真正的遮罩換算，超出這個子網路就擋下來；若只檢查 ≤254，
        // /26 之類的網段會被路由器夾成更小、位置也不對的範圍，
        // 但畫面仍顯示使用者輸入的值，看起來像設定成功。
        var start = settings.DhcpStart;
        if (start is < 1 or > 4096)
            return "DHCP 起始位址需在 1 到 4096 之間。";

        var network = ipValue & maskValue;
        var broadcast = network | ~maskValue;
        var firstHost = network + 1;
        var lastHost = broadcast - 1;
        if (ipValue <= network || ipValue >= broadcast)
            return "路由器位址不能是網段位址或廣播位址。";
        if (lastHost <= firstHost)
            return "這個子網路可用的位址太少（請用至少 /30）。";

        var poolFirst = network + (uint)start;
        var poolLast = poolFirst + (uint)settings.DhcpLimit - 1;
        if (poolFirst < firstHost || poolLast > lastHost || poolLast < poolFirst)
            return "DHCP 發放範圍不在這個子網路內（請確認起始位移與數量）。";

        string oldLanIp = "", oldStart = "", oldLimit = "", oldLease = "", oldIgnore = "";
        var addressChanged = false;
        var ubus = new OpenWrtUbus(config);
        try
        {
            // 先記下舊值：dnsmasq 起不來時要能原樣還原。
            var lanConfig = await UciGetAsync(ubus, "network", ct);
            oldLanIp = FirstValue(FindSection(lanConfig, "lan", "interface")?["ipaddr"]);
            var oldAddress = oldLanIp.Split('/')[0].Trim();
            addressChanged = oldAddress.Length > 0 &&
                !oldAddress.Equals(ipText, StringComparison.OrdinalIgnoreCase);
            var dhcpConfig = await UciGetAsync(ubus, "dhcp", ct);
            var oldPool = FindSection(dhcpConfig, "lan", "dhcp");
            oldStart = Str(oldPool?["start"]);
            oldLimit = Str(oldPool?["limit"]);
            oldLease = Str(oldPool?["leasetime"]);
            oldIgnore = Str(oldPool?["ignore"]);

            await ubus.CallAsync("uci", "set", Args(
                ("config", "network"), ("section", "lan"),
                ("values", new Dictionary<string, object?>
                {
                    // 這個版本的 OpenWrt 用 ipaddr=IP/前綴，舊格式分開寫 netmask。
                    ["ipaddr"] = ipText + "/" + prefix.ToString(),
                })), ct);

            await ubus.CallAsync("uci", "set", Args(
                ("config", "dhcp"), ("section", "lan"),
                ("values", new Dictionary<string, object?>
                {
                    ["start"] = start.ToString(),
                    ["limit"] = settings.DhcpLimit.ToString(),
                    ["leasetime"] = lease,
                    ["ignore"] = settings.DhcpEnabled ? "0" : "1",
                })), ct);

            await CommitAsync(ubus, "network", ct);
            await CommitAsync(ubus, "dhcp", ct);
            await ReloadAsync(ubus, "network", "reload", ct);

            // 位址真的換了：這個連線用的舊位址在 network reload 後就不存在了，
            // 後續的 dnsmasq 檢查與回滾都會打到空位址、只會假裝成功或假裝失敗。
            // 設定已經 commit，dnsmasq 由 netifd 的 hotplug 重新啟動，
            // 所以這裡直接回報新位址，請使用者把電腦與程式改成同網段。
            if (addressChanged)
            {
                return "已套用新的 LAN 位址 " + ipText + "。請把這台電腦的網路改成同網段" +
                       "（或重新取得 DHCP），並把程式的路由器位址改為 http://" + ipText + "。";
            }

            await ReloadAsync(ubus, "dnsmasq", "restart", ct);

            // 寫完一定要確認 dnsmasq 真的活著；起不來就還原，不要讓整個 LAN 沒 DHCP。
            if (!await DnsmasqAliveAsync(ubus, ct))
            {
                await RestoreLanAsync(ubus, oldLanIp, oldStart, oldLimit, oldLease, oldIgnore, ct);
                return "設定已還原：dnsmasq 沒有啟動成功（請檢查 IP／租約是否合理）。";
            }

            return null;
        }
        catch (Exception ex)
        {
            // 位址已經換掉時，舊位址連不回去，回滾不可能完成；
            // 不要假裝還原成功，直接把現況說清楚。
            if (addressChanged)
                return "套用 LAN 設定時連線中斷（路由器可能已改用 " + ipText + "）：" + ex.Message +
                       "。請把電腦與程式改成同網段後再確認。";

            try
            {
                await RestoreLanAsync(ubus, oldLanIp, oldStart, oldLimit, oldLease, oldIgnore, ct);
            }
            catch
            {
                // 還原失敗時仍要把原始錯誤帶回去。
            }
            return "套用 LAN 設定失敗：" + ex.Message;
        }
    }

    private static uint ToUInt32(IPAddress address)
    {
        var bytes = address.GetAddressBytes();
        return ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
    }

    /// <summary>把 LAN／DHCP 設定還原成呼叫前的值，並重新啟動 dnsmasq。</summary>
    private static async Task RestoreLanAsync(
        OpenWrtUbus ubus, string ipaddr, string start, string limit, string lease, string ignore,
        CancellationToken ct)
    {
        if (ipaddr.Length > 0)
        {
            await ubus.CallAsync("uci", "set", Args(
                ("config", "network"), ("section", "lan"),
                ("values", new Dictionary<string, object?> { ["ipaddr"] = ipaddr })), ct);
            await CommitAsync(ubus, "network", ct);
        }

        var values = new Dictionary<string, object?>();
        if (start.Length > 0) values["start"] = start;
        if (limit.Length > 0) values["limit"] = limit;
        if (lease.Length > 0) values["leasetime"] = lease;
        if (ignore.Length > 0) values["ignore"] = ignore;
        if (values.Count > 0)
        {
            await ubus.CallAsync("uci", "set", Args(
                ("config", "dhcp"), ("section", "lan"), ("values", values)), ct);
            await CommitAsync(ubus, "dhcp", ct);
        }

        await ReloadAsync(ubus, "network", "reload", ct);
        await ReloadAsync(ubus, "dnsmasq", "restart", ct);
    }

    // ------------------------------------------------------------------ 限時暫停

    private const string PausePrefix = "likej_pause_";
    private const string PauseMarker = "# likej-pause-end ";

    public async Task<IReadOnlyList<PauseRule>> LoadPauseRulesAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            var ubus = new OpenWrtUbus(config);
            var firewall = await UciGetAsync(ubus, "firewall", ct);
            var list = new List<PauseRule>();

            foreach (var pair in firewall)
            {
                if (pair.Value is not JsonObject section) continue;
                if (!Str(section[".type"]).Equals("rule", StringComparison.OrdinalIgnoreCase)) continue;

                var sectionName = Str(section[".name"]);
                if (!sectionName.StartsWith(PausePrefix, StringComparison.OrdinalIgnoreCase)) continue;

                var macs = MacsOf(section);
                list.Add(new PauseRule(
                    Mac: macs.FirstOrDefault() ?? "",
                    Name: Str(section["name"]),
                    StartTime: Str(section["start_time"]),
                    StopTime: Str(section["stop_time"]),
                    Weekdays: Str(section["weekdays"]),
                    Enabled: Str(section["enabled"]) != "0"));
            }

            return list;
        }
        catch
        {
            return Array.Empty<PauseRule>();
        }
    }

    public async Task<string?> SetPauseRuleAsync(
        RouterConfig config, PauseRule rule, CancellationToken ct = default)
    {
        var mac = NormalizeMac(rule.Mac);
        if (mac.Length == 0) return "MAC 位址格式不正確。";
        if (!IsClock(rule.StartTime) || !IsClock(rule.StopTime))
            return "時間格式需為 HH:mm。";
        if (rule.StartTime == rule.StopTime)
            return "開始與結束時間不能相同。";

        var sectionName = PausePrefix + mac.Replace(":", "").Replace("-", "");

        try
        {
            var ubus = new OpenWrtUbus(config);
            var values = new Dictionary<string, object?>
            {
                ["name"] = string.IsNullOrWhiteSpace(rule.Name) ? "限時暫停" : rule.Name,
                ["src"] = "lan",
                ["dest"] = "wan",
                ["proto"] = "all",
                ["src_mac"] = mac,
                ["target"] = "REJECT",
                ["enabled"] = rule.Enabled ? "1" : "0",
                ["start_time"] = rule.StartTime,
                ["stop_time"] = rule.StopTime,
                ["weekdays"] = string.IsNullOrWhiteSpace(rule.Weekdays) ? "Mon Tue Wed Thu Fri Sat Sun" : rule.Weekdays,
            };

            var firewall = await UciGetAsync(ubus, "firewall", ct);
            var existing = FindSection(firewall, sectionName, "rule");
            if (existing is null)
            {
                await ubus.CallAsync("uci", "add", Args(
                    ("config", "firewall"), ("type", "rule"), ("name", sectionName),
                    ("values", values)), ct);
            }
            else
            {
                await ubus.CallAsync("uci", "set", Args(
                    ("config", "firewall"), ("section", sectionName), ("values", values)), ct);
            }

            await CommitAsync(ubus, "firewall", ct);
            await ReloadAsync(ubus, "firewall", "reload", ct);

            // 暫停現在就要生效的話，順便把已連線的裝置踢掉。
            if (rule.Enabled && IsPausedNow(rule))
                await KickAsync(ubus, mac, ct);

            return null;
        }
        catch (Exception ex)
        {
            return "設定限時暫停失敗：" + ex.Message;
        }
    }

    public async Task<string?> ClearPauseRuleAsync(
        RouterConfig config, string mac, CancellationToken ct = default)
    {
        mac = NormalizeMac(mac);
        if (mac.Length == 0) return "MAC 位址格式不正確。";
        var sectionName = PausePrefix + mac.Replace(":", "").Replace("-", "");

        try
        {
            var ubus = new OpenWrtUbus(config);
            var firewall = await UciGetAsync(ubus, "firewall", ct);
            if (FindSection(firewall, sectionName, "rule") is not null)
            {
                await ubus.CallAsync("uci", "delete", Args(
                    ("config", "firewall"), ("section", sectionName)), ct);
                await CommitAsync(ubus, "firewall", ct);
                await ReloadAsync(ubus, "firewall", "reload", ct);
            }

            // 一次性暫停會留一行 cron 負責自動恢復，取消時一起清掉。
            await RemovePauseCleanupAsync(ubus, sectionName, ct);
            return null;
        }
        catch (Exception ex)
        {
            return "刪除限時暫停失敗：" + ex.Message;
        }
    }

    /// <summary>
    /// 一次性暫停：從現在起暫停指定分鐘數，時間到自動恢復。
    /// fw4 的時間條件本身是「每週重複」的，所以另外寫一行 cron 在結束後刪掉規則。
    /// </summary>
    public async Task<string?> SetPauseOnceAsync(
        RouterConfig config, string mac, string name, int minutes, CancellationToken ct = default)
    {
        if (minutes is < 1 or > 7 * 24 * 60) return "暫停時間需在 1 分鐘到 7 天之間。";
        var normalized = NormalizeMac(mac);
        if (normalized.Length == 0) return "MAC 位址格式不正確。";

        var startAt = DateTime.Now;
        var stopAt = startAt.AddMinutes(minutes);
        var rule = new PauseRule(
            normalized,
            name,
            startAt.ToString("HH:mm"),
            stopAt.ToString("HH:mm"),
            WeekdaysBetween(startAt, stopAt),
            true);

        var error = await SetPauseRuleAsync(config, rule, ct);
        if (error is not null) return error;

        var sectionName = PausePrefix + normalized.Replace(":", "").Replace("-", "");
        return await SchedulePauseCleanupAsync(config, sectionName, stopAt.AddMinutes(1), ct);
    }

    private static readonly string[] WeekdayNames =
        { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

    /// <summary>暫停跨越的星期（fw4 的 weekdays 必須列出每天）。</summary>
    private static string WeekdaysBetween(DateTime from, DateTime to)
    {
        var days = new List<string>();
        for (var day = from.Date; day <= to.Date; day = day.AddDays(1))
            days.Add(WeekdayNames[(int)day.DayOfWeek]);
        return string.Join(" ", days.Distinct());
    }

    /// <summary>在結束後一分鐘刪掉這條暫停規則；同一條規則只留一行。</summary>
    private async Task<string?> SchedulePauseCleanupAsync(
        RouterConfig config, string sectionName, DateTime at, CancellationToken ct)
    {
        try
        {
            var ubus = new OpenWrtUbus(config);
            await RemovePauseCleanupAsync(ubus, sectionName, ct);

            var text = await ReadCrontabAsync(ubus, ct);
            var lines = text.Replace("\r\n", "\n")
                .Split('\n')
                .Where(line => line.Trim().Length > 0)
                .ToList();
            lines.Add(at.ToString("m H d M") + " * uci delete firewall." + sectionName +
                      "; uci commit firewall; /etc/init.d/firewall reload " +
                      PauseMarker + sectionName);
            await WriteCrontabAsync(ubus, string.Join("\n", lines) + "\n", ct);
            await ReloadAsync(ubus, "cron", "restart", ct);
            return null;
        }
        catch (Exception ex)
        {
            return "暫停已套用，但自動恢復排程寫入失敗：" + ex.Message;
        }
    }

    private static async Task RemovePauseCleanupAsync(
        OpenWrtUbus ubus, string sectionName, CancellationToken ct)
    {
        var marker = PauseMarker + sectionName;
        var text = await ReadCrontabAsync(ubus, ct);
        if (!text.Contains(marker, StringComparison.Ordinal)) return;

        var kept = text.Replace("\r\n", "\n")
            .Split('\n')
            .Where(line => line.Trim().Length > 0)
            .Where(line => !line.Contains(marker, StringComparison.Ordinal))
            .ToList();
        await WriteCrontabAsync(ubus, kept.Count == 0 ? "" : string.Join("\n", kept) + "\n", ct);
        await ReloadAsync(ubus, "cron", "restart", ct);
    }

    private static int PrefixFromMask(string mask)
    {
        if (!IPAddress.TryParse(mask ?? "", out var addr)) return 0;
        var bits = 0;
        foreach (var b in addr.GetAddressBytes())
            for (var i = 7; i >= 0; i--)
                if ((b & (1 << i)) != 0) bits++;
                else return bits;
        return bits;
    }

    private static bool IsClock(string text) =>
        System.Text.RegularExpressions.Regex.IsMatch(
            text ?? "", @"^([01]\d|2[0-3]):[0-5]\d$");

    private static bool IsPausedNow(PauseRule rule)
    {
        var now = DateTime.Now.TimeOfDay;
        if (!TimeSpan.TryParse(rule.StartTime, out var start) ||
            !TimeSpan.TryParse(rule.StopTime, out var stop)) return false;
        return start <= stop
            ? now >= start && now < stop
            : now >= start || now < stop; // 跨午夜
    }

    /// <summary>
    /// 讓 Wi-Fi 裝置斷線重連。ban_time=0 表示只是踢掉、不封鎖，裝置會自己連回來
    /// 並重新要 IP（順便補上 DHCP vendor class）。有線裝置沒有對等機制。
    /// </summary>
    public async Task<string?> ReconnectAsync(
        RouterConfig config, string mac, CancellationToken ct = default)
    {
        var clean = NormalizeMac(mac);
        if (clean.Length < 12) return "這台裝置沒有有效的 MAC 位址。";

        var ubus = new OpenWrtUbus(config);

        // hostapd 對不在線的 MAC 也會回成功，所以先確認它真的在關聯清單裡，
        // 否則使用者會以為踢了、其實什麼都沒發生。
        bool associated = false;
        foreach (var device in new[] { "phy0-ap0", "phy1-ap0" })
        {
            try
            {
                var node = await ubus.CallAsync("iwinfo", "assoclist",
                    new Dictionary<string, object?> { ["device"] = device }, ct);
                if (node?["results"] is not JsonArray stations) continue;
                foreach (var station in stations.OfType<JsonObject>())
                {
                    if (NormalizeMac(Str(station["mac"])) == clean) { associated = true; break; }
                }
            }
            catch
            {
                // 介面不存在或無線沒開，換下一個。
            }
            if (associated) break;
        }

        if (!associated)
            return "這台裝置目前不在 Wi-Fi 連線中（可能已離線或走有線），沒有東西可以重連。";

        foreach (var device in new[] { "phy0-ap0", "phy1-ap0" })
        {
            try
            {
                await ubus.CallAsync("hostapd." + device, "del_client",
                    new Dictionary<string, object?>
                    {
                        ["addr"] = clean,
                        ["deauth"] = true,
                        ["reason"] = 5,
                        ["ban_time"] = 0,
                    }, ct);
            }
            catch
            {
                // 不在這個介面上就換下一個。
            }
        }

        return null;
    }

    private static async Task KickAsync(OpenWrtUbus ubus, string mac, CancellationToken ct)
    {
        foreach (var device in new[] { "phy0-ap0", "phy1-ap0" })
        {
            try
            {
                await ubus.CallAsync("hostapd." + device, "del_client",
                    new Dictionary<string, object?>
                    {
                        ["addr"] = mac,
                        ["deauth"] = true,
                        ["reason"] = 5,
                        ["ban_time"] = 0,
                    }, ct);
            }
            catch
            {
                // 不在這個介面上就換下一個。
            }
        }
    }

    // ------------------------------------------------------------------ 裝置限速

    /// <summary>路由器上的整形腳本（內嵌在 Likej.Hub.Core 的 Resources 中）。設定全部放在 uci。</summary>
    private const string QosScriptPath = "/etc/likej-qos.sh";
    private const string QosConfig = "likej_qos";

    public async Task<IReadOnlyList<DeviceLimit>> LoadDeviceLimitsAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            var ubus = new OpenWrtUbus(config);
            var root = await TryUciGetAsync(ubus, QosConfig, ct);
            var list = new List<DeviceLimit>();
            foreach (var pair in root)
            {
                if (pair.Value is not JsonObject section) continue;
                if (!Str(section[".type"]).Equals("device", StringComparison.OrdinalIgnoreCase)) continue;

                var mac = NormalizeMac(Str(section["mac"]));
                if (mac.Length == 0) continue;
                list.Add(new DeviceLimit(
                    mac,
                    Str(section["name"]),
                    Int(section["down"]),
                    Int(section["up"]),
                    Int(section["prio"])));
            }
            return list.OrderBy(d => d.Mac, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch
        {
            return Array.Empty<DeviceLimit>();
        }
    }

    public async Task<string?> SetDeviceLimitAsync(
        RouterConfig config, DeviceLimit limit, CancellationToken ct = default)
    {
        var mac = NormalizeMac(limit.Mac);
        if (mac.Length == 0) return "MAC 位址格式不正確。";
        if (limit.DownloadKbps is < 0 or > 1_000_000 || limit.UploadKbps is < 0 or > 1_000_000)
            return "限速值不合理（請填 0 或 1～1000000 Kbps）。";
        if (limit.Priority is < 0 or > 3) return "優先權需在 0 到 3 之間。";

        try
        {
            var ubus = new OpenWrtUbus(config);
            await EnsureQosSettingsAsync(ubus, ct);
            var root = await TryUciGetAsync(ubus, QosConfig, ct);
            var section = QosSection(root, mac);

            // 沒有上限、優先權又是最低的預設值，等於不需要這筆設定。
            if (!limit.Limited && limit.Priority >= 3)
            {
                if (section is not null)
                {
                    await ubus.CallAsync("uci", "delete", Args(
                        ("config", QosConfig), ("section", Str(section[".name"]))), ct);
                    await CommitAsync(ubus, QosConfig, ct);
                }
                return await ApplyQosAsync(ubus, ct);
            }

            var values = new Dictionary<string, object?>
            {
                ["mac"] = mac,
                ["up"] = limit.UploadKbps.ToString(),
                ["down"] = limit.DownloadKbps.ToString(),
                ["prio"] = limit.Priority.ToString(),
                ["name"] = SanitizeHostName(limit.Name),
            };

            if (section is null)
                await AddQosSectionAsync(ubus, "device", values, ct);
            else
                await ubus.CallAsync("uci", "set", Args(
                    ("config", QosConfig), ("section", Str(section[".name"])), ("values", values)), ct);

            await CommitAsync(ubus, QosConfig, ct);
            return await ApplyQosAsync(ubus, ct);
        }
        catch (Exception ex)
        {
            return "設定限速失敗：" + ex.Message;
        }
    }

    public async Task<QosSettings?> LoadQosSettingsAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            var ubus = new OpenWrtUbus(config);
            var root = await TryUciGetAsync(ubus, QosConfig, ct);
            var section = QosSection(root, null);
            if (section is null) return QosSettings.Off;

            return new QosSettings(
                Bool(section["enabled"]),
                Int(section["wan_up"]),
                Int(section["wan_down"]),
                Int(section["wifi_prio"]),
                Int(section["lan_prio"]));
        }
        catch
        {
            return null;
        }
    }

    public async Task<string?> ApplyQosSettingsAsync(
        RouterConfig config, QosSettings settings, CancellationToken ct = default)
    {
        if (settings.UpKbps is < 0 or > 1_000_000 || settings.DownKbps is < 0 or > 1_000_000)
            return "頻寬值不合理（請填 0 或 1～1000000 Kbps）。";
        if (settings.WifiPriority is < 0 or > 3 || settings.LanPriority is < 0 or > 3)
            return "優先權需在 0 到 3 之間。";

        try
        {
            var ubus = new OpenWrtUbus(config);
            var sectionName = await EnsureQosSettingsAsync(ubus, ct);
            await ubus.CallAsync("uci", "set", Args(
                ("config", QosConfig), ("section", sectionName), ("values",
                new Dictionary<string, object?>
                {
                    ["enabled"] = settings.Enabled ? "1" : "0",
                    ["wan_up"] = settings.UpKbps.ToString(),
                    ["wan_down"] = settings.DownKbps.ToString(),
                    ["wifi_prio"] = settings.WifiPriority.ToString(),
                    ["lan_prio"] = settings.LanPriority.ToString(),
                })), ct);
            await CommitAsync(ubus, QosConfig, ct);
            return await ApplyQosAsync(ubus, ct);
        }
        catch (Exception ex)
        {
            return "套用流量設定失敗：" + ex.Message;
        }
    }

    /// <summary>建立（或找回）likej_qos 的 settings 節區，回傳它的 section 名稱。</summary>
    private static async Task<string> EnsureQosSettingsAsync(OpenWrtUbus ubus, CancellationToken ct)
    {
        var root = await TryUciGetAsync(ubus, QosConfig, ct);
        var section = QosSection(root, null);
        if (section is not null) return Str(section[".name"]);

        await AddQosSectionAsync(ubus, "settings", new Dictionary<string, object?>
        {
            ["enabled"] = "0",
            ["wan_up"] = "0",
            ["wan_down"] = "0",
            ["wifi_prio"] = "1",
            ["lan_prio"] = "2",
        }, ct);
        await CommitAsync(ubus, QosConfig, ct);

        root = await TryUciGetAsync(ubus, QosConfig, ct);
        section = QosSection(root, null);
        return section is null ? "settings" : Str(section[".name"]);
    }

    /// <summary>
    /// 新增 likej_qos 的節區。這個設定檔是程式自己建立的，剛裝好時檔案不存在，
    /// uci 會直接回錯誤；此時先寫一個空檔案再重試一次。
    /// </summary>
    private static async Task AddQosSectionAsync(
        OpenWrtUbus ubus, string type, Dictionary<string, object?> values, CancellationToken ct)
    {
        try
        {
            await ubus.CallAsync("uci", "add", Args(
                ("config", QosConfig), ("type", type), ("values", values)), ct);
            return;
        }
        catch
        {
            // 檔案不存在時才補；已有內容就不會走到這裡，不用擔心蓋掉設定。
            if ((await TryUciGetAsync(ubus, QosConfig, ct)).Count > 0) throw;
        }

        await ubus.CallAsync("file", "write", new Dictionary<string, object?>
        {
            ["path"] = "/etc/config/" + QosConfig,
            ["data"] = "",
            ["append"] = false,
            ["mode"] = 420,
        }, ct);

        await ubus.CallAsync("uci", "add", Args(
            ("config", QosConfig), ("type", type), ("values", values)), ct);
    }

    /// <summary>mac 為 null 時找 settings 節區，否則找對應 MAC 的 device 節區。</summary>
    private static JsonObject? QosSection(JsonObject root, string? mac)
    {
        foreach (var pair in root)
        {
            if (pair.Value is not JsonObject section) continue;
            var type = Str(section[".type"]);
            if (mac is null)
            {
                if (type.Equals("settings", StringComparison.OrdinalIgnoreCase)) return section;
                continue;
            }
            if (!type.Equals("device", StringComparison.OrdinalIgnoreCase)) continue;
            if (NormalizeMac(Str(section["mac"])).Equals(mac, StringComparison.OrdinalIgnoreCase))
                return section;
        }
        return null;
    }

    /// <summary>
    /// 確認路由器上有整形腳本與服務；被重置過就自動從程式內嵌的資源補回去。
    /// 補腳本不會動到任何流量，真正整形要等 ApplyQosAsync 才會發生。
    /// </summary>
    private static async Task<bool> EnsureQosScriptAsync(OpenWrtUbus ubus, CancellationToken ct)
    {
        // 比對版本而不是「檔案存在就好」：程式更新後腳本也會跟著換掉，
        // 否則舊腳本會一直留在路由器上，修正永遠不會生效。
        // 用 status（ACL 只放行 apply/clear/status/pairs 這幾個確切參數），
        // 腳本會在 status 的第一行印出 version=。
        try
        {
            var node = await ubus.CallAsync("file", "exec",
                new Dictionary<string, object?>
                {
                    ["command"] = QosScriptPath,
                    ["params"] = new[] { "status" },
                }, ct);
            if (Int(node?["code"] ?? 1) == 0 &&
                Str(node?["stdout"]).Contains("version=" + QosScriptVersion(), StringComparison.Ordinal))
                return true;
        }
        catch
        {
            // 檔案不存在或 ACL 未授權，往下重寫。
        }

        try
        {
            await ubus.CallAsync("file", "write", new Dictionary<string, object?>
            {
                ["path"] = QosScriptPath,
                ["data"] = ReadResource("likej-qos.sh"),
                ["append"] = false,
                ["mode"] = 493,
            }, ct);
        }
        catch
        {
            // 檔案寫不進去（ACL 未授權）就真的沒救了，直接回報。
            return false;
        }

        // 開機自動套用的 init 腳本只是加分項：ACL 不一定放行這條路徑的 exec，
        // 而且服務一旦 enable 過就會一直在。失敗不該讓整個功能回報成不可用。
        try
        {
            await ubus.CallAsync("file", "write", new Dictionary<string, object?>
            {
                ["path"] = "/etc/init.d/likej-qos",
                ["data"] = ReadResource("likej-qos.init"),
                ["append"] = false,
                ["mode"] = 493,
            }, ct);
            await ubus.CallAsync("file", "exec", new Dictionary<string, object?>
            {
                ["command"] = "/etc/init.d/likej-qos",
                ["params"] = new[] { "enable" },
            }, ct);
        }
        catch
        {
            // 略過：下面用實際執行結果確認腳本能不能用。
        }

        // 真正的成功標準：寫進去的腳本能跑，而且版本正確。
        try
        {
            var node = await ubus.CallAsync("file", "exec",
                new Dictionary<string, object?>
                {
                    ["command"] = QosScriptPath,
                    ["params"] = new[] { "status" },
                }, ct);
            return Int(node?["code"] ?? 1) == 0 &&
                   Str(node?["stdout"]).Contains("version=" + QosScriptVersion(), StringComparison.Ordinal);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>內嵌腳本裡宣告的 VERSION，用來判斷路由器上的版本是否一致。</summary>
    private static string QosScriptVersion()
    {
        foreach (var line in ReadResource("likej-qos.sh").Split('\n'))
        {
            var text = line.Trim();
            if (!text.StartsWith("VERSION=", StringComparison.Ordinal)) continue;
            return text["VERSION=".Length..].Trim().Trim('"');
        }
        return "";
    }

    private static string ReadResource(string name)
    {
        var assembly = typeof(OpenWrtProvider).Assembly;
        using var stream = assembly.GetManifestResourceStream(name);
        if (stream is null) return "";
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Replace("\r\n", "\n");
    }

    /// <summary>重新套用 tc 規則；腳本本身會做健康檢查，失敗時自動拆除整形。</summary>
    private static async Task<string?> ApplyQosAsync(OpenWrtUbus ubus, CancellationToken ct)
    {
        if (!await EnsureQosScriptAsync(ubus, ct))
            return "路由器上沒有流量整形腳本，且無法自動安裝（ACL 未授權）。請確認路由器已安裝 tc-full／kmod-sched-core／kmod-ifb，且 ACL 允許寫入 /etc。";

        try
        {
            var node = await ubus.CallAsync("file", "exec",
                new Dictionary<string, object?>
                {
                    ["command"] = QosScriptPath,
                    ["params"] = new[] { "apply" },
                }, ct);

            var code = Int(node?["code"] ?? 1);
            if (code != 0)
                return "套用限速失敗：" + Str(node?["stderr"]).Trim();
            return null;
        }
        catch (Exception ex)
        {
            return "套用限速失敗：" + ex.Message;
        }
    }

    // ------------------------------------------------------------------ ubus／uci 共用

    /// <summary>
    /// dnsmasq 的 dhcp-host 名稱只接受英文字母、數字與減號。空白、中文或符號會讓
    /// dnsmasq 啟動失敗，整個 LAN 拿不到 IP，所以寫入前一定要經過這裡。
    /// </summary>
    /// <summary>六組兩位十六進位，以冒號分隔。</summary>
    private static bool IsMacAddress(string mac) =>
        Regex.IsMatch(mac ?? "", @"^[0-9a-f]{2}(:[0-9a-f]{2}){5}$");

    private static string SanitizeHostName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";

        var chars = new System.Text.StringBuilder(raw.Length);
        foreach (var ch in raw.Trim())
        {
            if (char.IsAsciiLetterOrDigit(ch)) chars.Append(ch);
            else if (ch == '-' || ch == '_' || ch == '.' || ch == ' ') chars.Append('-');
            // 其他（中文、全形、標點）直接丟掉。
        }

        var text = System.Text.RegularExpressions.Regex.Replace(chars.ToString(), "-{2,}", "-");
        text = text.Trim('-', '.');
        if (text.Length > 63) text = text[..63].TrimEnd('-', '.');
        return text;
    }

    /// <summary>改完 dhcp 設定後確認 dnsmasq 真的還活著，避免把整個網路的 DHCP 弄掉。</summary>
    private static async Task<bool> DnsmasqAliveAsync(OpenWrtUbus ubus, CancellationToken ct)
    {
        try
        {
            var node = await ubus.CallAsync("rc", "list",
                new Dictionary<string, object?> { ["name"] = "dnsmasq" }, ct);
            if (node is not JsonObject map) return false;
            if (map["dnsmasq"] is not JsonObject entry) return false;
            // 明確要求 running=true。這個檢查的用途是「不確定就回滾」，
            // 查不到狀態時放行等於完全沒有保護（上次全網斷線就是這樣發生的）。
            return Bool(entry["running"]);
        }
        catch
        {
            return false;
        }
    }

    private static async Task<JsonObject> UciGetAsync(
        OpenWrtUbus ubus, string config, CancellationToken ct)
    {
        var node = await ubus.CallAsync("uci", "get",
            new Dictionary<string, object?> { ["config"] = config }, ct);
        return node?["values"] as JsonObject ?? new JsonObject();
    }

    /// <summary>像 likej_qos 這種「可能還不存在」的設定檔，讀不到就當成空的。</summary>
    private static async Task<JsonObject> TryUciGetAsync(
        OpenWrtUbus ubus, string config, CancellationToken ct)
    {
        try
        {
            return await UciGetAsync(ubus, config, ct);
        }
        catch
        {
            return new JsonObject();
        }
    }

    private static Task CommitAsync(OpenWrtUbus ubus, string config, CancellationToken ct) =>
        ubus.CallAsync("uci", "commit", new Dictionary<string, object?> { ["config"] = config }, ct);

    private static async Task ReloadAsync(
        OpenWrtUbus ubus, string service, string action, CancellationToken ct)
    {
        try
        {
            await ubus.CallAsync("rc", "init",
                new Dictionary<string, object?> { ["name"] = service, ["action"] = action }, ct);
        }
        catch
        {
            // 設定已寫入；服務重載失敗時下一個排程或重開會生效。
        }
    }

    private static Dictionary<string, object?> Args(params (string Key, object? Value)[] items)
    {
        var map = new Dictionary<string, object?>();
        foreach (var (key, value) in items) map[key] = value;
        return map;
    }

    private static JsonObject? FindSection(JsonObject config, string name, string? type = null)
    {
        foreach (var pair in config)
        {
            if (pair.Value is not JsonObject section) continue;
            if (type is not null &&
                !Str(section[".type"]).Equals(type, StringComparison.OrdinalIgnoreCase)) continue;
            if (Str(section["name"]).Equals(name, StringComparison.OrdinalIgnoreCase) ||
                Str(section[".name"]).Equals(name, StringComparison.OrdinalIgnoreCase))
                return section;
        }
        return null;
    }

    private static JsonObject? FindType(JsonObject config, string type)
    {
        foreach (var pair in config)
        {
            if (pair.Value is JsonObject section &&
                Str(section[".type"]).Equals(type, StringComparison.OrdinalIgnoreCase))
                return section;
        }
        return null;
    }

    private static JsonObject? FindHostSection(JsonObject dhcp, string mac)
    {
        foreach (var pair in dhcp)
        {
            if (pair.Value is not JsonObject section) continue;
            if (!Str(section[".type"]).Equals("host", StringComparison.OrdinalIgnoreCase)) continue;
            if (NormalizeMac(Str(section["mac"])).Equals(mac, StringComparison.OrdinalIgnoreCase))
                return section;
        }
        return null;
    }

    /// <summary>
    /// 所有「用 src_mac 擋掉對外」的 fw4 規則都算封鎖名單：本程式自己維護的 likej_blocklist，
    /// 以及手動加上的規則（例如相機的 block-camera）。這樣 LuCI／手改的封鎖也會出現在畫面上。
    /// </summary>
    private static IReadOnlyList<string> ReadBlocked(JsonObject firewall) =>
        BlockSections(firewall)
            .SelectMany(section => MacText(section["src_mac"])
                .Split(new[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries))
            .Select(NormalizeMac)
            .Where(m => m.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(m => m, StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>
    /// 找出所有「以 MAC 為條件、擋掉對外」的 REJECT 規則。
    /// 必須排除限時暫停（<see cref="PausePrefix"/>）：它同樣是 src_mac + REJECT，
    /// 若被當成封鎖名單，暫停中的裝置會顯示「已封鎖」，
    /// 而使用者按「解除封鎖」時會把暫停規則整條刪掉、留下孤兒的 cron 自動恢復行。
    /// </summary>
    private static List<JsonObject> BlockSections(JsonObject firewall)
    {
        var list = new List<JsonObject>();
        foreach (var pair in firewall)
        {
            if (pair.Value is not JsonObject section) continue;
            if (!Str(section[".type"]).Equals("rule", StringComparison.OrdinalIgnoreCase)) continue;
            if (Str(section["enabled"]) == "0") continue;
            if (!Str(section["target"]).Equals("REJECT", StringComparison.OrdinalIgnoreCase)) continue;
            if (MacText(section["src_mac"]).Trim().Length == 0) continue;
            // 只認「lan → 外網」的規則；沒有 dest 的 REJECT 會連內網一起擋，不是封鎖名單語意。
            if (!Str(section["dest"]).Equals("wan", StringComparison.OrdinalIgnoreCase)) continue;
            // 沒有 src 的規則會被 fw4 放進 output_wan（路由器自己發出的流量），
            // 對 LAN→WAN 的轉發毫無作用；把它算成封鎖會讓畫面顯示「已封鎖」但其實沒擋。
            if (Str(section["src"]).Length == 0) continue;
            if (Str(section[".name"]).StartsWith(PausePrefix, StringComparison.Ordinal)) continue;
            list.Add(section);
        }
        return list;
    }

    private static bool ContainsMac(JsonObject section, string mac) =>
        MacText(section["src_mac"])
            .Split(new[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(NormalizeMac)
            .Any(m => m.Equals(mac, StringComparison.OrdinalIgnoreCase));

    private static List<string> MacsOf(JsonObject section) =>
        MacText(section["src_mac"])
            .Split(new[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(NormalizeMac)
            .Where(m => m.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>
    /// uci 的清單選項（LuCI 用 add_list 寫的、或手寫的 list src_mac）在 ubus 會是 JSON 陣列。
    /// 直接給 Str() 會拿到空字串，該條封鎖規則就從畫面上消失、也解除不掉。
    /// </summary>
    private static string MacText(JsonNode? node) =>
        node is JsonArray array
            ? string.Join(" ", array.Select(Str))
            : Str(node);

    private static JsonObject? FindInterface(JsonArray interfaces, string name) =>
        interfaces.OfType<JsonObject>().FirstOrDefault(
            o => Str(o["interface"]).Equals(name, StringComparison.OrdinalIgnoreCase));

    private static string FirstAddress(JsonObject? iface)
    {
        if (iface?["ipv4-address"] is JsonArray addresses && addresses.Count > 0)
            return Str((addresses[0] as JsonObject)?["address"]);
        return "";
    }

    private static int PrefixOf(JsonObject? iface)
    {
        if (iface?["ipv4-address"] is JsonArray addresses && addresses.Count > 0)
        {
            var prefix = Int((addresses[0] as JsonObject)?["mask"]);
            return prefix is > 0 and <= 32 ? prefix : 24;
        }
        return 24;
    }

    private static bool InLanSubnet(string ip, string lanIp, int prefix)
    {
        var cleanLan = lanIp.Split('/')[0].Trim();
        if (!IPAddress.TryParse(ip, out var addr) || !IPAddress.TryParse(cleanLan, out var lan))
            return false;
        if (addr.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork ||
            lan.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            return false;
        var mask = IPAddress.Parse(MaskFromPrefix(prefix is >= 1 and <= 32 ? prefix : 24)).GetAddressBytes();
        var a = addr.GetAddressBytes();
        var b = lan.GetAddressBytes();
        for (var i = 0; i < 4; i++)
            if ((a[i] & mask[i]) != (b[i] & mask[i])) return false;
        return true;
    }

    private static string MaskFromPrefix(int prefix)
    {
        var mask = prefix <= 0 ? 0u : 0xFFFFFFFFu << (32 - prefix);
        return ((mask >> 24) & 255) + "." + ((mask >> 16) & 255) + "." + ((mask >> 8) & 255) + "." + (mask & 255);
    }

    private static string ProtoText(string proto) => proto.ToLowerInvariant() switch
    {
        "pppoe" => "PPPoE",
        "dhcp" or "dhcpv6" => "DHCP",
        "static" => "固定 IP",
        _ => proto,
    };

    private static string ProtocolUci(string protocol) => protocol.Trim().ToLowerInvariant() switch
    {
        "both" or "tcp/udp" or "tcp+udp" or "all" => "tcp udp",
        "udp" => "udp",
        _ => "tcp",
    };

    private static string ProtocolText(string proto)
    {
        var text = (proto ?? "").ToLowerInvariant();
        if (text.Contains(' ') || text.Contains(',')) return "Both";
        return text switch
        {
            "udp" => "UDP",
            "tcp" => "TCP",
            "all" => "Both",
            _ => proto is null || proto.Length == 0 ? "TCP" : proto,
        };
    }

    private static string NormalizeMac(string raw)
    {
        var hex = new string((raw ?? "").Where(Uri.IsHexDigit).ToArray()).ToLowerInvariant();
        if (hex.Length != 12) return "";
        return string.Join(":", Enumerable.Range(0, 6).Select(i => hex.Substring(i * 2, 2)));
    }

    private static string CleanName(string raw)
    {
        var name = (raw ?? "").Trim();
        if (name.EndsWith(".lan", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
        return name;
    }

    private static string LocalIp(string lanIp)
    {
        var candidates = new List<(string Ip, bool Gateway, bool Subnet, int TypeRank)>();
        foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up ||
                ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback) continue;
            var props = ni.GetIPProperties();
            var hasGateway = props.GatewayAddresses.Any(g =>
                g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
                !g.Address.Equals(IPAddress.Any));
            var rank = ni.NetworkInterfaceType switch
            {
                System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211 => 2,
                System.Net.NetworkInformation.NetworkInterfaceType.Ethernet => 2,
                _ => 0,
            };
            foreach (var ua in props.UnicastAddresses)
            {
                if (ua.Address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) continue;
                var ip = ua.Address.ToString();
                candidates.Add((ip, hasGateway, SameSubnet(ip, lanIp), rank));
            }
        }
        return candidates
            .OrderByDescending(c => c.Subnet)
            .ThenByDescending(c => c.Gateway)
            .ThenByDescending(c => c.TypeRank)
            .Select(c => c.Ip)
            .FirstOrDefault() ?? "";
    }

    private static bool SameSubnet(string a, string b)
    {
        var pa = a.Split('.');
        var pb = b.Split('.');
        return pa.Length == 4 && pb.Length == 4 && pa[0] == pb[0] && pa[1] == pb[1] && pa[2] == pb[2];
    }

    // ------------------------------------------------------------------ crontab

    /// <summary>
    /// 讀 /etc/crontabs/root。檔案不存在時回空字串（正常：還沒有人排程）。
    /// 但「讀得到路徑、卻讀不到內容」必須丟例外：呼叫端是整份覆寫，
    /// 若把讀取失敗當成空字串，使用者的其他 cron（例如系統排程）會被清光。
    /// </summary>
    private static async Task<string> ReadCrontabAsync(OpenWrtUbus ubus, CancellationToken ct)
    {
        // 先用 stat 分辨「檔案不存在」與「讀取失敗」。ubus 的 file.read 對兩者都可能回 6，
        // 只有 file.stat 的 4（NOT_FOUND）才代表真的沒有這個檔案。
        try
        {
            await ubus.CallAsync("file", "stat",
                new Dictionary<string, object?> { ["path"] = CrontabPath }, ct);
        }
        catch (Exception ex) when (OpenWrtUbus.IsNotFound(ex))
        {
            return "";
        }

        var node = await ubus.CallAsync("file", "read",
            new Dictionary<string, object?> { ["path"] = CrontabPath }, ct);
        if (node is not JsonObject read || read["data"] is null)
            throw new InvalidOperationException("讀不到路由器上的 crontab（file read 沒有內容）");
        return Str(read["data"]);
    }

    private static async Task WriteCrontabAsync(OpenWrtUbus ubus, string text, CancellationToken ct)
    {
        await ubus.CallAsync("file", "write", new Dictionary<string, object?>
        {
            ["path"] = CrontabPath,
            ["data"] = text,
        }, ct);
        await ReloadAsync(ubus, "cron", "restart", ct);
    }

    private static List<string> StripReboot(string text)
    {
        var lines = (text ?? "").Replace("\r", "").Split('\n').ToList();
        var index = lines.FindIndex(l => l.Trim() == RebootMarker);
        if (index >= 0)
        {
            lines.RemoveAt(index);
            if (index < lines.Count) lines.RemoveAt(index);
        }
        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1])) lines.RemoveAt(lines.Count - 1);
        return lines;
    }

    /// <summary>取 uci 選項的第一個值；清單型選項是陣列，一般選項是字串。</summary>
    private static string FirstValue(JsonNode? node)
    {
        if (node is JsonArray array && array.Count > 0) return Str(array[0]);
        return Str(node);
    }

    private static long Long(JsonNode? node) => OpenWrtUbus.Long(node);
    private static int Int(JsonNode? node) => OpenWrtUbus.Int(node);
    private static bool Bool(JsonNode? node) => OpenWrtUbus.Bool(node);
    private static string Str(JsonNode? node) => OpenWrtUbus.Str(node);
}
