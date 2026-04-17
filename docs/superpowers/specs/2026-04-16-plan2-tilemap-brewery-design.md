# Brewery Game — Plan 2: Tilemap & Brewery Scene Design

**Date:** 2026-04-16  
**Scope:** Tiled map integration, OrthographicCamera, collision system, Player sprite loading  
**Foundation:** Plan 1 (SceneManager, InputManager, Player movement logic)

---

## 1. Overview

Plan 2 transforms the static-background BreweryScene into an interactive Tiled-based brewery map. The player navigates a 30×25 tile brewery with visual feedback (camera following) and collision detection. This creates the foundation for future interactivity (UI panels, NPC interaction, tank management).

**Key features:**
- Brewery map (30×25 tiles, ~480×400px at 16px tiles)
- Tiled `.tmx` format with multiple layers (Floor, Objects, Overlay)
- Hybrid collision system (walls from Tiled, tanks from code)
- Camera follows player, centered in viewport
- Collision callbacks for trigger zones

---

## 2. Architecture & Integration

### 2.1 New Components

**TiledMapManager**
- Loads `.tmx` file via `MonoGame.Extended.TiledMaps.TiledMap`
- Holds tileset, tile layers, object groups
- Exposes layers for rendering and collision data

**OrthographicCamera** (from MonoGame.Extended)
- Tracks player position, constrains viewport to map bounds
- Converts world coordinates → screen space for rendering
- No custom implementation—use Extended's ready-made solution

**CollisionSystem**
- Hard collisions: reads walls from Tiled `ObjectGroup` ("Collision")
- Tank collisions: dynamically created from Entity code
- Soft collisions: trigger zones with enter/stay/exit callbacks from `ObjectGroup` ("Triggers")
- No MonoGame graphics dependency—fully testable

**Player (refactored)**
- Remove `GraphicsDevice` from constructor
- Load sprite texture via `ContentManager` instead of creating runtime texture
- Sprite size: 16×16 pixels (matches tile size for pixel-perfect movement)

### 2.2 File Structure

```
BreweryGame/
├── Content/
│   ├── Maps/
│   │   ├── brewery.tmx           # Tiled map (30×25 tiles)
│   │   └── brewery.tsx           # Tileset definition
│   └── Sprites/
│       ├── 16x16-tileset.png     # Floor/object tiles
│       └── player.png            # 16×16 player sprite
├── Core/
│   ├── SceneManager.cs           # (unchanged)
│   ├── InputManager.cs           # (unchanged)
│   └── CollisionSystem.cs        # NEW
├── Scenes/
│   ├── IScene.cs                 # (unchanged)
│   └── BreweryScene.cs           # (refactored: Tiled + Camera)
└── Entities/
    ├── Player.cs                 # (refactored: remove GraphicsDevice)
    └── PlayerMovement.cs         # (unchanged)
```

### 2.3 Integration with Plan 1

BreweryScene lifecycle:
```
LoadContent:
  1. Load TiledMap from brewery.tmx
  2. Create CollisionSystem, feed it wall rectangles from ObjectGroup
  3. Create OrthographicCamera, set bounds to map dimensions
  4. Create Player (no GraphicsDevice), load sprite texture

Update:
  1. InputManager.Update()
  2. Player.Update(gameTime, inputVector)
     - Calculate newPos
     - Check: CollisionSystem.CheckCollision(newPos)?
     - If OK: update position
     - If blocked: stay in place
  3. CollisionSystem.UpdateTriggers(player.Position)
     - Fire callbacks (OnTriggerEnter, OnTriggerStay, OnTriggerExit)
  4. Camera.Follow(player.Position)

Draw:
  1. camera.Begin() (sets viewport transformation)
  2. TiledMap.Draw(spriteBatch, camera)
  3. Player.Draw(spriteBatch, camera)
  4. camera.End()
```

---

## 3. Collision System & Data Flow

### 3.1 Hybrid Collision Approach

**Hard collisions (blocking):**
- Walls, terrain obstacles drawn in Tiled as `ObjectGroup` ("Collision")
- Tanks (fermentators, kettles) represented as C# Entity objects with AABB bounds
- Both sources checked before allowing player movement

**Soft collisions (triggers):**
- Zones defined in Tiled `ObjectGroup` ("Triggers")
- Fire events when player enters/stays/exits
- Used for interactivity (future: talk to NPC, interact with tank, enter building)

### 3.2 CollisionSystem Interface

