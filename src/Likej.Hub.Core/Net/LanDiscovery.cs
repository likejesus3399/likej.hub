using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 讓裝置自己報出身分：SSDP（UPnP）與 mDNS 都是裝置主動公開的資訊，
/// 不依賴路由器上可能被手動改過的名稱。
/// </summary>
public static class LanDiscovery
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(3) };

    private static readonly string[] Services =
    {
        "_googlecast._tcp.local",
        "_airplay._tcp.local",
        "_raop._tcp.local",
        "_androidtvremote2._tcp.local",
        "_ipp._tcp.local",
        "_printer._tcp.local",
        "_pdl-datastream._tcp.local",
        "_smb._tcp.local",
        "_ssh._tcp.local",
        "_companion-link._tcp.local",
        "_apple-mobdev2._tcp.local",
        "_hap._tcp.local",
        "_spotify-connect._tcp.local",
        "_workstation._tcp.local",
    };

    public sealed record Found(
        string Name,
        string Model,
        string Manufacturer,
        string DeviceType,
        HashSet<string> Services);

    public static async Task<Dictionary<string, Found>> ScanAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout);

        var ssdpTask = SsdpAsync(cts.Token);
        var mdnsTask = MdnsAsync(cts.Token);
        var tables = await Task.WhenAll(ssdpTask, mdnsTask);

        var merged = new Dictionary<string, Found>(StringComparer.OrdinalIgnoreCase);
        foreach (var table in tables)
        {
            foreach (var (ip, found) in table)
            {
                if (!merged.TryGetValue(ip, out var old))
                {
                    merged[ip] = found;
                    continue;
                }

                var services = new HashSet<string>(old.Services, StringComparer.OrdinalIgnoreCase);
                services.UnionWith(found.Services);
                merged[ip] = new Found(
                    string.IsNullOrWhiteSpace(old.Name) ? found.Name : old.Name,
                    string.IsNullOrWhiteSpace(old.Model) ? found.Model : old.Model,
                    string.IsNullOrWhiteSpace(old.Manufacturer) ? found.Manufacturer : old.Manufacturer,
                    string.IsNullOrWhiteSpace(old.DeviceType) ? found.DeviceType : old.DeviceType,
                    services);
            }
        }

        return merged;
    }

    private static async Task<Dictionary<string, Found>> SsdpAsync(CancellationToken ct)
    {
        var found = new Dictionary<string, Found>(StringComparer.OrdinalIgnoreCase);
        var locations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using var udp = new UdpClient(0);
            var request = Encoding.ASCII.GetBytes(
                "M-SEARCH * HTTP/1.1\r\n" +
                "HOST: 239.255.255.250:1900\r\n" +
                "MAN: \"ssdp:discover\"\r\n" +
                "MX: 2\r\n" +
                "ST: ssdp:all\r\n\r\n");
            var target = new IPEndPoint(IPAddress.Parse("239.255.255.250"), 1900);
            await udp.SendAsync(request, target, ct);

            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(2.5);
            while (!ct.IsCancellationRequested)
            {
                var left = deadline - DateTime.UtcNow;
                if (left <= TimeSpan.Zero) break;

                using var slot = CancellationTokenSource.CreateLinkedTokenSource(ct);
                slot.CancelAfter(left);
                UdpReceiveResult res;
                try
                {
                    res = await udp.ReceiveAsync(slot.Token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                var text = Encoding.ASCII.GetString(res.Buffer);
                var headers = ParseHeaders(text);
                var ip = res.RemoteEndPoint.Address.ToString();
                if (!headers.TryGetValue("location", out var location) || location.Length == 0) continue;
                locations.TryAdd(ip, location);
                if (!found.ContainsKey(ip))
                    found[ip] = new Found("", "", "", "", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ssdp" });
            }
        }
        catch
        {
            // 沒有 SSDP 也要能繼續
        }

        foreach (var (ip, location) in locations)
        {
            try
            {
                var uri = new Uri(location);
                if (uri.Scheme != Uri.UriSchemeHttp) continue;
                var xml = await Http.GetStringAsync(uri, ct);
                if (xml.Length > 262144) xml = xml[..262144];

                found[ip] = new Found(
                    Tag(xml, "friendlyName"),
                    Tag(xml, "modelName"),
                    Tag(xml, "manufacturer"),
                    Tag(xml, "deviceType"),
                    found[ip].Services);
            }
            catch
            {
                // 只拿到來源 IP 也算收穫
            }
        }

        return found;
    }

    private static async Task<Dictionary<string, Found>> MdnsAsync(CancellationToken ct)
    {
        var found = new Dictionary<string, Found>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using var udp = new UdpClient();
            udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            udp.Client.Bind(new IPEndPoint(IPAddress.Any, 5353));
            udp.JoinMulticastGroup(IPAddress.Parse("224.0.0.251"));

            var query = BuildQuery();
            await udp.SendAsync(query, new IPEndPoint(IPAddress.Parse("224.0.0.251"), 5353), ct);

            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(2.5);
            while (!ct.IsCancellationRequested)
            {
                var left = deadline - DateTime.UtcNow;
                if (left <= TimeSpan.Zero) break;

                using var slot = CancellationTokenSource.CreateLinkedTokenSource(ct);
                slot.CancelAfter(left);
                UdpReceiveResult res;
                try
                {
                    res = await udp.ReceiveAsync(slot.Token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                var ip = res.RemoteEndPoint.Address.ToString();
                if (ip == "0.0.0.0") continue;

                var names = ParseResponse(res.Buffer);
                if (names.Count == 0) continue;

                if (!found.TryGetValue(ip, out var old))
                {
                    found[ip] = new Found("", "", "", "", names);
                    continue;
                }

                var services = new HashSet<string>(old.Services, StringComparer.OrdinalIgnoreCase);
                services.UnionWith(names);
                found[ip] = old with { Services = services };
            }
        }
        catch
        {
            // 5353 被系統占用或沒有 mDNS 時忽略
        }

        return found;
    }

    private static Dictionary<string, string> ParseHeaders(string text)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            var colon = line.IndexOf(':');
            if (colon <= 0) continue;
            headers[line[..colon].Trim()] = line[(colon + 1)..].Trim();
        }
        return headers;
    }

    private static string Tag(string xml, string name)
    {
        var match = Regex.Match(xml, "<" + name + ">(.*?)</" + name + ">",
            RegexOptions.Singleline | RegexOptions.IgnoreCase);
        if (!match.Success) return "";
        var value = WebUtility.HtmlDecode(match.Groups[1].Value).Trim();
        return value.Length > 120 ? value[..120] : value;
    }

    private static byte[] BuildQuery()
    {
        using var stream = new MemoryStream();
        WriteU16(stream, 0);
        WriteU16(stream, 0);
        WriteU16(stream, (ushort)Services.Length);
        WriteU16(stream, 0);
        WriteU16(stream, 0);
        WriteU16(stream, 0);

        foreach (var service in Services)
        {
            WriteName(stream, service);
            WriteU16(stream, 12); // PTR
            WriteU16(stream, 1);  // IN
        }

        return stream.ToArray();
    }

    private static void WriteU16(Stream stream, ushort value)
    {
        stream.WriteByte((byte)(value >> 8));
        stream.WriteByte((byte)value);
    }

    private static void WriteName(Stream stream, string name)
    {
        foreach (var label in name.Trim('.').Split('.'))
        {
            var bytes = Encoding.ASCII.GetBytes(label);
            if (bytes.Length == 0 || bytes.Length > 63) continue;
            stream.WriteByte((byte)bytes.Length);
            stream.Write(bytes);
        }
        stream.WriteByte(0);
    }

    private static HashSet<string> ParseResponse(byte[] data)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (data.Length < 12) return names;
            int questions = ReadU16(data, 4);
            int answers = ReadU16(data, 6);
            int authority = ReadU16(data, 8);
            int additional = ReadU16(data, 10);

            var pos = 12;
            for (var i = 0; i < questions && pos < data.Length; i++)
            {
                pos = ReadName(data, pos, 0, out _) + 4;
            }

            var total = answers + authority + additional;
            for (var i = 0; i < total && pos + 10 <= data.Length; i++)
            {
                pos = ReadName(data, pos, 0, out var owner);
                if (pos + 10 > data.Length) break;

                var type = ReadU16(data, pos);
                pos += 8; // type, class, ttl
                var length = ReadU16(data, pos);
                pos += 2;

                var end = pos + length;
                if (end > data.Length) break;

                if (!string.IsNullOrEmpty(owner)) names.Add(owner);

                switch (type)
                {
                    case 12: // PTR
                        ReadName(data, pos, 0, out var target);
                        if (!string.IsNullOrEmpty(target)) names.Add(target);
                        break;
                    case 33: // SRV
                        if (length > 6)
                        {
                            ReadName(data, pos + 6, 0, out var srvTarget);
                            if (!string.IsNullOrEmpty(srvTarget)) names.Add(srvTarget);
                        }
                        break;
                    case 16: // TXT
                    {
                        var p = pos;
                        while (p < end)
                        {
                            int len = data[p++];
                            if (len == 0 || p + len > end) break;
                            names.Add(Encoding.UTF8.GetString(data, p, len));
                            p += len;
                        }
                        break;
                    }
                }

                pos = end;
            }
        }
        catch
        {
            // 壞封包直接忽略
        }

        return names;
    }

    private static int ReadName(byte[] data, int pos, int depth, out string name)
    {
        name = "";
        if (depth > 8 || pos < 0 || pos >= data.Length) return pos;

        var parts = new List<string>();
        var p = pos;
        var end = -1;
        var guard = 0;

        while (p < data.Length && guard++ < 128)
        {
            int len = data[p];
            if (len == 0)
            {
                p++;
                if (end < 0) end = p;
                break;
            }

            if ((len & 0xC0) == 0xC0)
            {
                if (p + 1 >= data.Length) break;
                var ptr = ((len & 0x3F) << 8) | data[p + 1];
                if (end < 0) end = p + 2;
                ReadName(data, ptr, depth + 1, out var tail);
                if (!string.IsNullOrEmpty(tail)) parts.Add(tail);
                break;
            }

            p++;
            if (p + len > data.Length) break;
            parts.Add(Encoding.UTF8.GetString(data, p, len));
            p += len;
        }

        if (end < 0) end = p;
        name = string.Join(".", parts.Where(x => x.Length > 0));
        return end;
    }

    private static int ReadU16(byte[] data, int offset) =>
        offset + 1 < data.Length ? (data[offset] << 8) | data[offset + 1] : 0;
}
