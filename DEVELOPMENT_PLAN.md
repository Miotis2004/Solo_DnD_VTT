# Solo D&D 5e Virtual Tabletop - Development Plan

## Overview
This document outlines the phased development plan for a single-player Dungeons & Dragons 5th Edition virtual tabletop application.
The application will be built as a monolithic Windows desktop application utilizing WinUI 3 (Windows App SDK) and C# for the frontend, with MongoDB for persistence. The solution will target .NET 10 and use a `.slnx` solution file.

The Virtual DM (Game Logic) is fully rules-driven and data-driven, without the use of LLMs or AI.

## Phase 1: Project Initialization & Setup
**Goal:** Establish the foundational solution architecture, projects, and local development environment.

*   **Step 1.1: Create the .NET 10 Solution**
    *   The working solution directory is SoloDnDVTT.
    *   Create four main projects:
        *   `Domain` (Class Library for game rules, models, interfaces, and state machine logic).
        *   `Infrastructure` (Class Library for MongoDB context and database repositories).
        *   `UI` (WinUI 3 App for XAML views, MVVM ViewModels, 4-card layout, Admin pages).
        *   `Tests` (xUnit test project for domain logic).
*   **Step 1.2: Configure Dependency Injection**
    *   Set up Dependency Injection (e.g., using `Microsoft.Extensions.Hosting`) in the `UI` project to wire up ViewModels, Domain services, and Infrastructure repositories.
*   **Step 1.3: Configure MongoDB Connection**
    *   Install the MongoDB C# Driver in the `Infrastructure` project.
    *   Set up a singleton MongoDB context pointing to `mongodb://localhost:27017/`.
    *   Define database and collection names in configuration.

## Phase 2: Domain Modeling & Database Schemas
**Goal:** Design the data structures for all game entities and create seeding scripts.

*   **Step 2.1: Define Base Schemas**
    *   Create strongly-typed C# models in the `Domain` project for all base entities:
        *   `Character`
        *   `Campaign`
        *   `Adventure`
        *   `Monster`
        *   `NPC`
        *   `Spell`
        *   `Item`
    *   Ensure mechanical fields (e.g., damage dice, bonuses) are structured data types, not flat strings.
*   **Step 2.2: Design the Adventure State Machine (Virtual DM Nodes)**
    *   Define schemas for `Node` (representing a scene/encounter).
    *   Define schemas for `ActionOption` (valid actions for a node).
    *   Define schemas for `Transition` (rules for moving to the next node based on actions and check results).
    *   Define `SituationType` enums (Combat, Exploration, Social, Rest).
*   **Step 2.3: Implement Database Repositories**
    *   Create repository interfaces in the `Domain` project and MongoDB-specific implementations in the `Infrastructure` project for all entities.
    *   Ensure strict schema validation is enforced before saving documents.
*   **Step 2.4: Create Seed Scripts**
    *   Develop a startup script or service to seed initial SRD data.
    *   Seed Data requirements:
        *   At least 1 test Campaign.
        *   Exactly 2 test Adventures within that Campaign.
        *   A handful of standard SRD Monsters (e.g., Goblin, Skeleton).
        *   A few SRD Spells and Items to support testing.
        *   Sample NPCs.

## Phase 3: Core Mechanics & Domain Logic
**Goal:** Implement 5e rules logic (stat calculation, combat math) in the domain layer.

*   **Step 3.1: Character Stat Calculation**
    *   Implement logic to calculate derived stats (Max HP, AC, Proficiency Bonus, Save DCs) based on base ability scores, class, and level.
    *   Write xUnit tests to verify these calculations against 5e SRD rules.
*   **Step 3.2: Check and Roll Resolution**
    *   Implement domain logic to accept a UI-provided dice roll (e.g., `14`), apply the character's relevant modifiers, and determine success/failure against a given DC.
*   **Step 3.3: Combat and Resource Mechanics**
    *   Implement damage application logic (reducing HP, handling defeat/death).
    *   Implement spellcasting logic (consuming spell slots based on level).
    *   Implement resting logic (Short Rest for partial recovery, Long Rest for full recovery of HP and spell slots).
    *   Write comprehensive xUnit tests for combat state changes and resource consumption.

