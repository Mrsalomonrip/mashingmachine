using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BreweryGame.Core;
using BreweryGame.Systems;

namespace BreweryGame.UI;

public class ClientPanel : IPanel
{
    private readonly InventoryManager _inventory;
    private readonly EconomyManager _economy;
    private readonly MarketSystem _market;
    private readonly ContractSystem _contracts;
    private readonly InputManager _input;
    private readonly SpriteFont? _font;

    private Texture2D? _pixel;

    private int _activeTab = 0; // 0 = Quick Sale, 1 = Contracts

    // Tab 1 state
    private string[] _beerStyles = Array.Empty<string>();
    private float[] _sellAmounts = Array.Empty<float>();
    private int _selectedBeerRow = 0;

    // Tab 2 state
    private int _selectedContractRow = 0;
    private bool _inAvailableSection = false; // false = active contracts, true = available
    private string _statusMessage = "";
    private float _statusTimer = 0f;

    // Buttons — tab 1
    private UIButton[] _tab1MinusButtons = Array.Empty<UIButton>();
    private UIButton[] _tab1PlusButtons = Array.Empty<UIButton>();
    private UIButton _sellAllButton;
    private UIButton _tab1EscButton;

    // Buttons — tab 2
    private UIButton[] _fulfillButtons = Array.Empty<UIButton>();
    private UIButton[] _acceptButtons = Array.Empty<UIButton>();
    private UIButton _tab2EscButton;

    // Tab header buttons
    private UIButton _tab1Header;
    private UIButton _tab2Header;

    private const int PanelH = 260;
    private const int Padding = 14;
    private const int RowH = 22;

    public bool IsOpen { get; private set; } = true;
    public bool HandledClick { get; private set; }

    public ClientPanel(InventoryManager inventory, EconomyManager economy, MarketSystem market,
        ContractSystem contracts, InputManager input, SpriteFont? font)
    {
        _inventory = inventory;
        _economy = economy;
        _market = market;
        _contracts = contracts;
        _input = input;
        _font = font;
    }

    public void Update(GameTime gameTime)
    {
        // Tick status message timer
        if (_statusTimer > 0f)
        {
            _statusTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_statusTimer <= 0f)
                _statusMessage = "";
        }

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

        // Tab switch
        if (_input.IsPressed(Keys.D1))
            _activeTab = 0;
        if (_input.IsPressed(Keys.D2))
            _activeTab = 1;

        var mouse = _input.MousePosition;

        // Tab header clicks
        if (_tab1Header.IsClicked(mouse, _input)) _activeTab = 0;
        if (_tab2Header.IsClicked(mouse, _input)) _activeTab = 1;

