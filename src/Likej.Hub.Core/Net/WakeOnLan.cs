using System.Net;
using System.Net.Sockets;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 送出 Wake-on-LAN 魔術封包（6 個 0xFF + MAC 重複 16 次，共 102 位元組）。
/// 只從這台電腦往區網廣播，不經過路由器、不改變任何設定，所以對網路沒有風險。
/// </summary>
public static class WakeOnLan
{
    /// <summary>把 MAC 字串（含 - 或 :）轉成 6 個位元組；格式不對回 null。</summary>
    public static byte[]? ParseMac(string mac)
    {
        if (string.IsNullOrWhiteSpace(mac)) return null;
        var digits = new string(mac.Where(Uri.IsHexDigit).ToArray());
        if (digits.Length != 12) return null;

        var bytes = new byte[6];
        for (var i = 0; i < 6; i++)
        {
            if (!byte.TryParse(digits.AsSpan(i * 2, 2), System.Globalization.NumberStyles.HexNumber,
                    null, out bytes[i]))
                return null;
        }

        return bytes;
    }

    /// <summary>組出魔術封包本體。</summary>
    public static byte[] BuildPacket(string mac)
    {
        var address = ParseMac(mac) ?? throw new ArgumentException("MAC 位址格式不正確：" + mac, nameof(mac));
        var packet = new byte[6 + 16 * 6];
        for (var i = 0; i < 6; i++) packet[i] = 0xFF;
        for (var round = 0; round < 16; round++)
            Buffer.BlockCopy(address, 0, packet, 6 + round * 6, 6);
        return packet;
    }

    /// <summary>
    /// 把魔術封包送到區網廣播位址、全球廣播位址，以及裝置最後一次使用的 IP
    /// （有些網卡只認同網段廣播或單播）。成功送出至少一個就回 true。
    /// </summary>
    /// <param name="mac">目標裝置 MAC。</param>
    /// <param name="lastIp">裝置最後一次使用的 IP，可留空。</param>
    /// <param name="subnetBroadcast">區網廣播位址，例如 192.168.1.255；可留空。</param>
    public static async Task<bool> SendAsync(
        string mac,
        string lastIp = "",
        string subnetBroadcast = "",
        CancellationToken ct = default)
    {
        var packet = BuildPacket(mac);
        var targets = new List<string> { "255.255.255.255" };
        if (!string.IsNullOrWhiteSpace(subnetBroadcast)) targets.Add(subnetBroadcast.Trim());
        if (!string.IsNullOrWhiteSpace(lastIp)) targets.Add(lastIp.Trim());

        var sent = false;
        foreach (var target in targets.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!IPAddress.TryParse(target, out var address)) continue;
            foreach (var port in new[] { 9, 7 })
            {
                try
                {
                    using var udp = new UdpClient(AddressFamily.InterNetwork);
                    udp.EnableBroadcast = true;
                    await udp.SendAsync(packet.AsMemory(), new IPEndPoint(address, port), ct);
                    sent = true;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    // 這個位址或埠送不出去就換下一個；全部失敗才算失敗。
                }
            }
        }

        return sent;
    }

    /// <summary>由路由器 LAN IP 推出區網廣播位址（假設 /24，這是家用路由器的常態）。</summary>
    public static string BroadcastFor(string lanIp)
    {
        var parts = (lanIp ?? "").Split('.');
        return parts.Length == 4 && parts.All(p => byte.TryParse(p, out _))
            ? parts[0] + "." + parts[1] + "." + parts[2] + ".255"
            : "";
    }
}
