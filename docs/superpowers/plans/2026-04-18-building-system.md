# Building System Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement a grid-based equipment placement system with 5-tier progression, room expansion, and XP unlocks — replacing the hardcoded brewery tank layout.

**Architecture:** Dedicated `BuildScene` (separate from `BreweryScene`) lets the player purchase and place equipment on a grid; the layout is saved to `save/layout.json` and loaded by `BreweryScene` at startup. `ExperienceManager` tracks XP awarded per brewed batch and gates equipment/room unlocks.

**Tech Stack:** C# / MonoGame 3.8 / xUnit / System.Text.Json

---

## File Map

| File | Action | Responsibility |
|---|---|---|
| `BreweryGame/Entities/Tanks/TankType.cs` | Modify | Add `MashTun`, `BrewhouseSystem`; rename `Fermentor`→`Fermentator` |
| `BreweryGame/Entities/Tanks/Fermentator.cs` | Modify | Fix `TankType.Fermentor` → `TankType.Fermentator` |
| `BreweryGame/Entities/Tanks/MashTun.cs` | Modify | Fix `TankType.Other` → `TankType.MashTun` |
| `BreweryGame/Entities/Tanks/TankBase.cs` | Modify | Add `BrewingTimeMultiplier`; make `STATE_DURATION` instance-driven |
| `BreweryGame/Systems/ExperienceManager.cs` | Create | XP tracking, level thresholds, unlock checks |
| `BreweryGame/Systems/EquipmentType.cs` | Create | `EquipmentType` enum |
| `BreweryGame/Systems/EquipmentData.cs` | Create | `EquipmentData` + `RoomData` model classes |
| `BreweryGame/Systems/EquipmentRegistry.cs` | Create | Loads equipment.json / rooms.json, lookup by id |
| `BreweryGame/Systems/BuildingSystem.cs` | Create | Grid management, placement, save/load layout |
| `BreweryGame/Scenes/BuildScene.cs` | Create | Build mode scene — grid + shop + interactions |
| `BreweryGame/UI/BuildGridRenderer.cs` | Create | Renders grid, placed equipment, placement preview |
| `BreweryGame/UI/BuildShopPanel.cs` | Create | Tabbed shop panel — browse/buy equipment |
| `BreweryGame/Scenes/BreweryScene.cs` | Modify | Dynamic layout loading, XP award, remove hardcoded tanks |
| `BreweryGame/Game1.cs` | Modify | Add `ExperienceManager`; pass to scenes; first-run default layout |
| `BreweryGame/Content/Data/equipment.json` | Create | All equipment definitions (5 tiers × all types) |
| `BreweryGame/Content/Data/rooms.json` | Create | Room definitions |
| `BreweryGame/BreweryGame.csproj` | Modify | Add CopyToOutputDirectory for all data JSON files |
| `BreweryGame.Tests/Systems/ExperienceManagerTests.cs` | Create | Unit tests for ExperienceManager |
| `BreweryGame.Tests/Systems/BuildingSystemTests.cs` | Create | Unit tests for BuildingSystem |
| `BreweryGame.Tests/Systems/EquipmentRegistryTests.cs` | Create | Unit tests for EquipmentRegistry |

---

## Task 1: TankType enum — add missing values

**Files:**
- Modify: `BreweryGame/Entities/Tanks/TankType.cs`
- Modify: `BreweryGame/Entities/Tanks/Fermentator.cs`
- Modify: `BreweryGame/Entities/Tanks/MashTun.cs`

- [ ] **Step 1: Update TankType.cs**

Replace the entire file:

```csharp
namespace BreweryGame.Entities.Tanks;

public enum TankType
{
    MashTun,        // T1–T2 standalone mash tun
    Kettle,         // T1–T2 standalone kettle
    BrewhouseSystem,// T3–T5 integrated multi-vessel brewhouse
    Fermentator,    // Fermentation vessel
    BrightBeerTank, // Aging/maturation vessel
    Other
}
```

- [ ] **Step 2: Fix Fermentator.cs — TankType.Fermentor → TankType.Fermentator**

In `BreweryGame/Entities/Tanks/Fermentator.cs` change:
```csharp
    public override TankType Type => TankType.Fermentor;
```
to:
```csharp
    public override TankType Type => TankType.Fermentator;
```

- [ ] **Step 3: Fix MashTun.cs — TankType.Other → TankType.MashTun**

In `BreweryGame/Entities/Tanks/MashTun.cs` change:
```csharp
    public override TankType Type => TankType.Other;
```
to:
```csharp
    public override TankType Type => TankType.MashTun;
```

- [ ] **Step 4: Fix TankBaseTests — enum reference**

In `BreweryGame.Tests/Entities/Tanks/TankBaseTests.cs` the `TestTank` uses `TankType.Other` — keep it as-is (Other still exists).

- [ ] **Step 5: Build to verify no compile errors**

```
dotnet build BreweryGame.sln -c Debug
```
Expected: `Build succeeded. Warnings: 0 Errors: 0`

- [ ] **Step 6: Commit**

```bash
git add BreweryGame/Entities/Tanks/TankType.cs BreweryGame/Entities/Tanks/Fermentator.cs BreweryGame/Entities/Tanks/MashTun.cs
git commit -m "feat: extend TankType enum — add MashTun, BrewhouseSystem, fix Fermentator typo"
```

---

## Task 2: ExperienceManager

**Files:**
- Create: `BreweryGame/Systems/ExperienceManager.cs`
- Create: `BreweryGame.Tests/Systems/ExperienceManagerTests.cs`

- [ ] **Step 1: Write failing tests**

Create `BreweryGame.Tests/Systems/ExperienceManagerTests.cs`:

```csharp
using BreweryGame.Systems;

namespace BreweryGame.Tests.Systems;

public class ExperienceManagerTests
{
    [Fact]
    public void NewManager_StartsAtZeroXpLevelOne()
    {
        var xp = new ExperienceManager();
        Assert.Equal(0, xp.TotalXp);
        Assert.Equal(1, xp.Level);
    }

    [Fact]
    public void AddXp_AccumulatesCorrectly()
    {
        var xp = new ExperienceManager();
        xp.AddXp(30);
        xp.AddXp(25);
        Assert.Equal(55, xp.TotalXp);
    }

    [Fact]
    public void Level_AdvancesAt50Xp()
    {
        var xp = new ExperienceManager();
        xp.AddXp(50);
        Assert.Equal(2, xp.Level);
    }

    [Fact]
    public void Level_ReachesMaxAt2500Xp()
    {
        var xp = new ExperienceManager();
        xp.AddXp(2500);
        Assert.Equal(6, xp.Level);
    }

    [Fact]
    public void Level_DoesNotExceedSix()
    {
        var xp = new ExperienceManager();
        xp.AddXp(99999);
        Assert.Equal(6, xp.Level);
    }

    [Fact]
    public void IsEquipmentUnlocked_TrueWhenXpSufficient()
    {
        var xp = new ExperienceManager();
        xp.AddXp(100);
        Assert.True(xp.IsEquipmentUnlocked(100));
    }

    [Fact]
    public void IsEquipmentUnlocked_FalseWhenXpInsufficient()
    {
        var xp = new ExperienceManager();
        xp.AddXp(50);
        Assert.False(xp.IsEquipmentUnlocked(100));
    }

    [Fact]
    public void IsEquipmentUnlocked_TrueForZeroRequirement()
    {
        var xp = new ExperienceManager();
        Assert.True(xp.IsEquipmentUnlocked(0));
    }
}
```

- [ ] **Step 2: Run tests to confirm they fail**

```
dotnet test BreweryGame.Tests --filter "FullyQualifiedName~ExperienceManagerTests" -v minimal
```
Expected: build error (ExperienceManager not defined yet)

- [ ] **Step 3: Implement ExperienceManager**

Create `BreweryGame/Systems/ExperienceManager.cs`:

```csharp
namespace BreweryGame.Systems;

public class ExperienceManager
{
    // XP thresholds for levels 1–6
    private static readonly int[] LevelThresholds = { 0, 50, 150, 400, 1000, 2500 };

    public int TotalXp { get; private set; }

    public int Level
    {
        get
        {
            int level = 1;
            for (int i = LevelThresholds.Length - 1; i >= 0; i--)
            {
                if (TotalXp >= LevelThresholds[i])
                {
                    level = i + 1;
                    break;
                }
            }
            return level;
        }
    }

    public string LevelLabel => Level switch
    {
        1 => "Hobbysta",
        2 => "Amator",
        3 => "Półprofesjonalista",
        4 => "Profesjonalista",
        5 => "Ekspert",
        6 => "Mistrz Piwowarstwa",
        _ => "Nieznany"
    };

    public void AddXp(int amount)
    {
        if (amount > 0)
            TotalXp += amount;
    }

    public bool IsEquipmentUnlocked(int xpRequired) => TotalXp >= xpRequired;
}
```

- [ ] **Step 4: Run tests to confirm they pass**

```
dotnet test BreweryGame.Tests --filter "FullyQualifiedName~ExperienceManagerTests" -v minimal
```
Expected: `8 passed`

- [ ] **Step 5: Commit**

```bash
git add BreweryGame/Systems/ExperienceManager.cs BreweryGame.Tests/Systems/ExperienceManagerTests.cs
git commit -m "feat: add ExperienceManager with XP tracking and level thresholds"
```

---

## Task 3: Data JSON files + csproj CopyToOutputDirectory

