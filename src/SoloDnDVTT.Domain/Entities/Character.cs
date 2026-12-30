using MongoDB.Bson.Serialization.Attributes;

namespace SoloDnDVTT.Domain.Entities;

/// <summary>A player character (5e SRD based, deterministic rules only).</summary>
public sealed class Character : IEntity
{
    [BsonId]
    public string? Id { get; set; }

    public string Name { get; set; } = "";
    public string CharacterClass { get; set; } = "";
    public int Level { get; set; } = 1;

    /// <summary>Hit die size for the class, e.g. "d10".</summary>
    public string HitDie { get; set; } = "d8";

    /// <summary>Remaining Hit Dice available for short rests.</summary>
    public int HitDiceRemaining { get; set; }

    public AbilityScores Abilities { get; set; } = new();

    public int CurrentHp { get; set; }
    public int MaxHp { get; set; }
    public int TemporaryHp { get; set; }

    /// <summary>Flat AC bonus from worn armor/shield (equipment). Base 10 + Dex is added by the rules engine.</summary>
    public int EquipmentAcBonus { get; set; }

    /// <summary>Base armor category bonus, if any (e.g. studded leather = 2).</summary>
    public int ArmorAcBonus { get; set; }

    public int Speed { get; set; } = 30;

    public List<string> Languages { get; set; } = new();
    public List<string> SkillProficiencies { get; set; } = new();
    public List<string> SavingThrowProficiencies { get; set; } = new();

    /// <summary>Ability used for spellcasting, e.g. "int" (null for non-casters).</summary>
    public string? SpellcastingAbility { get; set; }

    /// <summary>Spell ids known/prepared.</summary>
    public List<string> KnownSpells { get; set; } = new();

    /// <summary>Max spell slots per level (1-9).</summary>
    public Dictionary<int, int> SpellSlots { get; set; } = new();

    /// <summary>Spell slots consumed per level (1-9).</summary>
    public Dictionary<int, int> SpellSlotsUsed { get; set; } = new();

    public List<InventoryEntry> Inventory { get; set; } = new();
    public int Gold { get; set; }

    // Death saving throws (only meaningful at 0 hp).
    public int DeathSaveSuccesses { get; set; }
    public int DeathSaveFailures { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public int AvailableSpellSlot(int level) =>
        SpellSlots.TryGetValue(level, out var max)
            ? max - SpellSlotsUsed.GetValueOrDefault(level)
            : 0;
}

/// <summary>One stack of items in the character inventory.</summary>
public sealed class InventoryEntry
{
    /// <summary>Optional reference to the Item document.</summary>
    public string? ItemId { get; set; }
    public string Name { get; set; } = "";
    public int Quantity { get; set; } = 1;
}