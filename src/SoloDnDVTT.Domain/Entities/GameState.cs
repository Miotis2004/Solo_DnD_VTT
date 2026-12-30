using MongoDB.Bson.Serialization.Attributes;

namespace SoloDnDVTT.Domain.Entities;

/// <summary>
/// Persisted save-state for a single-player game session. Tracks exactly where the
/// player is (campaign → adventure → node), the character snapshot, and active combatants.
/// </summary>
public sealed class GameState : IEntity
{
    [BsonId]
    public string? Id { get; set; }

    public string CharacterId { get; set; } = "";
    public string CampaignId { get; set; } = "";
    public string AdventureId { get; set; } = "";

    /// <summary>Current node. Null/empty when the adventure has ended.</summary>
    public string? CurrentNodeId { get; set; }

    /// <summary>Full character snapshot so a session is self-contained.</summary>
    public Character Character { get; set; } = new();

    /// <summary>Monsters currently engaged (instantiated from node spawns).</summary>
    public List<Combatant> ActiveCombatants { get; set; } = new();

    /// <summary>Free-form flags set by node effects (used for gating actions/branches).</summary>
    public List<string> Flags { get; set; } = new();

    /// <summary>Running narrative/log of what has happened.</summary>
    public List<LogEntry> Log { get; set; } = new();

    /// <summary>Adventure finished (victory or defeat).</summary>
    public bool IsFinished { get; set; }

    /// <summary>True when finished due to player defeat.</summary>
    public bool WasDefeated { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>A monster instance in active combat.</summary>
public sealed class Combatant
{
    public string Id { get; set; } = "";
    public string MonsterId { get; set; } = "";
    public string Name { get; set; } = "";
    public int ArmorClass { get; set; }
    public int CurrentHp { get; set; }
    public int MaxHp { get; set; }
    public int AttackBonus { get; set; }
    public string DamageDice { get; set; } = "";
    public string DamageType { get; set; } = "";
    public bool IsDefeated => CurrentHp <= 0;
}

/// <summary>One entry in the game log.</summary>
public sealed class LogEntry
{
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public LogKind Kind { get; set; } = LogKind.Narrative;
    public string Text { get; set; } = "";
}