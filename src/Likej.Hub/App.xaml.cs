using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using Likej.Hub.Core;
using Likej.Hub.Core.Net;

namespace Likej.Hub;

public partial class App : Application
{
    private const string MutexName = @"Local\Likej.Hub.SingleInstance";
    private const string ShowEventName = @"Local\Likej.Hub.Show";

    private Mutex? _mutex;
    private bool _ownsMutex;
    private EventWaitHandle? _showEvent;

    /// <summary>程式行為設定（通知、系統匣、開機啟動），整個程式共用一份。</summary>
    public static AppSettings Settings { get; internal set; } = new();

    public static void SaveSettings()
    {
        AppSettingsStore.Save(Settings);
        Autostart.Set(Settings.StartWithWindows);
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        _mutex = new Mutex(true, MutexName, out var createdNew);
        if (!createdNew)
        {
            _mutex.Dispose();
            _mutex = null;
            SignalExisting();
            BringExistingToFront();
            Shutdown();
            return;
        }

        _ownsMutex = true;
        AppPaths.Ensure();
        DeviceHistory.Init();

        Settings = AppSettingsStore.Load();
        if (Settings.StartWithWindows != Autostart.IsEnabled) Autostart.Set(Settings.StartWithWindows);
        StartShowListener();

        DispatcherUnhandledException += (_, args) =>
        {
            try
            {
                File.AppendAllText(AppPaths.ErrorLog,
                    $"[{DateTime.Now:O}] {args.Exception}{Environment.NewLine}");
            }
            catch
            {
                // 寫入錯誤記錄失敗時不影響關閉流程
            }

            try
            {
                AppDialog.Error(MainWindow as Window, "發生未預期的錯誤", args.Exception.Message);
            }
            catch
            {
                MessageBox.Show("發生未預期的錯誤：\n" + args.Exception.Message,
                    "控制中心", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            args.Handled = true;
        };

        base.OnStartup(e);

        var startHidden = e.Args.Any(a => string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase));
        var window = new MainWindow();
        MainWindow = window;

        if (startHidden)
        {
            // 先不要出現在工作列；視窗仍然要 Show() 才會有 Loaded，資料才會開始抓。
            window.ShowInTaskbar = false;
            window.WindowState = WindowState.Minimized;
        }

        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_ownsMutex)
        {
            try { _mutex?.ReleaseMutex(); } catch { /* 已釋放 */ }
        }

        _mutex?.Dispose();
        _showEvent?.Dispose();
        base.OnExit(e);
    }

    /// <summary>第二次開啟程式時，叫已經在背景的那一份把視窗顯示出來（即使它縮在系統匣）。</summary>
    private static void SignalExisting()
    {
        try
        {
            if (!EventWaitHandle.TryOpenExisting(ShowEventName, out var handle)) return;
            using (handle) handle.Set();
        }
        catch
        {
            // 舊版本或權限不足時退回 FindWindow 的方式
        }
    }

    private void StartShowListener()
    {
        try
        {
            _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        }
        catch
        {
            return;
        }

        var thread = new Thread(() =>
        {
            while (true)
            {
                if (!_showEvent.WaitOne()) continue;
                Dispatcher.InvokeAsync(() => (MainWindow as MainWindow)?.ShowFromTray());
            }
        })
        {
            IsBackground = true,
            Name = "likej.hub show",
        };

        thread.Start();
    }

    private static void BringExistingToFront()
    {
        var current = Process.GetCurrentProcess();
        for (var attempt = 0; attempt < 20; attempt++)
        {
            foreach (var process in Process.GetProcessesByName(current.ProcessName))
            {
                if (process.Id == current.Id) continue;
                var handle = process.MainWindowHandle;
                if (handle == IntPtr.Zero) continue;
                ShowWindowAsync(handle, 9); // SW_RESTORE
                SetForegroundWindow(handle);
                return;
            }

            Thread.Sleep(100);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
}
