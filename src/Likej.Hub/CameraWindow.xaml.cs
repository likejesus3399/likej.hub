using System.Windows;
using Likej.Hub.Core;
using Likej.Hub.ViewModels;

namespace Likej.Hub;

/// <summary>可調整大小的獨立監視小窗；關閉後主視窗的攝影機模組會自動接回。</summary>
public partial class CameraWindow : Window
{
    private readonly CameraViewModel _vm;

    public CameraWindow(CameraProfile profile)
    {
        InitializeComponent();

        _vm = new CameraViewModel(profile, enableControls: false);
        DataContext = _vm;
        Title = profile.Name + " · " + _vm.Host;
        Topmost = App.Settings.CameraTopmost;

        SourceInitialized += (_, _) => WindowTheme.Apply(this);
        Loaded += async (_, _) => await _vm.ActivateAsync();
        Closed += (_, _) => _vm.Dispose();
    }

    /// <summary>按「回到主視窗」時，若主視窗躲在系統匣就把它叫回來。</summary>
    public event Action? ReturnRequested;

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        ReturnRequested?.Invoke();
        Close();
    }

    private void Topmost_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        App.Settings.CameraTopmost = Topmost;
        App.SaveSettings();
    }
}
