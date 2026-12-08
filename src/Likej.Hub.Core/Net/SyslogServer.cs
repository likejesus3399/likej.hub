using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 接收路由器送來的 syslog（UDP 514）。路由器只送「被攔截的封包」與裝置事件，
/// 封包本身沒有時間戳與主機名，所以時間以收到當下為準。
/// </summary>
public sealed class SyslogServer : IDisposable
{
    private readonly int _port;
    private UdpClient? _udp;
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private long _received;

    public SyslogServer(int port = 514) => _port = port;

    /// <summary>每收到一行就觸發（在背景執行緒上）。</summary>
    public event Action<DateTimeOffset, IPAddress, string>? LineReceived;

    public bool Running => _loop is { IsFaulted: false, IsCompleted: false };

    public string Status { get; private set; } = "未啟動";

    public long ReceivedCount => Interlocked.Read(ref _received);

    public bool Start()
    {
        if (Running) return true;

        try
        {
            _udp = new UdpClient(new IPEndPoint(IPAddress.Any, _port))
            {
                Client = { ReceiveBufferSize = 1 << 20 },
            };
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            var udp = _udp;
            _loop = Task.Run(() => LoopAsync(udp, token), token);
            Status = "監聽中 · UDP " + _port;
            return true;
        }
        catch (SocketException ex)
        {
            Status = ex.SocketErrorCode == SocketError.AddressAlreadyInUse
                ? "UDP " + _port + " 已被其他程式占用"
                : "無法啟動：" + ex.Message;
            _udp?.Dispose();
            _udp = null;
            return false;
        }
        catch (Exception ex)
        {
            Status = "無法啟動：" + ex.Message;
            _udp?.Dispose();
            _udp = null;
            return false;
        }
    }

    private async Task LoopAsync(UdpClient udp, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                var result = await udp.ReceiveAsync(token);
                if (result.Buffer.Length == 0) continue;

                // 單筆上限 8 KB，避免惡意或異常的資料報拖垮記憶體。
                var length = Math.Min(result.Buffer.Length, 8192);
                var text = Encoding.UTF8.GetString(result.Buffer, 0, length).Trim();
                if (text.Length == 0) continue;

                Interlocked.Increment(ref _received);
                LineReceived?.Invoke(DateTimeOffset.Now, result.RemoteEndPoint.Address, text);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException)
            {
                await Task.Delay(200, CancellationToken.None);
            }
            catch
            {
                // 單筆壞資料不影響後續接收
            }
        }
    }

    public void Stop()
    {
        try { _cts?.Cancel(); } catch { }
        try { _udp?.Dispose(); } catch { }
        _cts?.Dispose();
        _cts = null;
        _udp = null;
        _loop = null;
        Status = "已停止";
    }

    public void Dispose() => Stop();
}
