# Building System Design
**Date:** 2026-04-18  
**Project:** BreweryGame  

---

## Overview

The building system allows players to purchase and place brewery equipment in their room using a grid. Equipment is unlocked progressively through experience points (XP) and money. The player starts in a small garage and can expand to larger rooms over time. Multiple instances of any equipment tier can exist simultaneously.

---

## Architecture

### New Files

```
Systems/
  BuildingSystem.cs       — grid management, placement validation, placed equipment state
  EquipmentRegistry.cs    — loads and exposes all equipment definitions from JSON
  ExperienceManager.cs    — XP tracking, level thresholds, unlock checks

Scenes/
  BuildScene.cs           — dedicated build mode scene

UI/
  BuildShopPanel.cs       — tabbed shop panel for purchasing equipment
  BuildGridRenderer.cs    — renders grid, placed equipment, placement preview

Content/Data/
  equipment.json          — all equipment definitions (5 tiers × all types)
  rooms.json              — room definitions (size, cost, XP requirement)

save/
  layout.json             — current room and placed equipment (runtime-written)
```

### Integration Points

- `Game1` creates `ExperienceManager` alongside `EconomyManager` and passes it through scenes
- `BreweryScene` gains a `B` keybind → fires `OnRequestSceneChange` to `BuildScene`
- `BreweryScene.LoadContent` reads `save/layout.json` and creates tanks dynamically instead of hardcoded positions
- `BreweryScene.ProcessFermentation` awards XP on each completed batch (10 XP base × style multiplier)
- `TankBase.STATE_DURATION` becomes instance-level, driven by `BrewingTimeMultiplier` from equipment data

### Data Flow

```
Game1
 ├── EconomyManager
 ├── ExperienceManager
 └── BreweryScene ──[B key]──► BuildScene
                                ├── BuildingSystem (grid + placed list)
                                ├── EquipmentRegistry (equipment.json)
                                ├── BuildShopPanel
                                └── BuildGridRenderer
                               [on exit → save/layout.json]
BreweryScene ◄── reads layout.json on LoadContent
```

---

## Rooms

Four rooms unlock sequentially. Each requires both XP and money.

| Room ID | Name | Grid | Cost | XP Required |
|---|---|---|---|---|
| `garage` | Garaż | 6×5 | — (start) | — |
| `workshop` | Warsztat | 10×8 | 2 000 zł | 100 XP |
| `small_hall` | Mała hala | 16×12 | 8 000 zł | 500 XP |
| `large_hall` | Wielka hala | 24×18 | 25 000 zł | 2 000 XP |

One grid cell = 48px (3 × 16px tile). Room upgrade button appears in `BuildScene` when both thresholds are met.

**`rooms.json` format:**
```json
[
  { "id": "garage",     "name": "Garaż",      "gridW": 6,  "gridH": 5,  "cost": 0,     "xpRequired": 0    },
  { "id": "workshop",   "name": "Warsztat",   "gridW": 10, "gridH": 8,  "cost": 2000,  "xpRequired": 100  },
  { "id": "small_hall", "name": "Mała hala",  "gridW": 16, "gridH": 12, "cost": 8000,  "xpRequired": 500  },
  { "id": "large_hall", "name": "Wielka hala","gridW": 24, "gridH": 18, "cost": 25000, "xpRequired": 2000 }
]
```

---

## Equipment Tiers

### Equipment Types

| EquipmentType | TankType (runtime) | Description |
|---|---|---|
| `MashTun` | `TankType.MashTun` | T1–T2 standalone mash tun |
| `Kettle` | `TankType.Kettle` | T1–T2 standalone kettle |
| `BrewhouseSystem` | `TankType.BrewhouseSystem` | T3–T5 integrated multi-vessel brewhouse |
| `Fermentator` | `TankType.Fermentator` | Fermentation vessel |
| `BrightBeerTank` | `TankType.BrightBeerTank` | Conditioning/maturation tank (T3+) |
| `FillingLine` | — | Bottling/canning line, drives BottlingPanel throughput (T1–T5) |
| `Centrifuge` | — | Optional quality upgrade, removes yeast (T4+) |
| `Pasteurizer` | — | Optional quality upgrade, extends shelf life (T4+) |

