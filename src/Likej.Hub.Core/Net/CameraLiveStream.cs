using System.Diagnostics;
using System.IO;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 用 ffmpeg 把海康攝影機的 RTSP 主碼流轉成 MJPEG，透過事件把一張張 JPEG 交給 UI。
/// 只在攝影機模組開啟時執行，切走就停掉，不會一直佔用網路與 CPU。
/// </summary>
public sealed class CameraLiveStream : IDisposable
{
    private readonly string _ffmpeg;
    private readonly string _url;
    private Process? _process;
    private CancellationTokenSource? _cts;
    private volatile bool _disposed;
    private string _lastError = "";

    public event Action<byte[]>? Frame;
    public event Action<string>? Failed;

    public CameraLiveStream(string host, string user, string password, string? ffmpegPath = null)
    {
        var h = NormalizeHost(host);
        var u = Uri.EscapeDataString(user ?? "");
        var p = Uri.EscapeDataString(password ?? "");
        _url = $"rtsp://{u}:{p}@{h}:554/Streaming/Channels/101";
        _ffmpeg = string.IsNullOrWhiteSpace(ffmpegPath) ? "ffmpeg" : ffmpegPath;
    }

    public bool IsRunning => _process is { HasExited: false };

    public void Start()
    {
        if (IsRunning) return;

        _cts = new CancellationTokenSource();

        var psi = new ProcessStartInfo
        {
            FileName = _ffmpeg,
            // 低延遲：不要讓 ffmpeg 先緩衝一段影片再開始輸出；讀不到時寧可掉格也不要累積延遲。
            Arguments = "-hide_banner -loglevel warning " +
                        "-fflags nobuffer+discardcorrupt -flags low_delay -avioflags direct " +
                        "-probesize 100000 -analyzeduration 0 -max_delay 0 " +
                        // 解碼器預設會用 frame threading，等好幾張才輸出，等於固定延遲；
                        // 這台只有 1024 寬，單執行緒就夠快。
                        "-threads 1 " +
                        "-rtsp_transport tcp -i \"" + _url + "\" " +
                        // 不再用 fps 濾鏡改成固定 20fps：多一層時間重取樣就多一點延遲與抖動，
                        // 直接輸出攝影機原本的 25fps，來不及畫的畫格由 UI 端丟掉。
                        "-an -vf \"scale=1024:-2:flags=fast_bilinear\" " +
                        // 這台攝影機的 RTSP 時戳會讓預設的 vsync 誤判，狂補重複畫格
                        // （實測 10 秒可吐出 8 萬張、2GB，畫面因此愈積愈慢）；
                        // passthrough 只輸出真正解到的畫格，延遲才不會一直長大。
                        "-fps_mode passthrough " +
                        "-f image2pipe -vcodec mjpeg -q:v 7 -flush_packets 1 -muxdelay 0 -",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        _process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        _process.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data)) _lastError = e.Data;
        };
        _process.Exited += (_, _) =>
        {
            if (_disposed) return;
            var reason = string.IsNullOrWhiteSpace(_lastError) ? "串流已結束" : _lastError;
            Failed?.Invoke(reason);
        };

        _process.Start();
        _process.BeginErrorReadLine();
        _ = Task.Run(() => ReadFramesAsync(_cts.Token));
    }

    private async Task ReadFramesAsync(CancellationToken ct)
    {
        var process = _process;
        if (process is null) return;

        var stream = process.StandardOutput.BaseStream;
        var buffer = new byte[64 * 1024];
        var frame = new MemoryStream(256 * 1024);
        var inFrame = false;
        var prev = -1;

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), ct).ConfigureAwait(false);
                if (read <= 0) break;

                for (var i = 0; i < read; i++)
                {
                    var b = buffer[i];

                    if (!inFrame)
                    {
                        if (prev == 0xFF && b == 0xD8)
                        {
                            inFrame = true;
                            frame.SetLength(0);
                            frame.WriteByte(0xFF);
                            frame.WriteByte(0xD8);
                        }
                    }
                    else
                    {
                        frame.WriteByte(b);
                        if (prev == 0xFF && b == 0xD9)
                        {
                            var jpeg = frame.ToArray();
                            inFrame = false;
                            if (jpeg.Length > 100) Frame?.Invoke(jpeg);
                        }
                    }

                    prev = b;
                }

                // 遇到壞掉的封包時不要讓記憶體無限長大。
                if (frame.Length > 8 * 1024 * 1024)
                {
                    frame.SetLength(0);
                    inFrame = false;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 正常停止
        }
        catch (Exception ex)
        {
            if (!_disposed) Failed?.Invoke(ex.Message);
        }
    }

    private static string NormalizeHost(string host)
    {
        var value = (host ?? "").Trim();
        if (value.Length == 0) return "192.168.1.51";

        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return new Uri(value).Host;
        }

        value = value.TrimEnd('/');
        var slash = value.IndexOf('/');
        if (slash >= 0) value = value[..slash];
        var colon = value.IndexOf(':');
        if (colon > 0 && value.Count(c => c == ':') == 1) value = value[..colon];
        return value;
    }

    public void Dispose()
    {
        _disposed = true;
        _cts?.Cancel();

        try
        {
            if (_process is { HasExited: false }) _process.Kill(entireProcessTree: true);
        }
        catch
        {
            // 程序可能已經結束
        }

        _process?.Dispose();
        _process = null;
        _cts?.Dispose();
        _cts = null;
    }
}
