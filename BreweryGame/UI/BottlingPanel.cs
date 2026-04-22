using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BreweryGame.Core;
using BreweryGame.Entities.Tanks;
using BreweryGame.Systems;

namespace BreweryGame.UI;

public class BottlingPanel : IPanel
{
    private readonly ITank _tank;
    private readonly InventoryManager _inventory;
    private readonly InputManager _input;
    private readonly SpriteFont? _font;

    private Texture2D? _pixel;
    private string? _errorMessage;

    private UIButton _bottleButton;
    private UIButton _cancelButton;

    public bool IsOpen { get; private set; } = true;
    public bool HandledClick { get; private set; }

    // 1 pack of Butelki = 12 bottles = enough for 12L
    private int BottlePacksNeeded => (int)Math.Ceiling(_tank.CurrentLiters / 12.0);

    public BottlingPanel(ITank tank, InventoryManager inventory, InputManager input, SpriteFont? font)
    {
        _tank = tank;
        _inventory = inventory;
        _input = input;
        _font = font;
    }

    public void Update(GameTime gameTime)
    {
        // Movement keys close panel
        if (_input.IsHeld(Keys.W) || _input.IsHeld(Keys.A) ||
            _input.IsHeld(Keys.S) || _input.IsHeld(Keys.D) ||
            _input.IsHeld(Keys.Up) || _input.IsHeld(Keys.Down) ||
            _input.IsHeld(Keys.Left) || _input.IsHeld(Keys.Right))
        {
            Close();
            return;
        }

        if (_input.IsPressed(Keys.Enter))
        {
            TryBottle();
            return;
        }

        if (_input.IsPressed(Keys.Escape))
        {
            Close();
            return;
        }

        var mouse = _input.MousePosition;

        if (_bottleButton.IsClicked(mouse, _input))
        {
            TryBottle();
            return;
        }

        if (_cancelButton.IsClicked(mouse, _input))
        {
            Close();
        }
    }

    private void TryBottle()
    {
        int packsNeeded = BottlePacksNeeded;
        int have = _inventory.GetIngredient(IngredientType.Butelki);
        if (have < packsNeeded)
        {
            _errorMessage = "Brak butelek!";
            return;
        }

        _inventory.ConsumeIngredient(IngredientType.Butelki, packsNeeded);
        _inventory.AddFinishedBeer(_tank.Contents, _tank.CurrentLiters);
        _tank.AdvanceState();
        Close();
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        _pixel ??= CreatePixel(graphicsDevice);

        int w = graphicsDevice.Viewport.Width;
        int h = graphicsDevice.Viewport.Height;
        int panelH = 180;
        int panelY = h - panelH;
        int padding = 14;

        // Background
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, panelH), new Color(20, 15, 10, 230));
        // Border
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, 2), new Color(139, 105, 20));

        if (_font == null) return;

        var mouse = _input.MousePosition;
        int packsNeeded = BottlePacksNeeded;
        int have = _inventory.GetIngredient(IngredientType.Butelki);
        bool hasEnough = have >= packsNeeded;
        int totalBottles = packsNeeded * 12;

        // Title
        spriteBatch.DrawString(_font, $"Rozlew - {_tank.Name}",
            new Vector2(padding, panelY + 8), new Color(220, 180, 60));

        // Beer info
        spriteBatch.DrawString(_font, $"Gotowe: {_tank.Contents}  {_tank.CurrentLiters:F1}L",
            new Vector2(padding, panelY + 30), Color.White);

        // Bottle info
        int haveTotalBottles = have * 12;
        spriteBatch.DrawString(_font, $"Butelki (12szt/op): Masz {have}op = {haveTotalBottles}szt",
            new Vector2(padding, panelY + 50), Color.White);

        // Bottling plan
        var planColor = hasEnough ? new Color(120, 200, 120) : new Color(200, 100, 100);
        string planStatus = hasEnough ? "OK" : "brak";
        spriteBatch.DrawString(_font,
            $"Rozlej: {_tank.CurrentLiters:F0}L -> {totalBottles} butelek ({packsNeeded}op {planStatus})",
            new Vector2(padding, panelY + 70), planColor);

        // Error message
        if (_errorMessage != null)
        {
            spriteBatch.DrawString(_font, _errorMessage,
                new Vector2(padding, panelY + 92), Color.Red);
        }

        // Buttons
        int btnY = panelY + panelH - 34;

        _bottleButton = new UIButton(new Rectangle(padding, btnY, 220, 24), "Rozlej i dodaj do magazynu");
        var bottleBg = _bottleButton.IsHovered(mouse) ? new Color(80, 160, 80) : new Color(40, 120, 40);
        spriteBatch.Draw(_pixel, _bottleButton.Bounds, bottleBg);
        spriteBatch.DrawString(_font, "Rozlej i dodaj do magazynu",
            new Vector2(_bottleButton.Bounds.X + 6, _bottleButton.Bounds.Y + 4), Color.White);

        _cancelButton = new UIButton(new Rectangle(padding + 230, btnY, 80, 24), "Anuluj");
        var cancelBg = _cancelButton.IsHovered(mouse) ? new Color(140, 60, 60) : new Color(80, 40, 40);
        spriteBatch.Draw(_pixel, _cancelButton.Bounds, cancelBg);
        spriteBatch.DrawString(_font, "Anuluj",
            new Vector2(_cancelButton.Bounds.X + 6, _cancelButton.Bounds.Y + 4), Color.White);
    }

    public void Close() => IsOpen = false;

    private static Texture2D CreatePixel(GraphicsDevice gd)
    {
        var t = new Texture2D(gd, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
