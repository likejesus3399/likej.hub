using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

public static class RouterData
{
    private const long SweepMs = 15 * 60_000L;

    private static long _lastSweep;
    private static readonly ConcurrentDictionary<string, string> KnownIp = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, byte> KnownMacs = new(StringComparer.OrdinalIgnoreCase);

    public static async Task<RouterInfo> LoadAsync(RouterConfig card, CancellationToken ct = default)
    {
        var baseUrl = string.IsNullOrWhiteSpace(card.Url) ? "http://192.168.1.1" : card.Url.Trim().TrimEnd('/');
        var session = await DlinkHnap.LoginAsync(baseUrl,
            string.IsNullOrWhiteSpace(card.User) ? "Admin" : card.User,
            card.Password, ct);

        async Task<string> Call(string action, string inner = "")
        {
            try
            {
                return await DlinkHnap.CallAsync(baseUrl, session, action, inner, ct);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                return "";
            }
        }

        var wanStatus = await Call("GetWanStatus");
        var wan = await Call("GetWanSettings");
        var lan = await Call("GetRouterLanSettings");
        var dev = await Call("GetConnectedDevices");
        var stats = await Call("GetClientStats");
        var dhcp = await Call("GetClientInfo");
        var net = await Call("GetNetworkStats");
        var wifi = await Call("GetWLanRadioSettings", "<RadioID>2.4GHZ</RadioID>");
        var wifi5 = await Call("GetWLanRadioSettings", "<RadioID>5GHZ</RadioID>");
        var sec24 = await Call("GetWLanRadioSecurity", "<RadioID>2.4GHZ</RadioID>");
        var sec5 = await Call("GetWLanRadioSecurity", "<RadioID>5GHZ</RadioID>");
        var filters = await Call("GetMACFilters");

        // 介面累計流量：WAN 才能算出對外總量，LAN／Wi-Fi 用來對照。
        RouterTraffic.Remember(baseUrl, card, session);
        var traffic = await RouterTraffic.ReadAsync(baseUrl, session, ct);
        var routerArp = await DlinkPauseAdmin.ReadRouterArpAsync(baseUrl, session, ct);

        var lanIp = DlinkHnap.Tag(lan, "RouterIPAddress") ?? "";

        // 路由器的 DHCP 用戶端清單有 IP，但 Wi-Fi 用戶端常常不在這台電腦的 ARP 表裡，
        // 只用 ARP 會讓裝置顯示成「IP ?」。這裡把路由器的租約位址當備援。
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var macs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var wireless = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        var leaseIp = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var leaseNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var ssid24 = (DlinkHnap.Tag(wifi, "SSID") ?? "").Trim();
        var ssid5 = (DlinkHnap.Tag(wifi5, "SSID") ?? "").Trim();
        var clientBand = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var clientGen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var b in DlinkHnap.Blocks(dhcp, "ClientInfo"))
        {
            var mac = (DlinkHnap.Tag(b, "MacAddress") ?? "").Trim();
            var ip = (DlinkHnap.Tag(b, "IPv4Address") ?? "").Trim();
            if (mac.Length == 0) continue;
            var key = mac.ToLowerInvariant();
            macs[key] = mac.ToUpperInvariant();
            if (IPAddress.TryParse(ip, out _)) leaseIp[key] = ip;

            // GetClientInfo 的 Type／Band 會標明用戶端目前是 2.4G 或 5G 的 Wi-Fi 連線。
            var type = (DlinkHnap.Tag(b, "Type") ?? "").Trim();
            if (type.StartsWith("WiFi", StringComparison.OrdinalIgnoreCase))
            {
                wireless[key] = true;
                var leaseBand = ParseWifiBand((DlinkHnap.Tag(b, "Band") ?? "") + " " + type);
                if (leaseBand.Length > 0) clientBand[key] = leaseBand;
            }

            // 路由器上的自訂名稱存在 NickName，優先於裝置自己回報的名稱。
            var nick = DecodeName(DlinkHnap.Tag(b, "NickName") ?? "");
            var device = DecodeName(DlinkHnap.Tag(b, "DeviceName") ?? "");
            if (nick.Length > 0) leaseNames[key] = nick;
            else if (device.Length > 0) leaseNames[key] = device;
        }


