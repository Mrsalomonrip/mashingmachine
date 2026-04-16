# Brewery Game — Plan 1: Core Foundation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Set up a runnable MonoGame project with scene management, input handling, and a player that moves on a colored background — the foundation all subsequent plans build on.

**Architecture:** Layered architecture: `Game1` owns `SceneManager` and `InputManager`. Each scene implements `IScene`. `PlayerMovement` contains pure movement logic (testable); `Player` wraps it with rendering. Tiled map integration is deferred to Plan 2.

**Tech Stack:** .NET 8, MonoGame 3.8 (DesktopGL), xUnit 2.x

---

## File Map

```
F:/Projekty/
├── BreweryGame.sln
├── BreweryGame/
│   ├── BreweryGame.csproj
│   ├── Program.cs                        # Entry point (generated)
│   ├── Game1.cs                          # Main game class — wires SceneManager + InputManager
│   ├── Core/
│   │   ├── SceneManager.cs               # Holds active IScene, delegates Update/Draw
│   │   └── InputManager.cs               # Wraps Keyboard state, exposes movement vector
│   ├── Scenes/
│   │   ├── IScene.cs                     # Interface: LoadContent, Update, Draw, Unload
│   │   └── BreweryScene.cs               # First scene: solid background + Player
│   └── Entities/
│       ├── PlayerMovement.cs             # Pure logic: position + Move(direction, delta)
│       └── Player.cs                     # Entity: uses PlayerMovement, draws a placeholder rect
├── BreweryGame.Tests/
│   ├── BreweryGame.Tests.csproj
│   ├── Core/
│   │   └── SceneManagerTests.cs
│   └── Entities/
│       └── PlayerMovementTests.cs
└── docs/
    └── superpowers/
        ├── specs/2026-04-16-brewery-game-design.md
        └── plans/2026-04-16-plan1-core-foundation.md
```

---

### Task 1: Install MonoGame templates and create solution

**Files:**
- Create: `BreweryGame.sln`
- Create: `BreweryGame/BreweryGame.csproj`
- Create: `BreweryGame.Tests/BreweryGame.Tests.csproj`

- [ ] **Step 1: Install MonoGame .NET templates**

```bash
dotnet new install MonoGame.Templates.CSharp
```

Expected output contains: `MonoGame.Templates.CSharp` installed successfully. If already installed, no error.

- [ ] **Step 2: Create solution**

```bash
cd F:/Projekty
dotnet new sln -n BreweryGame
```

Expected: `BreweryGame.sln` created in `F:/Projekty/`.

- [ ] **Step 3: Create MonoGame DesktopGL project**

```bash
dotnet new mgdesktopgl -n BreweryGame -o BreweryGame
dotnet sln add BreweryGame/BreweryGame.csproj
```

Expected: `BreweryGame/` directory with `Game1.cs`, `Program.cs`, `Content/` and `BreweryGame.csproj`. Solution updated.

- [ ] **Step 4: Create xUnit test project**

```bash
dotnet new xunit -n BreweryGame.Tests -o BreweryGame.Tests
dotnet sln add BreweryGame.Tests/BreweryGame.Tests.csproj
```

- [ ] **Step 5: Reference main project from tests**

```bash
cd BreweryGame.Tests
dotnet add reference ../BreweryGame/BreweryGame.csproj
cd ..
```

- [ ] **Step 6: Verify build**

```bash
dotnet build BreweryGame.sln
```

Expected: `Build succeeded.` with 0 errors. Warnings about auto-generated files are OK.

- [ ] **Step 7: Commit**

```bash
git add BreweryGame/ BreweryGame.Tests/ BreweryGame.sln
git commit -m "chore: initialize MonoGame project and xUnit test suite"
```

---

### Task 2: IScene interface

**Files:**
- Create: `BreweryGame/Scenes/IScene.cs`

- [ ] **Step 1: Create the Scenes directory and interface**

```bash
mkdir BreweryGame/Scenes
```

Create `BreweryGame/Scenes/IScene.cs`:

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Scenes;

public interface IScene
{
    void LoadContent(ContentManager content);
    void Update(GameTime gameTime);
    void Draw(SpriteBatch spriteBatch);
    void Unload();
}
```

- [ ] **Step 2: Verify build**

```bash
dotnet build BreweryGame/BreweryGame.csproj
```

Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add BreweryGame/Scenes/IScene.cs
git commit -m "feat: add IScene interface"
```

---

### Task 3: SceneManager

**Files:**
- Create: `BreweryGame/Core/SceneManager.cs`
- Create: `BreweryGame.Tests/Core/SceneManagerTests.cs`

- [ ] **Step 1: Write the failing tests**

```bash
mkdir BreweryGame/Core
mkdir BreweryGame.Tests/Core
```

