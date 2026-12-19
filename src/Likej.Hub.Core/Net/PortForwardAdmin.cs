using System.Security;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>一筆埠轉發。Protocol 是路由器用的寫法：TCP、UDP、Both、Other。</summary>
public sealed record PortRule(
    bool Enabled,
    string Description,
    string Protocol,
    string LocalIp,
    int ExternalPort,
    int InternalPort,
    string Schedule = "",
    int ProtocolNumber = 0);

/// <summary>
/// 路由器埠轉發。DIR-822 讀寫 HNAP 的 Get/SetPortForwardingSettings（Likej 韌體
/// `/likej` 頁面使用的同一份清單；一次送出完整清單，舊的 VirtualServer 清單不互通）。
/// 這個介面只能外部埠對應相同內部埠，韌體最多 24 筆。寫入前備份、寫完重讀比對，
/// 不一致就還原，不會留下半套設定。
/// </summary>
public static class PortForwardAdmin
{
    public const int MaxEntries = 24;
    public const string DefaultSchedule = "ALWAYS";

    private static readonly Regex IpPattern = new(
        @"^((25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)\.){3}(25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)$",
        RegexOptions.Compiled);

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private sealed record BackupFile(int Version, long At, IReadOnlyList<PortRule> Rules);

    public static async Task<IReadOnlyList<PortRule>> ReadAsync(RouterConfig config, CancellationToken ct = default)
    {
        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        return await ReadAsync(config.Url, session, ct);
    }

    internal static async Task<IReadOnlyList<PortRule>> ReadAsync(
        string baseUrl, DlinkHnap.Session session, CancellationToken ct)
    {
        var xml = await DlinkHnap.CallAsync(baseUrl, session, "GetPortForwardingSettings", "", ct);
        var rules = new List<PortRule>();

        foreach (var block in DlinkHnap.Blocks(xml, "PortForwardingInfo"))
        {
            var enabled = string.Equals(Tag(block, "Enabled"), "true", StringComparison.OrdinalIgnoreCase);
            var description = Tag(block, "PortForwardingDescription");
            var localIp = Tag(block, "LocalIPAddress");
            var schedule = Tag(block, "ScheduleName");

            // 韌體用 TCPPorts/UDPPorts 字串存埠（可含逗號或 a-b 範圍），畫面一列只顯示
            // 一個埠，所以拆成一列一個埠；協定分開列讓刪除時只移除指定的那個埠。
            foreach (var port in ParsePorts(Tag(block, "TCPPorts")))
                rules.Add(new PortRule(enabled, description, "TCP", localIp, port, port, schedule));
            foreach (var port in ParsePorts(Tag(block, "UDPPorts")))
                rules.Add(new PortRule(enabled, description, "UDP", localIp, port, port, schedule));
        }

        return rules;
    }

    /// <summary>新增一筆轉發規則；成功回傳 null，失敗回傳可直接顯示的訊息。</summary>
    public static async Task<string?> AddAsync(
        RouterConfig config,
        string description,
        string protocol,
        int externalPort,
        int internalPort,
        string localIp,
        CancellationToken ct = default)
    {
        var error = Validate(description, protocol, externalPort, internalPort, localIp);
        if (error is not null) return error;
        if (externalPort != internalPort)
            return "D-Link 的埠轉發只能把外部埠轉到相同的內部埠，請把內外埠填成相同數字。";

        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        var before = await ReadAsync(config.Url, session, ct);

        if (before.Count >= MaxEntries)
            return "路由器最多隻能設定 " + MaxEntries + " 筆轉發規則（目前已滿）。";

        var wanted = Normalize(protocol);
        var clash = before.FirstOrDefault(r =>
            r.ExternalPort == externalPort && ProtocolOverlap(r.Protocol, wanted));

        if (clash is not null)
            return "外部埠 " + externalPort + " 已經被「" + Label(clash) + "」使用。";

        var list = before.ToList();
        list.Add(new PortRule(true, description.Trim(), wanted, localIp.Trim(),
            externalPort, externalPort, DefaultSchedule));

        return await CommitAsync(config, session, before, list, ct);
    }

    /// <summary>刪除指定的轉發規則；成功回傳 null。</summary>
    public static async Task<string?> DeleteAsync(
        RouterConfig config, PortRule rule, CancellationToken ct = default)
    {
        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        var before = await ReadAsync(config.Url, session, ct);

        var list = before.Where(r => !Matches(r, rule)).ToList();
        if (list.Count == before.Count)
            return "路由器上已經沒有這筆規則，請按重新整理。";

        return await CommitAsync(config, session, before, list, ct);
    }