        foreach (var b in DlinkHnap.Blocks(dev, "ConnectedClient"))
        {
            var mac = (DlinkHnap.Tag(b, "MacAddress") ?? "").Trim();
            if (mac.Length == 0) continue;
            var key = mac.ToLowerInvariant();
            macs[key] = mac.ToUpperInvariant();

            var name = (DlinkHnap.Tag(b, "DeviceName") ?? "").Trim();
            if (name.Length > 0 && !name.Equals("(unknown)", StringComparison.OrdinalIgnoreCase) &&
                !name.Equals("Unknown", StringComparison.OrdinalIgnoreCase))
                names[key] = name;

            var port = DlinkHnap.Tag(b, "PortName") ?? "";
            var isWlan = string.Equals(DlinkHnap.Tag(b, "Wireless"), "true", StringComparison.OrdinalIgnoreCase) ||
                         port.Contains("WLAN", StringComparison.OrdinalIgnoreCase);
            if (isWlan)
            {
                wireless[key] = true;
                var gen = ParseWifiGen(port);
                if (gen.Length > 0) clientGen[key] = gen;
            }
            var deviceBand = ParseWifiBand(DlinkHnap.Tag(b, "Band") ?? "");
            if (deviceBand.Length > 0) clientBand[key] = deviceBand;
        }

        // 有些 DIR-822 韌體的 GetConnectedDevices／GetClientStats 會回空清單，
        // 但 GetClientInfo 仍有目前配發的 DHCP 用戶端；清單以租約補齊，
        // 在線與否再依 ARP／探測結果判定。DHCP 清單裡的名稱優先顯示。
        foreach (var (key, name) in leaseNames) names[key] = name;

        var links = new Dictionary<string, (double In, double Out, int Signal)>(StringComparer.OrdinalIgnoreCase);
        foreach (var b in DlinkHnap.Blocks(stats, "ClientStat"))
        {
            var mac = (DlinkHnap.Tag(b, "MacAddress") ?? "").Trim();
            if (mac.Length == 0) continue;
            var key = mac.ToLowerInvariant();
            macs[key] = mac.ToUpperInvariant();

            if (string.Equals(DlinkHnap.Tag(b, "Wireless"), "true", StringComparison.OrdinalIgnoreCase))
                wireless[key] = true;

            var value = (
                In: double.TryParse(DlinkHnap.Tag(b, "LinkSpeedIn"), out var inSpeed) ? inSpeed : 0,
                Out: double.TryParse(DlinkHnap.Tag(b, "LinkSpeedOut"), out var outSpeed) ? outSpeed : 0,
                Signal: int.TryParse(DlinkHnap.Tag(b, "SignalStrength"), out var signal) ? signal : 0);

            if (!links.TryGetValue(key, out var prev) || value.Signal > prev.Signal) links[key] = value;
        }

        var selfIp = LocalIp(lanIp);
        var selfMac = MacForIp(selfIp).ToLowerInvariant();
        // 本機的網卡接在路由器 LAN 時，即使路由器回報的清單漏掉它，也至少納入本機。
        if (selfIp.Length > 0 && selfMac.Length > 0 && SameSubnet(selfIp, lanIp))
        {
            macs[selfMac] = selfMac.ToUpperInvariant();
            if (!names.TryGetValue(selfMac, out var selfName) || string.IsNullOrWhiteSpace(selfName))
                names[selfMac] = Environment.MachineName;
            if (!wireless.ContainsKey(selfMac))
                wireless[selfMac] = IsWirelessIp(selfIp);
        }

        // 全網段掃描只用來發現新裝置；已看過的裝置只探測已知 IP。
        var now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        var newMac = macs.Keys.Any(k => !KnownMacs.ContainsKey(k));
        Dictionary<string, int> alive;
        if (lanIp.Length > 0 && (newMac || now - _lastSweep > SweepMs))
        {
            alive = await SweepAsync(lanIp, ct);
        }
        else
        {
            var targets = KnownIp.Values.Concat(leaseIp.Values)
                .Concat(routerArp?.Values ?? Enumerable.Empty<string>())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(ip => ip != lanIp && ip != selfIp)
                .ToList();
            alive = targets.Count == 0
                ? new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                : await ProbeManyAsync(targets, 800, 16, ct);
        }
        if (selfIp.Length > 0) alive[selfIp] = 128;

        var arp = ReadArpTable();

        foreach (var (mac, ip) in arp)
            if (macs.ContainsKey(mac)) KnownIp[mac] = ip;

        foreach (var key in KnownMacs.Keys)
            if (!macs.ContainsKey(key)) KnownMacs.TryRemove(key, out _);
        foreach (var key in macs.Keys) KnownMacs[key] = 1;
        foreach (var key in KnownIp.Keys)
            if (!macs.ContainsKey(key)) KnownIp.TryRemove(key, out _);

