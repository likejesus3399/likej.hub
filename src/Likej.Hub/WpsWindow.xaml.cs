using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Likej.Hub.Core.Net;
using Likej.Hub.ViewModels;

namespace Likej.Hub;

/// <summary>
/// WPS PBC 配對進度視窗：啟動路由器配對後每秒倒數、每兩秒輪詢兩個頻段狀態。
/// 關閉視窗只停止輪詢，路由器端約 2 分鐘的 WPS 視窗仍會自行結束。
/// </summary>
public partial class WpsWindow : Window
{
    private const int PairingSeconds = 120;

    private readonly RouterViewModel _vm;
    private IWpsPairingSession? _session;
    private DispatcherTimer? _timer;
    private DateTime _startedAt;
    private DateTime _deadline;
    private bool _polling;
    private bool _finished;

    public WpsWindow(RouterViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        _startedAt = DateTime.UtcNow;
        _deadline = _startedAt.AddSeconds(PairingSeconds);
        SourceInitialized += (_, _) => WindowTheme.Apply(this);
        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        SetBanner("正在啟動 WPS 配對…", DialogTone.Question);
        var (session, error) = await _vm.StartWpsPbcAsync();
        if (session is null)
        {
            Finish(false, error ?? "啟動 WPS 配對失敗。");
            return;
        }

        if (_finished)
        {
            // 視窗在等待啟動回應時已被關閉：立刻取消並收尾。
            try { await session.CancelAsync(); } catch { }
            session.Dispose();
            return;
        }

        _session = session;
        _startedAt = DateTime.UtcNow;
        _deadline = _startedAt.AddSeconds(PairingSeconds);
        UpdateCountdown();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += Timer_Tick;
        _timer.Start();
        await PollAsync();
    }

    private async void OnClosed(object? sender, EventArgs e)
    {
        _finished = true;
        _timer?.Stop();
        _timer = null;
        var session = _session;
        _session = null;
        if (session is null) return;
        try { await session.CancelAsync(); } catch { }
        session.Dispose();
    }

    private async void Timer_Tick(object? sender, EventArgs e)
    {
        if (_finished) return;
        var remaining = UpdateCountdown();
        if (remaining <= 0)
        {
            Finish(false, "配對已逾時。請確認裝置支援 WPS 按鈕配對後重新開始。");
            return;
        }

        if (_polling) return;
        // 狀態不需要每秒問；倒數仍每秒更新。
        if (((int)(DateTime.UtcNow - _startedAt).TotalSeconds) % 2 == 0) await PollAsync();
    }

    private async Task PollAsync()
    {
        if (_finished || _session is null || _polling) return;
        _polling = true;
        try
        {
            var status = await _session.PollAsync();
            if (_finished) return;
            State24Text.Text = status.Band24Status;
            State5Text.Text = status.Band5Status;

            if (status.Success)
            {
                State24Text.Text = "配對成功";
                State5Text.Text = "配對成功";
                Finish(true, "配對成功！裝置應已自動連線，不需要輸入密碼。");
                return;
            }

            if (status.AllFailed && (DateTime.UtcNow - _startedAt).TotalSeconds >= 5)
            {
                Finish(false, "配對未成功或已停止，請確認裝置支援 WPS 並重新嘗試。");
                return;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (!_finished)
                SetBanner("暫時無法讀取配對狀態，將自動重試…", DialogTone.Warning);
        }
        finally
        {
            _polling = false;
        }
    }

    private int UpdateCountdown()
    {
        var remaining = Math.Max(0, (int)Math.Ceiling((_deadline - DateTime.UtcNow).TotalSeconds));
        CountdownText.Text = (remaining / 60).ToString("00") + ":" + (remaining % 60).ToString("00");
        return remaining;
    }

    private void Finish(bool success, string message)
    {
        if (_finished) return;
        _finished = true;
        _timer?.Stop();
        _timer = null;
        CountdownText.Text = success ? "完成" : "已停止";
        SetBanner(message, success ? DialogTone.Question : DialogTone.Warning, success: success, failure: !success);
        FooterText.Text = message;
        CloseButton.Content = "關閉";
    }

    private void SetBanner(string text, DialogTone tone, bool success = false, bool failure = false)
    {
        BannerText.Text = text;
        if (success)
        {
            BannerBorder.Background = (Brush)FindResource("GreenFaintBrush");
            BannerText.Foreground = (Brush)FindResource("GreenBrush");
        }
        else if (failure || tone == DialogTone.Warning)
        {
            BannerBorder.Background = (Brush)FindResource("AmberFaintBrush");
            BannerText.Foreground = (Brush)FindResource("AmberBrush");
        }
        else
        {
            BannerBorder.Background = (Brush)FindResource("CyanFaintBrush");
            BannerText.Foreground = (Brush)FindResource("CyanBrush");
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }
}
