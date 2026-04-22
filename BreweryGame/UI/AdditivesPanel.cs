using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BreweryGame.Core;
using BreweryGame.Entities.Tanks;
using BreweryGame.Systems;

namespace BreweryGame.UI;

public class AdditivesPanel : IPanel
{
    private readonly ITank _tank;
    private readonly InventoryManager _inventory;
    private readonly InputManager _input;
    private readonly SpriteFont? _font;
    private readonly int _additivesRequired;

    private Texture2D? _pixel;
    private string? _errorMessage;

    private UIButton _addButton;
    private UIButton _skipButton;

    public bool IsOpen { get; private set; } = true;
    public bool HandledClick { get; private set; }

    public AdditivesPanel(ITank tank, InventoryManager inventory, InputManager input, SpriteFont? font,
        int additivesRequired)
    {
        _tank = tank;
        _inventory = inventory;
        _input = input;
        _font = font;
        _additivesRequired = additivesRequired;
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
            TryAddAdditives();
            return;
        }

        if (_input.IsPressed(Keys.Escape))
        {
            SkipAdditives();
            return;
        }

        var mouse = _input.MousePosition;

        if (_addButton.IsClicked(mouse, _input))
        {
            TryAddAdditives();
            return;
        }

        if (_skipButton.IsClicked(mouse, _input))
        {
            SkipAdditives();
        }
    }

    private void TryAddAdditives()
    {
        int have = _inventory.GetIngredient(IngredientType.Dodatki);
        if (have < _additivesRequired)
        {
            _errorMessage = "Brak dodatkow!";
            return;
        }

        _inventory.ConsumeIngredient(IngredientType.Dodatki, _additivesRequired);
        _tank.AdvanceState();
        Close();
    }

    private void SkipAdditives()
    {
        _tank.AdditivesSkipped = true;
        _tank.AdvanceState();
        Close();
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        _pixel ??= CreatePixel(graphicsDevice);

        int w = graphicsDevice.Viewport.Width;
        int h = graphicsDevice.Viewport.Height;
        int panelH = 170;
        int panelY = h - panelH;
        int padding = 14;

        // Background
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, panelH), new Color(20, 15, 10, 230));
        // Border
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, 2), new Color(139, 105, 20));

        if (_font == null) return;

        var mouse = _input.MousePosition;
        int have = _inventory.GetIngredient(IngredientType.Dodatki);
        bool hasEnough = have >= _additivesRequired;

        // Title
        spriteBatch.DrawString(_font, $"Dodatki - {_tank.Name}",
            new Vector2(padding, panelY + 8), new Color(220, 180, 60));

        // Recipe info
        spriteBatch.DrawString(_font, $"Receptura: {_tank.Contents}",
            new Vector2(padding, panelY + 30), Color.White);

        spriteBatch.DrawString(_font, $"Wymaga dodatkow: {_additivesRequired} szt",
            new Vector2(padding, panelY + 50), Color.White);

        var haveColor = hasEnough ? new Color(120, 200, 120) : new Color(200, 100, 100);
        string haveStatus = hasEnough ? "OK" : "brak";
        spriteBatch.DrawString(_font, $"Masz: {have} szt  {haveStatus}",
            new Vector2(padding, panelY + 70), haveColor);

        // Error message
        if (_errorMessage != null)
        {
            spriteBatch.DrawString(_font, _errorMessage,
                new Vector2(padding, panelY + 92), Color.Red);
        }

        // Buttons
        int btnY = panelY + panelH - 34;

        _addButton = new UIButton(new Rectangle(padding, btnY, 180, 24), "Dodaj i kontynuuj");
        var addBg = _addButton.IsHovered(mouse) ? new Color(80, 160, 80) : new Color(40, 120, 40);
        spriteBatch.Draw(_pixel, _addButton.Bounds, addBg);
        spriteBatch.DrawString(_font, "Dodaj i kontynuuj",
            new Vector2(_addButton.Bounds.X + 6, _addButton.Bounds.Y + 4), Color.White);

        _skipButton = new UIButton(new Rectangle(padding + 190, btnY, 130, 24), "Pomin -jakosc");
        var skipBg = _skipButton.IsHovered(mouse) ? new Color(160, 100, 40) : new Color(100, 60, 20);
        spriteBatch.Draw(_pixel, _skipButton.Bounds, skipBg);
        spriteBatch.DrawString(_font, "Pomin -jakosc",
            new Vector2(_skipButton.Bounds.X + 6, _skipButton.Bounds.Y + 4), Color.White);
    }

    public void Close() => IsOpen = false;

    private static Texture2D CreatePixel(GraphicsDevice gd)
    {
        var t = new Texture2D(gd, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
