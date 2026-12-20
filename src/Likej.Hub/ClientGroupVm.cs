using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Likej.Hub;

/// <summary>
/// 裝置分頁的同名群組。只有一台時直接顯示原本的裝置列；兩台以上才用外框框起來。
/// 群組物件會沿用，內部列也沿用 ClientRowVm，避免每 3 秒刷新時整個清單閃動。
/// </summary>
public sealed class ClientGroupVm : INotifyPropertyChanged
{
    private string _title;

    public ClientGroupVm(string key, string title)
    {
        Key = key;
        _title = title;
    }

    public string Key { get; }
    public string Title
    {
        get => _title;
        private set
        {
            if (_title == value) return;
            _title = value;
            OnPropertyChanged();
        }
    }

    public ObservableCollection<ClientRowVm> Rows { get; } = new();
    public bool IsGroup => Rows.Count >= 2;
    public bool IsSingle => !IsGroup;
    public ClientRowVm? FirstRow => Rows.Count > 0 ? Rows[0] : null;
    public string CountText => Rows.Count + " 台";

    public event PropertyChangedEventHandler? PropertyChanged;

    public void SetRows(IReadOnlyList<ClientRowVm> rows, string title)
    {
        var sameTitle = _title == title;
        if (!sameTitle) Title = title;

        var same = Rows.Count == rows.Count;
        if (same)
        {
            for (var i = 0; i < rows.Count; i++)
            {
                if (!ReferenceEquals(Rows[i], rows[i])) { same = false; break; }
            }
        }
        if (same) return;

        var wasGroup = IsGroup;
        var wanted = new HashSet<ClientRowVm>(rows);
        for (var i = Rows.Count - 1; i >= 0; i--)
        {
            if (!wanted.Contains(Rows[i])) Rows.RemoveAt(i);
        }
        for (var i = 0; i < rows.Count; i++)
        {
            if (i < Rows.Count && ReferenceEquals(Rows[i], rows[i])) continue;
            var at = Rows.IndexOf(rows[i]);
            if (at >= 0)
            {
                if (at != i) Rows.Move(at, i);
            }
            else
            {
                Rows.Insert(Math.Min(i, Rows.Count), rows[i]);
            }
        }

        OnPropertyChanged(nameof(FirstRow));
        OnPropertyChanged(nameof(CountText));
        if (wasGroup != IsGroup)
        {
            OnPropertyChanged(nameof(IsGroup));
            OnPropertyChanged(nameof(IsSingle));
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
