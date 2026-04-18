using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace BreweryGame.Core;

public enum MouseButton { Left, Right }

public class InputManager
{
    private KeyboardState _current;
    private KeyboardState _previous;
    private MouseState _previousMouse;
    private MouseState _currentMouse;

    public bool IsBlocked { get; set; } = false;

    public void Update()
    {
        _previous = _current;
        _current = Keyboard.GetState();
        _previousMouse = _currentMouse;
        _currentMouse = Mouse.GetState();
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

    public Vector2 MousePosition => new Vector2(_currentMouse.X, _currentMouse.Y);

    public bool IsMouseButtonClicked(MouseButton button) => button switch
    {
        MouseButton.Left  => _currentMouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released,
        MouseButton.Right => _currentMouse.RightButton == ButtonState.Pressed && _previousMouse.RightButton == ButtonState.Released,
        _ => false
    };

    public bool IsMouseButtonHeld(MouseButton button) => button switch
    {
        MouseButton.Left  => _currentMouse.LeftButton == ButtonState.Pressed,
        MouseButton.Right => _currentMouse.RightButton == ButtonState.Pressed,
        _ => false
    };
}
