# Plan 3 Design Spec: Tank Entities & NPC Interaction

**Date:** 2026-04-17  
**Status:** Approved  
**Builds on:** Plan 1 (SceneManager, InputManager, Player), Plan 2 (Tiled map, camera, CollisionSystem)

---

## 1. Goals

Transform the static brewery map into an interactive environment:

- Four tank entities on the brewery map with full state machines
- Player interacts with tanks via trigger zones — opens a status panel
- Three small focused scenes: `BreweryScene` → `ExteriorScene` → `PubScene`
- Barman NPC in `PubScene` with branching dialog (positive/neutral/negative endings)
- All state transitions manual (player-driven) — no timers in Plan 3

---

## 2. Architecture

### 2.1 Component Overview

```
Game1
  └── SceneManager
        ├── BreweryScene      (existing, extended)
        │     ├── CollisionSystem  (existing)
        │     ├── Player           (existing)
        │     ├── TankManager      (NEW)
        │     ├── InteractionManager (NEW)
        │     └── PanelManager     (NEW)
        ├── ExteriorScene     (NEW — small transition map)
        └── PubScene          (NEW — pub interior with Barman)
              ├── CollisionSystem
              ├── Player
              ├── Barman NPC
              ├── InteractionManager
              └── PanelManager
```

### 2.2 New File Structure

```
BreweryGame/
├── Entities/
│   ├── Tanks/
│   │   ├── ITank.cs
│   │   ├── TankState.cs
│   │   ├── TankBase.cs
│   │   ├── Fermentator.cs
│   │   ├── Kettle.cs
│   │   ├── MashTun.cs
│   │   ├── BrightBeerTank.cs
│   │   └── TankRenderer.cs
│   └── NPCs/
│       ├── NPC.cs
│       ├── Barman.cs
│       └── DialogTree.cs
├── Core/
│   ├── InteractionManager.cs
│   ├── DialogManager.cs
│   └── TankManager.cs
├── UI/
│   ├── IPanel.cs
│   ├── TankPanel.cs
│   ├── DialogPanel.cs
│   └── PanelManager.cs
├── Scenes/
│   ├── ExteriorScene.cs     (NEW)
│   └── PubScene.cs          (NEW)
└── Content/
    ├── Maps/
    │   ├── exterior.tmx      (NEW, ~30×10 tiles)
    │   └── pub.tmx           (NEW, ~25×18 tiles)
    ├── Sprites/
    │   ├── Tanks/
    │   │   ├── fermentator.png   (32×32)
    │   │   ├── kettle.png        (32×32)
    │   │   ├── mash-tun.png      (32×32)
    │   │   └── bright-beer-tank.png (32×32)
    │   └── NPCs/
    │       └── barman.png        (16×32 — stoi w miejscu)
    └── Data/
        └── barman.json
```

### 2.3 SceneManager Extension

Current signature:
```csharp
SetScene(IScene scene, ContentManager content)
```

Extended:
```csharp
SetScene(IScene scene, ContentManager content, Vector2? spawnPoint = null)
```

`IScene.LoadContent` signature extended to accept optional spawn point:
```csharp
void LoadContent(ContentManager content, Vector2? spawnPoint = null)
```

---

## 3. Tank System

### 3.1 TankState Enum

```csharp
public enum TankState
{
    Empty,       // szary tint
    Preparing,   // jasnoszary + pulsująca ikonka ⚙
    Brewing,     // pomarańczowy + ikonka 🔥
    Fermenting,  // niebieski + ikonka 🧫
    Ready,       // zielony + ikonka ✓
    Cleaning     // biały + ikonka ∿
}
```

Przejścia tylko w przód: `Empty → Preparing → Brewing → Fermenting → Ready → Cleaning → Empty`

### 3.2 ITank Interface

```csharp
public interface ITank
{
    string Name { get; }
    TankState State { get; }
    string Contents { get; set; }     // "Porter Ale", "" gdy pusty
    float CapacityLiters { get; }
    float CurrentLiters { get; set; }
    void AdvanceState();              // ręczne przejście
    Rectangle GetBounds();            // pozycja na mapie
}
```

### 3.3 TankBase

Abstrakcyjna klasa z:
- `Vector2 Position` (ustawiana przez konkretną klasę na podstawie pozycji trigger zone)
- `Texture2D Sprite`
- `void LoadContent(ContentManager content)`
- `void Draw(SpriteBatch spriteBatch)` — deleguje do `TankRenderer`

Konkretne klasy tylko deklarują pojemność i nazwę:

| Klasa            | Pojemność | Trigger zone       |
|------------------|-----------|--------------------|
| `Fermentator`    | 30L       | `fermentor_zone`   |
| `Kettle`         | 20L       | `kettle_zone`      |
| `MashTun`        | 25L       | (dodać do brewery.tmx) |
| `BrightBeerTank` | 40L       | (dodać do brewery.tmx) |

