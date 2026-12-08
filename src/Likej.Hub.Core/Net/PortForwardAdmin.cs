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
/// 路由器埠轉發（虛擬伺服器）。DIR-822 的 SetVirtualServerSettings 是「整份清單覆寫」，
/// 所以每次都先讀回現有規則、修改、再整份寫回去；寫入前備份，寫完重讀比對，
/// 不一致就還原，不會留下半套設定。
/// </summary>
public static class PortForwardAdmin
{
    public const int MaxEntries = 24;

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
        var xml = await DlinkHnap.CallAsync(baseUrl, session, "GetVirtualServerSettings", "", ct);
        var rules = new List<PortRule>();

        foreach (var block in DlinkHnap.Blocks(xml, "VirtualServerInfo"))
        {
            var protocol = Tag(block, "ProtocolType");
            if (protocol.Length == 0) protocol = "TCP";

            rules.Add(new PortRule(
                string.Equals(Tag(block, "Enabled"), "true", StringComparison.OrdinalIgnoreCase),
                Tag(block, "VirtualServerDescription"),
                Normalize(protocol),
                Tag(block, "LocalIPAddress"),
                Port(Tag(block, "ExternalPort")),
                Port(Tag(block, "InternalPort")),
                Tag(block, "ScheduleName"),
                Port(Tag(block, "ProtocolNumber"))));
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

        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        var before = await ReadAsync(config.Url, session, ct);

        if (before.Count >= MaxEntries)
            return "路由器最多隻能設定 " + MaxEntries + " 筆轉發規則（目前已滿）。";

        var wanted = protocol.Trim();
        var clash = before.FirstOrDefault(r =>
            r.ExternalPort == externalPort &&
            (r.Protocol.Equals(wanted, StringComparison.OrdinalIgnoreCase) ||
             r.Protocol.Equals("Both", StringComparison.OrdinalIgnoreCase) ||
             wanted.Equals("Both", StringComparison.OrdinalIgnoreCase)));

        if (clash is not null)
            return "外部埠 " + externalPort + " 已經被「" + Label(clash) + "」使用。";

        var list = before.ToList();
        list.Add(new PortRule(true, description.Trim(), wanted, localIp.Trim(), externalPort, internalPort));

        return await CommitAsync(config, session, before, list, ct);
    }

    /// <summary>刪除指定的轉發規則；成功回傳 null。</summary>
    public static async Task<string?> DeleteAsync(
        RouterConfig config, PortRule rule, CancellationToken ct = default)
    {
        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        var before = await ReadAsync(config.Url, session, ct);

        var list = before.Where(r => !Same(r, rule)).ToList();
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
        var inner = new StringBuilder("<VirtualServerList>");

        foreach (var rule in rules)
        {
            inner.Append("<VirtualServerInfo>");
            inner.Append("<Enabled>").Append(rule.Enabled ? "true" : "false").Append("</Enabled>");
            inner.Append("<VirtualServerDescription>")
                .Append(SecurityElement.Escape(rule.Description))
                .Append("</VirtualServerDescription>");
            inner.Append("<ExternalPort>").Append(rule.ExternalPort).Append("</ExternalPort>");
            inner.Append("<InternalPort>").Append(rule.InternalPort).Append("</InternalPort>");
            inner.Append("<ProtocolType>").Append(rule.Protocol).Append("</ProtocolType>");
            inner.Append("<ProtocolNumber>").Append(rule.ProtocolNumber).Append("</ProtocolNumber>");
            inner.Append("<LocalIPAddress>").Append(rule.LocalIp).Append("</LocalIPAddress>");
            inner.Append("<ScheduleName>")
                .Append(SecurityElement.Escape(rule.Schedule))
                .Append("</ScheduleName>");
            inner.Append("</VirtualServerInfo>");
        }

        inner.Append("</VirtualServerList>");
        return DlinkHnap.CallAsync(baseUrl, session, "SetVirtualServerSettings", inner.ToString(), ct);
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

    private static string Tag(string xml, string name) => DlinkHnap.Tag(xml, name) ?? "";

    private static int Port(string text) => int.TryParse(text, out var value) ? value : 0;

    private static bool Same(PortRule a, PortRule b) =>
        a.ExternalPort == b.ExternalPort &&
        a.InternalPort == b.InternalPort &&
        string.Equals(a.LocalIp, b.LocalIp, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(a.Protocol, b.Protocol, StringComparison.OrdinalIgnoreCase);

    private static bool Same(IReadOnlyList<PortRule> left, IReadOnlyList<PortRule> right)
    {
        if (left.Count != right.Count) return false;
        for (var i = 0; i < left.Count; i++)
        {
            if (left[i].Enabled != right[i].Enabled) return false;
            if (left[i].Description != right[i].Description) return false;
            if (!Same(left[i], right[i])) return false;
            if (left[i].Schedule != right[i].Schedule) return false;
        }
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
