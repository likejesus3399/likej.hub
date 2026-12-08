using System.Text;
using Likej.Hub.Core;
using Likej.Hub.Core.Net;

Console.OutputEncoding = Encoding.UTF8;

if (args.Length >= 1 && args[0] == "--config-store")
{
    var loaded = ConfigStore.LoadAll();
    Console.WriteLine("loaded=" + loaded.Count);
    foreach (var c in loaded) Console.WriteLine("  " + c.Id + " | " + c.DisplayName + " | " + c.Url);

    loaded[0].Name = "主路由器";
    ConfigStore.SaveAll(loaded);

    var second = ConfigStore.New("http://192.168.2.1");
    second.Name = "二樓路由器";
    ConfigStore.Save(second);

    Console.WriteLine("after save:");
    foreach (var c in ConfigStore.LoadAll())
        Console.WriteLine("  " + c.Id + " | " + c.DisplayName + " | " + c.Url);

    Console.WriteLine("file: " + AppPaths.SettingsFile);
    return;
}

var config = ConfigStore.Load();

if (args.Length >= 1 && args[0] == "--bench-netlog")
{
    var total = args.Length >= 2 && int.TryParse(args[1], out var benchCount) ? benchCount : 50000;
    var dir = Path.Combine(Path.GetTempPath(), "hub-netlog-bench");
    if (Directory.Exists(dir)) Directory.Delete(dir, true);

    // 預先準備 120 種內容（不同目的地／埠），讓路由與統計真的被操到。
    var lines = new string[120];
    for (var i = 0; i < lines.Length; i++)
    {
        lines[i] = (i % 4) switch
        {
            0 => "<94> Drop TCP packet (src:192.168.1.167, sport:" + (40000 + i) +
                 ", dst:104.18.32." + (i % 50) + ", dport:443) by MAC filtering rule(s).",
            1 => "<94> Drop UDP packet (src:192.168.1.51, sport:5353, dst:224.0.251." + (i % 20) +
                 ", dport:5353) by MAC filtering rule(s).",
            2 => "<87> new client [1E:03:7C:A0:0C:3F] associated from BAND5G-1.1 (5 Ghz)",
            _ => "<87> DHCP Server sending ACK to 192.168.1.167. (Lease time = 604800)",
        };
    }

    var log = new NetworkLog(dir);
    var sw = System.Diagnostics.Stopwatch.StartNew();
    var parsed = 0;
    for (var i = 0; i < total; i++)
    {
        var ev = NetworkLog.Parse(DateTimeOffset.Now, lines[i % lines.Length], "192.168.1.1");
        if (ev is null) continue;
        log.Append(ev);
        parsed++;
    }
    log.Maintenance();
    sw.Stop();
    var size = Directory.GetFiles(dir).Sum(f => new FileInfo(f).Length);
    Console.WriteLine($"{parsed} events in {sw.Elapsed.TotalMilliseconds:0} ms = {parsed / sw.Elapsed.TotalSeconds:0} events/sec, log {size / 1024} KB");
    var rowsBefore = log.Devices(10).Count;
    log.MergeByIp(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["192.168.1.167"] = "1e:03:7c:a0:0c:3f",
    });
    Console.WriteLine($"device rows: {rowsBefore} -> {log.Devices(10).Count} after IP/MAC merge, destinations: {log.TopDestinations(10).Count}");
    log.Dispose();
    try { Directory.Delete(dir, true); } catch { }
    return;
}

if (args.Length >= 2 && args[0] == "--action")
{
    var action = args[1];
    var inner = args.Length >= 3 ? args[2] : "";
    var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password);
    var xml = await DlinkHnap.CallAsync(config.Url, session, action, inner);
    Console.WriteLine(xml);
    return;
}

if (args.Length >= 1 && args[0] == "--redial")
{
    var before = await RouterData.LoadAsync(config);
    Console.WriteLine($"before: {before.WanIp} / {before.WanState}");

    await RouterAdmin.RedialPppoeAsync(config, text => Console.WriteLine("  " + text));
    var up = await RouterAdmin.WaitUntilWanUpAsync(
        config, TimeSpan.FromMinutes(3), text => Console.WriteLine("  " + text));
    Console.WriteLine("wan up: " + up);

    var after = await RouterData.LoadAsync(config);
    Console.WriteLine($"after : {after.WanIp} / {after.WanState}");
    return;
}

