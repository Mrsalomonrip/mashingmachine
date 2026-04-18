using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BreweryGame.Core;
using BreweryGame.Systems;

namespace BreweryGame.UI;

public class ShopPanel : IPanel
{
    private readonly InventoryManager _inventory;
    private readonly EconomyManager _economy;
    private readonly MarketSystem _market;
    private readonly InputManager _input;
    private readonly SpriteFont? _font;

    private Texture2D? _pixel;

    private readonly int[] _quantities = new int[5];
    private int _selectedRow = 0;

    // Layout constants
    private const int PanelH = 240;
    private const int Padding = 14;
    private const int RowH = 22;

    // Per-row buttons (set during Draw, used during Update)
    private readonly UIButton[] _minusButtons = new UIButton[5];
    private readonly UIButton[] _plusButtons = new UIButton[5];
    private readonly UIButton[] _buyRowButtons = new UIButton[5];
    private UIButton _buyAllButton;
    private UIButton _escButton;

    private static readonly IngredientType[] Ingredients =
    {
        IngredientType.Slod,
        IngredientType.Chmiel,
        IngredientType.Drozde,
        IngredientType.Butelki,
        IngredientType.Dodatki,
    };

    private static readonly string[] IngredientLabels =
    {
        "Slod (1kg)",
        "Chmiel (10g)",
        "Drozde (1op)",
        "Butelki (12)",
        "Dodatki (1op)",
    };

    private static readonly int[] IngredientPrices = { 4, 8, 6, 5, 10 };

    public bool IsOpen { get; private set; } = true;

    public ShopPanel(InventoryManager inventory, EconomyManager economy, MarketSystem market,
        InputManager input, SpriteFont? font)
    {
        _inventory = inventory;
        _economy = economy;
        _market = market;
        _input = input;
        _font = font;
    }

    public void Update(GameTime gameTime)
    {
        // Movement keys close panel
        if (_input.IsHeld(Keys.W) || _input.IsHeld(Keys.A) ||
            _input.IsHeld(Keys.S) || _input.IsHeld(Keys.D))
        {
            Close();
            return;
        }

        if (_input.IsPressed(Keys.Escape))
        {
            Close();
            return;
        }

        // Navigate rows
        if (_input.IsPressed(Keys.Up))
            _selectedRow = Math.Max(0, _selectedRow - 1);
        if (_input.IsPressed(Keys.Down))
            _selectedRow = Math.Min(Ingredients.Length - 1, _selectedRow + 1);

        // Change quantity for selected row
        if (_input.IsPressed(Keys.Left))
            _quantities[_selectedRow] = Math.Max(0, _quantities[_selectedRow] - 1);
        if (_input.IsPressed(Keys.Right))
            _quantities[_selectedRow]++;

        // Enter — buy selected row
        if (_input.IsPressed(Keys.Enter))
            BuyRow(_selectedRow);

        // B — buy all
        if (_input.IsPressed(Keys.B))
            BuyAll();

        // Mouse
        var mouse = _input.MousePosition;
        for (int i = 0; i < Ingredients.Length; i++)
        {
            if (_minusButtons[i].IsClicked(mouse, _input))
                _quantities[i] = Math.Max(0, _quantities[i] - 1);
            if (_plusButtons[i].IsClicked(mouse, _input))
                _quantities[i]++;
            if (_buyRowButtons[i].IsClicked(mouse, _input))
                BuyRow(i);
        }
        if (_buyAllButton.IsClicked(mouse, _input))
            BuyAll();
        if (_escButton.IsClicked(mouse, _input))
            Close();
    }

    private void BuyRow(int row)
    {
        if (_quantities[row] <= 0) return;
        var type = Ingredients[row];
        float price = _market.GetBuyPrice(type);
        float total = price * _quantities[row];
        if (_economy.SpendMoney(total))
        {
            _inventory.AddIngredient(type, _quantities[row]);
            _market.RegisterPurchase(type, _quantities[row]);
            _quantities[row] = 0;
        }
    }

    private void BuyAll()
    {
        for (int i = 0; i < Ingredients.Length; i++)
            BuyRow(i);
    }

