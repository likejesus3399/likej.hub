using System.Drawing;
using System.Windows.Forms;

namespace Likej.Hub;

/// <summary>
/// 系統匣圖示：關閉視窗後程式仍在背景監控，靠這裡回到視窗或結束。
/// 通知用 Windows 原生的氣泡通知，會一起進通知中心。
/// </summary>
public sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly Icon _appIcon;

    public event Action? OpenRequested;
    public event Action? RefreshRequested;
    public event Action? ExitRequested;

    public TrayIcon()
    {
        _appIcon = LoadIcon();

        var menu = new ContextMenuStrip
        {
            Renderer = new ToolStripProfessionalRenderer(new DarkColors()),
            BackColor = Color.FromArgb(18, 26, 34),
            ForeColor = Color.FromArgb(230, 237, 243),
            ShowImageMargin = false,
        };

        AddItem(menu, "開啟控制中心", () => OpenRequested?.Invoke());
        AddItem(menu, "立即更新", () => RefreshRequested?.Invoke());
        menu.Items.Add(new ToolStripSeparator());
        AddItem(menu, "結束", () => ExitRequested?.Invoke());

        _icon = new NotifyIcon
        {
            Icon = _appIcon,
            Text = "likej.hub",
            Visible = true,
            ContextMenuStrip = menu,
        };

        _icon.DoubleClick += (_, _) => OpenRequested?.Invoke();
        _icon.BalloonTipClicked += (_, _) => OpenRequested?.Invoke();
    }

    /// <summary>系統匣的滑鼠提示（Windows 上限 127 字元）。</summary>
    public void SetStatus(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        var value = "likej.hub · " + text;
        _icon.Text = value.Length > 120 ? value[..120] : value;
    }

    public void Notify(string title, string body, ToolTipIcon icon = ToolTipIcon.Info)
    {
        if (!_icon.Visible) return;
        _icon.ShowBalloonTip(6000, title, body, icon);
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        _appIcon.Dispose();
    }

    private static void AddItem(ContextMenuStrip menu, string text, Action action)
    {
        var item = new ToolStripMenuItem(text) { ForeColor = Color.FromArgb(230, 237, 243) };
        item.Click += (_, _) => action();
        menu.Items.Add(item);
    }

    private static Icon LoadIcon()
    {
        try
        {
            var resource = System.Windows.Application.GetResourceStream(new Uri("Assets/hub.ico", UriKind.Relative));
            if (resource?.Stream is { } stream)
            {
                using (stream)
                using (var loaded = new Icon(stream, 32, 32))
                {
                    return new Icon(loaded, 32, 32);
                }
            }
        }
        catch
        {
            // 讀不到資源就用執行檔的圖示
        }

        try
        {
            if (Environment.ProcessPath is { } exe && Icon.ExtractAssociatedIcon(exe) is { } icon) return icon;
        }
        catch
        {
            // 忽略
        }

        return (Icon)SystemIcons.Application.Clone();
    }

    private sealed class DarkColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Color.FromArgb(18, 26, 34);
        public override Color ImageMarginGradientBegin => Color.FromArgb(18, 26, 34);
        public override Color ImageMarginGradientMiddle => Color.FromArgb(18, 26, 34);
        public override Color ImageMarginGradientEnd => Color.FromArgb(18, 26, 34);
        public override Color MenuBorder => Color.FromArgb(34, 48, 60);
        public override Color MenuItemBorder => Color.FromArgb(34, 48, 60);
        public override Color MenuItemSelected => Color.FromArgb(28, 43, 54);
        public override Color MenuItemSelectedGradientBegin => Color.FromArgb(28, 43, 54);
        public override Color MenuItemSelectedGradientEnd => Color.FromArgb(28, 43, 54);
        public override Color SeparatorDark => Color.FromArgb(34, 48, 60);
        public override Color SeparatorLight => Color.FromArgb(34, 48, 60);
    }
}
