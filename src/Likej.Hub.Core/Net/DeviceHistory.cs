using System.Text.Json;
using System.Text.Json.Serialization;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>以 MAC 為 key 的上線／離線歷史，存在 %LOCALAPPDATA%\Likej\Hub。</summary>
public static class DeviceHistory
{
    // 3：舊版把 DHCP 租約當成上線，離線裝置的 LastWireless 被記成「有線」，
    // 版本不符就整份作廢重記（只影響本機歷史，不影響路由器）。
    private const int Version = 3;
    private const int MaxEvents = 60;

    private sealed class Rec
    {
        public bool Online { get; set; }
        public long Since { get; set; }
        public bool Baseline { get; set; }

        /// <summary>最後一次看到的 IP；裝置離線後路由器不再回報時仍可顯示。</summary>
        public string LastIp { get; set; } = "";

        /// <summary>最後一次確認的介面；true 為 Wi-Fi、false 為有線、null 為尚未取得。</summary>
        public bool? LastWireless { get; set; }

        /// <summary>
        /// 這台裝置「曾經」出現在 Wi-Fi 關聯清單。只看過一次就永久為 true：
        /// 手機被踢掉或休眠時不在 assoclist、ARP 又還留著，才會被誤判成有線。
        /// </summary>
        public bool EverWireless { get; set; }

        /// <summary>
        /// 最後一次看到的名稱。隨機 MAC 的手機換頻段時會換一個位址，舊位址的
        /// 租約名稱常常已經被清掉；留著名稱才比對得出「這是同一台」。
        /// </summary>
        public string LastName { get; set; } = "";

        /// <summary>最後一次在線上確認到的 Wi-Fi 名稱、頻段與世代；離線時仍可顯示。</summary>
        public string LastSsid { get; set; } = "";
        public string LastBand { get; set; } = "";
        public string LastWifiGen { get; set; } = "";

        public List<PresenceEvent> Events { get; set; } = new();
    }

    private sealed class FileModel
    {
        [JsonPropertyName("_version")] public int FileVersion { get; set; }
        [JsonPropertyName("devices")] public Dictionary<string, Rec> Devices { get; set; } = new();
    }

    private static readonly object Gate = new();
    private static readonly Dictionary<string, Rec> Records = new(StringComparer.OrdinalIgnoreCase);
    private static bool _loaded;

    public static void Init()
    {
        lock (Gate)
        {
            EnsureLoaded();
        }
    }

    public static void Observe(
        IReadOnlyDictionary<string, bool> states,
        IReadOnlyDictionary<string, string>? ips = null,
        string? routerId = null,
        IReadOnlyDictionary<string, bool>? wireless = null,
        IReadOnlyDictionary<string, string>? names = null,
        IReadOnlyDictionary<string, (string Ssid, string Band, string WifiGen)>? wifi = null)
    {
        if (states.Count == 0) return;
        lock (Gate)
        {
            EnsureLoaded();
            var now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            var changed = false;
            foreach (var (raw, online) in states)
            {
                var mac = RouterPaths.DeviceKey(routerId, raw);
                // 使用者已從本機清單刪除的離線裝置：不要再寫回它的歷史。
                if (!online && RemovedDevices.Contains(routerId, raw)) continue;
                var ip = ips is not null && ips.TryGetValue(raw, out var seen) ? (seen ?? "").Trim() : "";
                var isWireless = false;
                var hasWireless = wireless is not null && wireless.TryGetValue(raw, out isWireless);

                if (!Records.TryGetValue(mac, out var rec))
                {
                    Records[mac] = new Rec
                    {
                        Online = online,
                        Since = now,
                        Baseline = true,
                        LastIp = ip,
                        LastWireless = online ? (hasWireless ? isWireless : null) : hasWireless && isWireless ? true : null,
                        Events = new List<PresenceEvent> { new(now, online, First: true) },
                    };
                    changed = true;
                }
                else
                {
                    if (rec.Online != online)
                    {
                        rec.Online = online;
                        rec.Since = now;
                        rec.Baseline = false;
                        rec.Events.Insert(0, new PresenceEvent(now, online));
                        while (rec.Events.Count > MaxEvents) rec.Events.RemoveAt(rec.Events.Count - 1);
                        changed = true;
                    }

                    if (ip.Length > 0 && rec.LastIp != ip)
                    {
                        rec.LastIp = ip;
                        changed = true;
                    }

                    if (hasWireless && isWireless && !rec.EverWireless)
                    {
                        rec.EverWireless = true;
                        changed = true;
                    }

                    // 離線後路由器通常不再回報介面，因此保留最後一次線上時看到的結果。
                    if (hasWireless && (online || isWireless))
                    {
                        var lastWireless = online ? isWireless : true;
                        if (rec.LastWireless != lastWireless)
                        {
                            rec.LastWireless = lastWireless;
                            changed = true;
                        }
                    }
                }

                var target = Records[mac];

                // 名稱只留非空的（新裝置第一次上線也要記）。
                if (names is not null && names.TryGetValue(raw, out var seenName))
                {
                    seenName = seenName.Trim();
                    if (seenName.Length > 0 && target.LastName != seenName)
                    {
                        target.LastName = seenName;
                        changed = true;
                    }
                }

                // 只在線上確認是 Wi-Fi 時更新，離線後沿用最後一次連線的 SSID／頻段／世代。
                if (wifi is not null && online && hasWireless && isWireless &&
                    wifi.TryGetValue(raw, out var seenWifi))
                {
                    var ssid = (seenWifi.Ssid ?? "").Trim();
                    var band = (seenWifi.Band ?? "").Trim();
                    var gen = (seenWifi.WifiGen ?? "").Trim();
                    if (ssid.Length > 0 && target.LastSsid != ssid)
                    {
                        target.LastSsid = ssid;
                        changed = true;
                    }
                    if (band.Length > 0 && target.LastBand != band)
                    {
                        target.LastBand = band;
                        changed = true;
                    }
                    if (gen.Length > 0 && target.LastWifiGen != gen)
                    {
                        target.LastWifiGen = gen;
                        changed = true;
                    }
                }
            }
            if (changed) Save();
        }
    }

