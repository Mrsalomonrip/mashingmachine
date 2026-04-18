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
    private readonly Func<IScene>? _returnSceneFactory;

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
                      string layoutPath,
                      Func<IScene>? returnSceneFactory = null)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
        _economy = economy ?? new EconomyManager();
        _xp = xp ?? new ExperienceManager();
        _registry = registry;
        _buildingSystem = buildingSystem;
        _layoutPath = layoutPath;
        _returnSceneFactory = returnSceneFactory;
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
        spriteBatch.DrawString(_font!, "[ESC] Wyjdz  [U] Ulepsz pomieszczenie  [Arrows] Sklep  [Enter] Wybierz",
            new Vector2(8, 4), Color.LightGray);
        spriteBatch.DrawString(_font!,
            $"${_economy.Wallet:F0} zl   {_xp.TotalXp} XP ({_xp.LevelLabel})   Pomieszczenie: {_buildingSystem.CurrentRoom.Name}",
            new Vector2(8, 22), Color.White);

        // Upgrade hint
        var nextRoom = GetNextRoom();
        if (nextRoom != null)
        {
            bool canUpgrade = _xp.IsEquipmentUnlocked(nextRoom.XpRequired) && _economy.Wallet >= nextRoom.Cost;
            var hint = $"[U] -> {nextRoom.Name} ({nextRoom.Cost:N0} zl / {nextRoom.XpRequired:N0} XP)";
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
                $"Ustawiasz: {_heldEquipment.Name} ({_heldEquipment.GridW}x{_heldEquipment.GridH}) - LPM aby ustawic, ESC aby anulowac",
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
                spriteBatch.DrawString(_font!, "[M] Przesun    [S] Sprzedaj (50%)", new Vector2(menuRect.X + 4, menuRect.Y + 20), Color.LightYellow);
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
        if (_returnSceneFactory != null)
        {
            OnRequestSceneChange?.Invoke(_returnSceneFactory(), null);
        }
        else
        {
            // Fallback "go back" signal - SceneManager handles null
            OnRequestSceneChange?.Invoke(null!, null);
        }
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
        if (next == null) { ShowStatus("Juz masz najwieksza sale!"); return; }
        if (!_xp.IsEquipmentUnlocked(next.XpRequired))
        { ShowStatus($"Potrzebujesz {next.XpRequired} XP"); return; }
        if (_economy.Wallet < next.Cost)
        { ShowStatus($"Potrzebujesz {next.Cost:N0} zl"); return; }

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
