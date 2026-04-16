using System;
using BreweryGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Entities;

public class Player
{
    private readonly PlayerMovement _movement;
    private readonly InputManager _input;
    private readonly GraphicsDevice _graphicsDevice;
    private Texture2D? _texture;

    public Vector2 Position => _movement.Position;

    public Player(GraphicsDevice graphicsDevice, InputManager input, Vector2 startPosition)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
        _movement = new PlayerMovement(speed: 150f);
        _movement.Position = startPosition;
    }

    public void LoadContent(ContentManager content)
    {
        // 16x16 white square — replaced by real sprite in Plan 2
        _texture = new Texture2D(_graphicsDevice, 16, 16);
        var pixels = new Color[16 * 16];
        Array.Fill(pixels, Color.White);
        _texture.SetData(pixels);
    }

    public void Update(GameTime gameTime)
    {
        var direction = _input.GetMovementVector();
        _movement.Move(direction, (float)gameTime.ElapsedGameTime.TotalSeconds);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (_texture is null) return;
        spriteBatch.Draw(_texture, _movement.Position, Color.Coral);
    }
}
