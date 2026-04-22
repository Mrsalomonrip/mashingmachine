using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BreweryGame.Core;
using BreweryGame.Entities.Tanks;
using BreweryGame.Systems;

namespace BreweryGame.UI;

public class StartBatchPanel : IPanel
{
    private readonly ITank _tank;
    private readonly InventoryManager _inventory;
    private readonly InputManager _input;
    private readonly SpriteFont? _font;
    private readonly IReadOnlyList<RecipeData> _recipes;

    private Texture2D? _pixel;
    private int _selectedIndex = 0;

    private UIButton _prevButton;
    private UIButton _nextButton;
    private UIButton _startButton;
    private UIButton _cancelButton;

    public bool IsOpen { get; private set; } = true;
    public bool HandledClick { get; private set; }

    public StartBatchPanel(ITank tank, InventoryManager inventory, InputManager input, SpriteFont? font,
        IReadOnlyList<RecipeData> recipes)
    {
        _tank = tank;
        _inventory = inventory;
        _input = input;
        _font = font;
        _recipes = recipes;
    }

    private RecipeData CurrentRecipe => _recipes[_selectedIndex];

    private bool CanStart()
    {
        var r = CurrentRecipe;
        // Chmiel: convert grams to 10g units
        int chmielUnits = (r.ChmielG + 9) / 10; // Round up
        return _inventory.GetIngredient(IngredientType.Slod) >= r.SlodKg &&
               _inventory.GetIngredient(IngredientType.Chmiel) >= chmielUnits &&
               _inventory.GetIngredient(IngredientType.Drozde) >= r.DrozdeOp;
    }

    public void Update(GameTime gameTime)
    {
        // Movement keys close panel
        if (_input.IsHeld(Keys.W) || _input.IsHeld(Keys.A) ||
            _input.IsHeld(Keys.S) || _input.IsHeld(Keys.D) ||
            _input.IsHeld(Keys.Up) || _input.IsHeld(Keys.Down))
        {
            Close();
            return;
        }

        // Escape / cancel
        if (_input.IsPressed(Keys.Escape))
        {
            Close();
            return;
        }

        // Cycle recipes with Left/Right arrows (only if not used for movement — movement already checked above with Up/Down/W/A/S/D)
        if (_input.IsPressed(Keys.Left))
        {
            _selectedIndex = (_selectedIndex - 1 + _recipes.Count) % _recipes.Count;
        }
        else if (_input.IsPressed(Keys.Right))
        {
            _selectedIndex = (_selectedIndex + 1) % _recipes.Count;
        }

        // Enter to start
        if (_input.IsPressed(Keys.Enter) && CanStart())
        {
            StartBatch();
            return;
        }

        // Mouse clicks
        var mouse = _input.MousePosition;

        if (_prevButton.IsClicked(mouse, _input))
            _selectedIndex = (_selectedIndex - 1 + _recipes.Count) % _recipes.Count;

        if (_nextButton.IsClicked(mouse, _input))
            _selectedIndex = (_selectedIndex + 1) % _recipes.Count;

        if (_startButton.IsClicked(mouse, _input) && CanStart())
        {
            StartBatch();
            return;
        }

        if (_cancelButton.IsClicked(mouse, _input))
        {
            Close();
        }
    }

