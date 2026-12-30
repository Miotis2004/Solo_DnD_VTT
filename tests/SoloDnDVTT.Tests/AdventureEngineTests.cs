using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Services;

namespace SoloDnDVTT.Tests;

/// <summary>
/// Engine tests over a small scripted adventure graph:
///   start --(Str check door)--> hall (spawns a goblin).
/// Combat semantics under test: a hit/miss with no matching transition keeps you at the
/// node so surviving monsters get a counterattack; a matched transition with no next node
/// ends the adventure.
/// </summary>
public class AdventureEngineTests
{
    private const string CharId = "char-1";
    private const string CampaignId = "camp-1";
    private const string AdventureId = "adv-1";
    private const string StartNode = "start";
    private const string HallNode = "hall";
    private const string GoblinId = "mon-goblin";
    private const string PotionId = "item-potion";
    private const string FireBoltId = "spell-fire-bolt";

    private static Character MakeCharacter() => new()
    {
        Id = CharId,
        Name = "Test Fighter",
        CharacterClass = "Fighter",
        Level = 1,
        HitDie = "d10",
        HitDiceRemaining = 1,
        CurrentHp = 15,
        MaxHp = 15,
        Abilities = new AbilityScores { Strength = 16, Dexterity = 12, Constitution = 14 },
        KnownSpells = [FireBoltId],
        SpellSlots = { [1] = 2 }
    };

    private static Adventure MakeAdventure() => new()
    {
        Id = AdventureId,
        CampaignId = CampaignId,
        Name = "Test Adventure",
        StartNodeId = StartNode,
        Nodes =
        [
            new AdventureNode
            {
                Id = StartNode,
                Title = "Front Door",
                Narrative = "A heavy oak door bars the way.",
                Actions =
                [
                    new ActionOption
                    {
                        Id = "force-door",
                        Label = "Force the door",
                        Check = CheckType.AbilityCheck,
                        Ability = "str",
                        Dc = 12,
                        // Success moves on and awards loot; failure matches nothing => stay.
                        Transitions =
                        [
                            new Transition
                            {
                                Condition = TransitionCondition.Success,
                                NextNodeId = HallNode,
                                Effect = new NodeEffect
                                {
                                    GoldAward = 25,
                                    SetFlags = ["bold"],
                                    GiveItemIds = [PotionId]
                                }
                            }
                        ]
                    },
                    new ActionOption
                    {
                        Id = "give-up",
                        Label = "Walk away",
                        Transitions = { new Transition { Condition = TransitionCondition.Always } } // terminal
                    }
                ]
            },
            new AdventureNode
            {
                Id = HallNode,
                Title = "The Hall",
                Narrative = "A goblin snarls in the torchlight.",
                SpawnMonsterIds = [GoblinId],
                Actions =
                [
                    new ActionOption
                    {
                        Id = "attack",
                        Label = "Attack the goblin",
                        Check = CheckType.Attack,
                        Ability = "str",
                        DamageDice = "1d8"
                        // No transitions: hit or miss keeps you here so the goblin can strike back.
                    },
                    new ActionOption
                    {
                        Id = "rest",
                        Label = "Short rest",
                        Check = CheckType.ShortRest
                    },
                    new ActionOption
                    {
                        Id = "press-on",
                        Label = "Press on",
                        RequireFlag = "cleared-hall"
                    }
                ]
            }
        ]
    };

    private static Monster MakeGoblin(int hp = 15) => new()
    {
        Id = GoblinId,
        Name = "Goblin",
        ArmorClass = 15,
        HitPoints = hp,
        AttackBonus = 4,
        DamageDice = "1d6",
        DamageType = "Slashing"
    };

    private static EngineHarness SeedHarness(FakeRng? rng = null, int goblinHp = 15)
    {
        var h = new EngineHarness(rng);
        h.Characters.UpsertAsync(MakeCharacter()).GetAwaiter().GetResult();
        h.Adventures.UpsertAsync(MakeAdventure()).GetAwaiter().GetResult();
        h.Monsters.UpsertAsync(MakeGoblin(goblinHp)).GetAwaiter().GetResult();
        h.Items.UpsertAsync(new Item { Id = PotionId, Name = "Potion of Healing", HealingDice = "2d4+2" }).GetAwaiter().GetResult();
        h.Spells.UpsertAsync(new Spell { Id = FireBoltId, Name = "Fire Bolt", Level = 0, DamageDice = "1d10", SpellcastingAbility = "int" }).GetAwaiter().GetResult();
        return h;
    }

