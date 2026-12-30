using SoloDnDVTT.Domain.Entities;

namespace SoloDnDVTT.Domain.Services;

/// <summary>Abstract random number source so all rolls are testable.</summary>
public interface IRng
{
    /// <summary>Returns a uniform random integer in [1, sides].</summary>
    int Next(int sides);
}

/// <summary>Result of a dice roll expression.</summary>
public sealed record DiceRollResult(int Total, IReadOnlyList<int> Dice, string Notation, RollTactic Tactic);

public interface IDiceService
{
    /// <summary>Rolls a dice expression like "1d20", "2d6+3", "1d8+4".</summary>
    DiceRollResult Roll(string notation, RollTactic tactic = RollTactic.Normal);

    /// <summary>Rolls a d20 with advantage/disadvantage applied.</summary>
    DiceRollResult RollD20(RollTactic tactic = RollTactic.Normal);
}

/// <summary>Standard dice implementation. Notation: [count]d[sides][+/-mod].</summary>
public sealed class DiceService(IRng rng) : IDiceService
{
    private static readonly System.Text.RegularExpressions.Regex NotationRegex =
        new(@"^(?<count>\d*)d(?<sides>\d+)(?<mod>[+-]\d+)?$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    public DiceRollResult Roll(string notation, RollTactic tactic = RollTactic.Normal)
    {
        if (!NotationRegex.IsMatch(notation.Trim()))
            throw new ArgumentException($"Invalid dice notation: '{notation}'. Use formats like 1d20, 2d6+3.", nameof(notation));

        var match = NotationRegex.Match(notation.Trim());
        int count = int.Parse(match.Groups["count"].Success ? match.Groups["count"].Value : "1");
        int sides = int.Parse(match.Groups["sides"].Value);
        int mod = match.Groups["mod"].Success ? int.Parse(match.Groups["mod"].Value) : 0;

        if (count is < 1 or > 100) throw new ArgumentException("Dice count must be between 1 and 100.");
        if (sides is < 2 or > 1000) throw new ArgumentException("Dice sides must be between 2 and 1000.");

        var rolls = new List<int>();
        for (int i = 0; i < count; i++) rolls.Add(rng.Next(sides));

        int total = rolls.Sum() + mod;

        // Advantage/disadvantage only applies to d20 rolls: roll twice, keep high/low.
        if (tactic != RollTactic.Normal && sides == 20 && count == 1)
        {
            var second = rng.Next(sides);
            rolls.Add(second);
            total = Math.Max(rolls[0], rolls[1]) + mod;
            if (tactic == RollTactic.Disadvantage)
                total = Math.Min(rolls[0], rolls[1]) + mod;
        }

        return new DiceRollResult(total, rolls, notation, tactic);
    }

    public DiceRollResult RollD20(RollTactic tactic = RollTactic.Normal) => Roll("1d20", tactic);
}