```csharp
public class CollisionSystem
{
    // Hard collision check (returns true if blocked)
    public bool CheckCollision(Vector2 newPos, Vector2 playerSize);
    
    // Soft collision callbacks
    public event Action<string> OnTriggerEnter;
    public event Action<string> OnTriggerStay;
    public event Action<string> OnTriggerExit;
    
    // Update trigger states each frame
    public void UpdateTriggers(Vector2 playerPos, Vector2 playerSize);
}
```

### 3.3 Tiled Setup

**ObjectGroups in brewery.tmx:**
- `Collision` — hard colliders (walls, terrain)
  - Rectangles; invisible at runtime
- `Triggers` — soft colliders
  - Each rectangle has a `name` property (used as ID for events)
  - Example names: `fermentor_zone`, `kettle_zone`, `biuro_entrance`

**Tile Layers:**
- `Floor` — base ground tiles
- `Objects` — tank textures, building details (16px placeholder sprites)
- `Overlay` — details above player (roof elements, etc.)

---

## 4. Testing Strategy

### 4.1 Unit Tests

**CollisionSystem**
- `CheckCollision_WithWall_ReturnsTrue` — wall blocks movement
- `CheckCollision_NoObstacle_ReturnsFalse` — free space allows movement
- `UpdateTriggers_EnterZone_FiresOnTriggerEnter` — callback on entry
- `UpdateTriggers_StayInZone_FiresOnTriggerStay` — callback while inside
- `UpdateTriggers_ExitZone_FiresOnTriggerExit` — callback on exit

**PlayerMovement** (inherited from Plan 1)
- No changes; all tests pass as-is

### 4.2 Integration Tests

After implementation:
- Load `brewery.tmx` successfully
- Spawn player at start position
- Move player toward wall → verify collision stops movement
- Move player into trigger zone → verify event fires
- Move player out of trigger zone → verify exit event fires
- Verify camera follows player without going out of map bounds

### 4.3 Visual Verification (Manual)

- Run the game: player should appear on brewery map
- WASD/arrows move player; camera pans to keep player centered
- Player blocked by walls; walks freely in open areas
- No visual glitches when entering/exiting trigger zones

---

## 5. Cleanup Notes

### 5.1 Player Constructor Refactor

**Before (Plan 1):**
```csharp
public Player(GraphicsDevice graphicsDevice, InputManager input, Vector2 startPosition)
{
    _graphicsDevice = graphicsDevice;
    _texture = new Texture2D(graphicsDevice, 16, 16);
    // Create runtime texture
}
```

**After (Plan 2):**
```csharp
public Player(InputManager input, Vector2 startPosition)
{
    _input = input;
    _movement = new PlayerMovement(speed: 150f);
    _movement.Position = startPosition;
}

public void LoadContent(ContentManager content)
{
    _texture = content.Load<Texture2D>("Sprites/player");
}
```

**Why:** Separates construction from rendering setup. Makes Player testable without graphics context (future: unit tests for Player-specific logic).

---

## 6. Dependencies

### 6.1 New NuGet Package

- **MonoGame.Extended** — Tiled map loader, OrthographicCamera, utilities
  - Version: compatible with MonoGame 3.8 and .NET 8

### 6.2 No Breaking Changes

Plan 1 code remains intact:
- `SceneManager`, `InputManager`, `PlayerMovement` untouched
- `BreweryScene` refactored (not replaced)
- `Player` constructor simplified (cleanup, not breaking logic)

---

## 7. Success Criteria

- [ ] `brewery.tmx` loads without errors
- [ ] Player spawns at correct position (center-left of map)
- [ ] Camera follows player, stays in bounds
- [ ] Walls block movement; open areas allow free movement
- [ ] Trigger zones fire events (console output for now)
- [ ] All Plan 1 tests still pass
- [ ] New CollisionSystem tests pass (4+ tests)
- [ ] Game runs without visual glitches

---

## 8. Next Steps (Plan 3+)

- Tank entities with sprites and interactive panels
- NPC placement and dialog system
- Brewing mechanics UI (recipe selection, parameter tracking)
- Time system (day/night cycle, seasonal changes)

---

## 9. Self-Review Checklist

- [x] No TBDs or incomplete sections
- [x] Architecture matches key decisions (30×25 map, hybrid collisions, MonoGame.Extended)
- [x] Clear separation: Tiled for static layout, code for dynamic entities
- [x] Testing strategy fits scope (unit tests for logic, integration for map loading)
- [x] Cleanup (Player GraphicsDevice removal) documented
- [x] No ambiguity in collision behavior or camera bounds
- [x] Scope is focused on tilemap + camera + collision, not overreaching
