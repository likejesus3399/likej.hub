using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Likej.Hub;

public enum DialogTone
{
    Question,
    Warning,
    Error,
}

/// <summary>
/// 取代系統 MessageBox 的對話框：跟著應用程式的深色主題，字級與按鈕一致，
/// 不會出現藍色問號圖示與系統按鈕。
/// </summary>
public partial class AppDialog : Window
{
    private AppDialog(string title, string message, string okText, bool confirm, DialogTone tone)
    {
        InitializeComponent();

        Title = title;
        TitleText.Text = title;
        MessageText.Text = message;
        OkButton.Content = okText;
        CancelButton.Visibility = confirm ? Visibility.Visible : Visibility.Collapsed;

        var (glyph, color, background) = tone switch
        {
            DialogTone.Error => ("\uE783", UiTheme.Red, UiTheme.WithAlpha(UiTheme.Red, 0.12)),
            DialogTone.Warning => ("\uE7BA", UiTheme.Amber, UiTheme.WithAlpha(UiTheme.Amber, 0.12)),
            _ => ("\uE946", UiTheme.Cyan, UiTheme.WithAlpha(UiTheme.Cyan, 0.12)),
        };

        Glyph.Text = glyph;
        Glyph.Foreground = color;
        IconBox.Background = background;

        SourceInitialized += (_, _) => WindowTheme.Apply(this);
        Loaded += (_, _) => OkButton.Focus();
    }

    public static bool Confirm(
        Window? owner,
        string title,
        string message,
        string okText = "確定",
        DialogTone tone = DialogTone.Warning)
    {
        var dialog = new AppDialog(title, message, okText, true, tone);
        if (owner is { IsVisible: true }) dialog.Owner = owner;
        return dialog.ShowDialog() == true;
    }

    /// <summary>開發用：建立對話框但不以模態顯示，方便截圖檢查外觀。</summary>
    internal static AppDialog Preview(string title, string message, string okText, bool confirm, DialogTone tone)
        => new(title, message, okText, confirm, tone);

    public static void Info(Window? owner, string title, string message)
        => Show(owner, new AppDialog(title, message, "好", false, DialogTone.Question));

    public static void Error(Window? owner, string title, string message)
        => Show(owner, new AppDialog(title, message, "知道了", false, DialogTone.Error));

    private static void Show(Window? owner, AppDialog dialog)
    {
        if (owner is { IsVisible: true }) dialog.Owner = owner;
        dialog.ShowDialog();
    }

    private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }
}
