using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Likej.Hub.Core.Models;
using Likej.Hub.Core.Net;
using Likej.Hub.ViewModels;

namespace Likej.Hub;

public partial class WifiSettingsWindow : Window
{
    private static readonly string[] HtModes =
        { "自動", "HT20", "HT40", "HE20", "HE40", "HE80", "HE160", "VHT20", "VHT40", "VHT80" };

    private static readonly string[] Powers =
        { "自動", "6 dBm", "10 dBm", "14 dBm", "17 dBm", "20 dBm", "23 dBm", "26 dBm", "30 dBm" };

    private readonly RouterViewModel _vm;
    private readonly bool _modern;
    private WifiAdmin.BandSettings? _band24;
    private WifiAdmin.BandSettings? _band5;
    private WifiBandConfig? _cfg24;
    private WifiBandConfig? _cfg5;
    private bool _loading;

    public WifiSettingsWindow(RouterViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        _modern = vm.CanManageWifi;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        ApplyButton.IsEnabled = false;
        SetStatus("正在讀取無線設定…", UiTheme.TextDim);
        HintText.Text = _modern
            ? "密碼留空表示維持原設定。發射功率以 dBm 為單位，台灣地區 2.4G 上限 30 dBm、5G 通常 23～30 dBm。"
            : "密碼與加密方式暫不開放修改：DIR-822 的密碼欄位是原廠加密格式，目前僅解密供 QR Code 顯示，尚未支援寫入。";

        try
        {
            if (_modern) await LoadModernAsync();
            else await LoadLegacyAsync();
        }
        catch (Exception ex)
        {
            SetStatus("讀取失敗：" + ex.Message, UiTheme.Red);
        }
        finally
        {
            _loading = false;
            UpdateEnabled();
        }
    }

    private async Task LoadModernAsync()
    {
        var settings = await _vm.LoadWifiSettingsAsync();
        _cfg24 = settings?.Bands.FirstOrDefault(b => b.Band == "2.4G");
        _cfg5 = settings?.Bands.FirstOrDefault(b => b.Band == "5G");

        BindModern(_cfg24, Enabled24, Ssid24, Key24, Broadcast24, Channel24, Ht24, Power24, Mode24, Security24);
        BindModern(_cfg5, Enabled5, Ssid5, Key5, Broadcast5, Channel5, Ht5, Power5, Mode5, Security5);

        ApplyButton.IsEnabled = _cfg24 is not null || _cfg5 is not null;
        SetStatus(ApplyButton.IsEnabled ? "" : "讀不到無線設定。",
            ApplyButton.IsEnabled ? UiTheme.TextDim : UiTheme.Red);
    }

    private async Task LoadLegacyAsync()
    {
        var bands = await WifiAdmin.ReadAsync(_vm.Config);
        _band24 = bands.FirstOrDefault(b => b.Band == "2.4G");
        _band5 = bands.FirstOrDefault(b => b.Band == "5G");

        BindLegacy(_band24, Enabled24, Ssid24, Broadcast24, Channel24, Mode24, Security24);
        BindLegacy(_band5, Enabled5, Ssid5, Broadcast5, Channel5, Mode5, Security5);

        Key24.IsEnabled = false;
        Key5.IsEnabled = false;
        Ht24.IsEnabled = false;
        Ht5.IsEnabled = false;
        Power24.IsEnabled = false;
        Power5.IsEnabled = false;

        ApplyButton.IsEnabled = _band24 is not null || _band5 is not null;
        SetStatus(ApplyButton.IsEnabled ? "" : "讀不到無線設定。",
            ApplyButton.IsEnabled ? UiTheme.TextDim : UiTheme.Red);
    }

    private static void BindLegacy(
        WifiAdmin.BandSettings? band,
        CheckBox enabled,
        TextBox ssid,
        CheckBox broadcast,
        ComboBox channel,
        TextBlock mode,
        TextBlock security)
    {
        if (band is null)
        {
            enabled.IsChecked = false;
            enabled.IsEnabled = false;
            ssid.Text = "";
            broadcast.IsChecked = false;
            channel.ItemsSource = new[] { "自動" };
            channel.SelectedIndex = 0;
            mode.Text = "";
            security.Text = "";
            return;
        }

        enabled.IsChecked = band.Enabled;
        ssid.Text = band.Ssid;
        broadcast.IsChecked = band.Broadcast;
        mode.Text = band.Mode;

        var channels = WifiAdmin.ChannelsFor(band.Band);
        var items = new List<string> { "自動" };
        items.AddRange(channels.Select(c => c.ToString()));
        channel.ItemsSource = items;

        var index = band.Channel <= 0 ? 0 : Array.IndexOf(channels, band.Channel) + 1;
        channel.SelectedIndex = index < 0 || index >= items.Count ? 0 : index;

        security.Text = band.Security.Length > 0 ? band.Security : "未設定";
    }

