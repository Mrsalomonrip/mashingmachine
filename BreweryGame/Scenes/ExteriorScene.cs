using System;
using BreweryGame.Core;
using BreweryGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace BreweryGame.Scenes;

public class ExteriorScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;
    private readonly InventoryManager? _inventory;
    private readonly EconomyManager? _economy;
    private readonly MarketSystem? _market;
    private readonly ContractSystem? _contracts;
    private readonly BreweryLayout _breweryLayout;
    private Texture2D? _tileset;
    private Texture2D? _player;
    private Texture2D? _pixel;
    private Vector2 _playerPos = new(200, 50);
    private const float PlayerSpeed = 100f;
    private const int TileSize = 16;
    private const int MapWidth = 30;
    private const int MapHeight = 10;

    private static readonly Rectangle BreweryZone = new Rectangle(0, 110, 100, 40);
    private static readonly Rectangle PubZone = new Rectangle(360, 110, 120, 40);
    private static readonly Rectangle TownZone = new Rectangle(100, 130, 200, 30);

    public event Action<IScene, Vector2?>? OnRequestSceneChange;

    public ExteriorScene(GraphicsDevice graphicsDevice, InputManager input,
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
    }

    public void LoadContent(ContentManager content, Vector2? spawnPoint = null)
    {
        if (spawnPoint.HasValue)
            _playerPos = spawnPoint.Value;

        _tileset = content.Load<Texture2D>("Sprites/tileset-16x16");
        _player = content.Load<Texture2D>("Sprites/player");
    }

    public void Update(GameTime gameTime)
    {
        var movement = _input.GetMovementVector();

        if (movement != Vector2.Zero)
        {
            _playerPos += movement * PlayerSpeed * (float)gameTime.ElapsedGameTime.TotalSeconds;
            _playerPos.X = MathHelper.Clamp(_playerPos.X, 0, MapWidth * TileSize - 16);
            _playerPos.Y = MathHelper.Clamp(_playerPos.Y, 0, MapHeight * TileSize - 16);
        }

        if (_playerPos.X < 100 && _playerPos.Y > 110 && _playerPos.Y < 150)
            OnRequestSceneChange?.Invoke(
                new BreweryScene(_graphicsDevice, _input, _inventory, _economy, _market, _contracts, _breweryLayout),
                new Vector2(224, 32));

        if (_playerPos.X > 360 && _playerPos.Y > 110 && _playerPos.Y < 150)
            OnRequestSceneChange?.Invoke(new PubScene(_graphicsDevice, _input), null);

        if (_playerPos.Y > 130 && _playerPos.X > 100 && _playerPos.X < 300)
            OnRequestSceneChange?.Invoke(
                new TownScene(_graphicsDevice, _input, _inventory, _economy, _market, _contracts, _breweryLayout),
                new Vector2(300, 40));
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        _pixel ??= CreatePixel();

        spriteBatch.Begin();

        for (int y = 0; y < MapHeight; y++)
            for (int x = 0; x < MapWidth; x++)
                spriteBatch.Draw(_tileset!,
                    new Rectangle(x * TileSize, y * TileSize, TileSize, TileSize),
                    new Rectangle(0, 0, TileSize, TileSize), Color.White);

        // Blue transition zone overlays
        spriteBatch.Draw(_pixel, BreweryZone, new Color(30, 80, 220, 130));
        spriteBatch.Draw(_pixel, PubZone, new Color(30, 80, 220, 130));
        spriteBatch.Draw(_pixel, TownZone, new Color(30, 80, 220, 130));

        spriteBatch.Draw(_player!, _playerPos, null, Color.White);

        spriteBatch.End();
    }

    public void Unload() { }

    private Texture2D CreatePixel()
    {
        var t = new Texture2D(_graphicsDevice, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
