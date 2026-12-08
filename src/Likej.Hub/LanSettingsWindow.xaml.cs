using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Likej.Hub.Core.Models;
using Likej.Hub.ViewModels;

namespace Likej.Hub;

public partial class LanSettingsWindow : Window
{
    private readonly RouterViewModel _vm;
    private LanSettings? _current;

    public LanSettingsWindow(RouterViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        ApplyButton.IsEnabled = false;
        SetStatus("正在讀取…", UiTheme.TextDim);
        try
        {
            _current = await _vm.LoadLanSettingsAsync();
            if (_current is null)
            {
                SetStatus("這台路由器不支援由程式修改區域網路設定。", UiTheme.Red);
                return;
            }

            IpBox.Text = _current.Ip;
            MaskBox.Text = _current.Mask;
            DhcpCheck.IsChecked = _current.DhcpEnabled;
            StartBox.Text = _current.DhcpStart.ToString();
            LimitBox.Text = _current.DhcpLimit.ToString();
            LeaseBox.Text = _current.LeaseTime;
            UpdateEnabled();
            UpdateHint();
            ApplyButton.IsEnabled = true;
            SetStatus("", UiTheme.TextDim);
        }
        catch (Exception ex)
        {
            SetStatus("讀取失敗：" + ex.Message, UiTheme.Red);
        }
    }

    private void Dhcp_Changed(object sender, RoutedEventArgs e) => UpdateEnabled();

    private void UpdateEnabled()
    {
        var on = DhcpCheck.IsChecked == true;
        StartBox.IsEnabled = on;
        LimitBox.IsEnabled = on;
        LeaseBox.IsEnabled = on;
    }

    private void UpdateHint()
    {
        if (!IPAddress.TryParse(IpBox.Text.Trim(), out var ip)) return;
        var parts = ip.ToString().Split('.');
        if (parts.Length != 4 || !int.TryParse(parts[3], out var last)) return;

        var start = int.TryParse(StartBox.Text.Trim(), out var s) ? s : 0;
        var limit = int.TryParse(LimitBox.Text.Trim(), out var l) ? l : 0;
        if (start > 0 && limit > 0)
        {
            var prefix = parts[0] + "." + parts[1] + "." + parts[2] + ".";
            RangeHint.Text = "發放範圍：" + prefix + start + " ～ " + prefix + (start + limit - 1);
        }

        LanWarning.Visibility = _current is not null && !string.Equals(ip.ToString(), _current.Ip, StringComparison.Ordinal)
            ? Visibility.Visible
            : Visibility.Collapsed;

        if (last >= start && start > 0 && limit > 0 && last < start + limit)
            RangeHint.Text += "（路由器位址在發放範圍內，建議避開）";
    }

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (_current is null) return;

        var ipText = IpBox.Text.Trim();
        var maskText = MaskBox.Text.Trim();
        if (!IPAddress.TryParse(ipText, out _))
        {
            SetStatus("路由器 IP 格式不正確。", UiTheme.Red);
            return;
        }

        if (!IPAddress.TryParse(maskText, out _))
        {
            SetStatus("子網路遮罩格式不正確。", UiTheme.Red);
            return;
        }

        if (!int.TryParse(StartBox.Text.Trim(), out var start) || start < 1 || start > 254)
        {
            SetStatus("起始位址需介於 1～254。", UiTheme.Red);
            return;
        }

        if (!int.TryParse(LimitBox.Text.Trim(), out var limit) || limit < 1 || limit > 254)
        {
            SetStatus("發放數量需介於 1～254。", UiTheme.Red);
            return;
        }

        var lease = LeaseBox.Text.Trim();
        if (lease.Length == 0) lease = "12h";

        var wanted = new LanSettings(ipText, maskText, DhcpCheck.IsChecked == true, start, limit, lease);
        if (wanted == _current)
        {
            SetStatus("沒有變更。", UiTheme.TextDim);
            return;
        }

        var message = string.Equals(wanted.Ip, _current.Ip, StringComparison.Ordinal)
            ? "DHCP 設定會立即套用，裝置會重新取得 IP。要繼續嗎？"
            : "路由器位址會從 " + _current.Ip + " 改為 " + wanted.Ip +
              "。套用後這個程式會失去連線，需要改用新位址重新整理。要繼續嗎？";

        if (!AppDialog.Confirm(this, "套用區域網路設定", message, "套用")) return;

        ApplyButton.IsEnabled = false;
        try
        {
            SetStatus("正在套用…", UiTheme.Amber);
            var error = await _vm.ApplyLanSettingsAsync(wanted);
            if (error is not null)
            {
                SetStatus(error, UiTheme.Red);
                ApplyButton.IsEnabled = true;
                return;
            }

            await _vm.RefreshAsync();
            await LoadAsync();
            SetStatus("設定已套用。", UiTheme.Green);
        }
        catch (Exception ex)
        {
            SetStatus("套用失敗：" + ex.Message, UiTheme.Red);
            ApplyButton.IsEnabled = true;
        }
    }

    private void SetStatus(string text, Brush brush)
    {
        StatusText.Text = text;
        StatusText.Foreground = brush;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        if (FindAncestor<Button>(e.OriginalSource as DependencyObject) is not null) return;
        try { DragMove(); } catch { }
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
