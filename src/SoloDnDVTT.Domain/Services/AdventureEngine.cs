using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Repositories;

namespace SoloDnDVTT.Domain.Services;

/// <summary>An action presented to the player, enriched with computed details.</summary>
public sealed record AvailableAction(
    string Id,
    string Label,
    string Description,
    CheckType Check,
    string Ability,
    string Skill,
    int Dc,
    string? SpellId,
    int SpellLevel,
    bool RequiresRoll);

public sealed record ActionResolution(
    GameState State,
    string Message,
    CheckResult? Check,
    DiceRollResult? Roll,
    bool AdventureFinished);

/// <summary>
/// The Virtual DM engine: traverses adventure nodes, generates actions, resolves the
/// player's chosen action (with a UI-provided dice roll), applies effects, and persists state.
/// Fully deterministic rules — no AI, all content from the database.
/// </summary>
public sealed class AdventureEngine(
    IAdventureRepository adventures,
    ICharacterRepository characters,
    IMonsterRepository monsters,
    ISpellRepository spells,
    IItemRepository items,
    IGameStateRepository gameStates,
    IDiceService dice,
    IRng rng,
    CheckResolver checks,
    CombatService combat,
    RestService rest,
    SpellcastingService spellcasting,
    CharacterSheetService sheet)
{
    /// <summary>Starts (or restarts) a game session for a character at the adventure's start node.</summary>
    public async Task<GameState> StartAdventureAsync(string characterId, string campaignId, string adventureId, CancellationToken ct = default)
    {
        var character = await characters.GetByIdAsync(characterId, ct)
            ?? throw new InvalidOperationException($"Character '{characterId}' not found.");
        var adventure = await adventures.GetByIdAsync(adventureId, ct)
            ?? throw new InvalidOperationException($"Adventure '{adventureId}' not found.");

        var state = new GameState
        {
            CharacterId = characterId,
            CampaignId = campaignId,
            AdventureId = adventureId,
            Character = character,
            CurrentNodeId = adventure.StartNodeId,
            UpdatedAt = DateTime.UtcNow
        };

        state.Log.Add(new LogEntry { Kind = LogKind.System, Text = $"--- {adventure.Name} begins ---" });
        await EnterNodeAsync(state, adventure, ct);
        await gameStates.SetActiveAsync(state, ct);
        return state;
    }

    /// <summary>Resumes the persisted active session, if any.</summary>
    public Task<GameState?> ResumeAsync(CancellationToken ct = default) => gameStates.GetActiveAsync(ct);

    /// <summary>Loads an adventure by id (convenience for UI).</summary>
    public Task<Adventure?> GetAdventureAsync(string id, CancellationToken ct = default) => adventures.GetByIdAsync(id, ct);

    /// <summary>Generates the list of actions available at the current node.</summary>
    public async Task<IReadOnlyList<AvailableAction>> GetAvailableActionsAsync(GameState state, CancellationToken ct = default)
    {
        var adventure = await adventures.GetByIdAsync(state.AdventureId, ct);
        var node = adventure?.Nodes.FirstOrDefault(n => n.Id == state.CurrentNodeId);
        if (node is null || state.IsFinished) return [];

        var result = new List<AvailableAction>();
        foreach (var a in node.Actions)
        {
            if (!string.IsNullOrEmpty(a.RequireFlag) && !state.Flags.Contains(a.RequireFlag))
                continue;
            if (a.Check is CheckType.Attack && state.ActiveCombatants.All(c => c.IsDefeated))
                continue; // nothing to attack
            if (a.SpellId != null)
            {
                var spell = await spells.GetByIdAsync(a.SpellId, ct);
                if (spell is null || !state.Character.KnownSpells.Contains(a.SpellId)) continue;
                if (a.SpellLevel > 0 && state.Character.AvailableSpellSlot(a.SpellLevel) <= 0) continue;
            }

            result.Add(new AvailableAction(
                a.Id, a.Label, a.Description, a.Check, a.Ability, a.Skill, a.Dc,
                a.SpellId, a.SpellLevel,
                a.Check is CheckType.AbilityCheck or CheckType.SkillCheck or CheckType.Attack or CheckType.SavingThrow));
        }

        return result;
    }

    /// <summary>
    /// Processes the player's chosen action. `naturalRoll` is the UI-provided d20 roll
    /// (required for check/attack actions; ignored otherwise).
    /// </summary>
    public async Task<ActionResolution> ResolveActionAsync(GameState state, string actionId, int? naturalRoll, RollTactic tactic, CancellationToken ct = default)
    {
        if (state.IsFinished)
            throw new InvalidOperationException("The adventure is already finished.");

        var adventure = await adventures.GetByIdAsync(state.AdventureId, ct)
            ?? throw new InvalidOperationException("Adventure not found.");
        var node = adventure.Nodes.FirstOrDefault(n => n.Id == state.CurrentNodeId)
            ?? throw new InvalidOperationException("Current node not found.");
        var action = node.Actions.FirstOrDefault(a => a.Id == actionId)
            ?? throw new InvalidOperationException($"Action '{actionId}' is not available at this node.");

        state.Log.Add(new LogEntry { Kind = LogKind.Narrative, Text = $"> {action.Label}" });

        switch (action.Check)
        {
            case CheckType.AbilityCheck:
            case CheckType.SkillCheck:
            case CheckType.SavingThrow:
                return await ResolveCheckAsync(state, adventure, node, action, naturalRoll, tactic, ct);
            case CheckType.Attack:
                return await ResolveAttackAsync(state, adventure, node, action, naturalRoll, tactic, ct);
            case CheckType.ShortRest:
                return await ResolveShortRestAsync(state, action, ct);
            case CheckType.LongRest:
                return await ResolveLongRestAsync(state, adventure, ct);
            default:
                return await ApplyTransitionAsync(state, adventure, action.Transitions, TransitionCondition.Success, null, ct);
        }
    }

    // ----- Check resolution -------------------------------------------------

    private async Task<ActionResolution> ResolveCheckAsync(GameState state, Adventure adventure, AdventureNode node, ActionOption action, int? naturalRoll, RollTactic tactic, CancellationToken ct)
    {
        if (naturalRoll is null)
            throw new InvalidOperationException("A d20 roll is required for this action.");

        // Per the design, the UI provides the d20 roll (advantage already applied);
        // when omitted the engine rolls for us.
        var roll = naturalRoll is { } face
            ? new DiceRollResult(face, [face], "1d20", tactic)
            : dice.RollD20(tactic);
        int natural = roll.Total; // d20 face (DiceService applies advantage by keeping high/low die)

        int mod = state.Character.Abilities.ModFor(action.Ability);
        if (action.Check == CheckType.SkillCheck &&
            state.Character.SkillProficiencies.Contains(action.Skill, StringComparer.OrdinalIgnoreCase))
            mod += sheet.ProficiencyBonus(state.Character.Level);

        var result = checks.Resolve(natural, mod, action.Dc);
        LogRoll(state, roll, action, result);

        var cond = result.Success ? TransitionCondition.Success : TransitionCondition.Failure;
        return await ApplyTransitionAsync(state, adventure, action.Transitions, cond, result, ct, roll);
    }

    // ----- Attack resolution ------------------------------------------------

    private async Task<ActionResolution> ResolveAttackAsync(GameState state, Adventure adventure, AdventureNode node, ActionOption action, int? naturalRoll, RollTactic tactic, CancellationToken ct)
    {
        if (naturalRoll is null)
            throw new InvalidOperationException("A d20 roll is required for an attack.");

        var target = state.ActiveCombatants.FirstOrDefault(c => !c.IsDefeated);
        if (target is null)
            throw new InvalidOperationException("There is no enemy to attack.");

        var roll = naturalRoll is { } face
            ? new DiceRollResult(face, [face], "1d20", tactic)
            : dice.RollD20(tactic);

        int attackBonus;
        string damageDice;
        int damageMod = 0;

        if (action.SpellId != null)
        {
            var spell = await spells.GetByIdAsync(action.SpellId, ct);
            if (spell is null) throw new InvalidOperationException("Spell not found.");
            if (!spellcasting.TryConsumeSlot(state.Character, action.SpellLevel))
                throw new InvalidOperationException("No spell slots remaining for this spell.");

            attackBonus = sheet.SpellAttackBonus(state.Character);
            damageDice = spell.DamageDice;
            damageMod = string.IsNullOrEmpty(spell.SpellcastingAbility) ? 0 : state.Character.Abilities.ModFor(spell.SpellcastingAbility);
            state.Log.Add(new LogEntry { Kind = LogKind.System, Text = $"You cast {spell.Name}." });
        }
        else
        {
            attackBonus = sheet.AttackBonus(state.Character, string.IsNullOrEmpty(action.Ability) ? "str" : action.Ability);
            damageDice = string.IsNullOrEmpty(action.DamageDice) ? "1d4" : action.DamageDice;
            damageMod = sheet.AttackBonus(state.Character, string.IsNullOrEmpty(action.Ability) ? "str" : action.Ability) - sheet.ProficiencyBonus(state.Character.Level);
        }

        int total = roll.Total + attackBonus;
        bool hit = roll.Total == 20 || (roll.Total != 1 && total >= target.ArmorClass);

        var msg = hit
            ? $"Attack roll {roll.Total}+{attackBonus} = {total} vs AC {target.ArmorClass}: HIT!"
            : $"Attack roll {roll.Total}+{attackBonus} = {total} vs AC {target.ArmorClass}: miss.";
        state.Log.Add(new LogEntry { Kind = LogKind.Combat, Text = msg });

        if (hit)
        {
            int dmg = damageDice.Length > 0 ? dice.Roll(damageDice).Total + damageMod : damageMod;
            dmg = Math.Max(0, dmg);
            bool defeated = combat.ApplyDamageToCombatant(target, dmg);
            state.Log.Add(new LogEntry { Kind = LogKind.Combat, Text = $"{target.Name} takes {dmg} damage." + (defeated ? $" {target.Name} is defeated!" : "") });
        }

        var cond = hit ? TransitionCondition.Success : TransitionCondition.Failure;
        var resolution = await ApplyTransitionAsync(state, adventure, action.Transitions, cond, null, ct, roll);

        // If combat continues (enemies still alive and no transition moved us), monsters strike back.
        if (!resolution.AdventureFinished &&
            state.CurrentNodeId == node.Id &&
            state.ActiveCombatants.Any(c => !c.IsDefeated))
        {
            await MonsterTurnAsync(state, ct);
        }

        // Node cleared? Unlock gated actions (e.g. "press on") for the rest of the session.
        if (!state.IsFinished &&
            state.ActiveCombatants.Count > 0 &&
            state.ActiveCombatants.All(c => c.IsDefeated) &&
            !state.Flags.Contains($"cleared-{node.Id}"))
        {
            state.Flags.Add($"cleared-{node.Id}");
            state.Log.Add(new LogEntry { Kind = LogKind.System, Text = "The enemies are bested. The way forward is clear." });
        }

        return resolution;
    }

    // ----- Monster turn ------------------------------------------------------

    private async Task MonsterTurnAsync(GameState state, CancellationToken ct)
    {
        // Death saves first if the player is down.
        if (state.Character.CurrentHp <= 0)
        {
            var (resolved, stabilized, dead, natural) = combat.RollDeathSave(state.Character, rng);
            state.Log.Add(new LogEntry
            {
                Kind = LogKind.Combat,
                Text = dead
                    ? $"Death save ({natural}): you collapse... you have died."
                    : stabilized
                        ? $"Death save ({natural}): you are stable."
                        : $"Death save ({natural}): successes {state.Character.DeathSaveSuccesses}, failures {state.Character.DeathSaveFailures}."
            });
            if (dead)
            {
                state.IsFinished = true;
                state.WasDefeated = true;
                state.Log.Add(new LogEntry { Kind = LogKind.System, Text = "--- Game over. Your character has fallen. ---" });
                await gameStates.SetActiveAsync(state, ct);
                return;
            }
        }

        int ac = sheet.CalculateArmorClass(state.Character);
        foreach (var m in state.ActiveCombatants.Where(c => !c.IsDefeated).ToList())
        {
            var roll = dice.RollD20();
            int total = roll.Total + m.AttackBonus;
            if (roll.Total == 20 || (roll.Total != 1 && total >= ac))
            {
                int dmg = Math.Max(0, dice.Roll(string.IsNullOrEmpty(m.DamageDice) ? "1d4" : m.DamageDice).Total);
                combat.ApplyDamage(state.Character, dmg);
                state.Log.Add(new LogEntry { Kind = LogKind.Combat, Text = $"{m.Name} hits you for {dmg} damage. (HP {state.Character.CurrentHp}/{state.Character.MaxHp})" });
            }
            else
            {
                state.Log.Add(new LogEntry { Kind = LogKind.Combat, Text = $"{m.Name} misses you." });
            }
        }
    }

    // ----- Rests ------------------------------------------------------------

    private async Task<ActionResolution> ResolveShortRestAsync(GameState state, ActionOption action, CancellationToken ct)
    {
        int healed = rest.ShortRest(state.Character, state.Character.HitDiceRemaining);
        state.Log.Add(new LogEntry { Kind = LogKind.System, Text = $"You take a short rest and recover {healed} HP." });
        return new ActionResolution(state, $"Short rest: recovered {healed} HP.", null, null, false);
    }

    private async Task<ActionResolution> ResolveLongRestAsync(GameState state, Adventure adventure, CancellationToken ct)
    {
        rest.LongRest(state.Character);
        state.Log.Add(new LogEntry { Kind = LogKind.System, Text = "You take a long rest. HP, spell slots and Hit Dice are restored." });

        // Long rest transitions to the next node (or ends the adventure).
        var action = new ActionOption { Transitions = { new Transition { Condition = TransitionCondition.Success } } };
        return await ApplyTransitionAsync(state, adventure, action.Transitions, TransitionCondition.Success, null, ct);
    }

    // ----- Transitions & effects ---------------------------------------------

    private async Task<ActionResolution> ApplyTransitionAsync(
        GameState state, Adventure adventure, List<Transition> transitions,
        TransitionCondition outcome, CheckResult? check, CancellationToken ct, DiceRollResult? roll = null)
    {
        // PlayerDefeated transitions take priority.
        var transition = transitions.FirstOrDefault(t => t.Condition == TransitionCondition.PlayerDefeated && state.WasDefeated)
            ?? transitions.FirstOrDefault(t => t.Condition == outcome)
            ?? transitions.FirstOrDefault(t => t.Condition == TransitionCondition.Always);

        if (transition is not null)
        {
            await ApplyEffectAsync(state, transition.Effect, ct);
            if (!string.IsNullOrEmpty(transition.NextNodeId))
            {
                var next = adventure.Nodes.FirstOrDefault(n => n.Id == transition.NextNodeId);
                if (next is null)
                    throw new InvalidOperationException($"Transition targets unknown node '{transition.NextNodeId}'.");
                state.CurrentNodeId = next.Id;
                await EnterNodeAsync(state, adventure, ct);
            }
            else
            {
                state.IsFinished = true;
                state.Log.Add(new LogEntry { Kind = LogKind.System, Text = state.WasDefeated ? "--- The adventure ends in defeat. ---" : "--- Adventure complete! ---" });
            }
        }
        else
        {
            state.Log.Add(new LogEntry { Kind = LogKind.System, Text = "Nothing comes of it. You may try another course of action." });
        }

        state.UpdatedAt = DateTime.UtcNow;
        await characters.UpsertAsync(state.Character, ct);
        await gameStates.SetActiveAsync(state, ct);

        var message = state.Log.LastOrDefault()?.Text ?? "";
        return new ActionResolution(state, message, check, roll, state.IsFinished);
    }

    private async Task ApplyEffectAsync(GameState state, NodeEffect effect, CancellationToken ct)
    {
        if (effect.PlayerDamage > 0)
        {
            combat.ApplyDamage(state.Character, effect.PlayerDamage);
            state.Log.Add(new LogEntry { Kind = LogKind.Combat, Text = $"You take {effect.PlayerDamage} damage. (HP {state.Character.CurrentHp}/{state.Character.MaxHp})" });
        }
        if (effect.PlayerHealing > 0)
        {
            int healed = combat.Heal(state.Character, effect.PlayerHealing);
            state.Log.Add(new LogEntry { Kind = LogKind.System, Text = $"You recover {healed} HP." });
        }
        if (effect.TemporaryHp > 0)
        {
            state.Character.TemporaryHp = Math.Max(state.Character.TemporaryHp, effect.TemporaryHp);
            state.Log.Add(new LogEntry { Kind = LogKind.System, Text = $"You gain {effect.TemporaryHp} temporary HP." });
        }
        if (effect.GoldAward != 0)
        {
            state.Character.Gold += effect.GoldAward;
            state.Log.Add(new LogEntry { Kind = LogKind.Reward, Text = $"You gain {effect.GoldAward} gold." });
        }
        foreach (var itemId in effect.GiveItemIds)
        {
            var item = await items.GetByIdAsync(itemId, ct);
            if (item is null) continue;
            var entry = state.Character.Inventory.FirstOrDefault(i => i.ItemId == itemId);
            if (entry is not null) entry.Quantity++;
            else state.Character.Inventory.Add(new InventoryEntry { ItemId = item.Id, Name = item.Name, Quantity = 1 });
        }
        foreach (var flag in effect.SetFlags)
            if (!state.Flags.Contains(flag)) state.Flags.Add(flag);
        foreach (var flag in effect.ClearFlags)
            state.Flags.Remove(flag);
        if (!string.IsNullOrEmpty(effect.Narrative))
            state.Log.Add(new LogEntry { Kind = LogKind.Narrative, Text = effect.Narrative });
    }

    private async Task EnterNodeAsync(GameState state, Adventure adventure, CancellationToken ct)
    {
        var node = adventure.Nodes.FirstOrDefault(n => n.Id == state.CurrentNodeId);
        if (node is null) return;

        state.Log.Add(new LogEntry { Kind = LogKind.Narrative, Text = $"[ {node.Title} ] {node.Narrative}" });

        foreach (var monsterId in node.SpawnMonsterIds)
        {
            var template = await monsters.GetByIdAsync(monsterId, ct);
            if (template is null) continue;
            state.ActiveCombatants.Add(new Combatant
            {
                Id = Guid.NewGuid().ToString("N")[..8],
                MonsterId = template.Id!,
                Name = template.Name,
                ArmorClass = template.ArmorClass,
                CurrentHp = template.HitPoints,
                MaxHp = template.HitPoints,
                AttackBonus = template.AttackBonus,
                DamageDice = template.DamageDice,
                DamageType = template.DamageType
            });
            state.Log.Add(new LogEntry { Kind = LogKind.Combat, Text = $"{template.Name} appears! (AC {template.ArmorClass}, HP {template.HitPoints})" });
        }
    }

    private void LogRoll(GameState state, DiceRollResult roll, ActionOption action, CheckResult result)
    {
        string tactic = roll.Tactic == RollTactic.Advantage ? " (advantage)" : roll.Tactic == RollTactic.Disadvantage ? " (disadvantage)" : "";
        state.Log.Add(new LogEntry
        {
            Kind = LogKind.Roll,
            Text = $"{action.Label}: rolled {roll.Total}{tactic} → total {result.Total} vs DC {result.Dc}: {(result.Success ? "SUCCESS" : "FAILURE")}" +
                   (result.CriticalSuccess ? " (critical!)" : result.CriticalFailure ? " (critical failure!)" : "")
        });
    }
}