using System.Windows;

namespace OnlineStore.Wpf.Views;

public partial class ConfirmWindow : Window
{
    public ConfirmWindow(string title, string text, string confirmText, bool showCancel)
    {
        InitializeComponent();
        Title = title;
        TitleText.Text = title;
        BodyText.Text = text;
        ConfirmButton.Content = confirmText;
        CancelButton.Visibility = showCancel ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnConfirm(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
