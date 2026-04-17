using System;
using System.Collections.Generic;
using System.Xml.Linq;
using System.Linq;
using BreweryGame.Core;
using BreweryGame.Entities;
using BreweryGame.Entities.Tanks;
using BreweryGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Scenes;

/// <summary>
/// BreweryScene integrates:
/// - Tiled map loading from brewery.tmx (XML-based, standard MonoGame APIs)
/// - OrthographicCamera for dynamic camera follow
/// - CollisionSystem for hard and soft collisions
/// - Player entity with input and collision support
/// </summary>
public class BreweryScene : IScene
{
    public event Action<IScene, Vector2?>? OnRequestSceneChange;

    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;
    private CollisionSystem? _collisionSystem;
    private Player? _player;
    private Texture2D? _tileset;
    
    private TankManager? _tankManager;
    private InteractionManager? _interactionManager;
    private PanelManager? _panelManager;
    private SpriteFont? _font;
    private Texture2D? _pixel;
    private static readonly Rectangle ExitZone = new Rectangle(200, 360, 80, 24);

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
    private const int PLAYER_SIZE = 16;  // Must match sprite dimensions

    public BreweryScene(GraphicsDevice graphicsDevice, InputManager input)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
        _cameraPosition = Vector2.Zero;
    }

    public void LoadContent(ContentManager content, Vector2? spawnPoint = null)
    {
        // Load tileset texture
        _tileset = content.Load<Texture2D>("Sprites/tileset-16x16");
        _font = content.Load<SpriteFont>("Fonts/default");

        // Load and parse Tiled map from XML
        LoadTiledMap("Content/Maps/brewery.tmx");

        // Update map bounds based on loaded map dimensions
        _mapBounds = new Rectangle(0, 0, _mapWidth * _tileWidth, _mapHeight * _tileHeight);

        // Initialize collision system from map data
        _collisionSystem = new CollisionSystem();
        LoadCollisionsFromMap();
        LoadTriggersFromMap();

        // Create player at a safe position (not on walls)
        _player = new Player(_input, new Vector2(100, 100));
        _player.LoadContent(content);

        // Initialize tanks
        _tankManager = new TankManager();
        var fermentator = new Fermentator(new Vector2(50, 150));
        fermentator.LoadContent(content, "Sprites/Tanks/fermentator");
        _tankManager.Add(fermentator, "fermentor_zone");
        
        var kettle = new Kettle(new Vector2(320, 150));
        kettle.LoadContent(content, "Sprites/Tanks/kettle");
        _tankManager.Add(kettle, "kettle_zone");
        
        var mashTun = new MashTun(new Vector2(80, 280));
        mashTun.LoadContent(content, "Sprites/Tanks/mash-tun");
        _tankManager.Add(mashTun, "mashtun_zone");
        
        var brightBeer = new BrightBeerTank(new Vector2(300, 280));
        brightBeer.LoadContent(content, "Sprites/Tanks/bright-beer-tank");
        _tankManager.Add(brightBeer, "bright_beer_zone");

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
                    if (tank != null) _panelManager.Open(new TankPanel(tank, _input, _font));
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
        if (_collisionSystem != null)
        {
            _collisionSystem.OnTriggerEnter += _interactionManager.HandleTriggerEnter;
            _collisionSystem.OnTriggerExit += _interactionManager.HandleTriggerExit;
        }

        // Initialize camera centered on player
        UpdateCamera();

        // Subscribe to trigger events for debugging
        if (_collisionSystem != null)
        {
            _collisionSystem.OnTriggerEnter += (id) => Console.WriteLine($"[Trigger] Entered: {id}");
            _collisionSystem.OnTriggerStay += (id) => Console.WriteLine($"[Trigger] Stayed in: {id}");
            _collisionSystem.OnTriggerExit += (id) => Console.WriteLine($"[Trigger] Exited: {id}");
        }
    }

    private void LoadTiledMap(string filePath)
    {
        try
        {
            var doc = XDocument.Load(filePath);
            var mapElement = doc.Root;

            if (mapElement == null || mapElement.Name.LocalName != "map")
            {
                Console.WriteLine("Invalid Tiled map file: root element is not 'map'");
                return;
            }

            // Parse map dimensions
            _mapWidth = int.Parse(mapElement.Attribute("width")?.Value ?? "30");
            _mapHeight = int.Parse(mapElement.Attribute("height")?.Value ?? "25");
            _tileWidth = int.Parse(mapElement.Attribute("tilewidth")?.Value ?? "16");
            _tileHeight = int.Parse(mapElement.Attribute("tileheight")?.Value ?? "16");

            Console.WriteLine($"[Map] Loaded: {_mapWidth}x{_mapHeight} tiles, {_tileWidth}x{_tileHeight} pixels");

            // Load floor layer tiles
            var floorLayer = mapElement.Elements()
                .FirstOrDefault(e => e.Name.LocalName == "layer" &&
                                     e.Attribute("name")?.Value == "Floor");

            if (floorLayer != null)
            {
                LoadLayerData(floorLayer, _floorTiles);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Error] Failed to load Tiled map: {ex.Message}");
        }
    }

    private void LoadLayerData(XElement layer, List<List<int>> tileGrid)
    {
        var dataElement = layer.Elements()
            .FirstOrDefault(e => e.Name.LocalName == "data");
        if (dataElement == null)
        {
            Console.WriteLine("[Map] No <data> element in layer");
            return;
        }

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
                {
                    tileGrid[y].Add(id);
                }
                else
                {
                    tileGrid[y].Add(0);
                }
            }
        }
    }

    private void LoadCollisionsFromMap()
    {
        if (_collisionSystem == null)
            return;

        try
        {
            var doc = XDocument.Load("Content/Maps/brewery.tmx");
            var mapElement = doc.Root;

            // Find the Collision object group
            var collisionGroup = mapElement?.Elements()
                .FirstOrDefault(e => e.Name.LocalName == "objectgroup" &&
                                     e.Attribute("name")?.Value == "Collision");

            if (collisionGroup == null)
            {
                Console.WriteLine("[Collision] No collision object group found");
                return;
            }

            foreach (var obj in collisionGroup.Elements().Where(e => e.Name.LocalName == "object"))
            {
                int x = int.Parse(obj.Attribute("x")?.Value ?? "0");
                int y = int.Parse(obj.Attribute("y")?.Value ?? "0");
                int width = int.Parse(obj.Attribute("width")?.Value ?? "16");
                int height = int.Parse(obj.Attribute("height")?.Value ?? "16");

                var wall = new Rectangle(x, y, width, height);
                _collisionSystem.AddWall(wall);
            }

            Console.WriteLine($"[Collision] Loaded {_collisionSystem.GetWallCount()} walls");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Error] Failed to load collisions: {ex.Message}");
        }
    }

    private void LoadTriggersFromMap()
    {
        if (_collisionSystem == null)
            return;

        try
        {
            var doc = XDocument.Load("Content/Maps/brewery.tmx");
            var mapElement = doc.Root;

            // Find the Triggers object group
            var triggersGroup = mapElement?.Elements()
                .FirstOrDefault(e => e.Name.LocalName == "objectgroup" &&
                                     e.Attribute("name")?.Value == "Triggers");

            if (triggersGroup == null)
            {
                Console.WriteLine("[Triggers] No triggers object group found");
                return;
            }

            foreach (var obj in triggersGroup.Elements().Where(e => e.Name.LocalName == "object"))
            {
                string name = obj.Attribute("name")?.Value ?? "unnamed_trigger";
                int x = int.Parse(obj.Attribute("x")?.Value ?? "0");
                int y = int.Parse(obj.Attribute("y")?.Value ?? "0");
                int width = int.Parse(obj.Attribute("width")?.Value ?? "16");
                int height = int.Parse(obj.Attribute("height")?.Value ?? "16");

                var trigger = new Rectangle(x, y, width, height);
                _collisionSystem.AddTrigger(name, trigger);
            }

            Console.WriteLine($"[Triggers] Loaded {_collisionSystem.GetTriggerCount()} triggers");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Error] Failed to load triggers: {ex.Message}");
        }
    }

    public void Update(GameTime gameTime)
    {
        if (_player is null || _collisionSystem is null)
            return;

        // Get input direction
        var direction = _input.GetMovementVector();
        var speed = 150f;
        var delta = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Calculate new player position
        var newPos = _player.Position + direction * speed * delta;

        // Check collision with walls
        var playerBounds = new Rectangle((int)newPos.X, (int)newPos.Y, PLAYER_SIZE, PLAYER_SIZE);

        // Check collision with tanks
        bool collidesWithTank = _tankManager?.GetAllTanks().Any(tank =>
        {
            if (tank is TankBase tb)
                return playerBounds.Intersects(tb.GetBounds());
            return false;
        }) ?? false;

        if (!_collisionSystem.CheckCollision(playerBounds) && !collidesWithTank)
        {
            // No collision, update player position
            _player.Update(gameTime);
        }
        // Else: collision detected, player stays in place

        // Update trigger zones
        var currentBounds = new Rectangle((int)_player.Position.X, (int)_player.Position.Y,
                                          PLAYER_SIZE, PLAYER_SIZE);
        _collisionSystem.UpdateTriggers(currentBounds);

        bool panelWasOpen = _panelManager?.HasOpenPanel ?? false;
        _panelManager?.Update(gameTime);

        if (panelWasOpen && direction != Vector2.Zero)
            _panelManager?.CloseAll();

        if (!panelWasOpen && !(_panelManager?.HasOpenPanel ?? false))
        {
            var playerBoundsForTanks = new Rectangle((int)_player.Position.X, (int)_player.Position.Y, PLAYER_SIZE, PLAYER_SIZE);
            var allTanks = _tankManager?.GetAllTanks();
            if (allTanks != null)
            {
                foreach (var tank in allTanks)
                {
                    if (tank is TankBase tb)
                    {
                        var tankZone = new Rectangle(
                            tb.GetBounds().X - 64,
                            tb.GetBounds().Y - 64,
                            tb.GetBounds().Width + 128,
                            tb.GetBounds().Height + 128);

                        if (playerBoundsForTanks.Intersects(tankZone) && _input.IsPressed(Microsoft.Xna.Framework.Input.Keys.E))
                        {
                            _panelManager?.Open(new TankPanel(tank, _input, _font));
                            break;
                        }
                    }
                }
            }
        }

        // Update camera to follow player
        UpdateCamera();
    }

    private void UpdateCamera()
    {
        if (_player is null)
            return;

        // Camera should center on player
        var viewportWidth = _graphicsDevice.Viewport.Width;
        var viewportHeight = _graphicsDevice.Viewport.Height;

        // Target camera position: player at center of screen
        _cameraPosition = _player.Position + new Vector2(8, 8) - new Vector2(viewportWidth / 2f, viewportHeight / 2f);

        // Clamp camera to map bounds
        _cameraPosition.X = MathHelper.Clamp(_cameraPosition.X, 0, _mapBounds.Width - viewportWidth);
        _cameraPosition.Y = MathHelper.Clamp(_cameraPosition.Y, 0, _mapBounds.Height - viewportHeight);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (_tileset is null || _player is null)
            return;

        // Build camera transform matrix
        var cameraMatrix = Matrix.CreateTranslation(-_cameraPosition.X, -_cameraPosition.Y, 0);

        _pixel ??= CreatePixel();

        spriteBatch.Begin(transformMatrix: cameraMatrix, samplerState: SamplerState.PointClamp);

        // Draw floor tiles
        DrawTileLayer(_floorTiles, spriteBatch);

        // Blue exit zone overlay (world-space)
        spriteBatch.Draw(_pixel, ExitZone, new Color(30, 80, 220, 130));

        // Draw player
        _player.Draw(spriteBatch);

        spriteBatch.End();

        // Draw tanks inside the camera transform
        spriteBatch.Begin(transformMatrix: cameraMatrix, samplerState: SamplerState.PointClamp);
        _tankManager?.Draw(spriteBatch);

        // Draw tank interaction hints
        if (_font != null && !(_panelManager?.HasOpenPanel ?? false) && _player != null)
        {
            var playerBounds = new Rectangle((int)_player.Position.X, (int)_player.Position.Y, PLAYER_SIZE, PLAYER_SIZE);
            var allTanks = _tankManager?.GetAllTanks();
            if (allTanks != null)
            {
                foreach (var tank in allTanks)
                {
                    if (tank is TankBase tb)
                    {
                        var tankZone = new Rectangle(
                            tb.GetBounds().X - 64,
                            tb.GetBounds().Y - 64,
                            tb.GetBounds().Width + 128,
                            tb.GetBounds().Height + 128);

                        if (playerBounds.Intersects(tankZone))
                        {
                            spriteBatch.DrawString(_font, "[E] Interact",
                                new Vector2(tb.GetBounds().X - 20, tb.GetBounds().Y - 20),
                                Color.Yellow);
                            break;
                        }
                    }
                }
            }
        }

        spriteBatch.End();

        // Draw UI panels (screen-space, no camera)
        _panelManager?.Draw(spriteBatch, _graphicsDevice);
    }

    private void DrawTileLayer(List<List<int>> tileGrid, SpriteBatch spriteBatch)
    {
        if (_tileset is null)
            return;

        for (int y = 0; y < tileGrid.Count; y++)
        {
            for (int x = 0; x < tileGrid[y].Count; x++)
            {
                int tileId = tileGrid[y][x];
                if (tileId > 0)
                {
                    // Tiled uses 1-based indexing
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
        if (_collisionSystem != null && _interactionManager != null)
        {
            _collisionSystem.OnTriggerEnter -= _interactionManager.HandleTriggerEnter;
            _collisionSystem.OnTriggerExit -= _interactionManager.HandleTriggerExit;
        }
        _collisionSystem?.Clear();
    }
}
