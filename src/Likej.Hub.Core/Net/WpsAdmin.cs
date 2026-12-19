using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>WPS 按鈕配對（PBC）的狀態。State 只會是 in_progress／success／failed。</summary>
public sealed record WpsStatus(
    string State,
    string Band24Status,
    string Band5Status)
{
    public bool Success => State == "success";
    public bool AllFailed => State == "failed";
    public bool InProgress => State == "in_progress";

    public static readonly WpsStatus Waiting = new(
        "in_progress", "等待裝置配對中…", "等待裝置配對中…");
}

/// <summary>路由器 WPS 配對工作階段；DIR-822 與 OpenWrt 各自實作輪詢與取消。</summary>
public interface IWpsPairingSession : IDisposable
{
    /// <summary>讀取兩個頻段目前的 WPS 狀態。</summary>
    Task<WpsStatus> PollAsync(CancellationToken ct = default);

    /// <summary>要求路由器停止配對；不支援取消的路由器維持預設不動作。</summary>
    Task CancelAsync(CancellationToken ct = default) => Task.CompletedTask;
}

/// <summary>
/// DIR-822 的 WPS 配對工作階段。開始配對時已經完成 HNAP 登入，後續輪詢沿用同一個
/// session，避免每兩秒重新登入一次路由器。
/// </summary>
public sealed class WpsPairingSession : IWpsPairingSession
{
    private readonly string _baseUrl;
    private readonly DlinkHnap.Session _session;
    private bool _disposed;

    internal WpsPairingSession(string baseUrl, DlinkHnap.Session session)
    {
        _baseUrl = baseUrl;
        _session = session;
    }

    /// <summary>讀取兩個頻段目前的 WPS 狀態。</summary>
    public async Task<WpsStatus> PollAsync(CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var xml = await DlinkHnap.CallAsync(_baseUrl, _session, "GetWPSStatus", "", ct);
        var result = (DlinkHnap.Tag(xml, "GetWPSStatusResult") ?? "").Trim();
        if (!result.Equals("OK", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("路由器讀取 WPS 狀態失敗：" + (result.Length > 0 ? result : "未知錯誤"));

        var band24 = "等待裝置配對中…";
        var band5 = "等待裝置配對中…";
        var success = false;
        var errors = 0;
        var count = 0;

        foreach (var block in DlinkHnap.Blocks(xml, "WPSStatus"))
        {
            var radio = (DlinkHnap.Tag(block, "RadioID") ?? "").Trim();
            var state = (DlinkHnap.Tag(block, "Status") ?? "").Trim().ToUpperInvariant();
            var text = StatusText(state);
            if (radio.Contains("5", StringComparison.Ordinal)) band5 = text;
            else band24 = text;

            count++;
            if (state == "WPS_SUCCESS") success = true;
            if (state is "ERROR" or "WPS_ERROR" or "WPS_NONE" or "WPS_OVERLAP") errors++;
        }

        var overall = success ? "success" : count > 0 && errors == count ? "failed" : "in_progress";
        return new WpsStatus(overall, band24, band5);
    }

    public void Dispose() => _disposed = true;

    private static string StatusText(string state) => state switch
    {
        "WPS_SUCCESS" => "配對成功",
        "WPS_IN_PROGRESS" => "等待裝置配對中…",
        "WPS_ERROR" or "WPS_NONE" or "WPS_OVERLAP" or "ERROR" => "未完成／已停止",
        _ => string.IsNullOrWhiteSpace(state) ? "等待裝置配對中…" : state,
    };
}

/// <summary>DIR-822 的 WPS 按鈕配對（PBC）。PIN 配對不使用。</summary>
public static class WpsAdmin
{
    public static async Task<WpsPairingSession> StartPbcAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        var baseUrl = string.IsNullOrWhiteSpace(config.Url)
            ? "http://192.168.1.1"
            : config.Url.Trim().TrimEnd('/');
        var user = string.IsNullOrWhiteSpace(config.User) ? "Admin" : config.User.Trim();
        var session = await DlinkHnap.LoginAsync(baseUrl, user, config.Password, ct);
        var xml = await DlinkHnap.CallAsync(baseUrl, session, "SetTriggerWPS",
            "<ACTION>PBC</ACTION><PIN></PIN>", ct);
        var result = (DlinkHnap.Tag(xml, "SetTriggerWPSResult") ?? "").Trim();
        if (!result.Equals("OK", StringComparison.OrdinalIgnoreCase))
        {
            var message = result switch
            {
                "ERROR_ACTION" => "路由器不支援按鈕配對（PBC）。",
                "ERROR_PIN" => "PIN 驗證失敗。",
                _ => "路由器回應：" + (result.Length > 0 ? result : "未知錯誤"),
            };
            throw new InvalidOperationException(message);
        }

        return new WpsPairingSession(baseUrl, session);
    }
}
