using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Catalyst.ViewModels;

namespace Catalyst;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Closing += MainWindow_Closing;
    }

    private async void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            await vm.SaveAsync();
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void NavButton_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && DataContext is MainWindowViewModel vm)
        {
            // Map named controls to page tags
            var pageTag = rb.Name switch
            {
                "NavHome" => "Home",
                "NavStats" => "Library",
                "NavRecent" => "Recent",
                "NavSettings" => "Settings",
                "NavProfiles" => "Home",
                _ => "Home"
            };
            vm.CurrentPageTag = pageTag;
        }
    }
}
