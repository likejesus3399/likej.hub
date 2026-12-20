using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 路由器只給 MAC／名稱，沒有裝置類型。這裡只用裝置自己回報的主機名（PTR）、
/// ping TTL、常見服務埠來辨識；不使用路由器上可能被手動改過的名稱。
/// 結果依 MAC 快取（有結果 7 天、沒結果 30 分鐘後重試）。
/// </summary>
public static class DeviceHints
{
    private const long RecheckMs = 7L * 24 * 60 * 60 * 1000;
    private const long RetryBlankMs = 30L * 60 * 1000;
    // 4：名稱推測（含 pixel/desktop-/…）改為 Sure=false，舊快取的推測要作廢。
    // 5：加入 dnsmasq 的 DHCP vendor class（Android/Windows/Linux），舊快取沒有這項。
    private const int CacheVersion = 5;

    private static readonly int[] Ports =
    {
        22, 139, 445, 515, 548, 554, 631, 1883, 3389,
        5000, 5001, 5555, 8008, 8009, 9100, 32400, 62078,
    };

    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly Dictionary<string, DeviceHint> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static bool _loaded;

    private sealed class FileModel
    {
        [JsonPropertyName("_version")] public int FileVersion { get; set; }
        [JsonPropertyName("devices")] public Dictionary<string, DeviceHint> Devices { get; set; } = new();
    }

    private sealed record Probe(int? Ttl, HashSet<int> Ports, string Ptr);

    /// <summary>刪除單一 MAC 的裝置辨識快取，之後重新上線會重新探測。</summary>
    public static async Task ForgetAsync(string mac)
    {
        var key = (mac ?? "").Trim().ToLowerInvariant();
        if (key.Length == 0) return;
        await Gate.WaitAsync();
        try
        {
            Load();
            if (Cache.Remove(key)) Save();
        }
        finally
        {
            Gate.Release();
        }
    }

    public static async Task<Dictionary<string, DeviceHint>> HintsForAsync(
        IReadOnlyList<RouterClient> clients, CancellationToken ct = default,
        IReadOnlyDictionary<string, string>? dhcpVendors = null)
    {
        var now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        var result = new Dictionary<string, DeviceHint>(StringComparer.OrdinalIgnoreCase);
        var known = new Dictionary<string, DeviceHint>(StringComparer.OrdinalIgnoreCase);
        var todo = new List<(RouterClient Client, string Key, DeviceHint? Cached)>();

        // 鎖只保護快取本身。探測一台裝置可能要好幾秒（connect 逾時、mDNS 掃描），
        // 拿著鎖做的話整個完整刷新都會被卡住，畫面看起來像當掉。
        await Gate.WaitAsync(ct);
        try
        {
            Load();
            foreach (var c in clients)
            {
                var key = c.Mac.ToLowerInvariant();
                var cached = Cache.GetValueOrDefault(key);
                if (cached is not null)
                {
                    result[key] = cached;
                    known[key] = cached;
                }
                if (!c.Online || string.IsNullOrWhiteSpace(c.Ip)) continue;
                var stale = cached == null ||
                    (string.IsNullOrWhiteSpace(cached.Type) && now - cached.Checked > RetryBlankMs) ||
                    now - cached.Checked > RecheckMs;
                if (stale) todo.Add((c, key, cached));
            }
        }
        finally
        {
            Gate.Release();
        }

        if (todo.Count == 0) return result;

        // 這裡刻意在鎖外：兩個呼叫同時探測同一批裝置只是重複一次，結果一致；
        // 比起來回搶鎖、讓 UI 等好幾秒才是真正的問題。
        var discoveryTask = LanDiscovery.ScanAsync(TimeSpan.FromSeconds(3), ct);
        var probes = await ProbeAllAsync(todo.Select(t => t.Client).ToList(), ct);
        var discovery = await discoveryTask;

        await Gate.WaitAsync(ct);
        try
        {
            foreach (var (client, key, cached) in todo)
            {
                if (!probes.TryGetValue(client.Ip, out var p)) continue;
                var fresh = Classify(p.Ptr, p.Ttl, p.Ports, discovery.GetValueOrDefault(client.Ip),
                    dhcpVendors?.GetValueOrDefault(client.Mac.ToLowerInvariant()) ?? "");
                var old = Cache.GetValueOrDefault(key) ?? cached;
                var merged = fresh with
                {
                    Alias = string.IsNullOrWhiteSpace(fresh.Alias) ? old?.Alias ?? "" : fresh.Alias,
                    Type = string.IsNullOrWhiteSpace(fresh.Type) ? old?.Type ?? "" : fresh.Type,
                    Os = string.IsNullOrWhiteSpace(fresh.Os) ? old?.Os ?? "" : fresh.Os,
                    Sure = !string.IsNullOrWhiteSpace(fresh.Type) ? fresh.Sure : old?.Sure ?? true,
                    Checked = now,
                };
                result[key] = merged;
                Cache[key] = merged;
            }
            Save();
        }
        finally
        {
            Gate.Release();
        }

        return result;
    }

