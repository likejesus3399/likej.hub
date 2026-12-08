using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Likej.Hub.Core;
using Likej.Hub.Core.Models;
using Likej.Hub.Core.Net;
using Likej.Hub.Core.Routers;

namespace Likej.Hub;

public partial class SettingsWindow : Window
{
    private string _providerId;
    private readonly string _id;
    private readonly AppSettings _settings;

    public RouterConfig? Result { get; private set; }
    public AppSettings? SettingsResult { get; private set; }
    public bool DeleteRequested { get; private set; }

    public SettingsWindow(RouterConfig config, AppSettings? settings = null, bool canDelete = false)
    {
        InitializeComponent();
        _settings = settings ?? App.Settings;
        _id = config.Id;
        NameBox.Text = config.Name;
        SourceBox.Text = config.SyslogSource;
        DeleteButton.Visibility = canDelete ? Visibility.Visible : Visibility.Collapsed;
        NotifyNewDeviceBox.IsChecked = _settings.NotifyNewDevice;
        NotifyOfflineBox.IsChecked = _settings.NotifyDeviceOffline;
        NotifyLinkBox.IsChecked = _settings.NotifyLinkEvents;
        TrayBox.IsChecked = _settings.CloseToTray;
        AutostartBox.IsChecked = _settings.StartWithWindows;
        AutoRecordBox.IsChecked = _settings.AutoRecordNetworkLog;
        _providerId = config.Provider;
        ProviderBox.ItemsSource = RouterProviders.All;
        ProviderBox.SelectedItem = RouterProviders.Find(config.Provider);
        UpdateProviderText();
        UrlBox.Text = config.Url;
        UserBox.Text = config.User;
        PassBox.Password = config.Password;
        SourceInitialized += (_, _) => WindowTheme.Apply(this);
        Loaded += async (_, _) =>
        {
            UrlBox.Focus();
            await LoadRouterSyslogAsync();
        };
    }

    private async void Test_Click(object sender, RoutedEventArgs e)
    {
        if (!TryRead(out var config)) return;

        TestButton.IsEnabled = false;
        SaveButton.IsEnabled = false;
        SetStatus("測試連線中…", UiTheme.TextDim);
        try
        {
            var snapshot = await RouterProviders.Resolve(config).LoadAsync(config);
            var info = snapshot.Info;
            SetStatus("連線成功 · " + info.Clients.Count(c => c.Online) + " 台裝置上線", UiTheme.Green);
        }
        catch (Exception ex)
        {
            SetStatus("連線失敗：" + ex.Message, UiTheme.Red);
        }
        finally
        {
            TestButton.IsEnabled = true;
            SaveButton.IsEnabled = true;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!TryRead(out var config)) return;
        Result = config;
        SettingsResult = new AppSettings
        {
            NotifyNewDevice = NotifyNewDeviceBox.IsChecked == true,
            NotifyDeviceOffline = NotifyOfflineBox.IsChecked == true,
            NotifyLinkEvents = NotifyLinkBox.IsChecked == true,
            CloseToTray = TrayBox.IsChecked == true,
            StartWithWindows = AutostartBox.IsChecked == true,
            AutoRecordNetworkLog = AutoRecordBox.IsChecked == true,
            LinkPingSeconds = _settings.LinkPingSeconds,
            CameraHost = _settings.CameraHost,
            CameraUser = _settings.CameraUser,
            CameraPassword = _settings.CameraPassword,
            CameraAutoRefresh = _settings.CameraAutoRefresh,
            CameraTopmost = _settings.CameraTopmost,
            Cameras = _settings.Cameras,
            SelectedCameraId = _settings.SelectedCameraId,
        };
        DialogResult = true;
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        DeleteRequested = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private bool TryRead(out RouterConfig config)
    {
        config = new RouterConfig();

        var url = UrlBox.Text.Trim();
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            SetStatus("網址需以 http:// 或 https:// 開頭。", UiTheme.Red);
            UrlBox.Focus();
            return false;
        }

        var user = UserBox.Text.Trim();
        if (user.Length == 0)
        {
            SetStatus("請輸入帳號。", UiTheme.Red);
            UserBox.Focus();
            return false;
        }

        if (PassBox.Password.Length == 0)
        {
            SetStatus("請輸入密碼。", UiTheme.Red);
            PassBox.Focus();
            return false;
        }

        var source = SourceBox.Text.Trim();
        if (source.Length > 0 && !System.Net.IPAddress.TryParse(source, out _))
        {
            SetStatus("Syslog 來源 IP 格式不正確。", UiTheme.Red);
            SourceBox.Focus();
            return false;
        }

        config = new RouterConfig
        {
            Id = _id,
            Name = NameBox.Text.Trim(),
            SyslogSource = source,
            Provider = (ProviderBox.SelectedItem as IRouterProvider)?.Id ?? _providerId,
            Url = url,
            User = user,
            Password = PassBox.Password,
        };
        return true;
    }

