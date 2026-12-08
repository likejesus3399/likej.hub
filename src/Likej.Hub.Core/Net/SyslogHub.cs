using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 全程式共用一個 UDP 514 接收器，再依來源 IP 把事件分給對應的路由器。
/// 只設定一台路由器時，所有來源都歸給它（行為和舊版相同）。
/// </summary>
public sealed class SyslogHub : IDisposable
{
    private sealed record Route(string Source, Action<DateTimeOffset, string, string> Sink);

    private readonly SyslogServer _server = new();
    private readonly object _gate = new();
    private readonly Dictionary<string, Route> _routes = new(StringComparer.OrdinalIgnoreCase);
    private long _unrouted;

    public SyslogHub() => _server.LineReceived += Dispatch;

    public string Status => _server.Status;
    public long ReceivedCount => _server.ReceivedCount;
    public long UnroutedCount => Interlocked.Read(ref _unrouted);

    public int RouterCount
    {
        get { lock (_gate) return _routes.Count; }
    }

    /// <summary>
    /// 這台電腦連到路由器時會用哪個區網 IPv4。路由器送 syslog 的目的端就是這個位址；
    /// 用 UDP connect 取得路由決定的來源位址（不會真的送出封包），失敗才退回介面清單。
    /// </summary>
    public static string LocalIpFor(string url)
    {
        try
        {
            var host = new Uri(url).Host;
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Connect(host, 9);
            if (socket.LocalEndPoint is IPEndPoint end)
            {
                var ip = end.Address.ToString();
                if (ip != "0.0.0.0" && !IPAddress.IsLoopback(end.Address)) return ip;
            }
        }
        catch
        {
            // 換用網路介面清單
        }

        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                            n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Select(a => a.Address)
                .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork &&
                                     !IPAddress.IsLoopback(a))
                ?.ToString() ?? "";
        }
        catch
        {
            return "";
        }
    }

    /// <summary>由路由器的 syslog 來源設定推算來源 IP（沒有設定時用網址主機）。</summary>
    public static string SourceOf(RouterConfig config)
    {
        var explicitSource = (config.SyslogSource ?? "").Trim();
        if (explicitSource.Length > 0 && IPAddress.TryParse(explicitSource, out var parsed))
            return parsed.ToString();

        try
        {
            var host = new Uri(config.Url).Host;
            return IPAddress.TryParse(host, out var address) ? address.ToString() : "";
        }
        catch
        {
            return "";
        }
    }

    public void Register(string routerId, string source, Action<DateTimeOffset, string, string> sink)
    {
        if (string.IsNullOrWhiteSpace(routerId)) return;
        lock (_gate) _routes[routerId] = new Route(source ?? "", sink);
    }

    public void SetSource(string routerId, string source)
    {
        lock (_gate)
        {
            if (_routes.TryGetValue(routerId, out var route))
                _routes[routerId] = route with { Source = source ?? "" };
        }
    }

    public void Unregister(string routerId)
    {
        lock (_gate) _routes.Remove(routerId);
    }

    public bool Start()
    {
        var ok = _server.Start();
        return ok;
    }

    public void Stop() => _server.Stop();

    public void SetRecording(bool recording)
    {
        if (recording) Start();
        else Stop();
    }

    private void Dispatch(DateTimeOffset at, IPAddress source, string line)
    {
        Route? match = null;
        Route? only = null;
        var count = 0;
        var text = source.ToString();

        lock (_gate)
        {
            count = _routes.Count;
            foreach (var route in _routes.Values)
            {
                if (route.Source.Length == 0) continue;
                if (route.Source == text) { match = route; break; }
            }

            if (match is null && count == 1)
                foreach (var route in _routes.Values) only = route;
        }

        var sink = match ?? only;
        if (sink is null)
        {
            Interlocked.Increment(ref _unrouted);
            return;
        }

        try
        {
            sink.Sink(at, text, line);
        }
        catch
        {
            // 單一事件解析失敗不影響其他路由器
        }
    }

    public void Dispose() => _server.Dispose();
}
