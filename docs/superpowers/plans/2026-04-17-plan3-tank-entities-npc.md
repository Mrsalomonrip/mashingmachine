# Plan 3: Tank Entities & NPC Interaction — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add four interactive tank entities to the brewery map, a branching-dialog barman NPC in a pub, and three scene transitions (Brewery → Exterior → Pub).

**Architecture:** Interface-based (ITank, IPanel, IScene) with manager classes (TankManager, PanelManager, InteractionManager, DialogManager). Scenes fire `OnRequestSceneChange` events; SceneManager handles transitions. All state logic is pure C# (no GraphicsDevice) for testability.

**Tech Stack:** MonoGame 3.8, .NET 8, System.Text.Json (BCL), XDocument for TMX parsing.

---

## File Map

**New files:**
- `BreweryGame/Entities/Tanks/TankState.cs`
- `BreweryGame/Entities/Tanks/ITank.cs`
- `BreweryGame/Entities/Tanks/TankBase.cs`
- `BreweryGame/Entities/Tanks/Fermentator.cs`
- `BreweryGame/Entities/Tanks/Kettle.cs`
- `BreweryGame/Entities/Tanks/MashTun.cs`
- `BreweryGame/Entities/Tanks/BrightBeerTank.cs`
- `BreweryGame/Entities/Tanks/TankRenderer.cs`
- `BreweryGame/Entities/NPCs/NPC.cs`
- `BreweryGame/Entities/NPCs/Barman.cs`
- `BreweryGame/Core/TankManager.cs`
- `BreweryGame/Core/InteractionManager.cs`
- `BreweryGame/Core/DialogManager.cs`
- `BreweryGame/Core/DialogTree.cs`
- `BreweryGame/UI/IPanel.cs`
- `BreweryGame/UI/PanelManager.cs`
- `BreweryGame/UI/TankPanel.cs`
- `BreweryGame/UI/DialogPanel.cs`
- `BreweryGame/Scenes/ExteriorScene.cs`
- `BreweryGame/Scenes/PubScene.cs`
- `BreweryGame/Content/Maps/exterior.tmx`
- `BreweryGame/Content/Maps/pub.tmx`
- `BreweryGame/Content/Data/barman.json`
- `BreweryGame/Content/Sprites/Tanks/fermentator.png` (32×32)
- `BreweryGame/Content/Sprites/Tanks/kettle.png` (32×32)
- `BreweryGame/Content/Sprites/Tanks/mash-tun.png` (32×32)
- `BreweryGame/Content/Sprites/Tanks/bright-beer-tank.png` (32×32)
- `BreweryGame/Content/Sprites/NPCs/barman.png` (16×32)
- `BreweryGame.Tests/Entities/Tanks/TankBaseTests.cs`
- `BreweryGame.Tests/Core/DialogManagerTests.cs`
- `BreweryGame.Tests/Core/InteractionManagerTests.cs`

**Modified files:**
- `BreweryGame/Scenes/IScene.cs` — add `OnRequestSceneChange` event
- `BreweryGame/Core/SceneManager.cs` — add spawnPoint, subscribe to scene events
- `BreweryGame/Core/InputManager.cs` — add `IsBlocked` property
- `BreweryGame/Scenes/BreweryScene.cs` — add TankManager, InteractionManager, PanelManager, scene transition trigger
- `BreweryGame/Game1.cs` — pass ContentManager+GraphicsDevice to SceneManager
- `BreweryGame/Content/Maps/brewery.tmx` — add 3 new trigger zones
- `BreweryGame/Content/Content.mgcb` — register new sprites
- `BreweryGame/BreweryGame.csproj` — copy new TMX + JSON files to output

---

## Task 1: Foundation — IScene event + SceneManager spawnPoint + InputManager.IsBlocked

**Files:**
- Modify: `BreweryGame/Scenes/IScene.cs`
- Modify: `BreweryGame/Core/SceneManager.cs`
- Modify: `BreweryGame/Core/InputManager.cs`
- Modify: `BreweryGame/Game1.cs`
- Modify: `BreweryGame/Scenes/BreweryScene.cs` (signature only)

- [ ] **Step 1: Update IScene.cs**

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Scenes;

public interface IScene
{
    event Action<IScene, Vector2?>? OnRequestSceneChange;
    void LoadContent(ContentManager content, Vector2? spawnPoint = null);
    void Update(GameTime gameTime);
    void Draw(SpriteBatch spriteBatch);
    void Unload();
}
```

- [ ] **Step 2: Update SceneManager.cs**

```csharp
using BreweryGame.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Core;

public class SceneManager
{
    private IScene? _activeScene;
    private ContentManager? _content;

    public void SetScene(IScene scene, ContentManager content, Vector2? spawnPoint = null)
    {
        if (_activeScene != null)
        {
            _activeScene.OnRequestSceneChange -= HandleSceneChange;
            _activeScene.Unload();
        }
        _content = content;
        _activeScene = scene;
        _activeScene.OnRequestSceneChange += HandleSceneChange;
        _activeScene.LoadContent(content, spawnPoint);
    }

    private void HandleSceneChange(IScene nextScene, Vector2? spawnPoint)
    {
        if (_content != null)
            SetScene(nextScene, _content, spawnPoint);
    }

    public void Update(GameTime gameTime) => _activeScene?.Update(gameTime);
    public void Draw(SpriteBatch spriteBatch) => _activeScene?.Draw(spriteBatch);
}
```

- [ ] **Step 3: Update InputManager.cs — add IsBlocked**

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace BreweryGame.Core;

public class InputManager
{
    private KeyboardState _current;
    private KeyboardState _previous;

    public bool IsBlocked { get; set; } = false;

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
        if (IsBlocked) return Vector2.Zero;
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

- [ ] **Step 4: Update BreweryScene.cs — add IScene event stub + fix LoadContent signature**

Add to the top of `BreweryScene` class (after existing fields):
```csharp
public event Action<IScene, Vector2?>? OnRequestSceneChange;
```

Change method signature from:
```csharp
public void LoadContent(ContentManager content)
```
to:
```csharp
public void LoadContent(ContentManager content, Vector2? spawnPoint = null)
```

- [ ] **Step 5: Build and verify**

```bash
cd F:/Projekty/.claude/worktrees/determined-saha
dotnet build
```
Expected: 0 errors, 0 warnings.

- [ ] **Step 6: Run tests**

```bash
dotnet test
```
Expected: 17/17 PASS.

- [ ] **Step 7: Commit**

```bash
git add BreweryGame/Scenes/IScene.cs BreweryGame/Core/SceneManager.cs BreweryGame/Core/InputManager.cs BreweryGame/Scenes/BreweryScene.cs
git commit -m "feat: extend IScene/SceneManager with spawnPoint and scene change events; add InputManager.IsBlocked"
```

---

## Task 2: TankState + ITank + TankBase (with unit tests)

**Files:**
- Create: `BreweryGame/Entities/Tanks/TankState.cs`
- Create: `BreweryGame/Entities/Tanks/ITank.cs`
- Create: `BreweryGame/Entities/Tanks/TankBase.cs`
- Create: `BreweryGame.Tests/Entities/Tanks/TankBaseTests.cs`

- [ ] **Step 1: Create TankState.cs**

```csharp
namespace BreweryGame.Entities.Tanks;

public enum TankState
{
    Empty,
    Preparing,
    Brewing,
    Fermenting,
    Ready,
    Cleaning
}
```

- [ ] **Step 2: Create ITank.cs**

```csharp
using Microsoft.Xna.Framework;

namespace BreweryGame.Entities.Tanks;

public interface ITank
{
    string Name { get; }
    TankState State { get; }
    string Contents { get; set; }
    float CapacityLiters { get; }
    float CurrentLiters { get; set; }
    void AdvanceState();
    Rectangle GetBounds();
}
```

- [ ] **Step 3: Create TankBase.cs**

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Entities.Tanks;

public abstract class TankBase : ITank
{
    private static readonly TankState[] Cycle =
    {
        TankState.Empty, TankState.Preparing, TankState.Brewing,
        TankState.Fermenting, TankState.Ready, TankState.Cleaning
    };

    protected Vector2 Position;
    protected Texture2D? Sprite;

    public abstract string Name { get; }
    public abstract float CapacityLiters { get; }

    public TankState State { get; private set; } = TankState.Empty;
    public string Contents { get; set; } = "";
    public float CurrentLiters { get; set; } = 0f;

    protected TankBase(Vector2 position)
    {
        Position = position;
    }

    public void AdvanceState()
    {
        int idx = Array.IndexOf(Cycle, State);
        State = Cycle[(idx + 1) % Cycle.Length];
        if (State == TankState.Empty)
        {
            Contents = "";
            CurrentLiters = 0f;
        }
    }

    public Rectangle GetBounds() => new Rectangle((int)Position.X, (int)Position.Y, 32, 32);

    public virtual void LoadContent(ContentManager content, string spritePath)
    {
        Sprite = content.Load<Texture2D>(spritePath);
    }

    public virtual void Draw(SpriteBatch spriteBatch)
    {
        if (Sprite == null) return;
        TankRenderer.Draw(spriteBatch, Sprite, GetBounds(), State);
    }
}
```

