using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Likej.Hub.ViewModels;

/// <summary>預置點矩陣的一格：有裝置名稱顯示名稱，本機可改名或停用。</summary>
public sealed class CameraPresetItem : INotifyPropertyChanged
{
    private string _deviceName = "";
    private string _localName = "";
    private bool _enabled = true;
    private bool _hasPreset;

    public CameraPresetItem(int id) => Id = id;

    public int Id { get; }

    public bool HasPreset
    {
        get => _hasPreset;
        set { _hasPreset = value; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); OnPropertyChanged(nameof(Tooltip)); }
    }

    public string DeviceName
    {
        get => _deviceName;
        set { _deviceName = value ?? ""; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); OnPropertyChanged(nameof(Tooltip)); }
    }

    public string LocalName
    {
        get => _localName;
        set { _localName = value ?? ""; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); OnPropertyChanged(nameof(Tooltip)); }
    }

    public bool Enabled
    {
        get => _enabled;
        set { _enabled = value; OnPropertyChanged(); OnPropertyChanged(nameof(Label)); OnPropertyChanged(nameof(Opacity)); }
    }

    public string DisplayName => !string.IsNullOrWhiteSpace(LocalName)
        ? LocalName
        : !string.IsNullOrWhiteSpace(DeviceName) ? DeviceName : "";

    public string Label => Enabled
        ? string.IsNullOrWhiteSpace(DisplayName) ? Id.ToString() : $"{Id}\n{DisplayName}"
        : $"{Id}\n(停用)";

    public string Tooltip => HasPreset
        ? $"預置點 {Id}" + (string.IsNullOrWhiteSpace(DisplayName) ? "" : " · " + DisplayName) + (Enabled ? "" : "（本機停用）")
        : $"預置點 {Id}（空）";

    public double Opacity => Enabled ? 1 : 0.45;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