## Phase 4: Virtual DM Engine (Domain)
**Goal:** Build the engine that traverses Adventure nodes and processes player actions.

*   **Step 4.1: Game State Tracking**
    *   Extend the `Character` schema (or create a new `GameState` entity) to track the current `CampaignId`, `AdventureId`, and current `NodeId`.
    *   Ensure state updates are persisted to MongoDB immediately after every action.
*   **Step 4.2: Node Evaluation and Action Generation**
    *   Implement an engine service that reads the current node.
    *   Based on the node's `SituationType` and current game state, dynamically generate the available list of actions (e.g., "Attack Goblin", "Cast Magic Missile", "Flee").
*   **Step 4.3: Action Resolution & State Transitions**
    *   Implement the handler for processing an action chosen by the player.
    *   Process the required dice roll (provided by the UI).
    *   Apply combat math, resource changes, or narrative outcomes.
    *   Determine and persist the transition to the next `NodeId`.

## Phase 5: UI - App Shell & Navigation
**Goal:** Build the main application shell and navigation structure in WinUI 3.

*   **Step 5.1: Navigation Setup**
    *   Implement a `NavigationView` (hamburger menu) as the root layout.
    *   Create main navigation items to switch between "Play Game" and "Admin Data Ingestion".
*   **Step 5.2: MVVM Framework**
    *   Set up a base ViewModel architecture (e.g., using CommunityToolkit.Mvvm).
    *   Configure navigation service to navigate between pages via ViewModels.

## Phase 6: UI - Admin Tools
**Goal:** Build the WinUI 3 pages for data ingestion.

*   **Step 6.1: Admin Pages Setup**
    *   Create the Admin dashboard page within the navigation structure.
*   **Step 6.2: JSON Ingestion Forms**
    *   Create a TextBox component for pasting raw JSON for different entity types.
    *   Hook up a submit button command to a ViewModel that processes the JSON, validates it against schemas, and calls Infrastructure repositories to persist to MongoDB.
    *   Display clear success or error messages using an `InfoBar` or dialog (handling schema validation failures).

## Phase 7: UI - Game Layout
**Goal:** Build the core 4-card gameplay interface in WinUI 3.

*   **Step 7.1: Pre-Game Screens**
    *   Build Character Creation/Selection page.
    *   Build Campaign and Adventure Selection page (filtering Adventures by the chosen Campaign).
*   **Step 7.2: The 4-Card Layout**
    *   Implement a responsive XAML layout (using `Grid` and `StackPanel`) containing the four required sections/cards: Virtual DM, Character Sheet, Dice, and Actions.
*   **Step 7.3: Virtual DM & Actions Cards**
    *   Bind the Virtual DM section to display the narrative text from the current node via the active ViewModel.
    *   Bind the Actions section to dynamically render buttons based on the available actions returned by the Domain engine.
*   **Step 7.4: Dice Card Implementation**
    *   Implement local random number generation for standard dice (d4, d6, d8, d10, d12, d20, d100).
    *   Implement UI toggles for Advantage/Disadvantage (rolling twice and taking the higher/lower).
    *   Ensure the selected action and the resulting roll are processed by the ViewModel and passed to the Domain engine.
*   **Step 7.5: Character Sheet Card**
    *   Display live stats, HP, spell slots, and inventory.
    *   Ensure this section automatically refreshes (via `INotifyPropertyChanged`) whenever the game state is updated.

## Phase 8: Final Polish & Verification
**Goal:** Ensure all systems integrate smoothly and meet non-functional requirements.

*   **Step 8.1: End-to-End Walkthrough**
    *   Play through the 2 seeded Adventures from start to finish.
    *   Verify that navigating away and back does not lose state and resumes at the exact node.
*   **Step 8.2: Validation of "No AI" Rule**
    *   Code review to guarantee all outcomes and narrative text strictly originate from the database nodes or hardcoded 5e rules, with zero external LLM dependencies.
*   **Step 8.3: Local Deployment Verification**
    *   Confirm the solution builds cleanly and runs locally on Windows with MongoDB default settings without requiring complex environment setup.
