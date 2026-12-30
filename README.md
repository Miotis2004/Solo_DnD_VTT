# Solo DnD VTT

A single-player, local **Dungeons & Dragons 5e Virtual Tabletop**. One person plays a
rules-driven "Virtual DM" against seeded adventures — **no LLM/AI involved**. Every
outcome is resolved by deterministic D&D 5e rules running in-process, persisted to
MongoDB so you can close the app and resume later.

Built with **.NET 10**, **WinUI 3** (Windows App SDK), and **MongoDB**.

---

## Solution layout

```
SoloDnDVTT.slnx
├── src/SoloDnDVTT.Domain           # Pure rules engine + entities (no UI, no Mongo)
├── src/SoloDnDVTT.Infrastructure   # MongoDB repositories, options, seed data
├── src/SoloDnDVTT.UI               # WinUI 3 desktop app (MVVM)
├── tests/SoloDnDVTT.Tests          # xUnit tests for the engine + services
└── tools/DbSmoke                   # Console smoke-test for seeding + graph integrity
```

Dependency flow: `UI → Infrastructure → Domain`. The Domain layer has no external
dependencies beyond the base class library, which keeps all game rules unit-testable.

---

## Prerequisites

- **.NET 10 SDK** (tested with 10.0.401)
- **Windows** with the Windows App SDK runtime (WinUI 3 desktop)
- **MongoDB** running at `mongodb://localhost:27017/`

Mongo settings live in `src/SoloDnDVTT.UI/appsettings.json` under the `MongoDb`
section (`ConnectionString`, `DatabaseName`). Defaults point at localhost.

---

## Build & run

```powershell
# Build everything
dotnet build SoloDnDVTT.slnx

# Run the test suite
dotnet test SoloDnDVTT.slnx

# Launch the desktop app
dotnet run --project src/SoloDnDVTT.UI

# Verify seeding + adventure-graph integrity against a live MongoDB
dotnet run --project tools/DbSmoke
```

On first launch the app seeds the database automatically (idempotent — it only seeds
when the campaigns collection is empty). You can also seed from the in-app **Admin**
page or by running `tools/DbSmoke`.

---

## Seeded data

The seeder (`src/SoloDnDVTT.Infrastructure/DataSeeder.cs`) provisions:

- **1 Campaign** — *Triboar Frontier*
- **2 Adventures**
  - *Goblin Ambush* — trail → goblin fight → victory/escape → roadside camp
  - *Crypt of the Bones* — entrance → altar or tomb (skeleton fight) → exit
- **Monsters** — Goblin (AC 15, 7 HP), Skeleton (AC 13, 13 HP)
- **Spells** — Fire Bolt, Magic Missile, Cure Wounds
- **Items** — Potion of Healing, Longsword, Leather Armor, Shield
- **NPCs** — Elder Rowan, Sister Garrott (with dialogue lines)

`tools/DbSmoke` additionally validates that every `StartNodeId`, transition target,
monster spawn, and granted item referenced by an adventure actually exists.

---

## How the game works

### The Virtual DM (rules-driven, no AI)

The **AdventureEngine** (`src/SoloDnDVTT.Domain/Services/AdventureEngine.cs`) walks a
graph of `AdventureNode`s. Each node offers `ActionOption`s. Resolving an action:

1. Rolls the appropriate check (attack, ability, skill, saving throw) using a d20 the
   **UI supplies** (the player rolls physically/virtually; the app records and resolves it).
2. Applies the check result (success/failure, criticals on natural 20/1).
3. Finds the first matching `Transition` (`PlayerDefeated` > outcome > `Always`).
   - A matched transition with a `NextNodeId` moves the player on and applies its effect.
   - A matched transition **with no next node ends the adventure**.
   - **No matching transition keeps the player at the current node** — this is how
     "nothing comes of it" and continued combat are modeled.
4. If enemies are still alive and the player stayed put, **monsters take a turn**
   (attack rolls vs. the player's AC, or death saves if the player is at 0 HP).
5. When the last enemy in a node is defeated, the engine sets a `cleared-<nodeId>` flag,
   which unlocks gated actions (e.g. "Press on", "Leave the tomb").

### Combat & character rules implemented

- Ability modifiers `(score − 10) / 2`, proficiency bonus by level.
- Max HP from class Hit Die + Con mod; AC = 10 + Dex + armor/equipment bonuses.
- Attack bonus, spell attack bonus, spell save DC.
- Advantage/disadvantage (double d20, keep high/low) — single d20 only.
- Temporary HP absorbing damage first; healing capped at Max HP.
- **Death saving throws** (nat 20 → 1 HP, nat 1 → two failures, 3✓ stable / 3✗ dead).
- **Short rest** (spend Hit Dice, roll die + Con mod) and **long rest** (full recovery,
  half Hit Dice kept, slots and death saves reset).
- Spell slots per level, cantrips free, slot consumption/refund.

### Dice

`DiceService` parses notations like `2d6+3`, `1d20`, `d100` (count 1–100, sides 2–1000).
The UI provides the d20 for checks; the engine rolls damage and monster attacks. An
injectable `IRng` makes every roll deterministic in tests.

### State & resume

`GameState` (character snapshot, current node, active combatants, flags, log, finished
flag) is persisted after every action under a fixed id, so the Play page can **resume**
an in-progress adventure or abandon it.

---

## The UI

A WinUI 3 shell with a `NavigationView` and two panes:

- **Play Game** — pick/create a character (4d6-drop-lowest ability rolls), choose a
  campaign + adventure, start or resume a session. The in-game view is a 2×2 card layout:
  **Virtual DM** (narrative + log), **Actions**, **Dice** (d4–d100, advantage/disadvantage,
  roll history), and **Character Sheet** (HP, abilities, spells, inventory, enemies).
- **Admin Data** — seed the database, refresh collection counts, and ingest custom JSON
  entities with strict schema validation and success/error feedback.

---

## Tests

`tests/SoloDnDVTT.Tests` covers the engine and services with deterministic fakes
(in-memory repositories + a scripted RNG):

- Dice parsing/ranges/advantage-disadvantage
- Character sheet derived values (HP, AC, proficiency, spell DC)
- Check resolution incl. criticals and proficiency
- Combat (temp HP, healing caps, death saves)
- Short/long rest
- Spell slot consumption
- Adventure engine (movement, effects, combat counterattacks, cleared-flag gating,
  action filtering, rest, resume, error cases)

**65 tests, all passing.**

---

## Notes & constraints honored

- Monolithic WinUI 3 + C# app on .NET 10 with a `.slnx` solution.
- DI via `Microsoft.Extensions.Hosting` / `Microsoft.Extensions.DependencyInjection`.
- Strict schema validation (`SchemaValidator`) before any save.
- UI-provided dice rolls are passed into the engine; the engine never invents the d20.
- All changes stay inside this directory; MongoDB is the only external service.