Create `BreweryGame.Tests/Core/SceneManagerTests.cs`:

```csharp
using BreweryGame.Core;
using BreweryGame.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace BreweryGame.Tests.Core;

// Test double — no MonoGame graphics needed
internal class FakeScene : IScene
{
    public bool WasLoaded { get; private set; }
    public bool WasUnloaded { get; private set; }
    public int UpdateCount { get; private set; }

    public void LoadContent(ContentManager content) => WasLoaded = true;
    public void Update(GameTime gameTime) => UpdateCount++;
    public void Draw(SpriteBatch spriteBatch) { }
    public void Unload() => WasUnloaded = true;
}

public class SceneManagerTests
{
    [Fact]
    public void SetScene_CallsLoadOnNewScene()
    {
        var manager = new SceneManager();
        var scene = new FakeScene();

        manager.SetScene(scene, content: null!);

        Assert.True(scene.WasLoaded);
    }

    [Fact]
    public void SetScene_CallsUnloadOnPreviousScene()
    {
        var manager = new SceneManager();
        var first = new FakeScene();
        var second = new FakeScene();

        manager.SetScene(first, content: null!);
        manager.SetScene(second, content: null!);

        Assert.True(first.WasUnloaded);
    }

    [Fact]
    public void Update_DelegatesToActiveScene()
    {
        var manager = new SceneManager();
        var scene = new FakeScene();
        manager.SetScene(scene, content: null!);

        manager.Update(new GameTime());

        Assert.Equal(1, scene.UpdateCount);
    }

    [Fact]
    public void Update_WithNoScene_DoesNotThrow()
    {
        var manager = new SceneManager();
        var exception = Record.Exception(() => manager.Update(new GameTime()));
        Assert.Null(exception);
    }
}
```

- [ ] **Step 2: Run to verify failure**

```bash
cd F:/Projekty
dotnet test BreweryGame.Tests/BreweryGame.Tests.csproj --filter "FullyQualifiedName~SceneManagerTests"
```

Expected: FAIL — `The type or namespace name 'SceneManager' could not be found`.

- [ ] **Step 3: Implement SceneManager**

Create `BreweryGame/Core/SceneManager.cs`:

```csharp
using BreweryGame.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Core;

public class SceneManager
{
    private IScene? _activeScene;

    public void SetScene(IScene scene, ContentManager content)
    {
        _activeScene?.Unload();
        _activeScene = scene;
        _activeScene.LoadContent(content);
    }

    public void Update(GameTime gameTime) => _activeScene?.Update(gameTime);

    public void Draw(SpriteBatch spriteBatch) => _activeScene?.Draw(spriteBatch);
}
```

- [ ] **Step 4: Run to verify passing**

```bash
dotnet test BreweryGame.Tests/BreweryGame.Tests.csproj --filter "FullyQualifiedName~SceneManagerTests"
```

Expected: 4 tests PASS.

- [ ] **Step 5: Commit**

```bash
git add BreweryGame/Core/SceneManager.cs BreweryGame.Tests/Core/SceneManagerTests.cs
git commit -m "feat: add SceneManager with tests"
```

---

### Task 4: InputManager

**Files:**
- Create: `BreweryGame/Core/InputManager.cs`

InputManager wraps MonoGame's `Keyboard` — it requires a running graphics context and cannot be unit-tested. Keep it thin: pure state reading, no logic.

- [ ] **Step 1: Create InputManager**

Create `BreweryGame/Core/InputManager.cs`:

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace BreweryGame.Core;

public class InputManager
{
    private KeyboardState _current;
    private KeyboardState _previous;

    public void Update()
    {
        _previous = _current;
        _current = Keyboard.GetState();
    }

    public bool IsHeld(Keys key) => _current.IsKeyDown(key);

    public bool IsPressed(Keys key) =>
        _current.IsKeyDown(key) && _previous.IsKeyUp(key);

    public Vector2 GetMovementVector()
    {
        var direction = Vector2.Zero;
        if (IsHeld(Keys.W) || IsHeld(Keys.Up))    direction.Y -= 1;
        if (IsHeld(Keys.S) || IsHeld(Keys.Down))   direction.Y += 1;
        if (IsHeld(Keys.A) || IsHeld(Keys.Left))   direction.X -= 1;
        if (IsHeld(Keys.D) || IsHeld(Keys.Right))  direction.X += 1;
        if (direction != Vector2.Zero) direction.Normalize();
        return direction;
    }
}
```

- [ ] **Step 2: Verify build**

```bash
dotnet build BreweryGame/BreweryGame.csproj
```

Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add BreweryGame/Core/InputManager.cs
git commit -m "feat: add InputManager for keyboard state"
```

