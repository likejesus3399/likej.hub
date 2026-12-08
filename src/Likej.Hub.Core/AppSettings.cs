using System.Text.Json;
using System.Text.Json.Serialization;

namespace Likej.Hub.Core;

/// <summary>程式本身的行為設定（跟路由器連線無關），存在 %LOCALAPPDATA%\Likej\Hub\app.json。</summary>
public sealed class AppSettings
{
    /// <summary>新裝置連上網路時通知。</summary>
    public bool NotifyNewDevice { get; set; } = true;

    /// <summary>裝置離線時通知。</summary>
    public bool NotifyDeviceOffline { get; set; } = true;

    /// <summary>舊版的單一裝置通知開關，只用來把舊設定轉到上面兩個。</summary>
    public bool NotifyDeviceEvents { get; set; } = true;

    public bool NotifyLinkEvents { get; set; } = true;

    /// <summary>啟動時就開始接收路由器 syslog（網路紀錄分頁的開關）。</summary>
    public bool AutoRecordNetworkLog { get; set; } = true;
    public bool CloseToTray { get; set; } = true;
    public bool MinimizeToTray { get; set; } = true;
    public bool StartWithWindows { get; set; }
    public int LinkPingSeconds { get; set; } = 20;

    /// <summary>已加入的攝影機；可新增、改名、移除，設定只存在本機 app.json。</summary>
    public List<CameraProfile> Cameras { get; set; } = new();

    /// <summary>目前選取的攝影機 Id。</summary>
    public string SelectedCameraId { get; set; } = "";

    /// <summary>舊版單一攝影機欄位，只用來把舊設定轉成第一台攝影機。</summary>
    public string CameraHost { get; set; } = "192.168.1.51";
    public string CameraUser { get; set; } = "admin";
    public string CameraPassword { get; set; } = "";
    public bool CameraAutoRefresh { get; set; } = true;
    public bool CameraTopmost { get; set; } = true;

    public AppSettings() => NormalizeCameras();

    /// <summary>舊版只有一台攝影機；第一次載入時把它轉成清單中的第一台。</summary>
    public void EnsureCameras()
    {
        NormalizeCameras();

        if (Cameras.Count == 0)
        {
            Cameras.Add(new CameraProfile
            {
                Name = "攝影機 1",
                Host = string.IsNullOrWhiteSpace(CameraHost) ? "192.168.1.51" : CameraHost,
                User = string.IsNullOrWhiteSpace(CameraUser) ? "admin" : CameraUser,
                Password = CameraPassword ?? "",
            });
        }

        if (Cameras.All(c => !string.Equals(c.Id, SelectedCameraId, StringComparison.Ordinal)))
            SelectedCameraId = Cameras[0].Id;
    }

    private void NormalizeCameras()
    {
        Cameras ??= new List<CameraProfile>();

        foreach (var camera in Cameras)
        {
            camera.Id = string.IsNullOrWhiteSpace(camera.Id) ? Guid.NewGuid().ToString("N") : camera.Id;
            camera.Name = string.IsNullOrWhiteSpace(camera.Name) ? "攝影機" : camera.Name.Trim();
            camera.Host = (camera.Host ?? "").Trim();
            camera.User = string.IsNullOrWhiteSpace(camera.User) ? "admin" : camera.User.Trim();
        }
    }
}

/// <summary>一台攝影機的連線設定與本機預置點偏好。</summary>
public sealed class CameraProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "攝影機";
    public string Host { get; set; } = "192.168.1.51";
    public string User { get; set; } = "admin";
    public string Password { get; set; } = "";

    /// <summary>本機停用的預置點編號；只影響這個程式，不會改動攝影機。</summary>
    public List<int> DisabledPresets { get; set; } = new();

    /// <summary>本機自訂的預置點名稱（覆蓋裝置上的名稱）。</summary>
    public Dictionary<int, string> PresetNames { get; set; } = new();

    public override string ToString() => Name;
}

public static class AppSettingsStore
{
    private const int Version = 1;

    private sealed class FileModel
    {
        [JsonPropertyName("_version")] public int FileVersion { get; set; }
        [JsonPropertyName("app")] public AppSettings App { get; set; } = new();
    }

    public static AppSettings Load()
    {
        try
        {
            AppPaths.Ensure();
            if (!File.Exists(AppPaths.AppSettingsFile))
            {
                var fresh = new AppSettings();
                fresh.EnsureCameras();
                return fresh;
            }

            var model = JsonSerializer.Deserialize<FileModel>(File.ReadAllText(AppPaths.AppSettingsFile));
            if (model?.App is null || model.FileVersion != Version)
            {
                var fresh = new AppSettings();
                fresh.EnsureCameras();
                return fresh;
            }

            var app = model.App;
            if (app.LinkPingSeconds < 5 || app.LinkPingSeconds > 300) app.LinkPingSeconds = 20;

            // 舊版只有一個「裝置上線／離線」開關：關掉的人就沿用成兩個都關。
            if (!app.NotifyDeviceEvents)
            {
                app.NotifyNewDevice = false;
                app.NotifyDeviceOffline = false;
                app.NotifyDeviceEvents = true;
            }

            app.EnsureCameras();
            return app;
        }
        catch
        {
            var fresh = new AppSettings();
            fresh.EnsureCameras();
            return fresh;
        }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            AppPaths.Ensure();
            settings.EnsureCameras();
            var model = new FileModel { FileVersion = Version, App = settings };
            var tmp = AppPaths.AppSettingsFile + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, AppPaths.AppSettingsFile, overwrite: true);
        }
        catch
        {
            // 設定寫不進去時沿用記憶體中的值
        }
    }
}
