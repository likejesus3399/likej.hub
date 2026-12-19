using Likej.Hub.Core.Models;
using Likej.Hub.Core.Net;

namespace Likej.Hub.Core.Routers;

/// <summary>
/// OpenWrt 的 WPS 按鈕配對（PBC）。透過 rpcd 執行 hostapd_cli，
/// 分別操作 2.4G（phy0-ap0）與 5G（phy1-ap0）兩個 AP 介面。
/// </summary>
internal static class OpenWrtWps
{
    private const string Iface24 = "phy0-ap0";
    private const string Iface5 = "phy1-ap0";
    private static readonly string[] Ifaces = { Iface24, Iface5 };

    public static async Task<IWpsPairingSession> StartPbcAsync(
        RouterConfig config, CancellationToken ct = default)
    {
        var ubus = new OpenWrtUbus(config);
        var started = new List<string>();
        try
        {
            foreach (var iface in Ifaces)
            {
                var (code, stdout, stderr) = await ExecAsync(ubus, iface, "wps_pbc", ct);
                if (code != 0 || !stdout.Trim().Equals("OK", StringComparison.OrdinalIgnoreCase))
                {
                    var detail = Clean(stderr.Length > 0 ? stderr : stdout);
                    var label = iface == Iface5 ? "5 GHz" : "2.4 GHz";
                    throw new InvalidOperationException(
                        "路由器啟動 " + label + " WPS 按鈕配對失敗：" +
                        (detail.Length > 0 ? detail : "未知錯誤"));
                }
                started.Add(iface);
            }
        }
        catch
        {
            foreach (var iface in started)
            {
                try { await ExecAsync(ubus, iface, "wps_cancel", CancellationToken.None); }
                catch { }
            }
            throw;
        }

        return new OpenWrtWpsSession(ubus);
    }

    internal static async Task<(int Code, string Stdout, string Stderr)> ExecAsync(
        OpenWrtUbus ubus, string iface, string action, CancellationToken ct)
    {
        var node = await ubus.CallAsync("file", "exec", new Dictionary<string, object?>
        {
            ["command"] = "/usr/sbin/hostapd_cli",
            ["params"] = new[] { "-i", iface, action },
        }, ct);
        return (OpenWrtUbus.Int(node?["code"] ?? 1),
            OpenWrtUbus.Str(node?["stdout"]),
            OpenWrtUbus.Str(node?["stderr"]));
    }

    private static string Clean(string text) => text.Trim().Replace("\r", "").Replace("\n", "；");
}

/// <summary>OpenWrt WPS 配對工作階段，輪詢時同時查兩個 AP 介面。</summary>
internal sealed class OpenWrtWpsSession : IWpsPairingSession
{
    private const string Iface24 = "phy0-ap0";
    private const string Iface5 = "phy1-ap0";

    private readonly OpenWrtUbus _ubus;
    private bool _disposed;

    public OpenWrtWpsSession(OpenWrtUbus ubus) => _ubus = ubus;

    public async Task<WpsStatus> PollAsync(CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var t24 = ReadBandAsync(Iface24, ct);
        var t5 = ReadBandAsync(Iface5, ct);
        await Task.WhenAll(t24, t5);
        var b24 = await t24;
        var b5 = await t5;

        var success = b24.Success || b5.Success;
        var allFailed = b24.Failed && b5.Failed;
        var overall = success ? "success" : allFailed ? "failed" : "in_progress";
        return new WpsStatus(overall, b24.Text, b5.Text);
    }

    public async Task CancelAsync(CancellationToken ct = default)
    {
        if (_disposed) return;
        foreach (var iface in new[] { Iface24, Iface5 })
        {
            try { await OpenWrtWps.ExecAsync(_ubus, iface, "wps_cancel", ct); }
            catch { }
        }
    }

    public void Dispose() => _disposed = true;

    private async Task<BandState> ReadBandAsync(string iface, CancellationToken ct)
    {
        var (code, stdout, stderr) = await OpenWrtWps.ExecAsync(_ubus, iface, "wps_get_status", ct);
        if (code != 0)
        {
            var detail = (stderr.Length > 0 ? stderr : stdout).Trim();
            throw new InvalidOperationException(
                "路由器讀取 WPS 狀態失敗：" + (detail.Length > 0 ? detail : "錯誤碼 " + code));
        }

        var pbc = "";
        var last = "";
        foreach (var raw in stdout.Split('\n'))
        {
            var line = raw.Trim();
            var idx = line.IndexOf(':');
            if (idx <= 0) continue;
            var key = line[..idx].Trim();
            var value = line[(idx + 1)..].Trim();
            if (key.Equals("PBC Status", StringComparison.OrdinalIgnoreCase)) pbc = value;
            else if (key.Equals("Last WPS result", StringComparison.OrdinalIgnoreCase)) last = value;
        }

        if (last.Equals("Success", StringComparison.OrdinalIgnoreCase))
            return new BandState("配對成功", Success: true, Failed: false);
        if (last.Equals("Failure", StringComparison.OrdinalIgnoreCase) ||
            last.Equals("Failed", StringComparison.OrdinalIgnoreCase))
            return new BandState("未完成／已停止", Success: false, Failed: true);
        if (pbc.Equals("Timed-out", StringComparison.OrdinalIgnoreCase) ||
            pbc.Equals("Disabled", StringComparison.OrdinalIgnoreCase))
            return new BandState("未完成／已停止", Success: false, Failed: true);
        if (pbc.Equals("Active", StringComparison.OrdinalIgnoreCase))
            return new BandState("等待裝置配對中…", Success: false, Failed: false);
        if (last.Equals("None", StringComparison.OrdinalIgnoreCase) && pbc.Length == 0)
            return new BandState("等待裝置配對中…", Success: false, Failed: false);
        return new BandState("等待裝置配對中…", Success: false, Failed: false);
    }

    private sealed record BandState(string Text, bool Success, bool Failed);
}