> **Brewhouse T1/T2:** two separate placeable items (MashTun + Kettle), each 1×1. T3+ is a single `BrewhouseSystem` object that handles mashing and boiling internally.  
> **FillingLine, Centrifuge, Pasteurizer** have no `TankBase` counterpart — they are data-only modifiers read by `BreweryScene` to adjust throughput and quality bonuses.

`EquipmentData` carries a `TankType?` field (nullable) so `BreweryScene` knows which `TankBase` subclass to instantiate when loading the layout.

### Tier Table

#### Brewhouse System

| Tier | Name | Vessels | Capacity | Grid | Cost | XP |
|---|---|---|---|---|---|---|
| T1 | Garnek zacierny + warzelny | 2 osobne (1×1 każdy) | 20L | 1×1 | 100 zł | 0 |
| T2 | Zaciernik + kocioł | 2 osobne (1×1 każdy) | 50L | 1×1 | 500 zł | 50 XP |
| T3 | System 2-naczyniowy | 1 obiekt | 100L | 2×2 | 2 000 zł | 150 XP |
| T4 | System 3-naczyniowy | 1 obiekt | 300L | 3×2 | 7 000 zł | 600 XP |
| T5 | System 5-naczyniowy | 1 obiekt | 1000L | 4×3 | 20 000 zł | 2 500 XP |

> **Note:** T1 and T2 represent two separate placeable items (MashTun + Kettle). T3+ is a single integrated unit.

#### Fermentator

| Tier | Name | Capacity | Grid | Time Multiplier | Cost | XP |
|---|---|---|---|---|---|---|
| T1 | Wiaderko fermentacyjne | 25L | 1×1 | ×3.0 | 50 zł | 0 |
| T2 | Fermentator stalowy | 60L | 1×1 | ×2.0 | 300 zł | 100 XP |
| T3 | Cylindrokoniczny 150L | 150L | 2×1 | ×1.5 | 1 500 zł | 300 XP |
| T4 | Cylindrokoniczny 500L | 500L | 2×2 | ×1.0 | 5 000 zł | 800 XP |
| T5 | Cylindrokoniczny 2000L | 2000L | 3×2 | ×0.6 | 15 000 zł | 2 000 XP |

#### Bright Beer Tank (from T3)

| Tier | Name | Capacity | Grid | Cost | XP |
|---|---|---|---|---|---|
| T3 | Leżak 120L | 120L | 2×1 | 1 200 zł | 300 XP |
| T4 | Leżak 400L | 400L | 2×2 | 4 000 zł | 800 XP |
| T5 | Leżak 1500L | 1500L | 3×2 | 12 000 zł | 2 000 XP |

#### Filling Line

| Tier | Name | Throughput | Grid | Cost | XP |
|---|---|---|---|---|---|
| T1 | Rozlew ręczny | 20L/h | 1×1 | 80 zł | 0 |
| T2 | Półautomat rozlewniczy | 50L/h | 1×1 | 400 zł | 100 XP |
| T3 | Automat rozlewniczy | 150L/h | 2×1 | 1 800 zł | 300 XP |
| T4 | Linia rozlewnicza | 500L/h | 3×1 | 6 000 zł | 800 XP |
| T5 | Przemysłowa linia rozlewnicza | 2000L/h | 4×2 | 18 000 zł | 2 000 XP |

#### Centrifuge (from T4)

| Tier | Name | Grid | Cost | XP | Effect |
|---|---|---|---|---|---|
| T4 | Wirówka laboratoryjna | 1×1 | 3 000 zł | 800 XP | +5% reputation per batch |
| T5 | Wirówka przemysłowa | 2×1 | 10 000 zł | 2 000 XP | +10% reputation per batch |

#### Pasteurizer (from T4)

| Tier | Name | Grid | Cost | XP | Effect |
|---|---|---|---|---|---|
| T4 | Pasteryzator tunelowy | 2×1 | 4 000 zł | 800 XP | +5% sell price |
| T5 | Pasteryzator flash | 2×2 | 12 000 zł | 2 000 XP | +12% sell price |

---

## Experience System

### XP Thresholds (levels)

| Level | XP Required | Label |
|---|---|---|
| 1 | 0 | Hobbysta |
| 2 | 50 | Amator |
| 3 | 150 | Półprofesjonalista |
| 4 | 400 | Profesjonalista |
| 5 | 1 000 | Ekspert |
| 6 | 2 500 | Mistrz Piwowarstwa |