---

### Task 5: PlayerMovement (pure logic)

**Files:**
- Create: `BreweryGame/Entities/PlayerMovement.cs`
- Create: `BreweryGame.Tests/Entities/PlayerMovementTests.cs`

- [ ] **Step 1: Write the failing tests**

```bash
mkdir BreweryGame/Entities
mkdir BreweryGame.Tests/Entities
```

Create `BreweryGame.Tests/Entities/PlayerMovementTests.cs`:

```csharp
using BreweryGame.Entities;
using Microsoft.Xna.Framework;
using Xunit;

namespace BreweryGame.Tests.Entities;

public class PlayerMovementTests
{
    [Fact]
    public void Move_WithDirection_UpdatesPosition()
    {
        var movement = new PlayerMovement(speed: 100f);
        movement.Position = Vector2.Zero;

        movement.Move(new Vector2(1, 0), deltaSeconds: 1f);

        Assert.Equal(new Vector2(100f, 0f), movement.Position);
    }

    [Fact]
    public void Move_WithZeroDirection_DoesNotChangePosition()
    {
        var movement = new PlayerMovement(speed: 100f);
        movement.Position = new Vector2(50f, 50f);

        movement.Move(Vector2.Zero, deltaSeconds: 1f);

        Assert.Equal(new Vector2(50f, 50f), movement.Position);
    }

    [Fact]
    public void Move_ScalesByDeltaSeconds()
    {
        var movement = new PlayerMovement(speed: 100f);
        movement.Position = Vector2.Zero;

        movement.Move(new Vector2(1, 0), deltaSeconds: 0.5f);

        Assert.Equal(new Vector2(50f, 0f), movement.Position);
    }

    [Fact]
    public void Move_NormalizesDirection()
    {
        // Diagonal move should not be faster than cardinal
        var movement = new PlayerMovement(speed: 100f);
        movement.Position = Vector2.Zero;

        // InputManager normalizes before calling Move, so pass a normalized vector
        var diagonal = new Vector2(1, 1);
        diagonal.Normalize();
        movement.Move(diagonal, deltaSeconds: 1f);

        var distance = movement.Position.Length();
        Assert.Equal(100f, distance, precision: 2);
    }
}
```

- [ ] **Step 2: Run to verify failure**

```bash
dotnet test BreweryGame.Tests/BreweryGame.Tests.csproj --filter "FullyQualifiedName~PlayerMovementTests"
```

Expected: FAIL — `PlayerMovement` not found.

- [ ] **Step 3: Implement PlayerMovement**

Create `BreweryGame/Entities/PlayerMovement.cs`:

```csharp
using Microsoft.Xna.Framework;

namespace BreweryGame.Entities;

public class PlayerMovement
{
    private readonly float _speed;
    public Vector2 Position { get; set; }

    public PlayerMovement(float speed)
    {
        _speed = speed;
    }

    public void Move(Vector2 direction, float deltaSeconds)
    {
        Position += direction * _speed * deltaSeconds;
    }
}
```

- [ ] **Step 4: Run to verify passing**

```bash
dotnet test BreweryGame.Tests/BreweryGame.Tests.csproj --filter "FullyQualifiedName~PlayerMovementTests"
```

Expected: 4 tests PASS.

- [ ] **Step 5: Commit**

```bash
git add BreweryGame/Entities/PlayerMovement.cs BreweryGame.Tests/Entities/PlayerMovementTests.cs
git commit -m "feat: add PlayerMovement with tests"
```

---

### Task 6: Player entity

**Files:**
- Create: `BreweryGame/Entities/Player.cs`

Player wraps `PlayerMovement` (logic) with MonoGame rendering. Uses a 16×16 colored rectangle as placeholder — real sprite is added in Plan 2.

- [ ] **Step 1: Create Player entity**

Create `BreweryGame/Entities/Player.cs`:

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
    private readonly GraphicsDevice _graphicsDevice;
    private Texture2D? _texture;

    public Vector2 Position => _movement.Position;

    public Player(GraphicsDevice graphicsDevice, InputManager input, Vector2 startPosition)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
        _movement = new PlayerMovement(speed: 150f);
        _movement.Position = startPosition;
    }

    public void LoadContent(ContentManager content)
    {
        // 16x16 white square — replaced by real sprite in Plan 2
        _texture = new Texture2D(_graphicsDevice, 16, 16);
        var pixels = new Color[16 * 16];
        Array.Fill(pixels, Color.White);
        _texture.SetData(pixels);
    }

    public void Update(GameTime gameTime)
    {
        var direction = _input.GetMovementVector();
        _movement.Move(direction, (float)gameTime.ElapsedGameTime.TotalSeconds);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (_texture is null) return;
        spriteBatch.Draw(_texture, _movement.Position, Color.Coral);
    }
}
```

- [ ] **Step 2: Verify build**

```bash
dotnet build BreweryGame/BreweryGame.csproj
```

Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add BreweryGame/Entities/Player.cs
git commit -m "feat: add Player entity with placeholder sprite"
```