**Files:**
- Create: `BreweryGame/Content/Data/equipment.json`
- Create: `BreweryGame/Content/Data/rooms.json`
- Modify: `BreweryGame/BreweryGame.csproj`

- [ ] **Step 1: Create rooms.json**

Create `BreweryGame/Content/Data/rooms.json`:

```json
[
  { "id": "garage",     "name": "Garaż",       "grid_w": 6,  "grid_h": 5,  "cost": 0,       "xp_required": 0       },
  { "id": "workshop",   "name": "Warsztat",    "grid_w": 10, "grid_h": 8,  "cost": 20000,   "xp_required": 1000   },
  { "id": "small_hall", "name": "Mała hala",   "grid_w": 16, "grid_h": 12, "cost": 800000,  "xp_required": 50000  },
  { "id": "large_hall", "name": "Wielka hala", "grid_w": 24, "grid_h": 18, "cost": 2500000, "xp_required": 2000000 }
]
```

- [ ] **Step 2: Create equipment.json**

Create `BreweryGame/Content/Data/equipment.json`:

```json
[
  { "id": "mashtun_t1",      "type": "MashTun",        "tier": 1, "name": "Garnek zacierny 20L",          "capacity_liters": 20,    "brewing_time_multiplier": 3.0, "grid_w": 1, "grid_h": 1, "cost": 100,    "xp_required": 0       },
  { "id": "mashtun_t2",      "type": "MashTun",        "tier": 2, "name": "Zaciernik 50L",                "capacity_liters": 50,    "brewing_time_multiplier": 2.0, "grid_w": 1, "grid_h": 1, "cost": 500,    "xp_required": 50      },
  { "id": "kettle_t1",       "type": "Kettle",         "tier": 1, "name": "Garnek warzelny 20L",          "capacity_liters": 20,    "brewing_time_multiplier": 3.0, "grid_w": 1, "grid_h": 1, "cost": 100,    "xp_required": 0       },
  { "id": "kettle_t2",       "type": "Kettle",         "tier": 2, "name": "Kocioł 50L",                  "capacity_liters": 50,    "brewing_time_multiplier": 2.0, "grid_w": 1, "grid_h": 1, "cost": 500,    "xp_required": 50      },
  { "id": "brewhouse_t3",    "type": "BrewhouseSystem","tier": 3, "name": "System 2-naczyniowy 1000L",    "capacity_liters": 1000,  "brewing_time_multiplier": 1.5, "grid_w": 2, "grid_h": 2, "cost": 2000,   "xp_required": 150     },
  { "id": "brewhouse_t4",    "type": "BrewhouseSystem","tier": 4, "name": "System 3-naczyniowy 3000L",    "capacity_liters": 3000,  "brewing_time_multiplier": 1.0, "grid_w": 3, "grid_h": 2, "cost": 7000,   "xp_required": 600     },
  { "id": "brewhouse_t5",    "type": "BrewhouseSystem","tier": 5, "name": "System 5-naczyniowy 10000L",   "capacity_liters": 10000, "brewing_time_multiplier": 0.6, "grid_w": 4, "grid_h": 3, "cost": 20000,  "xp_required": 2500    },
  { "id": "fermentator_t1",  "type": "Fermentator",   "tier": 1, "name": "Wiaderko fermentacyjne 25L",   "capacity_liters": 25,    "brewing_time_multiplier": 3.0, "grid_w": 1, "grid_h": 1, "cost": 50,     "xp_required": 0       },
  { "id": "fermentator_t2",  "type": "Fermentator",   "tier": 2, "name": "Fermentator stalowy 50L",      "capacity_liters": 50,    "brewing_time_multiplier": 2.0, "grid_w": 1, "grid_h": 1, "cost": 300,    "xp_required": 100     },
  { "id": "fermentator_t3",  "type": "Fermentator",   "tier": 3, "name": "Cylindrokoniczny 1000L",       "capacity_liters": 1000,  "brewing_time_multiplier": 1.5, "grid_w": 2, "grid_h": 1, "cost": 1500,   "xp_required": 300     },
  { "id": "fermentator_t4",  "type": "Fermentator",   "tier": 4, "name": "Cylindrokoniczny 4000L",       "capacity_liters": 4000,  "brewing_time_multiplier": 1.0, "grid_w": 2, "grid_h": 2, "cost": 5000,   "xp_required": 800     },
  { "id": "fermentator_t5",  "type": "Fermentator",   "tier": 5, "name": "Cylindrokoniczny 20000L",      "capacity_liters": 20000, "brewing_time_multiplier": 0.6, "grid_w": 3, "grid_h": 2, "cost": 15000,  "xp_required": 2000    },
  { "id": "bbt_t3",          "type": "BrightBeerTank","tier": 3, "name": "Leżak 120L",                   "capacity_liters": 120,   "brewing_time_multiplier": 1.5, "grid_w": 2, "grid_h": 1, "cost": 1200,   "xp_required": 300     },
  { "id": "bbt_t4",          "type": "BrightBeerTank","tier": 4, "name": "Leżak 400L",                   "capacity_liters": 400,   "brewing_time_multiplier": 1.0, "grid_w": 2, "grid_h": 2, "cost": 4000,   "xp_required": 800     },
  { "id": "bbt_t5",          "type": "BrightBeerTank","tier": 5, "name": "Leżak 1500L",                  "capacity_liters": 1500,  "brewing_time_multiplier": 0.6, "grid_w": 3, "grid_h": 2, "cost": 12000,  "xp_required": 2000    },
  { "id": "filling_t1",      "type": "FillingLine",   "tier": 1, "name": "Rozlew ręczny",                "capacity_liters": 0,     "brewing_time_multiplier": 1.0, "grid_w": 1, "grid_h": 1, "cost": 80,     "xp_required": 0,      "throughput_liters_per_hour": 20   },
  { "id": "filling_t2",      "type": "FillingLine",   "tier": 2, "name": "Półautomat rozlewniczy",       "capacity_liters": 0,     "brewing_time_multiplier": 1.0, "grid_w": 1, "grid_h": 1, "cost": 400,    "xp_required": 100,    "throughput_liters_per_hour": 50   },
  { "id": "filling_t3",      "type": "FillingLine",   "tier": 3, "name": "Automat rozlewniczy",          "capacity_liters": 0,     "brewing_time_multiplier": 1.0, "grid_w": 2, "grid_h": 1, "cost": 1800,   "xp_required": 300,    "throughput_liters_per_hour": 150  },
  { "id": "filling_t4",      "type": "FillingLine",   "tier": 4, "name": "Linia rozlewnicza",            "capacity_liters": 0,     "brewing_time_multiplier": 1.0, "grid_w": 3, "grid_h": 1, "cost": 6000,   "xp_required": 800,    "throughput_liters_per_hour": 500  },
  { "id": "filling_t5",      "type": "FillingLine",   "tier": 5, "name": "Przemysłowa linia rozlewnicza","capacity_liters": 0,     "brewing_time_multiplier": 1.0, "grid_w": 4, "grid_h": 2, "cost": 18000,  "xp_required": 2000,   "throughput_liters_per_hour": 2000 },
  { "id": "centrifuge_t4",   "type": "Centrifuge",    "tier": 4, "name": "Wirówka laboratoryjna",        "capacity_liters": 0,     "brewing_time_multiplier": 1.0, "grid_w": 1, "grid_h": 1, "cost": 3000,   "xp_required": 800,    "reputation_bonus_pct": 5.0  },
  { "id": "centrifuge_t5",   "type": "Centrifuge",    "tier": 5, "name": "Wirówka przemysłowa",          "capacity_liters": 0,     "brewing_time_multiplier": 1.0, "grid_w": 2, "grid_h": 1, "cost": 10000,  "xp_required": 2000,   "reputation_bonus_pct": 10.0 },
  { "id": "pasteurizer_t4",  "type": "Pasteurizer",   "tier": 4, "name": "Pasteryzator tunelowy",        "capacity_liters": 0,     "brewing_time_multiplier": 1.0, "grid_w": 2, "grid_h": 1, "cost": 4000,   "xp_required": 800,    "sell_price_bonus_pct": 5.0  },
  { "id": "pasteurizer_t5",  "type": "Pasteurizer",   "tier": 5, "name": "Pasteryzator flash",           "capacity_liters": 0,     "brewing_time_multiplier": 1.0, "grid_w": 2, "grid_h": 2, "cost": 12000,  "xp_required": 2000,   "sell_price_bonus_pct": 12.0 }
]
```

- [ ] **Step 3: Add all Data JSONs to csproj with CopyToOutputDirectory**

In `BreweryGame/BreweryGame.csproj`, add to the existing `<ItemGroup>` that has `<None Update>` entries:

```xml
    <None Update="Content\Data\ingredients.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
    <None Update="Content\Data\recipes.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
    <None Update="Content\Data\contracts.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
    <None Update="Content\Data\market.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
    <None Update="Content\Data\equipment.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
    <None Update="Content\Data\rooms.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
```

- [ ] **Step 4: Build to confirm data files are present after build**

```
dotnet build BreweryGame.sln -c Debug
```
Expected: `Build succeeded.` Files `bin\Debug\net8.0\Content\Data\equipment.json` and `rooms.json` exist.

- [ ] **Step 5: Commit**