    private static void BindModern(
        WifiBandConfig? band,
        CheckBox enabled,
        TextBox ssid,
        PasswordBox key,
        CheckBox broadcast,
        ComboBox channel,
        ComboBox ht,
        ComboBox power,
        TextBlock mode,
        TextBlock security)
    {
        if (band is null)
        {
            enabled.IsChecked = false;
            enabled.IsEnabled = false;
            ssid.Text = "";
            key.Password = "";
            broadcast.IsChecked = false;
            channel.ItemsSource = new[] { "自動" };
            channel.SelectedIndex = 0;
            ht.ItemsSource = HtModes;
            ht.SelectedIndex = 0;
            power.ItemsSource = Powers;
            power.SelectedIndex = 0;
            mode.Text = "";
            security.Text = "";
            return;
        }

        enabled.IsChecked = band.Enabled;
        enabled.IsEnabled = true;
        ssid.Text = band.Ssid;
        key.Password = "";
        key.IsEnabled = true;
        broadcast.IsChecked = !band.Hidden;
        mode.Text = band.HtMode;
        security.Text = band.Security.Length > 0 ? band.Security : "未設定";

        var channels = ChannelsFor(band.Band);
        var items = new List<string> { "自動" };
        items.AddRange(channels.Select(c => c.ToString()));
        channel.ItemsSource = items;
        var index = band.Channel <= 0 ? 0 : channels.ToList().IndexOf(band.Channel) + 1;
        channel.SelectedIndex = index < 0 || index >= items.Count ? 0 : index;

        ht.ItemsSource = HtModes;
        var htIndex = Array.FindIndex(HtModes, m => string.Equals(m, band.HtMode, StringComparison.OrdinalIgnoreCase));
        ht.SelectedIndex = htIndex < 0 ? 0 : htIndex;

        power.ItemsSource = Powers;
        var powerIndex = Array.FindIndex(Powers, p => p.StartsWith(band.TxPower + " ", StringComparison.Ordinal));
        power.SelectedIndex = powerIndex < 0 ? 0 : powerIndex;
    }