    private static async Task<GameState> StartInHallAsync(EngineHarness h)
    {
        var state = await h.Engine.StartAdventureAsync(CharId, CampaignId, AdventureId);
        await h.Engine.ResolveActionAsync(state, "force-door", 20, RollTactic.Normal);
        return state;
    }

    [Fact]
    public async Task StartAdventure_EntersStartNode_PersistsActiveSession()
    {
        var h = SeedHarness();
        var state = await h.Engine.StartAdventureAsync(CharId, CampaignId, AdventureId);

        Assert.Equal(StartNode, state.CurrentNodeId);
        Assert.False(state.IsFinished);
        Assert.Contains(state.Log, l => l.Text.Contains("Front Door"));

        var active = await h.GameStates.GetActiveAsync();
        Assert.NotNull(active);
        Assert.Equal(StartNode, active!.CurrentNodeId);
    }

    [Fact]
    public async Task CheckSuccess_MovesOn_And_AppliesTransitionEffects()
    {
        var h = SeedHarness();
        var state = await h.Engine.StartAdventureAsync(CharId, CampaignId, AdventureId);

        // Str 16 => +3; roll 12 => 15 >= DC 12 => success.
        var result = await h.Engine.ResolveActionAsync(state, "force-door", 12, RollTactic.Normal);

        Assert.Equal(HallNode, state.CurrentNodeId);
        Assert.True(result.Check!.Success);
        Assert.False(result.AdventureFinished);
        Assert.Equal(25, state.Character.Gold);          // gold award
        Assert.Contains("bold", state.Flags);            // flag set
        Assert.Contains(state.Character.Inventory, i => i.ItemId == PotionId); // item granted
    }

    [Fact]
    public async Task CheckFailure_StaysAtNode()
    {
        var h = SeedHarness();
        var state = await h.Engine.StartAdventureAsync(CharId, CampaignId, AdventureId);

        // Roll 2 => 5 < DC 12 => failure; no matching transition => stay put.
        var result = await h.Engine.ResolveActionAsync(state, "force-door", 2, RollTactic.Normal);

        Assert.Equal(StartNode, state.CurrentNodeId);
        Assert.False(state.IsFinished);
        Assert.False(result.Check!.Success);
        Assert.Equal(0, state.Character.Gold); // no effects applied on failure
    }

    [Fact]
    public async Task NoneCheck_TerminalTransition_EndsAdventure()
    {
        var h = SeedHarness();
        var state = await h.Engine.StartAdventureAsync(CharId, CampaignId, AdventureId);

        var result = await h.Engine.ResolveActionAsync(state, "give-up", null, RollTactic.Normal);

        Assert.True(state.IsFinished);
        Assert.True(result.AdventureFinished);
    }

