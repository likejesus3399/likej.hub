using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 需要寫入或等待路由器的操作。這裡只做「重新連線／重新開機」這種安全動作，
/// 不改寫 WAN、Wi-Fi、防火牆設定，避免把 PPPoE 帳密或過濾規則弄壞。
/// </summary>
public static class RouterAdmin
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(4) };

    /// <summary>重新啟動路由器。送出成功即返回，之後要自己等它回來。</summary>
    public static async Task RebootAsync(RouterConfig config, CancellationToken ct = default)
    {
        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        await DlinkHnap.CallAsync(config.Url, session, "Reboot", "", ct);
    }

    /// <summary>
    /// PPPoE 重新撥號：先掛斷，等 WAN 真的斷線後再撥號。
    /// 只動 WAN 連線，不改寫帳密或其他設定；送出不代表已連上，要再等狀態回來。
    /// </summary>
    public static async Task RedialPppoeAsync(
        RouterConfig config,
        Action<string>? report = null,
        CancellationToken ct = default)
    {
        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        await DlinkHnap.CallAsync(config.Url, session, "RenewWanConnection", "<Action>PPPoEDisconnect</Action>", ct);
        report?.Invoke("已送出斷線指令，等待 WAN 中斷…");

        var down = false;
        for (var i = 0; i < 15 && !down; i++)
        {
            await Task.Delay(TimeSpan.FromSeconds(2), ct);
            var status = await TryWanStatusAsync(config, ct);
            if (status.Length > 0 && !status.Equals("CONNECTED", StringComparison.OrdinalIgnoreCase))
                down = true;
        }

        report?.Invoke(down ? "WAN 已中斷，正在重新撥號…" : "沒看到斷線狀態，仍送出撥號指令…");

        // 斷線後 session 可能失效，重新登入再撥號。
        session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        await DlinkHnap.CallAsync(config.Url, session, "RenewWanConnection", "<Action>PPPoEConnect</Action>", ct);
        report?.Invoke("已送出撥號指令…");
    }

    /// <summary>等 WAN 狀態回到 CONNECTED。</summary>
    public static async Task<bool> WaitUntilWanUpAsync(
        RouterConfig config,
        TimeSpan timeout,
        Action<string>? report = null,
        CancellationToken ct = default)
    {
        var started = DateTime.UtcNow;
        while (DateTime.UtcNow - started < timeout)
        {
            ct.ThrowIfCancellationRequested();
            await Task.Delay(TimeSpan.FromSeconds(3), ct);

            var status = await TryWanStatusAsync(config, ct);
            var seconds = (int)(DateTime.UtcNow - started).TotalSeconds;
            report?.Invoke("PPPoE 重新撥號中…已 " + seconds + " 秒" +
                           (status.Length > 0 ? "（" + status + "）" : ""));

            if (status.Equals("CONNECTED", StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }

    private static async Task<string> TryWanStatusAsync(RouterConfig config, CancellationToken ct)
    {
        try
        {
            var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
            var xml = await DlinkHnap.CallAsync(config.Url, session, "GetWanStatus", "", ct);
            return DlinkHnap.Tag(xml, "Status") ?? "";
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return "";
        }
    }

    /// <summary>等路由器重新上線，並且可以正常登入。</summary>
    public static async Task<bool> WaitUntilOnlineAsync(
        RouterConfig config,
        TimeSpan timeout,
        Action<string>? report = null,
        CancellationToken ct = default)
    {
        var url = string.IsNullOrWhiteSpace(config.Url) ? "http://192.168.1.1" : config.Url.Trim().TrimEnd('/');

        // 先確認路由器真的離線。Reboot 指令生效需要幾秒，
        // 太早開始等會看到它還沒關機就以為已經回來。
        var sawDown = false;
        var downDeadline = DateTime.UtcNow.AddSeconds(90);
        while (DateTime.UtcNow < downDeadline)
        {
            ct.ThrowIfCancellationRequested();
            await Task.Delay(TimeSpan.FromSeconds(2), ct);
            if (!await IsReachableAsync(url, config, ct))
            {
                sawDown = true;
                break;
            }
        }

        var started = DateTime.UtcNow;
        var streak = 0;

        while (DateTime.UtcNow - started < timeout)
        {
            ct.ThrowIfCancellationRequested();
            await Task.Delay(TimeSpan.FromSeconds(3), ct);
            var seconds = (int)(DateTime.UtcNow - started).TotalSeconds;
            report?.Invoke((sawDown ? "路由器重新啟動中…已 " : "正在確認路由器狀態…已 ") + seconds + " 秒");

            if (await IsReachableAsync(url, config, ct))
            {
                // 連續兩次都登入成功才算真的回來，避免抓到關機前的殘影。
                if (++streak >= 2) return true;
            }
            else
            {
                streak = 0;
            }
        }

        return false;
    }

    private static async Task<bool> IsReachableAsync(string url, RouterConfig config, CancellationToken ct)
    {
        try
        {
            using var resp = await Http.GetAsync(url + "/", ct);
            if (!resp.IsSuccessStatusCode) return false;
            await DlinkHnap.LoginAsync(url, config.User, config.Password, ct);
            return true;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            // 連線逾時或拒絕連線都算還沒回來。
            return false;
        }
    }
}
