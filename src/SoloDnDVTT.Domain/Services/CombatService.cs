using SoloDnDVTT.Domain.Entities;

namespace SoloDnDVTT.Domain.Services;

public sealed record DamageOutcome(int Applied, int Remaining, bool Died, bool DeathSaveOccurred);

/// <summary>Applies damage, temporary HP, and death saving throws.</summary>
public sealed class CombatService
{
    /// <summary>
    /// Applies damage to a character. Temporary HP absorbs first. If the character drops
    /// to 0 hp, death saving throws begin on subsequent combat rounds.
    /// </summary>
    public DamageOutcome ApplyDamage(Character c, int damage)
    {
        if (damage < 0) throw new ArgumentOutOfRangeException(nameof(damage));
        int remaining = damage;

        if (c.TemporaryHp > 0)
        {
            int absorbed = Math.Min(c.TemporaryHp, remaining);
            c.TemporaryHp -= absorbed;
            remaining -= absorbed;
        }

        c.CurrentHp = Math.Max(0, c.CurrentHp - remaining);
        bool died = c.CurrentHp <= 0;

        // Instant death at 0 hp from massive damage is ignored for simplicity;
        // death saves are rolled at the start of each following combat round.
        return new DamageOutcome(damage - remaining, c.CurrentHp, died, died);
    }

    /// <summary>Applies healing (cannot exceed max HP).</summary>
    public int Heal(Character c, int amount)
    {
        int before = c.CurrentHp;
        c.CurrentHp = Math.Min(c.MaxHp, c.CurrentHp + Math.Max(0, amount));
        return c.CurrentHp - before;
    }

    /// <summary>
    /// Rolls one death saving throw. Natural 20 restores 1 hp; natural 1 counts as two failures.
    /// Returns true when the character has stabilized (3 successes) or died (3 failures).
    /// </summary>
    public (bool Resolved, bool Stabilized, bool Dead, int Natural) RollDeathSave(Character c, IRng rng)
    {
        int natural = rng.Next(20);
        if (natural == 20)
        {
            c.CurrentHp = 1;
            c.DeathSaveSuccesses = 0;
            c.DeathSaveFailures = 0;
            return (true, true, false, natural);
        }

        if (natural == 1) c.DeathSaveFailures += 2;
        else if (natural >= 10) c.DeathSaveSuccesses++;
        else c.DeathSaveFailures++;

        bool dead = c.DeathSaveFailures >= 3;
        bool stabilized = c.DeathSaveSuccesses >= 3;
        return (dead || stabilized, stabilized, dead, natural);
    }

    /// <summary>Applies damage to a combatant; returns true if defeated.</summary>
    public bool ApplyDamageToCombatant(Combatant m, int damage)
    {
        m.CurrentHp = Math.Max(0, m.CurrentHp - Math.Max(0, damage));
        return m.CurrentHp <= 0;
    }
}