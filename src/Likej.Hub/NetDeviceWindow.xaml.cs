using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Likej.Hub.ViewModels;

namespace Likej.Hub;

public partial class NetDeviceWindow : Window
{
    private readonly NetworkLogViewModel _vm;
    private readonly string _key;
    private readonly DispatcherTimer _timer;

    public NetDeviceWindow(NetworkLogViewModel vm, string key)
    {
        InitializeComponent();
        _vm = vm;
        _key = key;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _timer.Tick += (_, _) => Refresh();
        Loaded += (_, _) => { Refresh(); _timer.Start(); };
        Closed += (_, _) => _timer.Stop();

        SourceInitialized += (_, _) => WindowTheme.Apply(this);
        Refresh();
    }

    private void Refresh()
    {
        var d = _vm.DeviceDetail(_key);
        if (d is null)
        {
            NameText.Text = "這台裝置已不在紀錄中";
            AddressText.Text = "";
            LinkText.Text = "";
            TopText.Text = "";
            TimelineList.ItemsSource = null;
            CountText.Text = "";
            EmptyText.Text = "找不到這台裝置的紀錄。";
            EmptyText.Visibility = Visibility.Visible;
            StateChip.Visibility = Visibility.Collapsed;
            return;
        }

        NameText.Text = d.Name;
        AccentDot.Fill = d.Accent;
        StateText.Text = d.State;
        StateText.Foreground = d.StateBrush;
        StateChip.Background = d.StateBg;
        StateChip.Visibility = d.HasState ? Visibility.Visible : Visibility.Collapsed;

        AddressText.Text = d.Address;
        AddressText.Visibility = d.Address.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        LinkText.Text = d.Link;
        TopText.Text = d.Top;

        DropsText.Text = d.DropsText;
        AssocText.Text = d.AssocText;
        DhcpText.Text = d.DhcpText;
        LastText.Text = d.LastText;

        TimelineList.ItemsSource = d.Timeline;
        CountText.Text = d.Timeline.Count + " 筆";
        EmptyText.Text = "還沒有可用的上線／離線紀錄。";
        EmptyText.Visibility = d.HasTimeline ? Visibility.Collapsed : Visibility.Visible;
        UpdatedText.Text = "更新於 " + DateTime.Now.ToString("HH:mm:ss") + " · 開啟期間每 2 秒自動更新";
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => Refresh();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        if (FindAncestor<System.Windows.Controls.Button>(e.OriginalSource as DependencyObject) is not null) return;
        try { DragMove(); } catch { /* 視窗正在關閉 */ }
    }

    private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject
    {
        while (node is not null)
        {
            if (node is T match) return match;
            node = System.Windows.Media.VisualTreeHelper.GetParent(node);
        }

        return null;
    }
}
