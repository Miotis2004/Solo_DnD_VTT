using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Services;

namespace SoloDnDVTT.Tests;

public class DiceServiceTests
{
    [Fact]
    public void Roll_SingleD20_ReturnsFaceInRange()
    {
        var dice = new DiceService(new FakeRng(defaultValue: 7));
        var result = dice.Roll("1d20");
        Assert.Equal(7, result.Total);
        Assert.Single(result.Dice);
    }

    [Fact]
    public void Roll_MultipleDiceWithModifier_SumsAndAddsMod()
    {
        var dice = new DiceService(new FakeRng(scripted: [4, 5]));
        var result = dice.Roll("2d6+3");
        Assert.Equal(12, result.Total); // 4 + 5 + 3
        Assert.Equal(2, result.Dice.Count);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("d20x")]
    [InlineData("")]
    [InlineData("1d1")]   // sides < 2
    [InlineData("0d6")]   // count < 1
    public void Roll_InvalidNotation_Throws(string notation)
    {
        var dice = new DiceService(new FakeRng());
        Assert.Throws<ArgumentException>(() => dice.Roll(notation));
    }

    [Fact]
    public void Roll_Advantage_KeepsHigherDie()
    {
        var dice = new DiceService(new FakeRng(scripted: [3, 15]));
        var result = dice.Roll("1d20", RollTactic.Advantage);
        Assert.Equal(15, result.Total);
        Assert.Equal(2, result.Dice.Count);
    }

    [Fact]
    public void Roll_Disadvantage_KeepsLowerDie()
    {
        var dice = new DiceService(new FakeRng(scripted: [15, 3]));
        var result = dice.Roll("1d20", RollTactic.Disadvantage);
        Assert.Equal(3, result.Total);
    }

    [Fact]
    public void Roll_AdvantageIgnoredOnNonD20()
    {
        // Advantage only applies to a single d20; a d6 should roll once and ignore the tactic.
        var dice = new DiceService(new FakeRng(scripted: [6]));
        var result = dice.Roll("1d6", RollTactic.Advantage);
        Assert.Equal(6, result.Total);
        Assert.Single(result.Dice);
    }

    [Fact]
    public void RollD20_Normal_RollsOnce()
    {
        var dice = new DiceService(new FakeRng(scripted: [11]));
        var result = dice.RollD20();
        Assert.Equal(11, result.Total);
        Assert.Single(result.Dice);
    }
}