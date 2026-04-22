using System;
using System.Collections.Generic;
using System.Xml.Linq;
using System.Linq;
using BreweryGame.Core;
using BreweryGame.Entities;
using BreweryGame.Entities.NPCs;
using BreweryGame.Systems;
using BreweryGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace BreweryGame.Scenes;

/// <summary>
/// TownScene: town map with DostawcaNPC (supplier shop) and KlientNPC (client office).
/// Follows the BreweryScene pattern for Tiled map loading, camera, collision and triggers.
/// </summary>
public class TownScene : IScene
{
    public event Action<IScene, Vector2?>? OnRequestSceneChange;

    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;
    private readonly InventoryManager? _inventory;
    private readonly EconomyManager? _economy;
    private readonly MarketSystem? _market;
    private readonly ContractSystem? _contracts;

    private CollisionSystem? _collisionSystem;
    private Player? _player;
    private Texture2D? _tileset;
    private SpriteFont? _font;
    private Texture2D? _pixel;
    private PanelManager? _panelManager;

    private DostawcaNPC? _dostawca;
    private KlientNPC? _klient;

    // Map data
    private int _mapWidth;
    private int _mapHeight;
    private int _tileWidth;
    private int _tileHeight;
    private List<List<int>> _floorTiles = new();
    private Rectangle _mapBounds;

    // Camera
    private Vector2 _cameraPosition;

    // Player configuration
    private const int PLAYER_SIZE = 16;

    // Interaction hint state
    private string? _activeHint;

    private readonly BreweryLayout _breweryLayout;

