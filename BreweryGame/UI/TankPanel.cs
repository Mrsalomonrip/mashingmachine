using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BreweryGame.Core;
using BreweryGame.Entities.Tanks;

namespace BreweryGame.UI;

public class TankPanel : IPanel
{
    private readonly ITank _tank;
    private readonly InputManager _input;
    private Texture2D? _pixel;

    public bool IsOpen { get; private set; } = true;

    public TankPanel(ITank tank, InputManager input)
    {
        _tank = tank;
        _input = input;
    }

    public void Update(GameTime gameTime)
    {
        if (_input.IsPressed(Keys.N))
            _tank.AdvanceState();

        if (_input.IsPressed(Keys.E))
            Close();
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        _pixel ??= CreatePixel(graphicsDevice);

        int w = graphicsDevice.Viewport.Width;
        int h = graphicsDevice.Viewport.Height;
        int panelH = 130;
        int panelY = h - panelH;
        int padding = 12;

        // Background
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, panelH), new Color(20, 15, 10, 230));
        // Top border
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, 2), new Color(139, 105, 20));

        // Title
        // (Font rendering requires SpriteFont — using colored rectangles as placeholders)
        // State progress bar
        int stateCount = 6;
        int stateIndex = (int)_tank.State;
        int barW = w - padding * 2;
        int barH = 8;
        int barY = panelY + 80;
        spriteBatch.Draw(_pixel, new Rectangle(padding, barY, barW, barH), new Color(40, 40, 40));
        int filledW = (int)((float)stateIndex / stateCount * barW);
        var barColor = _tank.State switch
        {
            TankState.Fermenting => new Color(30, 100, 220),
            TankState.Ready      => Color.LimeGreen,
            TankState.Brewing    => new Color(255, 140, 0),
            _                    => Color.Gray
        };
        if (filledW > 0)
            spriteBatch.Draw(_pixel, new Rectangle(padding, barY, filledW, barH), barColor);

        // State indicator square (color block)
        spriteBatch.Draw(_pixel, new Rectangle(padding, panelY + padding, 16, 16), barColor);

        // Key hint squares: [N] and [E]
        int hintY = panelY + panelH - 24;
        spriteBatch.Draw(_pixel, new Rectangle(padding, hintY, 30, 16), new Color(50, 50, 50));
        spriteBatch.Draw(_pixel, new Rectangle(padding + 40, hintY, 30, 16), new Color(50, 50, 50));
    }

    public void Close() => IsOpen = false;

    private static Texture2D CreatePixel(GraphicsDevice gd)
    {
        var t = new Texture2D(gd, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