### 3.4 TankRenderer

Bezstanowa klasa renderująca:
- Rysuje sprite 32×32 z tint kolorem per `TankState`
- Rysuje ikonkę stanu (4×4px kolorowa kropka) nad tankiem — górny-prawy narożnik
- Żadnego stanu biznesowego

### 3.5 TankManager

```csharp
public class TankManager
{
    public void Add(ITank tank, string triggerZoneId)
    public ITank? GetByZone(string triggerZoneId)
    public void LoadContent(ContentManager content)
    public void Draw(SpriteBatch spriteBatch)
}
```

---

## 4. Sceny zewnętrzne

### 4.1 ExteriorScene

Mała mapa `exterior.tmx` (~30×10 kafli = 480×160px):

```
[fasada browaru         ] [chodnik]
[============ ULICA ============]
[fasada pubu            ] [chodnik]
```

Triggery w `exterior.tmx`:
- `wejscie_do_browaru` — dolna część fasady browaru → `SetScene(BreweryScene)`
- `wejscie_do_pubu` — górna część fasady pubu → `SetScene(PubScene)`

Brak tanków, brak NPC — czysta mapa przejściowa.

### 4.2 PubScene

Mapa `pub.tmx` (~25×18 kafli = 400×288px):

```
[bar / lada             ]
[barman_zone            ]
[stoliki                ]
[wyjście na ulicę       ]
```

Triggery w `pub.tmx`:
- `barman_zone` — strefa przed ladą → otwiera `DialogPanel`
- `wyjscie_z_pubu` → `SetScene(ExteriorScene)`

### 4.3 Przejście scen

```
BreweryScene
  trigger "wyjscie_na_zewnatrz"
    → SetScene(ExteriorScene, spawnPoint: przed_browarem)

ExteriorScene
  trigger "wejscie_do_browaru"
    → SetScene(BreweryScene, spawnPoint: przy_wyjsciu)
  trigger "wejscie_do_pubu"
    → SetScene(PubScene, spawnPoint: przy_wejsciu)

PubScene
  trigger "wyjscie_z_pubu"
    → SetScene(ExteriorScene, spawnPoint: przed_pubem)
  trigger "barman_zone"
    → DialogManager.StartDialog("barman")
```

---

## 5. Dialog System

### 5.1 Format JSON

```json
{
  "npc_id": "barman",
  "nodes": {
    "start": {
      "text": "Co mogę podać? Słyszałem że warzysz coś nowego...",
      "responses": [
        { "text": "Mam świeży porter",    "next": "pozytywna" },
        { "text": "Jeszcze nie gotowe",   "next": "neutralna" },
        { "text": "Nie twój interes",     "next": "negatywna" }
      ]
    },
    "pozytywna": {
      "text": "O, porter! Dam znać stałym bywalcom. Wpadnij jak będziesz miał partię.",
      "ending": "positive"
    },
    "neutralna": {
      "text": "Rozumiem. Daj znać jak będziesz gotowy — tu zawsze jest zapotrzebowanie.",
      "ending": "neutral"
    },
    "negatywna": {
      "text": "Okej, okej... zapomnij że pytałem. Nara.",
      "ending": "negative"
    }
  }
}
```

`ending` obecny → node końcowy. Typ zakończenia: `positive | neutral | negative`.

### 5.2 DialogManager API

```csharp
public class DialogManager
{
    public void LoadDialogs(string dataPath)           // ładuje wszystkie JSON
    public void StartDialog(string npcId)              // zaczyna od node "start"
    public DialogNode CurrentNode { get; }
    public bool IsActive { get; }
    public void SelectResponse(int index)              // wybiera odpowiedź gracza
    public event Action<string>? OnDialogEnded        // param: "positive"|"neutral"|"negative"
}
```

### 5.3 DialogPanel (bottom bar)

Rysowany przez `PanelManager.Draw()` na wierzchu wszystkiego (po `spriteBatch.End()` sceny):

```
┌──────────────────────────────────────────────────────┐
│ [portret 32×32] Barman Zbyszek                       │
│                "Co mogę podać? Słyszałem że..."      │
│  [1] Mam świeży porter   [2] Jeszcze nie   [Esc] Wyjdź │
└──────────────────────────────────────────────────────┘
```

Wysokość: ~80px na dole ekranu. Gra widoczna w tle (pass-through renderowanie).  
Klawisze: `1`/`2`/`3` wybierają odpowiedź, `Esc` zamyka (przerywa dialog).

---

## 6. Panel Tanku

```
┌─────────────────────────────┐
│ ⚗ Fermentator #1            │
├─────────────────────────────┤
│ Stan:      Fermentuje (4/6) │
│ Zawartość: Porter Ale       │
│ Objętość:  25L / 30L        │
│ Postęp:    ████████░░ 60%   │ ← wizualny pasek (stan w cyklu)
│ Ostatnia zmiana: 16.04      │
├─────────────────────────────┤
│ [N] Następny etap  [E] Zamknij │
└─────────────────────────────┘
```

