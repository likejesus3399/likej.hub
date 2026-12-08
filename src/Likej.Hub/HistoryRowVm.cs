using System.Windows.Media;
using Likej.Hub.Core.Models;

namespace Likej.Hub;

public sealed class HistoryRowVm
{
    public string TimeText { get; }
    public string Label { get; }
    public Brush Brush { get; }

    public HistoryRowVm(PresenceEvent e)
    {
        TimeText = UiFormat.Time(e.Time);
        Label = e.First
            ? "開始記錄（" + (e.Online ? "上線" : "離線") + "）"
            : e.Online ? "上線" : "離線";
        Brush = e.Online ? UiTheme.Green : UiTheme.TextDim;
    }
}