- [ ] **Step 4: Write failing tests — TankBaseTests.cs**

```csharp
using Xunit;
using Microsoft.Xna.Framework;
using BreweryGame.Entities.Tanks;

namespace BreweryGame.Tests.Entities.Tanks;

// Concrete subclass for testing — no graphics needed
class TestTank : TankBase
{
    public TestTank() : base(Vector2.Zero) { }
    public override string Name => "TestTank";
    public override float CapacityLiters => 10f;
}

public class TankBaseTests
{
    [Fact]
    public void Tank_NewInstance_HasEmptyState()
    {
        var tank = new TestTank();
        Assert.Equal(TankState.Empty, tank.State);
    }

    [Fact]
    public void Tank_AdvanceState_MovesFromEmptyToPreparing()
    {
        var tank = new TestTank();
        tank.AdvanceState();
        Assert.Equal(TankState.Preparing, tank.State);
    }

    [Fact]
    public void Tank_AdvanceState_CompletesFullCycle()
    {
        var tank = new TestTank();
        // 6 advances should return to Empty
        for (int i = 0; i < 6; i++) tank.AdvanceState();
        Assert.Equal(TankState.Empty, tank.State);
    }

    [Fact]
    public void Tank_AdvanceState_FromReady_GoesToCleaning()
    {
        var tank = new TestTank();
        for (int i = 0; i < 4; i++) tank.AdvanceState(); // Empty→Preparing→Brewing→Fermenting→Ready
        Assert.Equal(TankState.Ready, tank.State);
        tank.AdvanceState();
        Assert.Equal(TankState.Cleaning, tank.State);
    }

    [Fact]
    public void Tank_AdvanceState_FromCleaning_GoesToEmpty()
    {
        var tank = new TestTank();
        for (int i = 0; i < 5; i++) tank.AdvanceState(); // advance to Cleaning
        Assert.Equal(TankState.Cleaning, tank.State);
        tank.AdvanceState();
        Assert.Equal(TankState.Empty, tank.State);
    }

    [Fact]
    public void Tank_AdvanceState_SetsContentsEmptyAfterCleaning()
    {
        var tank = new TestTank();
        tank.Contents = "Porter Ale";
        tank.CurrentLiters = 25f;
        for (int i = 0; i < 6; i++) tank.AdvanceState(); // full cycle back to Empty
        Assert.Equal("", tank.Contents);
        Assert.Equal(0f, tank.CurrentLiters);
    }
}
```

- [ ] **Step 5: Run tests — expect FAIL (TankBase not compilable yet because TankRenderer missing)**

```bash
dotnet build
```
Expected: error about missing `TankRenderer`. That's fine — create a stub.

- [ ] **Step 6: Create TankRenderer stub so it compiles**

Create `BreweryGame/Entities/Tanks/TankRenderer.cs`:

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Entities.Tanks;

public static class TankRenderer
{
    public static void Draw(SpriteBatch spriteBatch, Texture2D sprite, Rectangle bounds, TankState state)
    {
        var tint = state switch
        {
            TankState.Empty      => Color.Gray,
            TankState.Preparing  => Color.LightGray,
            TankState.Brewing    => new Color(255, 140, 0),  // orange
            TankState.Fermenting => new Color(30, 100, 220), // blue
            TankState.Ready      => Color.LimeGreen,
            TankState.Cleaning   => Color.White,
            _                    => Color.White
        };
        spriteBatch.Draw(sprite, bounds, tint);

        // State indicator dot (4×4px) — top-right corner
        var dotColor = tint;
        var dotBounds = new Rectangle(bounds.Right - 5, bounds.Top + 1, 4, 4);
        spriteBatch.Draw(sprite, dotBounds, new Rectangle(0, 0, 1, 1), dotColor);
    }
}
```

- [ ] **Step 7: Run tests**

```bash
dotnet test BreweryGame.Tests
```
Expected: 6 new TankBase tests PASS + 17 existing = 23 total PASS.

- [ ] **Step 8: Commit**

```bash
git add BreweryGame/Entities/Tanks/ BreweryGame.Tests/Entities/Tanks/
git commit -m "feat: add TankState, ITank, TankBase, TankRenderer stub — 6 unit tests passing"
```

---

## Task 3: Concrete tank classes + TankManager

**Files:**
- Create: `BreweryGame/Entities/Tanks/Fermentator.cs`
- Create: `BreweryGame/Entities/Tanks/Kettle.cs`
- Create: `BreweryGame/Entities/Tanks/MashTun.cs`
- Create: `BreweryGame/Entities/Tanks/BrightBeerTank.cs`
- Create: `BreweryGame/Core/TankManager.cs`

- [ ] **Step 1: Create the four concrete tank classes**

`BreweryGame/Entities/Tanks/Fermentator.cs`:
```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace BreweryGame.Entities.Tanks;

public class Fermentator : TankBase
{
    public Fermentator(Vector2 position) : base(position) { }
    public override string Name => "Fermentator";
    public override float CapacityLiters => 30f;
    public override void LoadContent(ContentManager content, string spritePath = "")
        => base.LoadContent(content, "Sprites/Tanks/fermentator");
}
```

`BreweryGame/Entities/Tanks/Kettle.cs`:
```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace BreweryGame.Entities.Tanks;

public class Kettle : TankBase
{
    public Kettle(Vector2 position) : base(position) { }
    public override string Name => "Kocioł";
    public override float CapacityLiters => 20f;
    public override void LoadContent(ContentManager content, string spritePath = "")
        => base.LoadContent(content, "Sprites/Tanks/kettle");
}
```

`BreweryGame/Entities/Tanks/MashTun.cs`:
```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace BreweryGame.Entities.Tanks;

public class MashTun : TankBase
{
    public MashTun(Vector2 position) : base(position) { }
    public override string Name => "Kadź zacierna";
    public override float CapacityLiters => 25f;
    public override void LoadContent(ContentManager content, string spritePath = "")
        => base.LoadContent(content, "Sprites/Tanks/mash-tun");
}
```

`BreweryGame/Entities/Tanks/BrightBeerTank.cs`:
```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace BreweryGame.Entities.Tanks;

public class BrightBeerTank : TankBase
{
    public BrightBeerTank(Vector2 position) : base(position) { }
    public override string Name => "Tank jasnego piwa";
    public override float CapacityLiters => 40f;
    public override void LoadContent(ContentManager content, string spritePath = "")
        => base.LoadContent(content, "Sprites/Tanks/bright-beer-tank");
}
```

- [ ] **Step 2: Create TankManager.cs**

```csharp
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Entities.Tanks;
using System.Collections.Generic;

namespace BreweryGame.Core;

public class TankManager
{
    private readonly List<(ITank Tank, string ZoneId)> _tanks = new();

    public void Add(ITank tank, string triggerZoneId)
        => _tanks.Add((tank, triggerZoneId));

    public ITank? GetByZone(string triggerZoneId)
        => _tanks.FirstOrDefault(t => t.ZoneId == triggerZoneId).Tank;

    public void LoadContent(ContentManager content)
    {
        foreach (var (tank, _) in _tanks)
            if (tank is TankBase tb) tb.LoadContent(content);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        foreach (var (tank, _) in _tanks)
            if (tank is TankBase tb) tb.Draw(spriteBatch);
    }
}
```

- [ ] **Step 3: Build**

```bash
dotnet build
```
Expected: 0 errors, 0 warnings.

- [ ] **Step 4: Run tests**

```bash
dotnet test
```
Expected: 23/23 PASS.

- [ ] **Step 5: Commit**

```bash
git add BreweryGame/Entities/Tanks/ BreweryGame/Core/TankManager.cs
git commit -m "feat: add Fermentator, Kettle, MashTun, BrightBeerTank and TankManager"
```

---

## Task 4: Tank sprites + brewery.tmx trigger zones

**Files:**
- Create: `BreweryGame/Content/Sprites/Tanks/` (4 PNG files)
- Modify: `BreweryGame/Content/Content.mgcb`
- Modify: `BreweryGame/Content/Maps/brewery.tmx`
- Modify: `BreweryGame/BreweryGame.csproj`

- [ ] **Step 1: Generate tank sprites with PowerShell**

```powershell
Add-Type -AssemblyName System.Drawing
$basePath = "F:\Projekty\.claude\worktrees\determined-saha\BreweryGame\Content\Sprites\Tanks"
New-Item -ItemType Directory -Force -Path $basePath | Out-Null

