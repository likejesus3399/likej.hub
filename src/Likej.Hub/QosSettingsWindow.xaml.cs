using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Likej.Hub.Core.Models;
using Likej.Hub.ViewModels;

namespace Likej.Hub;

public partial class QosSettingsWindow : Window
{
    private const double MinBandwidthMbps = 0.1;
    private readonly RouterViewModel _vm;
    private QosSettings _current = QosSettings.Off;

    public QosSettingsWindow(RouterViewModel vm)
    {
        InitializeComponent();
        _vm = vm;

        var choices = new[]
        {
            new PriorityChoice(0, "最高（0）"),
            new PriorityChoice(1, "高（1）"),
            new PriorityChoice(2, "一般（2）"),
            new PriorityChoice(3, "最低（3）"),
        };
        WifiPrioBox.ItemsSource = choices;
        LanPrioBox.ItemsSource = choices;
        WifiPrioBox.DisplayMemberPath = nameof(PriorityChoice.Label);
        LanPrioBox.DisplayMemberPath = nameof(PriorityChoice.Label);
        WifiPrioBox.SelectedIndex = 1;
        LanPrioBox.SelectedIndex = 2;

        Loaded += async (_, _) => await LoadAsync();
    }

    public sealed record PriorityChoice(int Value, string Label)
    {
        public override string ToString() => Label;
    }

    private async Task LoadAsync()
    {
        ApplyButton.IsEnabled = false;
        SetStatus("正在讀取…", UiTheme.TextDim);
        try
        {
            var settings = await _vm.LoadQosSettingsAsync();
            if (settings is null)
            {
                SetStatus("這台路由器不支援流量整形。", UiTheme.Red);
                return;
            }

            _current = settings;
            EnabledCheck.IsChecked = settings.Enabled;
            DownBox.Text = settings.DownKbps > 0 ? (settings.DownKbps / 1000.0).ToString("0.###") : "";
            UpBox.Text = settings.UpKbps > 0 ? (settings.UpKbps / 1000.0).ToString("0.###") : "";
            WifiPrioBox.SelectedIndex = Math.Clamp(settings.WifiPriority, 0, 3);
            LanPrioBox.SelectedIndex = Math.Clamp(settings.LanPriority, 0, 3);

            var limits = await _vm.LoadDeviceLimitsAsync();
            var limited = limits.Count(l => l.Limited);
            LimitHint.Text = limited == 0
                ? "目前沒有裝置設定個別限速。個別裝置限速與優先權要在啟用上方流量整形並設定線路總頻寬後才會生效。"
                : "目前有 " + limited + " 台裝置設定個別限速（優先於這裡的分類；需啟用流量整形與線路總頻寬才會生效）。";
            UpdateEnabled();
            ApplyButton.IsEnabled = true;
            SetStatus("", UiTheme.TextDim);
        }
        catch (Exception ex)
        {
            SetStatus("讀取失敗：" + ex.Message, UiTheme.Red);
        }
    }

    private void Enabled_Changed(object sender, RoutedEventArgs e) => UpdateEnabled();

    private void UpdateEnabled()
    {
        var on = EnabledCheck.IsChecked == true;
        DownBox.IsEnabled = on;
        UpBox.IsEnabled = on;
        WifiPrioBox.IsEnabled = on;
        LanPrioBox.IsEnabled = on;
    }

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        var on = EnabledCheck.IsChecked == true;
        var down = 0;
        var up = 0;

        if (on)
        {
            if (!double.TryParse(DownBox.Text.Trim(), out var downMbps) ||
                downMbps < MinBandwidthMbps || downMbps > 10000)
            {
                SetStatus("下載總頻寬請填 0.1～10000（Mbps）。", UiTheme.Red);
                return;
            }

            if (!double.TryParse(UpBox.Text.Trim(), out var upMbps) ||
                upMbps < MinBandwidthMbps || upMbps > 10000)
            {
                SetStatus("上傳總頻寬請填 0.1～10000（Mbps）。", UiTheme.Red);
                return;
            }

            down = (int)Math.Round(downMbps * 1000);
            up = (int)Math.Round(upMbps * 1000);
        }

        var wifi = WifiPrioBox.SelectedItem is PriorityChoice w ? w.Value : 1;
        var lan = LanPrioBox.SelectedItem is PriorityChoice l ? l.Value : 2;
        var wanted = new QosSettings(on, up, down, wifi, lan);

        if (wanted == _current)
        {
            SetStatus("沒有變更。", UiTheme.TextDim);
            return;
        }

        var message = on
            ? "啟用流量整形：" + (down / 1000.0).ToString("0.##") + " / " + (up / 1000.0).ToString("0.##") +
              " Mbps，Wi-Fi 優先權 " + wifi + "、有線優先權 " + lan + "。" + Environment.NewLine +
              "套用時網路會短暫停頓。要繼續嗎？"
            : "關閉流量整形？所有速度限制會一併解除。";

        if (!AppDialog.Confirm(this, "套用網路品質設定", message, "套用")) return;

        ApplyButton.IsEnabled = false;
        try
        {
            SetStatus("正在套用…", UiTheme.Amber);
            var error = await _vm.ApplyQosSettingsAsync(wanted);
            if (error is not null)
            {
                SetStatus(error, UiTheme.Red);
                ApplyButton.IsEnabled = true;
                return;
            }

            _current = wanted;
            SetStatus(on ? "已套用流量整形設定。" : "已關閉流量整形。", UiTheme.Green);
        }
        catch (Exception ex)
        {
            SetStatus("套用失敗：" + ex.Message, UiTheme.Red);
        }
        finally
        {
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
