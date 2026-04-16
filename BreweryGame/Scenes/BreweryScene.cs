using System;
using System.Collections.Generic;
using System.Xml.Linq;
using System.Linq;
using BreweryGame.Core;
using BreweryGame.Entities;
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
    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;
    private CollisionSystem? _collisionSystem;
    private Player? _player;
    private Texture2D? _tileset;

    // Map data
    private int _mapWidth;
    private int _mapHeight;
    private int _tileWidth;
    private int _tileHeight;
    private List<List<int>> _floorTiles = new();
    private Rectangle _mapBounds;

    // Camera
    private Vector2 _cameraPosition;

    public BreweryScene(GraphicsDevice graphicsDevice, InputManager input)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
        _mapBounds = new Rectangle(0, 0, 800, 600);
        _cameraPosition = Vector2.Zero;
    }

    public void LoadContent(ContentManager content)
    {
        // Load tileset texture
        _tileset = content.Load<Texture2D>("Sprites/tileset-16x16");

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

        // Initialize camera centered on player
        UpdateCamera();

        // Subscribe to trigger events for debugging
        if (_collisionSystem != null)
        {
            _collisionSystem.OnTriggerEnter += (id) => System.Diagnostics.Debug.WriteLine($"[Trigger] Entered: {id}");
            _collisionSystem.OnTriggerStay += (id) => System.Diagnostics.Debug.WriteLine($"[Trigger] Stayed in: {id}");
            _collisionSystem.OnTriggerExit += (id) => System.Diagnostics.Debug.WriteLine($"[Trigger] Exited: {id}");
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
                System.Diagnostics.Debug.WriteLine("Invalid Tiled map file: root element is not 'map'");
                return;
            }

            // Parse map dimensions
            _mapWidth = int.Parse(mapElement.Attribute("width")?.Value ?? "30");
            _mapHeight = int.Parse(mapElement.Attribute("height")?.Value ?? "25");
            _tileWidth = int.Parse(mapElement.Attribute("tilewidth")?.Value ?? "16");
            _tileHeight = int.Parse(mapElement.Attribute("tileheight")?.Value ?? "16");

            System.Diagnostics.Debug.WriteLine($"[Map] Loaded: {_mapWidth}x{_mapHeight} tiles, {_tileWidth}x{_tileHeight} pixels");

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
            System.Diagnostics.Debug.WriteLine($"[Error] Failed to load Tiled map: {ex.Message}");
        }
    }

    private void LoadLayerData(XElement layer, List<List<int>> tileGrid)
    {
        var dataElement = layer.Element(XName.Get("data"));
        if (dataElement == null)
            return;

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
                System.Diagnostics.Debug.WriteLine("[Collision] No collision object group found");
                return;
            }

            foreach (var obj in collisionGroup.Elements(XName.Get("object")))
            {
                int x = int.Parse(obj.Attribute("x")?.Value ?? "0");
                int y = int.Parse(obj.Attribute("y")?.Value ?? "0");
                int width = int.Parse(obj.Attribute("width")?.Value ?? "16");
                int height = int.Parse(obj.Attribute("height")?.Value ?? "16");

                var wall = new Rectangle(x, y, width, height);
                _collisionSystem.AddWall(wall);
            }

            System.Diagnostics.Debug.WriteLine($"[Collision] Loaded {_collisionSystem.GetWallCount()} walls");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Error] Failed to load collisions: {ex.Message}");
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
                System.Diagnostics.Debug.WriteLine("[Triggers] No triggers object group found");
                return;
            }

            foreach (var obj in triggersGroup.Elements(XName.Get("object")))
            {
                string name = obj.Attribute("name")?.Value ?? "unnamed_trigger";
                int x = int.Parse(obj.Attribute("x")?.Value ?? "0");
                int y = int.Parse(obj.Attribute("y")?.Value ?? "0");
                int width = int.Parse(obj.Attribute("width")?.Value ?? "16");
                int height = int.Parse(obj.Attribute("height")?.Value ?? "16");

                var trigger = new Rectangle(x, y, width, height);
                _collisionSystem.AddTrigger(name, trigger);
            }

            System.Diagnostics.Debug.WriteLine($"[Triggers] Loaded {_collisionSystem.GetTriggerCount()} triggers");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Error] Failed to load triggers: {ex.Message}");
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
        var playerSize = new Vector2(16, 16);
        var playerBounds = new Rectangle((int)newPos.X, (int)newPos.Y, (int)playerSize.X, (int)playerSize.Y);

        if (!_collisionSystem.CheckCollision(playerBounds))
        {
            // No collision, update player position
            _player.Update(gameTime);
        }
        // Else: collision detected, player stays in place

        // Update trigger zones
        var currentBounds = new Rectangle((int)_player.Position.X, (int)_player.Position.Y,
                                          (int)playerSize.X, (int)playerSize.Y);
        _collisionSystem.UpdateTriggers(currentBounds);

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

        spriteBatch.Begin(transformMatrix: cameraMatrix, samplerState: SamplerState.PointClamp);

        // Draw floor tiles
        DrawTileLayer(_floorTiles, spriteBatch);

        // Draw player
        _player.Draw(spriteBatch);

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

    public void Unload()
    {
        _tileset?.Dispose();
        _collisionSystem?.Clear();
    }
}