function Save-TankSprite($path, $bodyColor, $topColor, $pipeColor) {
    $bmp = New-Object System.Drawing.Bitmap 32, 32
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::FromArgb(0,0,0,0))
    # Body
    $b = New-Object System.Drawing.SolidBrush $bodyColor
    $g.FillRectangle($b, 4, 14, 24, 16)
    $b.Dispose()
    # Rounded bottom
    $b2 = New-Object System.Drawing.SolidBrush $bodyColor
    $g.FillEllipse($b2, 4, 22, 24, 8)
    $b2.Dispose()
    # Top cap
    $b3 = New-Object System.Drawing.SolidBrush $topColor
    $g.FillRectangle($b3, 8, 8, 16, 8)
    $b3.Dispose()
    # Pipe
    $b4 = New-Object System.Drawing.SolidBrush $pipeColor
    $g.FillRectangle($b4, 13, 2, 6, 8)
    $b4.Dispose()
    # Highlight line
    $p = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(180,255,255,255)), 1
    $g.DrawLine($p, 6, 16, 6, 28)
    $p.Dispose()
    $g.Dispose()
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

# Fermentator — dark steel blue
Save-TankSprite "$basePath\fermentator.png" `
    ([System.Drawing.Color]::FromArgb(255,50,80,120)) `
    ([System.Drawing.Color]::FromArgb(255,35,60,95)) `
    ([System.Drawing.Color]::FromArgb(255,40,70,110))

# Kettle — copper/brown
Save-TankSprite "$basePath\kettle.png" `
    ([System.Drawing.Color]::FromArgb(255,140,80,30)) `
    ([System.Drawing.Color]::FromArgb(255,110,60,20)) `
    ([System.Drawing.Color]::FromArgb(255,125,70,25))

# MashTun — olive/dark green
Save-TankSprite "$basePath\mash-tun.png" `
    ([System.Drawing.Color]::FromArgb(255,70,100,50)) `
    ([System.Drawing.Color]::FromArgb(255,55,80,40)) `
    ([System.Drawing.Color]::FromArgb(255,62,90,45))

# BrightBeerTank — silver/light steel
Save-TankSprite "$basePath\bright-beer-tank.png" `
    ([System.Drawing.Color]::FromArgb(255,160,170,180)) `
    ([System.Drawing.Color]::FromArgb(255,130,140,150)) `
    ([System.Drawing.Color]::FromArgb(255,145,155,165))

Write-Host "Tank sprites generated:"
Get-ChildItem $basePath | Select-Object Name, Length
```

Run the script:
```bash
powershell -File generate-tanks.ps1
```
Expected: 4 PNG files, each 300–600 bytes.

- [ ] **Step 2: Register sprites in Content.mgcb**

Add to `BreweryGame/Content/Content.mgcb` after existing sprite entries:

```
#begin Sprites/Tanks/fermentator.png
/importer:TextureImporter
/processor:TextureProcessor
/processorParam:ColorKeyColor=255,0,255,255
/processorParam:ColorKeyEnabled=True
/processorParam:GenerateMipmaps=False
/processorParam:PremultiplyAlpha=True
/processorParam:ResizeToPowerOfTwo=False
/processorParam:MakeSquare=False
/build:Sprites/Tanks/fermentator.png

#begin Sprites/Tanks/kettle.png
/importer:TextureImporter
/processor:TextureProcessor
/processorParam:ColorKeyColor=255,0,255,255
/processorParam:ColorKeyEnabled=True
/processorParam:GenerateMipmaps=False
/processorParam:PremultiplyAlpha=True
/processorParam:ResizeToPowerOfTwo=False
/processorParam:MakeSquare=False
/build:Sprites/Tanks/kettle.png

#begin Sprites/Tanks/mash-tun.png
/importer:TextureImporter
/processor:TextureProcessor
/processorParam:ColorKeyColor=255,0,255,255
/processorParam:ColorKeyEnabled=True
/processorParam:GenerateMipmaps=False
/processorParam:PremultiplyAlpha=True
/processorParam:ResizeToPowerOfTwo=False
/processorParam:MakeSquare=False
/build:Sprites/Tanks/mash-tun.png

#begin Sprites/Tanks/bright-beer-tank.png
/importer:TextureImporter
/processor:TextureProcessor
/processorParam:ColorKeyColor=255,0,255,255
/processorParam:ColorKeyEnabled=True
/processorParam:GenerateMipmaps=False
/processorParam:PremultiplyAlpha=True
/processorParam:ResizeToPowerOfTwo=False
/processorParam:MakeSquare=False
/build:Sprites/Tanks/bright-beer-tank.png
```

- [ ] **Step 3: Add new trigger zones to brewery.tmx**

In `BreweryGame/Content/Maps/brewery.tmx`, find the `<objectgroup id="5" name="Triggers">` element and add 3 new objects:

```xml
<object id="9" name="mashtun_zone" x="80" y="280" width="80" height="80"/>
<object id="10" name="bright_beer_zone" x="300" y="280" width="80" height="80"/>
<object id="11" name="wyjscie_na_zewnatrz" x="200" y="360" width="80" height="24"/>
```

Also update `nextobjectid="8"` to `nextobjectid="12"` in the `<map>` root element.

- [ ] **Step 4: Build**

```bash
dotnet build
```
Expected: 0 errors, content pipeline rebuilds tank sprites.

- [ ] **Step 5: Verify sprites in output**

```bash
ls bin/Debug/net8.0/Content/Sprites/Tanks/
```
Expected: 4 `.xnb` files.

- [ ] **Step 6: Commit**

```bash
git add BreweryGame/Content/ BreweryGame/BreweryGame.csproj
git commit -m "feat: add tank sprites, register in Content.mgcb, add new trigger zones to brewery.tmx"
```

---

## Task 5: IPanel + PanelManager + InteractionManager (with tests)

**Files:**
- Create: `BreweryGame/UI/IPanel.cs`
- Create: `BreweryGame/UI/PanelManager.cs`
- Create: `BreweryGame/Core/InteractionManager.cs`
- Create: `BreweryGame.Tests/Core/InteractionManagerTests.cs`

- [ ] **Step 1: Create IPanel.cs**

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.UI;

public interface IPanel
{
    bool IsOpen { get; }
    void Update(GameTime gameTime);
    void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice);
    void Close();
}
```

- [ ] **Step 2: Create PanelManager.cs**

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Core;

namespace BreweryGame.UI;

public class PanelManager
{
    private readonly InputManager _input;
    private IPanel? _activePanel;

    public bool HasOpenPanel => _activePanel?.IsOpen ?? false;

    public PanelManager(InputManager input)
    {
        _input = input;
    }

    public void Open(IPanel panel)
    {
        _activePanel = panel;
        _input.IsBlocked = true;
    }

    public void CloseAll()
    {
        _activePanel?.Close();
        _activePanel = null;
        _input.IsBlocked = false;
    }

    public void Update(GameTime gameTime)
    {
        if (_activePanel == null) return;
        if (!_activePanel.IsOpen)
        {
            CloseAll();
            return;
        }
        _activePanel.Update(gameTime);
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        if (_activePanel == null || !_activePanel.IsOpen) return;

        // Second spriteBatch pass — no camera matrix, always screen-space
        spriteBatch.Begin();
        _activePanel.Draw(spriteBatch, graphicsDevice);
        spriteBatch.End();
    }
}
```

- [ ] **Step 3: Create InteractionManager.cs**

```csharp
using System.Collections.Generic;

namespace BreweryGame.Core;

public class InteractionManager
{
    private readonly Dictionary<string, Action> _enterHandlers = new();
    private readonly Dictionary<string, Action> _exitHandlers = new();

    public void RegisterTrigger(string zoneId, Action onEnter, Action? onExit = null)
    {
        _enterHandlers[zoneId] = onEnter;
        if (onExit != null) _exitHandlers[zoneId] = onExit;
    }

    public void HandleTriggerEnter(string zoneId)
    {
        if (_enterHandlers.TryGetValue(zoneId, out var handler))
            handler();
    }

    public void HandleTriggerExit(string zoneId)
    {
        if (_exitHandlers.TryGetValue(zoneId, out var handler))
            handler();
    }
}
```

- [ ] **Step 4: Write failing tests**

`BreweryGame.Tests/Core/InteractionManagerTests.cs`:
```csharp
using Xunit;
using BreweryGame.Core;

namespace BreweryGame.Tests.Core;

public class InteractionManagerTests
{
    [Fact]
    public void HandleTriggerEnter_KnownZone_InvokesHandler()
    {
        var manager = new InteractionManager();
        bool called = false;
        manager.RegisterTrigger("zone_a", () => called = true);

        manager.HandleTriggerEnter("zone_a");

        Assert.True(called);
    }

    [Fact]
    public void HandleTriggerEnter_UnknownZone_DoesNotThrow()
    {
        var manager = new InteractionManager();
        // Should silently ignore unknown zones
        var exception = Record.Exception(() => manager.HandleTriggerEnter("unknown_zone"));
        Assert.Null(exception);
    }