### XP Awards

- Base: **10 XP** per completed batch
- Multiplier per style: standard styles ×1.0, complex styles (e.g. Porter Ale with additives) ×1.5
- Centrifuge/Pasteurizer present: +2 XP bonus per batch

### `ExperienceManager` API

```csharp
public class ExperienceManager
{
    public int TotalXp { get; private set; }
    public int Level { get; }                         // 1–6
    public void AddXp(int amount);
    public bool IsEquipmentUnlocked(int xpRequired);
}
```

---

## BuildingSystem

```csharp
public class BuildingSystem
{
    public RoomData CurrentRoom { get; }
    public IReadOnlyList<PlacedEquipment> PlacedItems { get; }

    public bool CanPlace(EquipmentData equipment, int gridX, int gridY);
    public bool Place(EquipmentData equipment, int gridX, int gridY);  // deducts money
    public bool Remove(int placedId);                                   // refunds 50%
    public bool Move(int placedId, int newGridX, int newGridY);  // returns false if target occupied
    public void UpgradeRoom(RoomData newRoom);                          // deducts money + XP check
    public void SaveLayout(string path);
    public void LoadLayout(string path);
}

public record PlacedEquipment(int Id, EquipmentData Equipment, int GridX, int GridY);
```

---

## BuildScene UI

### Layout

```
┌─────────────────────────────────────────────────┐
│  [Wyjdź]        Portfel: 1500zł   XP: 230       │
│  [Ulepsz salę →  Warsztat (2000zł / 100XP)]      │
├────────────────────────┬────────────────────────┤
│                        │ SKLEP                   │
│    SIATKA              │ [Warzelnia][Ferment][..] │
│    POMIESZCZENIA       │                         │
│    (grid z             │  > Wiaderko 25L          │
│     ustawionym         │    50zł | 0 XP | 1×1    │
│     sprzętem)          │  ░ Fermentator stal.    │
│                        │    300zł | 100XP ← lock │
│                        │                         │
└────────────────────────┴────────────────────────┘
```

### Interaction

- **Klik na sprzęt w sklepie** → gracz "trzyma" obiekt, kursor zmienia się w podgląd
- **Ruch kursorem po siatce** → podgląd placement: zielony (wolne), czerwony (zajęte/poza)
- **Lewy klik na siatce** → potwierdź placement, pobiera pieniądze
- **Prawy klik na ustawiony sprzęt** → menu: Przesuń / Sprzedaj (zwrot 50%)
- **Escape** → anuluj trzymany obiekt; jeśli nic nie trzymasz → wyjście z BuildScene
- **Przycisk "Wyjdź"** → zapisz layout → powrót do BreweryScene

---

## save/layout.json Format

```json
{
  "room": "garage",
  "placed": [
    { "id": 1, "equipmentId": "mashtun_t1",     "gridX": 0, "gridY": 0 },
    { "id": 2, "equipmentId": "kettle_t1",       "gridX": 2, "gridY": 0 },
    { "id": 3, "equipmentId": "fermentator_t1",  "gridX": 0, "gridY": 2 },
    { "id": 4, "equipmentId": "filling_t1",      "gridX": 2, "gridY": 2 }
  ]
}
```

---

## BreweryScene Changes

- `LoadContent` reads `layout.json` → creates tank instances from placed equipment data
- `TankBase` gets `BrewingTimeMultiplier` property; `STATE_DURATION` becomes `BASE_DURATION / multiplier`
- `ProcessFermentation` calls `ExperienceManager.AddXp()` on batch completion
- Hardcoded tank creation (4 lines in current `LoadContent`) replaced by layout-driven loop

---

## Error Handling

- Missing `layout.json` on first run → create default layout (T1 equipment, garage room)
- Malformed JSON → log error, fall back to default layout
- Insufficient funds on purchase → show error message in shop panel, do not place
- Equipment placed outside new room bounds after room downgrade → not applicable (rooms only upgrade)

---

## Out of Scope

- Demolishing/rebuilding rooms (only upgrade path)
- Equipment animations in BuildScene
- Multiplayer sync
- Undo/redo history
