using System.Net;
using System.Security;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 讀取路由器用戶端清單（含 DHCP 保留狀態）。Type 為 OFFLINE 代表保留中但目前不在線。
/// </summary>
public sealed record DhcpClient(
    string Mac, string Ip, string Type, string DeviceName, string NickName, string ReservedIp)
{
    public bool Online =>
        !string.IsNullOrWhiteSpace(Type) &&
        !Type.Equals("OFFLINE", StringComparison.OrdinalIgnoreCase);

    public string Name
    {
        get
        {
            var raw = !string.IsNullOrWhiteSpace(NickName) ? NickName : DeviceName;
            if (string.IsNullOrWhiteSpace(raw)) return "";
            try
            {
                return Uri.UnescapeDataString(raw).Trim();
            }
            catch
            {
                return raw.Trim();
            }
        }
    }
}

/// <summary>
/// DHCP 保留（固定 IP）。這台路由器的 HNAP 沒有專門的保留動作，設定夾在
/// GetClientInfo／SetClientInfo 裡，以 MAC 為鍵寫入 ReserveIP。
/// 寫入只影響指定的那一筆，其他保留不會被動到。
/// </summary>
public static class DhcpAdmin
{
    public const int MaxReservations = 24;
    public const int MaxNameLength = 32;

    private static readonly Regex MacPattern =
        new("^[0-9a-f]{2}(:[0-9a-f]{2}){5}$", RegexOptions.IgnoreCase);

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private sealed record BackupFile(
        [property: JsonPropertyName("version")] int Version,
        [property: JsonPropertyName("at")] long At,
        [property: JsonPropertyName("clients")] IReadOnlyList<DhcpClient> Clients);

