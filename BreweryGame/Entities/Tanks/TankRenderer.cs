using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Entities.Tanks;

public static class TankRenderer
{
    public static void Draw(SpriteBatch spriteBatch, Texture2D sprite, Rectangle bounds, TankState state)
    {
        var tint = state switch
        {
            TankState.Empty      => Color.Gray,
            TankState.Preparing  => Color.LightGray,
            TankState.Brewing    => new Color(255, 140, 0),  // orange
            TankState.Fermenting => new Color(30, 100, 220), // blue
            TankState.Ready      => Color.LimeGreen,
            TankState.Cleaning   => Color.White,
            _                    => Color.White
        };
        spriteBatch.Draw(sprite, bounds, tint);

        // State indicator dot (4×4px) — top-right corner
        var dotColor = tint;
        var dotBounds = new Rectangle(bounds.Right - 5, bounds.Top + 1, 4, 4);
        spriteBatch.Draw(sprite, dotBounds, new Rectangle(0, 0, 1, 1), dotColor);
    }

    public static void DrawState(SpriteBatch spriteBatch, SpriteFont? font, Rectangle bounds, TankState state, string tankName)
    {
        if (font == null) return;

        // State text below the tank
        string stateText = state.ToString();
        var textSize = font.MeasureString(stateText);
        var textPos = new Vector2(
            bounds.X + bounds.Width / 2 - textSize.X / 2,
            bounds.Y + bounds.Height + 2
        );

        // Text color matches state color
        var textColor = state switch
        {
            TankState.Empty      => Color.DarkGray,
            TankState.Preparing  => Color.Gray,
            TankState.Brewing    => new Color(255, 140, 0),
            TankState.Fermenting => new Color(30, 100, 220),
            TankState.Ready      => Color.LimeGreen,
            TankState.Cleaning   => Color.White,
            _                    => Color.White
        };

        spriteBatch.DrawString(font, stateText, textPos, textColor);
    }
}
