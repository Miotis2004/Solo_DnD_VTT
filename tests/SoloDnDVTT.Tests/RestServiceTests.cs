using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Services;

namespace SoloDnDVTT.Tests;

public class RestServiceTests
{
    private static (RestService Svc, Character Char) MakeRest(int scriptedDie)
    {
        var dice = new DiceService(new FakeRng(scripted: [scriptedDie]));
        var rest = new RestService(dice, new CombatService());
        var c = new Character
        {
            CharacterClass = "Fighter",
            Level = 3,
            HitDie = "d10",
            HitDiceRemaining = 3,
            CurrentHp = 5,
            MaxHp = 28,
            Abilities = new AbilityScores { Constitution = 16 }, // +3
            SpellSlots = { [1] = 2 },
            SpellSlotsUsed = { [1] = 1 },
            DeathSaveSuccesses = 1,
            DeathSaveFailures = 2
        };
        return (rest, c);
    }

    [Fact]
    public void ShortRest_SpendsHitDie_HealsDiePlusConMod()
    {
        var (rest, c) = MakeRest(scriptedDie: 6);
        int healed = rest.ShortRest(c, 1);
        Assert.Equal(9, healed);          // 6 (die) + 3 (Con mod)
        Assert.Equal(14, c.CurrentHp);    // 5 + 9
        Assert.Equal(2, c.HitDiceRemaining);
    }

    [Fact]
    public void ShortRest_NeverExceedsMaxHp()
    {
        var (rest, c) = MakeRest(scriptedDie: 10);
        c.CurrentHp = 25; // max 28
        int healed = rest.ShortRest(c, 3);
        Assert.Equal(28, c.CurrentHp);
        Assert.Equal(3, healed); // only 3 actually applied
    }

    [Fact]
    public void LongRest_FullRecoveryAndDiceRestore()
    {
        var (rest, c) = MakeRest(scriptedDie: 1);
        c.TemporaryHp = 5;
        rest.LongRest(c);
        Assert.Equal(c.MaxHp, c.CurrentHp);
        Assert.Equal(0, c.TemporaryHp);
        // Half of level (floor) => at least level/2 dice kept; we had 3 of 3.
        Assert.Equal(3, c.HitDiceRemaining);
    }

    [Fact]
    public void LongRest_ResetsSpellSlotsAndDeathSaves()
    {
        var (rest, c) = MakeRest(scriptedDie: 1);
        rest.LongRest(c);
        Assert.Equal(0, c.SpellSlotsUsed[1]);
        Assert.Equal(0, c.DeathSaveSuccesses);
        Assert.Equal(0, c.DeathSaveFailures);
    }
}