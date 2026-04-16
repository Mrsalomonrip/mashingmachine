using Microsoft.Xna.Framework;

namespace BreweryGame.Entities;

public class PlayerMovement
{
    private readonly float _speed;
    public Vector2 Position { get; set; }

    public PlayerMovement(float speed)
    {
        _speed = speed;
    }

    public void Move(Vector2 direction, float deltaSeconds)
    {
        Position += direction * _speed * deltaSeconds;
    }
}