    private static int[] ChannelsFor(string band) => band == "5G"
        ? new[] { 36, 40, 44, 48, 52, 56, 60, 64, 100, 104, 108, 112, 116, 120, 124, 128, 132, 136, 140, 144, 149, 153, 157, 161, 165 }
        : new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 };

    private static int ChannelOf(ComboBox box, string band)
    {
        if (box.SelectedIndex <= 0) return 0;
        var channels = ChannelsFor(band);
        var index = box.SelectedIndex - 1;
        return index >= 0 && index < channels.Length ? channels[index] : 0;
    }

    private static int PowerOf(ComboBox box)
    {
        if (box.SelectedIndex <= 0) return 0;
        var text = Powers[box.SelectedIndex];
        var digits = new string(text.TakeWhile(char.IsDigit).ToArray());
        return int.TryParse(digits, out var value) ? value : 0;
    }

    private void Enabled_Changed(object sender, RoutedEventArgs e) => UpdateEnabled();

    private void UpdateEnabled()
    {
        if (_loading) return;

        var on24 = Enabled24.IsChecked == true;
        Ssid24.IsEnabled = on24;
        Broadcast24.IsEnabled = on24;
        Channel24.IsEnabled = on24;
        if (_modern)
        {
            Key24.IsEnabled = on24;
            Ht24.IsEnabled = on24;
            Power24.IsEnabled = on24;
        }

        var on5 = Enabled5.IsChecked == true;
        Ssid5.IsEnabled = on5;
        Broadcast5.IsEnabled = on5;
        Channel5.IsEnabled = on5;
        if (_modern)
        {
            Key5.IsEnabled = on5;
            Ht5.IsEnabled = on5;
            Power5.IsEnabled = on5;
        }
    }

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        if (_modern) await ApplyModernAsync();
        else await ApplyLegacyAsync();
    }

    private async Task ApplyModernAsync()
    {
        if (_cfg24 is null && _cfg5 is null)
        {
            SetStatus("讀不到無線設定，無法套用。", UiTheme.Red);
            return;
        }

        var wanted = new List<WifiBandConfig>();
        var c24 = BuildModern(_cfg24, Enabled24, Ssid24, Key24, Broadcast24, Channel24, Ht24, Power24);
        var c5 = BuildModern(_cfg5, Enabled5, Ssid5, Key5, Broadcast5, Channel5, Ht5, Power5);
        if (c24 is not null && c24 != _cfg24) wanted.Add(c24);
        if (c5 is not null && c5 != _cfg5) wanted.Add(c5);
        if (wanted.Count == 0)
        {
            SetStatus("沒有變更。", UiTheme.TextDim);
            return;
        }

        var bands = string.Join("、", wanted.Select(w => w.Band));
        if (!AppDialog.Confirm(this, "套用無線設定",
                bands + " 的無線設定會立即套用，連線中的裝置會短暫斷線並自動重連。要繼續嗎？", "套用"))
            return;

        ApplyButton.IsEnabled = false;
        try
        {
            SetStatus("正在套用…", UiTheme.Amber);
            var error = await _vm.ApplyWifiSettingsAsync(new WifiSettings(wanted));
            if (error is not null)
            {
                SetStatus(error, UiTheme.Red);
                return;
            }

            await _vm.RefreshAsync();
            await LoadAsync();
            SetStatus("設定已套用。", UiTheme.Green);
        }
        catch (Exception ex)
        {
            SetStatus("套用失敗：" + ex.Message, UiTheme.Red);
        }
        finally
        {
            ApplyButton.IsEnabled = _cfg24 is not null || _cfg5 is not null;
        }
    }

    private async Task ApplyLegacyAsync()
    {
        var wanted24 = BuildLegacy(_band24, Enabled24, Ssid24, Broadcast24, Channel24);
        var wanted5 = BuildLegacy(_band5, Enabled5, Ssid5, Broadcast5, Channel5);

        var changes = new List<WifiAdmin.BandSettings>();
        if (wanted24 is not null && wanted24 != _band24) changes.Add(wanted24);
        if (wanted5 is not null && wanted5 != _band5) changes.Add(wanted5);

        if (changes.Count == 0)
        {
            SetStatus("沒有變更。", UiTheme.TextDim);
            return;
        }

        var message = changes.Count == 1
            ? changes[0].Band + " 的無線設定會立即套用，連線中的裝置會短暫斷線並自動重連。要繼續嗎？"
            : "2.4G 與 5G 的無線設定會立即套用，連線中的裝置會短暫斷線並自動重連。要繼續嗎？";
        if (!AppDialog.Confirm(this, "套用無線設定", message, "套用")) return;

        ApplyButton.IsEnabled = false;
        try
        {
            foreach (var change in changes)
            {
                SetStatus("正在套用 " + change.Band + "…", UiTheme.Amber);
                var error = await WifiAdmin.ApplyAsync(_vm.Config, change);
                if (error is not null)
                {
                    SetStatus(error, UiTheme.Red);
                    return;
                }
            }

            await _vm.RefreshAsync();
            await LoadAsync();
            SetStatus("設定已套用。", UiTheme.Green);
        }
        catch (Exception ex)
        {
            SetStatus("套用失敗：" + ex.Message, UiTheme.Red);
        }
        finally
        {
            ApplyButton.IsEnabled = _band24 is not null || _band5 is not null;
        }
    }

    private static WifiBandConfig? BuildModern(
        WifiBandConfig? current,
        CheckBox enabled,
        TextBox ssid,
        PasswordBox key,
        CheckBox broadcast,
        ComboBox channel,
        ComboBox ht,
        ComboBox power)
    {
        if (current is null) return null;

        var wantedHt = ht.SelectedIndex <= 0 ? current.HtMode : HtModes[ht.SelectedIndex];
        return current with
        {
            Enabled = enabled.IsChecked == true,
            Ssid = ssid.Text.Trim(),
            Password = key.Password,
            Hidden = broadcast.IsChecked != true,
            Channel = ChannelOf(channel, current.Band),
            HtMode = wantedHt ?? current.HtMode,
            TxPower = PowerOf(power) is var p && p > 0 ? p : current.TxPower,
        };
    }

    private static WifiAdmin.BandSettings? BuildLegacy(
        WifiAdmin.BandSettings? current,
        CheckBox enabled,
        TextBox ssid,
        CheckBox broadcast,
        ComboBox channel)
    {
        if (current is null) return null;

        var channels = WifiAdmin.ChannelsFor(current.Band);
        var channelValue = channel.SelectedIndex <= 0 ? 0 : channels[channel.SelectedIndex - 1];

        return current with
        {
            Enabled = enabled.IsChecked == true,
            Ssid = ssid.Text.Trim(),
            Broadcast = broadcast.IsChecked == true,
            Channel = channelValue,
        };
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
