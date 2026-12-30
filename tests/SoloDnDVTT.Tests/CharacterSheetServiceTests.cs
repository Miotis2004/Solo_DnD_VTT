using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Services;

namespace SoloDnDVTT.Tests;

public class CharacterSheetServiceTests
{
    private readonly CharacterSheetService _sheet = new();

    [Theory]
    [InlineData(1, 2)]
    [InlineData(4, 2)]
    [InlineData(5, 3)]
    [InlineData(8, 3)]
    [InlineData(9, 4)]
    [InlineData(16, 5)]
    [InlineData(17, 6)]
    [InlineData(20, 6)]
    public void ProficiencyBonus_FollowsLevelTable(int level, int expected) =>
        Assert.Equal(expected, _sheet.ProficiencyBonus(level));

    [Fact]
    public void CalculateMaxHp_Fighter1_Con16_Is13()
    {
        // d10 (10) + Con mod (+3) at level 1.
        Assert.Equal(13, _sheet.CalculateMaxHp("Fighter", 1, 16));
    }

    [Fact]
    public void CalculateMaxHp_Wizard1_Con15_Is8()
    {
        // d6 (6) + Con mod (+2) at level 1.
        Assert.Equal(8, _sheet.CalculateMaxHp("Wizard", 1, 15));
    }

    [Fact]
    public void CalculateMaxHp_Fighter5_Con16_Is49()
    {
        // 10 + 3 + 4 * (6 + 3) = 49.
        Assert.Equal(49, _sheet.CalculateMaxHp("Fighter", 5, 16));
    }

    [Fact]
    public void CalculateArmorClass_BasePlusDexPlusBonuses()
    {
        var c = new Character
        {
            Abilities = new AbilityScores { Dexterity = 16 },
            ArmorAcBonus = 1,
            EquipmentAcBonus = 2
        };
        // 10 + 3 (dex) + 1 + 2 = 16.
        Assert.Equal(16, _sheet.CalculateArmorClass(c));
    }

    [Fact]
    public void AttackBonus_AbilityModPlusProficiency()
    {
        var c = new Character { CharacterClass = "Fighter", Level = 1, Abilities = new AbilityScores { Strength = 16 } };
        // +3 (str) + 2 (prof) = +5.
        Assert.Equal(5, _sheet.AttackBonus(c, "str"));
    }

    [Fact]
    public void SpellSaveDc_Wizard1_Int16_Is13()
    {
        var c = new Character { CharacterClass = "Wizard", Level = 1, SpellcastingAbility = "int", Abilities = new AbilityScores { Intelligence = 16 } };
        // 8 + 2 (prof) + 3 (int) = 13.
        Assert.Equal(13, _sheet.SpellSaveDc(c));
    }

    [Fact]
    public void RefreshDerived_SetsHpHitDieAndDice()
    {
        var c = new Character { CharacterClass = "Fighter", Level = 3, Abilities = new AbilityScores { Constitution = 14 } };
        _sheet.RefreshDerived(c);
        Assert.Equal("d10", c.HitDie);
        Assert.Equal(3, c.HitDiceRemaining);
        // d10 + 2 + 2*(6+2) = 10+2+16 = 28.
        Assert.Equal(28, c.MaxHp);
        Assert.True(c.CurrentHp <= c.MaxHp);
    }

    [Fact]
    public void ClassProfile_UnknownClass_FallsBackToD8()
    {
        var (die, spell) = _sheet.ClassProfile("Mystery");
        Assert.Equal("d8", die);
        Assert.Equal("", spell);
    }
}