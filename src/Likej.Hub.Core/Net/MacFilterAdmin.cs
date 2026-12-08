using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 路由器 MAC 過濾。DIR-822 的封鎖清單是 policy=DROP：名單上的 MAC 一律被 iptables 丟棄，
/// 其他裝置照常通行，所以「封鎖某人」不會影響其他人。寫入前先備份，寫完重讀比對，
/// 不一致就還原原本的設定。
/// </summary>
public static class MacFilterAdmin
{
    public const int MaxEntries = 32;

    private static readonly Regex MacPattern =
        new("^([0-9a-f]{2}:){5}[0-9a-f]{2}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public sealed record State(bool Enabled, bool AllowList, IReadOnlyList<string> Macs);

    private sealed record BackupFile(
        int Version, long At, bool Enabled, bool AllowList, IReadOnlyList<string> Macs);

    public static async Task<State> ReadAsync(RouterConfig config, CancellationToken ct = default)
    {
        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        return await ReadAsync(config.Url, session, ct);
    }

    internal static async Task<State> ReadAsync(string baseUrl, DlinkHnap.Session session, CancellationToken ct)
    {
        var xml = await DlinkHnap.CallAsync(baseUrl, session, "GetMACFilters", "", ct);
        var enabled = string.Equals(DlinkHnap.Tag(xml, "Enabled"), "true", StringComparison.OrdinalIgnoreCase);

        // 韌體的 IsAllowList 是 policy != "ACCEPT"：true 代表「封鎖清單」。
        var allowList = !string.Equals(DlinkHnap.Tag(xml, "IsAllowList"), "true", StringComparison.OrdinalIgnoreCase);

        var macs = new List<string>();
        var list = Regex.Match(xml, "<MACList>(.*?)</MACList>", RegexOptions.Singleline);
        if (list.Success)
        {
            macs.AddRange(DlinkHnap.Blocks(list.Groups[1].Value, "string")
                .Select(m => m.Trim().ToLowerInvariant())
                .Where(m => m.Length > 0));
        }

        return new State(enabled, allowList, macs);
    }

    /// <summary>
    /// 把封鎖清單換成指定的 MAC。成功回傳 null，失敗回傳可直接顯示的錯誤訊息。
    /// </summary>
    public static async Task<string?> SetBlocklistAsync(
        RouterConfig config, IReadOnlyList<string> macs, CancellationToken ct = default)
    {
        var wanted = macs
            .Select(m => m.Trim().ToLowerInvariant())
            .Where(m => m.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var invalid = wanted.FirstOrDefault(m => !MacPattern.IsMatch(m));
        if (invalid is not null) return "MAC 格式不正確：" + invalid;
        if (wanted.Count > MaxEntries) return "封鎖清單最多 " + MaxEntries + " 筆（目前 " + wanted.Count + " 筆）。";

        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        var before = await ReadAsync(config.Url, session, ct);

        if (before.Enabled && before.AllowList)
            return "路由器目前是「僅允許清單」模式，改寫會把其他裝置全部擋掉。請先到路由器介面改回封鎖清單。";

        Backup(config, before);

        await WriteAsync(config.Url, session, wanted.Count > 0, false, wanted, ct);

        var after = await ReadAsync(config.Url, session, ct);
        var count = await CountAsync(config.Url, session, ct);
        var applied = after.Enabled == (wanted.Count > 0) &&
                      after.Macs.OrderBy(m => m, StringComparer.OrdinalIgnoreCase)
                          .SequenceEqual(wanted.OrderBy(m => m, StringComparer.OrdinalIgnoreCase)) &&
                      (wanted.Count == 0 || count == wanted.Count);

        if (applied) return null;

        try
        {
            await WriteAsync(config.Url, session, before.Enabled, before.AllowList, before.Macs, ct);
        }
        catch
        {
            // 還原也失敗時，至少回報原本的失敗原因。
        }

        return "路由器沒有接受這次變更，已還原原本的設定。";
    }

    /// <summary>
    /// 一定要用 SetMACFilters2：舊的 SetMACFilters 只寫名單，不會寫 entry/enable 與 count，
    /// iptables 的規則產生器因此整批跳過（名單看得到、卻完全沒有擋）。路由器自己的網頁也是用 2。
    /// </summary>
    private static Task<string> WriteAsync(
        string baseUrl,
        DlinkHnap.Session session,
        bool enabled,
        bool allowList,
        IReadOnlyList<string> macs,
        CancellationToken ct)
    {
        var inner = new StringBuilder();
        inner.Append("<Enabled>").Append(enabled ? "true" : "false").Append("</Enabled>");
        inner.Append("<IsAllowList>").Append(allowList ? "true" : "false").Append("</IsAllowList>");
        inner.Append("<MACList>");
        foreach (var mac in macs)
        {
            inner.Append("<MACInfo>");
            inner.Append("<MacAddress>").Append(mac).Append("</MacAddress>");
            inner.Append("<DeviceName></DeviceName>");
            inner.Append("<ScheduleName>Always</ScheduleName>");
            inner.Append("</MACInfo>");
        }
        inner.Append("</MACList>");

        return DlinkHnap.CallAsync(baseUrl, session, "SetMACFilters2", inner.ToString(), ct);
    }

    private static async Task<int> CountAsync(string baseUrl, DlinkHnap.Session session, CancellationToken ct)
    {
        var xml = await DlinkHnap.CallAsync(baseUrl, session, "GetMACFilters2", "", ct);
        return int.TryParse(DlinkHnap.Tag(xml, "MACFilter_cnt"), out var count) ? count : -1;
    }

    private static void Backup(RouterConfig config, State state)
    {
        try
        {
            RouterPaths.Ensure(config.Id);
            var payload = new BackupFile(
                1, DateTimeOffset.Now.ToUnixTimeMilliseconds(), state.Enabled, state.AllowList, state.Macs);
            var path = RouterPaths.MacFilterBackupFile(config.Id);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(payload, JsonOptions));
            File.Move(tmp, path, true);
        }
        catch
        {
            // 備份失敗不應該阻擋使用者操作。
        }
    }
}
