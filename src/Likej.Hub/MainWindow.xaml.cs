using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Likej.Hub.Core;
using Likej.Hub.Core.Models;
using Likej.Hub.Core.Net;
using Likej.Hub.ViewModels;

namespace Likej.Hub;

public partial class MainWindow : Window
{
    private readonly SyslogHub _syslog = new();
    private readonly List<RouterNav> _routers = new();
    private RouterViewModel _vm;
    private readonly DispatcherTimer _timer;
    private readonly DispatcherTimer _rateTimer;

    private TrayIcon? _tray;
    private CameraWindow? _cameraWindow;
    private bool _exitRequested;
    private bool _trayHintShown;

    public MainWindow()
    {
        InitializeComponent();

        CameraModule.DetachRequested += OpenCameraWindow;

        foreach (var config in ConfigStore.LoadAll()) AddSession(config);
        _vm = _routers[0].Vm;
        foreach (var nav in _routers) Wire(nav);

        RouterList.ItemsSource = _routers;
        RouterList.SelectedIndex = 0;
        DataContext = _vm;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _timer.Tick += async (_, _) =>
        {
            await RefreshAllAsync();
            SyncRateTimer();
        };

        // 速率用短週期單獨更新；看不到速率的分頁或視窗最小化時就停掉，不發出任何請求。
        _rateTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _rateTimer.Tick += async (_, _) => await PollRatesAsync();
        MainTabs.SelectionChanged += (_, _) => SyncRateTimer();

        try
        {
            _tray = new TrayIcon();
            _tray.OpenRequested += ShowFromTray;
            _tray.RefreshRequested += () => _ = RefreshFromTrayAsync();
            _tray.ExitRequested += ExitApplication;
        }
        catch
        {
            // 沒有系統匣也要能正常使用視窗
            _tray = null;
        }

        SourceInitialized += (_, _) => WindowTheme.Apply(this);
    }

    private sealed class RouterNav
    {
        public RouterNav(RouterViewModel vm) => Vm = vm;

        public RouterViewModel Vm { get; }
        public string Name => Vm.Config.DisplayName;
        public string Host => Vm.Config.HostLabel;
        public bool ShowHost => !string.Equals(Name, Host, StringComparison.OrdinalIgnoreCase);
    }

    private void AddSession(RouterConfig config) =>
        _routers.Add(new RouterNav(new RouterViewModel(config, _syslog)));

    private void Wire(RouterNav nav)
    {
        var vm = nav.Vm;
        vm.PropertyChanged += OnVmPropertyChanged;
        vm.DeviceChanged += (name, online) => OnDeviceChanged(nav, name, online);
        vm.LinkDown += at => OnLinkDown(nav, at);
        vm.LinkRestored += record => OnLinkRestored(nav, record);
    }

    private async Task RefreshAllAsync()
    {
        foreach (var nav in _routers)
        {
            var vm = nav.Vm;
            if (vm.IsRenewingWan || vm.IsRedialing) continue;
            await vm.RefreshAsync();
        }
    }

    private void RefreshNavList()
    {
        RouterList.ItemsSource = null;
        RouterList.ItemsSource = _routers;
        RouterList.SelectedItem = _routers.FirstOrDefault(x => ReferenceEquals(x.Vm, _vm));
        RemoveRouterButton.IsEnabled = _routers.Count > 1;
    }

