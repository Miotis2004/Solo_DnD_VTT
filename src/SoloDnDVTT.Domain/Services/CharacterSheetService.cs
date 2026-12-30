using SoloDnDVTT.Domain.Entities;

namespace SoloDnDVTT.Domain.Services;

/// <summary>Derived statistics per 5e SRD rules.</summary>
public sealed class CharacterSheetService
{
    /// <summary>Class hit die sizes (SRD core classes).</summary>
    private static readonly Dictionary<string, (string Die, string SpellAbility)> ClassTable =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Barbarian"] = ("d12", ""),
            ["Bard"] = ("d8", "cha"),
            ["Cleric"] = ("d8", "wis"),
            ["Druid"] = ("d8", "wis"),
            ["Fighter"] = ("d10", ""),
            ["Monk"] = ("d8", ""),
            ["Paladin"] = ("d10", "cha"),
            ["Ranger"] = ("d10", ""),
            ["Rogue"] = ("d8", ""),
            ["Sorcerer"] = ("d6", "cha"),
            ["Warlock"] = ("d8", "cha"),
            ["Wizard"] = ("d6", "int"),
        };

    /// <summary>Proficiency bonus: 2 at level 1-4, +1 every 4 levels after, max +6.</summary>
    public int ProficiencyBonus(int level) => 2 + (Math.Max(1, level) - 1) / 4;

    /// <summary>Looks up hit die and spellcasting ability for a class.</summary>
    public (string HitDie, string SpellAbility) ClassProfile(string characterClass) =>
        ClassTable.TryGetValue(characterClass, out var p) ? p : ("d8", "");

    /// <summary>
    /// Max HP: level 1 = max hit die + Con mod; each additional level =
    /// average hit die (die/2 rounded down + 1) + Con mod.
    /// </summary>
    public int CalculateMaxHp(string characterClass, int level, int constitutionScore)
    {
        var (die, _) = ClassProfile(characterClass);
        int dieSize = int.Parse(die.TrimStart('d'));
        int conMod = AbilityScores.Modifiers(constitutionScore);
        int avgPerLevel = dieSize / 2 + 1;
        return dieSize + conMod + (Math.Max(1, level) - 1) * (avgPerLevel + conMod);
    }

    /// <summary>Armor Class: 10 + Dex mod + armor bonus + shield bonus (EquipmentAcBonus).</summary>
    public int CalculateArmorClass(Character c) => 10 + c.Abilities.DexterityMod + c.ArmorAcBonus + c.EquipmentAcBonus;

    /// <summary>Initiative modifier = Dex mod.</summary>
    public int InitiativeModifier(Character c) => c.Abilities.DexterityMod;

    /// <summary>Melee attack bonus = ability mod + proficiency bonus.</summary>
    public int AttackBonus(Character c, string ability) =>
        c.Abilities.ModFor(ability) + ProficiencyBonus(c.Level);

    /// <summary>Spell save DC = 8 + prof + spellcasting ability mod.</summary>
    public int SpellSaveDc(Character c)
    {
        int mod = string.IsNullOrEmpty(c.SpellcastingAbility) ? 0 : c.Abilities.ModFor(c.SpellcastingAbility);
        return 8 + ProficiencyBonus(c.Level) + mod;
    }

    /// <summary>Spell attack bonus = prof + spellcasting ability mod.</summary>
    public int SpellAttackBonus(Character c)
    {
        int mod = string.IsNullOrEmpty(c.SpellcastingAbility) ? 0 : c.Abilities.ModFor(c.SpellcastingAbility);
        return ProficiencyBonus(c.Level) + mod;
    }

    /// <summary>Recomputes derived values on a character (HP pool, AC snapshot, hit dice).</summary>
    public void RefreshDerived(Character c)
    {
        var (die, spellAbility) = ClassProfile(c.CharacterClass);
        c.HitDie = die;
        if (!string.IsNullOrEmpty(spellAbility)) c.SpellcastingAbility ??= spellAbility;
        c.MaxHp = CalculateMaxHp(c.CharacterClass, c.Level, c.Abilities.Constitution);
        c.CurrentHp = Math.Min(c.CurrentHp, c.MaxHp);
        c.HitDiceRemaining = c.Level;
    }
}