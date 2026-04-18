using System.Collections.Generic;
using System.Linq;
using BreweryGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.UI;

/// <summary>
/// Always-visible bottom HUD bar shown in all scenes.
/// NOT a panel in the IPanel sense — drawn independently, always on screen, doesn't block gameplay.
/// Displays: wallet, reputation, and finished beer inventory summary.
/// </summary>
public class HudPanel
{
    private readonly EconomyManager _economy;
    private readonly InventoryManager _inventory;
    private readonly SpriteFont? _font;
    private Texture2D? _pixel;

    private static readonly Color BackgroundColor = new Color(15, 10, 5, 200);
    private static readonly Color TextColor = new Color(220, 200, 140);
    private const int HudHeight = 20;

    public HudPanel(EconomyManager economy, InventoryManager inventory, SpriteFont? font)
    {
        _economy = economy;
        _inventory = inventory;
        _font = font;
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        if (_font == null)
            return;

        _pixel ??= CreatePixel(graphicsDevice);

        // Start a new spriteBatch pass for screen-space drawing
        spriteBatch.Begin();

        // Get viewport dimensions
        var viewport = graphicsDevice.Viewport;
        var screenWidth = viewport.Width;
        var screenHeight = viewport.Height;

        // Draw background bar at bottom
        var hudBounds = new Rectangle(0, screenHeight - HudHeight, screenWidth, HudHeight);
        spriteBatch.Draw(_pixel, hudBounds, BackgroundColor);

        // Build text content
        var beerSummary = BuildBeerSummary();
        var hudText = $"Portfel: {_economy.Wallet:F0} zl  Rep: {_economy.Reputation:F0}  | {beerSummary}";

        // Draw text
        var textPosition = new Vector2(5, screenHeight - HudHeight + 3);
        spriteBatch.DrawString(_font, hudText, textPosition, TextColor);

        spriteBatch.End();
    }

    private string BuildBeerSummary()
    {
        var beerItems = new List<string>();

        foreach (var entry in _inventory.AllFinishedBeer)
        {
            if (entry.Value > 0)
            {
                beerItems.Add($"{entry.Key}: {entry.Value:F0}L");
            }
        }

        return beerItems.Any() ? string.Join("  ", beerItems) : "";
    }

    private Texture2D CreatePixel(GraphicsDevice graphicsDevice)
    {
        var pixel = new Texture2D(graphicsDevice, 1, 1);
        pixel.SetData(new[] { Color.White });
        return pixel;
    }
}