    private float TotalCost()
    {
        float total = 0;
        for (int i = 0; i < Ingredients.Length; i++)
            total += _market.GetBuyPrice(Ingredients[i]) * _quantities[i];
        return total;
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        _pixel ??= CreatePixel(graphicsDevice);

        int w = graphicsDevice.Viewport.Width;
        int h = graphicsDevice.Viewport.Height;
        int panelY = h - PanelH;

        // Background & border
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, PanelH), new Color(20, 15, 10, 230));
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, 2), new Color(139, 105, 20));

        if (_font == null) return;

        var mouse = _input.MousePosition;

        // Title
        spriteBatch.DrawString(_font, "Sklep - Skladniki",
            new Vector2(Padding, panelY + 6), new Color(220, 180, 60));

        // Wallet
        spriteBatch.DrawString(_font, $"Portfel: {_economy.Wallet:F0} zl",
            new Vector2(Padding, panelY + 24), new Color(180, 220, 180));

        // Header separator
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY + 40, w, 1), new Color(139, 105, 20));

        // Column headers
        spriteBatch.DrawString(_font, "Skladnik",   new Vector2(Padding, panelY + 44), Color.Gray);
        spriteBatch.DrawString(_font, "Cena/szt",   new Vector2(Padding + 160, panelY + 44), Color.Gray);
        spriteBatch.DrawString(_font, "Kup",        new Vector2(Padding + 260, panelY + 44), Color.Gray);

        spriteBatch.Draw(_pixel, new Rectangle(0, panelY + 60, w, 1), new Color(80, 70, 50));

        // Rows
        int rowsStartY = panelY + 64;
        for (int i = 0; i < Ingredients.Length; i++)
        {
            int rowY = rowsStartY + i * RowH;
            bool selected = i == _selectedRow;

            // Row highlight
            if (selected)
                spriteBatch.Draw(_pixel, new Rectangle(0, rowY - 1, w, RowH), new Color(60, 50, 20, 120));

            Color labelColor = selected ? new Color(255, 220, 80) : Color.White;

            // Ingredient name
            spriteBatch.DrawString(_font, IngredientLabels[i], new Vector2(Padding, rowY), labelColor);

            // Price (from market)
            float price = _market.GetBuyPrice(Ingredients[i]);
            spriteBatch.DrawString(_font, $"{price:F0} zl", new Vector2(Padding + 160, rowY), new Color(200, 200, 100));

            // [-] button
            int btnBaseX = Padding + 260;
            _minusButtons[i] = new UIButton(new Rectangle(btnBaseX, rowY, 20, 16), "-");
            DrawButton(spriteBatch, _minusButtons[i], mouse, "-");

            // Quantity
            spriteBatch.DrawString(_font, _quantities[i].ToString("D2"),
                new Vector2(btnBaseX + 24, rowY), Color.White);

            // [+] button
            _plusButtons[i] = new UIButton(new Rectangle(btnBaseX + 50, rowY, 20, 16), "+");
            DrawButton(spriteBatch, _plusButtons[i], mouse, "+");

            // [Kup] button
            _buyRowButtons[i] = new UIButton(new Rectangle(btnBaseX + 76, rowY, 36, 16), "Kup");
            var buyBg = _buyRowButtons[i].IsHovered(mouse)
                ? new Color(60, 120, 60) : new Color(30, 80, 30);
            spriteBatch.Draw(_pixel, _buyRowButtons[i].Bounds, buyBg);
            spriteBatch.DrawString(_font, "Kup", new Vector2(btnBaseX + 80, rowY), Color.White);
        }

        // Bottom separator
        int bottomY = panelY + PanelH - 36;
        spriteBatch.Draw(_pixel, new Rectangle(0, bottomY, w, 1), new Color(139, 105, 20));

        // Total cost
        float totalCost = TotalCost();
        spriteBatch.DrawString(_font, $"Razem: {totalCost:F0} zl",
            new Vector2(Padding, bottomY + 8), new Color(220, 200, 100));

        // [Kup wszystko] button
        int buyAllX = Padding + 200;
        _buyAllButton = new UIButton(new Rectangle(buyAllX, bottomY + 6, 110, 20), "Kup wszystko");
        var buyAllBg = _buyAllButton.IsHovered(mouse)
            ? new Color(80, 140, 80) : new Color(40, 100, 40);
        spriteBatch.Draw(_pixel, _buyAllButton.Bounds, buyAllBg);
        spriteBatch.DrawString(_font, "Kup wszystko", new Vector2(buyAllX + 4, bottomY + 8), Color.White);

        // [Esc] button
        int escX = buyAllX + 116;
        _escButton = new UIButton(new Rectangle(escX, bottomY + 6, 42, 20), "Esc");
        var escBg = _escButton.IsHovered(mouse)
            ? new Color(140, 60, 60) : new Color(80, 40, 40);
        spriteBatch.Draw(_pixel, _escButton.Bounds, escBg);
        spriteBatch.DrawString(_font, "Esc", new Vector2(escX + 6, bottomY + 8), Color.White);
    }

    private void DrawButton(SpriteBatch spriteBatch, UIButton btn, Vector2 mouse, string label)
    {
        var bg = btn.IsHovered(mouse) ? new Color(120, 100, 40) : new Color(70, 60, 20);
        spriteBatch.Draw(_pixel!, btn.Bounds, bg);
        spriteBatch.DrawString(_font!, label, new Vector2(btn.Bounds.X + 4, btn.Bounds.Y), Color.White);
    }

    public void Close() => IsOpen = false;

    private static Texture2D CreatePixel(GraphicsDevice gd)
    {
        var t = new Texture2D(gd, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
