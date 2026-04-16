# Brewery Game — Plan 3: Tank Entities & NPC Interaction

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add interactive tank entities (fermentator, kettle, bright beer tank) with visual representation, status display, and NPC interaction system (barman in town).

**Architecture:** Tank entities as drawable game objects with state machines, NPC system with dialog trees, UI panels for tank interaction and NPC dialog.

**Tech Stack:** MonoGame 3.8+, System.Text.Json for NPC data, custom state machine for tank brewing progress.

---

## 1. Overview

Plan 3 transforms the static brewery map from Plan 2 into an interactive environment where:
- Tanks appear as visual entities (not just collision obstacles)
- Each tank has state (empty/preparing/brewing/fermenting/ready) with visual feedback
- Clicking/interacting with tanks opens a panel showing tank status (contents, time remaining, fermenting progress)
- NPC Barman appears in town, provides daily gossip/market trends, and can discuss beer sales
- Dialog system supports branching conversations

**Key deliverables:**
- Tank entity classes (Mash Tun, Kettle, Fermentator, Bright Beer Tank)
- Tank state machine (Empty → Brewing → Fermenting → Done)
- Visual tank rendering on map with state indicators (color, glow effects)
- Interaction trigger zones → open tank UI panel
- NPC Barman with dialog tree system
- NPC appearance in town map (TownScene stub)
- Dialog panel UI (shows NPC portrait, text, response buttons)

---

## 2. Architecture & Integration

### 2.1 New Components

**Tank Entity Classes** (Entities/Tanks/)
- `ITank` interface — defines tank contract (state, contents, time remaining)
- `Fermentator` — primary brewing vessel (30L default, 5-day fermentation)
- `Kettle` — cooking vessel (20L, 2-hour boil)
- `MashTun` — mashing vessel (25L, 1.5-hour mash)
- `BrightBeerTank` — conditioning vessel (30L, 7-day aging)
- `TankState` enum — Empty, Preparing, Brewing, Fermenting, Ready, Cleaning

**Tank Rendering** (Entities/Tanks/)
- `TankRenderer` — draws tank sprite with state-based tint (gray=empty, blue=fermenting, green=ready)
- Tank sprite assets: 32×32 PNG for each tank type

**NPC System** (Entities/NPCs/)
- `NPC` base class — position, sprite, name, dialog tree reference
- `Barman` — NPC in town, sells tips, gives market gossip
- `DialogTree` — loaded from JSON, branching conversation data
- `DialogNode` — single conversation line, response options, next node references

**Interaction System** (Core/)
- `InteractionManager` — tracks active interaction, broadcasts dialog requests
- Event: `OnNPCInteraction(NPC npc)` — fired when player enters NPC trigger zone

**UI System** (UI/)
- `TankPanel` — displays tank status (state, contents, time %, fill gauge)
- `DialogPanel` — displays NPC portrait, text, response buttons
- Panel manager — opens/closes panels, handles input

### 2.2 File Structure

```
BreweryGame/
├── Entities/
│   ├── Tanks/
│   │   ├── ITank.cs                    # Tank interface
│   │   ├── TankState.cs                # State enum
│   │   ├── TankBase.cs                 # Abstract tank class
│   │   ├── Fermentator.cs              # Fermentation vessel
│   │   ├── Kettle.cs                   # Cooking vessel
│   │   ├── MashTun.cs                  # Mashing vessel
│   │   ├── BrightBeerTank.cs           # Aging vessel
│   │   ├── TankRenderer.cs             # Visual rendering
│   │   └── TankSprite.cs               # Sprite asset references
│   └── NPCs/
│       ├── NPC.cs                      # Base NPC class
│       ├── Barman.cs                   # Town barman NPC
│       └── DialogTree.cs               # Dialog branching system
├── Core/
│   ├── InteractionManager.cs           # Trigger-based interaction
│   └── DialogManager.cs                # Dialog state & progression
├── UI/
│   ├── TankPanel.cs                    # Tank status display
│   ├── DialogPanel.cs                  # NPC conversation UI
│   └── PanelManager.cs                 # UI panel orchestration
├── Scenes/
│   ├── BreweryScene.cs                 # (updated: add tanks, interaction)
│   └── TownScene.cs                    # (new: town map with NPCs)
├── Content/
│   ├── Sprites/Tanks/
│   │   ├── fermentator.png             # 32×32 tank sprite
│   │   ├── kettle.png                  # 32×32 tank sprite
│   │   ├── mash-tun.png                # 32×32 tank sprite
│   │   └── bright-beer-tank.png        # 32×32 tank sprite
│   ├── Sprites/NPCs/
│   │   └── barman.png                  # 32×32 NPC sprite
│   ├── Data/
│   │   ├── npcs.json                   # NPC definitions
│   │   └── dialog-trees.json           # Dialog tree data
│   └── Maps/
│       └── town.tmx                    # Town map (new)
└── Tests/
    ├── Entities/Tanks/TankTests.cs
    └── Core/DialogManagerTests.cs
```

