using System.Text.Json;
using System.Text.Json.Serialization;
using Likej.Hub.Core;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 使用者在本機裝置清單「刪除」過的離線 MAC。路由器上的 DHCP 租約／固定主機還在時，
/// 清單仍會回報這台離線裝置，所以用這份清單把它藏起來；之後若重新上線就自動解除。
/// </summary>
public static class RemovedDevices
{
    private const int Version = 1;

    private sealed class FileModel
    {
        [JsonPropertyName("_version")] public int FileVersion { get; set; }
        [JsonPropertyName("devices")] public List<string> Devices { get; set; } = new();
    }

    private static readonly object Gate = new();
    private static readonly Dictionary<string, HashSet<string>> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static HashSet<string> All(string? routerId = null)
    {
        var scope = RouterPaths.ScopeDir(routerId);
        lock (Gate)
        {
            return new HashSet<string>(LoadLocked(scope, routerId), StringComparer.OrdinalIgnoreCase);
        }
    }

    public static bool Contains(string? routerId, string? mac)
    {
        var key = Normalize(mac);
        if (key.Length == 0) return false;
        var scope = RouterPaths.ScopeDir(routerId);
        lock (Gate)
        {
            return LoadLocked(scope, routerId).Contains(key);
        }
    }

    public static void Save(string? routerId, IEnumerable<string> macs)
    {
        var scope = RouterPaths.ScopeDir(routerId);
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in macs)
        {
            var mac = Normalize(raw);
            if (mac.Length > 0) set.Add(mac);
        }

        lock (Gate)
        {
            Cache[scope] = set;
            try
            {
                RouterPaths.Ensure(routerId);
                var model = new FileModel
                {
                    FileVersion = Version,
                    Devices = set.OrderBy(m => m, StringComparer.OrdinalIgnoreCase).ToList(),
                };
                File.WriteAllText(RouterPaths.RemovedDevicesFile(routerId),
                    JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch
            {
                // 記錄失敗不影響主要功能
            }
        }
    }

    private static HashSet<string> LoadLocked(string scope, string? routerId)
    {
        if (Cache.TryGetValue(scope, out var cached)) return cached;
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            RouterPaths.Ensure(routerId);
            var path = RouterPaths.RemovedDevicesFile(routerId);
            if (File.Exists(path))
            {
                var model = JsonSerializer.Deserialize<FileModel>(File.ReadAllText(path));
                if (model != null && model.FileVersion == Version)
                {
                    foreach (var raw in model.Devices)
                    {
                        var mac = Normalize(raw);
                        if (mac.Length > 0) set.Add(mac);
                    }
                }
            }
        }
        catch
        {
            // 壞檔就從空的清單開始
        }
        Cache[scope] = set;
        return set;
    }

    private static string Normalize(string? mac) => (mac ?? "").Trim().ToLowerInvariant();
}
