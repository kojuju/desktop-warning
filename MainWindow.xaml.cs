using System.ComponentModel;
using System.Windows;
using DesktopWarning.Services;
using DesktopWarning.ViewModels;

namespace DesktopWarning;

public partial class MainWindow : Window
{
    private readonly AppController _controller;

    public MainWindow(AppController controller, MainWindowViewModel viewModel)
    {
        _controller = controller;
        InitializeComponent();
        DataContext = viewModel;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_controller.IsExiting)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnClosing(e);
    }

    private void TitleBar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
            MaximizeRestore();
        else
            DragMove();
    }

    private void MinimizeBtn_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeBtn_Click(object sender, RoutedEventArgs e) => MaximizeRestore();

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

    private void MaximizeRestore() =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
}