if (args.Length >= 1 && args[0] == "--setblocklist")
{
    var target = args.Length >= 2
        ? args[1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
        : new List<string>();

    var before = await MacFilterAdmin.ReadAsync(config);
    Console.WriteLine($"before: enabled={before.Enabled} blocklist={!before.AllowList} macs={string.Join(",", before.Macs)}");

    var error = await MacFilterAdmin.SetBlocklistAsync(config, target);
    Console.WriteLine(error is null ? "write: ok" : "write: " + error);

    var after = await MacFilterAdmin.ReadAsync(config);
    Console.WriteLine($"after : enabled={after.Enabled} blocklist={!after.AllowList} macs={string.Join(",", after.Macs)}");
    return;
}

if (args.Length >= 1 && args[0] == "--ports")
{
    var rules = await PortForwardAdmin.ReadAsync(config);
    Console.WriteLine($"rules: {rules.Count}");
    foreach (var rule in rules)
        Console.WriteLine(
            $"  {(rule.Enabled ? "on " : "off")} {rule.Protocol,-4} {rule.ExternalPort} -> " +
            $"{rule.LocalIp}:{rule.InternalPort}  \"{rule.Description}\" schedule=\"{rule.Schedule}\"");
    return;
}

if (args.Length >= 5 && args[0] == "--addport")
{
    var description = args.Length >= 6 ? args[5] : "probe";
    var error = await PortForwardAdmin.AddAsync(
        config, description, args[1], int.Parse(args[2]), int.Parse(args[3]), args[4]);
    Console.WriteLine(error is null ? "add: ok" : "add: " + error);
    return;
}

if (args.Length >= 3 && args[0] == "--delport")
{
    var rules = await PortForwardAdmin.ReadAsync(config);
    var target = rules.FirstOrDefault(r => r.ExternalPort == int.Parse(args[2]) &&
        string.Equals(r.Protocol, args[1], StringComparison.OrdinalIgnoreCase));
    if (target is null)
    {
        Console.WriteLine("del: not found");
        return;
    }

    var error = await PortForwardAdmin.DeleteAsync(config, target);
    Console.WriteLine(error is null ? "del: ok" : "del: " + error);
    return;
}

if (args.Length >= 3 && args[0] == "--rename")
{
    var error = await DhcpAdmin.RenameAsync(config, args[1], args[2]);
    Console.WriteLine(error is null ? "rename: ok" : "rename: " + error);
    return;
}

if (args.Length >= 2 && args[0] == "--rename-clear")
{
    var error = await DhcpAdmin.RenameAsync(config, args[1], "");
    Console.WriteLine(error is null ? "rename-clear: ok" : "rename-clear: " + error);
    return;
}

if (args.Length >= 1 && args[0] == "--reservations")
{
    var clients = await DhcpAdmin.ReadAsync(config);
    Console.WriteLine("reservation: " + clients.Count(c => c.ReservedIp.Length > 0));
    foreach (var c in clients)
        Console.WriteLine(
            $"  {c.Mac} ip={(c.Ip.Length == 0 ? "-" : c.Ip)} " +
            $"reserve={(c.ReservedIp.Length == 0 ? "-" : c.ReservedIp)} type={c.Type} name={c.Name}");
    return;
}

if (args.Length >= 3 && args[0] == "--reserve")
{
    var error = await DhcpAdmin.SetAsync(config, args[1], args[2], args.Length >= 4 ? args[3] : "");
    Console.WriteLine(error is null ? "reserve: ok" : "reserve: " + error);
    return;
}

if (args.Length >= 2 && args[0] == "--release")
{
    var error = await DhcpAdmin.ClearAsync(config, args[1], "");
    Console.WriteLine(error is null ? "release: ok" : "release: " + error);
    return;
}

if (args.Length >= 2 && args[0] == "--get")
{
    var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password);
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    http.DefaultRequestHeaders.TryAddWithoutValidation("Cookie", session.Cookie);
    var text = await http.GetStringAsync(new Uri(new Uri(config.Url.TrimEnd('/') + "/"), args[1].TrimStart('/')));
    Console.WriteLine(text.Length > 60000 ? text[..60000] : text);
    return;
}

if (args.Length >= 1 && args[0] == "--traffic")
{
    var first = await RouterData.LoadAsync(config);
    await Task.Delay(TimeSpan.FromSeconds(6));
    var second = await RouterData.LoadAsync(config);
    foreach (var now in second.Traffic)
    {
        var before = first.Traffic.FirstOrDefault(t =>
            string.Equals(t.Interface, now.Interface, StringComparison.OrdinalIgnoreCase));
        var seconds = 6.0;
        var down = before is null ? 0 : (now.Received - before.Received) / seconds;
        var up = before is null ? 0 : (now.Sent - before.Sent) / seconds;
        Console.WriteLine(
            $"{now.Interface,-9} rx={UiFormat(now.Received),-10} tx={UiFormat(now.Sent),-10} " +
            $"down={UiFormat((long)Math.Max(0, down))}/s up={UiFormat((long)Math.Max(0, up))}/s " +
            $"session={now.Session} errors={now.Errors}");
    }
    return;
}

if (args.Length >= 1 && args[0] == "--webfilter")
{
    var state = await WebFilterAdmin.ReadAsync(config);
    Console.WriteLine($"enabled: {state.Enabled}  count={state.Urls.Count}");
    foreach (var url in state.Urls) Console.WriteLine("  " + url);
    return;
}

