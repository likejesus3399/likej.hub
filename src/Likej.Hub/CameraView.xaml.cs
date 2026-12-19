using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Likej.Hub.Core;
using Likej.Hub.Core.Net;
using Likej.Hub.ViewModels;

namespace Likej.Hub;

public partial class CameraView : UserControl
{
    private readonly ObservableCollection<CameraProfile> _profiles;
    private readonly DispatcherTimer _holdTimer;
    private CameraViewModel _vm;
    private Window? _ownerWindow;
    private bool _switching;
    private string _holdKind = "";
    private int _pan;
    private int _tilt;
    private int _zoom;

    public CameraView()
    {
        InitializeComponent();

        _profiles = new ObservableCollection<CameraProfile>(App.Settings.Cameras);
        CameraPicker.ItemsSource = _profiles;

        var profile = _profiles.FirstOrDefault(p =>
                          string.Equals(p.Id, App.Settings.SelectedCameraId, StringComparison.Ordinal))
                      ?? _profiles.FirstOrDefault()
                      ?? new CameraProfile();

        _holdTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _holdTimer.Tick += (_, _) => SendHold();

        _vm = new CameraViewModel(profile);
        DataContext = _vm;
        PassInput.Password = _vm.Password;

        _switching = true;
        CameraPicker.SelectedItem = profile;
        _switching = false;

        Loaded += async (_, _) =>
        {
            HookOwnerWindow();
            if (IsVisible) await _vm.ActivateAsync();
        };
        Unloaded += (_, _) =>
        {
            UnhookOwnerWindow();
            _vm.Dispose();
        };
    }

    /// <summary>目前這頁顯示的攝影機；獨立小窗要用同一份設定。</summary>
    public CameraProfile CurrentProfile => _vm.Profile;

    /// <summary>使用者按下「獨立視窗」時，由 MainWindow 開一個可縮放的小窗。</summary>
    public event Action? DetachRequested;

    public async Task ActivateAsync()
    {
        HideDetachedNotice();
        await _vm.ActivateAsync();
    }

    public void Deactivate()
    {
        StopHolds();
        _vm.Deactivate();
    }

    public void ShowDetachedNotice()
    {
        StopHolds();
        // 影片交给獨立視窗，但雲台／預置點／影像控制要留在主頁可用。
        _vm.Deactivate(keepControls: true);
        DetachedOverlay.Visibility = Visibility.Visible;
    }

    public void HideDetachedNotice() => DetachedOverlay.Visibility = Visibility.Collapsed;

    private async Task SwitchCameraAsync(CameraProfile profile, bool activate)
    {
        StopHolds();
        _holdKind = "";

        try { _vm.Dispose(); } catch { /* 舊連線關閉失敗不影響切換 */ }

        _vm = new CameraViewModel(profile);
        DataContext = _vm;
        PassInput.Password = _vm.Password;

        _switching = true;
        CameraPicker.SelectedItem = profile;
        _switching = false;

        App.Settings.SelectedCameraId = profile.Id;
        App.SaveSettings();

        if (activate && IsVisible && DetachedOverlay.Visibility != Visibility.Visible)
            await _vm.ActivateAsync();
    }

