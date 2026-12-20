namespace Likej.Hub.Core;

/// <summary>
/// 每台路由器的資料位置。第一台（default）沿用原本根目錄的檔案，其他路由器放到 routers\&lt;id&gt;，
/// 這樣升級後既有紀錄不會不見。
/// </summary>
public static class RouterPaths
{
    public const string DefaultId = "default";

    public static string ScopeDir(string? routerId)
    {
        if (string.IsNullOrWhiteSpace(routerId) ||
            string.Equals(routerId, DefaultId, StringComparison.OrdinalIgnoreCase))
            return AppPaths.DataDir;

        var safe = new string(routerId.Where(char.IsLetterOrDigit).ToArray());
        if (safe.Length == 0) safe = "router";
        return Path.Combine(AppPaths.DataDir, "routers", safe);
    }

    public static string NetworkLogDir(string? routerId) => Path.Combine(ScopeDir(routerId), "netlog");
    public static string OutageFile(string? routerId) => Path.Combine(ScopeDir(routerId), "outages.json");
    public static string RemovedDevicesFile(string? routerId) => Path.Combine(ScopeDir(routerId), "removed_devices.json");
    public static string MacFilterBackupFile(string? routerId) => Path.Combine(ScopeDir(routerId), "macfilter_backup.json");
    public static string PortForwardBackupFile(string? routerId) => Path.Combine(ScopeDir(routerId), "portforward_backup.json");
    public static string WebFilterBackupFile(string? routerId) => Path.Combine(ScopeDir(routerId), "webfilter_backup.json");
    public static string RebootBackupFile(string? routerId) => Path.Combine(ScopeDir(routerId), "reboot_backup.json");
    public static string DhcpBackupFile(string? routerId) => Path.Combine(ScopeDir(routerId), "dhcp_backup.json");
    public static string SyslogBackupFile(string? routerId) => Path.Combine(ScopeDir(routerId), "syslog_backup.json");

    public static void Ensure(string? routerId = null) => Directory.CreateDirectory(ScopeDir(routerId));

    /// <summary>裝置歷史的 key；第一台保持原本的 MAC，其他路由器加上前置碼避免互相覆蓋。</summary>
    public static string DeviceKey(string? routerId, string mac)
    {
        mac = (mac ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(routerId) ||
            string.Equals(routerId, DefaultId, StringComparison.OrdinalIgnoreCase))
            return mac;
        return routerId.Trim().ToLowerInvariant() + "|" + mac;
    }
}
