# Brewery Game — Plan 2: Tilemap & Brewery Scene Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Integrate Tiled map with MonoGame.Extended, implement collision system, refactor Player for sprite loading, and create runnable brewery scene with orthographic camera.

**Architecture:** MonoGame.Extended handles TiledMap loading and OrthographicCamera. CollisionSystem is pure logic (testable) with no graphics dependency. BreweryScene orchestrates map rendering, camera follow, and collision updates. Player refactored to load sprite from ContentManager instead of creating runtime texture.

**Tech Stack:** .NET 8, MonoGame 3.8, MonoGame.Extended (latest), xUnit 2.x, Tiled (free editor)

---

## File Map

```
BreweryGame/
├── BreweryGame.csproj                      # Modified: add MonoGame.Extended NuGet
├── Content/
│   ├── Maps/
│   │   ├── brewery.tmx                     # NEW: Tiled map file
│   │   └── brewery.tsx                     # NEW: Tileset definition (auto-generated)
│   └── Sprites/
│       ├── tileset-16x16.png               # NEW: Floor/object tile spritesheet (256×256)
│       └── player.png                      # NEW: Player sprite (16×16)
├── Core/
│   ├── SceneManager.cs                     # Unchanged
│   ├── InputManager.cs                     # Unchanged
│   └── CollisionSystem.cs                  # NEW: Hard + soft collision logic
├── Scenes/
│   └── BreweryScene.cs                     # Modified: add TiledMap, Camera, CollisionSystem
├── Entities/
│   ├── Player.cs                           # Modified: remove GraphicsDevice, load sprite
│   └── PlayerMovement.cs                   # Unchanged
└── BreweryGame.Tests/
    └── Core/
        └── CollisionSystemTests.cs         # NEW: Unit tests for CollisionSystem
```

---

## Task 1: Add MonoGame.Extended NuGet

**Files:**
- Modify: `BreweryGame/BreweryGame.csproj`

- [ ] **Step 1: Add MonoGame.Extended package reference**

Open `BreweryGame/BreweryGame.csproj` and add this line inside the `<ItemGroup>` section (alongside existing MonoGame.Framework reference):

```xml
<PackageReference Include="MonoGame.Extended" Version="3.8.0" />
```

