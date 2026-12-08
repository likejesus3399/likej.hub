using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>路由器側的 syslog 設定：是否送出，以及送到哪個 IP（埠固定 UDP 514）。</summary>
public sealed record SyslogSettings(bool Enabled, string Ip);

/// <summary>
/// 讀寫路由器的 syslog 導向位址。寫入前備份、寫完重讀驗證，不一致就還原。
/// </summary>
public static class SyslogAdmin
{
    private sealed record BackupFile(int Version, long At, bool Enabled, string Ip);

    public static async Task<SyslogSettings> ReadAsync(RouterConfig config, CancellationToken ct = default)
    {
        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        return await ReadAsync(config.Url, session, ct);
    }

    internal static async Task<SyslogSettings> ReadAsync(
        string baseUrl, DlinkHnap.Session session, CancellationToken ct = default)
    {
        var xml = await DlinkHnap.CallAsync(baseUrl, session, "GetSysLogSettings", "", ct);
        var enabled = string.Equals(DlinkHnap.Tag(xml, "SysLog"), "true", StringComparison.OrdinalIgnoreCase);
        var ip = (DlinkHnap.Tag(xml, "IPAddress") ?? "").Trim();
        return new SyslogSettings(enabled, ip);
    }

    /// <summary>把路由器的 syslog 導向指定 IPv4；成功回傳 null。</summary>
    public static async Task<string?> SetAsync(
        RouterConfig config, string ip, CancellationToken ct = default)
    {
        ip = (ip ?? "").Trim();
        if (!IPAddress.TryParse(ip, out var parsed) ||
            parsed.AddressFamily != AddressFamily.InterNetwork ||
            IPAddress.IsLoopback(parsed) ||
            ip == "0.0.0.0")
            return "請輸入這台電腦在區網中的 IPv4 位址。";

        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        var before = await ReadAsync(config.Url, session, ct);
        if (before.Enabled && before.Ip == ip) return null;

        Backup(config.Id, before);
        try
        {
            await WriteAsync(config.Url, session, ip, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return "路由器沒有接受設定：" + ex.Message;
        }

        var after = await ReadAsync(config.Url, session, ct);
        if (after.Enabled && after.Ip == ip) return null;

        try
        {
            if (before.Enabled) await WriteAsync(config.Url, session, before.Ip, ct);
        }
        catch
        {
            // 還原失敗時仍回報原始問題
        }

        return "路由器沒有套用這個位址，已還原原本的設定。";
    }

    private static async Task WriteAsync(
        string baseUrl, DlinkHnap.Session session, string ip, CancellationToken ct)
    {
        var inner = "<SysLog>true</SysLog><IPAddress>" + WebUtility.HtmlEncode(ip) + "</IPAddress>";
        await DlinkHnap.CallAsync(baseUrl, session, "SetSysLogSettings", inner, ct);
    }

    private static void Backup(string? routerId, SyslogSettings state)
    {
        try
        {
            RouterPaths.Ensure(routerId);
            var path = RouterPaths.SyslogBackupFile(routerId);
            var model = new BackupFile(1, DateTimeOffset.Now.ToUnixTimeSeconds(), state.Enabled, state.Ip);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, path, overwrite: true);
        }
        catch
        {
            // 備份失敗不阻擋設定
        }
    }
}
