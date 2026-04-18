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
    private readonly ExperienceManager? _experience;
    private EquipmentRegistry? _equipmentRegistry;
    private BuildingSystem? _buildingSystem;

    private TankManager? _tankManager;
    private InteractionManager? _interactionManager;
    private PanelManager? _panelManager;
    private BreweryHudPanel? _breweryHudPanel;
    private SpriteFont? _font;
    private Texture2D? _pixel;
    private List<RecipeData>? _recipes;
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

    public BreweryScene(GraphicsDevice graphicsDevice, InputManager input,
        InventoryManager? inventory = null, EconomyManager? economy = null,
        MarketSystem? market = null, ContractSystem? contracts = null,
        ExperienceManager? experience = null)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
        _inventory = inventory;
        _economy = economy;
        _market = market;
        _contracts = contracts;
        _experience = experience;
        _cameraPosition = Vector2.Zero;
    }

    public void LoadContent(ContentManager content, Vector2? spawnPoint = null)
    {
        // Load tileset texture
        _tileset = content.Load<Texture2D>("Sprites/tileset-16x16");
        _font = content.Load<SpriteFont>("Fonts/default");
        _breweryHudPanel = new BreweryHudPanel(_input, _font);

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

        // Create player at a safe position (not on walls)
        _player = new Player(_input, new Vector2(100, 100));
        _player.LoadContent(content);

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

        // Interaction and panel managers
        _interactionManager = new InteractionManager();
        _panelManager = new PanelManager(_input);

        // Register tank trigger zones — interaction handled in Update via E key
        foreach (var placed in _buildingSystem.PlacedItems)
        {
            var zId = $"{placed.Equipment.Id}_{placed.Id}"; // capture for lambda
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
                new ExteriorScene(_graphicsDevice, _input, _inventory, _economy, _market, _contracts),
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

        // B key: open BuildScene (only when no panel is open)
        if (!(_panelManager?.HasOpenPanel ?? false) &&
            _input.IsPressed(Microsoft.Xna.Framework.Input.Keys.B) &&
            _equipmentRegistry != null && _buildingSystem != null)
        {
            const string layoutPath = "save/layout.json";
            var graphicsDevice = _graphicsDevice;
            var input = _input;
            var inventory = _inventory;
            var economy = _economy;
            var market = _market;
            var contracts = _contracts;
            var experience = _experience;
            var buildScene = new BuildScene(
                graphicsDevice, input, economy, experience,
                _equipmentRegistry, _buildingSystem, layoutPath,
                returnSceneFactory: () => new BreweryScene(
                    graphicsDevice, input, inventory, economy, market, contracts, experience));
            OnRequestSceneChange?.Invoke(buildScene, null);
            return;
        }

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
                            IPanel panel = tank switch
                            {
                                MashTun mash when mash.State == TankState.Empty && _inventory != null =>
                                    new StartBatchPanel(mash, _inventory, _input, _font, _recipes ?? new List<RecipeData>()),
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
        
        // Find specific tanks
        var mashTun = allTanks.FirstOrDefault(t => t is MashTun) as TankBase;
        var kettle = allTanks.FirstOrDefault(t => t is Kettle) as TankBase;
        var fermentator = allTanks.FirstOrDefault(t => t is Fermentator) as TankBase;
        var bbt = allTanks.FirstOrDefault(t => t is BrightBeerTank) as TankBase;

        // Step 1: MashTun (Ready with Mash) → Kettle (Empty)
        if (mashTun?.State == TankState.Ready && mashTun?.Product == ProductType.Mash && 
            kettle?.State == TankState.Empty && kettle?.Product == ProductType.Empty)
        {
            // Transfer mash to kettle for boiling
            kettle.Product = ProductType.Mash;
            kettle.Contents = mashTun.Contents;
            kettle.CurrentLiters = mashTun.CurrentLiters;
            kettle.AdvanceState(); // Start boiling
            
            Console.WriteLine($"[Production] {kettle.CurrentLiters}L {kettle.Contents} mash moved to Kettle for boiling");
            
            // Reset MashTun
            mashTun.AdvanceState(); // Move to Cleaning
            mashTun.Product = ProductType.Empty;
            mashTun.Contents = "";
            mashTun.CurrentLiters = 0f;
        }
        
        // Step 2: Kettle (Ready with Mash) → Fermentator (Empty)
        // Mash becomes Wort after boiling
        if (kettle?.State == TankState.Ready && kettle?.Product == ProductType.Mash && 
            fermentator?.State == TankState.Empty && fermentator?.Product == ProductType.Empty)
        {
            // Convert mash to wort during transfer
            fermentator.Product = ProductType.Wort;
            fermentator.Contents = kettle.Contents;
            fermentator.CurrentLiters = kettle.CurrentLiters;
            fermentator.AdvanceState(); // Start fermentation
            
            Console.WriteLine($"[Production] {fermentator.CurrentLiters}L {fermentator.Contents} wort started fermentation");
            
            // Reset kettle
            kettle.AdvanceState(); // Move to Cleaning
            kettle.Product = ProductType.Empty;
            kettle.Contents = "";
            kettle.CurrentLiters = 0f;
        }
        
        // Step 3: Fermentator (Ready with Wort) → BBT (Empty)
        if (fermentator?.State == TankState.Ready && fermentator?.Product == ProductType.Wort && 
            bbt?.State == TankState.Empty && bbt?.Product == ProductType.Empty)
        {
            // Convert wort to young beer during transfer
            bbt.Product = ProductType.YoungBeer;
            bbt.Contents = fermentator.Contents;
            bbt.CurrentLiters = fermentator.CurrentLiters;
            bbt.AdvanceState(); // Start maturation
            
            Console.WriteLine($"[Production] {bbt.CurrentLiters}L {bbt.Contents} young beer started maturation in BBT");
            
            // Reset fermentator
            fermentator.AdvanceState(); // Move to Cleaning
            fermentator.Product = ProductType.Empty;
            fermentator.Contents = "";
            fermentator.CurrentLiters = 0f;
        }
        
        // Step 4: BBT (Ready with YoungBeer) → Inventory as Finished Beer
        if (bbt?.State == TankState.Ready && bbt?.Product == ProductType.YoungBeer)
        {
            float liters = bbt.CurrentLiters > 0 ? bbt.CurrentLiters : 10f;
            _inventory.AddFinishedBeer(bbt.Contents, liters);
            Console.WriteLine($"[Production] Completed: {liters}L of {bbt.Contents} is now finished beer (ready for bottling)");

            // Award XP for completed batch
            float styleMultiplier = GetStyleXpMultiplier(bbt.Contents);
            int xpAwarded = (int)(10 * styleMultiplier);
            _experience?.AddXp(xpAwarded);
            Console.WriteLine($"[XP] Awarded {xpAwarded} XP for completing {bbt.Contents} batch");
            
            // Reset BBT
            bbt.AdvanceState(); // Move to Cleaning
            bbt.Product = ProductType.Empty;
            bbt.Contents = "";
            bbt.CurrentLiters = 0f;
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
        _tankManager?.DrawStateLabels(spriteBatch, _font);
        
        // Draw product flow lines between tanks
        _tankManager?.DrawProductFlow(spriteBatch, _pixel);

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

        // Draw brewery-specific HUD
        _breweryHudPanel?.Draw(spriteBatch, _graphicsDevice);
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

    private float GetStyleXpMultiplier(string style)
    {
        // Complex styles (with additives) give 1.5×
        var recipe = _recipes?.FirstOrDefault(r => r.Style == style);
        return recipe?.DodatkiSzt > 0 ? 1.5f : 1.0f;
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