    private void RouterList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ModuleList.SelectedIndex != 0) ModuleList.SelectedIndex = 0;
        if (RouterList.SelectedItem is not RouterNav nav || ReferenceEquals(nav.Vm, _vm)) return;

        _vm.NetLog.SetActive(false);
        _vm = nav.Vm;
        DataContext = _vm;
        _vm.NetLog.SetActive(IsVisible && WindowState != WindowState.Minimized && MainTabs.SelectedIndex == 8);
        SyncRateTimer();
        UpdateTrayStatus();
        _ = _vm.RefreshAsync();
    }

    private void ModuleList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RouterPage is null || CameraPage is null) return;

        var camera = ModuleList.SelectedIndex == 1;
        RouterPage.Visibility = camera ? Visibility.Collapsed : Visibility.Visible;
        CameraPage.Visibility = camera ? Visibility.Visible : Visibility.Collapsed;

        if (camera)
        {
            _rateTimer.Stop();
            _vm.NetLog.SetActive(false);

            // 已經開著獨立視窗時，主畫面不再重複拉第二條 RTSP。
            if (_cameraWindow is null && IsVisible && WindowState != WindowState.Minimized)
                _ = CameraModule.ActivateAsync();
        }
        else
        {
            CameraModule.Deactivate();
            SyncRateTimer();
        }
    }

    private void OpenCameraWindow()
    {
        if (_cameraWindow is { IsLoaded: true })
        {
            _cameraWindow.Activate();
            return;
        }

        var profile = CameraModule.CurrentProfile;
        if (profile is null) return;

        var window = new CameraWindow(profile);
        _cameraWindow = window;
        window.ReturnRequested += () =>
        {
            if (!IsVisible) ShowFromTray();
        };
        window.Closed += (_, _) =>
        {
            _cameraWindow = null;
            CameraModule.HideDetachedNotice();

            if (!_exitRequested &&
                CameraPage.Visibility == Visibility.Visible &&
                IsVisible && WindowState != WindowState.Minimized)
                _ = CameraModule.ActivateAsync();
        };
        window.Show();
    }

    private void AddRouter_Click(object sender, RoutedEventArgs e)
    {
        var config = ConfigStore.New();
        var dialog = new SettingsWindow(config, App.Settings, false) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.Result is null) return;

        ConfigStore.Save(dialog.Result);
        AddSession(dialog.Result);
        var nav = _routers[^1];
        Wire(nav);
        RefreshNavList();
        RouterList.SelectedItem = nav;
        nav.Vm.NetLog.Start();
        _ = nav.Vm.RefreshAsync();
    }

    private void RemoveRouter_Click(object sender, RoutedEventArgs e)
    {
        if (_routers.Count <= 1) return;

        var index = _routers.FindIndex(x => ReferenceEquals(x.Vm, _vm));
        if (index < 0) return;

        var nav = _routers[index];
        var confirm = AppDialog.Confirm(this, "移除路由器",
            "移除「" + nav.Name + "」？" + Environment.NewLine +
            "這台路由器的設定會刪除，已下載的紀錄檔仍留在資料夾裡。", "移除");
        if (!confirm) return;

        nav.Vm.StopMonitoring();
        nav.Vm.NetLog.Stop();
        _syslog.Unregister(nav.Vm.Config.Id);
        ConfigStore.Delete(nav.Vm.Config.Id);
        _routers.RemoveAt(index);

        _vm = _routers[Math.Clamp(index, 0, _routers.Count - 1)].Vm;
        DataContext = _vm;
        RefreshNavList();
        SyncRateTimer();
        UpdateTrayStatus();
        _ = _vm.RefreshAsync();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        // 開機自動啟動時用 --tray 直接進系統匣，不打擾使用者。
        // WPF 在 Loaded 之後才會真正把視窗顯示出來，所以要等它忙完再收起來。
        var startHidden = IsTrayStart();
        if (startHidden)
            await Dispatcher.InvokeAsync(HideToTray, DispatcherPriority.ApplicationIdle);

        if (!startHidden && string.IsNullOrWhiteSpace(_vm.Config.Password))
            ShowSettings();

        await RefreshAllAsync();
        _timer.Start();
        SyncRateTimer();
        UpdateTrayStatus();

        // 所有路由器共用同一個 UDP 514 接收器；只有目前分頁會即時重畫清單。
        foreach (var nav in _routers)
        {
            nav.Vm.NetLog.Start();
            nav.Vm.NetLog.SetActive(ReferenceEquals(nav.Vm, _vm));
        }

        await SaveSnapshotIfRequestedAsync();
    }

    private static bool IsTrayStart() =>
        Environment.GetCommandLineArgs()
            .Any(a => string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase));

    private async Task RefreshFromTrayAsync()
    {
        await RefreshAllAsync();
        SyncRateTimer();
    }

    /// <summary>--shot 模式用：device 或 device:名稱，挑一台裝置的詳細視窗。</summary>
    private DeviceDetailWindow? ShotDevice(string arg)
    {
        var want = arg.Contains(':') ? arg[(arg.IndexOf(':') + 1)..] : "";
        var pick = _vm.Clients.FirstOrDefault(c =>
                       want.Length == 0 || c.DisplayName.Contains(want, StringComparison.OrdinalIgnoreCase))
                   ?? _vm.Clients.FirstOrDefault();
        return pick is null ? null : new DeviceDetailWindow(pick, DeviceHistory.Of(pick.Client.Mac, _vm.Config.Id), _vm);
    }

    /// <summary>--shot 模式用：netdevice 或 netdevice:名稱，挑一台網路紀錄裝置。</summary>
    private NetDeviceWindow? ShotNetDevice(string arg)
    {
        var want = arg.Contains(':') ? arg[(arg.IndexOf(':') + 1)..] : "";
        var row = _vm.NetLog.Devices.FirstOrDefault(r =>
                      want.Length == 0 ||
                      r.Name.Contains(want, StringComparison.OrdinalIgnoreCase) ||
                      r.Key.Contains(want, StringComparison.OrdinalIgnoreCase))
                  ?? _vm.NetLog.Devices.FirstOrDefault();
        return row is null ? null : new NetDeviceWindow(_vm.NetLog, row.Key);
    }

    private async Task SaveSnapshotIfRequestedAsync()
    {
        var args = Environment.GetCommandLineArgs();
        var index = Array.IndexOf(args, "--shot");
        if (index < 0 || index + 1 >= args.Length) return;

        // 擷圖模式一定要真的關閉，不能被「關閉時縮到系統匣」攔下來。
        _exitRequested = true;

        // --wait N：先等自動更新跑過一輪，讓累計流量有第二次取樣，速率才不是 --。
        var waitIndex = Array.IndexOf(args, "--wait");
        if (waitIndex > 0 && waitIndex + 1 < args.Length &&
            int.TryParse(args[waitIndex + 1], out var waitSeconds) && waitSeconds > 0)
            await Task.Delay(TimeSpan.FromSeconds(Math.Min(waitSeconds, 300)));

        if (index + 2 < args.Length && int.TryParse(args[index + 2], out var tab))
        {
            MainTabs.SelectedIndex = Math.Clamp(tab, 0, MainTabs.Items.Count - 1);
            await Task.Delay(350);
        }

        var dialogName = index + 3 < args.Length ? args[index + 3] : "";

        if (dialogName == "camera")
        {
            ModuleList.SelectedIndex = 1;
            await Task.Delay(6000);
            dialogName = "";
        }

        if (dialogName == "renew")
        {
            MainTabs.SelectedIndex = 2;
            _vm.AskRenewWan();
            await Task.Delay(400);
        }

        await Task.Delay(500);

        if (dialogName is "settings" or "confirm" ||
            dialogName.StartsWith("device", StringComparison.Ordinal) ||
            dialogName.StartsWith("netdevice", StringComparison.Ordinal))
        {
            Window? dialog = dialogName switch
            {
                "settings" => new SettingsWindow(_vm.Config),
                "confirm" => AppDialog.Preview("暫停上網",
                    "暫停「Pixel-8a」的上網？" + Environment.NewLine +
                    "裝置會保持 Wi-Fi 連線，但無法連到外網。",
                    "暫停上網", true, DialogTone.Warning),
                _ when dialogName.StartsWith("netdevice", StringComparison.Ordinal) => ShotNetDevice(dialogName),
                _ => ShotDevice(dialogName),
            };

            if (dialog is not null)
            {
                dialog.Show();
                await Task.Delay(600);
                if (dialog.Content is FrameworkElement body) SaveElement(body, args[index + 1]);
                dialog.Close();
                Close();
                return;
            }
        }

        if (Content is FrameworkElement root) SaveElement(root, args[index + 1]);
        Close();
    }

    private static void SaveElement(FrameworkElement root, string path)
    {
        var width = (int)Math.Ceiling(root.ActualWidth);
        var height = (int)Math.Ceiling(root.ActualHeight);
        if (width <= 0 || height <= 0) return;

        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(root);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_exitRequested && App.Settings.CloseToTray)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }

        base.OnClosing(e);
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _timer.Stop();
        _rateTimer.Stop();
        _cameraWindow?.Close();
        _cameraWindow = null;

        foreach (var nav in _routers)
        {
            nav.Vm.StopMonitoring();
            nav.Vm.NetLog.Stop();
        }
        _syslog.Dispose();
        _tray?.Dispose();
        _tray = null;
    }

    private void HideToTray()
    {
        _rateTimer.Stop();
        CameraModule.Deactivate();
        Hide();
        UpdateTrayStatus();

        if (_trayHintShown) return;
        _trayHintShown = true;
        _tray?.Notify("仍在背景執行", "線路監控與裝置通知會繼續運作。雙擊系統匣圖示可回到視窗，右鍵可結束。");
    }

    public void ShowFromTray()
    {
        ShowInTaskbar = true;
        Show();
        WindowState = WindowState.Normal;
        Activate();
        Topmost = true;
        Topmost = false;
        SyncRateTimer();

        if (CameraPage.Visibility == Visibility.Visible && _cameraWindow is null)
            _ = CameraModule.ActivateAsync();
    }

    private void ExitApplication()
    {
        _exitRequested = true;
        Close();
        System.Windows.Application.Current?.Shutdown();
    }

    private void UpdateTrayStatus()
    {
        if (_tray is null) return;

        var text = _vm.StatusText;
        if (_vm.HasData) text += _vm.LinkMonitoring ? " · 線路監控中" : " · 背景執行";
        _tray.SetStatus(text);
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(RouterViewModel.StatusText) or nameof(RouterViewModel.Subtitle))
            UpdateTrayStatus();
    }

    private void OnDeviceChanged(RouterNav nav, string name, bool online)
    {
        if (online ? !App.Settings.NotifyNewDevice : !App.Settings.NotifyDeviceOffline) return;
        var where = _routers.Count > 1 ? nav.Name + "：" : "";
        _tray?.Notify(online ? "新裝置連上" : "裝置離線",
            where + (online ? name + " 已連上網路。" : name + " 已離線。"));
    }

    private void OnLinkDown(RouterNav nav, DateTimeOffset at)
    {
        UpdateTrayStatus();
        if (!App.Settings.NotifyLinkEvents) return;
        var where = _routers.Count > 1 ? nav.Name + "：" : "";
        _tray?.Notify("外網中斷",
            where + at.LocalDateTime.ToString("HH:mm") + " 起連不到外網，恢復後會再通知。",
            System.Windows.Forms.ToolTipIcon.Warning);
    }

    private void OnLinkRestored(RouterNav nav, OutageRecord record)
    {
        UpdateTrayStatus();
        if (!App.Settings.NotifyLinkEvents) return;
        var where = _routers.Count > 1 ? nav.Name + "：" : "";
        _tray?.Notify("網路已恢復",
            where + "中斷 " + UiFormat.Short(record.Duration) + "（" +
            record.Start.LocalDateTime.ToString("HH:mm") + "～" +
            record.End.LocalDateTime.ToString("HH:mm") + "）。");
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await _vm.RefreshAsync();
        SyncRateTimer();
    }

    private bool RatesVisible =>
        _vm.HasData && !_vm.IsLoading && !_vm.IsRenewingWan && !_vm.IsRedialing &&
        IsVisible && WindowState != WindowState.Minimized &&
        MainTabs.SelectedIndex is 0 or 1 or 2 or 3;

    private void SyncRateTimer()
    {
        // 網路紀錄分頁看不到時，就不必每 0.7 秒重畫清單。
        _vm.NetLog.SetActive(IsVisible && WindowState != WindowState.Minimized && MainTabs.SelectedIndex == 8);

        if (RatesVisible)
        {
            if (!_rateTimer.IsEnabled) _rateTimer.Start();
        }
        else
        {
            _rateTimer.Stop();
        }
    }

    private async Task PollRatesAsync()
    {
        if (!RatesVisible) return;
        await _vm.PollTrafficAsync();
    }

    private void Settings_Click(object sender, RoutedEventArgs e) => ShowSettings();

    private void Redial_Click(object sender, RoutedEventArgs e) => _vm.AskRedial();

    private void CancelRedial_Click(object sender, RoutedEventArgs e) => _vm.CancelRedial();

    private async void ConfirmRedial_Click(object sender, RoutedEventArgs e) => await _vm.RedialWanAsync();

    private void RenewWan_Click(object sender, RoutedEventArgs e) => _vm.AskRenewWan();

    private void CancelRenewWan_Click(object sender, RoutedEventArgs e) => _vm.CancelRenewWan();

    private async void ConfirmRenewWan_Click(object sender, RoutedEventArgs e) => await _vm.RenewWanAsync();

    private void ShowSettings()
    {
        var dialog = new SettingsWindow(_vm.Config, App.Settings, _routers.Count > 1) { Owner = this };
        var accepted = dialog.ShowDialog() == true;

        // 移除這台會直接關窗（不設 DialogResult），所以要先檢查。
        if (dialog.DeleteRequested)
        {
            RemoveRouter_Click(this, new RoutedEventArgs());
            return;
        }

        if (!accepted || dialog.Result is null) return;

        ConfigStore.Save(dialog.Result);
        _vm.SetConfig(dialog.Result);

        if (dialog.SettingsResult is not null)
        {
            App.Settings = dialog.SettingsResult;
            App.SaveSettings();
            foreach (var nav in _routers)
            {
                nav.Vm.SetLinkInterval(App.Settings.LinkPingSeconds);
                nav.Vm.RefreshNotifySettings();
                nav.Vm.NetLog.ApplySettings();
            }
        }

        RefreshNavList();
        _ = RefreshAllAsync();
    }

    private void Client_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: ClientRowVm row }) return;

        var history = DeviceHistory.Of(row.Client.Mac, _vm.Config.Id);
        new DeviceDetailWindow(row, history, _vm) { Owner = this }.ShowDialog();
    }

    private async void DeleteOfflineDevice_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is not FrameworkElement { DataContext: ClientRowVm row }) return;
        if (row.Client.Online)
        {
            AppDialog.Info(this, "無法刪除", "「" + row.DisplayName + "」目前在線，請等待離線後再刪除。");
            return;
        }

        var confirmed = AppDialog.Confirm(
            this,
            "刪除離線裝置",
            "要從本機裝置清單刪除「" + row.DisplayName + "」（" + row.Client.Mac + "）嗎？\n" +
            "會清除這台裝置的本機上下線紀錄與辨識資料，但不會改動路由器設定。\n" +
            "如果裝置之後重新上線，會再次出現在清單。",
            "刪除");
        if (!confirmed) return;

        var error = await _vm.DeleteOfflineDeviceAsync(row.Client.Mac);
        if (!string.IsNullOrEmpty(error)) AppDialog.Error(this, "無法刪除裝置", error);
    }

    private void QosSettings_Click(object sender, RoutedEventArgs e)
    {
        if (!_vm.CanManageQos) return;
        new QosSettingsWindow(_vm) { Owner = this }.ShowDialog();
        _ = _vm.RefreshAsync();
    }

    private void LanSettings_Click(object sender, RoutedEventArgs e)
    {
        if (!_vm.CanManageLan) return;
        new LanSettingsWindow(_vm) { Owner = this }.ShowDialog();
        _ = _vm.RefreshAsync();
    }

    private async void ModeSwitch_Click(object sender, RoutedEventArgs e)
    {
        if (!_vm.CanSwitchMode || _vm.ModeInfo is not { } mode) return;
        var target = mode.NextMode;
        if (target != "router" && target != "bridge") return;
        var targetLabel = target == "bridge" ? "橋接／AP 模式" : "路由器模式";
        var ok = AppDialog.Confirm(this, "切換運作模式",
            "目前是「" + mode.ModeLabel + "」，將切換為「" + targetLabel + "」。" + Environment.NewLine +
            "路由器會自動重新啟動，約 1～2 分鐘無法連線。" + Environment.NewLine +
            (target == "bridge"
                ? "橋接模式會關閉 DHCP／NAT，管理位址改為 192.168.1.2（USB 復原位址 192.168.0.50）。"
                : "路由器模式會恢復 DHCP／NAT，管理位址改為 192.168.0.1。") + Environment.NewLine + Environment.NewLine +
            "確定要切換嗎？",
            "切換並重新啟動");
        if (!ok) return;

        var result = await _vm.SwitchModeAsync(target);
        if (!result.Ok)
        {
            AppDialog.Error(this, "無法切換運作模式", result.Error);
            return;
        }
        var lines = new List<string>
        {
            "已排定切換為「" + targetLabel + "」，路由器將重新啟動。",
            "請稍候約 1～2 分鐘，待路由器恢復後再重新連線。"
        };
        if (!string.IsNullOrWhiteSpace(result.NewIp))
        {
            lines.Add("新的管理位址：http://" + result.NewIp + "/likej/");
            if (!_vm.Config.Url.TrimEnd('/').Equals("http://" + result.NewIp, StringComparison.OrdinalIgnoreCase))
                lines.Add("若 Likej.Hub 目前設定的是舊 IP，請到設定頁更新路由器網址。");
        }
        if (target == "bridge" && !string.IsNullOrWhiteSpace(result.RecoveryIp))
            lines.Add("USB／復原位址：" + result.RecoveryIp);
        AppDialog.Info(this, "已排定切換運作模式", string.Join(Environment.NewLine, lines));
        _ = _vm.RefreshAsync();
    }

    private void WifiSettings_Click(object sender, RoutedEventArgs e)
    {
        new WifiSettingsWindow(_vm) { Owner = this }.ShowDialog();
        _ = _vm.RefreshAsync();
    }

    private void WpsPair_Click(object sender, RoutedEventArgs e)
    {
        if (!_vm.CanManageWps) return;
        var ok = AppDialog.Confirm(this, "WPS 快速配對",
            "配對視窗開啟後約 2 分鐘內，附近支援 WPS 的裝置可能可以免密碼加入。請只在要連線的裝置旁操作，完成後關閉配對視窗；主 Wi-Fi 的 WPA2 密碼不會改變。",
            "開始配對");
        if (!ok) return;
        new WpsWindow(_vm) { Owner = this }.ShowDialog();
    }

    private void Protocol_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string protocol }) _vm.NewPortProtocol = protocol;
    }

    private async void AddPort_Click(object sender, RoutedEventArgs e)
    {
        var error = await _vm.AddPortRuleAsync();
        if (error is not null)
            AppDialog.Error(this, "無法新增", error);
    }

    private async void DeletePort_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: RouterViewModel.PortRowVm row }) return;

        var confirm = AppDialog.Confirm(this, "刪除轉發規則",
            "刪除「" + row.Title + "」？" + Environment.NewLine + "刪除後外部就無法再連到這個埠。",
            "刪除");
        if (!confirm) return;

        var error = await _vm.DeletePortRuleAsync(row);
        if (error is not null)
            AppDialog.Error(this, "無法刪除", error);
    }


    private async void SaveReboot_Click(object sender, RoutedEventArgs e)
    {
        var error = await _vm.SaveRebootScheduleAsync();
        if (error is not null) AppDialog.Error(this, "無法設定", error);
    }

    private async void ClearReboot_Click(object sender, RoutedEventArgs e)
    {
        if (!AppDialog.Confirm(this, "取消定時重啟", "取消後路由器就不會再自動重新開機。", "取消排程")) return;

        var error = await _vm.ClearRebootScheduleAsync();
        if (error is not null) AppDialog.Error(this, "無法取消", error);
    }

    private void NetDevice_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string key }) return;
        new NetDeviceWindow(_vm.NetLog, key) { Owner = this }.ShowDialog();
    }

    private void NetFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string filter }) _vm.NetLog.SetFilter(filter);
    }

    private async void Unblock_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string mac } || string.IsNullOrWhiteSpace(mac)) return;

        var error = await _vm.SetBlockedAsync(mac, false);
        if (error is not null)
            AppDialog.Error(this, "無法解除", error);
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        if (FindAncestor<Button>(e.OriginalSource as DependencyObject) is not null) return;

        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        try { DragMove(); } catch { /* 視窗正在關閉 */ }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        if (App.Settings.MinimizeToTray)
        {
            HideToTray();
            return;
        }

        WindowState = WindowState.Minimized;
    }

    private void Maximize_Click(object sender, RoutedEventArgs e) => ToggleMaximize();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void ToggleMaximize() =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        if (MaxButton is null) return;
        var maximized = WindowState == WindowState.Maximized;
        MaxGlyph.Text = maximized ? "\uE923" : "\uE922";
        MaxButton.ToolTip = maximized ? "還原" : "放大";

        if (WindowState == WindowState.Minimized && App.Settings.MinimizeToTray && IsVisible)
            HideToTray();

        if (WindowState == WindowState.Minimized)
            CameraModule.Deactivate();
        else if (CameraPage.Visibility == Visibility.Visible && _cameraWindow is null)
            _ = CameraModule.ActivateAsync();

        SyncRateTimer();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F5)
        {
            _ = _vm.RefreshAsync();
            e.Handled = true;
        }
        else if (e.Key == Key.R && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            _ = _vm.RefreshAsync();
            e.Handled = true;
        }
        else if (e.Key == Key.OemComma && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            ShowSettings();
            e.Handled = true;
        }
    }

    private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject
    {
        while (node is not null)
        {
            if (node is T match) return match;
            node = VisualTreeHelper.GetParent(node);
        }

        return null;
    }
}