        if (_activeTab == 0)
            UpdateTab1(mouse);
        else
            UpdateTab2(mouse);
    }

    private void RefreshBeerStyles()
    {
        var styles = _inventory.AllFinishedBeer
            .Where(kv => kv.Value > 0f)
            .Select(kv => kv.Key)
            .ToArray();

        if (!styles.SequenceEqual(_beerStyles))
        {
            _beerStyles = styles;
            _sellAmounts = new float[_beerStyles.Length];
            _tab1MinusButtons = new UIButton[_beerStyles.Length];
            _tab1PlusButtons = new UIButton[_beerStyles.Length];
            _selectedBeerRow = Math.Min(_selectedBeerRow, Math.Max(0, _beerStyles.Length - 1));
        }
    }

    private void UpdateTab1(Vector2 mouse)
    {
        RefreshBeerStyles();

        if (_beerStyles.Length == 0) return;

        // Navigate rows
        if (_input.IsPressed(Keys.Up))
            _selectedBeerRow = Math.Max(0, _selectedBeerRow - 1);
        if (_input.IsPressed(Keys.Down))
            _selectedBeerRow = Math.Min(_beerStyles.Length - 1, _selectedBeerRow + 1);

        // Change sell amount
        if (_input.IsPressed(Keys.Left))
        {
            _sellAmounts[_selectedBeerRow] = Math.Max(0f, _sellAmounts[_selectedBeerRow] - 1f);
        }
        if (_input.IsPressed(Keys.Right))
        {
            float available = _inventory.AllFinishedBeer.TryGetValue(_beerStyles[_selectedBeerRow], out float v) ? v : 0f;
            _sellAmounts[_selectedBeerRow] = Math.Min(available, _sellAmounts[_selectedBeerRow] + 1f);
        }

        // Enter — sell all with amounts > 0
        if (_input.IsPressed(Keys.Enter))
            SellAll();

        // Mouse
        for (int i = 0; i < _beerStyles.Length; i++)
        {
            if (_tab1MinusButtons.Length > i && _tab1MinusButtons[i].IsClicked(mouse, _input))
                _sellAmounts[i] = Math.Max(0f, _sellAmounts[i] - 1f);
            if (_tab1PlusButtons.Length > i && _tab1PlusButtons[i].IsClicked(mouse, _input))
            {
                float available = _inventory.AllFinishedBeer.TryGetValue(_beerStyles[i], out float v) ? v : 0f;
                _sellAmounts[i] = Math.Min(available, _sellAmounts[i] + 1f);
            }
        }
        if (_sellAllButton.IsClicked(mouse, _input))
            SellAll();
        if (_tab1EscButton.IsClicked(mouse, _input))
            Close();
    }

    private void SellAll()
    {
        for (int i = 0; i < _beerStyles.Length; i++)
        {
            if (_sellAmounts[i] <= 0f) continue;
            string style = _beerStyles[i];
            float amount = _sellAmounts[i];

            if (!_inventory.ConsumeFinishedBeer(style, amount)) continue;

            float income = _market.IsSaturated(style)
                ? 0f
                : _market.GetSellPrice(style) * 0.8f * amount;

            _economy.AddMoney(income);
            _market.RegisterSale(style, amount);
            _sellAmounts[i] = 0f;
        }
        RefreshBeerStyles();
    }

    private float Tab1Total()
    {
        float total = 0f;
        for (int i = 0; i < _beerStyles.Length; i++)
        {
            if (_market.IsSaturated(_beerStyles[i])) continue;
            total += _market.GetSellPrice(_beerStyles[i]) * 0.8f * _sellAmounts[i];
        }
        return total;
    }

    private void UpdateTab2(Vector2 mouse)
    {
        var active = _contracts.Active;
        var available = _contracts.Available;

        // Section switching with Up/Down
        if (_input.IsPressed(Keys.Up))
        {
            if (_inAvailableSection)
            {
                if (_selectedContractRow > 0)
                    _selectedContractRow--;
                else
                {
                    _inAvailableSection = false;
                    _selectedContractRow = Math.Max(0, active.Count - 1);
                }
            }
            else
            {
                if (_selectedContractRow > 0)
                    _selectedContractRow--;
            }
        }
        if (_input.IsPressed(Keys.Down))
        {
            if (!_inAvailableSection)
            {
                if (_selectedContractRow < active.Count - 1)
                    _selectedContractRow++;
                else if (available.Count > 0)
                {
                    _inAvailableSection = true;
                    _selectedContractRow = 0;
                }
            }
            else
            {
                if (_selectedContractRow < available.Count - 1)
                    _selectedContractRow++;
            }
        }

        // Enter — action on selected item
        if (_input.IsPressed(Keys.Enter))
        {
            if (!_inAvailableSection && active.Count > 0 && _selectedContractRow < active.Count)
            {
                var contract = active[_selectedContractRow];
                if (!_contracts.FulfillContract(contract.Id))
                    ShowStatus("Brak piwa do realizacji kontraktu!");
            }
            else if (_inAvailableSection && available.Count > 0 && _selectedContractRow < available.Count)
            {
                var contract = available[_selectedContractRow];
                if (!_contracts.AcceptContract(contract.Id))
                    ShowStatus("Max 2 aktywnych kontraktow!");
            }
        }

        // Mouse — fulfill buttons
        for (int i = 0; i < _fulfillButtons.Length && i < active.Count; i++)
        {
            if (_fulfillButtons[i].IsClicked(mouse, _input))
            {
                if (!_contracts.FulfillContract(active[i].Id))
                    ShowStatus("Brak piwa do realizacji kontraktu!");
            }
        }

        // Mouse — accept buttons
        for (int i = 0; i < _acceptButtons.Length && i < available.Count; i++)
        {
            if (_acceptButtons[i].IsClicked(mouse, _input))
            {
                if (!_contracts.AcceptContract(available[i].Id))
                    ShowStatus("Max 2 aktywnych kontraktow!");
            }
        }

        if (_tab2EscButton.IsClicked(mouse, _input))
            Close();
    }

    private void ShowStatus(string msg)
    {
        _statusMessage = msg;
        _statusTimer = 3f;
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

        // Tab headers
        int tab1X = Padding;
        int tab2X = Padding + 180;
        int tabY = panelY + 6;

        _tab1Header = new UIButton(new Rectangle(tab1X - 4, tabY - 2, 160, 20), "[1] Szybka sprzedaz");
        _tab2Header = new UIButton(new Rectangle(tab2X - 4, tabY - 2, 140, 20), "[2] Kontrakty");

        // Active tab highlight
        var tab1Bg = _activeTab == 0 ? new Color(80, 60, 20) : new Color(40, 30, 10);
        var tab2Bg = _activeTab == 1 ? new Color(80, 60, 20) : new Color(40, 30, 10);
        spriteBatch.Draw(_pixel, _tab1Header.Bounds, tab1Bg);
        spriteBatch.Draw(_pixel, _tab2Header.Bounds, tab2Bg);

        var tab1Color = _activeTab == 0 ? new Color(220, 180, 60) : new Color(160, 130, 50);
        var tab2Color = _activeTab == 1 ? new Color(220, 180, 60) : new Color(160, 130, 50);
        spriteBatch.DrawString(_font, "[1] Szybka sprzedaz", new Vector2(tab1X, tabY), tab1Color);
        spriteBatch.DrawString(_font, "[2] Kontrakty",        new Vector2(tab2X, tabY), tab2Color);

        spriteBatch.Draw(_pixel, new Rectangle(0, panelY + 26, w, 1), new Color(139, 105, 20));

        if (_activeTab == 0)
            DrawTab1(spriteBatch, graphicsDevice, panelY, w, mouse);
        else
            DrawTab2(spriteBatch, graphicsDevice, panelY, w, mouse);
    }

    private void DrawTab1(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice, int panelY, int w, Vector2 mouse)
    {
        RefreshBeerStyles();

        int contentY = panelY + 30;
        spriteBatch.DrawString(_font!, "Szybka sprzedaz (cena x0.8)",
            new Vector2(Padding, contentY), Color.White);

        contentY += 18;
        spriteBatch.DrawString(_font!, "Magazyn gotowego piwa:",
            new Vector2(Padding, contentY), Color.Gray);

        contentY += 18;

        if (_beerStyles.Length == 0)
        {
            spriteBatch.DrawString(_font!, "(brak piwa w magazynie)",
                new Vector2(Padding, contentY), Color.Gray);
        }
        else
        {
            // Ensure button arrays are sized
            if (_tab1MinusButtons.Length != _beerStyles.Length)
            {
                _tab1MinusButtons = new UIButton[_beerStyles.Length];
                _tab1PlusButtons = new UIButton[_beerStyles.Length];
            }

            for (int i = 0; i < _beerStyles.Length; i++)
            {
                int rowY = contentY + i * RowH;
                bool selected = i == _selectedBeerRow;
                string style = _beerStyles[i];

                if (selected)
                    spriteBatch.Draw(_pixel!, new Rectangle(0, rowY - 1, w, RowH), new Color(60, 50, 20, 120));

                float available = _inventory.AllFinishedBeer.TryGetValue(style, out float v) ? v : 0f;
                bool saturated = _market.IsSaturated(style);
                Color nameColor = selected ? new Color(255, 220, 80) : Color.White;

                // Style name + available
                spriteBatch.DrawString(_font!, $"{style}  {available:F0}L",
                    new Vector2(Padding, rowY), nameColor);

                // Arrow + [-] qty [+]
                int ctrlX = Padding + 160;
                spriteBatch.DrawString(_font!, "->", new Vector2(ctrlX - 22, rowY), Color.Gray);

                _tab1MinusButtons[i] = new UIButton(new Rectangle(ctrlX, rowY, 20, 16), "-");
                DrawSmallButton(spriteBatch, _tab1MinusButtons[i], mouse, "-");

                spriteBatch.DrawString(_font!, _sellAmounts[i].ToString("F0").PadLeft(3),
                    new Vector2(ctrlX + 24, rowY), Color.White);

                _tab1PlusButtons[i] = new UIButton(new Rectangle(ctrlX + 58, rowY, 20, 16), "+");
                DrawSmallButton(spriteBatch, _tab1PlusButtons[i], mouse, "+");

                // Saturation warning
                if (saturated)
                {
                    int days = _market.SaturationDaysRemaining(style);
                    spriteBatch.DrawString(_font!,
                        $"! rynek nasycony ({days} dni)",
                        new Vector2(ctrlX + 84, rowY), new Color(255, 180, 50));
                }
            }
        }

        // Status message
        int statusY = panelY + PanelH - 56;
        if (!string.IsNullOrEmpty(_statusMessage))
        {
            spriteBatch.DrawString(_font!, _statusMessage,
                new Vector2(Padding, statusY), new Color(255, 100, 100));
        }

        // Bottom bar
        int bottomY = panelY + PanelH - 36;
        spriteBatch.Draw(_pixel!, new Rectangle(0, bottomY, w, 1), new Color(139, 105, 20));

        float total = Tab1Total();
        spriteBatch.DrawString(_font!, $"Lacznie: {total:F0} zl",
            new Vector2(Padding, bottomY + 8), new Color(220, 200, 100));

        // [Sprzedaj] button
        int sellX = Padding + 170;
        _sellAllButton = new UIButton(new Rectangle(sellX, bottomY + 6, 80, 20), "Sprzedaj");
        var sellBg = _sellAllButton.IsHovered(mouse)
            ? new Color(60, 140, 60) : new Color(30, 90, 30);
        spriteBatch.Draw(_pixel!, _sellAllButton.Bounds, sellBg);
        spriteBatch.DrawString(_font!, "Sprzedaj", new Vector2(sellX + 4, bottomY + 8), Color.White);

        // [Esc] button
        int escX = sellX + 86;
        _tab1EscButton = new UIButton(new Rectangle(escX, bottomY + 6, 42, 20), "Esc");
        var escBg = _tab1EscButton.IsHovered(mouse)
            ? new Color(140, 60, 60) : new Color(80, 40, 40);
        spriteBatch.Draw(_pixel!, _tab1EscButton.Bounds, escBg);
        spriteBatch.DrawString(_font!, "Esc", new Vector2(escX + 6, bottomY + 8), Color.White);
    }

    private void DrawTab2(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice, int panelY, int w, Vector2 mouse)
    {
        var active = _contracts.Active;
        var available = _contracts.Available;

        int contentY = panelY + 30;

        // ACTIVE section
        spriteBatch.DrawString(_font!, "AKTYWNE:", new Vector2(Padding, contentY), new Color(200, 200, 80));
        contentY += 18;

        _fulfillButtons = new UIButton[active.Count];

        if (active.Count == 0)
        {
            spriteBatch.DrawString(_font!, "  (brak aktywnych)", new Vector2(Padding, contentY), Color.Gray);
            contentY += RowH;
        }
        else
        {
            for (int i = 0; i < active.Count; i++)
            {
                int rowY = contentY + i * RowH;
                bool selected = !_inAvailableSection && i == _selectedContractRow;
                var c = active[i];

                if (selected)
                    spriteBatch.Draw(_pixel!, new Rectangle(0, rowY - 1, w, RowH), new Color(60, 50, 20, 120));

                int daysLeft = c.DeadlineDays - c.DaysElapsed;
                Color nameColor = selected ? new Color(255, 220, 80) : Color.White;
                spriteBatch.DrawString(_font!,
                    $"  {c.BeerStyle}  {c.LitersRequired:F0}L  pozostalo: {daysLeft} dni  +{c.RewardMoney:F0} zl",
                    new Vector2(Padding, rowY), nameColor);

                // [Wypelnij] button
                int btnX = w - 110;
                _fulfillButtons[i] = new UIButton(new Rectangle(btnX, rowY, 90, 16), "Wypelnij");
                bool hasBeer = _inventory.GetFinishedBeer(c.BeerStyle) >= c.LitersRequired;
                var btnBg = hasBeer
                    ? (_fulfillButtons[i].IsHovered(mouse) ? new Color(60, 120, 60) : new Color(30, 80, 30))
                    : new Color(50, 50, 50);
                spriteBatch.Draw(_pixel!, _fulfillButtons[i].Bounds, btnBg);
                spriteBatch.DrawString(_font!, "Wypelnij",
                    new Vector2(btnX + 4, rowY), hasBeer ? Color.White : Color.Gray);
            }
            contentY += active.Count * RowH;
        }

        contentY += 6;

        // AVAILABLE section
        spriteBatch.DrawString(_font!, "DOSTEPNE:", new Vector2(Padding, contentY), new Color(180, 180, 80));
        contentY += 18;

        int maxAvailable = Math.Min(3, available.Count);
        _acceptButtons = new UIButton[maxAvailable];

        if (available.Count == 0)
        {
            spriteBatch.DrawString(_font!, "  (brak ofert)", new Vector2(Padding, contentY), Color.Gray);
            contentY += RowH;
        }
        else
        {
            for (int i = 0; i < maxAvailable; i++)
            {
                int rowY = contentY + i * RowH;
                bool selected = _inAvailableSection && i == _selectedContractRow;
                var c = available[i];

                if (selected)
                    spriteBatch.Draw(_pixel!, new Rectangle(0, rowY - 1, w, RowH), new Color(60, 50, 20, 120));

                Color nameColor = selected ? new Color(255, 220, 80) : Color.White;

                // Early bonus calc
                float earlyBonus = c.RewardMoney * 0.3f;
                spriteBatch.DrawString(_font!,
                    $"  {c.BeerStyle}  {c.LitersRequired:F0}L  termin: {c.DeadlineDays} dni  +{c.RewardMoney:F0} zl  (+{earlyBonus:F0} bonus)",
                    new Vector2(Padding, rowY), nameColor);

                // [Przyjmij] button
                int btnX = w - 120;
                _acceptButtons[i] = new UIButton(new Rectangle(btnX, rowY, 110, 16), "Przyjmij kontrakt");
                bool canAccept = active.Count < 2;
                var btnBg = canAccept
                    ? (_acceptButtons[i].IsHovered(mouse) ? new Color(60, 100, 150) : new Color(30, 60, 100))
                    : new Color(50, 50, 50);
                spriteBatch.Draw(_pixel!, _acceptButtons[i].Bounds, btnBg);
                spriteBatch.DrawString(_font!, "Przyjmij",
                    new Vector2(btnX + 4, rowY), canAccept ? Color.White : Color.Gray);
            }
        }

        // Status message
        if (!string.IsNullOrEmpty(_statusMessage))
        {
            spriteBatch.DrawString(_font!, _statusMessage,
                new Vector2(Padding, panelY + PanelH - 56), new Color(255, 100, 100));
        }

        // Bottom bar
        int bottomY = panelY + PanelH - 36;
        spriteBatch.Draw(_pixel!, new Rectangle(0, bottomY, w, 1), new Color(139, 105, 20));

        // [Esc] button
        _tab2EscButton = new UIButton(new Rectangle(Padding, bottomY + 6, 42, 20), "Esc");
        var escBg = _tab2EscButton.IsHovered(mouse)
            ? new Color(140, 60, 60) : new Color(80, 40, 40);
        spriteBatch.Draw(_pixel!, _tab2EscButton.Bounds, escBg);
        spriteBatch.DrawString(_font!, "Esc", new Vector2(Padding + 6, bottomY + 8), Color.White);
    }

    private void DrawSmallButton(SpriteBatch spriteBatch, UIButton btn, Vector2 mouse, string label)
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
