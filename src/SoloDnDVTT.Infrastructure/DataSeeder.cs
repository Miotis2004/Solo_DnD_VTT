using Microsoft.Extensions.Logging;
using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Repositories;

namespace SoloDnDVTT.Infrastructure;

/// <summary>
/// Seeds initial SRD-based test data on first run: 1 campaign, 2 adventures,
/// monsters (Goblin, Skeleton), spells, items, and NPCs. Idempotent — only seeds
/// when the database is empty.
/// </summary>
public sealed class DataSeeder(
    ICampaignRepository campaigns,
    IAdventureRepository adventures,
    IMonsterRepository monsters,
    ISpellRepository spells,
    IItemRepository items,
    INpcRepository npcs,
    ILogger<DataSeeder> logger)
{
    public const string CampaignId = "campaign-lost-mines-test";
    public const string AdventureGoblinsId = "adv-goblin-ambush";
    public const string AdventureCryptId = "adv-crypt-of-bones";

    public async Task SeedAsync(CancellationToken ct = default)
    {
        var existing = await campaigns.GetAllAsync(ct);
        if (existing.Count > 0)
        {
            logger.LogInformation("Database already contains {Count} campaigns; skipping seed.", existing.Count);
            return;
        }

        logger.LogInformation("Seeding SRD test data...");

        await SeedMonstersAsync(ct);
        await SeedSpellsAsync(ct);
        await SeedItemsAsync(ct);
        await SeedNpcsAsync(ct);
        await SeedCampaignAsync(ct);

        logger.LogInformation("Seed complete.");
    }

    private async Task SeedMonstersAsync(CancellationToken ct)
    {
        await monsters.UpsertAsync(new Monster
        {
            Id = "monster-goblin",
            Name = "Goblin",
            Size = "Small",
            Type = "Humanoid (Goblinoid)",
            ArmorClass = 15,
            HitPoints = 7,
            Speed = 30,
            Abilities = new AbilityScores { Strength = 8, Dexterity = 14, Constitution = 10, Intelligence = 10, Wisdom = 8, Charisma = 8 },
            ChallengeRating = 0.25,
            AttackName = "Scimitar",
            AttackBonus = 4,
            DamageDice = "1d6+2",
            DamageType = "Slashing",
            Notes = "Nimble Escape: can disengage or hide as a bonus action."
        }, ct);

        await monsters.UpsertAsync(new Monster
        {
            Id = "monster-skeleton",
            Name = "Skeleton",
            Size = "Medium",
            Type = "Undead",
            ArmorClass = 13,
            HitPoints = 13,
            Speed = 30,
            Abilities = new AbilityScores { Strength = 10, Dexterity = 14, Constitution = 15, Intelligence = 6, Wisdom = 8, Charisma = 5 },
            ChallengeRating = 0.25,
            AttackName = "Shortsword",
            AttackBonus = 4,
            DamageDice = "1d6+2",
            DamageType = "Piercing",
            Notes = "Vulnerable to bludgeoning damage."
        }, ct);
    }

    private async Task SeedSpellsAsync(CancellationToken ct)
    {
        await spells.UpsertAsync(new Spell
        {
            Id = "spell-fire-bolt",
            Name = "Fire Bolt",
            Level = 0,
            School = "Evocation",
            CastingTime = "1 action",
            Range = "120 feet",
            Components = "V, S",
            Duration = "Instantaneous",
            Description = "You hurl a mote of fire at a creature or object within range. Make a ranged spell attack. On a hit, the target takes 1d10 fire damage.",
            RequiresAttackRoll = true,
            DamageDice = "1d10",
            DamageType = "Fire",
            SpellcastingAbility = "int"
        }, ct);

        await spells.UpsertAsync(new Spell
        {
            Id = "spell-magic-missile",
            Name = "Magic Missile",
            Level = 1,
            School = "Evocation",
            CastingTime = "1 action",
            Range = "120 feet",
            Components = "V, S",
            Duration = "Instantaneous",
            Description = "You create three glowing darts of magical force. Each dart hits a creature of your choice that you can see within range. A dart deals 1d4+1 force damage.",
            RequiresAttackRoll = false,
            DamageDice = "3d3+3",
            DamageType = "Force",
            SpellcastingAbility = "int"
        }, ct);

        await spells.UpsertAsync(new Spell
        {
            Id = "spell-cure-wounds",
            Name = "Cure Wounds",
            Level = 1,
            School = "Evocation",
            CastingTime = "1 action",
            Range = "Touch",
            Components = "V, S",
            Duration = "Instantaneous",
            Description = "A creature you touch regains a number of hit points equal to 1d8 + your spellcasting ability modifier.",
            RequiresAttackRoll = false,
            HealingDice = "1d8",
            SpellcastingAbility = "wis"
        }, ct);
    }

    private async Task SeedItemsAsync(CancellationToken ct)
    {
        await items.UpsertAsync(new Item
        {
            Id = "item-potion-healing",
            Name = "Potion of Healing",
            Kind = ItemKind.Potion,
            Description = "A character who drinks this magical red fluid regains 2d4+2 hit points.",
            Cost = 50,
            Weight = 0.5,
            HealingDice = "2d4+2"
        }, ct);

        await items.UpsertAsync(new Item
        {
            Id = "item-longsword",
            Name = "Longsword",
            Kind = ItemKind.Weapon,
            Description = "A versatile martial sword. Deals 1d8 slashing damage (1d10 used two-handed).",
            Cost = 15,
            Weight = 3,
            DamageDice = "1d8"
        }, ct);

        await items.UpsertAsync(new Item
        {
            Id = "item-leather-armor",
            Name = "Leather Armor",
            Kind = ItemKind.Armor,
            Description = "Basic leather armor. AC 11 + Dexterity modifier.",
            Cost = 10,
            Weight = 10,
            AcBonus = 1
        }, ct);

        await items.UpsertAsync(new Item
        {
            Id = "item-shield",
            Name = "Shield",
            Kind = ItemKind.Shield,
            Description = "A shield grants +2 AC while wielded.",
            Cost = 10,
            Weight = 6,
            AcBonus = 2
        }, ct);
    }

    private async Task SeedNpcsAsync(CancellationToken ct)
    {
        await npcs.UpsertAsync(new Npc
        {
            Id = "npc-elder-rowan",
            Name = "Elder Rowan",
            Role = "Village elder of Phandalin (test)",
            Description = "A weathered half-elf who keeps the town's histories.",
            Personality = "Calm, cryptic, generous with rumors.",
            CampaignId = CampaignId,
            DialogueLines =
            [
                "Goblins have been bold of late. The Triboar Trail is no longer safe.",
                "Beneath the barrow hills, something stirs. The old bones do not rest."
            ]
        }, ct);

        await npcs.UpsertAsync(new Npc
        {
            Id = "npc-sister-garrott",
            Name = "Sister Garrott",
            Role = "Priestess of TYR (test)",
            Description = "A stout cleric of the god of justice who tends the local shrine.",
            Personality = "Blunt, brave, fond of puns.",
            CampaignId = CampaignId,
            DialogueLines =
            [
                "Justice lends me blade! But a healing word is quicker, usually.",
                "If the crypt below the hills troubles you, bring a light and better steel."
            ]
        }, ct);
    }

    private async Task SeedCampaignAsync(CancellationToken ct)
    {
        var campaign = new Campaign
        {
            Id = CampaignId,
            Name = "Triboar Frontier",
            Description = "A test campaign on the frontier near Triboar: goblin ambushes and a forgotten crypt.",
            AdventureIds = [AdventureGoblinsId, AdventureCryptId]
        };
        await campaigns.UpsertAsync(campaign, ct);

        await SeedGoblinAmbushAsync(ct);
        await SeedCryptOfBonesAsync(ct);
    }

    private async Task SeedGoblinAmbushAsync(CancellationToken ct)
    {
        var adventure = new Adventure
        {
            Id = AdventureGoblinsId,
            CampaignId = CampaignId,
            Name = "The Goblin Ambush",
            Description = "Bandits? Goblins! Survive an ambush on the Triboar Trail and rest at a roadside camp.",
            RecommendedLevel = 1,
            StartNodeId = "trail",
            Nodes =
            [
                new AdventureNode
                {
                    Id = "trail",
                    Title = "The Triboar Trail",
                    Situation = SituationType.Exploration,
                    Narrative = "The trail winds through pine forest. Ahead, the trees thicket thickens and the birds fall silent. Something is watching you.",
                    Actions =
                    [
                        new ActionOption
                        {
                            Id = "inspect",
                            Label = "Inspect the woods (Wisdom / Perception)",
                            Description = "Try to spot the ambush before it springs.",
                            Check = CheckType.SkillCheck,
                            Ability = "wis",
                            Skill = "Perception",
                            Dc = 12,
                            Transitions =
                            [
                                new Transition
                                {
                                    Condition = TransitionCondition.Success,
                                    NextNodeId = "ambush",
                                    Effect = new NodeEffect
                                    {
                                        SetFlags = ["prepared"],
                                        Narrative = "You spot thin figures crouched in the ferns — goblins, bows nocked! You memorize their positions."
                                    }
                                },
                                new Transition
                                {
                                    Condition = TransitionCondition.Failure,
                                    NextNodeId = "ambush",
                                    Effect = new NodeEffect { Narrative = "You hear nothing but wind. Or so you think..." }
                                }
                            ]
                        },
                        new ActionOption
                        {
                            Id = "continue",
                            Label = "Continue down the trail",
                            Description = "Keep marching.",
                            Transitions = [new Transition { Condition = TransitionCondition.Always, NextNodeId = "ambush" }]
                        }
                    ]
                },
                new AdventureNode
                {
                    Id = "ambush",
                    Title = "Ambush!",
                    Situation = SituationType.Combat,
                    SpawnMonsterIds = ["monster-goblin", "monster-goblin"],
                    Narrative = "Goblins leap from the brush, cackling! Two of them bar the trail, scimitars drawn.",
                    Actions =
                    [
                        new ActionOption
                        {
                            Id = "attack",
                            Label = "Attack with longsword (Strength)",
                            Description = "Melee attack against the nearest goblin.",
                            Check = CheckType.Attack,
                            Ability = "str",
                            DamageDice = "1d8"
                            // Hit or miss keeps you in the fight; surviving goblins strike back.
                        },
                        new ActionOption
                        {
                            Id = "fire-bolt",
                            Label = "Cast Fire Bolt (cantrip)",
                            Description = "Hurl a mote of fire (1d10 fire, ranged spell attack).",
                            Check = CheckType.Attack,
                            Ability = "int",
                            SpellId = "spell-fire-bolt",
                            SpellLevel = 0
                        },
                        new ActionOption
                        {
                            Id = "flee",
                            Label = "Flee into the woods (Dexterity / Acrobatics)",
                            Description = "Break away from the ambush.",
                            Check = CheckType.SkillCheck,
                            Ability = "dex",
                            Skill = "Acrobatics",
                            Dc = 13,
                            Transitions =
                            [
                                new Transition { Condition = TransitionCondition.Success, NextNodeId = "escaped" }
                            ]
                        },
                        new ActionOption
                        {
                            Id = "press-on",
                            Label = "Press on along the trail",
                            Description = "The goblins are down. Continue through the ambush.",
                            RequireFlag = "cleared-ambush",
                            Transitions = [new Transition { Condition = TransitionCondition.Always, NextNodeId = "victory" }]
                        }
                    ]
                },
                new AdventureNode
                {
                    Id = "victory",
                    Title = "The Field is Yours",
                    Situation = SituationType.Exploration,
                    Narrative = "The last goblin falls. Among the brush you find a stolen coin purse and a corked vial.",
                    Actions =
                    [
                        new ActionOption
                        {
                            Id = "loot",
                            Label = "Loot the battlefield",
                            Description = "Collect what they carried.",
                            Transitions =
                            [
                                new Transition
                                {
                                    Condition = TransitionCondition.Always,
                                    NextNodeId = "camp",
                                    Effect = new NodeEffect
                                    {
                                        GoldAward = 25,
                                        GiveItemIds = ["item-potion-healing"],
                                        Narrative = "You gather 25 gold pieces and a Potion of Healing."
                                    }
                                }
                            ]
                        }
                    ]
                },
                new AdventureNode
                {
                    Id = "escaped",
                    Title = "A Narrow Escape",
                    Situation = SituationType.Exploration,
                    Narrative = "You dive into the ferns and crash through the undergrowth until the cackling fades. Bruised, but alive.",
                    Actions =
                    [
                        new ActionOption
                        {
                            Id = "return",
                            Label = "Make your way back to the road",
                            Transitions = [new Transition { Condition = TransitionCondition.Always }]
                        }
                    ]
                },
                new AdventureNode
                {
                    Id = "camp",
                    Title = "Roadside Camp",
                    Situation = SituationType.Rest,
                    Narrative = "A safe clearing beside a creek. You can rest before continuing your journey.",
                    Actions =
                    [
                        new ActionOption
                        {
                            Id = "short-rest",
                            Label = "Take a Short Rest (spend Hit Dice)",
                            Description = "Spend your remaining Hit Dice to recover HP.",
                            Check = CheckType.ShortRest,
                            Transitions = [new Transition { Condition = TransitionCondition.Always, NextNodeId = "camp" }]
                        },
                        new ActionOption
                        {
                            Id = "long-rest",
                            Label = "Take a Long Rest and end the adventure",
                            Description = "Full recovery. The adventure ends here.",
                            Check = CheckType.LongRest,
                            Transitions = [new Transition { Condition = TransitionCondition.Success }]
                        }
                    ]
                }
            ]
        };
        await adventures.UpsertAsync(adventure, ct);
    }

    private async Task SeedCryptOfBonesAsync(CancellationToken ct)
    {
        var adventure = new Adventure
        {
            Id = AdventureCryptId,
            CampaignId = CampaignId,
            Name = "Crypt of the Bones",
            Description = "A sunken crypt beneath the barrow hills rests uneasily. The dead do not stay dead here.",
            RecommendedLevel = 2,
            StartNodeId = "entrance",
            Nodes =
            [
                new AdventureNode
                {
                    Id = "entrance",
                    Title = "The Barrow Entrance",
                    Situation = SituationType.Exploration,
                    Narrative = "A collapsed mound of earth hides a stone stairwell. Cold air breathes from the dark. Scratching sounds echo from below.",
                    Actions =
                    [
                        new ActionOption
                        {
                            Id = "search",
                            Label = "Search the entrance (Intelligence / Investigation)",
                            Description = "Look for traps or secrets.",
                            Check = CheckType.SkillCheck,
                            Ability = "int",
                            Skill = "Investigation",
                            Dc = 12,
                            Transitions =
                            [
                                new Transition
                                {
                                    Condition = TransitionCondition.Success,
                                    NextNodeId = "altar",
                                    Effect = new NodeEffect
                                    {
                                        SetFlags = ["knows-ritual"],
                                        Narrative = "Behind a loose stone you find a tarnished holy symbol and a prayer to a forgotten god of peace."
                                    }
                                },
                                new Transition { Condition = TransitionCondition.Failure, NextNodeId = "tomb" }
                            ]
                        },
                        new ActionOption
                        {
                            Id = "descend",
                            Label = "Descend the stairs",
                            Transitions = [new Transition { Condition = TransitionCondition.Always, NextNodeId = "tomb" }]
                        }
                    ]
                },
                new AdventureNode
                {
                    Id = "tomb",
                    Title = "The Tomb of Skeletons",
                    Situation = SituationType.Combat,
                    SpawnMonsterIds = ["monster-skeleton", "monster-skeleton"],
                    Narrative = "Ossuaries line the walls. Two skeletons claw their way off their pedestals, jawbones clattering, rusted swords gleaming.",
                    Actions =
                    [
                        new ActionOption
                        {
                            Id = "attack",
                            Label = "Attack with longsword (Strength)",
                            Check = CheckType.Attack,
                            Ability = "str",
                            DamageDice = "1d8"
                            // Hit or miss keeps you in the fight; surviving skeletons strike back.
                        },
                        new ActionOption
                        {
                            Id = "fire-bolt",
                            Label = "Cast Fire Bolt (cantrip)",
                            Check = CheckType.Attack,
                            Ability = "int",
                            SpellId = "spell-fire-bolt",
                            SpellLevel = 0
                        },
                        new ActionOption
                        {
                            Id = "flee",
                            Label = "Flee up the stairs (Strength / Athletics)",
                            Check = CheckType.SkillCheck,
                            Ability = "str",
                            Skill = "Athletics",
                            Dc = 13,
                            Transitions =
                            [
                                new Transition { Condition = TransitionCondition.Success, NextNodeId = "exit" }
                            ]
                        },
                        new ActionOption
                        {
                            Id = "leave-tomb",
                            Label = "Leave the tomb",
                            Description = "The skeletons are dust. Head for the exit.",
                            RequireFlag = "cleared-tomb",
                            Transitions = [new Transition { Condition = TransitionCondition.Always, NextNodeId = "exit" }]
                        }
                    ]
                },
                new AdventureNode
                {
                    Id = "altar",
                    Title = "The Sunken Altar",
                    Situation = SituationType.Social,
                    Narrative = "A cracked altar of white stone dominates the chamber. The prayer you found speaks of resting the dead — perhaps here it can be spoken.",
                    Actions =
                    [
                        new ActionOption
                        {
                            Id = "pray",
                            Label = "Speak the prayer (Charisma)",
                            Description = "Attempt to lay the crypt to rest.",
                            Check = CheckType.AbilityCheck,
                            Ability = "cha",
                            Dc = 12,
                            Transitions =
                            [
                                new Transition
                                {
                                    Condition = TransitionCondition.Success,
                                    NextNodeId = "exit",
                                    Effect = new NodeEffect
                                    {
                                        PlayerHealing = 4,
                                        SetFlags = ["blessed"],
                                        Narrative = "Warm light washes over you. The bones in the niches finally still. You feel restored (+4 HP)."
                                    }
                                },
                                new Transition
                                {
                                    Condition = TransitionCondition.Failure,
                                    NextNodeId = "tomb",
                                    Effect = new NodeEffect { Narrative = "The words fumble in your mouth. From the darkness, rattling answers..." }
                                }
                            ]
                        },
                        new ActionOption
                        {
                            Id = "leave",
                            Label = "Leave the altar alone",
                            Transitions = [new Transition { Condition = TransitionCondition.Always, NextNodeId = "tomb" }]
                        }
                    ]
                },
                new AdventureNode
                {
                    Id = "exit",
                    Title = "Back to the Sunlight",
                    Situation = SituationType.Exploration,
                    Narrative = "You climb out of the crypt into pale daylight. The barrow hills are quiet behind you — for now.",
                    Actions =
                    [
                        new ActionOption
                        {
                            Id = "complete",
                            Label = "Return to town and conclude the adventure",
                            Transitions =
                            [
                                new Transition
                                {
                                    Condition = TransitionCondition.Success,
                                    Effect = new NodeEffect { GoldAward = 40, Narrative = "The local lord pays you 40 gold for your bravery." }
                                }
                            ]
                        }
                    ]
                }
            ]
        };
        await adventures.UpsertAsync(adventure, ct);
    }
}