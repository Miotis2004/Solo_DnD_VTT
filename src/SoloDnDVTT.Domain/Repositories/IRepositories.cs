using SoloDnDVTT.Domain.Entities;

namespace SoloDnDVTT.Domain.Repositories;

public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<List<T>> GetAllAsync(CancellationToken ct = default);
    Task UpsertAsync(T entity, CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
}

public interface ICharacterRepository : IRepository<Character>
{
    Task<Character?> GetByNameAsync(string name, CancellationToken ct = default);
}

public interface ICampaignRepository : IRepository<Campaign>
{
    Task<Campaign?> GetByNameAsync(string name, CancellationToken ct = default);
}

public interface IAdventureRepository : IRepository<Adventure>
{
    Task<List<Adventure>> GetByCampaignAsync(string campaignId, CancellationToken ct = default);
}

public interface IMonsterRepository : IRepository<Monster>;
public interface INpcRepository : IRepository<Npc>;
public interface ISpellRepository : IRepository<Spell>;
public interface IItemRepository : IRepository<Item>;
public interface IGameStateRepository : IRepository<GameState>
{
    /// <summary>The single active session (solo game).</summary>
    Task<GameState?> GetActiveAsync(CancellationToken ct = default);
    Task SetActiveAsync(GameState state, CancellationToken ct = default);
}