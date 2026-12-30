using SoloDnDVTT.Domain.Entities;

namespace SoloDnDVTT.Domain.Validation;

public sealed record ValidationResult(bool IsValid, IReadOnlyList<string> Errors)
{
    public static ValidationResult Ok() => new(true, []);
    public static ValidationResult Fail(params string[] errors) => new(false, errors);
}

/// <summary>
/// Strict schema validation enforced before documents are saved (repositories and
/// the admin JSON ingestion both call through here).
/// </summary>
public static class SchemaValidator
{
    public static ValidationResult Validate(Character c)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(c.Name)) errors.Add("Name is required.");
        if (string.IsNullOrWhiteSpace(c.CharacterClass)) errors.Add("CharacterClass is required.");
        if (c.Level is < 1 or > 20) errors.Add("Level must be between 1 and 20.");
        if (!c.Abilities.IsValid()) errors.Add("Ability scores must be between 1 and 30.");
        if (c.CurrentHp < 0) errors.Add("CurrentHp cannot be negative.");
        if (c.MaxHp <= 0) errors.Add("MaxHp must be positive.");
        if (c.Gold < 0) errors.Add("Gold cannot be negative.");
        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail([.. errors]);
    }

    public static ValidationResult Validate(Campaign c)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(c.Name)) errors.Add("Name is required.");
        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail([.. errors]);
    }

    public static ValidationResult Validate(Adventure a)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(a.Name)) errors.Add("Name is required.");
        if (string.IsNullOrWhiteSpace(a.CampaignId)) errors.Add("CampaignId is required.");
        if (a.Nodes.Count == 0) errors.Add("At least one node is required.");
        if (a.Nodes.Any(n => string.IsNullOrWhiteSpace(n.Id))) errors.Add("All nodes require an Id.");
        if (a.Nodes.Select(n => n.Id).Distinct().Count() != a.Nodes.Count) errors.Add("Node ids must be unique.");
        if (!string.IsNullOrEmpty(a.StartNodeId) && a.Nodes.All(n => n.Id != a.StartNodeId))
            errors.Add("StartNodeId does not match any node.");
        var nodeIds = a.Nodes.Select(n => n.Id).ToHashSet();
        foreach (var node in a.Nodes)
        foreach (var action in node.Actions)
        {
            if (string.IsNullOrWhiteSpace(action.Label)) errors.Add($"Node '{node.Id}': action without label.");
            foreach (var t in action.Transitions)
                if (!string.IsNullOrEmpty(t.NextNodeId) && !nodeIds.Contains(t.NextNodeId!))
                    errors.Add($"Node '{node.Id}' action '{action.Label}': transition targets unknown node '{t.NextNodeId}'.");
        }
        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail([.. errors]);
    }

    public static ValidationResult Validate(Monster m)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(m.Name)) errors.Add("Name is required.");
        if (m.ArmorClass is < 1 or > 40) errors.Add("ArmorClass must be between 1 and 40.");
        if (m.HitPoints <= 0) errors.Add("HitPoints must be positive.");
        if (!m.Abilities.IsValid()) errors.Add("Ability scores must be between 1 and 30.");
        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail([.. errors]);
    }

    public static ValidationResult Validate(Npc n)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(n.Name)) errors.Add("Name is required.");
        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail([.. errors]);
    }

    public static ValidationResult Validate(Spell s)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(s.Name)) errors.Add("Name is required.");
        if (s.Level is < 0 or > 9) errors.Add("Level must be between 0 and 9.");
        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail([.. errors]);
    }

    public static ValidationResult Validate(Item i)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(i.Name)) errors.Add("Name is required.");
        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail([.. errors]);
    }

    public static ValidationResult Validate(GameState gs)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(gs.CharacterId)) errors.Add("CharacterId is required.");
        if (string.IsNullOrWhiteSpace(gs.CampaignId)) errors.Add("CampaignId is required.");
        if (string.IsNullOrWhiteSpace(gs.AdventureId)) errors.Add("AdventureId is required.");
        var charResult = Validate(gs.Character);
        errors.AddRange(charResult.Errors);
        return errors.Count == 0 ? ValidationResult.Ok() : ValidationResult.Fail([.. errors]);
    }
}