using MongoDB.Bson.Serialization.Attributes;

namespace SoloDnDVTT.Domain.Entities;

/// <summary>A monster stat block (SRD-style structured data).</summary>
public sealed class Monster : IEntity
{
    [BsonId]
    public string? Id { get; set; }

    public string Name { get; set; } = "";
    public string Size { get; set; } = "Medium";
    public string Type { get; set; } = "Humanoid";

    public int ArmorClass { get; set; }
    public int HitPoints { get; set; }
    public int Speed { get; set; } = 30;

    public AbilityScores Abilities { get; set; } = new();

    /// <summary>Challenge rating as a decimal (e.g. 0.125 for 1/8).</summary>
    public double ChallengeRating { get; set; }

    /// <summary>Primary attack name, e.g. "Scimitar".</summary>
    public string AttackName { get; set; } = "";

    /// <summary>Attack bonus applied to d20, e.g. 4.</summary>
    public int AttackBonus { get; set; }

    /// <summary>Damage dice, e.g. "1d6".</summary>
    public string DamageDice { get; set; } = "1d4";

    public string DamageType { get; set; } = "";

    /// <summary>Optional special abilities narrative.</summary>
    public string Notes { get; set; } = "";
}

/// <summary>A non-player character (social encounters, quest givers).</summary>
public sealed class Npc : IEntity
{
    [BsonId]
    public string? Id { get; set; }

    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
    public string Description { get; set; } = "";
    public string Personality { get; set; } = "";

    /// <summary>Campaign this NPC belongs to, if any.</summary>
    public string? CampaignId { get; set; }

    public List<string> DialogueLines { get; set; } = new();
}

/// <summary>A spell (SRD-style structured data).</summary>
public sealed class Spell : IEntity
{
    [BsonId]
    public string? Id { get; set; }

    public string Name { get; set; } = "";

    /// <summary>Spell level 0 = cantrip.</summary>
    public int Level { get; set; }

    public string School { get; set; } = "";
    public string CastingTime { get; set; } = "1 action";
    public string Range { get; set; } = "";
    public string Components { get; set; } = "";
    public string Duration { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>True if the spell requires an attack roll.</summary>
    public bool RequiresAttackRoll { get; set; }

    /// <summary>Damage dice, e.g. "1d10".</summary>
    public string DamageDice { get; set; } = "";

    /// <summary>Healing dice, e.g. "1d8".</summary>
    public string HealingDice { get; set; } = "";

    public string DamageType { get; set; } = "";

    /// <summary>Which ability modifies spell attack/damage, e.g. "int".</summary>
    public string SpellcastingAbility { get; set; } = "";
}

/// <summary>An item (weapon, armor, potion, gear).</summary>
public sealed class Item : IEntity
{
    [BsonId]
    public string? Id { get; set; }

    public string Name { get; set; } = "";
    public ItemKind Kind { get; set; } = ItemKind.Misc;
    public string Description { get; set; } = "";

    /// <summary>Gold purchase value (0 = not for sale).</summary>
    public int Cost { get; set; }

    /// <summary>Weight in pounds.</summary>
    public double Weight { get; set; }

    /// <summary>For weapons: damage dice, e.g. "1d8".</summary>
    public string DamageDice { get; set; } = "";

    /// <summary>For armor/shield: AC bonus granted.</summary>
    public int AcBonus { get; set; }

    /// <summary>For potions: healing dice, e.g. "2d4+2".</summary>
    public string HealingDice { get; set; } = "";
}