        var baseClients = new List<RouterClient>();
        foreach (var key in macs.Keys)
        {
            var isWifi = wireless.TryGetValue(key, out var w) && w;
            var ip = arp.TryGetValue(key, out var arpIp)
                ? arpIp
                : routerArp is not null && routerArp.TryGetValue(key, out var routerIp)
                    ? routerIp
                    : leaseIp.TryGetValue(key, out var lease) ? lease : (key == selfMac ? selfIp : "");
            // HNAP 的 Wi-Fi 關聯清單（Realtek runtime）在斷線後可能殘留；
            // 先看實際探測結果，再用路由器 ARP 即時清單補強（封鎖 ICMP 的連線裝置），
            // 自訂 API 不可用時才退回 HNAP 關聯資訊。
            var online = key == selfMac ||
                         (ip.Length > 0 && alive.ContainsKey(ip)) ||
                         (routerArp is not null ? routerArp.ContainsKey(key) : isWifi);
            if (online && ip.Length > 0) KnownIp[key] = ip;
            links.TryGetValue(key, out var link);
            var band = isWifi && clientBand.TryGetValue(key, out var b) ? b : "";
            var ssid = band switch
            {
                "5G" => ssid5,
                "2.4G" => ssid24,
                _ => "",
            };
            var wifiGen = isWifi && clientGen.TryGetValue(key, out var g) ? g : "";
            baseClients.Add(new RouterClient(
                Name: names.GetValueOrDefault(key, ""),
                Mac: macs[key],
                Ip: ip,
                Wireless: isWifi,
                Online: online,
                LinkIn: link.In,
                LinkOut: link.Out,
                Signal: link.Signal,
                Ssid: isWifi ? ssid : "",
                Band: band,
                WifiGen: wifiGen));
        }

        DeviceHistory.Observe(
            baseClients.ToDictionary(c => c.Mac.ToLowerInvariant(), c => c.Online),
            baseClients
                .Where(c => c.Ip.Length > 0)
                .GroupBy(c => c.Mac.ToLowerInvariant())
                .ToDictionary(g => g.Key, g => g.First().Ip),
            card.Id,
            baseClients
                .GroupBy(c => c.Mac.ToLowerInvariant())
                .ToDictionary(g => g.Key, g => g.First().Wireless),
            wifi: baseClients
                .Where(c => c.Online && c.Wireless)
                .GroupBy(c => c.Mac.ToLowerInvariant())
                .ToDictionary(
                    g => g.Key,
                    g =>
                    {
                        var c = g.First();
                        return (Ssid: c.Ssid, Band: c.Band, WifiGen: c.WifiGen);
                    },
                    StringComparer.OrdinalIgnoreCase));

        var hints = await DeviceHints.HintsForAsync(baseClients, ct);
        var clients = baseClients.Select(c =>
        {
            var presence = DeviceHistory.Of(c.Mac, card.Id);
            var row = c with
            {
                LastIp = c.Ip.Length > 0 ? c.Ip : presence?.LastIp ?? "",
                LastOnline = presence?.LastOnline ?? 0,
                LastOffline = presence?.LastOffline ?? 0,
                LastWireless = c.Wireless ? true : presence?.LastWireless,
                LastSsid = presence?.LastSsid ?? "",
                LastBand = presence?.LastBand ?? "",
                LastWifiGen = presence?.LastWifiGen ?? "",
            };

            if (!hints.TryGetValue(c.Mac.ToLowerInvariant(), out var h)) return row;
            return row with { Alias = h.Alias, Type = h.Type, Os = h.Os, Sure = h.Sure };
        }).OrderByDescending(c => c.Wireless)
          .ThenByDescending(c => c.Online)
          .ThenByDescending(c => c.Signal)
          .ThenByDescending(c => c.LinkIn)
          .ThenBy(c => c.BestName, StringComparer.OrdinalIgnoreCase)
          .ToList();


        long lanRx = 0, lanTx = 0, wlanRx = 0, wlanTx = 0;
        foreach (var b in DlinkHnap.Blocks(net, "NetworkStats"))
        {
            var port = DlinkHnap.Tag(b, "PortName") ?? "";
            var rx = long.TryParse(DlinkHnap.Tag(b, "BytesReceived"), out var r) ? r : 0;
            var tx = long.TryParse(DlinkHnap.Tag(b, "BytesSent"), out var t) ? t : 0;
            if (port.Contains("WLAN", StringComparison.OrdinalIgnoreCase) ||
                port.Contains("Wireless", StringComparison.OrdinalIgnoreCase))
            {
                wlanRx += rx; wlanTx += tx;
            }
            else
            {
                lanRx += rx; lanTx += tx;
            }
        }

