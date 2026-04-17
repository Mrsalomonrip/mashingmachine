using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace BreweryGame.Core;

public class InputManager
{
    private KeyboardState _current;
    private KeyboardState _previous;

    public bool IsBlocked { get; set; } = false;

    public void Update()
    {
        _previous = _current;
        _current = Keyboard.GetState();
    }

    public bool IsHeld(Keys key) => _current.IsKeyDown(key);

    public bool IsPressed(Keys key) =>
        _current.IsKeyDown(key) && _previous.IsKeyUp(key);

    public Vector2 GetMovementVector()
    {
        if (IsBlocked) return Vector2.Zero;
        var direction = Vector2.Zero;
        if (IsHeld(Keys.W) || IsHeld(Keys.Up))    direction.Y -= 1;
        if (IsHeld(Keys.S) || IsHeld(Keys.Down))   direction.Y += 1;
        if (IsHeld(Keys.A) || IsHeld(Keys.Left))   direction.X -= 1;
        if (IsHeld(Keys.D) || IsHeld(Keys.Right))  direction.X += 1;
        if (direction != Vector2.Zero) direction.Normalize();
        return direction;
    }
}
