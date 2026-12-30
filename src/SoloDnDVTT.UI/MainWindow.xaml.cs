using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SoloDnDVTT.UI.Services;

namespace SoloDnDVTT_UI;

/// <summary>
/// Application shell window: NavigationView pane (Play Game / Admin Data) with the
/// active page hosted in a ContentControl driven by the navigation service.
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly INavigationService _navigation;

    public MainWindow(INavigationService navigation)
    {
        InitializeComponent();
        _navigation = navigation;

        Title = "Solo D&D VTT";

        // Bind the content host to the navigation service and show the play page.
        ((FrameworkElement)Content).DataContext = navigation;
        _navigation.NavigateToPlay();
    }

    private void RootNav_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (args.InvokedItemContainer is NavigationViewItem { Tag: string tag })
        {
            switch (tag)
            {
                case "admin":
                    _navigation.NavigateToAdmin();
                    break;
                default:
                    _navigation.NavigateToPlay();
                    break;
            }
        }
    }

    private void RootNav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        // Navigation is handled in ItemInvoked; selection is cosmetic here.
    }
}