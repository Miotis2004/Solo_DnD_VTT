using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Services;

namespace SoloDnDVTT.Tests;

public class SpellcastingServiceTests
{
    private readonly SpellcastingService _svc = new();

    private static Character MakeCaster() => new()
    {
        SpellSlots = { [1] = 2, [2] = 1 },
        SpellSlotsUsed = new()
    };

    [Fact]
    public void TryConsumeSlot_Cantrip_AlwaysTrue_NoSlotUsed()
    {
        var c = MakeCaster();
        Assert.True(_svc.TryConsumeSlot(c, 0));
        Assert.Equal(0, c.SpellSlotsUsed.GetValueOrDefault(0));
    }

    [Fact]
    public void TryConsumeSlot_Available_Consumes()
    {
        var c = MakeCaster();
        Assert.True(_svc.TryConsumeSlot(c, 1));
        Assert.Equal(1, c.SpellSlotsUsed[1]);
        Assert.Equal(1, c.AvailableSpellSlot(1));
    }

    [Fact]
    public void TryConsumeSlot_Exhausted_False()
    {
        var c = MakeCaster();
        _svc.TryConsumeSlot(c, 2);
        Assert.False(_svc.TryConsumeSlot(c, 2));
    }

    [Fact]
    public void TryConsumeSlot_UnknownLevel_False()
    {
        var c = MakeCaster();
        Assert.False(_svc.TryConsumeSlot(c, 5));
    }

    [Fact]
    public void RefundSlot_ReturnsSlot_NeverBelowZero()
    {
        var c = MakeCaster();
        _svc.TryConsumeSlot(c, 1);
        _svc.RefundSlot(c, 1);
        Assert.Equal(0, c.SpellSlotsUsed[1]);
        _svc.RefundSlot(c, 1); // no-op, must not go negative
        Assert.Equal(0, c.SpellSlotsUsed[1]);
    }
}