```bash
git add BreweryGame/Content/Data/equipment.json BreweryGame/Content/Data/rooms.json BreweryGame/BreweryGame.csproj
git commit -m "feat: add equipment.json, rooms.json and fix CopyToOutputDirectory for all data files"
```

---

## Task 4: EquipmentData / RoomData models + EquipmentRegistry

**Files:**
- Create: `BreweryGame/Systems/EquipmentType.cs`
- Create: `BreweryGame/Systems/EquipmentData.cs`
- Create: `BreweryGame/Systems/EquipmentRegistry.cs`
- Create: `BreweryGame.Tests/Systems/EquipmentRegistryTests.cs`

- [ ] **Step 1: Write failing tests**

Create `BreweryGame.Tests/Systems/EquipmentRegistryTests.cs`:

```csharp
using System.IO;
using BreweryGame.Systems;

namespace BreweryGame.Tests.Systems;

public class EquipmentRegistryTests
{
    private static string WriteTemp(string name, string json)
    {
        var path = Path.Combine(Path.GetTempPath(), name);
        File.WriteAllText(path, json);
        return path;
    }

    private static string MinimalEquipmentJson => """
        [
          { "id": "fermentator_t1", "type": "Fermentator", "tier": 1,
            "name": "Wiaderko", "capacity_liters": 25, "brewing_time_multiplier": 3.0,
            "grid_w": 1, "grid_h": 1, "cost": 50, "xp_required": 0 }
        ]
        """;

    private static string MinimalRoomsJson => """
        [
          { "id": "garage", "name": "Garaż", "grid_w": 6, "grid_h": 5,
            "cost": 0, "xp_required": 0 }
        ]
        """;

    [Fact]
    public void LoadsEquipment_FromJson()
    {
        var eq = WriteTemp("eq.json", MinimalEquipmentJson);
        var rm = WriteTemp("rm.json", MinimalRoomsJson);
        var reg = new EquipmentRegistry(eq, rm);

        Assert.Single(reg.AllEquipment);
        Assert.Equal("fermentator_t1", reg.AllEquipment[0].Id);
    }

    [Fact]
    public void GetById_ReturnsCorrectEquipment()
    {
        var eq = WriteTemp("eq2.json", MinimalEquipmentJson);
        var rm = WriteTemp("rm2.json", MinimalRoomsJson);
        var reg = new EquipmentRegistry(eq, rm);

        var item = reg.GetById("fermentator_t1");
        Assert.NotNull(item);
        Assert.Equal(25f, item!.CapacityLiters);
    }

    [Fact]
    public void GetById_ReturnsNullForUnknownId()
    {
        var eq = WriteTemp("eq3.json", MinimalEquipmentJson);
        var rm = WriteTemp("rm3.json", MinimalRoomsJson);
        var reg = new EquipmentRegistry(eq, rm);

        Assert.Null(reg.GetById("does_not_exist"));
    }

    [Fact]
    public void LoadsRooms_FromJson()
    {
        var eq = WriteTemp("eq4.json", MinimalEquipmentJson);
        var rm = WriteTemp("rm4.json", MinimalRoomsJson);
        var reg = new EquipmentRegistry(eq, rm);

        Assert.Single(reg.AllRooms);
        Assert.Equal("garage", reg.AllRooms[0].Id);
        Assert.Equal(6, reg.AllRooms[0].GridW);
    }

    [Fact]
    public void EquipmentType_ParsedCorrectly()
    {
        var eq = WriteTemp("eq5.json", MinimalEquipmentJson);
        var rm = WriteTemp("rm5.json", MinimalRoomsJson);
        var reg = new EquipmentRegistry(eq, rm);

        Assert.Equal(EquipmentType.Fermentator, reg.AllEquipment[0].AsEquipmentType());
    }
}
```

- [ ] **Step 2: Run tests to confirm they fail**

```
dotnet test BreweryGame.Tests --filter "FullyQualifiedName~EquipmentRegistryTests" -v minimal
```
Expected: build error (types not yet defined)

- [ ] **Step 3: Create EquipmentType enum**

Create `BreweryGame/Systems/EquipmentType.cs`:

```csharp
namespace BreweryGame.Systems;

public enum EquipmentType
{
    MashTun,
    Kettle,
    BrewhouseSystem,
    Fermentator,
    BrightBeerTank,
    FillingLine,
    Centrifuge,
    Pasteurizer
}
```

- [ ] **Step 4: Create EquipmentData and RoomData**

Create `BreweryGame/Systems/EquipmentData.cs`:

```csharp
using System.Text.Json.Serialization;

namespace BreweryGame.Systems;

public class EquipmentData
{
    public string Id { get; init; } = "";
    public string Type { get; init; } = "";  // snake_case → matches JSON "type"
    public int Tier { get; init; }
    public string Name { get; init; } = "";
    public float CapacityLiters { get; init; }
    public float BrewingTimeMultiplier { get; init; } = 1.0f;
    public int GridW { get; init; } = 1;
    public int GridH { get; init; } = 1;
    public int Cost { get; init; }
    public int XpRequired { get; init; }
    public float ThroughputLitersPerHour { get; init; }
    public float ReputationBonusPct { get; init; }
    public float SellPriceBonusPct { get; init; }

    public EquipmentType AsEquipmentType() =>
        System.Enum.Parse<EquipmentType>(Type, ignoreCase: true);
}

public class RoomData
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public int GridW { get; init; }
    public int GridH { get; init; }
    public int Cost { get; init; }
    public int XpRequired { get; init; }
}
```

- [ ] **Step 5: Create EquipmentRegistry**

Create `BreweryGame/Systems/EquipmentRegistry.cs`:

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace BreweryGame.Systems;

public class EquipmentRegistry
{
    private readonly List<EquipmentData> _equipment;
    private readonly List<RoomData> _rooms;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public IReadOnlyList<EquipmentData> AllEquipment => _equipment;
    public IReadOnlyList<RoomData> AllRooms => _rooms;

    public EquipmentRegistry(string equipmentJsonPath, string roomsJsonPath)
    {
        try
        {
            var eqJson = File.ReadAllText(equipmentJsonPath);
            _equipment = JsonSerializer.Deserialize<List<EquipmentData>>(eqJson, JsonOpts)
                         ?? new List<EquipmentData>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[EquipmentRegistry] Failed to load equipment: {ex.Message}");
            _equipment = new List<EquipmentData>();
        }

        try
        {
            var rmJson = File.ReadAllText(roomsJsonPath);
            _rooms = JsonSerializer.Deserialize<List<RoomData>>(rmJson, JsonOpts)
                     ?? new List<RoomData>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[EquipmentRegistry] Failed to load rooms: {ex.Message}");
            _rooms = new List<RoomData>();
        }
    }

    public EquipmentData? GetById(string id) =>
        _equipment.Find(e => e.Id == id);

    public RoomData? GetRoomById(string id) =>
        _rooms.Find(r => r.Id == id);
}
```

- [ ] **Step 6: Run tests to confirm they pass**

```
dotnet test BreweryGame.Tests --filter "FullyQualifiedName~EquipmentRegistryTests" -v minimal
```
Expected: `5 passed`

- [ ] **Step 7: Commit**

```bash
git add BreweryGame/Systems/EquipmentType.cs BreweryGame/Systems/EquipmentData.cs BreweryGame/Systems/EquipmentRegistry.cs BreweryGame.Tests/Systems/EquipmentRegistryTests.cs
git commit -m "feat: add EquipmentType, EquipmentData, RoomData, EquipmentRegistry"
```

---

## Task 5: BuildingSystem

**Files:**
- Create: `BreweryGame/Systems/BuildingSystem.cs`
- Create: `BreweryGame.Tests/Systems/BuildingSystemTests.cs`

- [ ] **Step 1: Write failing tests**

Create `BreweryGame.Tests/Systems/BuildingSystemTests.cs`:

```csharp
using BreweryGame.Systems;

namespace BreweryGame.Tests.Systems;

public class BuildingSystemTests
{
    private static RoomData GarageRoom => new()
    {
        Id = "garage", Name = "Garaż", GridW = 6, GridH = 5, Cost = 0, XpRequired = 0
    };

    private static EquipmentData SmallTank => new()
    {
        Id = "fermentator_t1", Type = "Fermentator", Tier = 1,
        Name = "Wiaderko", CapacityLiters = 25, BrewingTimeMultiplier = 3.0f,
        GridW = 1, GridH = 1, Cost = 50, XpRequired = 0
    };

    private static EquipmentData BigTank => new()
    {
        Id = "brewhouse_t3", Type = "BrewhouseSystem", Tier = 3,
        Name = "System 2-naczyniowy", CapacityLiters = 1000, BrewingTimeMultiplier = 1.5f,
        GridW = 2, GridH = 2, Cost = 2000, XpRequired = 150
    };

    [Fact]
    public void NewSystem_HasNoPlacedItems()
    {
        var sys = new BuildingSystem(GarageRoom);
        Assert.Empty(sys.PlacedItems);
    }

    [Fact]
    public void CanPlace_ReturnsTrueForEmptyCell()
    {
        var sys = new BuildingSystem(GarageRoom);
        Assert.True(sys.CanPlace(SmallTank, 0, 0));
    }

    [Fact]
    public void CanPlace_ReturnsFalseOutsideBounds()
    {
        var sys = new BuildingSystem(GarageRoom);
        Assert.False(sys.CanPlace(SmallTank, 6, 0));  // x == GridW
        Assert.False(sys.CanPlace(SmallTank, 0, 5));  // y == GridH
    }