    private void Provider_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        UpdateProviderText();

    private void UpdateProviderText()
    {
        var provider = ProviderBox.SelectedItem as IRouterProvider ?? RouterProviders.Default;
        _providerId = provider.Id;

        var features = FeatureText(provider.Features);
        if (RouterProviders.All.Count <= 1)
        {
            ProviderFeatureText.Text = features + "（目前只支援這一種路由器）";
            return;
        }

        ProviderFeatureText.Text = features;
    }

    private RouterConfig Snapshot() => new()
    {
        Id = _id,
        Name = NameBox.Text.Trim(),
        SyslogSource = SourceBox.Text.Trim(),
        Provider = (ProviderBox.SelectedItem as IRouterProvider)?.Id ?? _providerId,
        Url = UrlBox.Text.Trim(),
        User = UserBox.Text.Trim(),
        Password = PassBox.Password,
    };

    private async Task LoadRouterSyslogAsync()
    {
        if (PassBox.Password.Length == 0)
        {
            SyslogStatusText.Text = "填好連線設定並儲存後，就能讀取路由器目前的導向位址。";
            return;
        }

        SyslogStatusText.Text = "讀取路由器目前的 syslog 設定…";
        try
        {
            var config = Snapshot();
            var settings = await RouterProviders.Resolve(config).LoadSyslogAsync(config);
            if (!settings.Enabled)
            {
                SyslogStatusText.Text = "路由器目前沒有開啟 syslog。按「套用」會一併開啟。";
                return;
            }

            RouterSyslogBox.Text = settings.Ip;
            SyslogStatusText.Text = settings.Ip.Length > 0
                ? "路由器目前導向 " + settings.Ip + "（UDP 514）。"
                : "路由器已開啟 syslog，但沒有設定導向位址。";
        }
        catch (Exception ex)
        {
            SyslogStatusText.Text = "讀取失敗：" + ex.Message;
        }
    }

    private void SyslogLocal_Click(object sender, RoutedEventArgs e)
    {
        var ip = LocalIpFor(UrlBox.Text.Trim());
        if (ip.Length == 0)
        {
            SyslogStatusText.Text = "找不到這台電腦的區網 IPv4 位址，請手動輸入。";
            return;
        }

        RouterSyslogBox.Text = ip;
        SyslogStatusText.Text = "已帶入本機位址 " + ip + "，按「套用」寫入路由器。";
    }

    private async void SyslogApply_Click(object sender, RoutedEventArgs e)
    {
        var ip = RouterSyslogBox.Text.Trim();
        if (!IPAddress.TryParse(ip, out var parsed) || parsed.AddressFamily != AddressFamily.InterNetwork)
        {
            SyslogStatusText.Text = "請輸入正確的 IPv4 位址。";
            return;
        }

        SyslogApplyButton.IsEnabled = false;
        SyslogLocalButton.IsEnabled = false;
        SyslogStatusText.Text = "正在寫入路由器…";
        try
        {
            var error = await RouterProviders.Resolve(Snapshot()).SetSyslogAsync(Snapshot(), ip);
            if (error is null)
            {
                SyslogStatusText.Text = "已設定：路由器會把 syslog 送到 " + ip + "（UDP 514）。";
                return;
            }

            SyslogStatusText.Text = error;
        }
        catch (Exception ex)
        {
            SyslogStatusText.Text = "設定失敗：" + ex.Message;
        }
        finally
        {
            SyslogApplyButton.IsEnabled = true;
            SyslogLocalButton.IsEnabled = true;
        }
    }

    private static string LocalIpFor(string url) => SyslogHub.LocalIpFor(url);

    private static string FeatureText(RouterFeature features)
    {
        var parts = new List<string>();
        if (features.HasFlag(RouterFeature.Wan)) parts.Add("WAN");
        if (features.HasFlag(RouterFeature.Traffic)) parts.Add("流量");
        if (features.HasFlag(RouterFeature.Clients)) parts.Add("裝置");
        if (features.HasFlag(RouterFeature.MacFilters)) parts.Add("過濾");
        if (features.HasFlag(RouterFeature.Restart)) parts.Add("重新啟動");
        return string.Join(" · ", parts);
    }

    private void SetStatus(string text, Brush brush)
    {
        StatusText.Text = text;
        StatusText.Foreground = brush;
    }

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
