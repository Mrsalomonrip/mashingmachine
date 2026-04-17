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
    private bool _showMenu = true;

    public bool IsOpen { get; private set; } = true;

    private static readonly (TankState state, string label)[] StateMenu = new[]
    {
        (TankState.Empty,      "[1] Empty"),
        (TankState.Preparing,  "[2] Preparing"),
        (TankState.Brewing,    "[3] Brewing"),
        (TankState.Fermenting, "[4] Fermenting"),
        (TankState.Ready,      "[5] Ready"),
        (TankState.Cleaning,   "[6] Cleaning")
    };

    public TankPanel(ITank tank, InputManager input, SpriteFont? font = null)
    {
        _tank = tank;
        _input = input;
        _font = font;
    }

    public void Update(GameTime gameTime)
    {
        if (_input.IsHeld(Keys.W) || _input.IsHeld(Keys.A) ||
            _input.IsHeld(Keys.S) || _input.IsHeld(Keys.D) ||
            _input.IsHeld(Keys.Up) || _input.IsHeld(Keys.Down) ||
            _input.IsHeld(Keys.Left) || _input.IsHeld(Keys.Right))
        {
            Close();
            return;
        }

        if (_showMenu)
        {
            for (int i = 0; i < StateMenu.Length; i++)
            {
                if (_input.IsPressed(Keys.D1 + i))
                {
                    _tank.SetState(StateMenu[i].state);
                    _showMenu = false;
                }
            }
        }

        if (_input.IsPressed(Keys.E))
            Close();
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        _pixel ??= CreatePixel(graphicsDevice);

        int w = graphicsDevice.Viewport.Width;
        int h = graphicsDevice.Viewport.Height;
        int panelH = _showMenu ? 200 : 130;
        int panelY = h - panelH;
        int padding = 12;

        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, panelH), new Color(20, 15, 10, 230));
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, 2), new Color(139, 105, 20));

        if (_font != null)
        {
            spriteBatch.DrawString(_font, _tank.Name, new Vector2(padding, panelY + 8), new Color(220, 180, 60));

            if (_showMenu)
            {
                spriteBatch.DrawString(_font, "Choose state:", new Vector2(padding, panelY + 28), Color.White);
                for (int i = 0; i < StateMenu.Length; i++)
                {
                    spriteBatch.DrawString(_font, StateMenu[i].label,
                        new Vector2(padding, panelY + 48 + i * 18),
                        new Color(160, 220, 160));
                }
            }
            else
            {
                spriteBatch.DrawString(_font, $"State: {_tank.State}", new Vector2(padding, panelY + 26), Color.White);
                spriteBatch.DrawString(_font, $"{_tank.CurrentLiters:F1}L / {_tank.CapacityLiters}L", new Vector2(padding, panelY + 44), Color.White);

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

                spriteBatch.DrawString(_font, "[E] Back", new Vector2(padding, panelY + panelH - 22), new Color(140, 140, 140));
            }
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