    public static async Task<IReadOnlyList<DhcpClient>> ReadAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        return await ReadAsync(config.Url, session, ct);
    }

    internal static async Task<IReadOnlyList<DhcpClient>> ReadAsync(
        string baseUrl, DlinkHnap.Session session, CancellationToken ct)
    {
        var xml = await DlinkHnap.CallAsync(baseUrl, session, "GetClientInfo", "", ct);
        var list = new List<DhcpClient>();
        foreach (var block in DlinkHnap.Blocks(xml, "ClientInfo"))
        {
            var mac = Tag(block, "MacAddress");
            if (mac.Length == 0) continue;
            list.Add(new DhcpClient(
                mac,
                Tag(block, "IPv4Address"),
                Tag(block, "Type"),
                Tag(block, "DeviceName"),
                Tag(block, "NickName"),
                Tag(block, "ReserveIP")));
        }
        return list;
    }

    /// <summary>把指定 MAC 固定到某個 IP；成功回傳 null，否則回傳可顯示的錯誤。</summary>
    public static async Task<string?> SetAsync(
        RouterConfig config, string mac, string ip, string name, CancellationToken ct = default)
    {
        mac = mac.Trim();
        ip = ip.Trim();
        if (!MacPattern.IsMatch(mac)) return "MAC 格式不正確。";
        if (!IPAddress.TryParse(ip, out var address) ||
            address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            return "IP 位址格式不正確。";

        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);

        var lan = await DlinkHnap.CallAsync(config.Url, session, "GetRouterLanSettings", "", ct);
        if (ip == Tag(lan, "RouterIPAddress"))
            return "不能保留路由器自己的位址。";

        var before = await ReadAsync(config.Url, session, ct);
        var previous = before.FirstOrDefault(c => Same(c.Mac, mac))?.ReservedIp ?? "";
        var reserved = before.Count(c => c.ReservedIp.Length > 0);

        var taken = before.FirstOrDefault(c => c.ReservedIp == ip && !Same(c.Mac, mac));
        if (taken is not null)
            return ip + " 已經保留給 " + Label(taken) + "。";

        var used = before.FirstOrDefault(c => c.Ip == ip && !Same(c.Mac, mac));
        if (used is not null)
            return ip + " 目前由 " + Label(used) + " 使用，請換一個位址。";

        if (previous.Length == 0 && reserved >= MaxReservations)
            return "路由器的固定 IP 已達 " + MaxReservations + " 筆上限。";

        Backup(config, before);
        try
        {
            await WriteAsync(config.Url, session, mac, name, ip, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Explain(ex);
        }

        var after = await ReadAsync(config.Url, session, ct);
        if (after.FirstOrDefault(c => Same(c.Mac, mac))?.ReservedIp == ip) return null;

        await TryRestore(config.Url, session, mac, name, previous, ct);
        return "路由器沒有接受這個保留位址，已還原成原本的設定。";
    }

    /// <summary>修改路由器上顯示的裝置名稱；成功回傳 null。空字串代表清除自訂名稱。</summary>
    public static async Task<string?> RenameAsync(
        RouterConfig config, string mac, string name, CancellationToken ct = default)
    {
        mac = mac.Trim();
        name = (name ?? "").Trim();
        if (!MacPattern.IsMatch(mac)) return "MAC 格式不正確。";
        if (name.Length > MaxNameLength) return "名稱最多 " + MaxNameLength + " 個字元。";
        if (name.Any(char.IsControl)) return "名稱不能包含換行或控制字元。";

        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        var before = await ReadAsync(config.Url, session, ct);
        var entry = before.FirstOrDefault(c => Same(c.Mac, mac));
        if (entry is null) return "路由器目前沒有這台裝置的資料。";

        var previous = entry.NickName;
        if (Decode(previous) == name) return null;

        Backup(config, before);
        try
        {
            await WriteAsync(config.Url, session, mac, name, entry.ReservedIp, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Explain(ex);
        }

        var after = await ReadAsync(config.Url, session, ct);
        if (Decode(after.FirstOrDefault(c => Same(c.Mac, mac))?.NickName ?? "") == name) return null;

        await TryRestore(config.Url, session, mac, previous, entry.ReservedIp, ct);
        return "路由器沒有接受這個名稱，已還原。";
    }

    /// <summary>取消固定，保留裝置名稱；成功回傳 null。</summary>
    public static async Task<string?> ClearAsync(
        RouterConfig config, string mac, string name, CancellationToken ct = default)
    {
        mac = mac.Trim();
        if (!MacPattern.IsMatch(mac)) return "MAC 格式不正確。";

        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        var before = await ReadAsync(config.Url, session, ct);
        var entry = before.FirstOrDefault(c => Same(c.Mac, mac));
        if (entry is null || entry.ReservedIp.Length == 0) return null;

        var keep = !string.IsNullOrWhiteSpace(name) ? name : entry.Name;
        Backup(config, before);
        try
        {
            await WriteAsync(config.Url, session, mac, keep, "", ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Explain(ex);
        }

        var after = await ReadAsync(config.Url, session, ct);
        if ((after.FirstOrDefault(c => Same(c.Mac, mac))?.ReservedIp ?? "").Length == 0) return null;

        await TryRestore(config.Url, session, mac, keep, entry.ReservedIp, ct);
        return "路由器沒有取消這個固定位址，已還原。";
    }

    private static Task WriteAsync(
        string baseUrl, DlinkHnap.Session session,
        string mac, string name, string ip, CancellationToken ct)
    {
        var inner =
            "<ClientInfoLists><ClientInfo>" +
            "<MacAddress>" + mac + "</MacAddress>" +
            "<NickName>" + SecurityElement.Escape(name) + "</NickName>" +
            "<ReserveIP>" + ip + "</ReserveIP>" +
            "</ClientInfo></ClientInfoLists>";
        return DlinkHnap.CallAsync(baseUrl, session, "SetClientInfo", inner, ct);
    }

    private static async Task TryRestore(
        string baseUrl, DlinkHnap.Session session,
        string mac, string name, string ip, CancellationToken ct)
    {
        try
        {
            await WriteAsync(baseUrl, session, mac, name, ip, ct);
        }
        catch
        {
            // 還原失敗就只能讓使用者手動處理
        }
    }

    private static void Backup(RouterConfig config, IReadOnlyList<DhcpClient> clients)
    {
        try
        {
            RouterPaths.Ensure(config.Id);
            var file = new BackupFile(1, DateTimeOffset.Now.ToUnixTimeMilliseconds(), clients);
            var path = RouterPaths.DhcpBackupFile(config.Id);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(file, Json));
            File.Move(tmp, path, true);
        }
        catch
        {
            // 備份只是保險，失敗不擋操作
        }
    }

    private static string Explain(Exception ex) =>
        ex.Message.Contains("拒絕", StringComparison.Ordinal)
            ? "路由器拒絕了這個設定（可能位址衝突或已達上限）。"
            : "寫入失敗：" + ex.Message;

    private static string Label(DhcpClient c) => c.Name.Length > 0 ? c.Name : c.Mac;

    private static string Decode(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        try
        {
            return Uri.UnescapeDataString(value).Trim();
        }
        catch
        {
            return value.Trim();
        }
    }

    private static bool Same(string a, string b) =>
        string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static string Tag(string xml, string name) => (DlinkHnap.Tag(xml, name) ?? "").Trim();
}
