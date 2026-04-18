using Microsoft.Xna.Framework;
using BreweryGame.Core;

namespace BreweryGame.UI;

public struct UIButton
{
    public Rectangle Bounds { get; }
    public string Label { get; }

    public UIButton(Rectangle bounds, string label)
    {
        Bounds = bounds;
        Label = label;
    }

    public bool IsHovered(Vector2 mousePos) => Bounds.Contains((int)mousePos.X, (int)mousePos.Y);

    public bool IsClicked(Vector2 mousePos, InputManager input)
        => IsHovered(mousePos) && input.IsMouseButtonClicked(MouseButton.Left);
}
