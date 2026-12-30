using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Repositories;
using SoloDnDVTT.Domain.Services;
using SoloDnDVTT.Domain.Validation;
using SoloDnDVTT.UI.Services;

namespace SoloDnDVTT.UI.ViewModels;

public partial class PlayPageViewModel(
    ICharacterRepository characters,
    ICampaignRepository campaigns,
    IAdventureRepository adventures,
    IGameStateRepository gameStates,
    AdventureEngine engine,
    IDiceService dice,
    CharacterSheetService sheet,
    INavigationService navigation,
    ILogger<PlayPageViewModel> logger) : ObservableObject
{
    public ObservableCollection<Character> Characters { get; } = [];
    public ObservableCollection<Campaign> Campaigns { get; } = [];
    public ObservableCollection<Adventure> Adventures { get; } = [];

    [ObservableProperty] private Character? _selectedCharacter;
    [ObservableProperty] private Campaign? _selectedCampaign;
    [ObservableProperty] private Adventure? _selectedAdventure;
    [ObservableProperty] private GameState? _activeSession;

    // Character creation form.
    public ObservableCollection<string> Classes { get; } =
    [
        "Barbarian", "Bard", "Cleric", "Druid", "Fighter", "Monk",
        "Paladin", "Ranger", "Rogue", "Sorcerer", "Warlock", "Wizard"
    ];

    [ObservableProperty] private string _newName = "";
    [ObservableProperty] private string _selectedClass = "Fighter";
    [ObservableProperty] private int _newLevel = 1;
    [ObservableProperty] private int _str = 10;
    [ObservableProperty] private int _dex = 10;
    [ObservableProperty] private int _con = 10;
    [ObservableProperty] private int _int = 10;
    [ObservableProperty] private int _wis = 10;
    [ObservableProperty] private int _cha = 10;

    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private bool _statusVisible;
    [ObservableProperty] private bool _createExpanded;

    public bool HasActiveSession => ActiveSession is not null;

    partial void OnActiveSessionChanged(GameState? value) =>
        OnPropertyChanged(nameof(HasActiveSession));

    public async Task LoadAsync()
    {
        Characters.Clear();
        foreach (var c in await characters.GetAllAsync()) Characters.Add(c);

        Campaigns.Clear();
        foreach (var c in await campaigns.GetAllAsync()) Campaigns.Add(c);

        ActiveSession = await gameStates.GetActiveAsync();
        StatusMessage = ActiveSession is null
            ? "Select or create a character, then choose a campaign and adventure."
            : $"An unfinished session exists ({ActiveSession.AdventureId}). You can resume it below.";
    }

    /// <summary>Rolls 4d6 drop lowest for each ability score.</summary>
    [RelayCommand]
    private void RollAbilityScores()
    {
        Str = RollStat(); Dex = RollStat(); Con = RollStat();
        Int = RollStat(); Wis = RollStat(); Cha = RollStat();

        int RollStat()
        {
            var rolls = new List<int>();
            for (int i = 0; i < 4; i++) rolls.Add(dice.Roll("1d6").Total);
            rolls.Sort();
            rolls.RemoveAt(0);
            return rolls.Sum();
        }
    }

    [RelayCommand]
    private async Task CreateCharacterAsync()
    {
        try
        {
            var character = new Character
            {
                Name = NewName.Trim(),
                CharacterClass = SelectedClass,
                Level = Math.Clamp(NewLevel, 1, 20),
                Abilities = new AbilityScores { Strength = Str, Dexterity = Dex, Constitution = Con, Intelligence = Int, Wisdom = Wis, Charisma = Cha },
                ArmorAcBonus = 1, // leather armor
                EquipmentAcBonus = 0,
                Speed = 30,
                SkillProficiencies = ["Perception", "Acrobatics", "Athletics", "Investigation"],
                KnownSpells = ["spell-fire-bolt", "spell-magic-missile", "spell-cure-wounds"],
                SpellSlots = { [1] = 2 },
                Inventory =
                [
                    new InventoryEntry { ItemId = "item-longsword", Name = "Longsword", Quantity = 1 },
                    new InventoryEntry { ItemId = "item-potion-healing", Name = "Potion of Healing", Quantity = 1 }
                ],
                Gold = 25
            };

            sheet.RefreshDerived(character);
            character.CurrentHp = character.MaxHp;

            var validation = SchemaValidator.Validate(character);
            if (!validation.IsValid)
            {
                SetStatus("Cannot create character: " + string.Join("; ", validation.Errors), isError: true);
                return;
            }

            await characters.UpsertAsync(character);
            Characters.Add(character);
            SelectedCharacter = character;
            NewName = "";
            SetStatus($"Character '{character.Name}' the {character.CharacterClass} created!");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Character creation failed");
            SetStatus("Error: " + ex.Message, isError: true);
        }
    }

    partial void OnSelectedCampaignChanged(Campaign? value) => _ = LoadAdventuresAsync();

    private async Task LoadAdventuresAsync()
    {
        Adventures.Clear();
        SelectedAdventure = null;
        if (SelectedCampaign is null) return;
        foreach (var a in await adventures.GetByCampaignAsync(SelectedCampaign.Id!)) Adventures.Add(a);
    }

    [RelayCommand]
    private async Task StartAdventureAsync()
    {
        try
        {
            if (SelectedCharacter is null || SelectedAdventure is null)
            {
                SetStatus("Choose a character and an adventure first.", isError: true);
                return;
            }

            var state = await engine.StartAdventureAsync(SelectedCharacter.Id!, SelectedCampaign?.Id ?? SelectedAdventure.CampaignId, SelectedAdventure.Id!);
            navigation.NavigateToGame(state);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Starting adventure failed");
            SetStatus("Error: " + ex.Message, isError: true);
        }
    }

    [RelayCommand]
    private void ResumeSession()
    {
        if (ActiveSession is null) return;
        navigation.NavigateToGame(ActiveSession);
    }

    [RelayCommand]
    private async Task AbandonSessionAsync()
    {
        if (ActiveSession is null) return;
        await gameStates.DeleteAsync(ActiveSession.Id!);
        ActiveSession = null;
        SetStatus("Unfinished session abandoned.");
    }

    private void SetStatus(string message, bool isError = false)
    {
        StatusMessage = message;
        StatusVisible = true;
    }
}