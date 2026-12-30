using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.UI.ViewModels;

namespace SoloDnDVTT.UI.Services;

/// <summary>Navigates between pages by swapping the active view + ViewModel.</summary>
public interface INavigationService : INotifyPropertyChanged
{
    /// <summary>The current view (UserControl) to display in the shell.</summary>
    object? CurrentView { get; }

    void NavigateToPlay();
    void NavigateToAdmin();
    void NavigateToGame(GameState state);
}

public sealed class NavigationService(IServiceProvider services) : INavigationService
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public object? CurrentView { get; private set; }

    public void NavigateToPlay() => SetView(services.GetRequiredService<PlayPageViewModel>());

    public void NavigateToAdmin() => SetView(services.GetRequiredService<AdminPageViewModel>());

    public void NavigateToGame(GameState state)
    {
        var vm = services.GetRequiredService<GamePageViewModel>();
        vm.Initialize(state);
        SetView(vm);
    }

    private void SetView(object viewModel)
    {
        // Map ViewModel → its view; views are registered as transient in DI.
        object view = viewModel switch
        {
            PlayPageViewModel => services.GetRequiredService<Views.PlayPage>(),
            GamePageViewModel => services.GetRequiredService<Views.GamePage>(),
            AdminPageViewModel => services.GetRequiredService<Views.AdminPage>(),
            _ => throw new InvalidOperationException($"No view registered for {viewModel.GetType().Name}")
        };

        if (view is FrameworkElement fe) fe.DataContext = viewModel;

        // Kick off async data loading for list-based pages.
        switch (viewModel)
        {
            case PlayPageViewModel play: _ = play.LoadAsync(); break;
            case AdminPageViewModel admin: _ = admin.LoadAsync(); break;
        }

        CurrentView = view;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentView)));
    }
}