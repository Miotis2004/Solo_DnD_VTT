using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Services;

namespace SoloDnDVTT.Tests;

public class CheckResolverTests
{
    private readonly CheckResolver _resolver = new();

    [Fact]
    public void Resolve_MeetsDc_Success()
    {
        var r = _resolver.Resolve(15, 2, 15); // 15+2=17 >= 15
        Assert.True(r.Success);
        Assert.False(r.CriticalSuccess);
        Assert.False(r.CriticalFailure);
    }

    [Fact]
    public void Resolve_BelowDc_Failure()
    {
        var r = _resolver.Resolve(10, 0, 11);
        Assert.False(r.Success);
    }

    [Fact]
    public void Resolve_Natural20_CriticalSuccessEvenBelowDc()
    {
        var r = _resolver.Resolve(20, 0, 25);
        Assert.True(r.CriticalSuccess);
        Assert.True(r.Success);
    }

    [Fact]
    public void Resolve_Natural1_CriticalFailureEvenAboveDc()
    {
        var r = _resolver.Resolve(1, 5, 3); // total 6 would pass, but nat 1 fails
        Assert.True(r.CriticalFailure);
        Assert.False(r.Success);
    }

    [Fact]
    public void Resolve_AutoSucceedDisabled_Natural20NotAutomatic()
    {
        var r = _resolver.Resolve(20, 0, 25, autoSucceedOn20: false);
        Assert.False(r.CriticalSuccess);
        Assert.False(r.Success);
    }

    [Fact]
    public void ResolveForCharacter_SkillProficiencyAddsProficiency()
    {
        var c = new Character
        {
            Level = 1,
            Abilities = new AbilityScores { Wisdom = 12 }, // +1
            SkillProficiencies = ["Perception"]
        };
        // Wis +1, prof +2 => +3. Roll 12 => total 15 vs DC 14 => success.
        var r = _resolver.ResolveForCharacter(c, CheckType.SkillCheck, "wis", "Perception", 14, 12);
        Assert.Equal(15, r.Total);
        Assert.True(r.Success);
    }
}