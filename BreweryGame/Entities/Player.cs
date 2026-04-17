using BreweryGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Entities;

public class Player
{
    private readonly PlayerMovement _movement;
    private readonly InputManager _input;
    private Texture2D? _texture;

    public Vector2 Position => _movement.Position;

    public Player(InputManager input, Vector2 startPosition)
    {
        _input = input;
        _movement = new PlayerMovement(speed: 150f);
        _movement.Position = startPosition;
    }

    public void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("Sprites/player");
    }

    public void Update(GameTime gameTime)
    {
        var direction = _input.GetMovementVector();
        _movement.Move(direction, (float)gameTime.ElapsedGameTime.TotalSeconds);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (_texture is null) return;
        spriteBatch.Draw(_texture, _movement.Position, Color.White);
    }

    public Rectangle GetBounds()
    {
        return new Rectangle((int)Position.X, (int)Position.Y, 16, 16);
    }
}
