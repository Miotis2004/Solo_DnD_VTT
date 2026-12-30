using SoloDnDVTT.Domain.Entities;

namespace SoloDnDVTT.Domain.Services;

/// <summary>Spell slot consumption and spell-related checks.</summary>
public sealed class SpellcastingService
{
    /// <summary>
    /// Attempts to consume a spell slot of the given level.
    /// Cantrips (level 0) never consume slots.
    /// </summary>
    public bool TryConsumeSlot(Character c, int level)
    {
        if (level <= 0) return true; // cantrip
        if (c.AvailableSpellSlot(level) <= 0) return false;
        c.SpellSlotsUsed[level] = c.SpellSlotsUsed.GetValueOrDefault(level) + 1;
        return true;
    }

    /// <summary>Refunds a slot (e.g. when a spell action cannot be completed).</summary>
    public void RefundSlot(Character c, int level)
    {
        if (level <= 0) return;
        if (c.SpellSlotsUsed.GetValueOrDefault(level) > 0)
            c.SpellSlotsUsed[level]--;
    }
}