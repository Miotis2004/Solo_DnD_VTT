using SoloDnDVTT.Domain.Entities;

namespace SoloDnDVTT.Domain.Services;

public sealed record CheckResult(int Natural, int Total, int Dc, bool Success, bool CriticalSuccess, bool CriticalFailure);

/// <summary>Resolves d20 checks against difficulty classes per 5e rules.</summary>
public sealed class CheckResolver
{
    /// <summary>
    /// Resolves a check: total = natural roll + modifier (+ proficiency if skilled).
    /// Natural 20 is a critical success, natural 1 a critical failure (auto fail on attacks
    /// is handled by the combat engine).
    /// </summary>
    public CheckResult Resolve(int naturalRoll, int modifier, int dc, bool autoSucceedOn20 = true, bool autoFailOn1 = true)
    {
        int total = naturalRoll + modifier;
        bool criticalSuccess = autoSucceedOn20 && naturalRoll == 20;
        bool criticalFailure = autoFailOn1 && naturalRoll == 1;
        bool success = criticalSuccess || (total >= dc && !criticalFailure);
        return new CheckResult(naturalRoll, total, dc, success, criticalSuccess, criticalFailure);
    }

    /// <summary>Resolves a skill/ability check against a character.</summary>
    public CheckResult ResolveForCharacter(Character c, CheckType check, string ability, string skill, int dc, int naturalRoll)
    {
        int mod = c.Abilities.ModFor(ability);
        if (check == CheckType.SkillCheck && c.SkillProficiencies.Contains(skill, StringComparer.OrdinalIgnoreCase))
            mod += new CharacterSheetService().ProficiencyBonus(c.Level);

        return Resolve(naturalRoll, mod, dc);
    }
}