    public TownScene(GraphicsDevice graphicsDevice, InputManager input,
        InventoryManager? inventory = null, EconomyManager? economy = null,
        MarketSystem? market = null, ContractSystem? contracts = null,
        BreweryLayout? breweryLayout = null)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
        _inventory = inventory;
        _economy = economy;
        _market = market;
        _contracts = contracts;
        _breweryLayout = breweryLayout ?? new BreweryLayout();
        _cameraPosition = Vector2.Zero;
    }

    public void LoadContent(ContentManager content, Vector2? spawnPoint = null)
    {
        _tileset = content.Load<Texture2D>("Sprites/tileset-16x16");
        _font = content.Load<SpriteFont>("Fonts/default");

        LoadTiledMap("Content/Maps/town.tmx");
        _mapBounds = new Rectangle(0, 0, _mapWidth * _tileWidth, _mapHeight * _tileHeight);

        _collisionSystem = new CollisionSystem();
        LoadCollisionsFromMap();
        LoadTriggersFromMap();

        // Create player — spawn at top-center or provided spawn point
        var spawn = spawnPoint ?? new Vector2(300, 40);
        _player = new Player(_input, spawn);
        _player.LoadContent(content);

        // Create NPCs with placeholder sprites
        _dostawca = new DostawcaNPC(new Vector2(80, 300));
        _dostawca.LoadContent(content, "Sprites/player");

        _klient = new KlientNPC(new Vector2(350, 300));
        _klient.LoadContent(content, "Sprites/player");

        // Wire trigger callbacks
        _collisionSystem.OnTriggerEnter += HandleTriggerEnter;
        _collisionSystem.OnTriggerExit += HandleTriggerExit;

        _panelManager = new PanelManager(_input);

        UpdateCamera();
    }

    private void HandleTriggerEnter(string triggerId)
    {
        switch (triggerId)
        {
            case "wyjscie_z_miasta":
                OnRequestSceneChange?.Invoke(
                    new ExteriorScene(_graphicsDevice, _input, _inventory, _economy, _market, _contracts, _breweryLayout),
                    new Vector2(200, 100));
                break;

            case "sklep_dostawcy":
                _activeHint = "[E] Sklep";
                break;

            case "biuro_klienta":
                _activeHint = "[E] Biuro";
                break;
        }
    }

    private void HandleTriggerExit(string triggerId)
    {
        if (triggerId is "sklep_dostawcy" or "biuro_klienta")
            _activeHint = null;
    }

    private void LoadTiledMap(string filePath)
    {
        try
        {
            var doc = XDocument.Load(filePath);
            var mapElement = doc.Root;

            if (mapElement == null || mapElement.Name.LocalName != "map")
            {
                Console.WriteLine("[Town] Invalid Tiled map file: root element is not 'map'");
                return;
            }

            _mapWidth  = int.Parse(mapElement.Attribute("width")?.Value  ?? "40");
            _mapHeight = int.Parse(mapElement.Attribute("height")?.Value ?? "30");
            _tileWidth  = int.Parse(mapElement.Attribute("tilewidth")?.Value  ?? "16");
            _tileHeight = int.Parse(mapElement.Attribute("tileheight")?.Value ?? "16");

            Console.WriteLine($"[Town] Map loaded: {_mapWidth}x{_mapHeight} tiles, {_tileWidth}x{_tileHeight}px");

            var floorLayer = mapElement.Elements()
                .FirstOrDefault(e => e.Name.LocalName == "layer" &&
                                     e.Attribute("name")?.Value == "Floor");

            if (floorLayer != null)
                LoadLayerData(floorLayer, _floorTiles);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Town] Failed to load map: {ex.Message}");
        }
    }

    private void LoadLayerData(XElement layer, List<List<int>> tileGrid)
    {
        var dataElement = layer.Elements()
            .FirstOrDefault(e => e.Name.LocalName == "data");
        if (dataElement == null) return;

        var csv = dataElement.Value.Trim();
        var tileIds = csv.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

        tileGrid.Clear();

        for (int y = 0; y < _mapHeight; y++)
        {
            tileGrid.Add(new List<int>());
            for (int x = 0; x < _mapWidth; x++)
            {
                int index = y * _mapWidth + x;
                if (index < tileIds.Length && int.TryParse(tileIds[index].Trim(), out int id))
                    tileGrid[y].Add(id);
                else
                    tileGrid[y].Add(0);
            }
        }
    }

    private void LoadCollisionsFromMap()
    {
        if (_collisionSystem == null) return;

        try
        {
            var doc = XDocument.Load("Content/Maps/town.tmx");
            var mapElement = doc.Root;

            var collisionGroup = mapElement?.Elements()
                .FirstOrDefault(e => e.Name.LocalName == "objectgroup" &&
                                     e.Attribute("name")?.Value == "Collision");

            if (collisionGroup == null)
            {
                Console.WriteLine("[Town] No Collision object group found");
                return;
            }

            foreach (var obj in collisionGroup.Elements().Where(e => e.Name.LocalName == "object"))
            {
                int x      = int.Parse(obj.Attribute("x")?.Value      ?? "0");
                int y      = int.Parse(obj.Attribute("y")?.Value      ?? "0");
                int width  = int.Parse(obj.Attribute("width")?.Value  ?? "16");
                int height = int.Parse(obj.Attribute("height")?.Value ?? "16");

                _collisionSystem.AddWall(new Rectangle(x, y, width, height));
            }

            Console.WriteLine($"[Town] Loaded {_collisionSystem.GetWallCount()} collision walls");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Town] Failed to load collisions: {ex.Message}");
        }
    }

    private void LoadTriggersFromMap()
    {
        if (_collisionSystem == null) return;

        try
        {
            var doc = XDocument.Load("Content/Maps/town.tmx");
            var mapElement = doc.Root;

            var triggersGroup = mapElement?.Elements()
                .FirstOrDefault(e => e.Name.LocalName == "objectgroup" &&
                                     e.Attribute("name")?.Value == "Triggers");

            if (triggersGroup == null)
            {
                Console.WriteLine("[Town] No Triggers object group found");
                return;
            }

            foreach (var obj in triggersGroup.Elements().Where(e => e.Name.LocalName == "object"))
            {
                string name = obj.Attribute("name")?.Value ?? "unnamed_trigger";
                int x      = int.Parse(obj.Attribute("x")?.Value      ?? "0");
                int y      = int.Parse(obj.Attribute("y")?.Value      ?? "0");
                int width  = int.Parse(obj.Attribute("width")?.Value  ?? "16");
                int height = int.Parse(obj.Attribute("height")?.Value ?? "16");

                _collisionSystem.AddTrigger(name, new Rectangle(x, y, width, height));
            }

            Console.WriteLine($"[Town] Loaded {_collisionSystem.GetTriggerCount()} triggers");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Town] Failed to load triggers: {ex.Message}");
        }
    }

    public void Update(GameTime gameTime)
    {
        if (_player is null || _collisionSystem is null)
            return;

        var direction = _input.GetMovementVector();
        var speed = 150f;
        var delta = (float)gameTime.ElapsedGameTime.TotalSeconds;

        var newPos = _player.Position + direction * speed * delta;
        var playerBounds = new Rectangle((int)newPos.X, (int)newPos.Y, PLAYER_SIZE, PLAYER_SIZE);

        if (!_collisionSystem.CheckCollision(playerBounds))
            _player.Update(gameTime);

        var currentBounds = new Rectangle((int)_player.Position.X, (int)_player.Position.Y,
                                          PLAYER_SIZE, PLAYER_SIZE);
        _collisionSystem.UpdateTriggers(currentBounds);

        // Handle E-key interaction for shop / client triggers
        if (_activeHint != null && _input.IsPressed(Keys.E))
        {
            if (_activeHint == "[E] Sklep")
            {
                if (_inventory != null && _economy != null && _market != null)
                    _panelManager?.Open(new ShopPanel(_inventory, _economy, _market, _input, _font));
                else
                    Console.WriteLine("[Town] Shop panel NOT opened - missing dependencies");
            }
            else if (_activeHint == "[E] Biuro")
            {
                Console.WriteLine($"[Town] Attempting to open ClientPanel. Inventory={_inventory != null}, Economy={_economy != null}, Market={_market != null}, Contracts={_contracts != null}");
                if (_inventory != null && _economy != null && _market != null && _contracts != null)
                {
                    _panelManager?.Open(new ClientPanel(_inventory, _economy, _market, _contracts, _input, _font));
                    Console.WriteLine("[Town] ClientPanel opened successfully");
                }
                else
                    Console.WriteLine("[Town] ClientPanel NOT opened - missing dependencies");
            }
        }

        _panelManager?.Update(gameTime);

        UpdateCamera();
    }

    private void UpdateCamera()
    {
        if (_player is null) return;

        var viewportWidth  = _graphicsDevice.Viewport.Width;
        var viewportHeight = _graphicsDevice.Viewport.Height;

        _cameraPosition = _player.Position + new Vector2(8, 8)
                          - new Vector2(viewportWidth / 2f, viewportHeight / 2f);

        _cameraPosition.X = MathHelper.Clamp(_cameraPosition.X, 0, _mapBounds.Width  - viewportWidth);
        _cameraPosition.Y = MathHelper.Clamp(_cameraPosition.Y, 0, _mapBounds.Height - viewportHeight);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (_tileset is null || _player is null)
            return;

        _pixel ??= CreatePixel();

        var cameraMatrix = Matrix.CreateTranslation(-_cameraPosition.X, -_cameraPosition.Y, 0);

        spriteBatch.Begin(transformMatrix: cameraMatrix, samplerState: SamplerState.PointClamp);

        DrawTileLayer(_floorTiles, spriteBatch);

        _dostawca?.Draw(spriteBatch);
        _klient?.Draw(spriteBatch);

        _player.Draw(spriteBatch);

        // Draw interaction hint near the relevant NPC
        if (_font != null && _activeHint != null)
        {
            Vector2 hintPos = _activeHint == "[E] Sklep"
                ? new Vector2(60, 280)
                : new Vector2(330, 280);

            spriteBatch.DrawString(_font, _activeHint, hintPos, Color.Yellow);
        }

        spriteBatch.End();

        // Draw UI panels (screen-space, no camera)
        _panelManager?.Draw(spriteBatch, _graphicsDevice);
    }

    private void DrawTileLayer(List<List<int>> tileGrid, SpriteBatch spriteBatch)
    {
        if (_tileset is null) return;

        for (int y = 0; y < tileGrid.Count; y++)
        {
            for (int x = 0; x < tileGrid[y].Count; x++)
            {
                int tileId = tileGrid[y][x];
                if (tileId > 0)
                {
                    int tileIndex = tileId - 1;
                    int tilesPerRow = _tileset.Width / _tileWidth;

                    int tileIndexX = tileIndex % tilesPerRow;
                    int tileIndexY = tileIndex / tilesPerRow;

                    var sourceRect = new Rectangle(
                        tileIndexX * _tileWidth,
                        tileIndexY * _tileHeight,
                        _tileWidth,
                        _tileHeight);

                    var destRect = new Rectangle(
                        x * _tileWidth,
                        y * _tileHeight,
                        _tileWidth,
                        _tileHeight);

                    spriteBatch.Draw(_tileset, destRect, sourceRect, Color.White);
                }
            }
        }
    }

    private Texture2D CreatePixel()
    {
        var t = new Texture2D(_graphicsDevice, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }

    public void Unload()
    {
        if (_collisionSystem != null)
        {
            _collisionSystem.OnTriggerEnter -= HandleTriggerEnter;
            _collisionSystem.OnTriggerExit  -= HandleTriggerExit;
        }
        _collisionSystem?.Clear();
    }
}
