using System.Windows;

namespace OnlineStore.Wpf.Themes;

public partial class Styles : ResourceDictionary
{
    public Styles()
    {
        InitializeComponent();
    }

    private void OnMinimize(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow((DependencyObject)sender) is Window window)
        {
            window.WindowState = WindowState.Minimized;
        }
    }

    private void OnMaximize(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow((DependencyObject)sender) is Window window)
        {
            window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }
    }

    private void OnClose(object sender, RoutedEventArgs e)
    {
        Window.GetWindow((DependencyObject)sender)?.Close();
    }
}
