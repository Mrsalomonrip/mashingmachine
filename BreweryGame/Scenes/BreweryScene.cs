using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Xml.Linq;
using System.Linq;
using BreweryGame.Core;
using BreweryGame.Entities;
using BreweryGame.Entities.Tanks;
using BreweryGame.Systems;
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
    
    private readonly InventoryManager? _inventory;
    private readonly EconomyManager? _economy;
    private readonly MarketSystem? _market;
    private readonly ContractSystem? _contracts;
    private readonly BreweryLayout _breweryLayout;

    private TankManager? _tankManager;
    private InteractionManager? _interactionManager;
    private PanelManager? _panelManager;
    private BreweryHudPanel? _breweryHudPanel;
    private SpriteFont? _font;
    private Texture2D? _pixel;
    private ContentManager? _content;

    // Placement mode
    private bool _inPlacementMode;
    private bool _placementBlocked;
    private string? _pendingTankClass;
    private Vector2 _ghostPos;
    private const int GridSnap = 16;
    private int _dynamicTankCounter;
    private List<RecipeData>? _recipes;
    private static readonly Rectangle ExitZone  = new Rectangle(200, 360, 80, 24);
    private static readonly Rectangle EntryZone = new Rectangle(192, 16, 96, 80);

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

    public BreweryScene(GraphicsDevice graphicsDevice, InputManager input,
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
        _content = content;

        // Load tileset texture
        _tileset = content.Load<Texture2D>("Sprites/tileset-16x16");
        _font = content.Load<SpriteFont>("Fonts/default");
        _breweryHudPanel = new BreweryHudPanel(_input, _font);
        _breweryHudPanel.OnBuildRequested = OpenBuildShop;

        // Load recipes from JSON
        try
        {
            var recipesJson = File.ReadAllText("Content/Data/recipes.json");
            _recipes = JsonSerializer.Deserialize<List<RecipeData>>(recipesJson,
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[BreweryScene] Failed to load recipes: {ex.Message}");
            _recipes = new List<RecipeData>();
        }

        // Load and parse Tiled map from XML
        LoadTiledMap("Content/Maps/brewery.tmx");

        // Update map bounds based on loaded map dimensions
        _mapBounds = new Rectangle(0, 0, _mapWidth * _tileWidth, _mapHeight * _tileHeight);

        // Initialize collision system from map data
        _collisionSystem = new CollisionSystem();
        LoadCollisionsFromMap();
        LoadTriggersFromMap();

        // Create player at spawn point (or default top-center if not provided)
        _player = new Player(_input, spawnPoint ?? new Vector2(224, 32));
        _player.LoadContent(content);

        // Initialize tanks — restore from saved layout, or create defaults on first visit
        _tankManager = new TankManager();
        if (_breweryLayout.HasSavedState)
            LoadTanksFromLayout(content);
        else
            CreateDefaultTanks(content);

        // Interaction and panel managers
        _interactionManager = new InteractionManager();
        _panelManager = new PanelManager(_input);

        // Register tank trigger zones — interaction handled in Update via E key
        foreach (var zoneId in new[] { "fermentor_zone", "kettle_zone", "mashtun_zone", "bright_beer_zone" })
        {
            var zId = zoneId; // capture for lambda
            _interactionManager.RegisterTrigger(
                zId,
                onEnter: () => { }, // E-key interaction handled in Update
                onExit: () => _panelManager.CloseAll()
            );
        }

        // Scene exit trigger
        _interactionManager.RegisterTrigger(
            "wyjscie_na_zewnatrz",
            onEnter: () => OnRequestSceneChange?.Invoke(
                new ExteriorScene(_graphicsDevice, _input, _inventory, _economy, _market, _contracts, _breweryLayout),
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

        // Placement mode — intercept all input
        if (_inPlacementMode)
        {
            if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.Escape))
            {
                _inPlacementMode  = false;
                _pendingTankClass = null;
                return;
            }

            // World pos = mouse pos when camera is at (0,0) in placement mode
            var mouse = _input.MousePosition;
            int snapX = ((int)mouse.X / GridSnap) * GridSnap;
            int snapY = ((int)mouse.Y / GridSnap) * GridSnap;
            _ghostPos = new Vector2(snapX, snapY);

            var ghostRect  = new Rectangle(snapX, snapY, 32, 32);
            var playerRect = _player is null ? Rectangle.Empty
                : new Rectangle((int)_player.Position.X, (int)_player.Position.Y, PLAYER_SIZE, PLAYER_SIZE);
            var wallBlocked  = _collisionSystem?.CheckCollision(ghostRect) ?? false;
            var tankBlocked  = _tankManager?.GetAllTanks().Any(t =>
                t is TankBase tb && tb.GetBounds().Intersects(ghostRect)) ?? false;
            var entryBlocked = EntryZone.Intersects(ghostRect);
            _placementBlocked = playerRect.Intersects(ghostRect) || wallBlocked || tankBlocked || entryBlocked;

            if (_input.IsMouseButtonClicked(MouseButton.Left) && !_placementBlocked)
                PlaceTank(_ghostPos);

            _breweryHudPanel?.Update(gameTime);
            return;
        }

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

        // Close panel on click outside — skip if the panel consumed the click internally
        bool panelStillOpen = _panelManager?.HasOpenPanel ?? false;
        bool panelHandledClick = _panelManager?.ActivePanel?.HandledClick ?? false;
        if (panelWasOpen && panelStillOpen && _input.IsMouseButtonClicked(MouseButton.Left) && !panelHandledClick)
            _panelManager?.CloseAll();

        if (!panelWasOpen && !(_panelManager?.HasOpenPanel ?? false) && _input.IsMouseButtonClicked(MouseButton.Left))
        {
            // Convert screen-space mouse to world-space
            var mouseScreen = _input.MousePosition;
            var mouseWorld  = mouseScreen + _cameraPosition;
            var clickPoint  = new Point((int)mouseWorld.X, (int)mouseWorld.Y);

            var allTanks = _tankManager?.GetAllTanks();
            if (allTanks != null)
            {
                foreach (var tank in allTanks)
                {
                    if (tank is TankBase tb && tb.GetBounds().Contains(clickPoint))
                    {
                        IPanel panel = tank switch
                        {
                            MashTun mash when mash.State == TankState.Empty && _inventory != null =>
                                new StartBatchPanel(mash, _inventory, _input, _font, _recipes ?? new List<RecipeData>()),
                            Kettle kettle =>
                                new KettleInfoPanel(kettle, _input, _font),
                            Fermentator ferm when ferm.State == TankState.Fermenting && _inventory != null =>
                                ShouldShowAdditivesPanel(ferm)
                                    ? new AdditivesPanel(ferm, _inventory, _input, _font, GetAdditivesRequired(ferm.Contents))
                                    : (IPanel)new TankPanel(ferm, _input, _font),
                            BrightBeerTank bbt when bbt.State == TankState.Ready && _inventory != null =>
                                new BottlingPanel(bbt, _inventory, _input, _font),
                            _ => new TankPanel(tank, _input, _font)
                        };
                        _panelManager?.Open(panel);
                        break;
                    }
                }
            }
        }

        // Update camera to follow player
        UpdateCamera();

        // Update tanks (auto-advance state based on timer)
        _tankManager?.Update(gameTime);

        // Process fermentation: transfer products between tanks
        ProcessFermentation();

        _breweryHudPanel?.Update(gameTime);
    }

    private void ProcessFermentation()
    {
        if (_tankManager is null || _inventory is null)
            return;

        var allTanks = _tankManager.GetAllTanks().ToList();

        var mashTuns    = allTanks.OfType<MashTun>().ToList();
        var kettles     = allTanks.OfType<Kettle>().ToList();
        var fermentators = allTanks.OfType<Fermentator>().ToList();
        var bbts        = allTanks.OfType<BrightBeerTank>().ToList();

        // Clear waiting flags before recalculating
        foreach (var t in allTanks.OfType<TankBase>()) t.IsWaiting = false;

        // Step 1: each ready MashTun → first empty Kettle
        foreach (var mash in mashTuns.Where(t => t.State == TankState.Ready && t.Product == ProductType.Mash))
        {
            var target = kettles.FirstOrDefault(t => t.State == TankState.Empty && t.Product == ProductType.Empty);
            if (target == null) { mash.IsWaiting = true; continue; }
            target.Product = ProductType.Mash;
            target.Contents = mash.Contents;
            target.CurrentLiters = mash.CurrentLiters;
            target.AdvanceState();
            mash.AdvanceState();
            mash.Product = ProductType.Empty; mash.Contents = ""; mash.CurrentLiters = 0f;
        }

        // Step 2: each ready Kettle → first empty Fermentator
        foreach (var k in kettles.Where(t => t.State == TankState.Ready && t.Product == ProductType.Mash))
        {
            var target = fermentators.FirstOrDefault(t => t.State == TankState.Empty && t.Product == ProductType.Empty);
            if (target == null) { k.IsWaiting = true; continue; }
            target.Product = ProductType.Wort;
            target.Contents = k.Contents;
            target.CurrentLiters = k.CurrentLiters;
            target.AdvanceState();
            k.AdvanceState();
            k.Product = ProductType.Empty; k.Contents = ""; k.CurrentLiters = 0f;
        }

        // Step 3: each ready Fermentator → first empty BBT
        foreach (var ferm in fermentators.Where(t => t.State == TankState.Ready && t.Product == ProductType.Wort))
        {
            var target = bbts.FirstOrDefault(t => t.State == TankState.Empty && t.Product == ProductType.Empty);
            if (target == null) { ferm.IsWaiting = true; continue; }
            target.Product = ProductType.YoungBeer;
            target.Contents = ferm.Contents;
            target.CurrentLiters = ferm.CurrentLiters;
            target.AdvanceState();
            ferm.AdvanceState();
            ferm.Product = ProductType.Empty; ferm.Contents = ""; ferm.CurrentLiters = 0f;
        }

        // Step 4: each ready BBT → Inventory
        foreach (var bbt in bbts.Where(t => t.State == TankState.Ready && t.Product == ProductType.YoungBeer))
        {
            float liters = bbt.CurrentLiters > 0 ? bbt.CurrentLiters : 10f;
            _inventory.AddFinishedBeer(bbt.Contents, liters);
            bbt.AdvanceState();
            bbt.Product = ProductType.Empty; bbt.Contents = ""; bbt.CurrentLiters = 0f;
        }
    }

    private bool ShouldShowAdditivesPanel(Fermentator ferm)
    {
        var recipe = _recipes?.FirstOrDefault(r => r.Style == ferm.Contents);
        return recipe != null && recipe.DodatkiSzt > 0 && _inventory != null
            && !ferm.AdditivesSkipped;
    }

    private int GetAdditivesRequired(string style)
    {
        return _recipes?.FirstOrDefault(r => r.Style == style)?.DodatkiSzt ?? 0;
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

    private static string SpritePath(string tankClass) => tankClass switch
    {
        "MashTun"        => "Sprites/Tanks/mash-tun",
        "Kettle"         => "Sprites/Tanks/kettle",
        "Fermentator"    => "Sprites/Tanks/fermentator",
        "BrightBeerTank" => "Sprites/Tanks/bright-beer-tank",
        _                => "Sprites/Tanks/fermentator"
    };

    private static TankBase? CreateTank(string tankClass, Vector2 pos) => tankClass switch
    {
        "MashTun"        => new MashTun(pos),
        "Kettle"         => new Kettle(pos),
        "Fermentator"    => new Fermentator(pos),
        "BrightBeerTank" => new BrightBeerTank(pos),
        _                => null
    };

    private void CreateDefaultTanks(ContentManager content)
    {
        void Add(string cls, Vector2 pos, string zone)
        {
            var t = CreateTank(cls, pos)!;
            t.LoadContent(content, SpritePath(cls));
            _tankManager!.Add(t, zone);
        }
        Add("Fermentator",    new Vector2(50,  150), "fermentor_zone");
        Add("Kettle",         new Vector2(320, 150), "kettle_zone");
        Add("MashTun",        new Vector2(80,  280), "mashtun_zone");
        Add("BrightBeerTank", new Vector2(300, 280), "bright_beer_zone");
    }

    private void LoadTanksFromLayout(ContentManager content)
    {
        int zoneCounter = 0;
        foreach (var saved in _breweryLayout.SavedTanks)
        {
            var t = CreateTank(saved.TankClass, saved.Position);
            if (t == null) continue;
            t.LoadContent(content, SpritePath(saved.TankClass));
            t.RestoreState(saved.State, saved.Product, saved.Contents,
                           saved.CurrentLiters, saved.StateTimer, saved.AdditivesSkipped);
            _tankManager!.Add(t, $"zone_{zoneCounter++}");
        }
    }

    private void OpenBuildShop()
    {
        if (_inPlacementMode) return;
        var panel = new BuildShopPanel(_input, _economy, _font);
        panel.OnBuyTank = EnterPlacementMode;
        _panelManager?.Open(panel);
    }

    private void EnterPlacementMode(string tankClass)
    {
        _pendingTankClass = tankClass;
        _inPlacementMode  = true;
        _panelManager?.CloseAll();
    }

    private void PlaceTank(Vector2 worldPos)
    {
        if (_content == null || _tankManager == null || _pendingTankClass == null) return;

        int snapX = ((int)worldPos.X / GridSnap) * GridSnap;
        int snapY = ((int)worldPos.Y / GridSnap) * GridSnap;
        var pos = new Vector2(snapX, snapY);

        TankBase? tank = _pendingTankClass switch
        {
            "MashTun"        => new MashTun(pos),
            "Kettle"         => new Kettle(pos),
            "Fermentator"    => new Fermentator(pos),
            "BrightBeerTank" => new BrightBeerTank(pos),
            _                => null
        };
        if (tank == null) return;

        string spritePath = _pendingTankClass switch
        {
            "MashTun"        => "Sprites/Tanks/mash-tun",
            "Kettle"         => "Sprites/Tanks/kettle",
            "Fermentator"    => "Sprites/Tanks/fermentator",
            "BrightBeerTank" => "Sprites/Tanks/bright-beer-tank",
            _                => "Sprites/Tanks/fermentator"
        };

        tank.LoadContent(_content, spritePath);
        _tankManager.Add(tank, $"dynamic_{_dynamicTankCounter++}");

        _inPlacementMode  = false;
        _pendingTankClass = null;
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (_tileset is null || _player is null)
            return;

        if (_inPlacementMode)
        {
            DrawPlacementMode(spriteBatch);
            return;
        }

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
        _tankManager?.DrawStateLabels(spriteBatch, _font);
        _tankManager?.DrawWaitingIndicators(spriteBatch, _font);

        // Draw product flow lines between tanks
        _tankManager?.DrawProductFlow(spriteBatch, _pixel);

        // Highlight tank under cursor
        if (!(_panelManager?.HasOpenPanel ?? false))
        {
            var mouseWorld = _input.MousePosition + _cameraPosition;
            var clickPoint = new Point((int)mouseWorld.X, (int)mouseWorld.Y);
            var allTanks   = _tankManager?.GetAllTanks();
            if (allTanks != null)
            {
                foreach (var tank in allTanks)
                {
                    if (tank is TankBase tb && tb.GetBounds().Contains(clickPoint))
                    {
                        var b = tb.GetBounds();
                        spriteBatch.Draw(_pixel!, new Rectangle(b.X, b.Y, b.Width, 2), Color.Yellow);
                        spriteBatch.Draw(_pixel!, new Rectangle(b.X, b.Bottom - 2, b.Width, 2), Color.Yellow);
                        spriteBatch.Draw(_pixel!, new Rectangle(b.X, b.Y, 2, b.Height), Color.Yellow);
                        spriteBatch.Draw(_pixel!, new Rectangle(b.Right - 2, b.Y, 2, b.Height), Color.Yellow);
                        break;
                    }
                }
            }
        }

        spriteBatch.End();

        // Draw UI panels (screen-space, no camera)
        _panelManager?.Draw(spriteBatch, _graphicsDevice);

        // Draw brewery-specific HUD
        _breweryHudPanel?.Draw(spriteBatch, _graphicsDevice);
    }

    private void DrawPlacementMode(SpriteBatch spriteBatch)
    {
        _pixel ??= CreatePixel();

        // Camera at origin — full map visible (map 480x400, viewport 800x600)
        spriteBatch.Begin(samplerState: SamplerState.PointClamp);

        DrawTileLayer(_floorTiles, spriteBatch);
        _tankManager?.Draw(spriteBatch);
        _tankManager?.DrawStateLabels(spriteBatch, _font);
        _tankManager?.DrawWaitingIndicators(spriteBatch, _font);
        _tankManager?.DrawProductFlow(spriteBatch, _pixel);

        // Ghost preview — blue = can place, red = blocked
        var ghostRect  = new Rectangle((int)_ghostPos.X, (int)_ghostPos.Y, 32, 32);
        var ghostFill  = _placementBlocked ? new Color(220, 60, 60, 160) : new Color(100, 160, 255, 160);
        var ghostBorder = _placementBlocked ? new Color(255, 80, 80) : Color.White;
        spriteBatch.Draw(_pixel, ghostRect, ghostFill);
        spriteBatch.Draw(_pixel, new Rectangle(ghostRect.X,         ghostRect.Y,          ghostRect.Width, 2), ghostBorder);
        spriteBatch.Draw(_pixel, new Rectangle(ghostRect.X,         ghostRect.Bottom - 2, ghostRect.Width, 2), ghostBorder);
        spriteBatch.Draw(_pixel, new Rectangle(ghostRect.X,         ghostRect.Y,          2, ghostRect.Height), ghostBorder);
        spriteBatch.Draw(_pixel, new Rectangle(ghostRect.Right - 2, ghostRect.Y,          2, ghostRect.Height), ghostBorder);

        // Instruction overlay
        if (_font != null)
        {
            spriteBatch.DrawString(_font, "[LPM] Postaw  |  [Esc] Anuluj",
                new Vector2(8, 8), new Color(255, 220, 80));
        }

        spriteBatch.End();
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
        // Save full tank state so production continues across scene transitions
        if (_tankManager != null)
        {
            var snapshot = _tankManager.GetAllTanks()
                .OfType<TankBase>()
                .Select(tb => new SavedTank(
                    tb.GetType().Name,
                    tb.GetBounds().Location.ToVector2(),
                    tb.State,
                    tb.Product,
                    tb.Contents,
                    tb.CurrentLiters,
                    tb.StateTimer,
                    tb.AdditivesSkipped))
                .ToList();
            _breweryLayout.Save(snapshot);
        }

        if (_collisionSystem != null && _interactionManager != null)
        {
            _collisionSystem.OnTriggerEnter -= _interactionManager.HandleTriggerEnter;
            _collisionSystem.OnTriggerExit -= _interactionManager.HandleTriggerExit;
        }
        _collisionSystem?.Clear();
    }
}