    private static async Task<Dictionary<string, Probe>> ProbeAllAsync(List<RouterClient> targets, CancellationToken ct)
    {
        var map = new ConcurrentDictionary<string, Probe>(StringComparer.OrdinalIgnoreCase);
        using var gate = new SemaphoreSlim(6);
        await Task.WhenAll(targets.Select(async c =>
        {
            await gate.WaitAsync(ct);
            try
            {
                map[c.Ip] = await ProbeAsync(c.Ip, ct);
            }
            finally
            {
                gate.Release();
            }
        }));
        return new Dictionary<string, Probe>(map, StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<Probe> ProbeAsync(string ip, CancellationToken ct)
    {
        var ttlTask = PingTtlAsync(ip, ct);
        var ptrTask = PtrNameAsync(ip, ct);
        var portsTask = OpenPortsAsync(ip, ct);
        await Task.WhenAll(ttlTask, ptrTask, portsTask);
        return new Probe(await ttlTask, await portsTask, await ptrTask);
    }

    private static async Task<int?> PingTtlAsync(string ip, CancellationToken ct)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(ip, 1000);
            ct.ThrowIfCancellationRequested();
            if (reply.Status == IPStatus.Success) return reply.Options?.Ttl ?? 64;
        }
        catch
        {
            // 沒回應
        }
        return null;
    }

    private static async Task<string> PtrNameAsync(string ip, CancellationToken ct)
    {
        try
        {
            var entry = await Dns.GetHostEntryAsync(ip).WaitAsync(TimeSpan.FromMilliseconds(1500), ct);
            var host = entry.HostName.TrimEnd('.');
            if (Regex.IsMatch(host, @"^\d+\.\d+\.\d+\.\d+$")) return "";
            return CleanHost(host);
        }
        catch
        {
            return "";
        }
    }

