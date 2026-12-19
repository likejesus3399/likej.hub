using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Likej.Hub.Core.Models;
using Likej.Hub.ViewModels;

namespace Likej.Hub;

public partial class DeviceDetailWindow : Window, INotifyPropertyChanged
{
    private ClientRowVm _row;

    public ClientRowVm Row
    {
        get => _row;
        private set
        {
            if (ReferenceEquals(_row, value)) return;
            if (_row is not null) _row.PropertyChanged -= Row_Changed;
            _row = value;
            _row.PropertyChanged += Row_Changed;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Row)));
            foreach (var name in WindowComputed)
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
    public DevicePresence? History { get; }
    public ObservableCollection<HistoryRowVm> HistoryRows { get; }

    public bool HasHistory => HistoryRows.Count > 0;
    public string HistoryCountText => HistoryRows.Count + " 筆";

    private readonly RouterViewModel? _vm;
    private bool _blocked;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>目前這台裝置是否被封鎖；按下按鈕後會立刻更新，不必等背景刷新。</summary>
    public bool IsBlocked => _blocked;

    public bool ShowPowerAction => _vm is { CanManageFilters: true } && !Row.ShowSelf;
    public bool ShowDhcpAction => _vm is { CanManageDhcp: true };
    public bool ShowRenameAction => _vm is { CanManageDhcp: true } && !Row.ShowSelf;

    /// <summary>限速／優先權：需要 QoS 能力，且不限制本機。</summary>
    public bool ShowLimitAction => _vm is { CanManageQos: true } && !Row.ShowSelf;

    /// <summary>限時暫停：需要 Pause 能力，且不限制本機。</summary>
    public bool ShowPauseAction => _vm is { CanManagePause: true } && !Row.ShowSelf;

    /// <summary>
    /// 遠端喚醒：只對有線裝置顯示。Wake-on-LAN 是乙太網路的功能，
    /// Wi-Fi 裝置斷線後就收不到廣播封包，顯示了也只是誤導。
    /// </summary>
    public bool ShowWakeAction =>
        _vm is not null && !Row.ShowSelf &&
        Row.Client.Mac.Length >= 12 &&
        (Row.Client.Online
            ? !Row.Client.Wireless && Row.Client.LastWireless != true
            : Row.Client.LastWireless is false);
    /// <summary>
    /// 強制重連：只對路由器支援且正在連線的 Wi-Fi 裝置顯示。路由器用 hostapd deauth
    /// 把這台踢掉，它會在幾秒內自己重連並重新要 IP；有線裝置沒有對等做法。
    /// </summary>
    public bool ShowReconnectAction =>
        _vm is { CanReconnect: true } && !Row.ShowSelf &&
        Row.Client.Mac.Length >= 12 &&
        Row.Client.Online && Row.Client.Wireless;

    public string PowerActionText => _blocked ? "恢復上網" : "暫停上網";

    /// <summary>路由器 syslog 推算出的最近連線／斷線時間（沒有事件時為空）。</summary>
    public string NetNote => _vm?.NetLog.LinkNoteFor(Row.Client.Mac, Row.Client.Ip) ?? "";
    public bool HasNetNote => NetNote.Length > 0;

    public string StatusText => Row.Client.Online ? "目前上線" : "目前離線";
    public Brush StatusBrush => Row.Client.Online ? UiTheme.Green : UiTheme.TextDim;

    /// <summary>離線裝置的上次上線／離線時間；上次 IP 已在上面的裝置資訊列顯示。</summary>
    public bool HasLastInfo =>
        !Row.Client.Online &&
        (Row.Client.LastOnline > 0 || Row.Client.LastOffline > 0);

    public string LastInfoText
    {
        get
        {
            if (!HasLastInfo) return "";
            var parts = new List<string>();
            if (Row.Client.LastOnline > 0) parts.Add("上次上線 " + When(Row.Client.LastOnline));
            if (Row.Client.LastOffline > 0) parts.Add("上次離線 " + When(Row.Client.LastOffline));
            return string.Join(" · ", parts);
        }
    }

    /// <summary>
    /// 裝置在 DHCP（option 60／55）自報的識別字串。這是少數不能被使用者隨意改的線索，
    /// 沒有資料時要說清楚是「還沒送」而不是「不知道」。
    /// </summary>
    public string DhcpFingerprintText
    {
        get
        {
            var c = Row.Client;
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(c.DhcpVendor)) parts.Add(c.DhcpVendor);
            if (!string.IsNullOrWhiteSpace(c.DhcpOptions)) parts.Add("option 55：" + c.DhcpOptions);
            if (parts.Count > 0) return string.Join(" · ", parts);
            return c.Online
                ? "這台裝置重新連線時沿用了原本的 IP，沒有重新要租約。DHCP 識別只在裝置真的續租時才會送" +
                  "（租約 12 小時，大約 6 小時後續租）；在裝置上按「續租」或等它自動續租，這裡就會出現。" +
                  (c.Wireless ? "" : "有線裝置則要拔插網路線或重新開機。")
                : "裝置離線中。下次它重新連上並取得 IP 時，這裡會顯示它自報的系統字串。";
        }
    }

    private static string When(long ms)
    {
        var local = DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime();
        var today = DateTime.Today;
        return local.Date == today
            ? "今天 " + local.ToString("HH:mm")
            : local.Date == today.AddDays(-1)
                ? "昨天 " + local.ToString("HH:mm")
                : local.ToString("MM/dd HH:mm");
    }

    public string StatusDetail
    {
        get
        {
            if (History is null) return "尚未記錄";
            if (History.Baseline)
                return History.Online ? "開始記錄時已上線" : "開始記錄時已離線";

            var elapsed = DateTimeOffset.Now.ToUnixTimeMilliseconds() - History.Since;
            return (History.Online ? "已上線 " : "已離線 ") + UiFormat.Duration(elapsed);
        }
    }

    public DeviceDetailWindow(ClientRowVm row, DevicePresence? history, RouterViewModel? vm = null)
    {
        _row = row;
        _row.PropertyChanged += Row_Changed;
        History = history;
        _vm = vm;
        _blocked = row.IsBlocked;
        HistoryRows = new ObservableCollection<HistoryRowVm>(
            (history?.Events ?? (IReadOnlyList<PresenceEvent>)Array.Empty<PresenceEvent>())
            .Select(e => new HistoryRowVm(e)));

        InitializeComponent();
        DataContext = this;
        SourceInitialized += (_, _) => WindowTheme.Apply(this);

        PowerButton.Foreground = _blocked ? UiTheme.Green : UiTheme.Red;

        // 資料列會就地更新（RouterViewModel 不再每 3 秒重建列物件），
        // 所以只要盯這一列就夠了，視窗內容會跟著輪詢即時變化。
        Closed += (_, _) => _row.PropertyChanged -= Row_Changed;

        if (_vm is not null)
        {
            _vm.Clients.CollectionChanged += Clients_Changed;
            Closed += (_, _) => _vm.Clients.CollectionChanged -= Clients_Changed;
        }

        if (ShowDhcpAction)
        {
            var reserved = _vm!.ReservedIpFor(Row.Client.Mac);
            IpBox.Text = reserved.Length > 0 ? reserved : Row.Client.Ip;
            ClearButton.Visibility = reserved.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        if (ShowRenameAction) NameBox.Text = Row.Client.Name;

        if (ShowLimitAction)
        {
            PrioBox.ItemsSource = new[]
            {
                new PriorityChoice(0, "最高（0）"),
                new PriorityChoice(1, "高（1）"),
                new PriorityChoice(2, "一般（2）"),
                new PriorityChoice(3, "最低（3）"),
            };
            PrioBox.DisplayMemberPath = nameof(PriorityChoice.Label);
            PrioBox.SelectedIndex = 2;
            _ = LoadLimitAsync();
        }

        if (ShowPauseAction)
        {
            PauseDayBox.ItemsSource = new[]
            {
                new DayChoice("Mon Tue Wed Thu Fri Sat Sun", "每天"),
                new DayChoice("Mon Tue Wed Thu Fri", "平日"),
                new DayChoice("Sat Sun", "週末"),
                new DayChoice("Mon", "週一"),
                new DayChoice("Tue", "週二"),
                new DayChoice("Wed", "週三"),
                new DayChoice("Thu", "週四"),
                new DayChoice("Fri", "週五"),
                new DayChoice("Sat", "週六"),
                new DayChoice("Sun", "週日"),
            };
            PauseDayBox.DisplayMemberPath = nameof(DayChoice.Label);
            PauseDayBox.SelectedIndex = 0;
            PauseStartBox.Text = "22:00";
            PauseStopBox.Text = "07:00";
            _ = LoadPauseAsync();
        }
    }

    /// <summary>下拉選單用的列舉包裝。</summary>
    public sealed record PriorityChoice(int Value, string Label)
    {
        public override string ToString() => Label;
    }

    public sealed record DayChoice(string Weekdays, string Label)
    {
        public override string ToString() => Label;
    }

    private async Task LoadLimitAsync()
    {
        if (_vm is null) return;
        try
        {
            var limits = await _vm.LoadDeviceLimitsAsync();
            var mine = limits.FirstOrDefault(l =>
                string.Equals(l.Mac, Row.Client.Mac, StringComparison.OrdinalIgnoreCase));
            if (mine is null)
            {
                DownBox.Text = "0";
                UpBox.Text = "0";
                PrioBox.SelectedIndex = 2;
                ClearLimitButton.Visibility = Visibility.Collapsed;
                return;
            }

            DownBox.Text = (mine.DownloadKbps / 1000.0).ToString("0.###");
            UpBox.Text = (mine.UploadKbps / 1000.0).ToString("0.###");
            PrioBox.SelectedIndex = Math.Clamp(mine.Priority, 0, 3);
            ClearLimitButton.Visibility = mine.Limited || mine.Priority < 3
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
        catch
        {
            // 讀不到就維持預設，不影響其他功能。
        }
    }

    private async Task LoadPauseAsync()
    {
        if (_vm is null) return;
        try
        {
            var rules = await _vm.LoadPauseRulesAsync();
            var mine = rules.FirstOrDefault(r =>
                string.Equals(r.Mac, Row.Client.Mac, StringComparison.OrdinalIgnoreCase));
            ClearPauseButton.Visibility = mine is not null ? Visibility.Visible : Visibility.Collapsed;
            if (mine is null) return;

            PauseStartBox.Text = mine.StartTime;
            PauseStopBox.Text = mine.StopTime;
            var index = PauseDayBox.ItemsSource is IEnumerable<DayChoice> list
                ? list.ToList().FindIndex(d => d.Weekdays == mine.Weekdays)
                : -1;
            if (index >= 0) PauseDayBox.SelectedIndex = index;
            ShowPause("目前排程：" + mine.WindowText + "（" + DayLabel(mine.Weekdays) + "）", UiTheme.Cyan);
        }
        catch
        {
        }
    }

    private static string DayLabel(string weekdays) =>
        weekdays switch
        {
            "Mon Tue Wed Thu Fri Sat Sun" => "每天",
            "Mon Tue Wed Thu Fri" => "平日",
            "Sat Sun" => "週末",
            "Mon" => "週一",
            "Tue" => "週二",
            "Wed" => "週三",
            "Thu" => "週四",
            "Fri" => "週五",
            "Sat" => "週六",
            "Sun" => "週日",
            _ => weekdays,
        };

    private async void Rename_Click(object sender, RoutedEventArgs e) => await SaveNameAsync(NameBox.Text.Trim());

    private async void ClearName_Click(object sender, RoutedEventArgs e) => await SaveNameAsync("");

    private async Task SaveNameAsync(string name)
    {
        if (_vm is null) return;

        if (name.Length > 32)
        {
            ShowRename("名稱最多 32 個字元。", UiTheme.Red);
            return;
        }

        RenameButton.IsEnabled = false;
        ClearNameButton.IsEnabled = false;
        ShowRename("正在儲存…", UiTheme.TextDim);
        try
        {
            var error = await _vm.RenameClientAsync(Row.Client.Mac, name);
            if (error is null)
            {
                NameBox.Text = name;
                ShowRename(name.Length > 0 ? "已儲存名稱「" + name + "」。" : "已清除自訂名稱。", UiTheme.Green);
            }
            else
            {
                ShowRename(error, UiTheme.Red);
            }
        }
        finally
        {
            RenameButton.IsEnabled = true;
            ClearNameButton.IsEnabled = true;
        }
    }

    private void ShowRename(string text, Brush brush)
    {
        RenameStatus.Text = text;
        RenameStatus.Foreground = brush;
        RenameStatus.Visibility = Visibility.Visible;
    }

    private async void Reserve_Click(object sender, RoutedEventArgs e)
    {
        if (_vm is null) return;

        var ip = IpBox.Text.Trim();
        if (!System.Net.IPAddress.TryParse(ip, out var parsed) ||
            parsed.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
        {
            ShowReserve("請輸入正確的 IPv4 位址，例如 192.168.1.50。", UiTheme.Red);
            return;
        }

        ReserveButton.IsEnabled = false;
        ShowReserve("正在套用…", UiTheme.TextDim);
        try
        {
            var error = await _vm.SetReservedIpAsync(Row.Client.Mac, ip, Row.DisplayName);
            if (error is null)
            {
                ClearButton.Visibility = Visibility.Visible;
                ShowReserve("已固定為 " + ip + "。", UiTheme.Green);
            }
            else
            {
                ShowReserve(error, UiTheme.Red);
            }
        }
        finally
        {
            ReserveButton.IsEnabled = true;
        }
    }

    private async void Clear_Click(object sender, RoutedEventArgs e)
    {
        if (_vm is null) return;

        ClearButton.IsEnabled = false;
        ShowReserve("正在取消…", UiTheme.TextDim);
        try
        {
            var error = await _vm.ClearReservedIpAsync(Row.Client.Mac, Row.DisplayName);
            if (error is null)
            {
                ClearButton.Visibility = Visibility.Collapsed;
                IpBox.Text = Row.Client.Ip;
                ShowReserve("已取消固定 IP。", UiTheme.Green);
            }
            else
            {
                ShowReserve(error, UiTheme.Red);
            }
        }
        finally
        {
            ClearButton.IsEnabled = true;
        }
    }

    private void ShowReserve(string text, System.Windows.Media.Brush brush)
    {
        ReserveStatus.Text = text;
        ReserveStatus.Foreground = brush;
        ReserveStatus.Visibility = Visibility.Visible;
    }

    /// <summary>背景刷新換掉資料列時，讓視窗跟著最新的封鎖狀態走。</summary>
    private void Clients_Changed(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_vm is null) return;

        var fresh = _vm.Clients.FirstOrDefault(c =>
            string.Equals(c.Client.Mac, Row.Client.Mac, StringComparison.OrdinalIgnoreCase));
        if (fresh is null) return;

        // 裝置曾整個從清單消失又回來，資料列會是新物件；換過去才會繼續更新。
        if (!ReferenceEquals(fresh, Row)) Row = fresh;
        SetBlocked(fresh.IsBlocked);
    }

    /// <summary>
    /// 這一列的資料變了（例如每 3 秒的速率輪詢、裝置上／離線）。
    /// Row.* 的繫結會自己更新；這裡通知的是視窗自己算出來的屬性。
    /// </summary>
    private void Row_Changed(object? sender, PropertyChangedEventArgs e)
    {
        // 封鎖狀態是視窗自己的欄位（按下按鈕後要立刻生效），只在沒有本機變更時跟隨資料列。
        if (e.PropertyName is "" or nameof(ClientRowVm.IsBlocked)) SetBlocked(Row.IsBlocked);

        foreach (var name in WindowComputed)
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>直接或間接依賴 Row 的屬性；資料列一變就要重新通知。</summary>
    private static readonly string[] WindowComputed =
    {
        nameof(NetNote), nameof(HasNetNote), nameof(StatusText), nameof(StatusBrush),
        nameof(HasLastInfo), nameof(LastInfoText), nameof(StatusDetail),
        nameof(DhcpFingerprintText),
        nameof(ShowWakeAction), nameof(ShowReconnectAction),
        nameof(ShowPowerAction), nameof(ShowRenameAction),
        nameof(ShowLimitAction), nameof(ShowPauseAction),
    };

    private void SetBlocked(bool blocked)
    {
        if (_blocked == blocked) return;

        _blocked = blocked;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBlocked)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PowerActionText)));
        PowerButton.Foreground = _blocked ? UiTheme.Green : UiTheme.Red;
    }

    private async void Power_Click(object sender, RoutedEventArgs e)
    {
        if (_vm is null) return;

        var blocking = !_blocked;
        if (blocking && !AppDialog.Confirm(this, "暫停上網",
                "暫停「" + Row.DisplayName + "」的上網？" + Environment.NewLine +
                "裝置會保持 Wi-Fi 連線，但無法連到外網。",
                "暫停上網"))
        {
            return;
        }

        PowerButton.IsEnabled = false;
        PowerStatus.Foreground = UiTheme.TextDim;
        PowerStatus.Text = "正在套用…";
        try
        {
            var error = await _vm.SetBlockedAsync(Row.Client.Mac, blocking, Row.DisplayName);
            if (error is null)
            {
                SetBlocked(blocking);
                PowerStatus.Text = blocking ? "已暫停上網。" : "已恢復上網。";
                PowerStatus.Foreground = UiTheme.Green;
            }
            else
            {
                PowerStatus.Text = error;
                PowerStatus.Foreground = UiTheme.Red;
            }
        }
        finally
        {
            PowerButton.IsEnabled = true;
        }
    }


    // ---------------- 速度限制 ----------------

    private async void Limit_Click(object sender, RoutedEventArgs e)
    {
        if (_vm is null) return;

        if (!double.TryParse(DownBox.Text.Trim(), out var down) || down < 0 || down > 1000)
        {
            ShowLimit("下載上限請填 0～1000（Mbps），0 表示不限速。", UiTheme.Red);
            return;
        }

        if (!double.TryParse(UpBox.Text.Trim(), out var up) || up < 0 || up > 1000)
        {
            ShowLimit("上傳上限請填 0～1000（Mbps），0 表示不限速。", UiTheme.Red);
            return;
        }

        var priority = PrioBox.SelectedItem is PriorityChoice choice ? choice.Value : 2;
        var limit = new DeviceLimit(
            Row.Client.Mac,
            Row.DisplayName,
            (int)Math.Round(down * 1000),
            (int)Math.Round(up * 1000),
            priority);

        LimitButton.IsEnabled = false;
        ClearLimitButton.IsEnabled = false;
        ShowLimit("正在套用…", UiTheme.TextDim);
        try
        {
            var error = await _vm.SetDeviceLimitAsync(limit);
            if (error is null)
            {
                ClearLimitButton.Visibility = limit.Limited || priority < 3
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                ShowLimit(limit.Limited
                    ? "已限制下載 " + down.ToString("0.###") + " Mbps、上傳 " + up.ToString("0.###") + " Mbps。"
                    : "已更新優先權。", UiTheme.Green);
            }
            else
            {
                ShowLimit(error, UiTheme.Red);
            }
        }
        catch (Exception ex)
        {
            ShowLimit("套用失敗：" + ex.Message, UiTheme.Red);
        }
        finally
        {
            LimitButton.IsEnabled = true;
            ClearLimitButton.IsEnabled = true;
        }
    }

    private async void ClearLimit_Click(object sender, RoutedEventArgs e)
    {
        if (_vm is null) return;

        LimitButton.IsEnabled = false;
        ClearLimitButton.IsEnabled = false;
        ShowLimit("正在移除…", UiTheme.TextDim);
        try
        {
            var error = await _vm.SetDeviceLimitAsync(
                new DeviceLimit(Row.Client.Mac, Row.DisplayName, 0, 0, 3));
            if (error is null)
            {
                DownBox.Text = "0";
                UpBox.Text = "0";
                PrioBox.SelectedIndex = 3;
                ClearLimitButton.Visibility = Visibility.Collapsed;
                ShowLimit("已移除這台裝置的限制。", UiTheme.Green);
            }
            else
            {
                ShowLimit(error, UiTheme.Red);
            }
        }
        finally
        {
            LimitButton.IsEnabled = true;
            ClearLimitButton.IsEnabled = true;
        }
    }

    private void ShowLimit(string text, Brush brush)
    {
        LimitStatus.Text = text;
        LimitStatus.Foreground = brush;
        LimitStatus.Visibility = Visibility.Visible;
    }

    // ---------------- 限時暫停 ----------------

    /// <summary>「N 分鐘後暫停」：從現在起 N 分鐘開始，持續 2 小時後自動恢復。</summary>
    private async void QuickPause_Click(object sender, RoutedEventArgs e)
    {
        if (_vm is null) return;
        if (sender is not Button { Tag: string tag } || !int.TryParse(tag, out var minutes)) return;

        var stopAt = DateTime.Now.AddMinutes(minutes);
        var span = minutes >= 60 ? (minutes / 60) + " 小時" : minutes + " 分鐘";

        if (!AppDialog.Confirm(this, "限時暫停上網",
                "立刻暫停「" + Row.DisplayName + "」的上網 " + span +
                "，並在 " + stopAt.ToString("HH:mm") + " 自動恢復。要套用嗎？", "暫停"))
        {
            return;
        }

        PauseButton.IsEnabled = false;
        ShowPause("正在套用…", UiTheme.TextDim);
        try
        {
            var error = await _vm.SetPauseOnceAsync(Row.Client.Mac, Row.DisplayName, minutes);
            if (error is null)
            {
                ShowPause("已暫停，將在 " + stopAt.ToString("HH:mm") + " 自動恢復。", UiTheme.Green);
                await LoadPauseAsync();
            }
            else
            {
                ShowPause(error, UiTheme.Red);
            }
        }
        catch (Exception ex)
        {
            ShowPause("設定失敗：" + ex.Message, UiTheme.Red);
        }
        finally
        {
            PauseButton.IsEnabled = true;
        }
    }

    private async void Pause_Click(object sender, RoutedEventArgs e)
    {
        if (_vm is null) return;

        var start = PauseStartBox.Text.Trim();
        var stop = PauseStopBox.Text.Trim();
        var weekdays = PauseDayBox.SelectedItem is DayChoice day
            ? day.Weekdays
            : "Mon Tue Wed Thu Fri Sat Sun";

        var rule = new PauseRule(Row.Client.Mac, Row.DisplayName, start, stop, weekdays, true);

        PauseButton.IsEnabled = false;
        ShowPause("正在套用…", UiTheme.TextDim);
        try
        {
            var error = await _vm.SetPauseRuleAsync(rule);
            if (error is null)
            {
                ClearPauseButton.Visibility = Visibility.Visible;
                ShowPause("已排程：" + start + " – " + stop + "（" + DayLabel(weekdays) + "）。", UiTheme.Green);
            }
            else
            {
                ShowPause(error, UiTheme.Red);
            }
        }
        finally
        {
            PauseButton.IsEnabled = true;
        }
    }

    private async void ClearPause_Click(object sender, RoutedEventArgs e)
    {
        if (_vm is null) return;

        PauseButton.IsEnabled = false;
        ClearPauseButton.IsEnabled = false;
        ShowPause("正在取消…", UiTheme.TextDim);
        try
        {
            var error = await _vm.ClearPauseRuleAsync(Row.Client.Mac);
            if (error is null)
            {
                ClearPauseButton.Visibility = Visibility.Collapsed;
                ShowPause("已取消排程，這台裝置恢復正常上網。", UiTheme.Green);
            }
            else
            {
                ShowPause(error, UiTheme.Red);
            }
        }
        finally
        {
            PauseButton.IsEnabled = true;
            ClearPauseButton.IsEnabled = true;
        }
    }

    private void ShowPause(string text, Brush brush)
    {
        PauseStatus.Text = text;
        PauseStatus.Foreground = brush;
        PauseStatus.Visibility = Visibility.Visible;
    }

    private async void Wake_Click(object sender, RoutedEventArgs e)
    {
        if (_vm is null) return;

        WakeButton.IsEnabled = false;
        try
        {
            ShowWake("正在送出魔術封包…", UiTheme.TextDim);
            var error = await _vm.WakeAsync(Row.Client.Mac, Row.Client.Ip);
            if (error is null)
                ShowWake("已送出魔術封包。裝置通常會在 10～30 秒內開機，重新整理後就會看到它上線。",
                    UiTheme.Green);
            else
                ShowWake(error, UiTheme.Red);
        }
        finally
        {
            WakeButton.IsEnabled = true;
        }
    }

    private void ShowWake(string text, Brush brush)
    {
        WakeStatus.Text = text;
        WakeStatus.Foreground = brush;
    }

    private async void Reconnect_Click(object sender, RoutedEventArgs e)
    {
        if (_vm is null) return;

        ReconnectButton.IsEnabled = false;
        try
        {
            ShowReconnect("正在通知裝置斷線…", UiTheme.TextDim);
            var error = await _vm.ReconnectAsync(Row.Client.Mac, Row.Client.BestName);
            if (error is null)
                ShowReconnect("已送出斷線指令。裝置通常幾秒內連回，手機休眠時可能要幾分鐘；" +
                              "畫面每 30 秒自動更新。若重連時換了隨機 MAC，會以同一個名稱顯示在新的一列。",
                    UiTheme.Green);
            else
                ShowReconnect(error, UiTheme.Red);
        }
        finally
        {
            ReconnectButton.IsEnabled = true;
        }
    }

    private void ShowReconnect(string text, Brush brush)
    {
        ReconnectStatus.Text = text;
        ReconnectStatus.Foreground = brush;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        if (FindAncestor<Button>(e.OriginalSource as DependencyObject) is not null) return;
        try { DragMove(); } catch { /* 視窗正在關閉 */ }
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
