using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Repositories;
using SoloDnDVTT.Infrastructure.Repositories;

namespace SoloDnDVTT.Infrastructure;

/// <summary>Options bound from configuration (appsettings.json / environment).</summary>
public sealed class MongoOptions
{
    public const string SectionName = "MongoDb";
    public string ConnectionString { get; set; } = "mongodb://localhost:27017/";
    public string DatabaseName { get; set; } = "SoloDnDVTT";
}

public static class CollectionNames
{
    public const string Characters = "characters";
    public const string Campaigns = "campaigns";
    public const string Adventures = "adventures";
    public const string Monsters = "monsters";
    public const string Npcs = "npcs";
    public const string Spells = "spells";
    public const string Items = "items";
    public const string GameStates = "gameStates";
}

/// <summary>Singleton MongoDB access: one client, one database, typed collections.</summary>
public sealed class MongoDbContext
{
    public IMongoDatabase Database { get; }

    public MongoDbContext(MongoOptions options)
    {
        var settings = MongoClientSettings.FromConnectionString(options.ConnectionString);
        var client = new MongoClient(settings);
        Database = client.GetDatabase(options.DatabaseName);
    }

    public IMongoCollection<T> Collection<T>(string name) => Database.GetCollection<T>(name);

    public IMongoCollection<Character> Characters => Collection<Character>(CollectionNames.Characters);
    public IMongoCollection<Campaign> Campaigns => Collection<Campaign>(CollectionNames.Campaigns);
    public IMongoCollection<Adventure> Adventures => Collection<Adventure>(CollectionNames.Adventures);
    public IMongoCollection<Monster> Monsters => Collection<Monster>(CollectionNames.Monsters);
    public IMongoCollection<Npc> Npcs => Collection<Npc>(CollectionNames.Npcs);
    public IMongoCollection<Spell> Spells => Collection<Spell>(CollectionNames.Spells);
    public IMongoCollection<Item> Items => Collection<Item>(CollectionNames.Items);
    public IMongoCollection<GameState> GameStates => Collection<GameState>(CollectionNames.GameStates);
}

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(MongoOptions.SectionName).Get<MongoOptions>() ?? new MongoOptions();
        services.AddSingleton(options);
        services.AddSingleton<MongoDbContext>();

        services.AddSingleton<ICharacterRepository, CharacterRepository>();
        services.AddSingleton<ICampaignRepository, CampaignRepository>();
        services.AddSingleton<IAdventureRepository, AdventureRepository>();
        services.AddSingleton<IMonsterRepository, MonsterRepository>();
        services.AddSingleton<INpcRepository, NpcRepository>();
        services.AddSingleton<ISpellRepository, SpellRepository>();
        services.AddSingleton<IItemRepository, ItemRepository>();
        services.AddSingleton<IGameStateRepository, GameStateRepository>();

        services.AddSingleton<DataSeeder>();
        return services;
    }
}