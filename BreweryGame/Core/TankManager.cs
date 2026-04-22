using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Entities.Tanks;

namespace BreweryGame.Core;

public class TankManager
{
    private readonly List<(ITank Tank, string ZoneId)> _tanks = new();

    public void Add(ITank tank, string triggerZoneId)
        => _tanks.Add((tank, triggerZoneId));

    public ITank? GetByZone(string triggerZoneId)
        => _tanks.FirstOrDefault(t => t.ZoneId == triggerZoneId).Tank;

    public void LoadContent(ContentManager content)
    {
        foreach (var (tank, _) in _tanks)
            if (tank is TankBase tb) tb.LoadContent(content);
    }

    public IEnumerable<ITank> GetAllTanks() => _tanks.Select(t => t.Tank);

    public void Update(GameTime gameTime)
    {
        foreach (var (tank, _) in _tanks)
            if (tank is TankBase tb) tb.Update(gameTime);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        foreach (var (tank, _) in _tanks)
            if (tank is TankBase tb) tb.Draw(spriteBatch);
    }

    public void DrawStateLabels(SpriteBatch spriteBatch, SpriteFont? font)
    {
        if (font == null) return;
        foreach (var (tank, _) in _tanks)
            if (tank is TankBase tb)
                TankRenderer.DrawState(spriteBatch, font, tb.GetBounds(), tb.State, tb.Name);
    }

    public void DrawWaitingIndicators(SpriteBatch spriteBatch, SpriteFont? font)
    {
        foreach (var (tank, _) in _tanks)
        {
            if (tank is not TankBase tb || !tb.IsWaiting) continue;
            var b = tb.GetBounds();
            // Red pulsing "!" badge at top-right corner of the tank sprite
            int bx = b.Right - 8;
            int by = b.Top - 4;
            if (font != null)
                spriteBatch.DrawString(font, "!", new Vector2(bx, by), Color.Red);
        }
    }

    public void DrawProductFlow(SpriteBatch spriteBatch, Texture2D? pixel)
    {
        if (pixel == null)
        {
            Console.WriteLine("[DrawProductFlow] Pixel texture is NULL!");
            return;
        }

        var tanksList = _tanks.Where(t => t.Tank is TankBase).ToList();

        // Find all tanks
        var mashTun = tanksList.FirstOrDefault(t => t.Tank is MashTun).Tank as TankBase;
        var kettle = tanksList.FirstOrDefault(t => t.Tank is Kettle).Tank as TankBase;
        var fermentator = tanksList.FirstOrDefault(t => t.Tank is Fermentator).Tank as TankBase;
        var bbt = tanksList.FirstOrDefault(t => t.Tank is BrightBeerTank).Tank as TankBase;

        Color activeColor = new Color(0, 255, 0, 220); // Green when flowing

        // MashTun → Kettle line (only when mash is ready AND kettle is empty)
        if (mashTun != null && kettle != null)
        {
            var isActive = mashTun.Product == ProductType.Mash && mashTun.State == TankState.Ready &&
                           kettle.State == TankState.Empty;
            Console.WriteLine($"[DrawFlow] MT→K: MT.Prod={mashTun.Product}, MT.State={mashTun.State}, K.State={kettle.State} → Active={isActive}");
            if (isActive)
            {
                Console.WriteLine($"[DrawFlow] >>> DRAWING MashTun→Kettle line!");
                DrawLine(spriteBatch, pixel, mashTun.GetBounds(), kettle.GetBounds(), activeColor);
            }
        }

        // Kettle → Fermentator line (only when mash is ready AND fermentator is empty)
        if (kettle != null && fermentator != null)
        {
            var isActive = kettle.Product == ProductType.Mash && kettle.State == TankState.Ready &&
                           fermentator.State == TankState.Empty;
            Console.WriteLine($"[DrawFlow] K→F: K.Prod={kettle.Product}, K.State={kettle.State}, F.State={fermentator.State} → Active={isActive}");
            if (isActive)
            {
                Console.WriteLine($"[DrawFlow] >>> DRAWING Kettle→Fermentator line!");
                DrawLine(spriteBatch, pixel, kettle.GetBounds(), fermentator.GetBounds(), activeColor);
            }
        }

        // Fermentator → BBT line (only when young beer is ready AND BBT is empty)
        if (fermentator != null && bbt != null)
        {
            var isActive = fermentator.Product == ProductType.YoungBeer && fermentator.State == TankState.Ready &&
                           bbt.State == TankState.Empty;
            Console.WriteLine($"[DrawFlow] F→B: F.Prod={fermentator.Product}, F.State={fermentator.State}, B.State={bbt.State} → Active={isActive}");
            if (isActive)
            {
                Console.WriteLine($"[DrawFlow] >>> DRAWING Fermentator→BBT line!");
                DrawLine(spriteBatch, pixel, fermentator.GetBounds(), bbt.GetBounds(), activeColor);
            }
        }
    }

    private void DrawLine(SpriteBatch spriteBatch, Texture2D pixel, Rectangle from, Rectangle to, Color color)
    {
        var start = new Vector2(from.Center.X, from.Center.Y);
        var end = new Vector2(to.Center.X, to.Center.Y);
        var distance = Vector2.Distance(start, end);
        var angle = (float)Math.Atan2(end.Y - start.Y, end.X - start.X);

        spriteBatch.Draw(pixel, start, null, color, angle, Vector2.Zero, 
            new Vector2(distance, 6), SpriteEffects.None, 0); // Increased from 3 to 6
    }
}
