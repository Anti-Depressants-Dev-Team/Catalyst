using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Catalyst.Models;
using Catalyst.ViewModels;

namespace Catalyst.Views;

public partial class GameThumbnailCard : UserControl
{
    public GameThumbnailCard()
    {
        InitializeComponent();
    }

    private void OnCardClicked(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not Game game) return;

        // Walk up the tree to find the MainWindowViewModel
        var window = Window.GetWindow(this);
        if (window?.DataContext is MainWindowViewModel vm)
        {
            vm.SelectGameCommand.Execute(game);
        }
    }
}