    private static async Task<HashSet<int>> OpenPortsAsync(string ip, CancellationToken ct)
    {
        var open = new ConcurrentBag<int>();
        using var gate = new SemaphoreSlim(32);
        await Task.WhenAll(Ports.Select(async port =>
        {
            await gate.WaitAsync(ct);
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(250);
                using var client = new TcpClient();
                await client.ConnectAsync(IPAddress.Parse(ip), port, cts.Token);
                open.Add(port);
            }
            catch
            {
                // 沒開或逾時
            }
            finally
            {
                gate.Release();
            }
        }));
        return new HashSet<int>(open);
    }

    /// <summary>
    /// DHCP vendor class（option 60）對應的類型／OS。名稱與埠都可能騙人，
    /// 這是裝置自己每次拿 IP 時報上來的；Android 只給 OS（分不出手機或平板），
    /// Windows 一定是電腦。認不出來時回空的提示（不影響其他判斷）。
    /// </summary>
    public static DeviceHint VendorHint(string vendor, string alias = "")
    {
        var v = (vendor ?? "").ToLowerInvariant();
        if (v.Contains("android")) return new DeviceHint(Os: "Android", Alias: alias);
        if (v.Contains("msft") || v.Contains("windows")) return new DeviceHint("電腦", "Windows", alias);
        if (v.Contains("dhcpcd") || v.Contains("udhcp")) return new DeviceHint(Os: "Linux", Alias: alias);
        return new DeviceHint(Alias: alias);
    }

    private static DeviceHint Classify(
        string ptr, int? ttl, HashSet<int> ports, LanDiscovery.Found? found, string dhcpVendor = "")
    {
        var n = ptr.ToLowerInvariant();
        var alias = CleanHost(ptr);
        var vendor = dhcpVendor.ToLowerInvariant();
        bool Has(params string[] keys) => keys.Any(n.Contains);
        bool Word(string key) => Regex.IsMatch(n, "(^|[^a-z])" + Regex.Escape(key) + "([^a-z]|$)");
        DeviceHint R(string type, string os = "", bool sure = true) => new(type, os, alias, sure);
        // 名稱是使用者（或裝置自己）能隨意改的，不能當成確定答案。
        // 這一整段只用來推測，Sure=false → 畫面不顯示；真正的類型只認
        // mDNS/SSDP 服務、開放埠與 TTL 這些「裝置行為」證據。
        DeviceHint U(string type, string os = "") => new(type, os, alias, false);

        // DHCP vendor class（option 60）是裝置自己向路由器報的系統識別字串，
        // 名稱可以亂改、埠也不一定開，但這個在每次拿 IP 時都會送，可信度高。
        var vendorHint = VendorHint(vendor, alias);
        if (vendorHint.Os.Length > 0 || vendorHint.Type.Length > 0) return vendorHint;

        if (Word("watch") || Has("wear os") || Has("galaxy-watch") || Has("pixel-watch"))
            return U("手錶", Has("apple") ? "watchOS" : "Wear OS");
        if (Has("ipad")) return U("平板", "iPadOS");
        if (Has("tablet") || Has("平板") || Has("galaxy-tab") || Has("galaxy tab") || Word("tab"))
            return U("平板", Has("android") || Has("galaxy") || Has("lenovo") ? "Android" : "");
        if (Has("iphone") || Has("ipod") || Has("手機") || Has("電話"))
            return U("手機", Has("iphone") || Has("ipod") ? "iOS" : "");
        if (Has("macbook", "imac", "mac-mini", "mac mini", "mac-studio", "mac studio"))
            return U("電腦", "macOS");
        if (Has("desktop-", "laptop-", "win-", "windows")) return U("電腦", "Windows");
        if (Has("筆電", "電腦", "桌機")) return U("電腦");
        if (Has("apple-tv", "apple tv", "appletv")) return U("電視", "tvOS");
        if (Has("chromecast")) return U("電視");
        if (Has("bravia", "google-tv", "google tv", "androidtv", "android-tv")) return U("電視", "Android TV");
        if (Has("fire-tv", "fire tv")) return U("電視", "Fire OS");
        if (Has("roku")) return U("電視", "Roku");
        if (Has("shield")) return U("電視", "Android TV");
        if (Word("tv") || Has("電視")) return U("電視");
        if (Has("printer", "deskjet", "officejet", "laserjet", "pixma", "epson", "canon", "brother",
                "dcp-", "mfc-", "印表機", "列表機")) return U("印表機");
        if (Has("synology", "diskstation", "qnap", "mycloud", "readynas", "terramaster") || Word("nas"))
            return U("NAS");
        if (Has("xbox", "playstation", "nintendo") || Word("ps4") || Word("ps5")) return U("遊戲機");
        if (Has("camera", "ipcam", "doorbell", "攝影機", "監視器")) return U("攝影機");
        if (Has("esp32", "esp8266", "tuya", "shelly", "sonoff", "tasmota", "插座", "冷氣", "電燈"))
            return U("IoT");

        if (found is not null)
        {
            var services = found.Services;
            var info = (found.Name + " " + found.Model + " " + found.Manufacturer + " " + found.DeviceType)
                .ToLowerInvariant();
            bool Svc(string key) => services.Any(s => s.Contains(key, StringComparison.OrdinalIgnoreCase));

            if (Svc("_printer") || Svc("_ipp") || Svc("_pdl-datastream") || info.Contains("printer"))
                return R("印表機");
            if (Svc("_raop") || info.Contains("sonos") || info.Contains("homepod") || info.Contains("speaker"))
                return R("喇叭");
            if (Svc("_androidtvremote2") || info.Contains("android tv") || info.Contains("google tv") ||
                info.Contains("chromecast") || info.Contains("googletv"))
                return R("電視", "Android TV");
            if (info.Contains("apple tv") || info.Contains("appletv"))
                return R("電視", "tvOS");
            if (Svc("_airplay") && (info.Contains("tv") || info.Contains("display") ||
                                    info.Contains("mediarenderer")))
                return R("電視");
            if (info.Contains("xbox") || info.Contains("playstation") || info.Contains("nintendo"))
                return R("遊戲機");
            if (Svc("_smb") && (info.Contains("nas") || info.Contains("synology") || info.Contains("qnap") ||
                                info.Contains("diskstation")))
                return R("NAS");
            if (Svc("_apple-mobdev2") || Svc("_companion-link"))
                return R("手機", "iOS");
            if (Svc("_googlecast"))
                return R("電視", "Android TV");
            if (Svc("_hap") || info.Contains("homekit"))
                return R("IoT");
        }

        if (ports.Count > 0)
        {
            if (ports.Contains(62078)) return R("手機", "iOS");
            if (ports.Contains(8008) || ports.Contains(8009)) return R("電視", "Android TV");
            if (ports.Contains(9100) || ports.Contains(631) || ports.Contains(515)) return R("印表機");
            if (ports.Contains(5000) || ports.Contains(5001) || ports.Contains(32400)) return R("NAS");
            if (ports.Contains(548)) return R("電腦", "macOS");
            if (ports.Contains(3389)) return R("電腦", "Windows");
            if (ports.Contains(445) || ports.Contains(139))
                return ttl is < 100 ? R("檔案伺服器", "Linux") : R("電腦", "Windows");
            if (ports.Contains(554)) return R("攝影機");
            if (ports.Contains(1883)) return R("IoT");
            if (ports.Contains(5555)) return R("手機", "Android");
            if (ports.Contains(22)) return R("電腦", "Linux");
        }

        if (Has("android")) return U("", "Android");
        if (Has("pixel", "nexus", "galaxy", "sm-", "oppo", "cph", "redmi", "poco", "xiaomi", "huawei",
                "honor", "oneplus", "vivo", "realme", "moto", "xperia", "zenfone", "nokia", "infinix",
                "tecno", "nothing phone")) return U("手機", "Android");
        // TTL 只能看出「作業系統預設值」，不是可靠證據。
        if (ttl is >= 120) return U("電腦", "Windows");

        return new DeviceHint(Alias: alias);
    }

    private static string CleanHost(string raw)
    {
        var host = raw.Trim().TrimEnd('.');
        foreach (var suffix in new[] { ".local", ".lan", ".home", ".fritz.box" })
            if (host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                host = host[..^suffix.Length];
        return host.Replace('_', '-').Length > 32 ? host.Replace('_', '-')[..32] : host.Replace('_', '-');
    }

    private static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            AppPaths.Ensure();
            if (!File.Exists(AppPaths.DeviceHintsFile)) return;
            var model = JsonSerializer.Deserialize<FileModel>(File.ReadAllText(AppPaths.DeviceHintsFile));
            if (model == null || model.FileVersion != CacheVersion) return;
            foreach (var (mac, hint) in model.Devices)
                Cache[mac.ToLowerInvariant()] = hint;
        }
        catch
        {
            // 壞檔就重新辨識
        }
    }

    private static void Save()
    {
        try
        {
            AppPaths.Ensure();
            var model = new FileModel
            {
                FileVersion = CacheVersion,
                Devices = Cache.ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase),
            };
            File.WriteAllText(AppPaths.DeviceHintsFile,
                JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // 快取失敗不影響顯示
        }
    }
}
