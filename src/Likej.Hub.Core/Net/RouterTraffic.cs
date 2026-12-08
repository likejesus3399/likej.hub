using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 只讀介面累計流量用的輕量路徑：沿用登入後的 session，不重跑整套路由器讀取，
/// 讓畫面可以每幾秒更新一次速率而不造成負擔。
/// </summary>
public static class RouterTraffic
{
    private static readonly string[] Interfaces = { "WAN", "LAN", "WLAN2.4G", "WLAN5G" };

    private static readonly object Gate = new();
    private static DlinkHnap.Session? _session;
    private static string _key = "";

    /// <summary>整套讀取完成後記住 session，之後的輕量查詢直接沿用。</summary>
    internal static void Remember(string baseUrl, RouterConfig config, DlinkHnap.Session session)
    {
        lock (Gate)
        {
            _session = session;
            _key = Key(baseUrl, config);
        }
    }

    /// <summary>用既有的 session 讀取四個介面的累計值。</summary>
    internal static async Task<List<TrafficStat>> ReadAsync(
        string baseUrl, DlinkHnap.Session session, CancellationToken ct)
    {
        var list = new List<TrafficStat>();
        foreach (var iface in Interfaces)
        {
            string xml;
            try
            {
                xml = await DlinkHnap.CallAsync(baseUrl, session, "GetInterfaceStatistics",
                    "<Interface>" + iface + "</Interface>", ct);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                break;
            }

            var block = DlinkHnap.Blocks(xml, "StatisticInfo").FirstOrDefault();
            if (block is null) continue;
            list.Add(new TrafficStat(
                Interface: iface,
                Sent: Num(block, "Sent"),
                Received: Num(block, "Received"),
                TxPackets: Num(block, "TXPackets"),
                RxPackets: Num(block, "RXPackets"),
                TxDropped: Num(block, "TXDropped"),
                RxDropped: Num(block, "RXDropped"),
                Session: Num(block, "Session"),
                Errors: Num(block, "Errors")));
        }

        return list;
    }

    /// <summary>給 UI 的週期性查詢：沒有 session 時自動登入；session 失效會重登一次。</summary>
    public static async Task<IReadOnlyList<TrafficStat>> ReadAsync(RouterConfig config, CancellationToken ct = default)
    {
        var baseUrl = string.IsNullOrWhiteSpace(config.Url) ? "http://192.168.1.1" : config.Url.Trim().TrimEnd('/');
        var key = Key(baseUrl, config);

        for (var attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                DlinkHnap.Session session;
                lock (Gate)
                {
                    session = _session is not null && _key == key
                        ? _session
                        : null!;
                }

                if (session is null)
                    session = await LoginAsync(baseUrl, config, key, ct);

                var stats = await ReadAsync(baseUrl, session, ct);
                if (stats.Count > 0) return stats;
                if (attempt > 0) return stats;

                // 讀不到任何介面，通常是 session 已過期，換一個新的再試一次。
                lock (Gate)
                {
                    if (_key == key) _session = null;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch when (attempt == 0)
            {
                lock (Gate)
                {
                    if (_key == key) _session = null;
                }
            }
        }

        return Array.Empty<TrafficStat>();
    }

    private static async Task<DlinkHnap.Session> LoginAsync(
        string baseUrl, RouterConfig config, string key, CancellationToken ct)
    {
        var session = await DlinkHnap.LoginAsync(baseUrl,
            string.IsNullOrWhiteSpace(config.User) ? "Admin" : config.User,
            config.Password, ct);

        lock (Gate)
        {
            _session = session;
            _key = key;
        }

        return session;
    }

    private static string Key(string baseUrl, RouterConfig config) =>
        baseUrl + "|" + config.User + "|" + config.Password;

    private static long Num(string xml, string tag) =>
        long.TryParse(DlinkHnap.Tag(xml, tag), out var value) ? value : 0;
}
