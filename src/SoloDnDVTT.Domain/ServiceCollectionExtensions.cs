using Microsoft.Extensions.DependencyInjection;
using SoloDnDVTT.Domain.Services;

namespace SoloDnDVTT.Domain;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers all domain services (rules engine, dice, validation).</summary>
    public static IServiceCollection AddDomainServices(this IServiceCollection services)
    {
        services.AddSingleton<IRng, SystemRandomRng>();
        services.AddSingleton<IDiceService, DiceService>();
        services.AddSingleton<CharacterSheetService>();
        services.AddSingleton<CheckResolver>();
        services.AddSingleton<CombatService>();
        services.AddSingleton<SpellcastingService>();
        services.AddSingleton<RestService>();
        services.AddSingleton<AdventureEngine>();
        return services;
    }

    private sealed class SystemRandomRng : IRng
    {
        private readonly Random _random = Random.Shared;
        public int Next(int sides) => sides <= 1 ? 1 : _random.Next(1, sides + 1);
    }
}