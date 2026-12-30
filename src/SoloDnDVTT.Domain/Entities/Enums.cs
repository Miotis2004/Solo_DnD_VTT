namespace SoloDnDVTT.Domain.Entities;

/// <summary>Kind of scene a node represents.</summary>
public enum SituationType
{
    Exploration,
    Combat,
    Social,
    Rest
}

/// <summary>How an action option is resolved.</summary>
public enum CheckType
{
    /// <summary>No roll; resolves immediately.</summary>
    None,
    /// <summary>d20 + ability modifier.</summary>
    AbilityCheck,
    /// <summary>d20 + ability modifier + proficiency if proficient in skill.</summary>
    SkillCheck,
    /// <summary>d20 + attack bonus vs target AC.</summary>
    Attack,
    /// <summary>d20 + ability modifier (+prof) vs DC set by an effect.</summary>
    SavingThrow,
    /// <summary>Short rest (spend Hit Dice to heal).</summary>
    ShortRest,
    /// <summary>Long rest (full recovery).</summary>
    LongRest
}

/// <summary>Roll with advantage/disadvantage.</summary>
public enum RollTactic
{
    Normal,
    Advantage,
    Disadvantage
}

/// <summary>Outcome condition attached to a transition.</summary>
public enum TransitionCondition
{
    /// <summary>The check succeeded (or action had no check).</summary>
    Success,
    /// <summary>The check failed.</summary>
    Failure,
    /// <summary>Always taken (lowest priority tie-breaker).</summary>
    Always,
    /// <summary>Only when the player character has died / failed death saves.</summary>
    PlayerDefeated
}

/// <summary>Severity/category of a game log entry.</summary>
public enum LogKind
{
    Narrative,
    Roll,
    Combat,
    System,
    Reward
}

/// <summary>Item categories used by items and inventory.</summary>
public enum ItemKind
{
    Weapon,
    Armor,
    Shield,
    Potion,
    Tool,
    Mount,
    Misc
}