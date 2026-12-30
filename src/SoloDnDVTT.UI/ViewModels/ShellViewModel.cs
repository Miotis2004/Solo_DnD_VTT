using CommunityToolkit.Mvvm.ComponentModel;
using SoloDnDVTT.Domain.Services;
using SoloDnDVTT.UI.Services;

namespace SoloDnDVTT.UI.ViewModels;

/// <summary>Root shell view model: owns navigation state for the NavigationView pane.</summary>
public partial class ShellViewModel(INavigationService navigation) : ObservableObject
{
    [ObservableProperty]
    private string _selectedPane = "play";

    partial void OnSelectedPaneChanged(string value)
    {
        switch (value)
        {
            case "admin":
                navigation.NavigateToAdmin();
                break;
            default:
                navigation.NavigateToPlay();
                break;
        }
    }

    public void Initialize() => navigation.NavigateToPlay();
}