using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 從這台電腦實際探測區網裝置。路由器 ARP 快取會留著已離開的 STALE 項目
/// （/proc/net/arp 仍顯示 Flags 0x2），不能直接當成在線；Windows 先用 SendARP
/// 真的送 ARP 並核對 MAC（擋 ICMP 的裝置也測得到），其餘情況退回 ICMP ping。
/// </summary>
internal static class LanReachability
{
    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern int SendARP(uint destIp, uint srcIp, byte[] macAddr, ref uint physicalAddrLen);

    public static async Task<HashSet<string>> FindReachableMacsAsync(
        IEnumerable<(string Mac, string Ip)> candidates,
        int timeoutMs,
        CancellationToken ct = default)
    {
        var wanted = candidates
            .Where(c => c.Mac.Length > 0 && c.Ip.Length > 0)
            .GroupBy(c => c.Mac, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();
        if (wanted.Count == 0) return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var tasks = wanted.Select(c => ProbeAsync(c.Mac, c.Ip, timeoutMs, ct)).ToList();
        var results = await Task.WhenAll(tasks).ConfigureAwait(false);
        return results
            .Where(r => r.Reachable)
            .Select(r => r.Mac)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<(string Mac, bool Reachable)> ProbeAsync(
        string mac, string ip, int timeoutMs, CancellationToken ct)
    {
        // SendARP 在沒有回應的位址上會等 Windows 的 ARP 逾時（數秒），不能逐一同步做；
        // 每個候選各自在背景執行緒送出，同時並行 ICMP ping，整體最多等一次逾時。
        var arpTask = Task.Factory.StartNew(
            () => TryResolveWithArp(ip, mac),
            ct, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        var pingTask = PingAsync(ip, timeoutMs, ct);
        if (await arpTask.ConfigureAwait(false)) return (mac, true);
        return (mac, await pingTask.ConfigureAwait(false));
    }

    private static bool TryResolveWithArp(string ip, string expectedMac)
    {
        if (!OperatingSystem.IsWindows()) return false;
        if (!IPAddress.TryParse(ip, out var address) ||
            address.AddressFamily != AddressFamily.InterNetwork)
            return false;

        try
        {
            var dest = BitConverter.ToUInt32(address.GetAddressBytes(), 0);
            var buffer = new byte[6];
            uint length = (uint)buffer.Length;
            var rc = SendARP(dest, 0, buffer, ref length);
            if (rc != 0 || length != 6) return false;

            var sb = new StringBuilder(17);
            for (var i = 0; i < 6; i++)
            {
                if (i > 0) sb.Append(':');
                sb.Append(buffer[i].ToString("x2"));
            }
            return sb.ToString().Equals(expectedMac, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static async Task<bool> PingAsync(string ip, int timeoutMs, CancellationToken ct)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(ip, timeoutMs).WaitAsync(ct).ConfigureAwait(false);
            return reply.Status == IPStatus.Success;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return false;
        }
    }
}