if (args.Length >= 2 && args[0] == "--blockurl")
{
    var list = (await WebFilterAdmin.ReadUrlsAsync(config)).ToList();
    var domain = args[1].Trim().ToLowerInvariant();
    if (!list.Contains(domain, StringComparer.OrdinalIgnoreCase)) list.Add(domain);
    var error = await WebFilterAdmin.ApplyAsync(config, list);
    Console.WriteLine(error is null ? $"block: ok ({list.Count})" : "block: " + error);
    return;
}

if (args.Length >= 2 && args[0] == "--unblockurl")
{
    var list = (await WebFilterAdmin.ReadUrlsAsync(config)).ToList();
    list.RemoveAll(u => string.Equals(u, args[1].Trim(), StringComparison.OrdinalIgnoreCase));
    if (list.Count == 0)
    {
        var off = await WebFilterAdmin.DisableAsync(config);
        Console.WriteLine(off is null ? "unblock: ok (清單已空，已關閉)" : "unblock: " + off);
        return;
    }

    var error = await WebFilterAdmin.ApplyAsync(config, list);
    Console.WriteLine(error is null ? $"unblock: ok ({list.Count})" : "unblock: " + error);
    return;
}

if (args.Length >= 1 && args[0] == "--reboot-schedule")
{
    var state = await RebootScheduleAdmin.ReadAsync(config);
    Console.WriteLine($"schedule: {state.Describe}  day={state.Day} hour={state.Hour} minute={state.Minute}");
    return;
}

if (args.Length >= 4 && args[0] == "--set-reboot")
{
    var error = await RebootScheduleAdmin.SetAsync(config, int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3]));
    Console.WriteLine(error is null ? "set-reboot: ok" : "set-reboot: " + error);
    return;
}

if (args.Length >= 1 && args[0] == "--clear-reboot")
{
    var error = await RebootScheduleAdmin.ClearAsync(config);
    Console.WriteLine(error is null ? "clear-reboot: ok" : "clear-reboot: " + error);
    return;
}

static string UiFormat(long bytes)
{
    var n = (double)bytes;
    string[] units = { "B", "KB", "MB", "GB", "TB" };
    var i = 0;
    while (n >= 1024 && i < units.Length - 1) { n /= 1024; i++; }
    return n.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + units[i];
}

if (args.Length >= 3)
{
    config.Url = args[0];
    config.User = args[1];
    config.Password = args[2];
    ConfigStore.Save(config);
    Console.WriteLine("已儲存設定。");
}

Console.WriteLine($"URL   : {config.Url}");
Console.WriteLine($"User  : {config.User}");
Console.WriteLine($"Pass  : {(config.Password.Length == 0 ? "(空白)" : "***")}");

Console.WriteLine("讀取路由器中…");

try
{
    var info = await RouterData.LoadAsync(config);
    Console.WriteLine($"WAN   : {info.WanIp} / {info.WanState} / {info.WanType}");
    Console.WriteLine($"LAN   : {info.LanIp} {info.Mask}  DHCP={info.Dhcp}  self={info.SelfIp}");
    Console.WriteLine($"Wi-Fi : {info.Ssid} ch{info.Channel} {info.WifiMode} {info.TxPower}%");
    Console.WriteLine($"Clients: {info.Clients.Count} (online {info.Clients.Count(c => c.Online)})");
    foreach (var c in info.Clients)
    {
        Console.WriteLine(
            $"{(c.Online ? "ON " : "off")} {(c.Wireless ? "wifi" : "lan ")} " +
            $"{c.Ip,-15} {c.Mac} {c.BestName,-24} " +
            $"type={c.Type}/{c.Os} sure={c.Sure} sig={c.Signal} link={c.LinkIn}/{c.LinkOut}");
    }
    foreach (var t in info.Traffic)
        Console.WriteLine(
            $"traffic {t.Interface,-9} rx={UiFormat(t.Received),-10} tx={UiFormat(t.Sent),-10} " +
            $"session={t.Session} errors={t.Errors}");

    File.WriteAllText(AppPaths.LogFile,
        $"OK {DateTime.Now:O}{Environment.NewLine}" +
        $"clients={info.Clients.Count} online={info.Clients.Count(c => c.Online)}{Environment.NewLine}" +
        string.Join(Environment.NewLine, info.Clients.Select(c =>
            $"{(c.Online ? "ON" : "off")} {(c.Wireless ? "wifi" : "lan")} {c.Ip} {c.Mac} {c.BestName} type={c.Type} os={c.Os} sure={c.Sure}")));
}
catch (Exception ex)
{
    Console.WriteLine("失敗: " + ex);
    File.WriteAllText(AppPaths.LogFile, $"FAIL {DateTime.Now:O}{Environment.NewLine}{ex}");
    Environment.ExitCode = 1;
}