### 2.3 Integration with Plan 2

**BreweryScene changes:**
- Create tank instances at load (hardcode positions for now, later driven by Tiled)
- Add TankRenderer to draw tanks on top of floor, below player
- Wire up collision trigger zones to InteractionManager
- TankPanel subscribed to tank interaction events

**SceneManager:** Add TownScene as second scene, switchable via UI or proximity

**Content:** New Tiled map for town (30×20 tiles, NPC zones, interaction areas)

---

## 3. Tank State Machine & Rendering

### 3.1 Tank Lifecycle

```
[Empty] 
  ↓ (load ingredients)
[Preparing] (brief setup phase, <5 min)
  ↓
[Brewing] (active process, temperature monitored)
  ↓
[Fermenting] (yeast acting, 3-5 days for beer)
  ↓ (optional: post-fermentation additives)
[Ready] (done, awaiting transfer)
  ↓ (manual transfer to next tank)
[Empty]
```

### 3.2 Visual Feedback

Each tank state has distinct visual appearance:

| State | Color | Glow | Icon |
|-------|-------|------|------|
| Empty | Gray | None | — |
| Preparing | Light Blue | Slow pulse | ⚙ |
| Brewing | Orange/Red | Fast pulse | 🔥 |
| Fermenting | Dark Blue | Slow pulse | 🧫 |
| Ready | Green | Steady glow | ✓ |
| Cleaning | White | None | ✓ |

Rendering uses sprite tint + overlay glow sprite (additive blending for glow effect).

---

## 4. Dialog System & NPC

### 4.1 DialogTree JSON Format

```json
{
  "npc_id": "barman",
  "npc_name": "Barman",
  "npc_sprite": "Sprites/NPCs/barman",
  "dialog_trees": {
    "greeting": {
      "0": {
        "text": "Cześć! Słyszałem, że piwo się robi dobrze...",
        "speaker": "barman",
        "responses": [
          { "text": "Nic specjalnego", "next_node": "1" },
          { "text": "Próbuję nowego stylu", "next_node": "2" }
        ]
      },
      "1": {
        "text": "Szkoda. Klienci czekają na coś wyjątkowego.",
        "speaker": "barman",
        "responses": [
          { "text": "Dziękuję za poradę", "next_node": "end" }
        ]
      },
      "2": {
        "text": "To dobrze! Rynek lubi nowości. Powodzenia!",
        "speaker": "barman",
        "responses": [
          { "text": "Dziękuję!", "next_node": "end" }
        ]
      }
    }
  }
}
```

### 4.2 DialogManager Responsibility

- Loads dialog trees from JSON
- Tracks current dialog state (which NPC, which node)
- Broadcasts dialog display requests to UI
- Handles player response selection
- Returns to normal play when dialog ends

---

## 5. Interaction & UI Panels

### 5.1 Interaction Flow

```
Player enters trigger zone (e.g., fermentator_zone)
  ↓
CollisionSystem.OnTriggerEnter fires
  ↓
InteractionManager.SetActiveInteraction(tank_entity)
  ↓
BreweryScene receives interaction event
  ↓
Shows TankPanel (tank status, action buttons)
  ↓
Player clicks "Talk" or "OK", panel closes
  ↓
Player exits zone
  ↓
InteractionManager.ClearActiveInteraction()
```

