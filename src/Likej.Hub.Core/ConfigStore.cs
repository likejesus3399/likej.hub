using System.Text.Encodings.Web;
using System.Text.Json;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core;

/// <summary>路由器設定檔。settings.json 可同時存多台路由器；舊版單一設定會自動轉成第一台。</summary>
public static class ConfigStore
{
    private const int Version = 2;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private sealed class FileModel
    {
        [System.Text.Json.Serialization.JsonPropertyName("_version")]
        public int FileVersion { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("routers")]
        public List<RouterConfig> Routers { get; set; } = new();
    }

    public static List<RouterConfig> LoadAll()
    {
        try
        {
            AppPaths.Ensure();
            if (!File.Exists(AppPaths.SettingsFile)) return new List<RouterConfig> { New() };

            var text = File.ReadAllText(AppPaths.SettingsFile);
            try
            {
                var model = JsonSerializer.Deserialize<FileModel>(text, Json);
                if (model is not null && model.FileVersion == Version && model.Routers.Count > 0)
                    return Normalize(model.Routers);
            }
            catch
            {
                // 不是新版格式，往下用舊版單一設定讀取
            }

            var legacy = JsonSerializer.Deserialize<RouterConfig>(text, Json) ?? New();
            return Normalize(new List<RouterConfig> { legacy });
        }
        catch
        {
            return new List<RouterConfig> { New() };
        }
    }

    /// <summary>第一台路由器。保留給只認得單一設定的工具（例如 RouterProbe）。</summary>
    public static RouterConfig Load() => LoadAll()[0];

    public static void SaveAll(IEnumerable<RouterConfig> routers)
    {
        AppPaths.Ensure();
        var list = Normalize(routers.ToList());
        var model = new FileModel { FileVersion = Version, Routers = list };
        var tmp = AppPaths.SettingsFile + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(model, Json));
        File.Move(tmp, AppPaths.SettingsFile, overwrite: true);
    }

    /// <summary>依 Id 新增或更新一台路由器。</summary>
    public static void Save(RouterConfig config)
    {
        var list = LoadAll();
        var index = list.FindIndex(x => string.Equals(x.Id, config.Id, StringComparison.OrdinalIgnoreCase));
        if (index < 0) list.Add(config);
        else list[index] = config;
        SaveAll(list);
    }

    public static void Delete(string id)
    {
        var list = LoadAll();
        list.RemoveAll(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
        SaveAll(list);
    }

    public static RouterConfig New(string url = "http://192.168.2.1") => new()
    {
        Id = Guid.NewGuid().ToString("N"),
        Name = "",
        Url = url,
    };

    private static List<RouterConfig> Normalize(List<RouterConfig> list)
    {
        if (list.Count == 0) list.Add(New());

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < list.Count; i++)
        {
            var item = list[i];
            if (string.IsNullOrWhiteSpace(item.Id))
                item.Id = i == 0 ? "default" : Guid.NewGuid().ToString("N");
            item.Id = item.Id.Trim();

            if (!seen.Add(item.Id))
            {
                item.Id = Guid.NewGuid().ToString("N");
                seen.Add(item.Id);
            }

            item.Name = (item.Name ?? "").Trim();
            item.SyslogSource = (item.SyslogSource ?? "").Trim();
        }

        return list;
    }
}
