using Microsoft.UI.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SoloDnDVTT.Domain;
using SoloDnDVTT.Domain.Services;
using SoloDnDVTT.Infrastructure;
using SoloDnDVTT.UI.Services;
using SoloDnDVTT.UI.ViewModels;
using SoloDnDVTT.UI.Views;

namespace SoloDnDVTT_UI;

/// <summary>
/// Application entry point: builds the generic host with DI (domain services,
/// MongoDB repositories, ViewModels, navigation) and activates the main window.
/// </summary>
public partial class App : Application
{
    private IHost? _host;
    private Window? _window;

    public App()
    {
        InitializeComponent();
        UnhandledException += OnUnhandledException;
    }

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        _host = Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration(cfg =>
            {
                cfg.AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);
            })
            .ConfigureServices((ctx, services) =>
            {
                services.AddDomainServices();
                services.AddInfrastructure(ctx.Configuration);

                services.AddSingleton<INavigationService, NavigationService>();
                services.AddSingleton<ShellViewModel>();
                services.AddTransient<PlayPageViewModel>();
                services.AddTransient<GamePageViewModel>();
                services.AddTransient<AdminPageViewModel>();

                services.AddTransient<PlayPage>();
                services.AddTransient<GamePage>();
                services.AddTransient<AdminPage>();
                services.AddSingleton<MainWindow>();
            })
            .Build();

        _host.Start();

        // Seed SRD test data in the background on startup (idempotent).
        var seeder = _host.Services.GetRequiredService<DataSeeder>();
        var logger = _host.Services.GetRequiredService<ILogger<App>>();
        _ = Task.Run(async () =>
        {
            try { await seeder.SeedAsync(); }
            catch (Exception ex) { logger.LogError(ex, "Database seeding failed"); }
        });

        _window = _host.Services.GetRequiredService<MainWindow>();
        _window.Activate();
    }

    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        var logger = _host?.Services.GetService(typeof(ILogger<App>)) as ILogger;
        logger?.LogError(e.Exception, "Unhandled exception");
        e.Handled = true;
    }
}