    [Fact]
    public void HandleTriggerExit_KnownZone_InvokesExitHandler()
    {
        var manager = new InteractionManager();
        bool exitCalled = false;
        manager.RegisterTrigger("zone_a", () => { }, () => exitCalled = true);

        manager.HandleTriggerExit("zone_a");

        Assert.True(exitCalled);
    }
}
```

- [ ] **Step 5: Run tests**

```bash
dotnet test
```
Expected: 3 new InteractionManager tests PASS + 23 existing = 26 total PASS.

- [ ] **Step 6: Commit**

```bash
git add BreweryGame/UI/IPanel.cs BreweryGame/UI/PanelManager.cs BreweryGame/Core/InteractionManager.cs BreweryGame.Tests/Core/InteractionManagerTests.cs
git commit -m "feat: add IPanel, PanelManager, InteractionManager with 3 unit tests"
```

---

## Task 6: TankPanel

**Files:**
- Create: `BreweryGame/UI/TankPanel.cs`

- [ ] **Step 1: Create TankPanel.cs**

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BreweryGame.Core;
using BreweryGame.Entities.Tanks;

namespace BreweryGame.UI;

public class TankPanel : IPanel
{
    private readonly ITank _tank;
    private readonly InputManager _input;
    private Texture2D? _pixel;

    public bool IsOpen { get; private set; } = true;

    public TankPanel(ITank tank, InputManager input)
    {
        _tank = tank;
        _input = input;
    }

    public void Update(GameTime gameTime)
    {
        if (_input.IsPressed(Keys.N))
            _tank.AdvanceState();

        if (_input.IsPressed(Keys.E))
            Close();
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        _pixel ??= CreatePixel(graphicsDevice);

        int w = graphicsDevice.Viewport.Width;
        int h = graphicsDevice.Viewport.Height;
        int panelH = 130;
        int panelY = h - panelH;
        int padding = 12;

        // Background
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, panelH), new Color(20, 15, 10, 230));
        // Top border
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, 2), new Color(139, 105, 20));

        // Title
        // (Font rendering requires SpriteFont — using colored rectangles as placeholders)
        // State progress bar
        int stateCount = 6;
        int stateIndex = (int)_tank.State;
        int barW = w - padding * 2;
        int barH = 8;
        int barY = panelY + 80;
        spriteBatch.Draw(_pixel, new Rectangle(padding, barY, barW, barH), new Color(40, 40, 40));
        int filledW = (int)((float)stateIndex / stateCount * barW);
        var barColor = _tank.State switch
        {
            TankState.Fermenting => new Color(30, 100, 220),
            TankState.Ready      => Color.LimeGreen,
            TankState.Brewing    => new Color(255, 140, 0),
            _                    => Color.Gray
        };
        if (filledW > 0)
            spriteBatch.Draw(_pixel, new Rectangle(padding, barY, filledW, barH), barColor);

        // State indicator square (color block)
        spriteBatch.Draw(_pixel, new Rectangle(padding, panelY + padding, 16, 16), barColor);

        // Key hint squares: [N] and [E]
        int hintY = panelY + panelH - 24;
        spriteBatch.Draw(_pixel, new Rectangle(padding, hintY, 30, 16), new Color(50, 50, 50));
        spriteBatch.Draw(_pixel, new Rectangle(padding + 40, hintY, 30, 16), new Color(50, 50, 50));
    }

    public void Close() => IsOpen = false;

    private static Texture2D CreatePixel(GraphicsDevice gd)
    {
        var t = new Texture2D(gd, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
```

> **Note:** `SpriteFont` text rendering is deferred to Plan 4. For Plan 3, the panel renders colored rectangles as visual indicators. The game is functional — state changes via `[N]`, panel closes via `[E]`.

- [ ] **Step 2: Build**

```bash
dotnet build
```
Expected: 0 errors, 0 warnings.

- [ ] **Step 3: Commit**

```bash
git add BreweryGame/UI/TankPanel.cs
git commit -m "feat: add TankPanel — state progress bar, N=advance state, E=close"
```

---

## Task 7: Wire tanks into BreweryScene

**Files:**
- Modify: `BreweryGame/Scenes/BreweryScene.cs`

- [ ] **Step 1: Update BreweryScene.cs — add fields**

Add these fields after existing ones:
```csharp
private TankManager? _tankManager;
private InteractionManager? _interactionManager;
private PanelManager? _panelManager;
```

Add using statements at top:
```csharp
using BreweryGame.Core;
using BreweryGame.Entities.Tanks;
using BreweryGame.UI;
```

- [ ] **Step 2: Update LoadContent in BreweryScene.cs**

After `_player = new Player(_input, ...)` and `_player.LoadContent(content)`, add:

```csharp
// Initialize tanks
_tankManager = new TankManager();
_tankManager.Add(new Fermentator(new Vector2(50, 150)), "fermentor_zone");
_tankManager.Add(new Kettle(new Vector2(320, 150)), "kettle_zone");
_tankManager.Add(new MashTun(new Vector2(80, 280)), "mashtun_zone");
_tankManager.Add(new BrightBeerTank(new Vector2(300, 280)), "bright_beer_zone");
_tankManager.LoadContent(content);

// Interaction and panel managers
_interactionManager = new InteractionManager();
_panelManager = new PanelManager(_input);

// Register tank trigger zones
foreach (var zoneId in new[] { "fermentor_zone", "kettle_zone", "mashtun_zone", "bright_beer_zone" })
{
    var zId = zoneId; // capture for lambda
    _interactionManager.RegisterTrigger(
        zId,
        onEnter: () => {
            var tank = _tankManager.GetByZone(zId);
            if (tank != null) _panelManager.Open(new TankPanel(tank, _input));
        },
        onExit: () => _panelManager.CloseAll()
    );
}

// Scene exit trigger
_interactionManager.RegisterTrigger(
    "wyjscie_na_zewnatrz",
    onEnter: () => OnRequestSceneChange?.Invoke(
        new ExteriorScene(_graphicsDevice, _input),
        new Vector2(200, 64) // spawn near brewery door in exterior
    )
);

// Subscribe CollisionSystem events to InteractionManager
_collisionSystem!.OnTriggerEnter += _interactionManager.HandleTriggerEnter;
_collisionSystem!.OnTriggerExit += _interactionManager.HandleTriggerExit;
```

- [ ] **Step 3: Update Update() in BreweryScene.cs**

After `_collisionSystem.UpdateTriggers(...)`, add:
```csharp
_panelManager?.Update(gameTime);
```

- [ ] **Step 4: Update Draw() in BreweryScene.cs**

After `spriteBatch.End()` (end of tile/player rendering), add:
```csharp
// Draw tanks inside the camera transform
var cameraMatrix = Matrix.CreateTranslation(-_cameraPosition.X, -_cameraPosition.Y, 0);
spriteBatch.Begin(transformMatrix: cameraMatrix, samplerState: SamplerState.PointClamp);
_tankManager?.Draw(spriteBatch);
spriteBatch.End();

// Draw UI panels (screen-space, no camera)
_panelManager?.Draw(spriteBatch, _graphicsDevice);
```

- [ ] **Step 5: Update Unload() in BreweryScene.cs**

Add:
```csharp
if (_collisionSystem != null && _interactionManager != null)
{
    _collisionSystem.OnTriggerEnter -= _interactionManager.HandleTriggerEnter;
    _collisionSystem.OnTriggerExit -= _interactionManager.HandleTriggerExit;
}
```

- [ ] **Step 6: Add using for ExteriorScene**

Add at top:
```csharp
using BreweryGame.Scenes;
```

- [ ] **Step 7: Create ExteriorScene stub (so it compiles)**

Create `BreweryGame/Scenes/ExteriorScene.cs` with minimal stub:
```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Core;

namespace BreweryGame.Scenes;

public class ExteriorScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;

    public event Action<IScene, Vector2?>? OnRequestSceneChange;

    public ExteriorScene(GraphicsDevice graphicsDevice, InputManager input)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
    }

    public void LoadContent(ContentManager content, Vector2? spawnPoint = null) { }
    public void Update(GameTime gameTime) { }
    public void Draw(SpriteBatch spriteBatch) { }
    public void Unload() { }
}
```

- [ ] **Step 8: Build**

```bash
dotnet build
```
Expected: 0 errors, 0 warnings.

- [ ] **Step 9: Run tests**

```bash
dotnet test
```
Expected: 26/26 PASS.

- [ ] **Step 10: Commit**

```bash
git add BreweryGame/Scenes/BreweryScene.cs BreweryGame/Scenes/ExteriorScene.cs
git commit -m "feat: wire TankManager + InteractionManager + PanelManager into BreweryScene"
```

---

## Task 8: DialogTree + DialogManager (with tests)

**Files:**
- Create: `BreweryGame/Core/DialogTree.cs`
- Create: `BreweryGame/Core/DialogManager.cs`
- Create: `BreweryGame.Tests/Core/DialogManagerTests.cs`

- [ ] **Step 1: Create DialogTree.cs**

```csharp
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BreweryGame.Core;

public class DialogResponse
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("next")]
    public string Next { get; set; } = "";
}

public class DialogNode
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("responses")]
    public List<DialogResponse> Responses { get; set; } = new();

    [JsonPropertyName("ending")]
    public string? Ending { get; set; }  // null = not ending, "positive"/"neutral"/"negative"
}

public class DialogTree
{
    [JsonPropertyName("npc_id")]
    public string NpcId { get; set; } = "";

    [JsonPropertyName("nodes")]
    public Dictionary<string, DialogNode> Nodes { get; set; } = new();
}
```

- [ ] **Step 2: Create DialogManager.cs**

