using System;
using BreweryGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace BreweryGame.Scenes;

public class ExteriorScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;
    private Texture2D? _tileset;
    private Texture2D? _player;
    private Vector2 _playerPos = new(200, 50);
    private const float PlayerSpeed = 100f;
    private const int TileSize = 16;
    private const int MapWidth = 30;
    private const int MapHeight = 10;

    public event Action<IScene, Vector2?>? OnRequestSceneChange;

    public ExteriorScene(GraphicsDevice graphicsDevice, InputManager input)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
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
        _input.Update();
        var movement = _input.GetMovementVector();

        if (movement != Vector2.Zero)
        {
            _playerPos += movement * PlayerSpeed * (float)gameTime.ElapsedGameTime.TotalSeconds;
            
            // Clamp to map bounds
            _playerPos.X = MathHelper.Clamp(_playerPos.X, 0, MapWidth * TileSize - 16);
            _playerPos.Y = MathHelper.Clamp(_playerPos.Y, 0, MapHeight * TileSize - 16);
        }

        // Check if at brewery entrance (left side)
        if (_playerPos.X < 100 && _playerPos.Y > 110 && _playerPos.Y < 150)
            OnRequestSceneChange?.Invoke(new BreweryScene(_graphicsDevice, _input), new Vector2(240, 320));

        // Check if at pub entrance (right side)
        if (_playerPos.X > 360 && _playerPos.Y > 110 && _playerPos.Y < 150)
            OnRequestSceneChange?.Invoke(new PubScene(_graphicsDevice, _input), null);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Begin();

        // Draw tiles
        for (int y = 0; y < MapHeight; y++)
        {
            for (int x = 0; x < MapWidth; x++)
            {
                var sourceRect = new Rectangle(0, 0, TileSize, TileSize);
                var destRect = new Rectangle(x * TileSize, y * TileSize, TileSize, TileSize);
                spriteBatch.Draw(_tileset!, destRect, sourceRect, Color.White);
            }
        }

        // Draw player
        spriteBatch.Draw(_player!, _playerPos, null, Color.White);

        spriteBatch.End();
    }

    public void Unload() { }
}