        var dns = string.Join(" / ", new[] { DlinkHnap.Tag(wan, "Primary"), DlinkHnap.Tag(wan, "Secondary") }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
        var channel = DlinkHnap.Tag(wifi, "Channel") ?? "";

        // DIR-822 是雙頻機，韌體用 RadioID 分辨 2.4G / 5G；兩邊的 SSID 與加密可以不同。
        // "WPAORWPA2-PSK"、"TKIPORAES" 是韌體把 "/" 寫成 "OR" 的結果。
        static string FriendlySecurity(string xml)
        {
            var type = (DlinkHnap.Tag(xml, "Type") ?? "").Trim().Replace("OR", "/");
            var enc = (DlinkHnap.Tag(xml, "Encryption") ?? "").Trim().Replace("ORA", "/A");
            return string.Join(" · ", new[] { type, enc }.Where(s => s.Length > 0));
        }

        static RouterRadio MakeRadio(string band, string settings, string security)
        {
            var ch = (DlinkHnap.Tag(settings, "Channel") ?? "").Trim();
            return new RouterRadio(
                band,
                (DlinkHnap.Tag(settings, "SSID") ?? "").Trim(),
                (DlinkHnap.Tag(settings, "Mode") ?? "").Trim(),
                ch == "0" ? "自動" : ch,
                (DlinkHnap.Tag(settings, "TXPower") ?? "").Trim(),
                string.Equals(DlinkHnap.Tag(settings, "Enabled"), "true", StringComparison.OrdinalIgnoreCase),
                FriendlySecurity(security),
                string.Equals(DlinkHnap.Tag(settings, "SSIDBroadcast"), "true", StringComparison.OrdinalIgnoreCase));
        }

        var radios = new[]
        {
            MakeRadio("2.4G", wifi, sec24),
            MakeRadio("5G", wifi5, sec5),
        }.Where(r => r.Ssid.Length > 0 || r.Enabled).ToArray();

        return new RouterInfo
        {
            WanIp = DlinkHnap.Tag(wan, "IPAddress") ?? "",
            WanState = DlinkHnap.Tag(wanStatus, "Status") ?? "",
            WanType = DlinkHnap.Tag(wan, "Type") ?? "",
            Gateway = DlinkHnap.Tag(wan, "Gateway") ?? "",
            Dns = dns,
            HostName = DlinkHnap.Tag(wan, "HostName") ?? "",
            LanIp = lanIp,
            Mask = DlinkHnap.Tag(lan, "RouterSubnetMask") ?? "",
            Dhcp = string.Equals(DlinkHnap.Tag(lan, "DHCPServerEnabled"), "true", StringComparison.OrdinalIgnoreCase),
            RouterMac = DlinkHnap.Tag(lan, "RouterMACAddress") ?? "",
            Ssid = DlinkHnap.Tag(wifi, "SSID") ?? "",
            WifiMode = DlinkHnap.Tag(wifi, "Mode") ?? "",
            Channel = channel == "0" ? "自動" : channel,
            TxPower = DlinkHnap.Tag(wifi, "TXPower") ?? "",
            Radios = radios,
            LanRx = lanRx,
            LanTx = lanTx,
            WlanRx = wlanRx,
            WlanTx = wlanTx,
            Clients = clients,
            FilterEnabled = string.Equals(DlinkHnap.Tag(filters, "Enabled"), "true", StringComparison.OrdinalIgnoreCase),
            // 韌體的 IsAllowList 是反的：封鎖清單（policy=DROP）時它回 true，白名單時回 false。
            AllowList = !string.Equals(DlinkHnap.Tag(filters, "IsAllowList"), "true", StringComparison.OrdinalIgnoreCase),
            MacFilters = Regex.Matches(filters, "<string>(.*?)</string>", RegexOptions.Singleline)
                .Select(m => m.Groups[1].Value).ToList(),
            SelfIp = selfIp,
            Traffic = traffic,
        };
    }

    private static async Task<Dictionary<string, int>> SweepAsync(string lanIp, CancellationToken ct)
    {
        _lastSweep = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        var parts = lanIp.Split('.');
        if (parts.Length < 3) return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var prefix = string.Join(".", parts.Take(3));
        var ips = Enumerable.Range(1, 254).Select(i => prefix + "." + i);
        return await ProbeManyAsync(ips, 600, 64, ct);
    }

