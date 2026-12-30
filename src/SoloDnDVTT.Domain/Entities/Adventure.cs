using MongoDB.Bson.Serialization.Attributes;

namespace SoloDnDVTT.Domain.Entities;

public sealed class Adventure : IEntity
{
    [BsonId]
    public string? Id { get; set; }

    public string CampaignId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>Recommended character level.</summary>
    public int RecommendedLevel { get; set; } = 1;

    /// <summary>The node the game starts at.</summary>
    public string StartNodeId { get; set; } = "";

    /// <summary>All nodes (scenes/encounters) of the adventure graph.</summary>
    public List<AdventureNode> Nodes { get; set; } = new();
}

/// <summary>A single scene/encounter node in an adventure (Virtual DM node).</summary>
public sealed class AdventureNode
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Narrative { get; set; } = "";
    public SituationType Situation { get; set; } = SituationType.Exploration;

    /// <summary>Monster ids instantiated as active combatants when the node is entered.</summary>
    public List<string> SpawnMonsterIds { get; set; } = new();

    /// <summary>Actions the player may take at this node.</summary>
    public List<ActionOption> Actions { get; set; } = new();
}

/// <summary>A valid player action at a node.</summary>
public sealed class ActionOption
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string Description { get; set; } = "";

    public CheckType Check { get; set; } = CheckType.None;

    /// <summary>Ability used for checks/attacks, e.g. "dex".</summary>
    public string Ability { get; set; } = "";

    /// <summary>Skill name for skill checks, e.g. "Perception".</summary>
    public string Skill { get; set; } = "";

    /// <summary>Difficulty class for checks/saves (0 = not applicable).</summary>
    public int Dc { get; set; }

    /// <summary>Weapon damage dice for attacks, e.g. "1d8". Empty uses ability-improvised.</summary>
    public string DamageDice { get; set; } = "";

    /// <summary>Spell id when this action casts a spell.</summary>
    public string? SpellId { get; set; }

    /// <summary>Spell slot level required (1-9).</summary>
    public int SpellLevel { get; set; } = 1;

    /// <summary>Only offered when this flag is set on the game state.</summary>
    public string? RequireFlag { get; set; }

    /// <summary>Transitions evaluated in order; first matching one wins.</summary>
    public List<Transition> Transitions { get; set; } = new();
}

/// <summary>Rule for moving from one node to another after an action resolves.</summary>
public sealed class Transition
{
    public TransitionCondition Condition { get; set; } = TransitionCondition.Always;

    /// <summary>Next node id. Null/empty ends the adventure (victory).</summary>
    public string? NextNodeId { get; set; }

    /// <summary>Effects applied when this transition fires.</summary>
    public NodeEffect Effect { get; set; } = new();
}

/// <summary>Mechanical and narrative side effects of a transition.</summary>
public sealed class NodeEffect
{
    /// <summary>Damage dealt to the player (after temp HP).</summary>
    public int PlayerDamage { get; set; }

    /// <summary>Healing applied to the player.</summary>
    public int PlayerHealing { get; set; }

    /// <summary>Temporary HP granted.</summary>
    public int TemporaryHp { get; set; }

    /// <summary>Gold awarded.</summary>
    public int GoldAward { get; set; }

    /// <summary>Item ids added to inventory.</summary>
    public List<string> GiveItemIds { get; set; } = new();

    /// <summary>Flags set when the effect fires.</summary>
    public List<string> SetFlags { get; set; } = new();

    /// <summary>Flags cleared when the effect fires.</summary>
    public List<string> ClearFlags { get; set; } = new();

    /// <summary>Append-only narrative added to the log when the effect fires.</summary>
    public string Narrative { get; set; } = "";
}