    private void StartBatch()
    {
        var r = CurrentRecipe;
        _inventory.ConsumeIngredient(IngredientType.Slod, r.SlodKg);
        // Chmiel: convert grams to 10g units (20g = 2 units)
        int chmielUnits = (r.ChmielG + 9) / 10; // Round up (ceiling division)
        _inventory.ConsumeIngredient(IngredientType.Chmiel, chmielUnits);
        _inventory.ConsumeIngredient(IngredientType.Drozde, r.DrozdeOp);
        
        // MashTun creates mash (10 liters per batch)
        _tank.Product = ProductType.Mash;
        _tank.Contents = r.Style;
        _tank.CurrentLiters = 10f;
        _tank.AdvanceState();
        Close();
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        _pixel ??= CreatePixel(graphicsDevice);

        int w = graphicsDevice.Viewport.Width;
        int h = graphicsDevice.Viewport.Height;
        int panelH = 210;
        int panelY = h - panelH;
        int padding = 14;

        // Background
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, panelH), new Color(20, 15, 10, 230));
        // Border
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, 2), new Color(139, 105, 20));

        if (_font == null) return;

        var mouse = _input.MousePosition;
        var r = CurrentRecipe;

        // Title
        spriteBatch.DrawString(_font, $"Rozpocznij partie - {_tank.Name}",
            new Vector2(padding, panelY + 8), new Color(220, 180, 60));

        // Recipe selector row
        int row1Y = panelY + 32;
        spriteBatch.DrawString(_font, "Wybierz styl:", new Vector2(padding, row1Y), Color.White);

        // Prev button [◄]
        _prevButton = new UIButton(new Rectangle(padding + 120, row1Y - 2, 24, 20), "<");
        var prevColor = _prevButton.IsHovered(mouse) ? Color.LightGray : new Color(180, 160, 80);
        spriteBatch.Draw(_pixel, _prevButton.Bounds, prevColor);
        spriteBatch.DrawString(_font, "<", new Vector2(_prevButton.Bounds.X + 4, _prevButton.Bounds.Y), Color.Black);

        // Style name
        spriteBatch.DrawString(_font, r.Style, new Vector2(padding + 150, row1Y), Color.Yellow);

        // Next button [►]
        int nextX = padding + 152 + (int)_font.MeasureString(r.Style).X + 6;
        _nextButton = new UIButton(new Rectangle(nextX, row1Y - 2, 24, 20), ">");
        var nextColor = _nextButton.IsHovered(mouse) ? Color.LightGray : new Color(180, 160, 80);
        spriteBatch.Draw(_pixel, _nextButton.Bounds, nextColor);
        spriteBatch.DrawString(_font, ">", new Vector2(_nextButton.Bounds.X + 4, _nextButton.Bounds.Y), Color.Black);

        // Ingredients header
        int ingredientsY = panelY + 58;
        spriteBatch.DrawString(_font, "Potrzebne skladniki:", new Vector2(padding, ingredientsY), Color.White);

        // Slod
        DrawIngredientRow(spriteBatch, padding, ingredientsY + 20,
            $"Slod    {r.SlodKg}kg", IngredientType.Slod, r.SlodKg);

        // Chmiel - convert grams to units (10g per unit)
        int chmielUnits = (r.ChmielG + 9) / 10; // Round up
        DrawIngredientRow(spriteBatch, padding, ingredientsY + 38,
            $"Chmiel  {r.ChmielG}g ({chmielUnits} j.)", IngredientType.Chmiel, chmielUnits);

        // Drozde
        DrawIngredientRow(spriteBatch, padding, ingredientsY + 56,
            $"Drozde  {r.DrozdeOp}op", IngredientType.Drozde, r.DrozdeOp);

        // Buttons row
        int btnY = panelY + panelH - 34;

        bool canStart = CanStart();
        _startButton = new UIButton(new Rectangle(padding, btnY, 130, 24), "Rozpocznij");
        var startBg = canStart
            ? (_startButton.IsHovered(mouse) ? new Color(80, 160, 80) : new Color(40, 120, 40))
            : new Color(60, 60, 60);
        spriteBatch.Draw(_pixel, _startButton.Bounds, startBg);
        spriteBatch.DrawString(_font, "Rozpocznij",
            new Vector2(_startButton.Bounds.X + 6, _startButton.Bounds.Y + 4),
            canStart ? Color.White : Color.Gray);

        _cancelButton = new UIButton(new Rectangle(padding + 140, btnY, 80, 24), "Anuluj");
        var cancelBg = _cancelButton.IsHovered(mouse) ? new Color(140, 60, 60) : new Color(80, 40, 40);
        spriteBatch.Draw(_pixel, _cancelButton.Bounds, cancelBg);
        spriteBatch.DrawString(_font, "Anuluj",
            new Vector2(_cancelButton.Bounds.X + 6, _cancelButton.Bounds.Y + 4), Color.White);
    }

    private void DrawIngredientRow(SpriteBatch spriteBatch, int x, int y,
        string label, IngredientType type, int required)
    {
        if (_font == null) return;
        int have = _inventory.GetIngredient(type);
        bool ok = have >= required;
        spriteBatch.DrawString(_font, label, new Vector2(x, y), Color.White);
        spriteBatch.DrawString(_font, $"Masz: {have}", new Vector2(x + 200, y), ok ? new Color(120, 200, 120) : new Color(200, 100, 100));
        spriteBatch.DrawString(_font, ok ? "OK" : "brak", new Vector2(x + 310, y), ok ? Color.LimeGreen : Color.Red);
    }

    public void Close() => IsOpen = false;

    private static Texture2D CreatePixel(GraphicsDevice gd)
    {
        var t = new Texture2D(gd, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
