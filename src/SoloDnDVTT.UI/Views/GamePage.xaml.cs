using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SoloDnDVTT.UI.ViewModels;

namespace SoloDnDVTT.UI.Views;

public sealed partial class GamePage : UserControl
{
    public GamePage()
    {
        InitializeComponent();
    }

    /// <summary>WinUI 3 XAML does not support FindAncestor RelativeSource; route the click here.</summary>
    private async void ActionButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: ActionItem item } &&
            DataContext is GamePageViewModel vm &&
            vm.ChooseActionCommand.CanExecute(item))
        {
            await vm.ChooseActionCommand.ExecuteAsync(item);
        }
    }
}