    private static async Task<Dictionary<string, int>> ProbeManyAsync(IEnumerable<string> ips, int timeoutMs, int parallelism, CancellationToken ct)
    {
        var result = new ConcurrentDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        using var gate = new SemaphoreSlim(parallelism);
        var tasks = ips.Select(async ip =>
        {
            await gate.WaitAsync(ct);
            try
            {
                ct.ThrowIfCancellationRequested();
                var ttl = await PingTtlAsync(ip, timeoutMs);
                if (ttl.HasValue) result[ip] = ttl.Value;
            }
            finally
            {
                gate.Release();
            }
        });
        await Task.WhenAll(tasks);
        return new Dictionary<string, int>(result, StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<int?> PingTtlAsync(string ip, int timeoutMs)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(ip, timeoutMs);
            if (reply.Status == IPStatus.Success) return reply.Options?.Ttl ?? 64;
        }
        catch
        {
            // 主機不在、逾時或無法解析都當成沒回應
        }
        return null;
    }

    private static Dictionary<string, string> ReadArpTable()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var p = Process.Start(new ProcessStartInfo("arp", "-a")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
            });
            if (p == null) return map;
            var text = p.StandardOutput.ReadToEnd();
            p.WaitForExit(3000);
            foreach (Match m in Regex.Matches(text, @"(\d{1,3}(?:\.\d{1,3}){3})\s+([0-9a-fA-F]{2}(?:[-:][0-9a-fA-F]{2}){5})"))
            {
                var ip = m.Groups[1].Value;
                var mac = m.Groups[2].Value.Replace('-', ':').ToLowerInvariant();
                if (mac == "00:00:00:00:00:00" || mac == "ff:ff:ff:ff:ff:ff") continue;
                map[mac] = ip;
            }
        }
        catch
        {
            // arp 指令不可用時退回「無法判斷」，不要把所有裝置都當成有線
        }
        return map;
    }

    private static string ParseWifiBand(string text)
    {
        var t = (text ?? "").ToLowerInvariant();
        if (t.Contains("5g") || t.Contains("5ghz")) return "5G";
        if (t.Contains("2.4g") || t.Contains("2.4ghz")) return "2.4G";
        return "";
    }

    private static string ParseWifiGen(string port)
    {
        var t = (port ?? "").ToLowerInvariant();
        if (t.Contains("802.11be")) return "Wi-Fi 7";
        if (t.Contains("802.11ax")) return "Wi-Fi 6";
        if (t.Contains("802.11ac")) return "Wi-Fi 5";
        if (t.Contains("802.11n")) return "Wi-Fi 4";
        return "";
    }

    private static string DecodeName(string value)
    {
        var raw = value.Trim();
        if (raw.Length == 0) return "";
        if (raw.Equals("(unknown)", StringComparison.OrdinalIgnoreCase) ||
            raw.Equals("Unknown", StringComparison.OrdinalIgnoreCase)) return "";
        try
        {
            return Uri.UnescapeDataString(raw).Trim();
        }
        catch
        {
            return raw;
        }
    }

    private static string LocalIp(string lanIp)
    {
        var candidates = new List<(string Ip, bool Gateway, bool Subnet, int TypeRank)>();
        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up ||
                ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            var props = ni.GetIPProperties();
            var hasGateway = props.GatewayAddresses.Any(g =>
                g.Address.AddressFamily == AddressFamily.InterNetwork &&
                !g.Address.Equals(IPAddress.Any));
            var rank = ni.NetworkInterfaceType switch
            {
                NetworkInterfaceType.Wireless80211 => 2,
                NetworkInterfaceType.Ethernet => 2,
                _ => 0,
            };
            foreach (var ua in props.UnicastAddresses)
            {
                if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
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

    private static bool IsWirelessIp(string ip)
    {
        if (ip.Length == 0) return false;
        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up ||
                ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            if (!ni.GetIPProperties().UnicastAddresses.Any(a => a.Address.ToString() == ip)) continue;
            return ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211;
        }
        return false;
    }

    private static string MacForIp(string ip)
    {
        if (ip.Length == 0) return "";
        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up ||
                ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            if (!ni.GetIPProperties().UnicastAddresses.Any(a => a.Address.ToString() == ip)) continue;
            var bytes = ni.GetPhysicalAddress().GetAddressBytes();
            if (bytes.Length == 6) return string.Join(":", bytes.Select(b => b.ToString("x2")));
        }
        return "";
    }
}