### 5.2 TankPanel Layout

```
┌─────────────────────────┐
│ Fermentator             │
├─────────────────────────┤
│ Status: Fermenting      │
│ Contents: Porter Ale    │
│ Progress: ████░░░ 60%   │
│ Time left: 2d 14h       │
├─────────────────────────┤
│ [Transfer] [Close]      │
└─────────────────────────┘
```

### 5.3 DialogPanel Layout

```
┌──────────────────────────────┐
│ [Portrait] Barman            │
├──────────────────────────────┤
│ "Cześć! Jak tam produkcja?"  │
│                              │
│ [1] Dobrze                   │
│ [2] Mam problemy             │
│ [3] (exit)                   │
└──────────────────────────────┘
```

---

## 6. Testing Strategy

### 6.1 Unit Tests

**TankTests.cs**
- `Tank_Initialize_HasEmptyState` — new tank starts empty
- `Tank_Brew_TransitionsFromEmptyToPreparing` — state transitions
- `Tank_TimerExpires_TransitionsToNextState` — timer-driven progression
- `Tank_GetRenderColor_ReturnsCorrectTint` — visual state matches logic

**DialogManagerTests.cs**
- `DialogManager_LoadTree_ParsesJsonCorrectly` — JSON loading
- `DialogManager_SelectResponse_AdvancesToNextNode` — branching logic
- `DialogManager_EndDialog_ClearsCurrentTree` — cleanup

### 6.2 Integration Tests

- Create BreweryScene with 4 tank instances, verify all render without error
- Load TownScene with Barman NPC, verify scene loads
- Simulate interaction trigger, verify TankPanel opens
- Simulate dialog response, verify next node displays

---

## 7. Success Criteria

- [ ] Tank entity classes created, all 4 tank types implemented
- [ ] Tank state machine works (transitions on timer expiration)
- [ ] Tank rendering shows correct color/glow for each state
- [ ] Dialog system loads JSON, supports branching, advances on response
- [ ] BreweryScene integrates 4 tanks, displays them visually
- [ ] TownScene created with Barman NPC positioned
- [ ] Interaction trigger zones → TankPanel/DialogPanel appear
- [ ] All Plan 2 tests still pass (backward compatibility)
- [ ] 8+ new unit tests pass (tanks, dialog)
- [ ] Game builds with 0 errors, 0 warnings
- [ ] Manual test: Click tank → panel shows; click response → dialog progresses

---

## 8. Cleanup & Deferred Work

**Not in scope for Plan 3:**
- Tank upgrade/purchasing (Plan 4+)
- Time system (day/night cycle — Plan 5+)
- Actual brewing logic (ingredients, parameters — Plan 6+)
- Worker assignment to tasks (Plan 7+)
- Economy/sales system (Plan 8+)

**Deferred for future enhancement:**
- Load tank positions from Tiled map (currently hardcoded)
- Animated tank glow (static tint acceptable for MVP)
- Multiple NPC types (only Barman in Plan 3)
- Save/load dialog state across sessions

---

## 9. Next Steps (Plan 4+)

- **Plan 4:** Tank upgrades, tank purchasing, expanded equipment
- **Plan 5:** Time system (day/night), real-time brewing progress
- **Plan 6:** Brewing logic (ingredients, beer parameters, quality tracking)
- **Plan 7:** Worker system (assignment, error rates, wages)
- **Plan 8:** Economy & sales (prices, contracts, reputation)

---

## 10. Self-Review Checklist

- [x] No TBDs or incomplete sections
- [x] Architecture clear (Tank base class, NPC base class, interaction flow)
- [x] Testing strategy fits scope (unit tests for logic, integration for scene)
- [x] Deferred work clearly separated
- [x] No ambiguity in state machine or dialog flow
- [x] Scope focused on tanks + NPC, not overreaching
- [x] Backward compatibility maintained (Plan 2 tests still pass)
- [x] File structure organized by responsibility
