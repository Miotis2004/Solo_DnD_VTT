namespace SoloDnDVTT.Domain.Entities;

/// <summary>The six core ability scores (5e SRD standard array values 1-30).</summary>
public sealed class AbilityScores
{
    public int Strength { get; set; } = 10;
    public int Dexterity { get; set; } = 10;
    public int Constitution { get; set; } = 10;
    public int Intelligence { get; set; } = 10;
    public int Wisdom { get; set; } = 10;
    public int Charisma { get; set; } = 10;

    public int StrengthMod => Modifiers(Strength);
    public int DexterityMod => Modifiers(Dexterity);
    public int ConstitutionMod => Modifiers(Constitution);
    public int IntelligenceMod => Modifiers(Intelligence);
    public int WisdomMod => Modifiers(Wisdom);
    public int CharismaMod => Modifiers(Charisma);

    /// <summary>5e ability modifier: floor((score - 10) / 2).</summary>
    public static int Modifiers(int score) => (score - 10) / 2;

    /// <summary>Returns the modifier for an ability named "str"/"strength" etc.</summary>
    public int ModFor(string? ability) => ability?.Trim().ToLowerInvariant() switch
    {
        "str" or "strength" => StrengthMod,
        "dex" or "dexterity" => DexterityMod,
        "con" or "constitution" => ConstitutionMod,
        "int" or "intelligence" => IntelligenceMod,
        "wis" or "wisdom" => WisdomMod,
        "cha" or "charisma" => CharismaMod,
        _ => 0
    };

    /// <summary>Validates scores are within the mechanical range (1..30).</summary>
    public bool IsValid() => Strength is >= 1 and <= 30
                             && Dexterity is >= 1 and <= 30
                             && Constitution is >= 1 and <= 30
                             && Intelligence is >= 1 and <= 30
                             && Wisdom is >= 1 and <= 30
                             && Charisma is >= 1 and <= 30;
}