using System.Collections.ObjectModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Repositories;
using SoloDnDVTT.Domain.Validation;
using SoloDnDVTT.Domain.Services;
using SoloDnDVTT.Infrastructure;

namespace SoloDnDVTT.UI.ViewModels;

/// <summary>
/// Admin data ingestion: paste JSON for any entity type, validate, and persist to MongoDB.
/// </summary>
public partial class AdminPageViewModel(
    IMonsterRepository monsters,
    INpcRepository npcs,
    ISpellRepository spells,
    IItemRepository items,
    ICampaignRepository campaigns,
    IAdventureRepository adventures,
    ICharacterRepository characters,
    DataSeeder seeder,
    ILogger<AdminPageViewModel> logger) : ObservableObject
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    public ObservableCollection<string> EntityTypes { get; } =
    [
        "Monster", "NPC", "Spell", "Item", "Campaign", "Adventure", "Character"
    ];

    [ObservableProperty] private string _selectedEntityType = "Monster";
    [ObservableProperty] private string _jsonText = "";
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private Microsoft.UI.Xaml.Controls.InfoBarSeverity _statusSeverity =
        Microsoft.UI.Xaml.Controls.InfoBarSeverity.Informational;
    [ObservableProperty] private bool _statusVisible;
    [ObservableProperty] private string _countsText = "";

    public async Task LoadAsync() => await RefreshCountsAsync();

    private async Task RefreshCountsAsync()
    {
        try
        {
            CountsText =
                $"Monsters: {(await monsters.GetAllAsync()).Count}   " +
                $"NPCs: {(await npcs.GetAllAsync()).Count}   " +
                $"Spells: {await CountAsync(spells)}   " +
                $"Items: {await CountAsync(items)}   " +
                $"Campaigns: {await CountAsync(campaigns)}   " +
                $"Adventures: {await CountAsync(adventures)}   " +
                $"Characters: {await CountAsync(characters)}";
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not reach MongoDB");
            CountsText = "MongoDB unreachable: " + ex.Message;
        }
    }

    private static async Task<int> CountAsync<T>(IRepository<T> repo) where T : class =>
        (await repo.GetAllAsync()).Count;

    [RelayCommand]
    private async Task IngestAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(JsonText))
            {
                ShowStatus("Paste JSON first.", isError: true);
                return;
            }

            string message = SelectedEntityType switch
            {
                "Monster" => await UpsertAsync(JsonSerializer.Deserialize<Monster>(JsonText, JsonOptions), monsters, SchemaValidator.Validate),
                "NPC" => await UpsertAsync(JsonSerializer.Deserialize<Npc>(JsonText, JsonOptions), npcs, SchemaValidator.Validate),
                "Spell" => await UpsertAsync(JsonSerializer.Deserialize<Spell>(JsonText, JsonOptions), spells, SchemaValidator.Validate),
                "Item" => await UpsertAsync(JsonSerializer.Deserialize<Item>(JsonText, JsonOptions), items, SchemaValidator.Validate),
                "Campaign" => await UpsertAsync(JsonSerializer.Deserialize<Campaign>(JsonText, JsonOptions), campaigns, SchemaValidator.Validate),
                "Adventure" => await UpsertAsync(JsonSerializer.Deserialize<Adventure>(JsonText, JsonOptions), adventures, SchemaValidator.Validate),
                "Character" => await UpsertAsync(JsonSerializer.Deserialize<Character>(JsonText, JsonOptions), characters, SchemaValidator.Validate),
                _ => throw new InvalidOperationException("Unknown entity type.")
            };

            ShowStatus(message);
            await RefreshCountsAsync();
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "JSON parse failed");
            ShowStatus("Invalid JSON: " + ex.Message, isError: true);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ingestion failed");
            ShowStatus(ex.Message, isError: true);
        }
    }

    private static async Task<string> UpsertAsync<T>(T? entity, IRepository<T> repo, Func<T, ValidationResult> validate) where T : class
    {
        if (entity is null) throw new InvalidOperationException("JSON did not deserialize to the selected entity type.");
        var validation = validate(entity);
        if (!validation.IsValid)
            throw new InvalidOperationException("Schema validation failed: " + string.Join("; ", validation.Errors));
        await repo.UpsertAsync(entity);
        return $"Saved {typeof(T).Name} '{(entity is IEntity e ? e.Id : "")}'.";
    }

    [RelayCommand]
    private async Task SeedDatabaseAsync()
    {
        try
        {
            await seeder.SeedAsync();
            ShowStatus("Seed complete (skipped if data already exists).");
            await RefreshCountsAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Seeding failed");
            ShowStatus("Seed failed: " + ex.Message, isError: true);
        }
    }

    [RelayCommand]
    private Task RefreshAsync() => RefreshCountsAsync();

    private void ShowStatus(string message, bool isError = false)
    {
        StatusMessage = message;
        StatusSeverity = isError
            ? Microsoft.UI.Xaml.Controls.InfoBarSeverity.Error
            : Microsoft.UI.Xaml.Controls.InfoBarSeverity.Success;
        StatusVisible = true;
    }
}