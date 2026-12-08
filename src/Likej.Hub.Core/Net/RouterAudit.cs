using System.Text.Json;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 本程式對路由器做的設定變更紀錄（只記寫入，不記唯讀查詢）。
///
/// 2026-12-06 發生過「封鎖規則把全家網路擋掉」卻查不到是誰、什麼時候改的：
/// 路由器 syslog 不會記錄 uci／firewall 規則變更，程式端也沒有留痕，
/// 只能靠推測。這份紀錄是獨立於路由器 syslog 的本機審計軌跡，
/// 一行一筆 JSON，重開程式後仍在。
/// </summary>
public static class RouterAudit
{
    private static readonly object Gate = new();

    /// <summary>一筆變更：時間、路由器、動作、內容、失敗原因（成功時為空）。</summary>
    public sealed record Entry(DateTimeOffset At, string RouterId, string Action, string Detail, string Result);

    public static string FilePath => Path.Combine(AppPaths.DataDir, "router-audit.jsonl");

    public static void Log(string routerId, string action, string detail, string result = "")
    {
        try
        {
            var entry = new Entry(DateTimeOffset.Now, routerId ?? "", action ?? "", detail ?? "", result ?? "");
            lock (Gate)
            {
                Directory.CreateDirectory(AppPaths.DataDir);

                // 超過 2 MB 就輪替一份舊檔，避免長期使用後無限長大。
                var path = FilePath;
                if (File.Exists(path) && new FileInfo(path).Length > 2 * 1024 * 1024)
                {
                    var old = path + ".1";
                    if (File.Exists(old)) File.Delete(old);
                    File.Move(path, old);
                }

                File.AppendAllText(path, JsonSerializer.Serialize(entry) + Environment.NewLine);
            }
        }
        catch
        {
            // 留痕失敗不能影響真正要做的事。
        }
    }

    /// <summary>最近幾筆（新的在後），只回傳這台路由器的紀錄。</summary>
    public static IReadOnlyList<Entry> Recent(string routerId, int max = 60)
    {
        var list = new List<Entry>();
        try
        {
            if (!File.Exists(FilePath)) return list;

            var lines = File.ReadAllLines(FilePath);
            for (var i = lines.Length - 1; i >= 0 && list.Count < max; i--)
            {
                if (lines[i].Length == 0) continue;
                Entry? entry;
                try { entry = JsonSerializer.Deserialize<Entry>(lines[i]); }
                catch { continue; }
                if (entry is null) continue;
                if (!string.Equals(entry.RouterId, routerId ?? "", StringComparison.OrdinalIgnoreCase)) continue;
                list.Add(entry);
            }
        }
        catch
        {
            // 讀不到就當作沒有紀錄，不影響主畫面。
        }

        list.Reverse();
        return list;
    }
}
