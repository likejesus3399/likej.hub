using System.Windows;

namespace Likej.Hub;

public partial class CameraPromptWindow : Window
{
    public CameraPromptWindow(string title, string label, string value)
    {
        InitializeComponent();
        Title = title;
        LabelText.Text = label;
        ValueBox.Text = value;
        SourceInitialized += (_, _) => WindowTheme.Apply(this);
        Loaded += (_, _) =>
        {
            ValueBox.Focus();
            ValueBox.SelectAll();
        };
    }

    public string Value => ValueBox.Text;

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}
