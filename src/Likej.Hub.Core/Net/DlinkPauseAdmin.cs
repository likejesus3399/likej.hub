using System.Net.Http;
using System.Text.RegularExpressions;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>
/// DIR-822 LikeJ 限時暫停／每週排程 API 用戶端：透過 /likej/api.php 的
/// block（一次計時封鎖）與 schedule（每週時段）端點操作路由器上的 LIKEJ_BLOCK。
/// </summary>
public static class DlinkPauseAdmin
{
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(15),
    };

    private static readonly string[] DayTokens =
        { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };

    public static async Task<IReadOnlyList<PauseRule>> LoadAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        var root = RootUrl(config.Url);
        var session = await DlinkHnap.LoginAsync(root, config.User, config.Password, ct);
        var blockText = await GetApiAsync(root, session, "block", "list", ct);
        var scheduleText = await GetApiAsync(root, session, "schedule", "list", ct);
        EnsureNoError(blockText);
        EnsureNoError(scheduleText);

        var rules = new List<PauseRule>();

        foreach (var raw in scheduleText.Split('\n'))
        {
            var line = raw.Trim();
            if (!line.StartsWith("schedule=", StringComparison.Ordinal)) continue;
            var parts = line[9..].Split('|');
            if (parts.Length < 6) continue;
            var mac = QosAdmin.NormalizeMac(parts[1]);
            if (mac.Length == 0) continue;
            if (!TryParseMinutes(parts[3], out var start) || !TryParseMinutes(parts[4], out var end)) continue;
            rules.Add(new PauseRule(
                mac,
                "限時暫停",
                MinutesToClock(start),
                MinutesToClock(end),
                DigitsToWeekdays(parts[2]),
                parts[5].Trim() == "1"));
        }

        var now = DateTime.Now;
        foreach (var raw in blockText.Split('\n'))
        {
            var line = raw.Trim();
            if (!line.StartsWith("block=", StringComparison.Ordinal)) continue;
            var parts = line[6..].Split('|');
            if (parts.Length < 3) continue;
            var mac = QosAdmin.NormalizeMac(parts[0]);
            if (mac.Length == 0) continue;
            if (!int.TryParse(parts[1].Trim(), out var seconds) || seconds <= 0) continue;
            var stop = now.AddSeconds(seconds);
            rules.Add(new PauseRule(
                mac,
                "限時暫停",
                now.ToString("HH:mm"),
                stop.ToString("HH:mm"),
                WeekdaysBetween(now, stop),
                true));
        }

        return rules
            .OrderBy(r => r.Mac, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.StartTime, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static async Task<string?> SetPauseRuleAsync(
        RouterConfig config, PauseRule rule, CancellationToken ct = default)
    {
        var mac = QosAdmin.NormalizeMac(rule.Mac);
        if (mac.Length == 0) return "MAC 位址格式不正確。";
        if (!IsClock(rule.StartTime) || !IsClock(rule.StopTime))
            return "時間格式需為 HH:mm。";
        if (rule.StartTime == rule.StopTime)
            return "開始與結束時間不能相同。";

        var days = WeekdaysToDigits(rule.Weekdays, defaultAll: true);
        if (days is null) return "星期設定不正確。";
        var start = ClockToMinutes(rule.StartTime)!.Value;
        var end = ClockToMinutes(rule.StopTime)!.Value;

        var root = RootUrl(config.Url);
        var session = await DlinkHnap.LoginAsync(root, config.User, config.Password, ct);

        // 一個 MAC 只保留一條每週排程，與 OpenWrt 固定 UCI 區段的行為一致。
        foreach (var id in await GetScheduleIdsAsync(root, session, mac, ct))
        {
            var remove = await GetApiAsync(root, session, "schedule", "remove:" + id, ct);
            if (!QosAdmin.IsOk(remove))
                return "設定限時暫停失敗：" + DescribeError(remove);
        }

        var target = "add:" + mac + ":" + days + ":" + start + ":" + end + ":" +
                     (rule.Enabled ? "1" : "0");
        var add = await GetApiAsync(root, session, "schedule", target, ct);
        if (!QosAdmin.IsOk(add))
            return "設定限時暫停失敗：" + DescribeError(add);
        return null;
    }

    public static async Task<string?> SetPauseOnceAsync(
        RouterConfig config, string mac, string name, int minutes, CancellationToken ct = default)
    {
        if (minutes is < 1 or > 7 * 24 * 60)
            return "暫停時間需在 1 分鐘到 7 天之間。";
        var normalized = QosAdmin.NormalizeMac(mac);
        if (normalized.Length == 0) return "MAC 位址格式不正確。";

        var root = RootUrl(config.Url);
        var session = await DlinkHnap.LoginAsync(root, config.User, config.Password, ct);
        var seconds = minutes * 60;
        var response = await GetApiAsync(root, session, "block",
            "add:" + normalized + ":" + seconds + ":-", ct);
        if (!QosAdmin.IsOk(response))
            return "暫停失敗：" + DescribeError(response);
        return null;
    }

    public static async Task<string?> ClearPauseRuleAsync(
        RouterConfig config, string mac, CancellationToken ct = default)
    {
        var normalized = QosAdmin.NormalizeMac(mac);
        if (normalized.Length == 0) return "MAC 位址格式不正確。";

        var root = RootUrl(config.Url);
        var session = await DlinkHnap.LoginAsync(root, config.User, config.Password, ct);

        var block = await GetApiAsync(root, session, "block", "remove:" + normalized, ct);
        if (!QosAdmin.IsOk(block))
            return "刪除限時暫停失敗：" + DescribeError(block);

        foreach (var id in await GetScheduleIdsAsync(root, session, normalized, ct))
        {
            var remove = await GetApiAsync(root, session, "schedule", "remove:" + id, ct);
            if (!QosAdmin.IsOk(remove))
                return "刪除限時暫停失敗：" + DescribeError(remove);
        }
        return null;
    }

    /// <summary>
    /// 讀取路由器 /proc/net/arp 的即時用戶端 MAC→IP 對照；舊版或被鎖權限時回傳 null。
    /// </summary>
    public static async Task<Dictionary<string, string>?> ReadRouterArpAsync(
        string root, DlinkHnap.Session session, CancellationToken ct = default)
    {
        try
        {
            var text = await GetApiAsync(root, session, "status", "", ct);
            EnsureNoError(text);
            var arp = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match match in Regex.Matches(text,
                         @"^arp:([^:\r\n]+):([0-9a-fA-F]{2}(?::[0-9a-fA-F]{2}){5})\s*$",
                         RegexOptions.Multiline))
                arp[match.Groups[2].Value.ToLowerInvariant()] = match.Groups[1].Value.Trim();
            return arp;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return null;
        }
    }

    private static async Task<IReadOnlyList<string>> GetScheduleIdsAsync(
        string root, DlinkHnap.Session session, string mac, CancellationToken ct)
    {
        var text = await GetApiAsync(root, session, "schedule", "list", ct);
        EnsureNoError(text);
        var ids = new List<string>();
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (!line.StartsWith("schedule=", StringComparison.Ordinal)) continue;
            var parts = line[9..].Split('|');
            if (parts.Length < 2) continue;
            var id = parts[0].Trim();
            if (!id.All(char.IsAsciiDigit) || id.Length == 0) continue;
            if (string.Equals(QosAdmin.NormalizeMac(parts[1]), mac, StringComparison.OrdinalIgnoreCase))
                ids.Add(id);
        }
        return ids;
    }

    private static async Task<string> GetApiAsync(
        string root, DlinkHnap.Session session, string action, string target, CancellationToken ct)
    {
        var url = root + "/likej/api.php?action=" + Uri.EscapeDataString(action) +
                  "&target=" + Uri.EscapeDataString(target ?? "");
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.TryAddWithoutValidation("Cookie", "uid=" + session.Cookie);
        req.Headers.TryAddWithoutValidation("Cache-Control", "no-store");
        using var resp = await Client.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("路由器 API HTTP " + (int)resp.StatusCode + "。");
        var text = await resp.Content.ReadAsStringAsync(ct);
        if (text.Contains("error=unauthorized", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("管理登入已失效");
        return text;
    }

    private static void EnsureNoError(string text)
    {
        if (Regex.IsMatch(text ?? "", @"(?:^|\n)error=", RegexOptions.IgnoreCase))
            throw new InvalidOperationException(DescribeError(text));
    }

    public static string DescribeError(string? response)
    {
        var match = Regex.Match(response ?? "", @"(?:^|\n)error=([a-z0-9_]+)", RegexOptions.IgnoreCase);
        var code = match.Success ? match.Groups[1].Value.ToLowerInvariant() : "";
        return code switch
        {
            "invalid_mac" => "MAC 位址格式不正確。",
            "invalid_minutes" => "暫停時間需在 1 分鐘到 7 天之間。",
            "invalid_days" => "星期設定不正確。",
            "invalid_time" => "時間格式需為 HH:mm。",
            "invalid_enabled" => "排程開關值不正確。",
            "busy" => "路由器忙碌中，請稍後再試。",
            _ => code.Length > 0 ? "路由器回報錯誤：" + code : "路由器未回覆成功。",
        };
    }

    private static string RootUrl(string? raw)
    {
        var root = string.IsNullOrWhiteSpace(raw) ? "http://192.168.1.1" : raw.Trim();
        return root.TrimEnd('/');
    }

    private static string? WeekdaysToDigits(string? weekdays, bool defaultAll)
    {
        var text = (weekdays ?? "").Trim();
        if (text.Length == 0) return defaultAll ? "1234567" : "";
        var days = new HashSet<int>();
        foreach (var token in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var day = token.ToLowerInvariant() switch
            {
                "mon" => 1,
                "tue" => 2,
                "wed" => 3,
                "thu" => 4,
                "fri" => 5,
                "sat" => 6,
                "sun" => 7,
                _ => 0,
            };
            if (day == 0 || !days.Add(day)) return null;
        }
        return days.Count == 0 ? null : string.Concat(days.OrderBy(d => d));
    }

    private static string DigitsToWeekdays(string? raw)
    {
        var days = new HashSet<int>();
        foreach (var ch in raw ?? "")
            if (ch is >= '1' and <= '7') days.Add(ch - '0');
        return string.Join(" ", Enumerable.Range(1, 7).Where(days.Contains).Select(d => DayTokens[d - 1]));
    }

    private static string WeekdaysBetween(DateTime from, DateTime to)
    {
        var days = new HashSet<int>();
        for (var day = from.Date; day <= to.Date; day = day.AddDays(1))
            days.Add(((int)day.DayOfWeek + 6) % 7 + 1);
        return string.Join(" ", Enumerable.Range(1, 7).Where(days.Contains).Select(d => DayTokens[d - 1]));
    }

    private static bool IsClock(string? text) => ClockToMinutes(text) is not null;

    private static int? ClockToMinutes(string? text)
    {
        var match = Regex.Match(text ?? "", @"^([01]\d|2[0-3]):([0-5]\d)$");
        if (!match.Success) return null;
        return int.Parse(match.Groups[1].Value) * 60 + int.Parse(match.Groups[2].Value);
    }

    private static bool TryParseMinutes(string? text, out int minutes) =>
        int.TryParse((text ?? "").Trim(), out minutes) && minutes is >= 0 and < 1440;

    private static string MinutesToClock(int minutes) => $"{minutes / 60:00}:{minutes % 60:00}";
}