    /// <summary>刪除單一裝置的本機上線／離線歷史；回傳是否真的有刪到資料。</summary>
    public static bool Forget(string mac, string? routerId = null)
    {
        lock (Gate)
        {
            EnsureLoaded();
            if (!Records.Remove(RouterPaths.DeviceKey(routerId, mac))) return false;
            Save();
            return true;
        }
    }

    public static DevicePresence? Of(string mac, string? routerId = null)
    {
        lock (Gate)
        {
            EnsureLoaded();
            if (!Records.TryGetValue(RouterPaths.DeviceKey(routerId, mac), out var rec)) return null;
            return ToPresence(rec);
        }
    }

    /// <summary>
    /// 這台路由器在本機留過歷史的所有裝置（MAC + 最後狀態）。
    /// 路由器租約過期後不再回報離線裝置時，用來把牠們補回清單。
    /// </summary>
    public static List<(string Mac, DevicePresence Presence)> All(string? routerId = null)
    {
        var prefix = RouterPaths.DeviceKey(routerId, "");
        lock (Gate)
        {
            EnsureLoaded();
            var result = new List<(string Mac, DevicePresence Presence)>();
            foreach (var (key, rec) in Records)
            {
                string mac;
                if (prefix.Length == 0)
                {
                    if (key.Contains('|')) continue;
                    mac = key;
                }
                else
                {
                    if (!key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                    mac = key[prefix.Length..];
                }
                if (mac.Length == 0) continue;
                result.Add((mac, ToPresence(rec)));
            }
            return result;
        }
    }

    private static DevicePresence ToPresence(Rec rec) =>
        new(rec.Online, rec.Since, rec.Events.ToList(), rec.Baseline, rec.LastIp,
            rec.LastWireless, rec.EverWireless, rec.LastName,
            rec.LastSsid, rec.LastBand, rec.LastWifiGen);

    private static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            AppPaths.Ensure();
            if (!File.Exists(AppPaths.DeviceHistoryFile)) return;
            var model = JsonSerializer.Deserialize<FileModel>(File.ReadAllText(AppPaths.DeviceHistoryFile));
            if (model == null || model.FileVersion != Version) return;
            foreach (var (mac, rec) in model.Devices)
            {
                // 舊紀錄沒有這個欄位；最後一次看到是 Wi-Fi 就當成看過。
                if (!rec.EverWireless && rec.LastWireless == true) rec.EverWireless = true;
                Records[mac.ToLowerInvariant()] = rec;
            }
        }
        catch
        {
            // 壞檔就從新的紀錄開始
        }
    }

    private static void Save()
    {
        try
        {
            AppPaths.Ensure();
            var model = new FileModel
            {
                FileVersion = Version,
                Devices = Records.ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase),
            };
            File.WriteAllText(AppPaths.DeviceHistoryFile,
                JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // 記錄失敗不影響主要功能
        }
    }
}
