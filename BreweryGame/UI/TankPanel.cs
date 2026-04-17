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
    private SpriteFont? _font;
    private Texture2D? _pixel;

    public bool IsOpen { get; private set; } = true;

    public TankPanel(ITank tank, InputManager input, SpriteFont? font = null)
    {
        _tank = tank;
        _input = input;
        _font = font;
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

        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, panelH), new Color(20, 15, 10, 230));
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, 2), new Color(139, 105, 20));

        if (_font != null)
        {
            spriteBatch.DrawString(_font, _tank.Name, new Vector2(padding, panelY + 8), new Color(220, 180, 60));
            spriteBatch.DrawString(_font, $"State: {_tank.State}", new Vector2(padding, panelY + 26), Color.White);
            spriteBatch.DrawString(_font, $"{_tank.CurrentLiters:F1}L / {_tank.CapacityLiters}L", new Vector2(padding, panelY + 44), Color.White);
        }

        int stateCount = 6;
        int stateIndex = (int)_tank.State;
        int barW = w - padding * 2;
        int barH = 8;
        int barY = panelY + 65;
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

        spriteBatch.Draw(_pixel, new Rectangle(padding, panelY + padding, 16, 16), barColor);

        if (_font != null)
        {
            int hintY = panelY + panelH - 22;
            spriteBatch.DrawString(_font, "[N] Next  [E] Close", new Vector2(padding, hintY), new Color(140, 140, 140));
        }
    }

    public void Close() => IsOpen = false;

    private static Texture2D CreatePixel(GraphicsDevice gd)
    {
        var t = new Texture2D(gd, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
