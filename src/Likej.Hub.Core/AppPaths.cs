namespace Likej.Hub.Core;

public static class AppPaths
{
    public static string DataDir { get; } = BuildDataDir();
    public static string SettingsFile => Path.Combine(DataDir, "settings.json");
    public static string DeviceHintsFile => Path.Combine(DataDir, "device_hints.json");
    public static string DeviceHistoryFile => Path.Combine(DataDir, "device_history.json");
    public static string AppSettingsFile => Path.Combine(DataDir, "app.json");
    public static string OutageFile => Path.Combine(DataDir, "outages.json");
    public static string MacFilterBackupFile => Path.Combine(DataDir, "macfilter_backup.json");
    public static string PortForwardBackupFile => Path.Combine(DataDir, "portforward_backup.json");
    public static string WebFilterBackupFile => Path.Combine(DataDir, "webfilter_backup.json");
    public static string RebootBackupFile => Path.Combine(DataDir, "reboot_backup.json");
    public static string DhcpBackupFile => Path.Combine(DataDir, "dhcp_backup.json");
    public static string NetworkLogDir => Path.Combine(DataDir, "netlog");
    public static string LogFile => Path.Combine(DataDir, "last-load.txt");
    public static string ErrorLog => Path.Combine(DataDir, "errors.log");

    public static void Ensure() => Directory.CreateDirectory(DataDir);

    private static string BuildDataDir()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(string.IsNullOrWhiteSpace(local) ? AppContext.BaseDirectory : local, "Likej", "Hub");
    }
}
