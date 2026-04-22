using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Core;
using BreweryGame.Entities.Tanks;

namespace BreweryGame.UI;

/// <summary>
/// Info panel for Kettle: state (czysty / w użytku / brudny) and current contents.
/// </summary>
public class KettleInfoPanel : IPanel
{
    private readonly TankBase _tank;
    private readonly InputManager _input;
    private readonly SpriteFont? _font;
    private Texture2D? _pixel;

    public bool IsOpen { get; private set; } = true;
    public bool HandledClick { get; private set; }

    private const int PanelH = 100;
    private const int Pad    = 14;
    private const int BtnW   = 130;
    private const int BtnH   = 20;

    public KettleInfoPanel(ITank tank, InputManager input, SpriteFont? font = null)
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

        // Zawartość / kolejka
        string zawartoscLabel = _tank.State switch
        {
            TankState.Empty    => "Pusto",
            TankState.Cleaning => "Czyszczenie...",
            TankState.Ready    => $"{_tank.Contents}  {_tank.CurrentLiters:F1}L — gotowe do przelania",
            _                  => string.IsNullOrEmpty(_tank.Contents)
                                    ? "Trwa gotowanie..."
                                    : $"{_tank.Contents}  {_tank.CurrentLiters:F1}L / {_tank.CapacityLiters}L"
        };
        spriteBatch.DrawString(_font, $"Zawartosc: {zawartoscLabel}",
            new Vector2(Pad, panelY + 46), Color.White);

        // Pojemność
        spriteBatch.DrawString(_font, $"Pojemnosc: {_tank.CapacityLiters}L",
            new Vector2(Pad, panelY + 66), new Color(140, 140, 140));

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
