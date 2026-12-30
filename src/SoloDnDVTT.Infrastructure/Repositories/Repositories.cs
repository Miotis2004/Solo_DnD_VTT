using MongoDB.Driver;
using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Repositories;
using SoloDnDVTT.Domain.Validation;

namespace SoloDnDVTT.Infrastructure.Repositories;

/// <summary>Base repository with strict schema validation before every save.</summary>
public abstract class ValidatedRepository<T> : IRepository<T> where T : class, IEntity
{
    protected readonly MongoDbContext Db;
    protected readonly IMongoCollection<T> Collection;

    protected ValidatedRepository(MongoDbContext db, IMongoCollection<T> collection)
    {
        Db = db;
        Collection = collection;
    }

    protected abstract ValidationResult Validate(T entity);

    public async Task<T?> GetByIdAsync(string id, CancellationToken ct = default) =>
        await Collection.Find(x => x.Id == id).FirstOrDefaultAsync(ct);

    public async Task<List<T>> GetAllAsync(CancellationToken ct = default) =>
        await Collection.Find(_ => true).ToListAsync(ct);

    public async Task UpsertAsync(T entity, CancellationToken ct = default)
    {
        var validation = Validate(entity);
        if (!validation.IsValid)
            throw new ArgumentException($"Schema validation failed: {string.Join("; ", validation.Errors)}");

        if (string.IsNullOrEmpty(entity.Id))
            entity.Id = Guid.NewGuid().ToString("N");

        await Collection.ReplaceOneAsync(x => x.Id == entity.Id, entity, new ReplaceOptions { IsUpsert = true }, ct);
    }

    public async Task DeleteAsync(string id, CancellationToken ct = default) =>
        await Collection.DeleteOneAsync(x => x.Id == id, ct);
}

public sealed class CharacterRepository(MongoDbContext db)
    : ValidatedRepository<Character>(db, db.Characters), ICharacterRepository
{
    protected override ValidationResult Validate(Character entity) => SchemaValidator.Validate(entity);

    public async Task<Character?> GetByNameAsync(string name, CancellationToken ct = default) =>
        await Collection.Find(x => x.Name == name).FirstOrDefaultAsync(ct);
}

public sealed class CampaignRepository(MongoDbContext db)
    : ValidatedRepository<Campaign>(db, db.Campaigns), ICampaignRepository
{
    protected override ValidationResult Validate(Campaign entity) => SchemaValidator.Validate(entity);

    public async Task<Campaign?> GetByNameAsync(string name, CancellationToken ct = default) =>
        await Collection.Find(x => x.Name == name).FirstOrDefaultAsync(ct);
}

public sealed class AdventureRepository(MongoDbContext db)
    : ValidatedRepository<Adventure>(db, db.Adventures), IAdventureRepository
{
    protected override ValidationResult Validate(Adventure entity) => SchemaValidator.Validate(entity);

    public async Task<List<Adventure>> GetByCampaignAsync(string campaignId, CancellationToken ct = default) =>
        await Collection.Find(x => x.CampaignId == campaignId).ToListAsync(ct);
}

public sealed class MonsterRepository(MongoDbContext db)
    : ValidatedRepository<Monster>(db, db.Monsters), IMonsterRepository
{
    protected override ValidationResult Validate(Monster entity) => SchemaValidator.Validate(entity);
}

public sealed class NpcRepository(MongoDbContext db)
    : ValidatedRepository<Npc>(db, db.Npcs), INpcRepository
{
    protected override ValidationResult Validate(Npc entity) => SchemaValidator.Validate(entity);
}

public sealed class SpellRepository(MongoDbContext db)
    : ValidatedRepository<Spell>(db, db.Spells), ISpellRepository
{
    protected override ValidationResult Validate(Spell entity) => SchemaValidator.Validate(entity);
}

public sealed class ItemRepository(MongoDbContext db)
    : ValidatedRepository<Item>(db, db.Items), IItemRepository
{
    protected override ValidationResult Validate(Item entity) => SchemaValidator.Validate(entity);
}

public sealed class GameStateRepository(MongoDbContext db)
    : ValidatedRepository<GameState>(db, db.GameStates), IGameStateRepository
{
    private const string ActiveKey = "active";

    protected override ValidationResult Validate(GameState entity) => SchemaValidator.Validate(entity);

    public async Task<GameState?> GetActiveAsync(CancellationToken ct = default) =>
        await Collection.Find(x => x.Id == ActiveKey).FirstOrDefaultAsync(ct);

    public async Task SetActiveAsync(GameState state, CancellationToken ct = default)
    {
        state.Id = ActiveKey;
        await Collection.ReplaceOneAsync(x => x.Id == ActiveKey, state, new ReplaceOptions { IsUpsert = true }, ct);
    }
}