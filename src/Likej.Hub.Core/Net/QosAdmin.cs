using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>
/// DIR-822 LikeJ QoS API 用戶端：透過 /likej/api.php?action=qos 讀寫路由器上的
/// 自訂 QoS 狀態（HTB + iptables CLASSIFY），不直接依賴 HNAP 的 Get/SetQoSSettings。
/// </summary>
public static class QosAdmin
{
    public sealed record DeviceRule(
        string Mac,
        string Name,
        int DownKbps,
        int UpKbps,
        int Priority);

    public sealed record State(
        bool Enabled,
        int UpKbps,
        int DownKbps,
        int WifiPriority,
        int LanPriority,
        bool Active,
        string WanDev,
        string LanDevs,
        IReadOnlyList<DeviceRule> Devices);

    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(15),
    };

    public static async Task<State> ReadAsync(RouterConfig config, CancellationToken ct = default)
    {
        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        var text = await GetApiAsync(config.Url, session, "status", ct);
        return ParseStatus(text);
    }

    public static async Task<string> SendAsync(
        RouterConfig config, string target, CancellationToken ct = default)
    {
        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        return await GetApiAsync(config.Url, session, target, ct);
    }

    public static string NormalizeMac(string? raw)
    {
        var hex = new string((raw ?? "").Where(Uri.IsHexDigit).ToArray()).ToLowerInvariant();
        if (hex.Length != 12) return "";
        var mac = string.Join(":", Enumerable.Range(0, 6).Select(i => hex.Substring(i * 2, 2)));
        return mac == "00:00:00:00:00:00" ? "" : mac;
    }

    public static string SanitizeName(string? raw, string fallback)
    {
        var text = (raw ?? "").Trim();
        if (text.Length == 0) return fallback;
        var chars = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (ch < 0x20 || ch == 0x7f || ch == '|' || ch == ';') chars.Append(' ');
            else chars.Append(ch);
        }
        text = Regex.Replace(chars.ToString(), @"\s+", " ").Trim();
        if (text.Length == 0) return fallback;
        return text.Length <= 40 ? text : text[..40];
    }

    public static string EncodeName(string? raw, string fallback) =>
        Uri.EscapeDataString(SanitizeName(raw, fallback));

    public static string DecodeName(string? raw)
    {
        var text = raw ?? "";
        try { return Uri.UnescapeDataString(text); }
        catch { return text; }
    }

    public static string DescribeError(string? response)
    {
        var match = Regex.Match(response ?? "", @"(?:^|\n)error=([a-z0-9_]+)", RegexOptions.IgnoreCase);
        var code = match.Success ? match.Groups[1].Value.ToLowerInvariant() : "";
        return code switch
        {
            "invalid_bandwidth" => "啟用時上傳與下載頻寬都必須大於 0。",
            "invalid_up_kbps" or "invalid_down_kbps" => "頻寬值不合理。",
            "invalid_wifi_priority" or "invalid_lan_priority" or "invalid_priority" => "優先權需在 0 到 3 之間。",
            "invalid_mac" => "MAC 位址格式不正確。",
            "invalid_enabled" => "QoS 開關值不正確。",
            "busy" => "路由器忙碌中，請稍後再試。",
            _ => code.Length > 0 ? "路由器回報錯誤：" + code : "路由器未回覆成功。",
        };
    }

    public static bool IsOk(string response) =>
        (response ?? "").Split('\n').Any(line => line.Trim() == "ok=1") &&
        !Regex.IsMatch(response ?? "", @"(?:^|\n)error=", RegexOptions.IgnoreCase);

    private static async Task<string> GetApiAsync(
        string baseUrl, DlinkHnap.Session session, string target, CancellationToken ct)
    {
        var root = string.IsNullOrWhiteSpace(baseUrl)
            ? "http://192.168.1.1"
            : baseUrl.Trim().TrimEnd('/');
        var url = root + "/likej/api.php?action=qos&target=" + Uri.EscapeDataString(target ?? "");
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.TryAddWithoutValidation("Cookie", "uid=" + session.Cookie);
        req.Headers.TryAddWithoutValidation("Cache-Control", "no-store");
        using var resp = await Client.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("QoS API HTTP " + (int)resp.StatusCode);
        var text = await resp.Content.ReadAsStringAsync(ct);
        if (text.Contains("error=unauthorized", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("管理登入已失效");
        return text;
    }

    private static State ParseStatus(string text)
    {
        if (Regex.IsMatch(text ?? "", @"(?:^|\n)error=", RegexOptions.IgnoreCase))
            throw new InvalidOperationException(DescribeError(text));
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var devices = new List<DeviceRule>();
        foreach (var raw in (text ?? "").Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line == "DONE") continue;
            if (line.StartsWith("device=", StringComparison.Ordinal))
            {
                var parts = line[7..].Split('|');
                if (parts.Length < 5) continue;
                var mac = NormalizeMac(parts[0]);
                if (mac.Length == 0) continue;
                devices.Add(new DeviceRule(
                    mac,
                    DecodeName(parts[1]),
                    ParseInt(parts[2]),
                    ParseInt(parts[3]),
                    ParseInt(parts[4])));
                continue;
            }
            var eq = line.IndexOf('=');
            if (eq > 0) map[line[..eq]] = line[(eq + 1)..];
        }

        int Int(string key, int fallback) =>
            map.TryGetValue(key, out var value) ? ParseInt(value) : fallback;

        return new State(
            Int("enabled", 0) == 1,
            Int("up_kbps", 0),
            Int("down_kbps", 0),
            Int("wifi_priority", 1),
            Int("lan_priority", 2),
            Int("active", 0) == 1,
            map.TryGetValue("wan_dev", out var wan) ? wan : "-",
            map.TryGetValue("lan_devs", out var lan) ? lan : "-",
            devices.OrderBy(d => d.Mac, StringComparer.OrdinalIgnoreCase).ToList());
    }

    private static int ParseInt(string? value) =>
        int.TryParse((value ?? "").Trim(), out var n) ? n : 0;
}