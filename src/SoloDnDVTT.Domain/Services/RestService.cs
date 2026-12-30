using SoloDnDVTT.Domain.Entities;

namespace SoloDnDVTT.Domain.Services;

/// <summary>Short and long rest mechanics.</summary>
public sealed class RestService
{
    private readonly IDiceService _dice;
    private readonly CombatService _combat;

    public RestService(IDiceService dice, CombatService combat)
    {
        _dice = dice;
        _combat = combat;
    }

    /// <summary>
    /// Short rest: the player spends up to `hitDiceToSpend` Hit Dice, rolling each
    /// (die + Con mod) to recover HP. Resets nothing else.
    /// </summary>
    public int ShortRest(Character c, int hitDiceToSpend)
    {
        int available = Math.Min(hitDiceToSpend, c.HitDiceRemaining);
        int healed = 0;
        for (int i = 0; i < available; i++)
        {
            if (c.CurrentHp >= c.MaxHp) break;
            int dieSize = int.Parse(c.HitDie.TrimStart('d'));
            var roll = _dice.Roll($"1d{dieSize}");
            healed += _combat.Heal(c, roll.Total + c.Abilities.ConstitutionMod);
        }
        c.HitDiceRemaining -= available;
        return healed;
    }

    /// <summary>
    /// Long rest: full HP recovery, half of total Hit Dice restored,
    /// all spell slots restored, death saves reset.
    /// </summary>
    public void LongRest(Character c)
    {
        c.CurrentHp = c.MaxHp;
        c.TemporaryHp = 0;
        c.HitDiceRemaining = Math.Max(c.HitDiceRemaining, c.Level / 2);
        foreach (var level in c.SpellSlots.Keys.ToList())
            c.SpellSlotsUsed[level] = 0;
        c.DeathSaveSuccesses = 0;
        c.DeathSaveFailures = 0;
    }
}