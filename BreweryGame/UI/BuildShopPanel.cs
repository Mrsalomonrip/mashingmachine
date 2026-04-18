using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Core;
using BreweryGame.Systems;

namespace BreweryGame.UI;

public class BuildShopPanel
{
    private readonly InputManager _input;
    private readonly SpriteFont _font;
    private readonly Texture2D _pixel;
    private readonly IReadOnlyList<EquipmentData> _allEquipment;

    private readonly string[] _tabs = { "Warzelnia", "Ferment.", "BBT", "Rozlew", "Dodatkowy" };
    private int _selectedTab = 0;
    private int _selectedIndex = 0;

    // Panel dimensions
    private const int PanelX = 500;
    private const int PanelY = 55;
    private const int PanelW = 270;
    private const int PanelH = 420;
    private const int TabH = 24;
    private const int ItemH = 52;

    private static readonly Color PanelBg   = new(20, 20, 40, 220);
    private static readonly Color TabActive  = new(60, 100, 180, 255);
    private static readonly Color TabInactive= new(35, 35, 55, 220);
    private static readonly Color ItemBg     = new(40, 40, 65, 200);
    private static readonly Color LockedColor= new(80, 80, 80, 160);

    public EquipmentData? SelectedEquipment { get; private set; }

    public BuildShopPanel(InputManager input, SpriteFont font, Texture2D pixel,
                          IReadOnlyList<EquipmentData> allEquipment)
    {
        _input = input;
        _font = font;
        _pixel = pixel;
        _allEquipment = allEquipment;
    }

    private IReadOnlyList<EquipmentData> CurrentTabItems => _selectedTab switch
    {
        0 => _allEquipment.Where(e =>
                 e.AsEquipmentType() is EquipmentType.MashTun or
                 EquipmentType.Kettle or EquipmentType.BrewhouseSystem).ToList(),
        1 => _allEquipment.Where(e => e.AsEquipmentType() == EquipmentType.Fermentator).ToList(),
        2 => _allEquipment.Where(e => e.AsEquipmentType() == EquipmentType.BrightBeerTank).ToList(),
        3 => _allEquipment.Where(e => e.AsEquipmentType() == EquipmentType.FillingLine).ToList(),
        4 => _allEquipment.Where(e =>
                 e.AsEquipmentType() is EquipmentType.Centrifuge or
                 EquipmentType.Pasteurizer).ToList(),
        _ => new List<EquipmentData>()
    };

    public void Update(EconomyManager economy, ExperienceManager xp)
    {
        var items = CurrentTabItems;

        // Tab switching with left/right arrows
        if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.Left))
        {
            _selectedTab = Math.Max(0, _selectedTab - 1);
            _selectedIndex = 0;
            SelectedEquipment = null;
        }
        if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.Right))
        {
            _selectedTab = Math.Min(_tabs.Length - 1, _selectedTab + 1);
            _selectedIndex = 0;
            SelectedEquipment = null;
        }

        // Item selection with up/down arrows
        if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.Up))
            _selectedIndex = Math.Max(0, _selectedIndex - 1);
        if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.Down))
            _selectedIndex = Math.Min(Math.Max(0, items.Count - 1), _selectedIndex + 1);

        // Confirm selection with Enter — only if unlocked and affordable
        if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.Enter) && items.Count > 0)
        {
            var item = items[_selectedIndex];
            if (xp.IsEquipmentUnlocked(item.XpRequired) && economy.Wallet >= item.Cost)
                SelectedEquipment = item;
        }
    }

    public void ClearSelection() => SelectedEquipment = null;

    public void Draw(SpriteBatch sb, EconomyManager economy, ExperienceManager xp)
    {
        // Background
        sb.Draw(_pixel, new Rectangle(PanelX, PanelY, PanelW, PanelH), PanelBg);

        // Header
        sb.DrawString(_font, "SKLEP",
            new Vector2(PanelX + PanelW / 2f - _font.MeasureString("SKLEP").X / 2f, PanelY + 4),
            Color.White);

        // Tabs
        int tabW = PanelW / _tabs.Length;
        for (int i = 0; i < _tabs.Length; i++)
        {
            var tabRect = new Rectangle(PanelX + i * tabW, PanelY + 20, tabW, TabH);
            sb.Draw(_pixel, tabRect, i == _selectedTab ? TabActive : TabInactive);
            var labelSize = _font.MeasureString(_tabs[i]);
            sb.DrawString(_font, _tabs[i],
                new Vector2(tabRect.X + (tabW - labelSize.X) / 2f, tabRect.Y + (TabH - labelSize.Y) / 2f),
                Color.White);
        }

        // Items
        var items = CurrentTabItems;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool unlocked = xp.IsEquipmentUnlocked(item.XpRequired);
            bool affordable = economy.Wallet >= item.Cost;
            var itemRect = new Rectangle(PanelX + 4, PanelY + 48 + i * (ItemH + 2), PanelW - 8, ItemH);

            // Background — highlight selected
            var bgColor = i == _selectedIndex
                ? (unlocked ? new Color(60, 100, 160, 220) : LockedColor)
                : (unlocked ? ItemBg : LockedColor);
            sb.Draw(_pixel, itemRect, bgColor);

            // Name + tier
            var nameColor = unlocked ? Color.White : Color.Gray;
            sb.DrawString(_font, $"T{item.Tier} {item.Name}",
                new Vector2(itemRect.X + 4, itemRect.Y + 4), nameColor);

            if (unlocked)
            {
                // Cost
                var costColor = affordable ? Color.LightGreen : Color.OrangeRed;
                sb.DrawString(_font, $"{item.Cost} zł",
                    new Vector2(itemRect.X + 4, itemRect.Y + 20), costColor);

                // Grid size
                sb.DrawString(_font, $"{item.GridW}×{item.GridH}",
                    new Vector2(itemRect.X + 4, itemRect.Y + 36), Color.LightBlue);

                // Capacity if relevant
                if (item.CapacityLiters > 0)
                    sb.DrawString(_font, $"{item.CapacityLiters}L",
                        new Vector2(itemRect.X + 60, itemRect.Y + 36), Color.LightGray);
            }
            else
            {
                sb.DrawString(_font, $"🔒 {item.XpRequired} XP",
                    new Vector2(itemRect.X + 4, itemRect.Y + 20), Color.Gray);
            }
        }

        // Wallet + XP footer
        sb.DrawString(_font, $"💰 {economy.Wallet:F0} zł    ⭐ {xp.TotalXp} XP ({xp.LevelLabel})",
            new Vector2(PanelX + 4, PanelY + PanelH - 16), Color.White);
    }
}
