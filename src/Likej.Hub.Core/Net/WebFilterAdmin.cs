using System.Text;
using System.Text.Json;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 網站過濾（封鎖清單）。路由器自己就有這份清單，這裡只做「整份讀、整份寫」，
/// 寫完立刻讀回來比對，對不上就還原。
/// </summary>
/// <remarks>
/// 韌體的實作只比對 HTTP（port 80）的 Host，HTTPS 流量完全不會被檢查，
/// 所以被封鎖的網站用 https:// 連仍然進得去。UI 要照實說明。
/// </remarks>
public static class WebFilterAdmin
{
    public const int MaxEntries = 40;

    public sealed record State(bool Enabled, IReadOnlyList<string> Urls);

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private sealed record BackupFile(int Version, long At, bool Enabled, IReadOnlyList<string> Urls);

    public static async Task<IReadOnlyList<string>> ReadUrlsAsync(RouterConfig config, CancellationToken ct = default)
    {
        var state = await ReadAsync(config, ct);
        return state.Urls;
    }

    public static async Task<State> ReadAsync(RouterConfig config, CancellationToken ct = default)
    {
        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        return await ReadAsync(config.Url, session, ct);
    }

    internal static async Task<State> ReadAsync(string baseUrl, DlinkHnap.Session session, CancellationToken ct)
    {
        var xml = await DlinkHnap.CallAsync(baseUrl, session, "GetWebFilterSettings", "", ct);
        var result = DlinkHnap.Tag(xml, "GetWebFilterSettingsResult") ?? "";
        var method = DlinkHnap.Tag(xml, "WebFilterMethod") ?? "";
        var urls = DlinkHnap.Blocks(xml, "string")
            .Select(Normalize)
            .Where(u => u.Length > 0)
            .ToList();

        // policy 是 DISABLE 時韌體直接回 ERROR，代表目前沒有啟用網站過濾。
        var enabled = !string.Equals(result, "ERROR", StringComparison.OrdinalIgnoreCase) && method.Length > 0;
        return new State(enabled, urls);
    }

    /// <summary>把封鎖清單整份換掉；成功回傳 null，否則是可顯示的錯誤訊息。</summary>
    public static async Task<string?> ApplyAsync(
        RouterConfig config, IReadOnlyList<string> urls, CancellationToken ct = default)
    {
        var wanted = urls.Select(Normalize).Where(u => u.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (wanted.Count == 0) return await DisableAsync(config, ct);
        if (wanted.Count > MaxEntries) return "最多只能放 " + MaxEntries + " 個網站。";
        if (wanted.Any(u => !IsDomain(u))) return "網址格式不正確，請輸入像 example.com 這樣的網域。";

        try
        {
            var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
            var before = await ReadAsync(config.Url, session, ct);
            Backup(config, before);

            await WriteAsync(config.Url, session, wanted, ct);

            var after = await ReadAsync(config.Url, session, ct);
            var same = after.Enabled &&
                       after.Urls.Count == wanted.Count &&
                       after.Urls.OrderBy(u => u, StringComparer.OrdinalIgnoreCase)
                                 .SequenceEqual(wanted.OrderBy(u => u, StringComparer.OrdinalIgnoreCase));

            if (!same)
            {
                if (before.Urls.Count > 0) await WriteAsync(config.Url, session, before.Urls.ToList(), ct);
                return "路由器沒有接受這份封鎖清單，已還原成原本的設定。";
            }

            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return "網站過濾設定失敗：" + ex.Message;
        }
    }

    /// <summary>關閉網站過濾（保留清單內容，只是停用）。</summary>
    public static async Task<string?> DisableAsync(RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
            var before = await ReadAsync(config.Url, session, ct);
            Backup(config, before);

            await WriteAsync(config.Url, session, Array.Empty<string>(), ct);
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return "關閉網站過濾失敗：" + ex.Message;
        }
    }

    private static async Task WriteAsync(
        string baseUrl, DlinkHnap.Session session, IReadOnlyList<string> urls, CancellationToken ct)
    {
        var inner = new StringBuilder();
        inner.Append("<WebFilterMethod>DENY</WebFilterMethod>");
        inner.Append("<NumberOfEntry>").Append(urls.Count).Append("</NumberOfEntry>");
        inner.Append("<WebFilterURLs>");
        foreach (var url in urls)
            inner.Append("<string>").Append(System.Security.SecurityElement.Escape(url)).Append("</string>");
        inner.Append("</WebFilterURLs>");

        var xml = await DlinkHnap.CallAsync(baseUrl, session, "SetWebFilterSettings", inner.ToString(), ct);
        var result = DlinkHnap.Tag(xml, "SetWebFilterSettingsResult") ?? "";
        if (result.StartsWith("ERROR", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(result);
    }

    /// <summary>去掉 http://、路徑與結尾斜線，只留網域；同時轉小寫。</summary>
    private static string Normalize(string value)
    {
        var text = (value ?? "").Trim().ToLowerInvariant();
        var scheme = text.IndexOf("://", StringComparison.Ordinal);
        if (scheme >= 0) text = text[(scheme + 3)..];

        var cut = text.IndexOfAny(new[] { '/', '?', '#', ':' });
        if (cut >= 0) text = text[..cut];

        return text.Trim('.');
    }

    private static bool IsDomain(string value) =>
        value.Length is > 2 and < 100 &&
        value.Contains('.') &&
        !value.Contains(' ') &&
        value.All(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_');

    private static void Backup(RouterConfig config, State state)
    {
        try
        {
            RouterPaths.Ensure(config.Id);
            var file = new BackupFile(1, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), state.Enabled, state.Urls);
            File.WriteAllText(RouterPaths.WebFilterBackupFile(config.Id), JsonSerializer.Serialize(file, Json));
        }
        catch
        {
            // 備份失敗不影響主要流程
        }
    }
}