    [Fact]
    public async Task Check_WithoutRoll_Throws()
    {
        var h = SeedHarness();
        var state = await h.Engine.StartAdventureAsync(CharId, CampaignId, AdventureId);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Engine.ResolveActionAsync(state, "force-door", null, RollTactic.Normal));
    }

    [Fact]
    public async Task EnterCombatNode_SpawnsMonster()
    {
        var h = SeedHarness();
        var state = await StartInHallAsync(h);

        Assert.Single(state.ActiveCombatants);
        Assert.Equal("Goblin", state.ActiveCombatants[0].Name);
        Assert.Equal(15, state.ActiveCombatants[0].CurrentHp);
    }

    [Fact]
    public async Task Attack_Hit_DamagesMonster_AndMonsterCounterattacks()
    {
        var h = SeedHarness(rng: new FakeRng(scripted: [5, 20, 4]));
        var state = await StartInHallAsync(h);
        var goblin = state.ActiveCombatants[0];

        // Player rolls 20 (auto-hit). RNG order: 1d8 player damage=5, goblin d20=20 (hit), 1d6=4.
        var result = await h.Engine.ResolveActionAsync(state, "attack", 20, RollTactic.Normal);

        Assert.Equal(7, goblin.CurrentHp);            // 15 - (5 + 3 str mod)
        Assert.Equal(11, state.Character.CurrentHp);  // 15 - 4 counterattack
        Assert.Contains(state.Log, l => l.Text.Contains("HIT"));
        Assert.Contains(state.Log, l => l.Text.Contains("hits you for 4"));
        Assert.False(result.AdventureFinished);
        Assert.Equal(HallNode, state.CurrentNodeId);
    }

    [Fact]
    public async Task Attack_Miss_LeavesMonsterUnharmed_AndMonsterCounterattacks()
    {
        var h = SeedHarness(rng: new FakeRng(scripted: [20, 3]));
        var state = await StartInHallAsync(h);
        var goblin = state.ActiveCombatants[0];

        // Player rolls 1 (auto-miss, no damage). RNG: goblin d20=20 (hit), 1d6=3.
        var result = await h.Engine.ResolveActionAsync(state, "attack", 1, RollTactic.Normal);

        Assert.Equal(15, goblin.CurrentHp);           // untouched
        Assert.Equal(12, state.Character.CurrentHp);  // 15 - 3
        Assert.Contains(state.Log, l => l.Text.Contains("miss"));
        Assert.False(result.AdventureFinished);
    }

    [Fact]
    public async Task AvailableActions_HidesAttackWhenNoLivingEnemies()
    {
        var h = SeedHarness();
        var state = await StartInHallAsync(h);

        var inCombat = await h.Engine.GetAvailableActionsAsync(state);
        Assert.Contains(inCombat, a => a.Id == "attack");
        Assert.True(inCombat.First(a => a.Id == "attack").RequiresRoll);

        // Defeat the goblin; the attack action must disappear.
        state.ActiveCombatants[0].CurrentHp = 0;
        var afterKill = await h.Engine.GetAvailableActionsAsync(state);
        Assert.DoesNotContain(afterKill, a => a.Id == "attack");
    }

    [Fact]
    public async Task DefeatingAllEnemies_SetsClearedFlag_AndUnlocksGatedAction()
    {
        // 7 HP goblin; scripted 1d8 = 8 (+3 Str mod = 11 damage) kills it in one hit.
        var h = SeedHarness(rng: new FakeRng(scripted: [8]), goblinHp: 7);
        var state = await StartInHallAsync(h);
        var goblin = state.ActiveCombatants[0];

        await h.Engine.ResolveActionAsync(state, "attack", 20, RollTactic.Normal);

        Assert.True(goblin.IsDefeated);
        Assert.Contains("cleared-hall", state.Flags);

        var actions = await h.Engine.GetAvailableActionsAsync(state);
        Assert.Contains(actions, a => a.Id == "press-on"); // gated action now visible
    }

    [Fact]
    public async Task AvailableActions_HidesUnknownSpellsAndFlagGatedActions()
    {
        var h = SeedHarness();
        var state = await StartInHallAsync(h);

        var adv = await h.Adventures.GetByIdAsync(AdventureId);
        var hall = adv!.Nodes.First(n => n.Id == HallNode);
        hall.Actions.Add(new ActionOption { Id = "cast-unknown", Label = "Cast Unknown", Check = CheckType.Attack, SpellId = "spell-magic-missile", SpellLevel = 1 });
        hall.Actions.Add(new ActionOption { Id = "cast-known", Label = "Cast Fire Bolt", Check = CheckType.Attack, SpellId = FireBoltId, SpellLevel = 0 });
        hall.Actions.Add(new ActionOption { Id = "secret", Label = "Secret", RequireFlag = "hidden-key" });
        await h.Adventures.UpsertAsync(adv);

        var actions = await h.Engine.GetAvailableActionsAsync(state);

        Assert.DoesNotContain(actions, a => a.Id == "cast-unknown"); // not learned
        Assert.DoesNotContain(actions, a => a.Id == "secret");       // flag not set
        Assert.Contains(actions, a => a.Id == "cast-known");         // known cantrip
    }

    [Fact]
    public async Task ShortRest_HealsAndSpendsHitDice()
    {
        var h = SeedHarness(rng: new FakeRng(scripted: [8]));
        var state = await StartInHallAsync(h);

        state.Character.CurrentHp = 2;
        var result = await h.Engine.ResolveActionAsync(state, "rest", null, RollTactic.Normal);

        // d10 roll 8 + Con mod (+2) = 10 healed; 2 -> 12 (under max 15).
        Assert.Equal(12, state.Character.CurrentHp);
        Assert.Equal(0, state.Character.HitDiceRemaining);
        Assert.False(result.AdventureFinished);
        Assert.Contains(state.Log, l => l.Text.Contains("short rest"));
    }

    [Fact]
    public async Task ResumeAsync_ReturnsPersistedSession()
    {
        var h = SeedHarness();
        await h.Engine.StartAdventureAsync(CharId, CampaignId, AdventureId);
        var resumed = await h.Engine.ResumeAsync();
        Assert.NotNull(resumed);
        Assert.Equal(StartNode, resumed!.CurrentNodeId);
    }

    [Fact]
    public async Task ResolveAction_UnknownAction_Throws()
    {
        var h = SeedHarness();
        var state = await h.Engine.StartAdventureAsync(CharId, CampaignId, AdventureId);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Engine.ResolveActionAsync(state, "nope", null, RollTactic.Normal));
    }
}