```csharp
using System.Collections.Generic;
using System.Text.Json;

namespace BreweryGame.Core;

public class DialogManager
{
    private readonly Dictionary<string, DialogTree> _trees = new();

    public DialogNode? CurrentNode { get; private set; }
    public bool IsActive => CurrentNode != null;
    public event Action<string>? OnDialogEnded;

    public void LoadFromJson(string json)
    {
        var tree = JsonSerializer.Deserialize<DialogTree>(json);
        if (tree != null)
            _trees[tree.NpcId] = tree;
    }

    public void StartDialog(string npcId)
    {
        if (!_trees.TryGetValue(npcId, out var tree)) return;
        CurrentNode = tree.Nodes.TryGetValue("start", out var node) ? node : null;
    }

    public void SelectResponse(int index)
    {
        if (CurrentNode == null) return;
        if (index < 0 || index >= CurrentNode.Responses.Count) return;

        var response = CurrentNode.Responses[index];

        // Try to find tree containing current dialog — find by checking all trees
        foreach (var tree in _trees.Values)
        {
            if (tree.Nodes.TryGetValue(response.Next, out var nextNode))
            {
                CurrentNode = nextNode;
                if (nextNode.Ending != null)
                {
                    OnDialogEnded?.Invoke(nextNode.Ending);
                    CurrentNode = null;
                }
                return;
            }
        }
    }

    public void Cancel()
    {
        CurrentNode = null;
    }
}
```

- [ ] **Step 3: Write failing tests**

`BreweryGame.Tests/Core/DialogManagerTests.cs`:
```csharp
using Xunit;
using BreweryGame.Core;

namespace BreweryGame.Tests.Core;

public class DialogManagerTests
{
    private const string BarmanJson = """
        {
          "npc_id": "barman",
          "nodes": {
            "start": {
              "text": "Co mogę podać?",
              "responses": [
                { "text": "Mam porter", "next": "pozytywna" },
                { "text": "Nic", "next": "negatywna" }
              ]
            },
            "pozytywna": { "text": "Świetnie!", "ending": "positive" },
            "negatywna": { "text": "Ok.", "ending": "negative" }
          }
        }
        """;

    [Fact]
    public void StartDialog_LoadsStartNode()
    {
        var dm = new DialogManager();
        dm.LoadFromJson(BarmanJson);
        dm.StartDialog("barman");

        Assert.True(dm.IsActive);
        Assert.Equal("Co mogę podać?", dm.CurrentNode!.Text);
    }

    [Fact]
    public void SelectResponse_MovesToNextNode()
    {
        var dm = new DialogManager();
        dm.LoadFromJson(BarmanJson);
        dm.StartDialog("barman");
        dm.SelectResponse(0); // "Mam porter" → "pozytywna" (ending)

        // After ending node, IsActive becomes false
        Assert.False(dm.IsActive);
    }

    [Fact]
    public void SelectResponse_ReachEnding_IsActiveIsFalse()
    {
        var dm = new DialogManager();
        dm.LoadFromJson(BarmanJson);
        dm.StartDialog("barman");
        dm.SelectResponse(1); // → "negatywna" (ending)

        Assert.False(dm.IsActive);
    }

    [Fact]
    public void SelectResponse_ReachPositiveEnding_FiresCorrectEvent()
    {
        var dm = new DialogManager();
        dm.LoadFromJson(BarmanJson);
        dm.StartDialog("barman");

        string? firedEnding = null;
        dm.OnDialogEnded += e => firedEnding = e;

        dm.SelectResponse(0); // → positive ending

        Assert.Equal("positive", firedEnding);
    }
}
```

- [ ] **Step 4: Run tests**

```bash
dotnet test
```
Expected: 4 new DialogManager tests PASS + 26 existing = 30 total PASS.

- [ ] **Step 5: Commit**

```bash
git add BreweryGame/Core/DialogTree.cs BreweryGame/Core/DialogManager.cs BreweryGame.Tests/Core/DialogManagerTests.cs
git commit -m "feat: add DialogTree, DialogManager with JSON loading and branching — 4 unit tests"
```

---

## Task 9: barman.json + NPC + Barman + barman sprite + DialogPanel

**Files:**
- Create: `BreweryGame/Content/Data/barman.json`
- Create: `BreweryGame/Entities/NPCs/NPC.cs`
- Create: `BreweryGame/Entities/NPCs/Barman.cs`
- Create: `BreweryGame/UI/DialogPanel.cs`
- Modify: `BreweryGame/BreweryGame.csproj`

- [ ] **Step 1: Create barman.json**

Create directory `BreweryGame/Content/Data/` then create `barman.json`:

```json
{
  "npc_id": "barman",
  "nodes": {
    "start": {
      "text": "Cześć! Co słychać w browarze? Słyszałem że warzysz coś nowego...",
      "responses": [
        { "text": "Tak, mam świeży porter!", "next": "porter" },
        { "text": "Jeszcze nie gotowe.", "next": "neutralna" },
        { "text": "Nie twój interes.", "next": "negatywna" }
      ]
    },
    "porter": {
      "text": "O, porter! To moi stali bywalcy to uwielbiają. Wpadnij jak będziesz miał partię — chętnie wezmę.",
      "ending": "positive"
    },
    "neutralna": {
      "text": "Rozumiem. Daj znać jak będziesz gotowy — tu zawsze jest zapotrzebowanie na dobre kraftowe piwo.",
      "ending": "neutral"
    },
    "negatywna": {
      "text": "Okej, okej... zapomnij że pytałem. Nara.",
      "ending": "negative"
    }
  }
}
```

- [ ] **Step 2: Generate barman sprite with PowerShell**

```powershell
Add-Type -AssemblyName System.Drawing
$dir = "F:\Projekty\.claude\worktrees\determined-saha\BreweryGame\Content\Sprites\NPCs"
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$bmp = New-Object System.Drawing.Bitmap 16, 32
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear([System.Drawing.Color]::FromArgb(0,0,0,0))
# Apron (white body)
$b = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255,240,235,220))
$g.FillRectangle($b, 3, 14, 10, 12); $b.Dispose()
# Shirt (dark green barman shirt)
$b = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255,40,90,50))
$g.FillRectangle($b, 3, 16, 10, 8); $b.Dispose()
# Head
$b = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255,240,200,160))
$g.FillRectangle($b, 4, 4, 8, 8); $b.Dispose()
# Hair (dark)
$b = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255,60,40,20))
$g.FillRectangle($b, 4, 4, 8, 3); $b.Dispose()
# Mustache
$b = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255,80,50,20))
$g.FillRectangle($b, 5, 10, 6, 1); $b.Dispose()
# Legs
$b = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255,50,40,30))
$g.FillRectangle($b, 4, 26, 3, 6)
$g.FillRectangle($b, 9, 26, 3, 6); $b.Dispose()
$g.Dispose()
$bmp.Save("$dir\barman.png", [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Host "Barman sprite saved"
```

Run:
```bash
powershell -Command "..."  # paste script above
```

- [ ] **Step 3: Add barman.png to Content.mgcb**

```
#begin Sprites/NPCs/barman.png
/importer:TextureImporter
/processor:TextureProcessor
/processorParam:ColorKeyColor=255,0,255,255
/processorParam:ColorKeyEnabled=True
/processorParam:GenerateMipmaps=False
/processorParam:PremultiplyAlpha=True
/processorParam:ResizeToPowerOfTwo=False
/processorParam:MakeSquare=False
/build:Sprites/NPCs/barman.png
```

- [ ] **Step 4: Add barman.json copy to BreweryGame.csproj**

Inside the existing `<ItemGroup>` with `brewery.tmx`, add:
```xml
<None Update="Content\Data\barman.json">
  <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
</None>
```

- [ ] **Step 5: Create NPC.cs**

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Entities.NPCs;

public abstract class NPC
{
    protected Vector2 Position;
    protected Texture2D? Sprite;
    public abstract string DialogId { get; }

    protected NPC(Vector2 position) { Position = position; }

    public virtual void LoadContent(ContentManager content, string spritePath)
        => Sprite = content.Load<Texture2D>(spritePath);

    public virtual void Draw(SpriteBatch spriteBatch)
    {
        if (Sprite == null) return;
        spriteBatch.Draw(Sprite, new Rectangle((int)Position.X, (int)Position.Y, 16, 32), Color.White);
    }
}
```

- [ ] **Step 6: Create Barman.cs**

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace BreweryGame.Entities.NPCs;

public class Barman : NPC
{
    public override string DialogId => "barman";

    public Barman(Vector2 position) : base(position) { }

    public override void LoadContent(ContentManager content, string spritePath = "")
        => base.LoadContent(content, "Sprites/NPCs/barman");
}
```

- [ ] **Step 7: Create DialogPanel.cs**

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BreweryGame.Core;

namespace BreweryGame.UI;

public class DialogPanel : IPanel
{
    private readonly DialogManager _dialogManager;
    private readonly InputManager _input;
    private Texture2D? _pixel;
    private Texture2D? _portrait;

    public bool IsOpen { get; private set; } = true;