`[N] Następny etap` — wywołuje `tank.AdvanceState()` i odświeża panel.  
Panel zamyka się automatycznie gdy gracz wychodzi z trigger zone (`OnTriggerExit`).

---

## 7. Interaction Flow

### Interakcja z tankiem

```
CollisionSystem.OnTriggerEnter("fermentor_zone")
  → InteractionManager.HandleTrigger("fermentor_zone")
  → TankManager.GetByZone("fermentor_zone") → Fermentator
  → PanelManager.Open(new TankPanel(fermentator))

Gracz klika [N]
  → TankPanel.OnNextStage()
  → fermentator.AdvanceState()
  → TankPanel odświeża UI

CollisionSystem.OnTriggerExit("fermentor_zone")
  → InteractionManager.HandleTriggerExit("fermentor_zone")
  → PanelManager.CloseAll()
```

### Interakcja z NPC

```
CollisionSystem.OnTriggerEnter("barman_zone")
  → InteractionManager.HandleTrigger("barman_zone")
  → DialogManager.StartDialog("barman")
  → PanelManager.Open(new DialogPanel(dialogManager))

Gracz naciska [1]
  → DialogPanel.OnKeyPress(Keys.D1)
  → DialogManager.SelectResponse(0)
  → Jeśli ending → PanelManager.CloseAll() + OnDialogEnded fires
  → Jeśli nie → DialogPanel odświeża tekst i opcje
```

---

## 8. UI Architecture

```csharp
public interface IPanel
{
    void Update(GameTime gameTime)
    void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    bool IsOpen { get; }
    void Close()
}

public class PanelManager
{
    public void Open(IPanel panel)
    public void CloseAll()
    public void Update(GameTime gameTime)
    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    public bool HasOpenPanel { get; }
}
```

`PanelManager.Draw()` wywoływane przez `Game1.Draw()` po `scene.Draw()`, w osobnym `spriteBatch.Begin()` / `spriteBatch.End()` bez matrix kamery — UI zawsze w screen-space.  
Gdy panel jest otwarty: `scene.Update()` nadal działa (kamera, triggery), ale ruch gracza zablokowany — `PanelManager` ustawia `InputManager.IsBlocked = true` przy `Open()` i `false` przy `CloseAll()`.

---

## 9. Zmiany w istniejących plikach

| Plik | Zmiana |
|------|--------|
| `SceneManager.cs` | Dodać `spawnPoint` do `SetScene()` |
| `IScene.cs` | `LoadContent(ContentManager, Vector2? spawnPoint)` |
| `BreweryScene.cs` | Dodać `TankManager`, `InteractionManager`, `PanelManager` |
| `InputManager.cs` | Dodać `bool IsBlocked { get; set; }` — `GetMovementVector()` zwraca `Vector2.Zero` gdy `true` |
| `brewery.tmx` | Dodać 3 nowe trigger zones: `wyjscie_na_zewnatrz` (wyjście z browaru), `mashtun_zone`, `bright_beer_zone` |
| `Game1.cs` | Bez zmian |

---

## 10. Testing Strategy

### Unit Tests (bez GraphicsDevice)

**TankBaseTests.cs** (6 testów):
- `Tank_NewInstance_HasEmptyState`
- `Tank_AdvanceState_MovesFromEmptyToPreparing`
- `Tank_AdvanceState_CompletesFullCycle` (6 kroków → Empty)
- `Tank_AdvanceState_FromReady_GoesToCleaning`
- `Tank_AdvanceState_FromCleaning_GoesToEmpty`
- `Tank_AdvanceState_SetsContentsEmptyAfterCleaning`

**DialogManagerTests.cs** (4 testy):
- `DialogManager_StartDialog_LoadsStartNode`
- `DialogManager_SelectResponse_MovesToNextNode`
- `DialogManager_ReachEnding_IsActiveIsFalse`
- `DialogManager_ReachPositiveEnding_FiresCorrectEvent`

**InteractionManagerTests.cs** (3 testy):
- `InteractionManager_KnownTrigger_OpensPanelForTank`
- `InteractionManager_UnknownTrigger_IsIgnored`
- `InteractionManager_TriggerExit_ClosesPanel`

---

## 11. Not in Scope (Plan 3)

- Timery warzenia (Plan 4 — system czasu)
- Zakup tanków / ulepszenia (Plan 4+)
- Zapis stanu tanków do pliku (Plan 5+)
- Animacje sprite'ów (Plan 5+)
- Więcej NPC (Plan 4+)
- Ekwipunek / składniki (Plan 6+)
- Efekty dialogów na gameplay (reputacja, ceny — Plan 8+)