    private async void CameraPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_switching) return;
        if (CameraPicker.SelectedItem is not CameraProfile profile) return;
        await SwitchCameraAsync(profile, activate: IsVisible);
    }

    private async void AddCamera_Click(object sender, RoutedEventArgs e)
    {
        var profile = new CameraProfile
        {
            Name = $"攝影機 {_profiles.Count + 1}",
            Host = "192.168.1.51",
            User = "admin",
            Password = "",
        };

        App.Settings.Cameras.Add(profile);
        _profiles.Add(profile);
        App.SaveSettings();

        // 先切到連線分頁讓使用者填資料，不要等連線逾時才切。
        await SwitchCameraAsync(profile, activate: false);
        ControlTabs.SelectedIndex = 4;
        NameBox.Focus();
        NameBox.SelectAll();
        if (IsVisible && DetachedOverlay.Visibility != Visibility.Visible)
            _ = _vm.ActivateAsync();
    }

    private async void RemoveCamera_Click(object sender, RoutedEventArgs e)
    {
        if (_profiles.Count <= 1)
        {
            AppDialog.Error(Window.GetWindow(this), "無法移除", "至少要保留一台攝影機。");
            return;
        }

        if (CameraPicker.SelectedItem is not CameraProfile profile) return;

        var confirm = AppDialog.Confirm(Window.GetWindow(this), "移除攝影機",
            $"移除「{profile.Name}」？" + Environment.NewLine +
            "只會刪除本機的連線設定，不會改動攝影機本身。", "移除");
        if (!confirm) return;

        var index = _profiles.IndexOf(profile);
        App.Settings.Cameras.Remove(profile);
        _profiles.Remove(profile);
        App.SaveSettings();

        var next = _profiles[Math.Clamp(index, 0, _profiles.Count - 1)];
        await SwitchCameraAsync(next, activate: IsVisible);
    }

    // ── 按住式控制 ──────────────────────────────────────────────────────

    private void PtzHold_Down(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string tag }) return;

        var parts = tag.Split(',');
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], out var pan) ||
            !int.TryParse(parts[1], out var tilt) ||
            !int.TryParse(parts[2], out var zoom)) return;

        StopHolds();
        _holdKind = "ptz";
        _pan = pan;
        _tilt = tilt;
        _zoom = zoom;
        _ = _vm.StartMoveAsync(_pan, _tilt, _zoom);
        _holdTimer.Start();
        e.Handled = true;
    }

    private void PtzHold_Up(object sender, MouseButtonEventArgs e) => StopHolds();

    private void ZoomHold_Down(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string tag } || !int.TryParse(tag, out var direction)) return;

        StopHolds();
        _holdKind = "zoom";
        _zoom = Math.Sign(direction);
        _ = _vm.StartMoveAsync(0, 0, _zoom);
        _holdTimer.Start();
        e.Handled = true;
    }

    private void ZoomHold_Up(object sender, MouseButtonEventArgs e) => StopHolds();

    private void FocusHold_Down(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string tag } || !int.TryParse(tag, out var direction)) return;

        StopHolds();
        _holdKind = "focus";
        _zoom = Math.Sign(direction);
        _ = _vm.StartFocusAsync(_zoom);
        _holdTimer.Start();
        e.Handled = true;
    }

    private void FocusHold_Up(object sender, MouseButtonEventArgs e) => StopHolds();

    private void IrisHold_Down(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string tag } || !int.TryParse(tag, out var direction)) return;

        StopHolds();
        _holdKind = "iris";
        _zoom = Math.Sign(direction);
        _ = _vm.StartIrisAsync(_zoom);
        _holdTimer.Start();
        e.Handled = true;
    }

    private void IrisHold_Up(object sender, MouseButtonEventArgs e) => StopHolds();

    private void Hold_Release(object sender, MouseEventArgs e) => StopHolds();

    private void SendHold()
    {
        switch (_holdKind)
        {
            case "ptz":
                _ = _vm.StartMoveAsync(_pan, _tilt, _zoom);
                break;
            case "zoom":
                _ = _vm.StartMoveAsync(0, 0, _zoom);
                break;
            case "focus":
                _ = _vm.StartFocusAsync(_zoom);
                break;
            case "iris":
                _ = _vm.StartIrisAsync(_zoom);
                break;
        }
    }

    private void StopHolds()
    {
        _holdTimer.Stop();
        var kind = _holdKind;
        _holdKind = "";

        switch (kind)
        {
            case "ptz":
            case "zoom":
                _ = _vm.StopMoveAsync();
                break;
            case "focus":
                _ = _vm.StopFocusAsync();
                break;
            case "iris":
                _ = _vm.StopIrisAsync();
                break;
        }
    }

    private void StopAll_Click(object sender, RoutedEventArgs e)
    {
        StopHolds();
        _ = _vm.StopMoveAsync();
        _ = _vm.StopFocusAsync();
        _ = _vm.StopIrisAsync();
    }

    private void HookOwnerWindow()
    {
        var window = Window.GetWindow(this);
        if (ReferenceEquals(window, _ownerWindow)) return;

        UnhookOwnerWindow();
        _ownerWindow = window;
        if (_ownerWindow is not null) _ownerWindow.Deactivated += Owner_Deactivated;
    }

    private void UnhookOwnerWindow()
    {
        if (_ownerWindow is not null) _ownerWindow.Deactivated -= Owner_Deactivated;
        _ownerWindow = null;
    }

    private void Owner_Deactivated(object? sender, EventArgs e) => StopHolds();

    // ── 預置點 ──────────────────────────────────────────────────────────

    private static CameraPresetItem? ItemFrom(object sender) =>
        (sender as FrameworkElement)?.Tag as CameraPresetItem;

    private void Preset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CameraPresetItem item })
            _ = _vm.GotoPresetAsync(item);
    }

    private void PresetGoto_Click(object sender, RoutedEventArgs e)
    {
        if (ItemFrom(sender) is { } item) _ = _vm.GotoPresetAsync(item);
    }

    private void PresetRecord_Click(object sender, RoutedEventArgs e)
    {
        if (ItemFrom(sender) is not { } item) return;

        var name = Prompt("記錄預置點", $"把目前位置記錄到預置點 {item.Id}，名稱：", item.DisplayName);
        if (name is null) return;

        _ = _vm.RecordPresetAsync(item.Id, name);
    }

    private void PresetRename_Click(object sender, RoutedEventArgs e)
    {
        if (ItemFrom(sender) is not { } item) return;

        var name = Prompt("預置點改名", $"預置點 {item.Id} 的本機名稱：", item.DisplayName);
        if (name is null) return;

        _vm.RenamePresetAsync(item.Id, name);
    }

    private void PresetToggle_Click(object sender, RoutedEventArgs e)
    {
        if (ItemFrom(sender) is { } item) _vm.TogglePreset(item.Id);
    }

    private void PresetDelete_Click(object sender, RoutedEventArgs e)
    {
        if (ItemFrom(sender) is not { } item) return;

        var confirm = AppDialog.Confirm(Window.GetWindow(this), "刪除預置點",
            $"從攝影機刪除預置點 {item.Id}？" + Environment.NewLine + "這個動作會直接改動攝影機。", "刪除");
        if (confirm) _ = _vm.DeletePresetAsync(item.Id);
    }

    private void PresetRefresh_Click(object sender, RoutedEventArgs e) => _ = _vm.RefreshPresetsAsync();

    private string? Prompt(string title, string label, string value)
    {
        var window = new CameraPromptWindow(title, label, value);
        var owner = Window.GetWindow(this);
        if (owner is not null && !ReferenceEquals(owner, window)) window.Owner = owner;
        return window.ShowDialog() == true ? window.Value : null;
    }

    // ── 其他 ────────────────────────────────────────────────────────────

    private void ImageSlider_Released(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string tag } && Enum.TryParse<CameraImageKind>(tag, out var kind))
            _ = _vm.ApplyImageAsync(kind);
    }

    private void ImageSlider_KeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down or Key.PageUp or Key.PageDown or Key.Home or Key.End)) return;
        if (sender is FrameworkElement { Tag: string tag } && Enum.TryParse<CameraImageKind>(tag, out var kind))
            _ = _vm.ApplyImageAsync(kind);
    }

    private void SyncTime_Click(object sender, RoutedEventArgs e) => _ = _vm.SyncTimeAsync();

    private void RefreshTime_Click(object sender, RoutedEventArgs e) => _ = _vm.RefreshTimeAsync();

    private void Detach_Click(object sender, RoutedEventArgs e)
    {
        if (IsVisible)
        {
            ShowDetachedNotice();
            DetachRequested?.Invoke();
        }
    }

    private void Restart_Click(object sender, RoutedEventArgs e)
    {
        _vm.RestartLive();
        _ = _vm.ActivateAsync();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        _vm.Password = PassInput.Password;
        _vm.SaveSettings();
        CameraPicker.Items.Refresh();
    }
}