    public DialogPanel(DialogManager dialogManager, InputManager input, Texture2D? portrait = null)
    {
        _dialogManager = dialogManager;
        _input = input;
        _portrait = portrait;
        _dialogManager.OnDialogEnded += _ => Close();
    }

    public void Update(GameTime gameTime)
    {
        if (!_dialogManager.IsActive) { Close(); return; }

        if (_input.IsPressed(Keys.D1)) _dialogManager.SelectResponse(0);
        else if (_input.IsPressed(Keys.D2)) _dialogManager.SelectResponse(1);
        else if (_input.IsPressed(Keys.D3)) _dialogManager.SelectResponse(2);
        else if (_input.IsPressed(Keys.Escape)) { _dialogManager.Cancel(); Close(); }
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        _pixel ??= CreatePixel(graphicsDevice);

        int w = graphicsDevice.Viewport.Width;
        int h = graphicsDevice.Viewport.Height;
        int panelH = 90;
        int panelY = h - panelH;
        int padding = 10;

        // Dark background with warm border
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, panelH), new Color(15, 12, 8, 235));
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, 2), new Color(139, 105, 20));

        // Portrait placeholder (or actual sprite)
        int portraitSize = 48;
        if (_portrait != null)
            spriteBatch.Draw(_portrait, new Rectangle(padding, panelY + padding, portraitSize, portraitSize), Color.White);
        else
            spriteBatch.Draw(_pixel, new Rectangle(padding, panelY + padding, portraitSize, portraitSize), new Color(80, 55, 20));

        // Speaker name indicator (colored bar)
        spriteBatch.Draw(_pixel, new Rectangle(padding, panelY + padding, 3, 48), new Color(212, 160, 23));

        // Response option squares (color-coded)
        var node = _dialogManager.CurrentNode;
        if (node != null)
        {
            int optX = padding + portraitSize + 10;
            int optY = panelY + panelH - 28;
            for (int i = 0; i < Math.Min(node.Responses.Count, 3); i++)
            {
                spriteBatch.Draw(_pixel, new Rectangle(optX + i * 90, optY, 80, 18), new Color(40, 30, 15));
                // Key indicator
                spriteBatch.Draw(_pixel, new Rectangle(optX + i * 90, optY, 16, 18), new Color(139, 105, 20));
            }
        }

        // Escape hint
        spriteBatch.Draw(_pixel, new Rectangle(w - 60, panelY + panelH - 24, 50, 16), new Color(40, 30, 15));
    }

    public void Close() => IsOpen = false;

    private static Texture2D CreatePixel(GraphicsDevice gd)
    {
        var t = new Texture2D(gd, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
```

- [ ] **Step 8: Build**

```bash
dotnet build
```
Expected: 0 errors.

- [ ] **Step 9: Run tests**

```bash
dotnet test
```
Expected: 30/30 PASS.

- [ ] **Step 10: Commit**

```bash
git add BreweryGame/Content/Data/ BreweryGame/Content/Sprites/NPCs/ BreweryGame/Entities/NPCs/ BreweryGame/UI/DialogPanel.cs BreweryGame/Content/Content.mgcb BreweryGame/BreweryGame.csproj
git commit -m "feat: add barman.json, NPC/Barman classes, barman sprite, DialogPanel"
```

---

## Task 10: exterior.tmx + ExteriorScene (full implementation)

**Files:**
- Create: `BreweryGame/Content/Maps/exterior.tmx`
- Modify: `BreweryGame/Scenes/ExteriorScene.cs`
- Modify: `BreweryGame/BreweryGame.csproj`

- [ ] **Step 1: Generate exterior.tmx**

Create `BreweryGame/Content/Maps/exterior.tmx`:

```xml
<?xml version="1.0" encoding="UTF-8"?>
<map version="1.10" tiledversion="1.10.2" orientation="orthogonal" renderorder="right-down"
     width="30" height="10" tilewidth="16" tileheight="16" infinite="0"
     nextlayerid="3" nextobjectid="5">
 <tileset firstgid="1" name="brewery" tilewidth="16" tileheight="16" tilecount="256" columns="16">
  <image source="tileset-16x16.png" width="256" height="256"/>
 </tileset>
 <layer id="1" name="Floor" width="30" height="10">
  <data encoding="csv">
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1
  </data>
 </layer>
 <objectgroup id="2" name="Triggers">
  <object id="1" name="wejscie_do_browaru" x="80" y="0" width="160" height="24"/>
  <object id="2" name="wejscie_do_pubu" x="80" y="136" width="160" height="24"/>
 </objectgroup>
 <objectgroup id="3" name="Collision">
  <object id="3" x="0" y="0" width="480" height="16"/>
  <object id="4" x="0" y="144" width="480" height="16"/>
 </objectgroup>
</map>
```

- [ ] **Step 2: Add exterior.tmx to csproj**

In `BreweryGame.csproj`, inside the `<ItemGroup>` that has `brewery.tmx`:
```xml
<None Update="Content\Maps\exterior.tmx">
  <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
</None>
```

- [ ] **Step 3: Implement ExteriorScene.cs (replace stub)**

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Core;

namespace BreweryGame.Scenes;

public class ExteriorScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;

    private CollisionSystem? _collisionSystem;
    private Player? _player;
    private Texture2D? _tileset;
    private InteractionManager? _interactionManager;

    private List<List<int>> _floorTiles = new();
    private int _mapWidth, _mapHeight, _tileWidth = 16, _tileHeight = 16;
    private Vector2 _cameraPosition;
    private Rectangle _mapBounds;

    private const int PLAYER_SIZE = 16;

    public event Action<IScene, Vector2?>? OnRequestSceneChange;

    public ExteriorScene(GraphicsDevice graphicsDevice, InputManager input)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
    }

    public void LoadContent(ContentManager content, Vector2? spawnPoint = null)
    {
        _tileset = content.Load<Texture2D>("Sprites/tileset-16x16");
        LoadTiledMap("Content/Maps/exterior.tmx");
        _mapBounds = new Rectangle(0, 0, _mapWidth * _tileWidth, _mapHeight * _tileHeight);

        _collisionSystem = new CollisionSystem();
        LoadCollisionsFromMap("Content/Maps/exterior.tmx", _collisionSystem);
        LoadTriggersFromMap("Content/Maps/exterior.tmx", _collisionSystem);

        var startPos = spawnPoint ?? new Vector2(200, 60);
        _player = new Player(_input, startPos);
        _player.LoadContent(content);

        _interactionManager = new InteractionManager();
        _interactionManager.RegisterTrigger("wejscie_do_browaru",
            () => OnRequestSceneChange?.Invoke(
                new BreweryScene(_graphicsDevice, _input),
                new Vector2(200, 340))); // near exit in brewery
        _interactionManager.RegisterTrigger("wejscie_do_pubu",
            () => OnRequestSceneChange?.Invoke(
                new PubScene(_graphicsDevice, _input, content),
                new Vector2(180, 230))); // inside pub near entrance

        _collisionSystem.OnTriggerEnter += _interactionManager.HandleTriggerEnter;
        _collisionSystem.OnTriggerExit += _interactionManager.HandleTriggerExit;

        UpdateCamera();
    }

    private void LoadTiledMap(string path)
    {
        try
        {
            var doc = XDocument.Load(path);
            var map = doc.Root;
            _mapWidth = int.Parse(map?.Attribute("width")?.Value ?? "30");
            _mapHeight = int.Parse(map?.Attribute("height")?.Value ?? "10");
            _tileWidth = int.Parse(map?.Attribute("tilewidth")?.Value ?? "16");
            _tileHeight = int.Parse(map?.Attribute("tileheight")?.Value ?? "16");
            var floorLayer = map?.Elements().FirstOrDefault(e => e.Name.LocalName == "layer" && e.Attribute("name")?.Value == "Floor");
            if (floorLayer != null)
            {
                var data = floorLayer.Elements().FirstOrDefault(e => e.Name.LocalName == "data");
                if (data != null)
                {
                    var ids = data.Value.Trim().Split(',');
                    for (int y = 0; y < _mapHeight; y++)
                    {
                        _floorTiles.Add(new List<int>());
                        for (int x = 0; x < _mapWidth; x++)
                        {
                            int idx = y * _mapWidth + x;
                            _floorTiles[y].Add(idx < ids.Length && int.TryParse(ids[idx].Trim(), out int id) ? id : 0);
                        }
                    }
                }
            }
        }
        catch (Exception ex) { Console.WriteLine($"[ExteriorScene] Map load error: {ex.Message}"); }
    }

    private static void LoadCollisionsFromMap(string path, CollisionSystem cs)
    {
        try
        {
            var doc = XDocument.Load(path);
            var group = doc.Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "objectgroup" && e.Attribute("name")?.Value == "Collision");
            if (group == null) return;
            foreach (var obj in group.Elements().Where(e => e.Name.LocalName == "object"))
                cs.AddWall(new Rectangle(
                    int.Parse(obj.Attribute("x")?.Value ?? "0"),
                    int.Parse(obj.Attribute("y")?.Value ?? "0"),
                    int.Parse(obj.Attribute("width")?.Value ?? "16"),
                    int.Parse(obj.Attribute("height")?.Value ?? "16")));
        }
        catch (Exception ex) { Console.WriteLine($"[ExteriorScene] Collision load error: {ex.Message}"); }
    }

    private static void LoadTriggersFromMap(string path, CollisionSystem cs)
    {
        try
        {
            var doc = XDocument.Load(path);
            var group = doc.Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "objectgroup" && e.Attribute("name")?.Value == "Triggers");
            if (group == null) return;
            foreach (var obj in group.Elements().Where(e => e.Name.LocalName == "object"))
                cs.AddTrigger(
                    obj.Attribute("name")?.Value ?? "unnamed",
                    new Rectangle(
                        int.Parse(obj.Attribute("x")?.Value ?? "0"),
                        int.Parse(obj.Attribute("y")?.Value ?? "0"),
                        int.Parse(obj.Attribute("width")?.Value ?? "16"),
                        int.Parse(obj.Attribute("height")?.Value ?? "16")));
        }
        catch (Exception ex) { Console.WriteLine($"[ExteriorScene] Trigger load error: {ex.Message}"); }
    }

    public void Update(GameTime gameTime)
    {
        if (_player == null || _collisionSystem == null) return;
        var dir = _input.GetMovementVector();
        var newPos = _player.Position + dir * 150f * (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (!_collisionSystem.CheckCollision(new Rectangle((int)newPos.X, (int)newPos.Y, PLAYER_SIZE, PLAYER_SIZE)))
            _player.Position = newPos;
        _collisionSystem.UpdateTriggers(_player.GetBounds());
        UpdateCamera();
    }

    private void UpdateCamera()
    {
        if (_player == null) return;
        var vw = _graphicsDevice.Viewport.Width;
        var vh = _graphicsDevice.Viewport.Height;
        _cameraPosition = _player.Position + new Vector2(8, 8) - new Vector2(vw / 2f, vh / 2f);
        _cameraPosition.X = MathHelper.Clamp(_cameraPosition.X, 0, Math.Max(0, _mapBounds.Width - vw));
        _cameraPosition.Y = MathHelper.Clamp(_cameraPosition.Y, 0, Math.Max(0, _mapBounds.Height - vh));
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (_tileset == null || _player == null) return;
        var cam = Matrix.CreateTranslation(-_cameraPosition.X, -_cameraPosition.Y, 0);
        spriteBatch.Begin(transformMatrix: cam, samplerState: SamplerState.PointClamp);
        for (int y = 0; y < _floorTiles.Count; y++)
            for (int x = 0; x < _floorTiles[y].Count; x++)
            {
                int tid = _floorTiles[y][x];
                if (tid <= 0) continue;
                int ti = tid - 1;
                int tpr = _tileset.Width / _tileWidth;
                spriteBatch.Draw(_tileset,
                    new Rectangle(x * _tileWidth, y * _tileHeight, _tileWidth, _tileHeight),
                    new Rectangle((ti % tpr) * _tileWidth, (ti / tpr) * _tileHeight, _tileWidth, _tileHeight),
                    Color.White);
            }
        _player.Draw(spriteBatch);
        spriteBatch.End();
    }

    public void Unload()
    {
        if (_collisionSystem != null && _interactionManager != null)
        {
            _collisionSystem.OnTriggerEnter -= _interactionManager.HandleTriggerEnter;
            _collisionSystem.OnTriggerExit -= _interactionManager.HandleTriggerExit;
        }
        _tileset?.Dispose();
    }
}
```

- [ ] **Step 4: Build — ExteriorScene references PubScene, so create PubScene stub first**

Create `BreweryGame/Scenes/PubScene.cs` stub:
```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Core;

namespace BreweryGame.Scenes;

public class PubScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;
    private readonly ContentManager _content;

    public event Action<IScene, Vector2?>? OnRequestSceneChange;

    public PubScene(GraphicsDevice graphicsDevice, InputManager input, ContentManager content)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
        _content = content;
    }

    public void LoadContent(ContentManager content, Vector2? spawnPoint = null) { }
    public void Update(GameTime gameTime) { }
    public void Draw(SpriteBatch spriteBatch) { }
    public void Unload() { }
}
```

```bash
dotnet build
```
Expected: 0 errors.

- [ ] **Step 5: Run tests**

```bash
dotnet test
```
Expected: 30/30 PASS.

- [ ] **Step 6: Commit**

```bash
git add BreweryGame/Content/Maps/exterior.tmx BreweryGame/Scenes/ExteriorScene.cs BreweryGame/Scenes/PubScene.cs BreweryGame/BreweryGame.csproj
git commit -m "feat: add exterior.tmx, full ExteriorScene with transitions, PubScene stub"
```

---

## Task 11: pub.tmx + PubScene (full implementation)

**Files:**
- Create: `BreweryGame/Content/Maps/pub.tmx`
- Modify: `BreweryGame/Scenes/PubScene.cs`
- Modify: `BreweryGame/BreweryGame.csproj`

- [ ] **Step 1: Create pub.tmx**

```xml
<?xml version="1.0" encoding="UTF-8"?>
<map version="1.10" tiledversion="1.10.2" orientation="orthogonal" renderorder="right-down"
     width="25" height="18" tilewidth="16" tileheight="16" infinite="0"
     nextlayerid="3" nextobjectid="5">
 <tileset firstgid="1" name="brewery" tilewidth="16" tileheight="16" tilecount="256" columns="16">
  <image source="tileset-16x16.png" width="256" height="256"/>
 </tileset>
 <layer id="1" name="Floor" width="25" height="18">
  <data encoding="csv">
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,
1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1
  </data>
 </layer>
 <objectgroup id="2" name="Collision">
  <object id="1" x="0" y="0" width="400" height="16"/>
  <object id="2" x="0" y="272" width="400" height="16"/>
  <object id="3" x="0" y="0" width="16" height="288"/>
  <object id="4" x="384" y="0" width="16" height="288"/>
  <object id="5" x="0" y="48" width="400" height="16"/>
 </objectgroup>
 <objectgroup id="3" name="Triggers">
  <object id="6" name="barman_zone" x="80" y="64" width="240" height="48"/>
  <object id="7" name="wyjscie_z_pubu" x="160" y="248" width="80" height="24"/>
 </objectgroup>
</map>
```

- [ ] **Step 2: Add pub.tmx to BreweryGame.csproj**

```xml
<None Update="Content\Maps\pub.tmx">
  <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
</None>
```

- [ ] **Step 3: Implement PubScene.cs (replace stub)**

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Core;
using BreweryGame.Entities.NPCs;
using BreweryGame.UI;

namespace BreweryGame.Scenes;

public class PubScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;
    private readonly ContentManager _sharedContent;

    private CollisionSystem? _collisionSystem;
    private Player? _player;
    private Texture2D? _tileset;
    private Barman? _barman;
    private DialogManager? _dialogManager;
    private InteractionManager? _interactionManager;
    private PanelManager? _panelManager;

    private List<List<int>> _floorTiles = new();
    private int _mapWidth, _mapHeight, _tileWidth = 16, _tileHeight = 16;
    private Vector2 _cameraPosition;
    private Rectangle _mapBounds;
    private const int PLAYER_SIZE = 16;

    public event Action<IScene, Vector2?>? OnRequestSceneChange;

    public PubScene(GraphicsDevice graphicsDevice, InputManager input, ContentManager content)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
        _sharedContent = content;
    }

    public void LoadContent(ContentManager content, Vector2? spawnPoint = null)
    {
        _tileset = content.Load<Texture2D>("Sprites/tileset-16x16");
        LoadTiledMap("Content/Maps/pub.tmx");
        _mapBounds = new Rectangle(0, 0, _mapWidth * _tileWidth, _mapHeight * _tileHeight);

        _collisionSystem = new CollisionSystem();
        LoadObjects("Content/Maps/pub.tmx", _collisionSystem);

        var startPos = spawnPoint ?? new Vector2(180, 220);
        _player = new Player(_input, startPos);
        _player.LoadContent(content);

        _barman = new Barman(new Vector2(180, 32));
        _barman.LoadContent(content);

        _dialogManager = new DialogManager();
        string barmanJson = System.IO.File.ReadAllText("Content/Data/barman.json");
        _dialogManager.LoadFromJson(barmanJson);

        _panelManager = new PanelManager(_input);
        _interactionManager = new InteractionManager();

        _interactionManager.RegisterTrigger(
            "barman_zone",
            onEnter: () => {
                _dialogManager.StartDialog("barman");
                _panelManager.Open(new DialogPanel(_dialogManager, _input));
            },
            onExit: () => _panelManager.CloseAll()
        );

        _interactionManager.RegisterTrigger(
            "wyjscie_z_pubu",
            onEnter: () => OnRequestSceneChange?.Invoke(
                new ExteriorScene(_graphicsDevice, _input),
                new Vector2(180, 110)) // spawn near pub side in exterior
        );

        _collisionSystem.OnTriggerEnter += _interactionManager.HandleTriggerEnter;
        _collisionSystem.OnTriggerExit += _interactionManager.HandleTriggerExit;
        UpdateCamera();
    }

    private void LoadTiledMap(string path)
    {
        try
        {
            var doc = XDocument.Load(path);
            var map = doc.Root;
            _mapWidth = int.Parse(map?.Attribute("width")?.Value ?? "25");
            _mapHeight = int.Parse(map?.Attribute("height")?.Value ?? "18");
            _tileWidth = int.Parse(map?.Attribute("tilewidth")?.Value ?? "16");
            _tileHeight = int.Parse(map?.Attribute("tileheight")?.Value ?? "16");
            var floorLayer = map?.Elements().FirstOrDefault(e => e.Name.LocalName == "layer" && e.Attribute("name")?.Value == "Floor");
            if (floorLayer != null)
            {
                var data = floorLayer.Elements().FirstOrDefault(e => e.Name.LocalName == "data");
                if (data != null)
                {
                    var ids = data.Value.Trim().Split(',');
                    for (int y = 0; y < _mapHeight; y++)
                    {
                        _floorTiles.Add(new List<int>());
                        for (int x = 0; x < _mapWidth; x++)
                        {
                            int idx = y * _mapWidth + x;
                            _floorTiles[y].Add(idx < ids.Length && int.TryParse(ids[idx].Trim(), out int id) ? id : 0);
                        }
                    }
                }
            }
        }
        catch (Exception ex) { Console.WriteLine($"[PubScene] Map load error: {ex.Message}"); }
    }

    private static void LoadObjects(string path, CollisionSystem cs)
    {
        try
        {
            var doc = XDocument.Load(path);
            var map = doc.Root;
            var collGroup = map?.Elements().FirstOrDefault(e => e.Name.LocalName == "objectgroup" && e.Attribute("name")?.Value == "Collision");
            if (collGroup != null)
                foreach (var obj in collGroup.Elements().Where(e => e.Name.LocalName == "object"))
                    cs.AddWall(new Rectangle(
                        int.Parse(obj.Attribute("x")?.Value ?? "0"), int.Parse(obj.Attribute("y")?.Value ?? "0"),
                        int.Parse(obj.Attribute("width")?.Value ?? "16"), int.Parse(obj.Attribute("height")?.Value ?? "16")));
            var trigGroup = map?.Elements().FirstOrDefault(e => e.Name.LocalName == "objectgroup" && e.Attribute("name")?.Value == "Triggers");
            if (trigGroup != null)
                foreach (var obj in trigGroup.Elements().Where(e => e.Name.LocalName == "object"))
                    cs.AddTrigger(obj.Attribute("name")?.Value ?? "unnamed",
                        new Rectangle(
                            int.Parse(obj.Attribute("x")?.Value ?? "0"), int.Parse(obj.Attribute("y")?.Value ?? "0"),
                            int.Parse(obj.Attribute("width")?.Value ?? "16"), int.Parse(obj.Attribute("height")?.Value ?? "16")));
        }
        catch (Exception ex) { Console.WriteLine($"[PubScene] Objects load error: {ex.Message}"); }
    }

    public void Update(GameTime gameTime)
    {
        if (_player == null || _collisionSystem == null) return;
        var dir = _input.GetMovementVector();
        var newPos = _player.Position + dir * 150f * (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (!_collisionSystem.CheckCollision(new Rectangle((int)newPos.X, (int)newPos.Y, PLAYER_SIZE, PLAYER_SIZE)))
            _player.Position = newPos;
        _collisionSystem.UpdateTriggers(_player.GetBounds());
        _panelManager?.Update(gameTime);
        UpdateCamera();
    }

    private void UpdateCamera()
    {
        if (_player == null) return;
        var vw = _graphicsDevice.Viewport.Width;
        var vh = _graphicsDevice.Viewport.Height;
        _cameraPosition = _player.Position + new Vector2(8, 8) - new Vector2(vw / 2f, vh / 2f);
        _cameraPosition.X = MathHelper.Clamp(_cameraPosition.X, 0, Math.Max(0, _mapBounds.Width - vw));
        _cameraPosition.Y = MathHelper.Clamp(_cameraPosition.Y, 0, Math.Max(0, _mapBounds.Height - vh));
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (_tileset == null || _player == null) return;
        var cam = Matrix.CreateTranslation(-_cameraPosition.X, -_cameraPosition.Y, 0);
        spriteBatch.Begin(transformMatrix: cam, samplerState: SamplerState.PointClamp);
        for (int y = 0; y < _floorTiles.Count; y++)
            for (int x = 0; x < _floorTiles[y].Count; x++)
            {
                int tid = _floorTiles[y][x];
                if (tid <= 0) continue;
                int ti = tid - 1;
                int tpr = _tileset.Width / _tileWidth;
                spriteBatch.Draw(_tileset,
                    new Rectangle(x * _tileWidth, y * _tileHeight, _tileWidth, _tileHeight),
                    new Rectangle((ti % tpr) * _tileWidth, (ti / tpr) * _tileHeight, _tileWidth, _tileHeight),
                    Color.White);
            }
        _barman?.Draw(spriteBatch);
        _player.Draw(spriteBatch);
        spriteBatch.End();
        _panelManager?.Draw(spriteBatch, _graphicsDevice);
    }

    public void Unload()
    {
        if (_collisionSystem != null && _interactionManager != null)
        {
            _collisionSystem.OnTriggerEnter -= _interactionManager.HandleTriggerEnter;
            _collisionSystem.OnTriggerExit -= _interactionManager.HandleTriggerExit;
        }
        _tileset?.Dispose();
        _panelManager?.CloseAll();
    }
}
```

- [ ] **Step 4: Build**

```bash
dotnet build
```
Expected: 0 errors.

- [ ] **Step 5: Run tests**

```bash
dotnet test
```
Expected: 30/30 PASS.

- [ ] **Step 6: Commit**

```bash
git add BreweryGame/Content/Maps/pub.tmx BreweryGame/Scenes/PubScene.cs BreweryGame/BreweryGame.csproj
git commit -m "feat: add pub.tmx, full PubScene with Barman NPC, dialog triggers, scene exit"
```

---

## Task 12: Final verification — build, tests, manual play-through

**Files:**
- No new files — verification only

- [ ] **Step 1: Clean build**

```bash
cd F:/Projekty/.claude/worktrees/determined-saha
dotnet clean && dotnet build
```
Expected: 0 errors, 0 warnings.

- [ ] **Step 2: Run all tests**

```bash
dotnet test
```
Expected: **30/30 PASS** (17 original + 6 TankBase + 3 InteractionManager + 4 DialogManager).

- [ ] **Step 3: Smoke test — launch game**

```bash
timeout 8 dotnet run --project BreweryGame/BreweryGame.csproj --no-build 2>&1 | head -20
```
Expected console output:
```
[Map] Loaded: 30x25 tiles, 16x16 pixels
[Collision] Loaded 5 walls
[Triggers] Loaded 6 triggers    ← 3 original + 3 new zones
```

- [ ] **Step 4: Manual verification checklist**

Run `dotnet run` and verify:

| Test | Expected |
|------|----------|
| Game launches | Window opens, brewery map visible |
| Walk to tank zone (fermentor_zone ~50,150) | Colored panel appears at bottom |
| Press `N` in tank zone | State indicator changes color |
| Press `E` | Panel closes |
| Walk to `wyjscie_na_zewnatrz` (~200,360) | Scene changes to exterior (street visible) |
| Walk to pub side trigger (~180,136) | Scene changes to pub interior |
| Walk toward bar counter | Dialog panel appears at bottom |
| Press `1` | Next dialog node shown |
| Press `1`/`2`/`3` to ending | Panel closes |
| Walk to pub exit (~160,248) | Scene changes back to exterior |
| Walk to brewery door (~80,0) | Scene changes back to brewery |

- [ ] **Step 5: Commit final verification**

```bash
git add -A
git commit -m "feat: Plan 3 complete — tanks, NPC dialog, 3-scene navigation, 30 tests passing"
```

---

## Gotcha Notes for Implementers

1. **ExteriorScene passes `ContentManager` to PubScene constructor** — PubScene needs it for `File.ReadAllText` working directory. The shared content is stored as `_sharedContent` but `LoadContent(content)` uses the passed-in content for textures.

2. **BreweryScene references ExteriorScene** — circular dependency between scenes is avoided because each scene creates the *next* scene fresh when transitioning (no shared state between scene instances).

3. **TankBase.LoadContent overload** — concrete classes override with no-arg version that hardcodes the path. The base class version takes an explicit path. Always call the no-arg override from TankManager.

4. **PanelManager second SpriteBatch pass** — `_panelManager?.Draw(spriteBatch, _graphicsDevice)` starts its own `Begin/End` internally. Do NOT call it inside an existing `spriteBatch.Begin/End` block.

5. **IsBlocked and input** — `InputManager.IsBlocked = true` blocks `GetMovementVector()` but NOT `IsPressed()`. Panels handle their own key input directly via `IsPressed()` so `[N]`, `[E]`, `[1]`/`[2]` still work when panel is open.
