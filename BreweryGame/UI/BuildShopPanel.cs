using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BreweryGame.Core;
using BreweryGame.Systems;

namespace BreweryGame.UI;

public record BuildItem(string TankClass, string Label, int Price);

public class BuildShopPanel : IPanel
{
    private readonly InputManager _input;
    private readonly EconomyManager? _economy;
    private readonly SpriteFont? _font;
    private Texture2D? _pixel;

    public Action<string>? OnBuyTank;
    public bool IsOpen { get; private set; } = true;
    public bool HandledClick { get; private set; }

    private int _selectedRow;
    private string? _errorMsg;
    private float _errorTimer;
    private int _panelCx, _panelCy;

    private static readonly BuildItem[] Items =
    {
        new("MashTun",        "Kadz zacierowa",  100),
        new("Kettle",         "Kociol warzelny", 150),
        new("Fermentator",    "Fermentator",     120),
        new("BrightBeerTank", "Zbiornik BBT",    180),
    };

    private const int PanelW = 320;
    private const int PanelH = 210;
    private const int RowH   = 26;
    private const int Pad    = 12;

    public BuildShopPanel(InputManager input, EconomyManager? economy, SpriteFont? font)
    {
        _input   = input;
        _economy = economy;
        _font    = font;
    }

    public void Update(GameTime gameTime)
    {
        HandledClick = false;

        if (_errorTimer > 0)
            _errorTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (_input.IsPressed(Keys.Escape)) { Close(); return; }
        if (_input.IsPressed(Keys.Up))   _selectedRow = Math.Max(0, _selectedRow - 1);
        if (_input.IsPressed(Keys.Down)) _selectedRow = Math.Min(Items.Length - 1, _selectedRow + 1);
        if (_input.IsPressed(Keys.Enter)) Buy(_selectedRow);

        // Mouse: click selects row, click on already-selected row buys it
        if (_input.IsMouseButtonClicked(MouseButton.Left))
        {
            var mouse = _input.MousePosition;
            // Check if click is anywhere inside the panel background
            int cx = _panelCx;
            int cy = _panelCy;
            if (new Rectangle(cx, cy, PanelW, PanelH).Contains((int)mouse.X, (int)mouse.Y))
            {
                HandledClick = true;
                for (int i = 0; i < Items.Length; i++)
                {
                    var rowRect = GetRowRect(i);
                    if (rowRect.Contains((int)mouse.X, (int)mouse.Y))
                    {
                        if (_selectedRow == i) Buy(i);
                        else _selectedRow = i;
                        break;
                    }
                }
            }
        }
    }

    private void Buy(int row)
    {
        var item = Items[row];
        if (_economy != null && _economy.Wallet < item.Price)
        {
            _errorMsg   = "Za malo pieniedzy!";
            _errorTimer = 2f;
            return;
        }
        _economy?.SpendMoney(item.Price);
        OnBuyTank?.Invoke(item.TankClass);
        IsOpen = false;
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        _pixel ??= CreatePixel(graphicsDevice);
        if (_font == null) return;

        int cx = _panelCx = (graphicsDevice.Viewport.Width  - PanelW) / 2;
        int cy = _panelCy = (graphicsDevice.Viewport.Height - PanelH) / 2;

        spriteBatch.Draw(_pixel, new Rectangle(cx, cy, PanelW, PanelH), new Color(20, 15, 10, 245));
        DrawBorder(spriteBatch, cx, cy, PanelW, PanelH, new Color(139, 105, 20));

        spriteBatch.DrawString(_font, "Sklep - Sprzet produkcyjny",
            new Vector2(cx + Pad, cy + 8), new Color(220, 180, 60));

        if (_economy != null)
            spriteBatch.DrawString(_font, $"Portfel: {_economy.Wallet:F0} zl",
                new Vector2(cx + Pad, cy + 26), new Color(180, 220, 180));

        spriteBatch.Draw(_pixel, new Rectangle(cx, cy + 44, PanelW, 1), new Color(139, 105, 20));

        for (int i = 0; i < Items.Length; i++)
        {
            int rowY   = cy + 50 + i * RowH;
            bool sel   = i == _selectedRow;
            if (sel)
                spriteBatch.Draw(_pixel, new Rectangle(cx, rowY - 1, PanelW, RowH), new Color(60, 50, 20, 130));

            bool canAfford = _economy == null || _economy.Wallet >= Items[i].Price;
            Color col      = sel ? new Color(255, 220, 80) : (canAfford ? Color.White : new Color(160, 80, 80));
            Color priceCol = canAfford ? new Color(200, 200, 100) : new Color(220, 60, 60);
            spriteBatch.DrawString(_font, Items[i].Label, new Vector2(cx + Pad, rowY + 4), col);
            spriteBatch.DrawString(_font, $"{Items[i].Price} zl",
                new Vector2(cx + PanelW - 76, rowY + 4), priceCol);
        }

        if (_errorTimer > 0 && _errorMsg != null)
            spriteBatch.DrawString(_font, _errorMsg,
                new Vector2(cx + Pad, cy + PanelH - 38), new Color(255, 80, 80));

        int footerY = cy + PanelH - 24;
        spriteBatch.Draw(_pixel, new Rectangle(cx, footerY, PanelW, 1), new Color(139, 105, 20));
        spriteBatch.DrawString(_font, "[Gora/Dol] Wybor  [Enter] Kup  [Esc] Zamknij",
            new Vector2(cx + Pad, footerY + 6), Color.Gray);
    }

    private Rectangle GetRowRect(int i) =>
        new Rectangle(_panelCx, _panelCy + 49 + i * RowH, PanelW, RowH);

    private void DrawBorder(SpriteBatch sb, int x, int y, int w, int h, Color c)
    {
        sb.Draw(_pixel!, new Rectangle(x,         y,         w, 2), c);
        sb.Draw(_pixel!, new Rectangle(x,         y + h - 2, w, 2), c);
        sb.Draw(_pixel!, new Rectangle(x,         y,         2, h), c);
        sb.Draw(_pixel!, new Rectangle(x + w - 2, y,         2, h), c);
    }

    public void Close() => IsOpen = false;

    private static Texture2D CreatePixel(GraphicsDevice gd)
    {
        var t = new Texture2D(gd, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
