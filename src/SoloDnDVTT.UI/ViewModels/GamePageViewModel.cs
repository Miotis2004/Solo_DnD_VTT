using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Services;
using SoloDnDVTT.UI.Services;

namespace SoloDnDVTT.UI.ViewModels;

/// <summary>An action button in the Actions card.</summary>
public sealed class ActionItem(AvailableAction action)
{
    public AvailableAction Action { get; } = action;
    public string Label => action.Label;
    public string Description => action.Description;
    public bool RequiresRoll => action.RequiresRoll;
}

/// <summary>
/// ViewModel for the 4-card game layout: Virtual DM, Character Sheet, Dice, Actions.
/// </summary>
public partial class GamePageViewModel(
    AdventureEngine engine,
    IDiceService dice,
    CharacterSheetService sheet,
    INavigationService navigation,
    ILogger<GamePageViewModel> logger) : ObservableObject
{
    private GameState _state = null!;

    // --- Virtual DM card ---
    [ObservableProperty] private string _nodeTitle = "";
    [ObservableProperty] private string _narrative = "";
    [ObservableProperty] private string _prompt = "";
    public ObservableCollection<string> Log { get; } = [];

    // --- Actions card ---
    public ObservableCollection<ActionItem> Actions { get; } = [];
    [ObservableProperty] private ActionItem? _selectedAction;

    // --- Dice card ---
    public ObservableCollection<string> DiceOptions { get; } = ["d4", "d6", "d8", "d10", "d12", "d20", "d100"];
    [ObservableProperty] private string _selectedDie = "d20";
    public ObservableCollection<string> Tactics { get; } = ["Normal", "Advantage", "Disadvantage"];
    [ObservableProperty] private string _selectedTactic = "Normal";
    [ObservableProperty] private string _lastRoll = "";
    public ObservableCollection<string> DiceHistory { get; } = [];

    // --- Character sheet card ---
    [ObservableProperty] private string _characterSummary = "";
    [ObservableProperty] private string _hpText = "";
    [ObservableProperty] private string _abilitiesText = "";
    [ObservableProperty] private string _spellSlotsText = "";
    [ObservableProperty] private string _inventoryText = "";
    [ObservableProperty] private string _enemiesText = "";

    public bool HasEnemies => !string.IsNullOrEmpty(EnemiesText);

    partial void OnEnemiesTextChanged(string value) => OnPropertyChanged(nameof(HasEnemies));

    [ObservableProperty] private bool _isFinished;
    [ObservableProperty] private string _finishText = "";

    public void Initialize(GameState state)
    {
        _state = state;
        Log.Clear();
        foreach (var entry in state.Log) Log.Add(Format(entry));
        Refresh();
    }

    private static string Format(LogEntry entry) => entry.Text;

    /// <summary>Refreshes every bound surface from the current game state.</summary>
    private void Refresh()
    {
        var c = _state.Character;

        NodeTitle = "";
        Narrative = "";
        if (!string.IsNullOrEmpty(_state.CurrentNodeId))
        {
            var narratives = _state.Log.Where(l => l.Kind == LogKind.Narrative).ToList();
            var last = narratives.LastOrDefault();
            if (last is not null)
            {
                Narrative = last.Text;
                var bracket = last.Text.IndexOf(']');
                if (bracket > 2 && last.Text.StartsWith('['))
                    NodeTitle = last.Text[1..bracket];
            }
        }

        // Character sheet.
        CharacterSummary = $"{c.Name} — Level {c.Level} {c.CharacterClass}";
        var ac = sheet.CalculateArmorClass(c);
        HpText = $"HP: {c.CurrentHp}/{c.MaxHp}" + (c.TemporaryHp > 0 ? $" (+{c.TemporaryHp} temp)" : "") + $"   AC: {ac}   Speed: {c.Speed} ft";
        AbilitiesText =
            $"STR {c.Abilities.Strength} ({Sign(c.Abilities.StrengthMod)})   " +
            $"DEX {c.Abilities.Dexterity} ({Sign(c.Abilities.DexterityMod)})   " +
            $"CON {c.Abilities.Constitution} ({Sign(c.Abilities.ConstitutionMod)})\n" +
            $"INT {c.Abilities.Intelligence} ({Sign(c.Abilities.IntelligenceMod)})   " +
            $"WIS {c.Abilities.Wisdom} ({Sign(c.Abilities.WisdomMod)})   " +
            $"CHA {c.Abilities.Charisma} ({Sign(c.Abilities.CharismaMod)})\n" +
            $"Proficiency +{sheet.ProficiencyBonus(c.Level)}   Gold: {c.Gold}";
        SpellSlotsText = c.SpellSlots.Count == 0
            ? "No spellcasting"
            : string.Join("   ", c.SpellSlots.Keys.OrderBy(k => k)
                .Select(l => $"Lvl {l}: {c.AvailableSpellSlot(l)}/{c.SpellSlots[l]}"));
        InventoryText = c.Inventory.Count == 0
            ? "Empty"
            : string.Join(", ", c.Inventory.Select(i => $"{i.Name} x{i.Quantity}"));

        EnemiesText = _state.ActiveCombatants.Count == 0
            ? ""
            : "Enemies: " + string.Join(", ", _state.ActiveCombatants
                .Select(m => m.IsDefeated ? $"{m.Name} (defeated)" : $"{m.Name} (HP {m.CurrentHp}/{m.MaxHp})"));

        if ((c.CurrentHp <= 0 || c.DeathSaveFailures > 0) && !string.IsNullOrEmpty(_state.CurrentNodeId))
            HpText += $"   Death saves: {c.DeathSaveSuccesses}\u2713 / {c.DeathSaveFailures}\u2717";

        _ = RefreshActionsAsync();

        IsFinished = _state.IsFinished;
        if (_state.IsFinished)
        {
            FinishText = _state.WasDefeated
                ? "Your character has fallen. The adventure ends in defeat."
                : "Adventure complete! Well played.";
        }

        Prompt = "";
        SelectedAction = null;
    }

    private async Task RefreshActionsAsync()
    {
        Actions.Clear();
        if (_state.IsFinished) return;
        try
        {
            foreach (var a in await engine.GetAvailableActionsAsync(_state))
                Actions.Add(new ActionItem(a));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to load actions");
        }
    }

    private static string Sign(int v) => v >= 0 ? $"+{v}" : $"{v}";

    // --- Commands ---

    /// <summary>Player picked an action. Roll-required actions wait for a d20 roll.</summary>
    [RelayCommand]
    private async Task ChooseActionAsync(ActionItem? item)
    {
        if (item is null || _state.IsFinished) return;

        if (item.RequiresRoll)
        {
            SelectedAction = item;
            Prompt = $"Roll a d20 below to resolve: {item.Label}";
            return;
        }

        await ResolveAsync(item, naturalRoll: null);
    }

    /// <summary>Dice card: rolls a die. If an action is pending, its d20 roll resolves the action.</summary>
    [RelayCommand]
    private async Task RollDiceAsync(string? die)
    {
        if (!string.IsNullOrEmpty(die)) SelectedDie = die;

        var tactic = SelectedTactic switch
        {
            "Advantage" => RollTactic.Advantage,
            "Disadvantage" => RollTactic.Disadvantage,
            _ => RollTactic.Normal
        };

        try
        {
            if (SelectedAction is not null)
            {
                // The pending action needs a d20; roll it (with tactic) and hand it to the engine.
                var roll = dice.RollD20(tactic);
                LastRoll = $"d20: {roll.Total} ({string.Join(",", roll.Dice)}){(tactic == RollTactic.Advantage ? " [adv]" : tactic == RollTactic.Disadvantage ? " [dis]" : "")}";
                AddHistory(LastRoll);

                var pending = SelectedAction;
                SelectedAction = null;
                await ResolveAsync(pending, roll.Total);
                return;
            }

            // Free roll (flavor / table use).
            var result = dice.Roll($"1{SelectedDie}");
            LastRoll = $"{SelectedDie}: {result.Total} ({string.Join(",", result.Dice)})";
            AddHistory(LastRoll);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Dice roll failed");
            Prompt = "Dice error: " + ex.Message;
        }
    }

    private void AddHistory(string entry)
    {
        DiceHistory.Insert(0, entry);
        while (DiceHistory.Count > 20) DiceHistory.RemoveAt(DiceHistory.Count - 1);
    }

    private async Task ResolveAsync(ActionItem item, int? naturalRoll)
    {
        try
        {
            var tactic = SelectedTactic switch
            {
                "Advantage" => RollTactic.Advantage,
                "Disadvantage" => RollTactic.Disadvantage,
                _ => RollTactic.Normal
            };

            var resolution = await engine.ResolveActionAsync(_state, item.Action.Id, naturalRoll, tactic);
            _state = resolution.State;

            // Surface only the newest log lines.
            foreach (var entry in _state.Log.Skip(Math.Max(0, Log.Count)).Take(50))
                Log.Add(Format(entry));

            Refresh();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Action resolution failed");
            Prompt = "Error: " + ex.Message;
        }
    }

    [RelayCommand]
    private void BackToMenu() => navigation.NavigateToPlay();
}