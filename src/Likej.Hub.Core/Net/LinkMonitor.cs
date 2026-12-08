using System.Net.NetworkInformation;

namespace Likej.Hub.Core.Net;

/// <summary>一次取樣：對閘道與外網各 ping 一次，-1 代表沒有回應。</summary>
public sealed record LinkSample(DateTimeOffset At, int GatewayMs, int InternetMs)
{
    public bool GatewayUp => GatewayMs >= 0;
    public bool InternetUp => InternetMs >= 0;
}

/// <summary>
/// 背景線路監控：固定間隔 ping 路由器閘道與外網 DNS，判斷外網是否斷線，
/// 恢復後把整段中斷時間寫進 <see cref="OutageLog"/>。只讀取網路狀態，不改任何設定。
/// </summary>
public sealed class LinkMonitor : IDisposable
{
    private static readonly string[] InternetHosts = { "8.8.8.8", "1.1.1.1" };

    private readonly string _gateway;
    private readonly TimeSpan _interval;
    private readonly string _routerId;

    private CancellationTokenSource? _cts;
    private Task? _loop;
    private int _misses;
    private DateTimeOffset? _firstMissAt;
    private DateTimeOffset? _downSince;

    public LinkMonitor(string gateway, TimeSpan interval, string? routerId = null)
    {
        _gateway = gateway;
        _interval = interval < TimeSpan.FromSeconds(5) ? TimeSpan.FromSeconds(5) : interval;
        _routerId = routerId ?? "";
    }

    /// <summary>每次取樣（無論好壞）都會觸發，用來更新延遲顯示。</summary>
    public event Action<LinkSample>? Sampled;

    /// <summary>判定外網中斷的那一刻（可能是幾十秒前第一次 ping 失敗的時間）。</summary>
    public event Action<DateTimeOffset>? OutageStarted;

    /// <summary>外網恢復，附上整段中斷紀錄。</summary>
    public event Action<OutageRecord>? OutageEnded;

    public bool Running => _loop is { IsCompleted: false };

    public void Start()
    {
        if (Running) return;
        _cts = new CancellationTokenSource();
        _loop = Task.Run(() => LoopAsync(_cts.Token));
    }

    public void Stop()
    {
        try { _cts?.Cancel(); } catch { /* 已取消 */ }
        _cts?.Dispose();
        _cts = null;
        _loop = null;
        _misses = 0;
        _firstMissAt = null;
        _downSince = null;
    }

    public void Dispose() => Stop();

    private async Task LoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var sample = await SampleAsync(ct);
            if (ct.IsCancellationRequested) break;

            if (!TryTrack(sample)) break;
            Sampled?.Invoke(sample);

            try
            {
                await Task.Delay(_interval, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private bool TryTrack(LinkSample sample)
    {
        if (sample.InternetUp)
        {
            _misses = 0;
            _firstMissAt = null;

            if (_downSince is not { } start) return true;

            _downSince = null;
            var record = new OutageRecord(start, sample.At);

            // 太短的中斷（例如路由器換頻道）不記，避免紀錄被雜訊塞滿。
            if (record.Duration < TimeSpan.FromSeconds(10)) return true;

            OutageLog.Append(record, _routerId);
            OutageEnded?.Invoke(record);
            return true;
        }

        _misses++;
        _firstMissAt ??= sample.At;

        if (_downSince is not null) return true;

        // 連閘道都不通就是整段斷線，立刻判定；只有外網不通時多等一次，避免瞬斷誤報。
        if (_misses >= 2 || !sample.GatewayUp)
        {
            _downSince = _firstMissAt ?? sample.At;
            OutageStarted?.Invoke(_downSince.Value);
        }

        return true;
    }

    private async Task<LinkSample> SampleAsync(CancellationToken ct)
    {
        var gatewayTask = PingAsync(_gateway, ct);
        var internetTask = PingAnyAsync(ct);

        var gateway = await gatewayTask;
        var internet = await internetTask;

        return new LinkSample(DateTimeOffset.Now, gateway, internet);
    }

    private static async Task<int> PingAnyAsync(CancellationToken ct)
    {
        foreach (var host in InternetHosts)
        {
            var ms = await PingAsync(host, ct);
            if (ms >= 0) return ms;
        }

        return -1;
    }

    private static async Task<int> PingAsync(string host, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(host)) return -1;

        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(host, 1500).WaitAsync(ct);
            return reply.Status == IPStatus.Success ? (int)reply.RoundtripTime : -1;
        }
        catch
        {
            return -1;
        }
    }
}
