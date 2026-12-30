using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Services;

namespace SoloDnDVTT.Tests;

public class CombatServiceTests
{
    private readonly CombatService _combat = new();

    private static Character MakeChar(int hp, int maxHp = 20, int tempHp = 0) => new()
    {
        CurrentHp = hp,
        MaxHp = maxHp,
        TemporaryHp = tempHp
    };

    [Fact]
    public void ApplyDamage_TemporaryHpAbsorbsFirst()
    {
        var c = MakeChar(hp: 10, tempHp: 5);
        var outcome = _combat.ApplyDamage(c, 8);
        Assert.Equal(0, c.TemporaryHp);
        Assert.Equal(7, c.CurrentHp); // 8 damage - 5 absorbed = 3 to hp
        Assert.False(outcome.Died);
    }

    [Fact]
    public void ApplyDamage_DropsToZero_MarksDeathStart()
    {
        var c = MakeChar(hp: 5);
        var outcome = _combat.ApplyDamage(c, 10);
        Assert.Equal(0, c.CurrentHp);
        Assert.True(outcome.Died);
    }

    [Fact]
    public void ApplyDamage_Negative_Throws()
    {
        var c = MakeChar(hp: 5);
        Assert.Throws<ArgumentOutOfRangeException>(() => _combat.ApplyDamage(c, -1));
    }

    [Fact]
    public void Heal_CapsAtMaxHp()
    {
        var c = MakeChar(hp: 5, maxHp: 10);
        int healed = _combat.Heal(c, 8);
        Assert.Equal(10, c.CurrentHp);
        Assert.Equal(5, healed);
    }

    [Fact]
    public void RollDeathSave_Natural20_RestoresOneHp()
    {
        var c = MakeChar(hp: 0);
        var (resolved, stabilized, dead, natural) = _combat.RollDeathSave(c, new FakeRng(scripted: [20]));
        Assert.Equal(20, natural);
        Assert.Equal(1, c.CurrentHp);
        Assert.True(stabilized);
        Assert.False(dead);
        Assert.True(resolved);
    }

    [Fact]
    public void RollDeathSave_Natural1_CountsAsTwoFailures()
    {
        var c = MakeChar(hp: 0);
        _combat.RollDeathSave(c, new FakeRng(scripted: [1]));
        Assert.Equal(2, c.DeathSaveFailures);
    }

    [Fact]
    public void RollDeathSave_ThirdFailure_Kills()
    {
        var c = MakeChar(hp: 0);
        c.DeathSaveFailures = 2;
        var (_, _, dead, _) = _combat.RollDeathSave(c, new FakeRng(scripted: [5])); // roll < 10 => +1 failure
        Assert.True(dead);
    }

    [Fact]
    public void RollDeathSave_ThirdSuccess_Stabilizes()
    {
        var c = MakeChar(hp: 0);
        c.DeathSaveSuccesses = 2;
        var (_, stabilized, dead, _) = _combat.RollDeathSave(c, new FakeRng(scripted: [15])); // >= 10 => +1 success
        Assert.True(stabilized);
        Assert.False(dead);
    }

    [Fact]
    public void ApplyDamageToCombatant_DefeatsAtZero()
    {
        var m = new Combatant { CurrentHp = 7, MaxHp = 7 };
        Assert.False(_combat.ApplyDamageToCombatant(m, 6));
        Assert.True(_combat.ApplyDamageToCombatant(m, 6));
        Assert.Equal(0, m.CurrentHp);
    }
}