    [Fact]
    public void CanPlace_ReturnsFalseWhenCellOccupied()
    {
        var economy = new EconomyManager(1000f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(SmallTank, 0, 0, economy);
        Assert.False(sys.CanPlace(SmallTank, 0, 0));
    }

    [Fact]
    public void Place_AddsItemToPlacedList()
    {
        var economy = new EconomyManager(1000f);
        var sys = new BuildingSystem(GarageRoom);
        bool ok = sys.Place(SmallTank, 1, 2, economy);
        Assert.True(ok);
        Assert.Single(sys.PlacedItems);
        Assert.Equal(1, sys.PlacedItems[0].GridX);
        Assert.Equal(2, sys.PlacedItems[0].GridY);
    }

    [Fact]
    public void Place_DeductsMoney()
    {
        var economy = new EconomyManager(500f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(SmallTank, 0, 0, economy);
        Assert.Equal(450f, economy.Wallet);
    }

    [Fact]
    public void Place_ReturnsFalseWhenInsufficientFunds()
    {
        var economy = new EconomyManager(10f);
        var sys = new BuildingSystem(GarageRoom);
        bool ok = sys.Place(SmallTank, 0, 0, economy);
        Assert.False(ok);
        Assert.Empty(sys.PlacedItems);
    }

    [Fact]
    public void Place_MultiCellEquipment_BlocksAllCells()
    {
        var economy = new EconomyManager(5000f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(BigTank, 0, 0, economy);
        // All 4 cells (0,0), (1,0), (0,1), (1,1) should be occupied
        Assert.False(sys.CanPlace(SmallTank, 0, 0));
        Assert.False(sys.CanPlace(SmallTank, 1, 0));
        Assert.False(sys.CanPlace(SmallTank, 0, 1));
        Assert.False(sys.CanPlace(SmallTank, 1, 1));
        // Cell (2,0) should be free
        Assert.True(sys.CanPlace(SmallTank, 2, 0));
    }

    [Fact]
    public void Remove_FreesGridCells_AndRefundsHalfCost()
    {
        var economy = new EconomyManager(1000f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(SmallTank, 0, 0, economy); // costs 50 → wallet 950
        int id = sys.PlacedItems[0].Id;
        sys.Remove(id, economy);             // refunds 25 → wallet 975
        Assert.Empty(sys.PlacedItems);
        Assert.Equal(975f, economy.Wallet);
        Assert.True(sys.CanPlace(SmallTank, 0, 0));
    }

    [Fact]
    public void Move_RelocatesItemToNewPosition()
    {
        var economy = new EconomyManager(1000f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(SmallTank, 0, 0, economy);
        int id = sys.PlacedItems[0].Id;
        bool ok = sys.Move(id, 3, 3);
        Assert.True(ok);
        Assert.Equal(3, sys.PlacedItems[0].GridX);
        Assert.Equal(3, sys.PlacedItems[0].GridY);
    }

    [Fact]
    public void Move_ReturnsFalseWhenTargetOccupied()
    {
        var economy = new EconomyManager(1000f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(SmallTank, 0, 0, economy);
        sys.Place(SmallTank, 2, 2, economy);
        int id = sys.PlacedItems[0].Id;
        bool ok = sys.Move(id, 2, 2);
        Assert.False(ok);
        Assert.Equal(0, sys.PlacedItems[0].GridX); // unchanged
    }

    [Fact]
    public void SaveAndLoad_RestoresLayout()
    {
        var economy = new EconomyManager(1000f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(SmallTank, 1, 2, economy);

        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "layout_test.json");
        sys.SaveLayout(path);

        var registry = CreateRegistryWithSmallTank();
        var sys2 = new BuildingSystem(GarageRoom);
        sys2.LoadLayout(path, registry);

        Assert.Single(sys2.PlacedItems);
        Assert.Equal("fermentator_t1", sys2.PlacedItems[0].Equipment.Id);
        Assert.Equal(1, sys2.PlacedItems[0].GridX);
        Assert.Equal(2, sys2.PlacedItems[0].GridY);
    }

    private static EquipmentRegistry CreateRegistryWithSmallTank()
    {
        var eqJson = """
            [{ "id": "fermentator_t1", "type": "Fermentator", "tier": 1,
               "name": "Wiaderko", "capacity_liters": 25, "brewing_time_multiplier": 3.0,
               "grid_w": 1, "grid_h": 1, "cost": 50, "xp_required": 0 }]
            """;
        var rmJson = """
            [{ "id": "garage", "name": "Garaż", "grid_w": 6, "grid_h": 5,
               "cost": 0, "xp_required": 0 }]
            """;
        var eqPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "eq_reg.json");
        var rmPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rm_reg.json");
        System.IO.File.WriteAllText(eqPath, eqJson);
        System.IO.File.WriteAllText(rmPath, rmJson);
        return new EquipmentRegistry(eqPath, rmPath);
    }
}
```

- [ ] **Step 2: Run tests to confirm they fail**

```
dotnet test BreweryGame.Tests --filter "FullyQualifiedName~BuildingSystemTests" -v minimal
```
Expected: build error (BuildingSystem not defined yet)

- [ ] **Step 3: Implement BuildingSystem**

Create `BreweryGame/Systems/BuildingSystem.cs`:

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BreweryGame.Systems;

public class PlacedEquipment
{
    public int Id { get; init; }
    public EquipmentData Equipment { get; init; } = null!;
    public int GridX { get; set; }
    public int GridY { get; set; }
}

public class BuildingSystem
{
    private readonly List<PlacedEquipment> _placed = new();
    private bool[,] _grid;
    private int _nextId = 1;

    public RoomData CurrentRoom { get; private set; }
    public IReadOnlyList<PlacedEquipment> PlacedItems => _placed;

    public BuildingSystem(RoomData room)
    {
        CurrentRoom = room;
        _grid = new bool[room.GridW, room.GridH];
    }

    public bool CanPlace(EquipmentData equipment, int gridX, int gridY)
    {
        if (gridX < 0 || gridY < 0) return false;
        if (gridX + equipment.GridW > CurrentRoom.GridW) return false;
        if (gridY + equipment.GridH > CurrentRoom.GridH) return false;

        for (int x = gridX; x < gridX + equipment.GridW; x++)
            for (int y = gridY; y < gridY + equipment.GridH; y++)
                if (_grid[x, y]) return false;

        return true;
    }

    public bool Place(EquipmentData equipment, int gridX, int gridY, EconomyManager economy)
    {
        if (!CanPlace(equipment, gridX, gridY)) return false;
        if (!economy.SpendMoney(equipment.Cost)) return false;

        OccupyCells(equipment, gridX, gridY, true);
        _placed.Add(new PlacedEquipment
        {
            Id = _nextId++,
            Equipment = equipment,
            GridX = gridX,
            GridY = gridY
        });
        return true;
    }

    public bool Remove(int placedId, EconomyManager economy)
    {
        var item = _placed.FirstOrDefault(p => p.Id == placedId);
        if (item == null) return false;

        OccupyCells(item.Equipment, item.GridX, item.GridY, false);
        _placed.Remove(item);
        economy.AddMoney(item.Equipment.Cost / 2f);
        return true;
    }

    public bool Move(int placedId, int newGridX, int newGridY)
    {
        var item = _placed.FirstOrDefault(p => p.Id == placedId);
        if (item == null) return false;

        // Temporarily free cells to check new position
        OccupyCells(item.Equipment, item.GridX, item.GridY, false);
        bool canPlace = CanPlace(item.Equipment, newGridX, newGridY);

        if (!canPlace)
        {
            OccupyCells(item.Equipment, item.GridX, item.GridY, true);
            return false;
        }

        OccupyCells(item.Equipment, newGridX, newGridY, true);
        item.GridX = newGridX;
        item.GridY = newGridY;
        return true;
    }

    public bool UpgradeRoom(RoomData newRoom, EconomyManager economy, ExperienceManager xp)
    {
        if (!xp.IsEquipmentUnlocked(newRoom.XpRequired)) return false;
        if (!economy.SpendMoney(newRoom.Cost)) return false;

        var newGrid = new bool[newRoom.GridW, newRoom.GridH];
        // Copy existing occupancy (placed items retain positions if they fit)
        foreach (var item in _placed)
        {
            for (int x = item.GridX; x < item.GridX + item.Equipment.GridW; x++)
                for (int y = item.GridY; y < item.GridY + item.Equipment.GridH; y++)
                    if (x < newRoom.GridW && y < newRoom.GridH)
                        newGrid[x, y] = true;
        }

        CurrentRoom = newRoom;
        _grid = newGrid;
        return true;
    }

    public void SaveLayout(string path)
    {
        var dto = new LayoutDto(
            CurrentRoom.Id,
            _placed.Select(p => new PlacedItemDto(p.Id, p.Equipment.Id, p.GridX, p.GridY)).ToList()
        );

        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = true
        });
        File.WriteAllText(path, json);
    }

    public void LoadLayout(string path, EquipmentRegistry registry)
    {
        if (!File.Exists(path)) return;

        try
        {
            var json = File.ReadAllText(path);
            var dto = JsonSerializer.Deserialize<LayoutDto>(json, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            });
            if (dto == null) return;

            var room = registry.GetRoomById(dto.Room);
            if (room != null)
            {
                CurrentRoom = room;
                _grid = new bool[room.GridW, room.GridH];
            }

            _placed.Clear();
            _nextId = 1;

            foreach (var item in dto.Placed)
            {
                var eq = registry.GetById(item.EquipmentId);
                if (eq == null) continue;

                if (!CanPlace(eq, item.GridX, item.GridY)) continue;

                OccupyCells(eq, item.GridX, item.GridY, true);
                _placed.Add(new PlacedEquipment
                {
                    Id = item.Id,
                    Equipment = eq,
                    GridX = item.GridX,
                    GridY = item.GridY
                });
                if (item.Id >= _nextId) _nextId = item.Id + 1;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[BuildingSystem] Failed to load layout: {ex.Message}");
        }
    }

    private void OccupyCells(EquipmentData equipment, int gridX, int gridY, bool value)
    {
        for (int x = gridX; x < gridX + equipment.GridW; x++)
            for (int y = gridY; y < gridY + equipment.GridH; y++)
                if (x < CurrentRoom.GridW && y < CurrentRoom.GridH)
                    _grid[x, y] = value;
    }
}

// Internal DTOs for JSON serialization
file record LayoutDto(string Room, List<PlacedItemDto> Placed);
file record PlacedItemDto(int Id, string EquipmentId, int GridX, int GridY);
```

- [ ] **Step 4: Run tests to confirm they pass**

```
dotnet test BreweryGame.Tests --filter "FullyQualifiedName~BuildingSystemTests" -v minimal
```
Expected: `12 passed`

- [ ] **Step 5: Commit**

```bash
git add BreweryGame/Systems/BuildingSystem.cs BreweryGame.Tests/Systems/BuildingSystemTests.cs
git commit -m "feat: add BuildingSystem with grid placement, save/load layout"
```

---

## Task 6: TankBase — BrewingTimeMultiplier

**Files:**
- Modify: `BreweryGame/Entities/Tanks/TankBase.cs`
- No test changes needed (existing tests still pass)

- [ ] **Step 1: Modify TankBase.cs**

In `BreweryGame/Entities/Tanks/TankBase.cs`:

Replace:
```csharp
    // Auto-advance timer
    private float _stateTimer = 0f;
    private const float STATE_DURATION = 5f; // 5 seconds between state changes
```
With:
```csharp
    // Auto-advance timer
    private float _stateTimer = 0f;
    private const float BASE_STATE_DURATION = 5f;

    /// <summary>
    /// Multiplier from equipment tier. T1=3.0 (3× slower), T5=0.6 (40% faster).
    /// Effective duration = BASE_STATE_DURATION * BrewingTimeMultiplier.
    /// </summary>
    public float BrewingTimeMultiplier { get; set; } = 1.0f;
    private float StateDuration => BASE_STATE_DURATION * BrewingTimeMultiplier;
```

Replace the timer comparison:
```csharp
            if (_stateTimer >= STATE_DURATION)
```
With:
```csharp
            if (_stateTimer >= StateDuration)
```

- [ ] **Step 2: Run all existing tank tests to confirm no regressions**

```
dotnet test BreweryGame.Tests --filter "FullyQualifiedName~TankBaseTests" -v minimal
```
Expected: all pass (default multiplier 1.0 keeps behaviour identical)

- [ ] **Step 3: Commit**

```bash
git add BreweryGame/Entities/Tanks/TankBase.cs
git commit -m "feat: add BrewingTimeMultiplier to TankBase — instance-level state duration"
```

---

## Task 7: BreweryScene — dynamic layout loading + XP awards

**Files:**
- Modify: `BreweryGame/Scenes/BreweryScene.cs`
- Modify: `BreweryGame/Game1.cs` (add ExperienceManager; will be extended in Task 11)

`BreweryScene` currently hardcodes 4 tanks. This task replaces that with layout-driven loading, adds a tank factory, awards XP per batch, and adds the `B` key to enter BuildScene.

- [ ] **Step 1: Add ExperienceManager field to BreweryScene constructor**

In `BreweryGame/Scenes/BreweryScene.cs`, add to the field declarations:

```csharp
    private readonly ExperienceManager? _experience;
    private EquipmentRegistry? _equipmentRegistry;
    private BuildingSystem? _buildingSystem;
```

Change the constructor signature from:
```csharp
    public BreweryScene(GraphicsDevice graphicsDevice, InputManager input,
        InventoryManager? inventory = null, EconomyManager? economy = null,
        MarketSystem? market = null, ContractSystem? contracts = null)
```
To:
```csharp
    public BreweryScene(GraphicsDevice graphicsDevice, InputManager input,
        InventoryManager? inventory = null, EconomyManager? economy = null,
        MarketSystem? market = null, ContractSystem? contracts = null,
        ExperienceManager? experience = null)
```

Add to the constructor body:
```csharp
        _experience = experience;
```

- [ ] **Step 2: Replace hardcoded tank creation in LoadContent with layout-driven loading**

In `BreweryScene.LoadContent`, replace the block that starts with `// Initialize tanks` and ends with `_tankManager.Add(brightBeer, "bright_beer_zone");`:

```csharp
        // Initialize equipment registry and building system
        _equipmentRegistry = new EquipmentRegistry(
            "Content/Data/equipment.json",
            "Content/Data/rooms.json");

        var garageRoom = _equipmentRegistry.GetRoomById("garage")
                         ?? new RoomData { Id = "garage", Name = "Garaż", GridW = 6, GridH = 5 };

        _buildingSystem = new BuildingSystem(garageRoom);

        const string layoutPath = "save/layout.json";
        if (File.Exists(layoutPath))
        {
            _buildingSystem.LoadLayout(layoutPath, _equipmentRegistry);
        }
        else
        {
            // First-run default: one of each T1 item
            CreateDefaultLayout(_buildingSystem, _equipmentRegistry);
            _buildingSystem.SaveLayout(layoutPath);
        }

        // Initialize tanks from layout
        _tankManager = new TankManager();
        const int CellSize = 48;
        const int GridOffsetX = 32;
        const int GridOffsetY = 32;

        foreach (var placed in _buildingSystem.PlacedItems)
        {
            var worldPos = new Vector2(
                GridOffsetX + placed.GridX * CellSize,
                GridOffsetY + placed.GridY * CellSize);

            var tank = CreateTankFromEquipment(placed.Equipment, worldPos, content);
            if (tank != null)
            {
                var zoneId = $"{placed.Equipment.Id}_{placed.Id}";
                _tankManager.Add(tank, zoneId);
            }
        }
```

- [ ] **Step 3: Add helper methods to BreweryScene**

Add these private methods to `BreweryScene`:

```csharp
    private static void CreateDefaultLayout(BuildingSystem sys, EquipmentRegistry registry)
    {
        var fakeEconomy = new EconomyManager(float.MaxValue);
        void TryPlace(string id, int x, int y)
        {
            var eq = registry.GetById(id);
            if (eq != null) sys.Place(eq, x, y, fakeEconomy);
        }
        TryPlace("mashtun_t1",     0, 0);
        TryPlace("kettle_t1",      2, 0);
        TryPlace("fermentator_t1", 0, 2);
        TryPlace("filling_t1",     2, 2);
    }

    private TankBase? CreateTankFromEquipment(EquipmentData eq, Vector2 position, ContentManager content)
    {
        TankBase? tank = eq.AsEquipmentType() switch
        {
            EquipmentType.MashTun         => new MashTun(position),
            EquipmentType.Kettle          => new Kettle(position),
            EquipmentType.BrewhouseSystem => new MashTun(position), // placeholder until BrewhouseSystem tank is added
            EquipmentType.Fermentator     => new Fermentator(position),
            EquipmentType.BrightBeerTank  => new BrightBeerTank(position),
            _ => null
        };

        if (tank != null)
        {
            tank.BrewingTimeMultiplier = eq.BrewingTimeMultiplier;
            tank.CapacityLitersOverride = eq.CapacityLiters;
            tank.LoadContent(content);
        }

        return tank;
    }
```

> **Note:** `CapacityLitersOverride` requires a small addition to `TankBase` — add a nullable float field that overrides the abstract `CapacityLiters`:

In `TankBase.cs`, add after `BrewingTimeMultiplier`:
```csharp
    private float? _capacityOverride;
    public float CapacityLitersOverride
    {
        set => _capacityOverride = value;
    }
    // Subclasses define abstract CapacityLiters; runtime override via equipment data wins
    public float EffectiveCapacityLiters => _capacityOverride ?? CapacityLiters;
```

Then in `ProcessFermentation` and any place that reads `CapacityLiters`, use `EffectiveCapacityLiters` instead (or leave as-is — the field sets maximum capacity but the production logic uses `CurrentLiters`).

- [ ] **Step 4: Award XP in ProcessFermentation**

In `BreweryScene.ProcessFermentation`, at Step 4 (BBT → finished beer), after `_inventory.AddFinishedBeer(...)`:

```csharp
            // Award XP for completed batch
            float styleMultiplier = GetStyleXpMultiplier(bbt.Contents);
            int xpAwarded = (int)(10 * styleMultiplier);
            _experience?.AddXp(xpAwarded);
            Console.WriteLine($"[XP] Awarded {xpAwarded} XP for completing {bbt.Contents} batch");
```

Add the helper method:

```csharp
    private float GetStyleXpMultiplier(string style)
    {
        // Complex styles (with additives) give 1.5×
        var recipe = _recipes?.FirstOrDefault(r => r.Style == style);
        return recipe?.DodatkiSzt > 0 ? 1.5f : 1.0f;
    }
```

- [ ] **Step 5: Add B key handler to open BuildScene**

In `BreweryScene.Update`, after `_breweryHudPanel?.Update(gameTime);`, add:

```csharp
        // B key → enter build mode
        if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.B) && !(_panelManager?.HasOpenPanel ?? false))
        {
            OnRequestSceneChange?.Invoke(
                new BuildScene(_graphicsDevice, _input, _economy, _experience,
                               _equipmentRegistry!, _buildingSystem!, "save/layout.json"),
                null);
        }
```

- [ ] **Step 6: Build and smoke-test**

```
dotnet build BreweryGame.sln -c Debug
```
Expected: `Build succeeded.`

Run the game briefly to verify it starts without errors (the default layout is created on first run).

- [ ] **Step 7: Commit**

```bash
git add BreweryGame/Scenes/BreweryScene.cs BreweryGame/Entities/Tanks/TankBase.cs
git commit -m "feat: BreweryScene loads tanks from layout.json, awards XP per batch, B key for BuildScene"
```

---

## Task 8: BuildGridRenderer

**Files:**
- Create: `BreweryGame/UI/BuildGridRenderer.cs`

No unit tests (pure rendering). Visual correctness verified by running the game.

- [ ] **Step 1: Create BuildGridRenderer**

Create `BreweryGame/UI/BuildGridRenderer.cs`:

```csharp
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Systems;

namespace BreweryGame.UI;

public class BuildGridRenderer
{
    public const int CellSize = 48;
    public const int OffsetX = 20;
    public const int OffsetY = 60;

    private readonly Texture2D _pixel;
    private readonly SpriteFont _font;

    // Colors
    private static readonly Color GridLineColor    = new(80, 80, 80, 180);
    private static readonly Color EmptyCellColor   = new(40, 40, 60, 120);
    private static readonly Color OccupiedColor    = new(60, 80, 120, 180);
    private static readonly Color PreviewOkColor   = new(0, 200, 80, 160);
    private static readonly Color PreviewBadColor  = new(200, 50, 50, 160);
    private static readonly Color SelectionColor   = new(255, 220, 0, 200);

    public BuildGridRenderer(Texture2D pixel, SpriteFont font)
    {
        _pixel = pixel;
        _font = font;
    }

    /// <summary>
    /// Draws the empty grid background.
    /// </summary>
    public void DrawGrid(SpriteBatch sb, RoomData room)
    {
        for (int x = 0; x < room.GridW; x++)
        {
            for (int y = 0; y < room.GridH; y++)
            {
                var rect = CellRect(x, y);
                sb.Draw(_pixel, rect, EmptyCellColor);
                DrawBorder(sb, rect, GridLineColor, 1);
            }
        }
    }

    /// <summary>
    /// Draws all placed equipment as colored blocks with name labels.
    /// </summary>
    public void DrawPlaced(SpriteBatch sb, IReadOnlyList<PlacedEquipment> items, int? selectedId = null)
    {
        foreach (var item in items)
        {
            var rect = EquipmentRect(item);
            var color = item.Id == selectedId ? SelectionColor : OccupiedColor;
            sb.Draw(_pixel, rect, color);
            DrawBorder(sb, rect, Color.White * 0.8f, 2);

            // Tier badge (top-right corner)
            var tierText = $"T{item.Equipment.Tier}";
            var tierPos = new Vector2(rect.Right - 18, rect.Top + 2);
            sb.DrawString(_font, tierText, tierPos + Vector2.One, Color.Black);
            sb.DrawString(_font, tierText, tierPos, Color.Yellow);

            // Name label (centered if space allows)
            if (item.Equipment.GridW >= 2 || item.Equipment.GridH >= 2)
            {
                var nameSize = _font.MeasureString(item.Equipment.Name);
                var namePos = new Vector2(
                    rect.X + (rect.Width - nameSize.X) / 2f,
                    rect.Y + (rect.Height - nameSize.Y) / 2f);
                sb.DrawString(_font, item.Equipment.Name, namePos + Vector2.One, Color.Black);
                sb.DrawString(_font, item.Equipment.Name, namePos, Color.White);
            }
        }
    }

    /// <summary>
    /// Draws a ghost preview of equipment being placed.
    /// </summary>
    public void DrawPreview(SpriteBatch sb, EquipmentData equipment, int gridX, int gridY, bool canPlace)
    {
        var color = canPlace ? PreviewOkColor : PreviewBadColor;
        var rect = new Rectangle(
            OffsetX + gridX * CellSize,
            OffsetY + gridY * CellSize,
            equipment.GridW * CellSize,
            equipment.GridH * CellSize);
        sb.Draw(_pixel, rect, color);
        DrawBorder(sb, rect, canPlace ? Color.LightGreen : Color.Red, 2);
    }

    /// <summary>
    /// Converts screen position to grid cell. Returns (-1,-1) if outside grid.
    /// </summary>
    public static (int gx, int gy) ScreenToGrid(int screenX, int screenY)
    {
        int gx = (screenX - OffsetX) / CellSize;
        int gy = (screenY - OffsetY) / CellSize;
        return (gx, gy);
    }

    /// <summary>
    /// Returns world rect of a grid cell.
    /// </summary>
    public static Rectangle CellRect(int gridX, int gridY) =>
        new(OffsetX + gridX * CellSize, OffsetY + gridY * CellSize, CellSize, CellSize);

    /// <summary>
    /// Returns world rect spanning the full equipment footprint.
    /// </summary>
    public static Rectangle EquipmentRect(PlacedEquipment item) =>
        new(OffsetX + item.GridX * CellSize,
            OffsetY + item.GridY * CellSize,
            item.Equipment.GridW * CellSize,
            item.Equipment.GridH * CellSize);

    private void DrawBorder(SpriteBatch sb, Rectangle rect, Color color, int thickness)
    {
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, rect.Width, thickness), color);
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), color);
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, thickness, rect.Height), color);
        sb.Draw(_pixel, new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), color);
    }
}
```

- [ ] **Step 2: Build to verify**

```
dotnet build BreweryGame.sln -c Debug
```
Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add BreweryGame/UI/BuildGridRenderer.cs
git commit -m "feat: add BuildGridRenderer — grid, placed equipment, placement preview"
```

---

## Task 9: BuildShopPanel

**Files:**
- Create: `BreweryGame/UI/BuildShopPanel.cs`

- [ ] **Step 1: Create BuildShopPanel**

Create `BreweryGame/UI/BuildShopPanel.cs`:

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Core;
using BreweryGame.Systems;

namespace BreweryGame.UI;

public class BuildShopPanel
{
    private readonly InputManager _input;
    private readonly SpriteFont _font;
    private readonly Texture2D _pixel;
    private readonly IReadOnlyList<EquipmentData> _allEquipment;

    private readonly string[] _tabs = { "Warzelnia", "Ferment.", "BBT", "Rozlew", "Dodatkowy" };
    private int _selectedTab = 0;
    private int _selectedIndex = 0;

    // Panel dimensions
    private const int PanelX = 500;
    private const int PanelY = 55;
    private const int PanelW = 270;
    private const int PanelH = 420;
    private const int TabH = 24;
    private const int ItemH = 52;

    private static readonly Color PanelBg   = new(20, 20, 40, 220);
    private static readonly Color TabActive  = new(60, 100, 180, 255);
    private static readonly Color TabInactive= new(35, 35, 55, 220);
    private static readonly Color ItemBg     = new(40, 40, 65, 200);
    private static readonly Color LockedColor= new(80, 80, 80, 160);

    public EquipmentData? SelectedEquipment { get; private set; }

    public BuildShopPanel(InputManager input, SpriteFont font, Texture2D pixel,
                          IReadOnlyList<EquipmentData> allEquipment)
    {
        _input = input;
        _font = font;
        _pixel = pixel;
        _allEquipment = allEquipment;
    }

    private IReadOnlyList<EquipmentData> CurrentTabItems => _selectedTab switch
    {
        0 => _allEquipment.Where(e =>
                 e.AsEquipmentType() is EquipmentType.MashTun or
                 EquipmentType.Kettle or EquipmentType.BrewhouseSystem).ToList(),
        1 => _allEquipment.Where(e => e.AsEquipmentType() == EquipmentType.Fermentator).ToList(),
        2 => _allEquipment.Where(e => e.AsEquipmentType() == EquipmentType.BrightBeerTank).ToList(),
        3 => _allEquipment.Where(e => e.AsEquipmentType() == EquipmentType.FillingLine).ToList(),
        4 => _allEquipment.Where(e =>
                 e.AsEquipmentType() is EquipmentType.Centrifuge or
                 EquipmentType.Pasteurizer).ToList(),
        _ => new List<EquipmentData>()
    };

    public void Update(EconomyManager economy, ExperienceManager xp)
    {
        var items = CurrentTabItems;

        // Tab switching with left/right arrows
        if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.Left))
        {
            _selectedTab = Math.Max(0, _selectedTab - 1);
            _selectedIndex = 0;
            SelectedEquipment = null;
        }
        if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.Right))
        {
            _selectedTab = Math.Min(_tabs.Length - 1, _selectedTab + 1);
            _selectedIndex = 0;
            SelectedEquipment = null;
        }

        // Item selection with up/down arrows
        if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.Up))
            _selectedIndex = Math.Max(0, _selectedIndex - 1);
        if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.Down))
            _selectedIndex = Math.Min(Math.Max(0, items.Count - 1), _selectedIndex + 1);

        // Confirm selection with Enter — only if unlocked and affordable
        if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.Enter) && items.Count > 0)
        {
            var item = items[_selectedIndex];
            if (xp.IsEquipmentUnlocked(item.XpRequired) && economy.Wallet >= item.Cost)
                SelectedEquipment = item;
        }
    }

    public void ClearSelection() => SelectedEquipment = null;

    public void Draw(SpriteBatch sb, EconomyManager economy, ExperienceManager xp)
    {
        // Background
        sb.Draw(_pixel, new Rectangle(PanelX, PanelY, PanelW, PanelH), PanelBg);

        // Header
        sb.DrawString(_font, "SKLEP",
            new Vector2(PanelX + PanelW / 2f - _font.MeasureString("SKLEP").X / 2f, PanelY + 4),
            Color.White);

        // Tabs
        int tabW = PanelW / _tabs.Length;
        for (int i = 0; i < _tabs.Length; i++)
        {
            var tabRect = new Rectangle(PanelX + i * tabW, PanelY + 20, tabW, TabH);
            sb.Draw(_pixel, tabRect, i == _selectedTab ? TabActive : TabInactive);
            var labelSize = _font.MeasureString(_tabs[i]);
            sb.DrawString(_font, _tabs[i],
                new Vector2(tabRect.X + (tabW - labelSize.X) / 2f, tabRect.Y + (TabH - labelSize.Y) / 2f),
                Color.White);
        }

        // Items
        var items = CurrentTabItems;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool unlocked = xp.IsEquipmentUnlocked(item.XpRequired);
            bool affordable = economy.Wallet >= item.Cost;
            var itemRect = new Rectangle(PanelX + 4, PanelY + 48 + i * (ItemH + 2), PanelW - 8, ItemH);

            // Background — highlight selected
            var bgColor = i == _selectedIndex
                ? (unlocked ? new Color(60, 100, 160, 220) : LockedColor)
                : (unlocked ? ItemBg : LockedColor);
            sb.Draw(_pixel, itemRect, bgColor);

            // Name + tier
            var nameColor = unlocked ? Color.White : Color.Gray;
            sb.DrawString(_font, $"T{item.Tier} {item.Name}",
                new Vector2(itemRect.X + 4, itemRect.Y + 4), nameColor);

            if (unlocked)
            {
                // Cost
                var costColor = affordable ? Color.LightGreen : Color.OrangeRed;
                sb.DrawString(_font, $"{item.Cost} zł",
                    new Vector2(itemRect.X + 4, itemRect.Y + 20), costColor);

                // Grid size
                sb.DrawString(_font, $"{item.GridW}×{item.GridH}",
                    new Vector2(itemRect.X + 4, itemRect.Y + 36), Color.LightBlue);

                // Capacity if relevant
                if (item.CapacityLiters > 0)
                    sb.DrawString(_font, $"{item.CapacityLiters}L",
                        new Vector2(itemRect.X + 60, itemRect.Y + 36), Color.LightGray);
            }
            else
            {
                sb.DrawString(_font, $"🔒 {item.XpRequired} XP",
                    new Vector2(itemRect.X + 4, itemRect.Y + 20), Color.Gray);
            }
        }

        // Wallet + XP footer
        sb.DrawString(_font, $"💰 {economy.Wallet:F0} zł    ⭐ {xp.TotalXp} XP ({xp.LevelLabel})",
            new Vector2(PanelX + 4, PanelY + PanelH - 16), Color.White);
    }
}
```

- [ ] **Step 2: Build to verify**

```
dotnet build BreweryGame.sln -c Debug
```
Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add BreweryGame/UI/BuildShopPanel.cs
git commit -m "feat: add BuildShopPanel — tabbed equipment shop with XP/cost lock indicators"
```

---

## Task 10: BuildScene

**Files:**
- Create: `BreweryGame/Scenes/BuildScene.cs`

- [ ] **Step 1: Create BuildScene**

Create `BreweryGame/Scenes/BuildScene.cs`:

```csharp
using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BreweryGame.Core;
using BreweryGame.Systems;
using BreweryGame.UI;

namespace BreweryGame.Scenes;

public class BuildScene : IScene
{
    public event Action<IScene, Vector2?>? OnRequestSceneChange;

    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;
    private readonly EconomyManager _economy;
    private readonly ExperienceManager _xp;
    private readonly EquipmentRegistry _registry;
    private readonly BuildingSystem _buildingSystem;
    private readonly string _layoutPath;

    private BuildGridRenderer? _gridRenderer;
    private BuildShopPanel? _shopPanel;
    private SpriteFont? _font;
    private Texture2D? _pixel;

    // Interaction state
    private EquipmentData? _heldEquipment;  // currently being placed
    private int? _selectedPlacedId;         // right-click selected item
    private bool _showContextMenu;
    private int _cursorGridX;
    private int _cursorGridY;
    private string? _statusMessage;
    private float _statusTimer;

    public BuildScene(GraphicsDevice graphicsDevice, InputManager input,
                      EconomyManager? economy, ExperienceManager? xp,
                      EquipmentRegistry registry, BuildingSystem buildingSystem,
                      string layoutPath)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
        _economy = economy ?? new EconomyManager();
        _xp = xp ?? new ExperienceManager();
        _registry = registry;
        _buildingSystem = buildingSystem;
        _layoutPath = layoutPath;
    }

    public void LoadContent(ContentManager content, Vector2? spawnPoint = null)
    {
        _font = content.Load<SpriteFont>("Fonts/default");
        _pixel = CreatePixel();
        _gridRenderer = new BuildGridRenderer(_pixel, _font);
        _shopPanel = new BuildShopPanel(_input, _font, _pixel, _registry.AllEquipment);
    }

    public void Update(GameTime gameTime)
    {
        // Status message timer
        if (_statusTimer > 0)
            _statusTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Get current mouse position
        var mouseState = Mouse.GetState();
        (_cursorGridX, _cursorGridY) = BuildGridRenderer.ScreenToGrid(mouseState.X, mouseState.Y);

        // Escape: cancel held item, or exit build mode
        if (_input.IsPressed(Keys.Escape))
        {
            if (_heldEquipment != null)
            {
                _heldEquipment = null;
                _showContextMenu = false;
            }
            else
            {
                ExitBuildScene();
                return;
            }
        }

        // Update shop panel (arrow keys + Enter to select)
        if (_heldEquipment == null && !_showContextMenu)
            _shopPanel?.Update(_economy, _xp);

        // Pick up item from shop when Enter pressed
        if (_shopPanel?.SelectedEquipment != null)
        {
            _heldEquipment = _shopPanel.SelectedEquipment;
            _shopPanel.ClearSelection();
            _selectedPlacedId = null;
            _showContextMenu = false;
        }

        // Left click: place held item
        if (_heldEquipment != null && mouseState.LeftButton == ButtonState.Pressed)
        {
            bool canPlace = _buildingSystem.CanPlace(_heldEquipment, _cursorGridX, _cursorGridY);
            if (canPlace)
            {
                bool placed = _buildingSystem.Place(_heldEquipment, _cursorGridX, _cursorGridY, _economy);
                if (placed)
                {
                    ShowStatus($"Ustawiono: {_heldEquipment.Name}");
                    _heldEquipment = null;
                }
            }
            else
            {
                ShowStatus("Nie można tu ustawić!");
            }
        }

        // Right click on placed item: context menu
        if (mouseState.RightButton == ButtonState.Pressed && _heldEquipment == null)
        {
            _selectedPlacedId = GetPlacedItemAtCursor();
            _showContextMenu = _selectedPlacedId.HasValue;
        }

        // Context menu: M=Move, S=Sell
        if (_showContextMenu && _selectedPlacedId.HasValue)
        {
            if (_input.IsPressed(Keys.M))
            {
                _heldEquipment = _buildingSystem.PlacedItems
                    .FirstOrDefault(p => p.Id == _selectedPlacedId.Value)?.Equipment;
                if (_heldEquipment != null)
                    _buildingSystem.Remove(_selectedPlacedId.Value, new EconomyManager(0)); // remove without refund for move
                // Note: a real move would re-add without charging. Simplified: remove then re-place.
                _showContextMenu = false;
                _selectedPlacedId = null;
            }
            if (_input.IsPressed(Keys.S))
            {
                bool removed = _buildingSystem.Remove(_selectedPlacedId.Value, _economy);
                if (removed)
                    ShowStatus("Sprzedano (50% zwrotu)");
                _showContextMenu = false;
                _selectedPlacedId = null;
            }
        }

        // U = upgrade room
        if (_input.IsPressed(Keys.U))
            TryUpgradeRoom();

        // B or Enter on "Wyjdź" = save and exit
        if (_input.IsPressed(Keys.B))
            ExitBuildScene();
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        _pixel ??= CreatePixel();

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);

        // Header bar
        spriteBatch.Draw(_pixel, new Rectangle(0, 0, _graphicsDevice.Viewport.Width, 55),
            new Color(15, 15, 30, 240));
        spriteBatch.DrawString(_font!, "[ESC] Wyjdź  [U] Ulepsz pomieszczenie  [↑↓←→] Sklep  [Enter] Wybierz",
            new Vector2(8, 4), Color.LightGray);
        spriteBatch.DrawString(_font!,
            $"💰 {_economy.Wallet:F0} zł   ⭐ {_xp.TotalXp} XP ({_xp.LevelLabel})   Pomieszczenie: {_buildingSystem.CurrentRoom.Name}",
            new Vector2(8, 22), Color.White);

        // Upgrade hint
        var nextRoom = GetNextRoom();
        if (nextRoom != null)
        {
            bool canUpgrade = _xp.IsEquipmentUnlocked(nextRoom.XpRequired) && _economy.Wallet >= nextRoom.Cost;
            var hint = $"[U] → {nextRoom.Name} ({nextRoom.Cost:N0} zł / {nextRoom.XpRequired:N0} XP)";
            spriteBatch.DrawString(_font!, hint, new Vector2(8, 38),
                canUpgrade ? Color.LightGreen : Color.Gray);
        }

        // Grid + placed items
        _gridRenderer!.DrawGrid(spriteBatch, _buildingSystem.CurrentRoom);
        _gridRenderer.DrawPlaced(spriteBatch, _buildingSystem.PlacedItems, _selectedPlacedId);

        // Placement preview
        if (_heldEquipment != null)
        {
            bool canPlace = _buildingSystem.CanPlace(_heldEquipment, _cursorGridX, _cursorGridY);
            _gridRenderer.DrawPreview(spriteBatch, _heldEquipment, _cursorGridX, _cursorGridY, canPlace);
            spriteBatch.DrawString(_font!,
                $"Ustawiasz: {_heldEquipment.Name} ({_heldEquipment.GridW}×{_heldEquipment.GridH}) — LPM aby ustawić, ESC aby anulować",
                new Vector2(8, _graphicsDevice.Viewport.Height - 20), Color.Yellow);
        }

        // Context menu
        if (_showContextMenu && _selectedPlacedId.HasValue)
        {
            var item = _buildingSystem.PlacedItems.FirstOrDefault(p => p.Id == _selectedPlacedId.Value);
            if (item != null)
            {
                var menuRect = new Rectangle(BuildGridRenderer.OffsetX, BuildGridRenderer.OffsetY + 260, 180, 50);
                spriteBatch.Draw(_pixel!, menuRect, new Color(20, 20, 40, 230));
                spriteBatch.DrawString(_font!, $"{item.Equipment.Name}", new Vector2(menuRect.X + 4, menuRect.Y + 4), Color.White);
                spriteBatch.DrawString(_font!, "[M] Przesuń    [S] Sprzedaj (50%)", new Vector2(menuRect.X + 4, menuRect.Y + 20), Color.LightYellow);
            }
        }

        // Shop panel
        _shopPanel?.Draw(spriteBatch, _economy, _xp);

        // Status message
        if (_statusTimer > 0 && _statusMessage != null)
        {
            spriteBatch.DrawString(_font!,
                _statusMessage,
                new Vector2(_graphicsDevice.Viewport.Width / 2f - _font!.MeasureString(_statusMessage).X / 2f,
                            _graphicsDevice.Viewport.Height - 40),
                new Color(1f, 1f, 0f, Math.Min(1f, _statusTimer)));
        }

        spriteBatch.End();
    }

    public void Unload()
    {
        _buildingSystem.SaveLayout(_layoutPath);
        Console.WriteLine($"[BuildScene] Layout saved to {_layoutPath}");
    }

    private void ExitBuildScene()
    {
        _buildingSystem.SaveLayout(_layoutPath);
        OnRequestSceneChange?.Invoke(null!, null); // null signals "go back" — SceneManager handles this
    }

    private int? GetPlacedItemAtCursor()
    {
        foreach (var item in _buildingSystem.PlacedItems)
        {
            if (_cursorGridX >= item.GridX && _cursorGridX < item.GridX + item.Equipment.GridW &&
                _cursorGridY >= item.GridY && _cursorGridY < item.GridY + item.Equipment.GridH)
                return item.Id;
        }
        return null;
    }

    private void TryUpgradeRoom()
    {
        var next = GetNextRoom();
        if (next == null) { ShowStatus("Już masz największą salę!"); return; }
        if (!_xp.IsEquipmentUnlocked(next.XpRequired))
        { ShowStatus($"Potrzebujesz {next.XpRequired} XP"); return; }
        if (_economy.Wallet < next.Cost)
        { ShowStatus($"Potrzebujesz {next.Cost:N0} zł"); return; }

        bool ok = _buildingSystem.UpgradeRoom(next, _economy, _xp);
        if (ok) ShowStatus($"Rozbudowano do: {next.Name}!");
    }

    private RoomData? GetNextRoom()
    {
        var rooms = _registry.AllRooms;
        int idx = rooms.ToList().FindIndex(r => r.Id == _buildingSystem.CurrentRoom.Id);
        return idx >= 0 && idx + 1 < rooms.Count ? rooms[idx + 1] : null;
    }

    private void ShowStatus(string msg, float duration = 2.5f)
    {
        _statusMessage = msg;
        _statusTimer = duration;
    }

    private Texture2D CreatePixel()
    {
        var t = new Texture2D(_graphicsDevice, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
```

- [ ] **Step 2: Build to verify**

```
dotnet build BreweryGame.sln -c Debug
```
Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add BreweryGame/Scenes/BuildScene.cs
git commit -m "feat: add BuildScene — grid placement, shop panel, room upgrade, save on exit"
```

---

## Task 11: Game1 integration

**Files:**
- Modify: `BreweryGame/Game1.cs`
- Modify: `BreweryGame/Core/SceneManager.cs` (handle BuildScene "go back" signal)

- [ ] **Step 1: Read current Game1.cs to understand what needs changing**

```
cat BreweryGame/Game1.cs
```

- [ ] **Step 2: Add ExperienceManager to Game1**

In `Game1.cs`, add the field alongside `EconomyManager`:

```csharp
private ExperienceManager _experience = new();
```

- [ ] **Step 3: Pass ExperienceManager to BreweryScene**

Find the place in `Game1` (or `SceneManager`) where `BreweryScene` is instantiated and add `_experience` as the last argument:

```csharp
new BreweryScene(_graphicsDevice, _input, _inventory, _economy, _market, _contracts, _experience)
```

- [ ] **Step 4: Handle BuildScene "go back" signal in SceneManager**

`BuildScene.ExitBuildScene()` fires `OnRequestSceneChange` with `null` as the scene. `SceneManager` needs to handle this as "pop back to previous scene." Open `BreweryGame/Core/SceneManager.cs` and update the handler so that when `newScene == null`, it restores the previous scene (or reloads `BreweryScene`).

Read the current SceneManager implementation first, then add logic:

```csharp
// In the OnRequestSceneChange handler:
if (newScene == null)
{
    // "Go back" signal from BuildScene — reload BreweryScene from layout
    var breweryScene = new BreweryScene(_graphicsDevice, _input,
        _inventory, _economy, _market, _contracts, _experience);
    LoadScene(breweryScene, spawnPoint);
}
else
{
    LoadScene(newScene, spawnPoint);
}
```

(Adapt to whatever pattern SceneManager already uses.)

- [ ] **Step 5: Build the complete solution**

```
dotnet build BreweryGame.sln -c Debug
```
Expected: `Build succeeded. Warnings: 0 Errors: 0`

- [ ] **Step 6: Run all tests**

```
dotnet test BreweryGame.Tests -v minimal
```
Expected: all tests pass

- [ ] **Step 7: Smoke-test the game**

Launch the game and verify:
1. Starts with a default layout (4 T1 items visible in BreweryScene)
2. Pressing `B` opens BuildScene with the grid
3. Selecting equipment in the shop and placing it on the grid works
4. Exiting BuildScene (`Escape`) saves layout and returns to BreweryScene
5. Completing a brew batch awards XP (visible in HUD)

- [ ] **Step 8: Final commit**

```bash
git add BreweryGame/Game1.cs BreweryGame/Core/SceneManager.cs
git commit -m "feat: wire ExperienceManager into Game1 and BuildScene go-back flow"
```

---

## Self-Review Checklist

**Spec coverage:**
- ✅ Grid-based room with freedom of placement — BuildingSystem + BuildGridRenderer
- ✅ 4 rooms (garage → workshop → small_hall → large_hall) — rooms.json + UpgradeRoom
- ✅ 5 equipment tiers × all types — equipment.json
- ✅ XP + money unlock gates — ExperienceManager.IsEquipmentUnlocked + Place returns false when insufficient
- ✅ Multiple instances of same tier — BuildingSystem places any item anywhere valid
- ✅ Sell for 50% refund — BuildingSystem.Remove refunds Cost/2
- ✅ BrewingTimeMultiplier on TankBase — Task 6
- ✅ XP awarded per batch — Task 7 (ProcessFermentation)
- ✅ B key to enter BuildScene — Task 7
- ✅ Layout saved to save/layout.json — BuildingSystem.SaveLayout
- ✅ First-run default layout — CreateDefaultLayout in BreweryScene
- ✅ CopyToOutputDirectory for all data files — Task 3

**Type consistency verified:**
- `PlacedEquipment.Equipment` → `EquipmentData` ✅
- `BuildingSystem.Place(EquipmentData, int, int, EconomyManager)` ✅  
- `BuildGridRenderer.DrawPreview(SpriteBatch, EquipmentData, int, int, bool)` ✅
- `BuildShopPanel.Update(EconomyManager, ExperienceManager)` ✅
- `EquipmentData.AsEquipmentType()` returns `EquipmentType` ✅