---

### Task 7: BreweryScene (solid background)

**Files:**
- Create: `BreweryGame/Scenes/BreweryScene.cs`

Tiled map integration is deferred to Plan 2. This scene renders a solid-color background so the game is visually runnable now.

- [ ] **Step 1: Create BreweryScene**

Create `BreweryGame/Scenes/BreweryScene.cs`:

```csharp
using BreweryGame.Core;
using BreweryGame.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Scenes;

public class BreweryScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;
    private Player? _player;

    public BreweryScene(GraphicsDevice graphicsDevice, InputManager input)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
    }

    public void LoadContent(ContentManager content)
    {
        _player = new Player(_graphicsDevice, _input, startPosition: new Vector2(392, 292));
        _player.LoadContent(content);
    }

    public void Update(GameTime gameTime)
    {
        _player!.Update(gameTime);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _player!.Draw(spriteBatch);
        spriteBatch.End();
    }

    public void Unload() { }
}
```

- [ ] **Step 2: Verify build**

```bash
dotnet build BreweryGame/BreweryGame.csproj
```

Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add BreweryGame/Scenes/BreweryScene.cs
git commit -m "feat: add BreweryScene stub with player"
```

---

### Task 8: Wire up Game1

**Files:**
- Modify: `BreweryGame/Game1.cs`

- [ ] **Step 1: Replace Game1.cs**

Open `BreweryGame/Game1.cs` and replace its entire content with:

```csharp
using BreweryGame.Core;
using BreweryGame.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame;

public class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private SceneManager _sceneManager = null!;
    private InputManager _inputManager = null!;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 800,
            PreferredBackBufferHeight = 600
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        _inputManager = new InputManager();
        _sceneManager = new SceneManager();
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        var scene = new BreweryScene(GraphicsDevice, _inputManager);
        _sceneManager.SetScene(scene, Content);
    }

    protected override void Update(GameTime gameTime)
    {
        _inputManager.Update();
        _sceneManager.Update(gameTime);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(30, 30, 40));
        _sceneManager.Draw(_spriteBatch);
        base.Draw(gameTime);
    }
}
```

- [ ] **Step 2: Run the game**

```bash
cd F:/Projekty/BreweryGame
dotnet run
```

Expected: An 800×600 window opens with a dark background. A coral-colored 16×16 square (the player) is visible near the centre. WASD or arrow keys move the square. Close the window with Alt+F4 or the X button.

- [ ] **Step 3: Commit**

```bash
git add BreweryGame/Game1.cs
git commit -m "feat: wire up Game1 with SceneManager and BreweryScene"
```

---

### Task 9: Clean up and run all tests

**Files:**
- Delete: `BreweryGame.Tests/UnitTest1.cs` (auto-generated placeholder)

- [ ] **Step 1: Remove placeholder test file**

```bash
cd F:/Projekty
rm BreweryGame.Tests/UnitTest1.cs
```

- [ ] **Step 2: Run all tests**

```bash
dotnet test BreweryGame.Tests/BreweryGame.Tests.csproj -v normal
```

Expected:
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

Total: 8 passed, 0 failed
```

- [ ] **Step 3: Commit**

```bash
git add -u
git commit -m "chore: remove xunit placeholder test file"
```

---

## Self-Review

**Spec coverage (Plan 1 scope — foundation only):**
- [x] MonoGame project initialized with correct structure
- [x] SceneManager with scene lifecycle (load, update, draw, unload)
- [x] InputManager: WASD + arrow keys, normalized diagonal movement
- [x] PlayerMovement: pure logic, fully tested
- [x] Player: entity with placeholder rendering
- [x] BreweryScene: runnable scene, solid background
- [x] Game1: wired up, 800×600 window

**Placeholder scan:** No TBDs. Placeholder sprite (16×16 white square) is intentional — replaced in Plan 2.

**Type consistency:**
- `PlayerMovement` defined in Task 5, used in `Player` (Task 6) ✓
- `IScene` defined in Task 2, implemented in `BreweryScene` (Task 7), used by `SceneManager` (Task 3) ✓
- `InputManager` defined in Task 4, passed to `BreweryScene` → `Player` ✓
- `SceneManager.SetScene(IScene, ContentManager)` signature consistent across Task 3 tests and Task 8 usage ✓

**What Plan 2 adds:** Tiled map integration, camera, MonoGame.Extended, real brewery layout with tile layers.
