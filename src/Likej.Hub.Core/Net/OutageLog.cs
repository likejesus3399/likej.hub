using System.Text.Json;
using System.Text.Json.Serialization;

namespace Likej.Hub.Core.Net;

/// <summary>一次外網中斷：從偵測不到到恢復為止。</summary>
public sealed record OutageRecord(DateTimeOffset Start, DateTimeOffset End)
{
    public TimeSpan Duration => End > Start ? End - Start : TimeSpan.Zero;
}

/// <summary>斷線紀錄。第一台存在 %LOCALAPPDATA%\Likej\Hub\outages.json，其他路由器各自一份。</summary>
public static class OutageLog
{
    private const int Version = 1;
    private const int MaxRecords = 400;

    private static readonly object Gate = new();
    private static readonly Dictionary<string, List<OutageRecord>> Cache = new(StringComparer.OrdinalIgnoreCase);

    private sealed class FileModel
    {
        [JsonPropertyName("_version")] public int FileVersion { get; set; }
        [JsonPropertyName("outages")] public List<OutageRecord> Outages { get; set; } = new();
    }

    /// <summary>
    /// 回傳一份私人副本：快取清單會被 Append 直接改寫，
    /// 直接把內部清單交出去的話，呼叫端邊列舉邊有新紀錄進來就會擲
    /// 「集合已修改」例外，而那正好發生在斷線最容易發生的時候。
    /// </summary>
    public static IReadOnlyList<OutageRecord> All(string? routerId = null)
    {
        lock (Gate) return Load(routerId).ToList();
    }

    public static OutageRecord? Last(string? routerId = null)
    {
        lock (Gate)
        {
            var items = Load(routerId);
            return items.Count > 0 ? items[0] : null;
        }
    }

    /// <summary>指定時間範圍內的斷線次數與累計中斷時間。</summary>
    public static (int Count, TimeSpan Total) Recent(TimeSpan window, string? routerId = null)
    {
        var since = DateTimeOffset.Now - window;
        var count = 0;
        var total = TimeSpan.Zero;

        // 在同一個鎖內列舉，不要透過 All() 拿一份會在背後被改動的清單。
        lock (Gate)
        {
            foreach (var item in Load(routerId))
            {
                if (item.End <= since) continue;
                var start = item.Start < since ? since : item.Start;
                if (item.End <= start) continue;
                count++;
                total += item.End - start;
            }
        }

        return (count, total);
    }

    public static void Append(OutageRecord record, string? routerId = null)
    {
        lock (Gate)
        {
            var items = Load(routerId);
            items.Insert(0, record);
            if (items.Count > MaxRecords) items.RemoveRange(MaxRecords, items.Count - MaxRecords);
            Save(routerId, items);
        }
    }

    private static string Key(string? routerId) => RouterPaths.ScopeDir(routerId);

    private static List<OutageRecord> Load(string? routerId)
    {
        var key = Key(routerId);
        if (Cache.TryGetValue(key, out var cached)) return cached;

        var items = new List<OutageRecord>();
        try
        {
            RouterPaths.Ensure(routerId);
            var path = RouterPaths.OutageFile(routerId);
            if (File.Exists(path))
            {
                var model = JsonSerializer.Deserialize<FileModel>(File.ReadAllText(path));
                if (model is not null && model.FileVersion == Version)
                    items = model.Outages
                        .Where(x => x.End >= x.Start)
                        .OrderByDescending(x => x.Start)
                        .Take(MaxRecords)
                        .ToList();
            }
        }
        catch
        {
            // 壞檔就從新的紀錄開始
        }

        Cache[key] = items;
        return items;
    }

    private static void Save(string? routerId, List<OutageRecord> items)
    {
        try
        {
            RouterPaths.Ensure(routerId);
            var model = new FileModel { FileVersion = Version, Outages = items };
            var path = RouterPaths.OutageFile(routerId);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, path, overwrite: true);
        }
        catch
        {
            // 記錄失敗不影響監控
        }
    }
}
