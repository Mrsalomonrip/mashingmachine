using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Systems;

namespace BreweryGame.UI;

public class BuildGridRenderer
{
    public const int CellSize = 48;
    public const int OffsetX = 20;
    public const int OffsetY = 60;

    private readonly Texture2D _pixel;
    private readonly SpriteFont _font;

    // Colors
    private static readonly Color GridLineColor    = new(80, 80, 80, 180);
    private static readonly Color EmptyCellColor   = new(40, 40, 60, 120);
    private static readonly Color OccupiedColor    = new(60, 80, 120, 180);
    private static readonly Color PreviewOkColor   = new(0, 200, 80, 160);
    private static readonly Color PreviewBadColor  = new(200, 50, 50, 160);
    private static readonly Color SelectionColor   = new(255, 220, 0, 200);

    public BuildGridRenderer(Texture2D pixel, SpriteFont font)
    {
        _pixel = pixel;
        _font = font;
    }

    /// <summary>
    /// Draws the empty grid background.
    /// </summary>
    public void DrawGrid(SpriteBatch sb, RoomData room)
    {
        for (int x = 0; x < room.GridW; x++)
        {
            for (int y = 0; y < room.GridH; y++)
            {
                var rect = CellRect(x, y);
                sb.Draw(_pixel, rect, EmptyCellColor);
                DrawBorder(sb, rect, GridLineColor, 1);
            }
        }
    }

    /// <summary>
    /// Draws all placed equipment as colored blocks with name labels.
    /// </summary>
    public void DrawPlaced(SpriteBatch sb, IReadOnlyList<PlacedEquipment> items, int? selectedId = null)
    {
        foreach (var item in items)
        {
            var rect = EquipmentRect(item);
            var color = item.Id == selectedId ? SelectionColor : OccupiedColor;
            sb.Draw(_pixel, rect, color);
            DrawBorder(sb, rect, Color.White * 0.8f, 2);

            // Tier badge (top-right corner)
            var tierText = $"T{item.Equipment.Tier}";
            var tierPos = new Vector2(rect.Right - 18, rect.Top + 2);
            sb.DrawString(_font, tierText, tierPos + Vector2.One, Color.Black);
            sb.DrawString(_font, tierText, tierPos, Color.Yellow);

            // Name label (centered if space allows)
            if (item.Equipment.GridW >= 2 || item.Equipment.GridH >= 2)
            {
                var nameSize = _font.MeasureString(item.Equipment.Name);
                var namePos = new Vector2(
                    rect.X + (rect.Width - nameSize.X) / 2f,
                    rect.Y + (rect.Height - nameSize.Y) / 2f);
                sb.DrawString(_font, item.Equipment.Name, namePos + Vector2.One, Color.Black);
                sb.DrawString(_font, item.Equipment.Name, namePos, Color.White);
            }
        }
    }

    /// <summary>
    /// Draws a ghost preview of equipment being placed.
    /// </summary>
    public void DrawPreview(SpriteBatch sb, EquipmentData equipment, int gridX, int gridY, bool canPlace)
    {
        var color = canPlace ? PreviewOkColor : PreviewBadColor;
        var rect = new Rectangle(
            OffsetX + gridX * CellSize,
            OffsetY + gridY * CellSize,
            equipment.GridW * CellSize,
            equipment.GridH * CellSize);
        sb.Draw(_pixel, rect, color);
        DrawBorder(sb, rect, canPlace ? Color.LightGreen : Color.Red, 2);
    }

    /// <summary>
    /// Converts screen position to grid cell. Returns (-1,-1) if outside grid.
    /// </summary>
    public static (int gx, int gy) ScreenToGrid(int screenX, int screenY)
    {
        int gx = (screenX - OffsetX) / CellSize;
        int gy = (screenY - OffsetY) / CellSize;
        return (gx, gy);
    }

    /// <summary>
    /// Returns world rect of a grid cell.
    /// </summary>
    public static Rectangle CellRect(int gridX, int gridY) =>
        new(OffsetX + gridX * CellSize, OffsetY + gridY * CellSize, CellSize, CellSize);

    /// <summary>
    /// Returns world rect spanning the full equipment footprint.
    /// </summary>
    public static Rectangle EquipmentRect(PlacedEquipment item) =>
        new(OffsetX + item.GridX * CellSize,
            OffsetY + item.GridY * CellSize,
            item.Equipment.GridW * CellSize,
            item.Equipment.GridH * CellSize);

    private void DrawBorder(SpriteBatch sb, Rectangle rect, Color color, int thickness)
    {
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, rect.Width, thickness), color);
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), color);
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, thickness, rect.Height), color);
        sb.Draw(_pixel, new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), color);
    }
}