Full context (don't replace, just add the new line):
```xml
<ItemGroup>
    <PackageReference Include="MonoGame.Framework.DesktopGL" Version="3.8.0.1375" />
    <PackageReference Include="MonoGame.Extended" Version="3.8.0" />
    <PackageReference Include="MonoGame.Content.Builder.Task" Version="3.8.0.1375" />
</ItemGroup>
```

- [ ] **Step 2: Restore packages**

```bash
cd F:/Projekty/BreweryGame
dotnet restore BreweryGame.csproj
```

Expected output: `Restored F:/Projekty/BreweryGame/BreweryGame.csproj`

- [ ] **Step 3: Build to verify**

```bash
dotnet build BreweryGame/BreweryGame.csproj
```

Expected: `Build succeeded.`

- [ ] **Step 4: Commit**

```bash
git add BreweryGame/BreweryGame.csproj
git commit -m "feat: add MonoGame.Extended dependency"
```

---

## Task 2: Create CollisionSystem with Unit Tests

**Files:**
- Create: `BreweryGame/Core/CollisionSystem.cs`
- Create: `BreweryGame.Tests/Core/CollisionSystemTests.cs`

CollisionSystem has no MonoGame graphics dependency — pure geometry and event callbacks.

- [ ] **Step 1: Write failing tests for hard collisions**

Create `BreweryGame.Tests/Core/CollisionSystemTests.cs`:

```csharp
using BreweryGame.Core;
using Microsoft.Xna.Framework;
using Xunit;

namespace BreweryGame.Tests.Core;

public class CollisionSystemTests
{
    [Fact]
    public void CheckCollision_PlayerInsideWall_ReturnsTrue()
    {
        var system = new CollisionSystem();
        var wall = new Rectangle(50, 50, 100, 100);
        system.AddWall(wall);

        var playerBounds = new Rectangle(75, 75, 16, 16); // Inside wall
        bool blocked = system.CheckCollision(playerBounds);

        Assert.True(blocked);
    }

    [Fact]
    public void CheckCollision_PlayerOutsideWall_ReturnsFalse()
    {
        var system = new CollisionSystem();
        var wall = new Rectangle(50, 50, 100, 100);
        system.AddWall(wall);

        var playerBounds = new Rectangle(200, 200, 16, 16); // Far from wall
        bool blocked = system.CheckCollision(playerBounds);

        Assert.False(blocked);
    }

    [Fact]
    public void CheckCollision_PlayerTouchingWallEdge_ReturnsTrue()
    {
        var system = new CollisionSystem();
        var wall = new Rectangle(100, 100, 50, 50);
        system.AddWall(wall);

        var playerBounds = new Rectangle(99, 100, 16, 16); // Touching left edge
        bool blocked = system.CheckCollision(playerBounds);

        Assert.True(blocked);
    }

    [Fact]
    public void UpdateTriggers_PlayerEntersTrigger_FiresOnTriggerEnter()
    {
        var system = new CollisionSystem();
        var trigger = new Rectangle(100, 100, 50, 50);
        system.AddTrigger("zone_a", trigger);

        string? firedEvent = null;
        system.OnTriggerEnter += (id) => firedEvent = id;

        var playerBounds = new Rectangle(110, 110, 16, 16);
        system.UpdateTriggers(playerBounds);

        Assert.Equal("zone_a", firedEvent);
    }

    [Fact]
    public void UpdateTriggers_PlayerStaysInTrigger_FiresOnTriggerStay()
    {
        var system = new CollisionSystem();
        var trigger = new Rectangle(100, 100, 50, 50);
        system.AddTrigger("zone_a", trigger);

        var playerBounds = new Rectangle(110, 110, 16, 16);
        system.UpdateTriggers(playerBounds); // Enter

        string? firedEvent = null;
        system.OnTriggerStay += (id) => firedEvent = id;
        system.UpdateTriggers(playerBounds); // Stay in same position

        Assert.Equal("zone_a", firedEvent);
    }

    [Fact]
    public void UpdateTriggers_PlayerExitsTrigger_FiresOnTriggerExit()
    {
        var system = new CollisionSystem();
        var trigger = new Rectangle(100, 100, 50, 50);
        system.AddTrigger("zone_a", trigger);

        var playerBounds = new Rectangle(110, 110, 16, 16);
        system.UpdateTriggers(playerBounds); // Enter

        string? firedEvent = null;
        system.OnTriggerExit += (id) => firedEvent = id;

        playerBounds = new Rectangle(200, 200, 16, 16); // Move far away
        system.UpdateTriggers(playerBounds); // Exit

        Assert.Equal("zone_a", firedEvent);
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

```bash
cd F:/Projekty
dotnet test BreweryGame.Tests/BreweryGame.Tests.csproj --filter "FullyQualifiedName~CollisionSystemTests"
```

Expected: FAIL — `CollisionSystem not found`

- [ ] **Step 3: Implement CollisionSystem**

Create `BreweryGame/Core/CollisionSystem.cs`:

```csharp
using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace BreweryGame.Core;

public class CollisionSystem
{
    private List<Rectangle> _walls = new();
    private Dictionary<string, Rectangle> _triggers = new();
    private Dictionary<string, bool> _triggerState = new();

    public event System.Action<string>? OnTriggerEnter;
    public event System.Action<string>? OnTriggerStay;
    public event System.Action<string>? OnTriggerExit;

    public void AddWall(Rectangle wall) => _walls.Add(wall);

    public void AddTrigger(string id, Rectangle trigger)
    {
        _triggers[id] = trigger;
        _triggerState[id] = false;
    }

    public bool CheckCollision(Rectangle playerBounds)
    {
        foreach (var wall in _walls)
            if (playerBounds.Intersects(wall))
                return true;

        return false;
    }

    public void UpdateTriggers(Rectangle playerBounds)
    {
        foreach (var (id, trigger) in _triggers)
        {
            bool isInside = playerBounds.Intersects(trigger);
            bool wasInside = _triggerState[id];

            if (isInside && !wasInside)
                OnTriggerEnter?.Invoke(id);
            else if (isInside && wasInside)
                OnTriggerStay?.Invoke(id);
            else if (!isInside && wasInside)
                OnTriggerExit?.Invoke(id);

            _triggerState[id] = isInside;
        }
    }

    public void Clear()
    {
        _walls.Clear();
        _triggers.Clear();
        _triggerState.Clear();
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test BreweryGame.Tests/BreweryGame.Tests.csproj --filter "FullyQualifiedName~CollisionSystemTests"
```

Expected: 6 tests PASS

- [ ] **Step 5: Commit**

```bash
git add BreweryGame/Core/CollisionSystem.cs BreweryGame.Tests/Core/CollisionSystemTests.cs
git commit -m "feat: add CollisionSystem with hard and soft collision tests"
```

---

## Task 3: Refactor Player — Remove GraphicsDevice, Load Sprite

**Files:**
- Modify: `BreweryGame/Entities/Player.cs`

Remove the runtime texture creation. Load sprite from ContentManager instead.

- [ ] **Step 1: Update Player constructor**

Open `BreweryGame/Entities/Player.cs`. Replace the entire file with:

```csharp
using BreweryGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Entities;

public class Player
{
    private readonly PlayerMovement _movement;
    private readonly InputManager _input;
    private Texture2D? _texture;

    public Vector2 Position => _movement.Position;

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

    public void Update(GameTime gameTime)
    {
        var direction = _input.GetMovementVector();
        _movement.Move(direction, (float)gameTime.ElapsedGameTime.TotalSeconds);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (_texture is null) return;
        spriteBatch.Draw(_texture, _movement.Position, Color.White);
    }
}
```

Key changes:
- Constructor no longer takes `GraphicsDevice` parameter
- `LoadContent` now loads sprite via `ContentManager`
- Removed runtime texture creation

- [ ] **Step 2: Update BreweryScene constructor call to Player**

Open `BreweryGame/Scenes/BreweryScene.cs` and locate the `LoadContent` method. Update the line that creates `Player`:

Change from:
```csharp
_player = new Player(_graphicsDevice, _input, startPosition: new Vector2(392, 292));
```

To:
```csharp
_player = new Player(_input, startPosition: new Vector2(200, 200));
```

(We'll finalize position in Task 6 after map is ready)

- [ ] **Step 3: Build to verify**

```bash
dotnet build BreweryGame/BreweryGame.csproj
```

Expected: `Build succeeded.` (no compiler errors)

- [ ] **Step 4: Run Plan 1 tests to ensure nothing broke**

```bash
cd F:/Projekty
dotnet test BreweryGame.Tests/BreweryGame.Tests.csproj --filter "FullyQualifiedName~PlayerMovementTests"
```

Expected: 4 tests PASS (PlayerMovement unchanged)

- [ ] **Step 5: Commit**

```bash
git add BreweryGame/Entities/Player.cs BreweryGame/Scenes/BreweryScene.cs
git commit -m "refactor: remove GraphicsDevice from Player constructor, load sprite from ContentManager"
```

---

## Task 4: Create Tiled Map (brewery.tmx)

**Files:**
- Create: `Content/Maps/brewery.tmx`
- Create: `Content/Maps/brewery.tsx`

We'll create a minimal 30×25 tile map with placeholder collision data using Tiled Editor.

- [ ] **Step 1: Download and install Tiled Editor**

Download from https://www.mapeditor.org/ (free version is fine). Install it.

- [ ] **Step 2: Create new map**

Open Tiled:
- File → New → Map
- Set: Width = 30, Height = 25, Tile Size = 16×16
- Format: TMX (Tiled Map XML)
- Save as: `Content/Maps/brewery.tmx`

- [ ] **Step 3: Create new tileset**

In Tiled:
- File → New → Tileset
- Set: Name = "brewery", Tile Width = 16, Tile Height = 16, Spacing = 0
- Image: Point to `Content/Sprites/tileset-16x16.png` (we'll create it in Task 5)
- Save as: `Content/Maps/brewery.tsx`

For now, leave the tileset empty (we'll add tiles in Task 5).

- [ ] **Step 4: Add Tile Layers to brewery.tmx**

In Tiled, add three layers (Layer → New Layer):
1. `Floor` (Tile Layer)
2. `Objects` (Tile Layer)
3. `Overlay` (Tile Layer)

Tile the Floor layer with a placeholder color (you can paint a few tiles or leave blank for now — we'll add sprite later).

- [ ] **Step 5: Add Object Groups to brewery.tmx**

Layer → New Object Group (create two):
1. `Collision` — Add rectangles for walls/obstacles (e.g., outer border of map)
   - Draw a rectangle along the edges: (0,0) to (480,400) as outer border
   - Draw interior walls to create corridors (e.g., wall at x=200, y=100-300)
2. `Triggers` — Add named trigger zones (e.g., "fermentor_zone", "kettle_zone", "biuro_entrance")
   - Draw 3-4 rectangular zones, give each a `name` property in the Properties panel

Save the map.

- [ ] **Step 6: Verify map file exists**

```bash
ls -la Content/Maps/brewery.tmx
```

Expected: File exists with size > 1KB

- [ ] **Step 7: Commit**

```bash
git add Content/Maps/brewery.tmx Content/Maps/brewery.tsx
git commit -m "feat: create brewery.tmx Tiled map (30x25 tiles, with collision and trigger layers)"
```

---

## Task 5: Create Placeholder Sprites

**Files:**
- Create: `Content/Sprites/tileset-16x16.png`
- Create: `Content/Sprites/player.png`

Create minimal PNG files for tileset and player.

- [ ] **Step 1: Create tileset sprite (256×256 PNG)**

Use any image editor (Paint, GIMP, Aseprite, Photoshop). Create:
- 256×256 pixel PNG
- Fill with a simple pattern (e.g., light brown background with 1-2 darker tiles for variation)
- Save as: `Content/Sprites/tileset-16x16.png`

This gives us 16×16 tiles (256÷16 = 16 tiles per side = 256 unique tiles available).

Minimal approach: solid light color (RGB 200, 180, 160) with darker 16×16 square in top-left.

- [ ] **Step 2: Create player sprite (16×16 PNG)**

Create:
- 16×16 pixel PNG
- Simple sprite (e.g., colored square: RGB 255, 100, 100 for red, or a small smiley face)
- Save as: `Content/Sprites/player.png`

- [ ] **Step 3: Verify files exist**

```bash
ls -la Content/Sprites/player.png Content/Sprites/tileset-16x16.png
```

Expected: Both files > 100 bytes

- [ ] **Step 4: Commit**

```bash
git add Content/Sprites/
git commit -m "feat: add placeholder tileset and player sprites"
```

---

## Task 6: Integrate TiledMap + Camera in BreweryScene

**Files:**
- Modify: `BreweryGame/Scenes/BreweryScene.cs`
- Modify: `BreweryGame/Game1.cs` (minor)

Refactor BreweryScene to load Tiled map, manage camera, and integrate collision system.

- [ ] **Step 1: Replace BreweryScene.cs**

Open `BreweryGame/Scenes/BreweryScene.cs` and replace entirely:

```csharp
using BreweryGame.Core;
using BreweryGame.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Maps.Tiled;
using MonoGame.Extended.Cameras;

namespace BreweryGame.Scenes;

public class BreweryScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;
    private TiledMap? _tiledMap;
    private OrthographicCamera? _camera;
    private CollisionSystem? _collisionSystem;
    private Player? _player;
    private Rectangle _mapBounds;

    public BreweryScene(GraphicsDevice graphicsDevice, InputManager input)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
    }

    public void LoadContent(ContentManager content)
    {
        // Load Tiled map
        _tiledMap = content.Load<TiledMap>("Maps/brewery");
        _mapBounds = new Rectangle(0, 0, _tiledMap.WidthInPixels, _tiledMap.HeightInPixels);

        // Initialize collision system with walls from Tiled
        _collisionSystem = new CollisionSystem();
        var collisionGroup = _tiledMap.ObjectGroups.FirstOrDefault(g => g.Name == "Collision");
        if (collisionGroup != null)
        {
            foreach (var obj in collisionGroup.Objects.OfType<MonoGame.Extended.Maps.Tiled.RectangleObject>())
            {
                var rect = new Rectangle((int)obj.X, (int)obj.Y, (int)obj.Width, (int)obj.Height);
                _collisionSystem.AddWall(rect);
            }
        }

        // Initialize triggers from Tiled
        var triggerGroup = _tiledMap.ObjectGroups.FirstOrDefault(g => g.Name == "Triggers");
        if (triggerGroup != null)
        {
            foreach (var obj in triggerGroup.Objects.OfType<MonoGame.Extended.Maps.Tiled.RectangleObject>())
            {
                var rect = new Rectangle((int)obj.X, (int)obj.Y, (int)obj.Width, (int)obj.Height);
                string triggerId = obj.Name ?? $"trigger_{obj.Id}";
                _collisionSystem.AddTrigger(triggerId, rect);
            }
        }

        // Create player at center-left of map
        _player = new Player(_input, new Vector2(50, _mapBounds.Height / 2));
        _player.LoadContent(content);

        // Initialize camera, centered on player, constrained to map bounds
        _camera = new OrthographicCamera(_graphicsDevice)
        {
            Position = _player.Position + new Vector2(_graphicsDevice.Viewport.Width / 2, _graphicsDevice.Viewport.Height / 2)
        };

        // Subscribe to trigger events for debugging
        _collisionSystem.OnTriggerEnter += (id) => System.Diagnostics.Debug.WriteLine($"Entered trigger: {id}");
        _collisionSystem.OnTriggerExit += (id) => System.Diagnostics.Debug.WriteLine($"Exited trigger: {id}");
    }

    public void Update(GameTime gameTime)
    {
        if (_player is null || _collisionSystem is null || _camera is null) return;

        // Get player input and calculate new position
        var direction = _input.GetMovementVector();
        var newPos = _player.Position + direction * 150f * (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Collision check: hard collisions (walls)
        var playerSize = new Vector2(16, 16);
        var playerBounds = new Rectangle((int)newPos.X, (int)newPos.Y, (int)playerSize.X, (int)playerSize.Y);

        if (!_collisionSystem.CheckCollision(playerBounds))
        {
            // No collision, apply movement
            _player.Update(gameTime);
        }
        // Else: collision detected, player stays in place (Update not called)

        // Update trigger zones
        var currentBounds = new Rectangle((int)_player.Position.X, (int)_player.Position.Y, (int)playerSize.X, (int)playerSize.Y);
        _collisionSystem.UpdateTriggers(currentBounds);

        // Camera follows player, constrained to map bounds
        var targetPos = _player.Position + new Vector2(_graphicsDevice.Viewport.Width / 2, _graphicsDevice.Viewport.Height / 2);
        targetPos.X = MathHelper.Clamp(targetPos.X, _graphicsDevice.Viewport.Width / 2, _mapBounds.Width - _graphicsDevice.Viewport.Width / 2);
        targetPos.Y = MathHelper.Clamp(targetPos.Y, _graphicsDevice.Viewport.Height / 2, _mapBounds.Height - _graphicsDevice.Viewport.Height / 2);
        _camera.Position = targetPos;
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (_tiledMap is null || _camera is null || _player is null) return;

        spriteBatch.Begin(transformMatrix: _camera.GetViewMatrix());

        // Draw Tiled map (all layers)
        _tiledMap.Draw(spriteBatch);

        // Draw player
        _player.Draw(spriteBatch);

        spriteBatch.End();
    }

    public void Unload()
    {
        _tiledMap = null;
        _camera = null;
        _collisionSystem?.Clear();
    }
}
```

- [ ] **Step 2: Build to verify**

```bash
dotnet build BreweryGame/BreweryGame.csproj
```

Expected: `Build succeeded.` (may have warnings about unused usings, OK for now)

- [ ] **Step 3: Run all tests**

```bash
cd F:/Projekty
dotnet test BreweryGame.Tests/BreweryGame.Tests.csproj -v normal
```

Expected: All tests pass (8 from Plan 1 + 6 from CollisionSystem = 14 total)

- [ ] **Step 4: Commit**

```bash
git add BreweryGame/Scenes/BreweryScene.cs
git commit -m "feat: integrate TiledMap, OrthographicCamera, and CollisionSystem into BreweryScene"
```

---

## Task 7: Final Verification — Build & Run Game

**Files:**
- No new files, just verification

Verify the complete integration works end-to-end.

- [ ] **Step 1: Clean build**

```bash
cd F:/Projekty
dotnet clean BreweryGame.sln
dotnet build BreweryGame.sln
```

Expected: `Build succeeded.` with 0 errors

- [ ] **Step 2: Run all tests one final time**

```bash
dotnet test BreweryGame.Tests/BreweryGame.Tests.csproj -v normal
```

Expected output:
```
Test run for BreweryGame.Tests

  SceneManagerTests.SetScene_CallsLoadOnNewScene [PASS]
  SceneManagerTests.SetScene_CallsUnloadOnPreviousScene [PASS]
  SceneManagerTests.Update_DelegatesToActiveScene [PASS]
  SceneManagerTests.Update_WithNoScene_DoesNotThrow [PASS]
  PlayerMovementTests.Move_WithDirection_UpdatesPosition [PASS]
  PlayerMovementTests.Move_WithZeroDirection_DoesNotChangePosition [PASS]
  PlayerMovementTests.Move_ScalesByDeltaSeconds [PASS]
  PlayerMovementTests.Move_NormalizesDirection [PASS]
  CollisionSystemTests.CheckCollision_PlayerInsideWall_ReturnsTrue [PASS]
  CollisionSystemTests.CheckCollision_PlayerOutsideWall_ReturnsFalse [PASS]
  CollisionSystemTests.CheckCollision_PlayerTouchingWallEdge_ReturnsTrue [PASS]
  CollisionSystemTests.UpdateTriggers_PlayerEntersTrigger_FiresOnTriggerEnter [PASS]
  CollisionSystemTests.UpdateTriggers_PlayerStaysInTrigger_FiresOnTriggerStay [PASS]
  CollisionSystemTests.UpdateTriggers_PlayerExitsTrigger_FiresOnTriggerExit [PASS]

Total: 14 passed, 0 failed
```

- [ ] **Step 3: Run the game**

```bash
cd F:/Projekty/BreweryGame
dotnet run
```

Expected behavior:
- 800×600 window opens
- Brewery map visible (tiles from tileset)
- Player (red square or sprite) visible near center-left
- WASD/arrow keys move player
- Camera follows player, stays within map bounds
- Player blocked by walls (can't walk through outer border)
- Debug output in console when entering/exiting trigger zones
- Close window with Alt+F4

If any issues:
1. Check console output for errors
2. Verify `brewery.tmx` exists and is well-formed (open in Tiled editor)
3. Verify sprites exist: `Content/Sprites/player.png`, `Content/Sprites/tileset-16x16.png`
4. Check collision group names match ("Collision", "Triggers")

- [ ] **Step 4: Final commit**

```bash
git add -A
git commit -m "chore: verify Plan 2 implementation - tilemap, camera, collisions working"
```

---

## Self-Review

**Spec Coverage:**

| Spec Requirement | Implemented In |
|---|---|
| 30×25 tile map | Task 4 (Tiled editor) |
| Hybrid collision (Tiled + code) | Task 2 (CollisionSystem), Task 6 (integration) |
| Orthographic camera, player-centered | Task 6 (OrthographicCamera in BreweryScene) |
| Collision callbacks (triggers) | Task 2 (OnTriggerEnter/Stay/Exit events) |
| Player sprite loading (no GraphicsDevice) | Task 3 (Player refactor) |
| MonoGame.Extended integration | Task 1 (NuGet), Task 6 (TiledMap, Camera) |
| Unit tests for CollisionSystem | Task 2 (6 tests) |

✅ All spec requirements covered. No gaps.

**Placeholder Scan:**

- [x] No "TBD", "TODO", "implement later" in any step
- [x] All code is complete (no skeleton methods)
- [x] All commands have expected output
- [x] All file paths are exact
- [x] Sprite creation step is concrete (256×256 tileset, 16×16 player)

**Type Consistency:**

- `CollisionSystem` defined in Task 2, used in Task 6 ✓
- `TiledMap` loaded in Task 6, no name mismatches ✓
- `Rectangle` used for bounds everywhere (System.Xna.Framework) ✓
- `OrthographicCamera` from MonoGame.Extended, used correctly ✓
- `Player` constructor signature changed in Task 3, updated in Task 6 ✓
- Event callbacks (`OnTriggerEnter`, etc.) defined in Task 2, wired in Task 6 ✓

**Scope Check:**

Plan focuses on single subsystem: Tilemap integration + collision. Does not branch into brewing mechanics, NPC systems, or UI. ✓

---

## Execution Options

**Plan complete and saved to `docs/superpowers/plans/2026-04-16-plan2-tilemap-brewery-design.md`.**

Two execution options:

**Option 1: Subagent-Driven (Recommended)**
- Fresh subagent per task
- Two-stage review between tasks
- Faster iteration, parallel testing
- **REQUIRED SUB-SKILL:** `superpowers:subagent-driven-development`

**Option 2: Inline Execution**
- Execute tasks in this session
- Batch execution with checkpoints
- Good for tight feedback loops
- **REQUIRED SUB-SKILL:** `superpowers:executing-plans`

Which approach would you prefer?
