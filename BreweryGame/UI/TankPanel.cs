using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Core;
using BreweryGame.Entities.Tanks;

namespace BreweryGame.UI;

/// <summary>
/// Info panel for Fermentator and BrightBeerTank:
/// state, temperature (placeholder), fermentation time with progress bar.
/// </summary>
public class TankPanel : IPanel
{
    private readonly TankBase _tank;
    private readonly InputManager _input;
    private readonly SpriteFont? _font;
    private Texture2D? _pixel;

    public bool IsOpen { get; private set; } = true;
    public bool HandledClick { get; private set; }

    private const int PanelH  = 140;
    private const int Pad     = 14;
    private const int BarH    = 10;
    private const int BtnW    = 130;
    private const int BtnH    = 20;

    public TankPanel(ITank tank, InputManager input, SpriteFont? font = null)
    {
        _tank  = (TankBase)tank;
        _input = input;
        _font  = font;
    }

    public void Update(GameTime gameTime)
    {
        HandledClick = false;
        if (_tank.State == TankState.Cleaning && _input.IsMouseButtonClicked(MouseButton.Left))
        {
            var mouse = _input.MousePosition;
            if (_cleanBtnRect.Contains((int)mouse.X, (int)mouse.Y))
            {
                _tank.SetState(TankState.Empty);
                HandledClick = true;
            }
        }
    }

    private Rectangle _cleanBtnRect;

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        _pixel ??= CreatePixel(graphicsDevice);
        if (_font == null) return;

        int w     = graphicsDevice.Viewport.Width;
        int h     = graphicsDevice.Viewport.Height;
        int panelY = h - PanelH;

        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, PanelH), new Color(20, 15, 10, 230));
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, 2), new Color(139, 105, 20));

        // Title
        spriteBatch.DrawString(_font, _tank.Name,
            new Vector2(Pad, panelY + 8), new Color(220, 180, 60));

        // Stan
        string stanLabel = _tank.State switch
        {
            TankState.Empty    => "Czysty",
            TankState.Cleaning => "Brudny",
            _                  => "W uzyciu"
        };
        var stanColor = _tank.State switch
        {
            TankState.Empty    => new Color(140, 200, 140),
            TankState.Cleaning => new Color(200, 120, 80),
            _                  => new Color(220, 200, 100)
        };
        spriteBatch.DrawString(_font, $"Stan: {stanLabel}",
            new Vector2(Pad, panelY + 26), stanColor);

        // Zawartość
        string zawartoscLabel = string.IsNullOrEmpty(_tank.Contents) ? "Pusty" : _tank.Contents;
        spriteBatch.DrawString(_font, $"Zawartosc: {zawartoscLabel}  {_tank.CurrentLiters:F1}L / {_tank.CapacityLiters}L",
            new Vector2(Pad, panelY + 44), Color.White);

        // Temperatura (placeholder)
        spriteBatch.DrawString(_font, "Temperatura: 18\u00b0C",
            new Vector2(Pad + 300, panelY + 44), new Color(160, 200, 220));

        // Progress bar
        int barY  = panelY + 66;
        int barW  = w - Pad * 2;
        float pct = _tank.StateProgress;
        int filled = (int)(pct * barW);

        spriteBatch.Draw(_pixel, new Rectangle(Pad, barY, barW, BarH), new Color(40, 40, 40));
        if (filled > 0)
        {
            var barColor = _tank.State switch
            {
                TankState.Fermenting => new Color(30, 100, 220),
                TankState.Ready      => Color.LimeGreen,
                TankState.Brewing    => new Color(255, 140, 0),
                _                    => Color.Gray
            };
            spriteBatch.Draw(_pixel, new Rectangle(Pad, barY, filled, BarH), barColor);
        }
        // Border
        spriteBatch.Draw(_pixel, new Rectangle(Pad, barY, barW, 1), new Color(80, 80, 80));
        spriteBatch.Draw(_pixel, new Rectangle(Pad, barY + BarH - 1, barW, 1), new Color(80, 80, 80));

        // Percentage label
        spriteBatch.DrawString(_font, $"Postep: {pct * 100:F0}%",
            new Vector2(Pad, barY + BarH + 6), new Color(160, 160, 160));

        // "Wyczyść ręcznie" button — only when dirty/cleaning
        if (_tank.State == TankState.Cleaning)
        {
            int btnX = w - Pad - BtnW;
            int btnY = panelY + PanelH - BtnH - 10;
            _cleanBtnRect = new Rectangle(btnX, btnY, BtnW, BtnH);
            spriteBatch.Draw(_pixel, _cleanBtnRect, new Color(80, 40, 20));
            spriteBatch.DrawString(_font, "Wyczys reczenie",
                new Vector2(btnX + 6, btnY + 3), new Color(220, 180, 60));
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
