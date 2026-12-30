using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Repositories;
using SoloDnDVTT.Domain.Services;

namespace SoloDnDVTT.Tests;

/// <summary>In-memory repository for any IEntity, used to isolate the engine from MongoDB.</summary>
public class InMemoryRepository<T> : IRepository<T> where T : class, IEntity
{
    protected readonly Dictionary<string, T> Store = new();

    public Task<T?> GetByIdAsync(string id, CancellationToken ct = default) =>
        Task.FromResult(Store.TryGetValue(id, out var e) ? e : null);

    public Task<List<T>> GetAllAsync(CancellationToken ct = default) =>
        Task.FromResult(Store.Values.ToList());

    public Task UpsertAsync(T entity, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(entity.Id))
            entity.Id = Guid.NewGuid().ToString("N");
        Store[entity.Id] = entity;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string id, CancellationToken ct = default)
    {
        Store.Remove(id);
        return Task.CompletedTask;
    }
}

public sealed class FakeCharacterRepository : InMemoryRepository<Character>, ICharacterRepository
{
    public Task<Character?> GetByNameAsync(string name, CancellationToken ct = default) =>
        Task.FromResult(Store.Values.FirstOrDefault(c =>
            string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)));
}

public sealed class FakeCampaignRepository : InMemoryRepository<Campaign>, ICampaignRepository
{
    public Task<Campaign?> GetByNameAsync(string name, CancellationToken ct = default) =>
        Task.FromResult(Store.Values.FirstOrDefault(c =>
            string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)));
}

public sealed class FakeAdventureRepository : InMemoryRepository<Adventure>, IAdventureRepository
{
    public Task<List<Adventure>> GetByCampaignAsync(string campaignId, CancellationToken ct = default) =>
        Task.FromResult(Store.Values.Where(a => a.CampaignId == campaignId).ToList());
}

public sealed class FakeNpcRepository : InMemoryRepository<Npc>, INpcRepository { }
public sealed class FakeMonsterRepository : InMemoryRepository<Monster>, IMonsterRepository { }
public sealed class FakeSpellRepository : InMemoryRepository<Spell>, ISpellRepository { }
public sealed class FakeItemRepository : InMemoryRepository<Item>, IItemRepository { }

public sealed class FakeGameStateRepository : InMemoryRepository<GameState>, IGameStateRepository
{
    public Task<GameState?> GetActiveAsync(CancellationToken ct = default) => GetByIdAsync("active", ct);

    public async Task SetActiveAsync(GameState state, CancellationToken ct = default)
    {
        state.Id = "active";
        await UpsertAsync(state, ct);
    }
}

/// <summary>
/// Deterministic RNG. Returns scripted values in order; once exhausted it falls back to a
/// clamped default so tests never hang or throw on unexpected rolls.
/// </summary>
public sealed class FakeRng : IRng
{
    private readonly Queue<int> _scripted;
    private readonly int _default;

    public FakeRng(int defaultValue = 10, IEnumerable<int>? scripted = null)
    {
        _default = defaultValue;
        _scripted = new Queue<int>(scripted ?? []);
    }

    public int Next(int sides) =>
        _scripted.Count > 0 ? Math.Clamp(_scripted.Dequeue(), 1, sides)
                            : Math.Clamp(_default, 1, sides);

    public void Push(int value) => _scripted.Enqueue(value);
}

/// <summary>Builds a fully-wired AdventureEngine over in-memory fakes for testing.</summary>
public sealed class EngineHarness
{
    public FakeAdventureRepository Adventures { get; } = new();
    public FakeCharacterRepository Characters { get; } = new();
    public FakeMonsterRepository Monsters { get; } = new();
    public FakeSpellRepository Spells { get; } = new();
    public FakeItemRepository Items { get; } = new();
    public FakeGameStateRepository GameStates { get; } = new();

    public FakeRng Rng { get; }
    public DiceService Dice { get; }

    public AdventureEngine Engine { get; }

    public EngineHarness(FakeRng? rng = null)
    {
        Rng = rng ?? new FakeRng();
        Dice = new DiceService(Rng);
        var checks = new CheckResolver();
        var combat = new CombatService();
        var sheet = new CharacterSheetService();
        var spellcasting = new SpellcastingService();
        var rest = new RestService(Dice, combat);
        Engine = new AdventureEngine(
            Adventures, Characters, Monsters, Spells, Items, GameStates,
            Dice, Rng, checks, combat, rest, spellcasting, sheet);
    }
}