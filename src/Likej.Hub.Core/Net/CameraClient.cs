using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Xml.Linq;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 海康威視 ISAPI 用戶端。只連攝影機本機的 HTTP 介面（Digest 驗證），不經過原廠雲端。
/// 涵蓋連續雲台、變焦、預置點、影像參數與能力查詢。
/// </summary>
public sealed class CameraClient : IDisposable
{
    private const string Ns = "http://www.hikvision.com/ver20/XMLSchema";
    private readonly HttpClient _http;

    public CameraClient(string host, string user, string password)
    {
        var raw = (host ?? "").Trim();
        if (raw.Length == 0) raw = "192.168.1.51";
        if (!raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            raw = "http://" + raw;
        raw = raw.TrimEnd('/');

        var handler = new HttpClientHandler
        {
            Credentials = new NetworkCredential(user ?? "", password ?? ""),
            PreAuthenticate = true,
        };

        _http = new HttpClient(handler)
        {
            BaseAddress = new Uri(raw + "/"),
            Timeout = TimeSpan.FromSeconds(12),
        };
    }

    /// <summary>讀取型號、序號、韌體版本等基本資訊。</summary>
    public async Task<CameraDeviceInfo> GetDeviceInfoAsync(CancellationToken ct = default)
    {
        var xml = await _http.GetStringAsync("ISAPI/System/deviceInfo", ct).ConfigureAwait(false);
        var doc = XDocument.Parse(xml);

        string Value(string name) =>
            doc.Descendants().FirstOrDefault(e => e.Name.LocalName == name)?.Value.Trim() ?? "";

        return new CameraDeviceInfo(
            Value("deviceName"),
            Value("model"),
            Value("serialNumber"),
            Value("firmwareVersion"),
            Value("firmwareReleasedDate"),
            Value("macAddress"));
    }

    /// <summary>抓一張 JPEG 快照。channel 101 是主碼流，102 是子碼流。</summary>
    public async Task<byte[]> GetSnapshotAsync(int channel = 101, CancellationToken ct = default) =>
        await _http.GetByteArrayAsync($"ISAPI/Streaming/channels/{channel}/picture", ct).ConfigureAwait(false);

    // ── PTZ ─────────────────────────────────────────────────────────────

    public async Task<CameraPtzCapabilities> GetPtzCapabilitiesAsync(CancellationToken ct = default)
    {
        var doc = await GetDocumentAsync("ISAPI/PTZCtrl/channels/1/capabilities", ct).ConfigureAwait(false);

        var panTilt = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "ContinuousPanTiltSpace");
        var zoom = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "ContinuousZoomSpace");
        var abs = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "AbsolutePanTiltPositionSpace");
        var maxPreset = IntValue(doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "maxPresetNum"), 0);

        return new CameraPtzCapabilities(
            RangeValue(panTilt, "XRange", "Min", -100),
            RangeValue(panTilt, "XRange", "Max", 100),
            RangeValue(panTilt, "YRange", "Min", -100),
            RangeValue(panTilt, "YRange", "Max", 100),
            RangeValue(zoom, "ZRange", "Min", -100),
            RangeValue(zoom, "ZRange", "Max", 100),
            maxPreset,
            abs is not null);
    }

    public async Task<CameraPtzPosition> GetPtzPositionAsync(CancellationToken ct = default)
    {
        var doc = await GetDocumentAsync("ISAPI/PTZCtrl/channels/1/status", ct).ConfigureAwait(false);
        var high = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "AbsoluteHigh");
        return new CameraPtzPosition(
            IntValue(high?.Elements().FirstOrDefault(e => e.Name.LocalName == "azimuth"), 0),
            IntValue(high?.Elements().FirstOrDefault(e => e.Name.LocalName == "elevation"), 0),
            IntValue(high?.Elements().FirstOrDefault(e => e.Name.LocalName == "absoluteZoom"), 0));
    }

    /// <summary>連續移動 PTZ。pan／tilt／zoom 皆為 -100～100；全部給 0 就是停止。</summary>
    public async Task MoveAsync(double pan, double tilt, double zoom, CancellationToken ct = default)
    {
        var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                  $"<PTZData version=\"2.0\" xmlns=\"{Ns}\">" +
                  $"<pan>{Math.Round(Math.Clamp(pan, -100, 100))}</pan>" +
                  $"<tilt>{Math.Round(Math.Clamp(tilt, -100, 100))}</tilt>" +
                  $"<zoom>{Math.Round(Math.Clamp(zoom, -100, 100))}</zoom></PTZData>";

        await SendAsync(HttpMethod.Put, "ISAPI/PTZCtrl/channels/1/continuous", xml, ct).ConfigureAwait(false);
    }

    public Task StopAsync(CancellationToken ct = default) => MoveAsync(0, 0, 0, ct);

    // ── 預置點 ──────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<CameraPreset>> GetPresetsAsync(CancellationToken ct = default)
    {
        var doc = await GetDocumentAsync("ISAPI/PTZCtrl/channels/1/presets", ct).ConfigureAwait(false);
        var list = new List<CameraPreset>();

        foreach (var node in doc.Descendants().Where(e => e.Name.LocalName == "PTZPreset"))
        {
            var high = node.Elements().FirstOrDefault(e => e.Name.LocalName == "AbsoluteHigh");
            list.Add(new CameraPreset(
                IntValue(node.Elements().FirstOrDefault(e => e.Name.LocalName == "id"), 0),
                StringValue(node.Elements().FirstOrDefault(e => e.Name.LocalName == "presetName")),
                !string.Equals(StringValue(node.Elements().FirstOrDefault(e => e.Name.LocalName == "enabled")), "false", StringComparison.OrdinalIgnoreCase),
                IntValue(high?.Elements().FirstOrDefault(e => e.Name.LocalName == "azimuth"), 0),
                IntValue(high?.Elements().FirstOrDefault(e => e.Name.LocalName == "elevation"), 0),
                IntValue(high?.Elements().FirstOrDefault(e => e.Name.LocalName == "absoluteZoom"), 0)));
        }

        return list.OrderBy(p => p.Id).ToList();
    }

    /// <summary>呼叫預置點。呼叫前可先用 <see cref="SetPresetSpeedAsync"/> 設定移動速度。</summary>
    public async Task GotoPresetAsync(int id, CancellationToken ct = default)
    {
        // 這台的 goto 接受空內容；送完整 PTZPreset 反而可能被舊韌體拒絕。
        await SendAsync(HttpMethod.Put, $"ISAPI/PTZCtrl/channels/1/presets/{id}/goto", "", ct).ConfigureAwait(false);
    }

    /// <summary>用目前鏡頭位置記錄預置點。</summary>
    public async Task SetPresetAsync(int id, string name, CancellationToken ct = default)
    {
        var xml = new XElement("PTZPreset",
                new XElement("id", id),
                new XElement("presetName", name ?? "")).ToString(SaveOptions.DisableFormatting);

        await SendAsync(HttpMethod.Put, $"ISAPI/PTZCtrl/channels/1/presets/{id}", xml, ct).ConfigureAwait(false);
    }

    public async Task DeletePresetAsync(int id, CancellationToken ct = default) =>
        await SendAsync(HttpMethod.Delete, $"ISAPI/PTZCtrl/channels/1/presets/{id}", null, ct).ConfigureAwait(false);

    /// <summary>設定裝置端預置點移動速度 1～8；不支援時安靜略過。</summary>
    public async Task SetPresetSpeedAsync(int level, CancellationToken ct = default)
    {
        level = Math.Clamp(level, 1, 8);
        var doc = await GetDocumentAsync("ISAPI/PTZCtrl/channels/1", ct).ConfigureAwait(false);
        var node = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "presetSpeed");
        if (node is null) return;

        node.Value = level.ToString(CultureInfo.InvariantCulture);
        await SendAsync(HttpMethod.Put, "ISAPI/PTZCtrl/channels/1",
            doc.ToString(SaveOptions.DisableFormatting), ct).ConfigureAwait(false);
    }

    // ── 影像 ────────────────────────────────────────────────────────────

    public async Task<CameraImageSettings> GetImageAsync(CancellationToken ct = default)
    {
        var doc = await GetDocumentAsync("ISAPI/Image/channels/1", ct).ConfigureAwait(false);
        var color = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Color");

        return new CameraImageSettings(
            ChildInt(color, "brightnessLevel", 50),
            ChildInt(color, "contrastLevel", 50),
            ChildInt(color, "saturationLevel", 50));
    }

    public async Task<CameraImageCapabilities> GetImageCapabilitiesAsync(CancellationToken ct = default)
    {
        var doc = await GetDocumentAsync("ISAPI/Image/channels/1/capabilities", ct).ConfigureAwait(false);
        var color = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Color");
        if (color is null) return new CameraImageCapabilities(false, 0, 100, 0, 100, 0, 100);

        return new CameraImageCapabilities(
            true,
            ChildMin(color, "brightnessLevel", 0), ChildMax(color, "brightnessLevel", 100),
            ChildMin(color, "contrastLevel", 0), ChildMax(color, "contrastLevel", 100),
            ChildMin(color, "saturationLevel", 0), ChildMax(color, "saturationLevel", 100));
    }

    /// <summary>
    /// 讀回整份 ImageChannel，只改 Color 裡的值再寫回。這是實機驗證過唯一會改到畫面的路徑。
    /// </summary>
    public async Task SetImageAsync(CameraImageKind kind, int value, CancellationToken ct = default)
    {
        var doc = await GetDocumentAsync("ISAPI/Image/channels/1", ct).ConfigureAwait(false);
        var color = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Color")
                    ?? throw new InvalidOperationException("攝影機沒有回傳 Color 影像設定。");

        var field = kind switch
        {
            CameraImageKind.Brightness => "brightnessLevel",
            CameraImageKind.Contrast => "contrastLevel",
            CameraImageKind.Saturation => "saturationLevel",
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        var target = color.Elements().FirstOrDefault(e => e.Name.LocalName == field);
        if (target is null)
        {
            target = new XElement(color.Name.Namespace + field);
            color.Add(target);
        }

        target.Value = Math.Clamp(value, 0, 100).ToString(CultureInfo.InvariantCulture);

        // feb.vid 實機驗證：讀回整份 ImageChannel、只改 Color 裡的值，再整份 PUT 回去。
        await SendAsync(HttpMethod.Put, "ISAPI/Image/channels/1",
            doc.ToString(SaveOptions.DisableFormatting), ct).ConfigureAwait(false);
    }

    /// <summary>鏡頭畸變校正端點存在才回 true；本機型是 403 notSupport。</summary>
    public async Task<bool> ProbeLensDistortionAsync(CancellationToken ct = default)
    {
        try
        {
            using var response = await _http.GetAsync("ISAPI/Image/channels/1/lensDistortionCorrection", ct)
                .ConfigureAwait(false);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    // ── HTTP helpers ────────────────────────────────────────────────────

    private async Task<XDocument> GetDocumentAsync(string path, CancellationToken ct)
    {
        using var response = await _http.GetAsync(path, ct).ConfigureAwait(false);
        await EnsureOkAsync(response, path).ConfigureAwait(false);
        var xml = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        return XDocument.Parse(xml);
    }

    private async Task SendAsync(HttpMethod method, string path, string? xml, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        if (xml is not null)
            request.Content = new StringContent(xml, Encoding.UTF8, "application/xml");

        using var response = await _http.SendAsync(request, ct).ConfigureAwait(false);
        await EnsureOkAsync(response, path).ConfigureAwait(false);
    }

    private static async Task EnsureOkAsync(HttpResponseMessage response, string path)
    {
        if (response.IsSuccessStatusCode) return;

        // 攝影機的錯誤頁是 HTML，直接把整頁塞進 UI 會很難讀；只留狀態碼。
        throw new HttpRequestException(
            $"ISAPI {path} 回 {(int)response.StatusCode} {response.ReasonPhrase}",
            null,
            response.StatusCode);
    }

    private static string StringValue(XElement? node) => node?.Value.Trim() ?? "";

    private static int IntValue(XElement? node, int fallback) =>
        int.TryParse(node?.Value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : fallback;

    private static int ChildInt(XElement? parent, string name, int fallback) =>
        IntValue(parent?.Elements().FirstOrDefault(e => e.Name.LocalName == name), fallback);

    private static int ChildMin(XElement? parent, string name, int fallback) =>
        int.TryParse(parent?.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Attribute("min")?.Value,
            NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;

    private static int ChildMax(XElement? parent, string name, int fallback) =>
        int.TryParse(parent?.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Attribute("max")?.Value,
            NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;

    private static int RangeValue(XElement? container, string rangeName, string bound, int fallback)
    {
        var range = container?.Elements().FirstOrDefault(e => e.Name.LocalName == rangeName);
        return IntValue(range?.Elements().FirstOrDefault(e => e.Name.LocalName == bound), fallback);
    }

    public void Dispose() => _http.Dispose();
}

public enum CameraImageKind
{
    Brightness,
    Contrast,
    Saturation,
}

public sealed record CameraPtzCapabilities(
    int PanMin, int PanMax, int TiltMin, int TiltMax, int ZoomMin, int ZoomMax, int MaxPresets, bool SupportsAbsolute)
{
    public string RangeText => $"X {PanMin}～{PanMax} · Y {TiltMin}～{TiltMax} · Z {ZoomMin}～{ZoomMax}";
}

public sealed record CameraPtzPosition(int Azimuth, int Elevation, int Zoom)
{
    public string Summary => $"方位 {Azimuth / 10.0:0.0}° · 仰角 {Elevation / 10.0:0.0}° · Z {Zoom}";
}

public sealed record CameraPreset(int Id, string Name, bool Enabled, int Azimuth, int Elevation, int Zoom);

public sealed record CameraImageSettings(int Brightness, int Contrast, int Saturation);

public sealed record CameraImageCapabilities(
    bool Supported,
    int BrightnessMin, int BrightnessMax,
    int ContrastMin, int ContrastMax,
    int SaturationMin, int SaturationMax);

public sealed record CameraDeviceInfo(
    string Name,
    string Model,
    string SerialNumber,
    string Firmware,
    string FirmwareDate,
    string Mac)
{
    public string Summary
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(Model)) parts.Add(Model);
            if (!string.IsNullOrWhiteSpace(Firmware)) parts.Add("FW " + Firmware);
            return string.Join(" · ", parts);
        }
    }
}