    private static async Task<string?> CommitAsync(
        RouterConfig config,
        DlinkHnap.Session session,
        IReadOnlyList<PortRule> before,
        IReadOnlyList<PortRule> wanted,
        CancellationToken ct)
    {
        Backup(config, before);

        try
        {
            await WriteAsync(config.Url, session, wanted, ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return "路由器沒有接受這次變更，設定未修改。";
        }

        var after = await ReadAsync(config.Url, session, ct);
        if (Same(after, wanted)) return null;

        try
        {
            await WriteAsync(config.Url, session, before, ct);
        }
        catch
        {
            // 還原失敗時仍回報原始問題。
        }

        return "路由器寫入後內容不一致，已還原原本的規則。";
    }

    private static Task<string> WriteAsync(
        string baseUrl,
        DlinkHnap.Session session,
        IReadOnlyList<PortRule> rules,
        CancellationToken ct)
    {
        var inner = new StringBuilder("<PortForwardingList>");

        foreach (var rule in rules)
        {
            var protocol = Normalize(rule.Protocol);
            var tcp = protocol is "TCP" or "Both";
            var udp = protocol is "UDP" or "Both";

            inner.Append("<PortForwardingInfo>");
            inner.Append("<Enabled>").Append(rule.Enabled ? "true" : "false").Append("</Enabled>");
            inner.Append("<PortForwardingDescription>")
                .Append(SecurityElement.Escape(rule.Description))
                .Append("</PortForwardingDescription>");
            inner.Append("<TCPPorts>")
                .Append(tcp ? rule.ExternalPort.ToString() : "")
                .Append("</TCPPorts>");
            inner.Append("<UDPPorts>")
                .Append(udp ? rule.ExternalPort.ToString() : "")
                .Append("</UDPPorts>");
            inner.Append("<LocalIPAddress>")
                .Append(SecurityElement.Escape(rule.LocalIp))
                .Append("</LocalIPAddress>");
            inner.Append("<ScheduleName>")
                .Append(SecurityElement.Escape(string.IsNullOrWhiteSpace(rule.Schedule) ? DefaultSchedule : rule.Schedule))
                .Append("</ScheduleName>");
            inner.Append("</PortForwardingInfo>");
        }

        inner.Append("</PortForwardingList>");
        return DlinkHnap.CallAsync(baseUrl, session, "SetPortForwardingSettings", inner.ToString(), ct);
    }

    private static string? Validate(
        string description, string protocol, int externalPort, int internalPort, string localIp)
    {
        var proto = Normalize(protocol);
        if (proto is not ("TCP" or "UDP" or "Both"))
            return "協定只能是 TCP、UDP 或兩者。";
        if (externalPort is < 1 or > 65535 || internalPort is < 1 or > 65535)
            return "連接埠必須介於 1 到 65535。";
        if (description.Trim().Length > 60)
            return "描述最多 60 個字。";
        if (!IpPattern.IsMatch(localIp.Trim()))
            return "內部 IP 格式不正確：" + localIp;
        return null;
    }

    private static string Normalize(string protocol)
    {
        var text = protocol.Trim();
        if (text.Equals("TCP+UDP", StringComparison.OrdinalIgnoreCase) ||
            text.Equals("Both", StringComparison.OrdinalIgnoreCase))
            return "Both";
        if (text.Equals("UDP", StringComparison.OrdinalIgnoreCase)) return "UDP";
        if (text.Equals("TCP", StringComparison.OrdinalIgnoreCase)) return "TCP";
        return text;
    }

    private static IEnumerable<int> ParsePorts(string text)
    {
        var seen = new HashSet<int>();
        foreach (var raw in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var dash = raw.IndexOf('-');
            int start, end;
            if (dash < 0)
            {
                if (!int.TryParse(raw, out start) || start is < 1 or > 65535) continue;
                end = start;
            }
            else
            {
                if (!int.TryParse(raw[..dash].Trim(), out start) ||
                    !int.TryParse(raw[(dash + 1)..].Trim(), out end) ||
                    start is < 1 or > 65535 || end is < 1 or > 65535 || start > end) continue;
            }
            // 避免異常的超大範圍一次展開成幾萬列；正常規則只有幾個埠。
            if (end - start > 1024) end = start + 1024;
            for (var p = start; p <= end; p++)
                if (seen.Add(p)) yield return p;
        }
    }

    private static bool ProtocolOverlap(string left, string right)
    {
        var a = Normalize(left);
        var b = Normalize(right);
        return a.Equals(b, StringComparison.OrdinalIgnoreCase) || a.Equals("Both", StringComparison.OrdinalIgnoreCase) ||
               b.Equals("Both", StringComparison.OrdinalIgnoreCase);
    }

    private static string Tag(string xml, string name) => DlinkHnap.Tag(xml, name) ?? "";

    private static bool Matches(PortRule row, PortRule target) =>
        row.ExternalPort == target.ExternalPort &&
        row.InternalPort == target.InternalPort &&
        string.Equals(row.LocalIp, target.LocalIp, StringComparison.OrdinalIgnoreCase) &&
        ProtocolOverlap(row.Protocol, target.Protocol);

    private static IEnumerable<PortRule> Expand(IEnumerable<PortRule> rules)
    {
        foreach (var rule in rules)
        {
            var protocol = Normalize(rule.Protocol);
            if (protocol == "Both")
            {
                yield return rule with { Protocol = "TCP" };
                yield return rule with { Protocol = "UDP" };
            }
            else
            {
                yield return rule with { Protocol = protocol };
            }
        }
    }

    private static string Key(PortRule rule) =>
        string.Join("|",
            rule.Enabled ? "1" : "0",
            rule.Description,
            Normalize(rule.Protocol),
            rule.LocalIp.ToLowerInvariant(),
            rule.ExternalPort,
            rule.InternalPort,
            rule.Schedule);

    private static bool Same(IReadOnlyList<PortRule> left, IReadOnlyList<PortRule> right)
    {
        var a = Expand(left).Select(Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
        var b = Expand(right).Select(Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
        if (a.Count != b.Count) return false;
        for (var i = 0; i < a.Count; i++)
            if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
        return true;
    }

    public static string Label(PortRule rule)
    {
        var name = string.IsNullOrWhiteSpace(rule.Description) ? "未命名" : rule.Description;
        return name + "（" + rule.Protocol + " " + rule.ExternalPort + "）";
    }

    private static void Backup(RouterConfig config, IReadOnlyList<PortRule> rules)
    {
        try
        {
            RouterPaths.Ensure(config.Id);
            var payload = new BackupFile(1, DateTimeOffset.Now.ToUnixTimeMilliseconds(), rules);
            var path = RouterPaths.PortForwardBackupFile(config.Id);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(payload, JsonOptions));
            File.Move(tmp, path, true);
        }
        catch
        {
            // 備份失敗不應阻擋使用者操作。
        }
    }
}
